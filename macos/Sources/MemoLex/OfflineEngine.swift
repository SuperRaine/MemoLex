import Foundation
import WebKit

/// The basic offline engine on macOS: Bergamot (Firefox's translator, compiled to WebAssembly) running in a
/// hidden web view. The page and every file it reads come from the app bundle and the profile's model folder
/// through the memolex-engine scheme; nothing reaches the network. It starts on first use and stops when idle.
@MainActor final class OfflineEngine: NSObject, WKScriptMessageHandler, WKURLSchemeHandler, WKNavigationDelegate {
    static let scheme = "memolex-engine"
    private var webView: WKWebView?
    private var readyWaiters: [CheckedContinuation<Void, Error>] = []
    private var isReady = false
    private var pending: [Int: CheckedContinuation<J, Error>] = [:]
    private var serial = 0
    private var idleTask: Task<Void, Never>?
    private var startTimeout: Task<Void, Never>?
    private var stoppedTasks = Set<ObjectIdentifier>()

    private static var engineRoot: URL { AppPaths.resources.appendingPathComponent("data/translation/engine", isDirectory: true) }
    private static var bundledModels: URL { AppPaths.resources.appendingPathComponent("data/translation/models", isDirectory: true) }
    private static var downloadedModels: URL { AppPaths.profile.appendingPathComponent("translation-models", isDirectory: true) }

    /// Handles the core's "offline.translate" request: { pair, texts, model: { id, base, files } }.
    func translate(_ parameters: J) async throws -> J {
        guard case .object(var fields) = parameters, !parameters["texts"].list.isEmpty else {
            throw CoreFailure(code: "offline", message: "基础离线引擎收到的内容不完整，请重试。")
        }
        idleTask?.cancel()
        defer { scheduleIdle() }
        try await start()
        serial += 1
        let id = serial
        fields["id"] = .number(Double(id))
        let script = "window.__memolexReceive && window.__memolexReceive(" + String(decoding: try JSONEncoder().encode(J.object(fields)), as: UTF8.self) + ")"
        let count = parameters["texts"].list.count
        return try await withCheckedThrowingContinuation { continuation in
            pending[id] = continuation
            webView?.evaluateJavaScript(script) { [weak self] _, error in
                guard error != nil else { return }
                Task { @MainActor in self?.fail(id, "基础离线引擎没有响应，请重试。") }
            }
            Task { [weak self] in
                try? await Task.sleep(nanoseconds: UInt64(50 + count) * 1_000_000_000)
                self?.fail(id, "基础离线引擎未能及时完成翻译，请重试。")
            }
        }
    }

    private func fail(_ id: Int, _ message: String) {
        pending.removeValue(forKey: id)?.resume(throwing: CoreFailure(code: "offline", message: message))
    }

    private func start() async throws {
        if isReady, webView != nil { return }
        if webView == nil { createWebView() }
        try await withCheckedThrowingContinuation { readyWaiters.append($0) }
    }

    private func createWebView() {
        let configuration = WKWebViewConfiguration()
        configuration.setURLSchemeHandler(self, forURLScheme: Self.scheme)
        configuration.websiteDataStore = .nonPersistent()
        let controller = WKUserContentController()
        controller.add(self, name: "engine")
        configuration.userContentController = controller
        let view = WKWebView(frame: NSRect(x: 0, y: 0, width: 10, height: 10), configuration: configuration)
        view.navigationDelegate = self
        webView = view
        isReady = false
        if let url = URL(string: "\(Self.scheme)://local/engine/host.html") { view.load(URLRequest(url: url)) }
        startTimeout?.cancel()
        startTimeout = Task { [weak self] in
            try? await Task.sleep(nanoseconds: 40_000_000_000)
            guard let self, !Task.isCancelled, !self.isReady else { return }
            self.shutDown(reason: "基础离线引擎启动超时，请重试。")
        }
    }

    private func scheduleIdle() {
        idleTask?.cancel()
        idleTask = Task { [weak self] in
            try? await Task.sleep(nanoseconds: 240_000_000_000)
            guard let self, !Task.isCancelled, self.pending.isEmpty else { return }
            self.shutDown(reason: "基础离线引擎已停止，请重试。")
        }
    }

    func shutDown(reason: String = "基础离线引擎已停止，请重试。") {
        startTimeout?.cancel(); startTimeout = nil
        let failure = CoreFailure(code: "offline", message: reason)
        readyWaiters.forEach { $0.resume(throwing: failure) }; readyWaiters.removeAll()
        pending.values.forEach { $0.resume(throwing: failure) }; pending.removeAll()
        if let view = webView {
            view.configuration.userContentController.removeScriptMessageHandler(forName: "engine")
            view.navigationDelegate = nil
            view.stopLoading()
        }
        webView = nil; isReady = false
    }

    // MARK: Messages from the page

    func userContentController(_ userContentController: WKUserContentController, didReceive message: WKScriptMessage) {
        guard message.name == "engine", let body = message.body as? [String: Any] else { return }
        if let ready = body["ready"] as? Bool {
            startTimeout?.cancel(); startTimeout = nil
            if ready {
                isReady = true
                readyWaiters.forEach { $0.resume() }; readyWaiters.removeAll()
            } else { shutDown(reason: "基础离线引擎无法在本机运行，请在设置中配置在线翻译 API。") }
            return
        }
        guard let number = body["id"] as? NSNumber, let continuation = pending.removeValue(forKey: number.intValue) else { return }
        if let texts = body["texts"] as? [String] {
            continuation.resume(returning: .object(["texts": .array(texts.map(J.string))]))
        } else {
            continuation.resume(throwing: CoreFailure(code: "offline", message: "基础离线引擎翻译失败，请重试。"))
            if body["fatal"] as? Bool == true { shutDown() }
        }
    }

    func webViewWebContentProcessDidTerminate(_ webView: WKWebView) { shutDown() }

    func webView(_ webView: WKWebView, decidePolicyFor navigationAction: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
        decisionHandler(navigationAction.request.url?.scheme == Self.scheme ? .allow : .cancel)
    }

    // MARK: Local files for the page

    private static func file(for url: URL) -> URL? {
        guard url.scheme == scheme, url.host == "local" else { return nil }
        var parts = url.path.split(separator: "/").map(String.init)
        guard parts.count >= 2, !parts.contains(where: { $0 == ".." || $0 == "." || $0.isEmpty }) else { return nil }
        let area = parts.removeFirst()
        let root: URL
        switch area {
        case "engine": root = engineRoot
        case "models": root = bundledModels
        case "downloads": root = downloadedModels
        default: return nil
        }
        let target = parts.reduce(root) { $0.appendingPathComponent($1) }.standardizedFileURL
        guard target.path.hasPrefix(root.standardizedFileURL.path + "/") else { return nil }
        return target
    }

    private static func mimeType(_ url: URL) -> String {
        switch url.pathExtension.lowercased() {
        case "html": return "text/html; charset=utf-8"
        case "js": return "text/javascript; charset=utf-8"
        case "wasm": return "application/wasm"
        default: return "application/octet-stream"
        }
    }

    func webView(_ webView: WKWebView, start urlSchemeTask: WKURLSchemeTask) {
        let key = ObjectIdentifier(urlSchemeTask)
        stoppedTasks.remove(key)
        guard let url = urlSchemeTask.request.url, let file = Self.file(for: url) else {
            respond(urlSchemeTask, status: 404, data: Data(), type: "text/plain")
            return
        }
        Task.detached(priority: .userInitiated) {
            let data = try? Data(contentsOf: file, options: .mappedIfSafe)
            await MainActor.run { [weak self] in
                guard let self, !self.stoppedTasks.contains(key) else { return }
                if let data { self.respond(urlSchemeTask, status: 200, data: data, type: Self.mimeType(file)) }
                else { self.respond(urlSchemeTask, status: 404, data: Data(), type: "text/plain") }
            }
        }
    }

    func webView(_ webView: WKWebView, stop urlSchemeTask: WKURLSchemeTask) {
        stoppedTasks.insert(ObjectIdentifier(urlSchemeTask))
    }

    private func respond(_ task: WKURLSchemeTask, status: Int, data: Data, type: String) {
        guard let url = task.request.url,
              let response = HTTPURLResponse(url: url, statusCode: status, httpVersion: "HTTP/1.1",
                                             headerFields: ["Content-Type": type, "Content-Length": String(data.count), "Cache-Control": "no-store"])
        else { return }
        task.didReceive(response)
        if !data.isEmpty { task.didReceive(data) }
        task.didFinish()
        stoppedTasks.remove(ObjectIdentifier(task))
    }
}
