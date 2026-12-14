import AppKit
import CryptoKit
import Foundation
import SwiftUI

enum LingLexMigrationSource: String, CaseIterable {
    case cnb = "cnb", site = "site", automatic = "auto", github = "official"

    static let homepage = "https://linglex.bbroot.com/"
    static let mirrorHomepage = "https://linglex.kicp.fun/"
    static let quarkDownload = "https://linglex.bbroot.com/quark.html"
    static let repository = "https://github.com/SuperRaine/LingLex"
    static let siteLatest = "https://linglex.bbroot.com/dl/latest"
    static let githubLatest = "https://api.github.com/repos/SuperRaine/LingLex/releases/latest"

    private static let githubPrefix = repository + "/releases/download/"
    private static let cnbPrefix = "https://cnb.cool/SuperRaine/LingLex/-/releases/download/"
    private static let sitePrefix = "https://linglex.bbroot.com/dl/releases/"
    private static let fallbackOrder: [Self] = [.cnb, .site, .github]

    var label: String {
        switch self {
        case .cnb: return "CNB 国内源（推荐）"
        case .site: return "官网通道"
        case .automatic: return "自动选择"
        case .github: return "GitHub 官方"
        }
    }

    func url(for asset: URL) -> URL {
        let absolute = asset.absoluteString
        switch self {
        case .cnb:
            guard absolute.hasPrefix(Self.githubPrefix) else { return asset }
            return URL(string: Self.cnbPrefix + absolute.dropFirst(Self.githubPrefix.count)) ?? asset
        case .site:
            guard absolute.hasPrefix(Self.githubPrefix) else { return asset }
            return URL(string: Self.sitePrefix + absolute.dropFirst(Self.githubPrefix.count)) ?? asset
        case .automatic, .github:
            return asset
        }
    }

    func candidates() -> [Self] {
        if self == .automatic { return Self.fallbackOrder }
        return [self] + Self.fallbackOrder.filter { $0 != self }
    }
}

struct LingLexMigrationPackage: Equatable {
    let url: URL
    let name: String
    let version: String
    let digest: String
    let size: Int

    static func select(from release: J) -> Self? {
        let tag = release["tag_name"].text
        let version = tag.hasPrefix("v") ? String(tag.dropFirst()) : tag
        guard version.range(of: #"^[0-9]+(\.[0-9]+){1,3}$"#, options: .regularExpression) != nil else { return nil }
        let name = "LingLex-\(version)-macOS-universal.dmg"
        let expected = LingLexMigrationSource.repository + "/releases/download/\(tag)/\(name)"
        guard let asset = release["assets"].list.first(where: { $0["name"].text == name }),
              asset["browser_download_url"].text == expected,
              let url = URL(string: expected) else { return nil }
        let digest = asset["digest"].text
        let size = asset["size"].doubleValue
        guard digest.range(of: #"^sha256:[a-fA-F0-9]{64}$"#, options: .regularExpression) != nil,
              (1..<2_000_000_000).contains(size), size == size.rounded() else { return nil }
        return .init(url: url, name: name, version: version, digest: String(digest.dropFirst(7)).lowercased(), size: Int(size))
    }
}

@MainActor final class LingLexMigrationManager: ObservableObject {
    @Published var busy = false
    @Published var status = "点击下方按钮，将全自动下载、校验并独立安装「小灵搜词」（不会覆盖墨墨搜词）。"
    @Published var progress: Double = 0
    @Published var receivedBytes: Int64 = 0
    @Published var totalBytes: Int64 = 0
    @Published var selectedSource: String = LingLexMigrationSource.cnb.rawValue
    @Published var suppressStartup: Bool {
        didSet { UserDefaults.standard.set(suppressStartup, forKey: "suppressSunsetNotice") }
    }

    private var task: Task<Void, Never>?
    private var activeDownload: URLSessionDownloadTask?
    private let session = URLSession(configuration: .ephemeral)
    static let sourceOptions = LingLexMigrationSource.allCases.map { ($0.rawValue, $0.label) }

    init() {
        suppressStartup = UserDefaults.standard.bool(forKey: "suppressSunsetNotice")
        if Self.findInstalledLingLexApp() != nil {
            status = "检测到本机已安装小灵搜词，可以直接打开，或重新下载最新版。"
        }
    }

    static func findInstalledLingLexApp() -> URL? {
        let candidates = [
            URL(fileURLWithPath: "/Applications/LingLex.app", isDirectory: true),
            FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent("Applications/LingLex.app", isDirectory: true)
        ]
        return candidates.first { FileManager.default.fileExists(atPath: $0.path) }
    }

    func openInstalledLingLex() {
        guard let app = Self.findInstalledLingLexApp() else {
            status = "未找到已安装的小灵搜词，请点击右侧按钮自动下载安装。"
            return
        }
        NSWorkspace.shared.openApplication(at: app, configuration: NSWorkspace.OpenConfiguration()) { _, _ in }
        status = "正在打开小灵搜词…"
    }

    func cancel() {
        activeDownload?.cancel()
        task?.cancel()
        status = "正在取消…"
    }

    func startInstall() {
        guard !busy else { return }
        busy = true
        progress = 0
        receivedBytes = 0
        totalBytes = 0
        let chosen = LingLexMigrationSource(rawValue: selectedSource) ?? .cnb

        task = Task { [weak self] in
            guard let self else { return }
            defer {
                self.busy = false
                self.activeDownload = nil
                self.task = nil
            }
            do {
                self.status = "正在获取小灵搜词最新版本信息…"
                let pkg = try await Self.fetchLatestPackage(session: self.session)
                try Task.checkCancellation()
                self.totalBytes = Int64(pkg.size)
                let dmg = try await self.downloadPackage(pkg, preferred: chosen)
                try Task.checkCancellation()
                self.status = "校验通过，正在独立安装小灵搜词（不会覆盖墨墨搜词）…"
                let installed = try await Self.installSideBySide(from: dmg, version: pkg.version)
                self.status = "✓ 小灵搜词 v\(pkg.version) 已安装至 \(installed.path) 并正在启动，本地数据会自动继承！"
                NSWorkspace.shared.openApplication(at: installed, configuration: NSWorkspace.OpenConfiguration()) { _, _ in }
            } catch {
                if Task.isCancelled || error is CancellationError {
                    self.status = "已取消下载，随时可重新一键安装。"
                } else {
                    self.status = error.localizedDescription
                }
            }
        }
    }

    private nonisolated static func fetchLatestPackage(session: URLSession) async throws -> LingLexMigrationPackage {
        for address in [LingLexMigrationSource.siteLatest, LingLexMigrationSource.githubLatest] {
            guard let url = URL(string: address) else { continue }
            var request = URLRequest(url: url)
            request.timeoutInterval = 10
            request.setValue("MemoLex/\(AppPaths.version) macOS", forHTTPHeaderField: "User-Agent")
            request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
            guard let (data, response) = try? await session.data(for: request),
                  (response as? HTTPURLResponse)?.statusCode == 200,
                  response.url?.scheme == "https",
                  data.count <= 2_000_000,
                  let json = try? JSONDecoder().decode(J.self, from: data),
                  !json["draft"].flag, !json["prerelease"].flag,
                  let pkg = LingLexMigrationPackage.select(from: json) else { continue }
            return pkg
        }
        throw CoreFailure(code: "migration", message: "暂时无法获取小灵搜词最新版本信息，请点击下方按钮前往官网下载。")
    }

    private func downloadPackage(_ package: LingLexMigrationPackage, preferred: LingLexMigrationSource) async throws -> URL {
        let manager = FileManager.default
        let folder = AppPaths.profile.appendingPathComponent("migration", isDirectory: true)
        try manager.createDirectory(at: folder, withIntermediateDirectories: true)
        let destination = folder.appendingPathComponent(package.name)
        if manager.fileExists(atPath: destination.path),
           (try? destination.resourceValues(forKeys: [.fileSizeKey]).fileSize) == package.size,
           (try? await MacUpdates.hashOffMain(destination)) == package.digest {
            return destination
        }

        let sources = preferred.candidates()
        for (idx, source) in sources.enumerated() {
            try Task.checkCancellation()
            receivedBytes = 0
            progress = 0
            status = "正在连接 \(source.label)…"
            let temp = folder.appendingPathComponent(".\(UUID().uuidString).part")
            defer { try? manager.removeItem(at: temp) }
            do {
                var request = URLRequest(url: source.url(for: package.url))
                request.timeoutInterval = 180
                try await performDownload(request, to: temp, total: Int64(package.size), label: source.label)
                try Task.checkCancellation()
                guard try temp.resourceValues(forKeys: [.fileSizeKey]).fileSize == package.size else {
                    throw CoreFailure(code: "migration", message: "\(source.label) 返回的文件大小不符。")
                }
                status = "正在校验 SHA-256 · \(source.label)…"
                guard try await MacUpdates.hashOffMain(temp) == package.digest else {
                    throw CoreFailure(code: "migration", message: "\(source.label) 下载文件校验未通过。")
                }
                if manager.fileExists(atPath: destination.path) { _ = try manager.replaceItemAt(destination, withItemAt: temp) }
                else { try manager.moveItem(at: temp, to: destination) }
                return destination
            } catch {
                try Task.checkCancellation()
                if idx + 1 < sources.count {
                    status = "\(source.label) 暂不可用，正在切换备用源…"
                    continue
                }
                if let failure = error as? CoreFailure { throw failure }
            }
        }
        throw CoreFailure(code: "migration", message: "所有下载源暂时不可用，请点击下方按钮前往小灵搜词官网手动下载。")
    }

    private func performDownload(_ request: URLRequest, to destination: URL, total: Int64, label: String) async throws {
        let dlSession = URLSession(configuration: .ephemeral)
        var currentTask: URLSessionDownloadTask?
        let watcher = Task { @MainActor [weak self] in
            while !Task.isCancelled {
                if let self, let t = currentTask, t.countOfBytesReceived > 0 {
                    let got = min(t.countOfBytesReceived, total)
                    self.receivedBytes = got
                    if total > 0 {
                        self.progress = Double(got) / Double(total)
                        let mbGot = String(format: "%.1f", Double(got) / 1_048_576.0)
                        let mbAll = String(format: "%.1f", Double(total) / 1_048_576.0)
                        let pct = Int((self.progress * 100.0).rounded())
                        self.status = "正在下载小灵搜词 · \(label)  \(mbGot) / \(mbAll) MB（\(pct)%）"
                    }
                }
                try? await Task.sleep(nanoseconds: 150_000_000)
            }
        }
        defer { watcher.cancel(); activeDownload = nil; dlSession.finishTasksAndInvalidate() }
        try await withTaskCancellationHandler {
            try await withCheckedThrowingContinuation { (continuation: CheckedContinuation<Void, Error>) in
                let transfer = dlSession.downloadTask(with: request) { file, response, error in
                    if let error { continuation.resume(throwing: error); return }
                    guard let file, let http = response as? HTTPURLResponse, http.statusCode == 200,
                          http.url?.scheme == "https" else {
                        continuation.resume(throwing: URLError(.badServerResponse))
                        return
                    }
                    do {
                        try FileManager.default.moveItem(at: file, to: destination)
                        continuation.resume(returning: ())
                    } catch { continuation.resume(throwing: error) }
                }
                currentTask = transfer
                Task { @MainActor in self.activeDownload = transfer }
                transfer.resume()
            }
        } onCancel: {
            Task { @MainActor in self.activeDownload?.cancel() }
        }
    }

    private nonisolated static func installSideBySide(from dmg: URL, version: String) async throws -> URL {
        try await Task.detached(priority: .utility) {
            let manager = FileManager.default
            let work = manager.temporaryDirectory.appendingPathComponent("LingLex.Migrate.\(UUID().uuidString)", isDirectory: true)
            let mount = work.appendingPathComponent("volume", isDirectory: true)
            try manager.createDirectory(at: mount, withIntermediateDirectories: true)
            defer { try? manager.removeItem(at: work) }

            try runProcess("/usr/bin/hdiutil", ["attach", "-readonly", "-nobrowse", "-noautoopen", "-mountpoint", mount.path, dmg.path],
                           failure: "无法挂载小灵搜词安装包映像，请重试。")
            defer { _ = try? runProcess("/usr/bin/hdiutil", ["detach", mount.path], failure: "") }

            let sourceApp = mount.appendingPathComponent("LingLex.app", isDirectory: true)
            guard let bundle = Bundle(url: sourceApp),
                  bundle.bundleIdentifier == "com.superraine.LingLex",
                  bundle.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String == version else {
                throw CoreFailure(code: "migration", message: "安装包中的应用标识或版本不匹配。")
            }
            try runProcess("/usr/bin/codesign", ["--verify", "--deep", "--strict", sourceApp.path],
                           failure: "小灵搜词签名校验失败，请重新下载。")

            let systemApps = URL(fileURLWithPath: "/Applications", isDirectory: true)
            let targetDir: URL
            if manager.isWritableFile(atPath: systemApps.path) {
                targetDir = systemApps
            } else {
                let userApps = manager.homeDirectoryForCurrentUser.appendingPathComponent("Applications", isDirectory: true)
                try manager.createDirectory(at: userApps, withIntermediateDirectories: true)
                targetDir = userApps
            }

            let destination = targetDir.appendingPathComponent("LingLex.app", isDirectory: true)
            let staged = targetDir.appendingPathComponent(".LingLex-install-\(UUID().uuidString).app", isDirectory: true)
            defer { try? manager.removeItem(at: staged) }
            try runProcess("/usr/bin/ditto", [sourceApp.path, staged.path],
                           failure: "无法写入应用程序目录，请检查磁盘空间后重试。")
            if manager.fileExists(atPath: destination.path) {
                try manager.trashItem(at: destination, resultingItemURL: nil)
            }
            try manager.moveItem(at: staged, to: destination)
            return destination
        }.value
    }

    private nonisolated static func runProcess(_ executable: String, _ args: [String], failure: String) throws {
        let p = Process()
        p.executableURL = URL(fileURLWithPath: executable)
        p.arguments = args
        p.standardInput = FileHandle.nullDevice
        p.standardOutput = FileHandle.nullDevice
        p.standardError = FileHandle.nullDevice
        try p.run()
        p.waitUntilExit()
        guard p.terminationStatus == 0 else {
            throw CoreFailure(code: "migration", message: failure)
        }
    }
}

struct SunsetBannerBar: View {
    let onMigrate: () -> Void

    var body: some View {
        HStack(spacing: 10) {
            Text("停更公告")
                .font(.system(size: 11, weight: .bold))
                .foregroundStyle(Palette.deep)
                .padding(.horizontal, 8).padding(.vertical, 2.5)
                .background(Palette.wash, in: Capsule())
                .overlay(Capsule().strokeBorder(Palette.accent.opacity(0.4), lineWidth: 0.8))
            Text("墨墨搜词已停止更新，欢迎迁移至全新重构的「小灵搜词 LingLex」（独立安装不覆盖旧版，本地数据自动继承）")
                .font(.system(size: 12))
                .foregroundStyle(Palette.ink)
                .lineLimit(1)
                .truncationMode(.tail)
            Spacer(minLength: 8)
            Button("一键安装小灵搜词", action: onMigrate)
                .buttonStyle(MemoButtonStyle(accent: true, compact: true))
            Button("前往新官网") {
                if let url = URL(string: LingLexMigrationSource.homepage) { NSWorkspace.shared.open(url) }
            }
            .buttonStyle(PillButtonStyle())
        }
        .padding(.horizontal, 14)
        .padding(.vertical, 6)
        .background(Palette.wash.opacity(0.65))
    }
}

struct SunsetMigrationSheet: View {
    @ObservedObject var model: AppModel
    @ObservedObject var migration: LingLexMigrationManager

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            DialogHeader(title: "停更与迁移公告") { model.sheet = nil }
            VStack(alignment: .leading, spacing: 12) {
                HStack(spacing: 8) {
                    Text("停更公告")
                        .font(.system(size: 11.5, weight: .bold))
                        .foregroundStyle(Color(red: 0.62, green: 0.34, blue: 0.03))
                        .padding(.horizontal, 10).padding(.vertical, 3.5)
                        .background(Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.16), in: Capsule())
                    Text("墨墨搜词 v3.0.0  →  小灵搜词 LingLex")
                        .font(.system(size: 11.5, weight: .semibold))
                        .foregroundStyle(Palette.deep)
                        .padding(.horizontal, 10).padding(.vertical, 3.5)
                        .background(Palette.wash, in: Capsule())
                    Spacer()
                }
                Text("墨墨搜词已停止更新，欢迎迁移至「小灵搜词」")
                    .font(.system(size: 19, weight: .bold))
                    .foregroundStyle(Palette.ink)
                VStack(alignment: .leading, spacing: 6) {
                    Text("• 墨墨搜词（MemoLex）自 v3.0.0 起正式停止功能更新，后续开发已全面迁至全新升级的「小灵搜词（LingLex）」。")
                    Text("• 无需卸载或覆盖墨墨搜词：小灵搜词将作为独立 App 安装到「应用程序」，首次启动会自动完整继承你的本机账号、助记、例句、错题本、查词历史与设置。")
                    Text("• 新官网：https://linglex.bbroot.com  （备用：https://linglex.kicp.fun）")
                }
                .font(.system(size: 12.5))
                .foregroundStyle(Palette.ink.opacity(0.9))
                .lineSpacing(3)
                .padding(12)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Palette.wash.opacity(0.55), in: RoundedRectangle(cornerRadius: 11, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

                HStack(spacing: 10) {
                    Text("下载源").font(.system(size: 12.5, weight: .semibold)).foregroundStyle(Palette.muted)
                    MemoPicker(title: "下载源", selection: $migration.selectedSource, options: LingLexMigrationManager.sourceOptions)
                        .frame(width: 195).disabled(migration.busy)
                    Spacer()
                }

                Text(migration.status)
                    .font(.callout)
                    .foregroundStyle(Palette.ink.opacity(0.9))
                    .fixedSize(horizontal: false, vertical: true)

                if migration.busy {
                    if migration.totalBytes > 0 && migration.receivedBytes > 0 {
                        ProgressView(value: migration.progress).tint(Palette.accent)
                    } else {
                        ProgressView().controlSize(.small)
                    }
                }

                HStack(spacing: 8) {
                    Button("小灵搜词官网") { open(LingLexMigrationSource.homepage) }.buttonStyle(PillButtonStyle())
                    Button("备用官网") { open(LingLexMigrationSource.mirrorHomepage) }.buttonStyle(PillButtonStyle())
                    Button("夸克网盘下载") { open(LingLexMigrationSource.quarkDownload) }.buttonStyle(PillButtonStyle())
                    Spacer()
                }

                Toggle("以后启动墨墨搜词时不再自动弹出此公告（仍可从顶部横幅一键安装）", isOn: $migration.suppressStartup)
                    .font(.system(size: 12))

                Divider().overlay(Palette.border)

                HStack(spacing: 8) {
                    if LingLexMigrationManager.findInstalledLingLexApp() != nil {
                        Button("打开已安装的小灵搜词") { migration.openInstalledLingLex() }
                            .buttonStyle(PillButtonStyle())
                    }
                    Spacer()
                    if migration.busy {
                        Button("取消下载") { migration.cancel() }
                            .buttonStyle(MemoButtonStyle(compact: true))
                    }
                    Button("暂不迁移，继续使用旧版") { model.sheet = nil }
                        .buttonStyle(MemoButtonStyle(compact: true))
                        .keyboardShortcut(.cancelAction)
                    Button("一键自动下载并安装小灵搜词") { migration.startInstall() }
                        .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                        .disabled(migration.busy)
                }
            }
            .padding(20)
        }
        .frame(width: 580)
        .background(Palette.paper)
    }

    private func open(_ address: String) {
        if let url = URL(string: address) { NSWorkspace.shared.open(url) }
    }
}
