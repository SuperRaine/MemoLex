import AppKit
import Darwin
import Foundation
import SwiftUI

/// The user's own online translation API, kept in the profile's credentials folder
/// (folder 0700, file 0600: only this Mac user can read it). No translation key ships with the app.
enum TranslationAPIFile {
    private static let maximumBytes = 8192
    private static var directory: URL { AppPaths.profile.appendingPathComponent("credentials", isDirectory: true) }
    private static var file: URL { directory.appendingPathComponent("translation-api.json") }

    static func load() -> [String: String]? {
        let descriptor = open(file.path, O_RDONLY | O_NOFOLLOW | O_CLOEXEC)
        guard descriptor >= 0 else { return nil }
        let handle = FileHandle(fileDescriptor: descriptor, closeOnDealloc: true)
        defer { try? handle.close() }
        var info = stat()
        guard fstat(descriptor, &info) == 0, info.st_uid == geteuid(), info.st_mode & 0o077 == 0,
              info.st_size > 0, info.st_size <= maximumBytes,
              let data = try? handle.read(upToCount: maximumBytes),
              let value = try? JSONDecoder().decode([String: String].self, from: data),
              !(value["provider"] ?? "").isEmpty
        else { return nil }
        return value
    }

    static func save(_ value: [String: String]?) throws {
        guard let value, !(value["provider"] ?? "").isEmpty else {
            guard unlink(file.path) == 0 || errno == ENOENT else { throw CredentialStoreError.remove }
            return
        }
        guard let data = try? JSONEncoder().encode(value), data.count <= maximumBytes else { throw CredentialStoreError.save }
        do { try FileManager.default.createDirectory(at: AppPaths.profile, withIntermediateDirectories: true) } catch { throw CredentialStoreError.save }
        guard mkdir(directory.path, 0o700) == 0 || errno == EEXIST else { throw CredentialStoreError.save }
        let temporary = directory.appendingPathComponent("translation-api.\(UUID().uuidString).tmp").path
        let descriptor = open(temporary, O_WRONLY | O_CREAT | O_EXCL | O_NOFOLLOW | O_CLOEXEC, mode_t(0o600))
        guard descriptor >= 0 else { throw CredentialStoreError.save }
        let handle = FileHandle(fileDescriptor: descriptor, closeOnDealloc: true)
        do {
            try handle.write(contentsOf: data); try handle.synchronize(); try handle.close()
            guard rename(temporary, file.path) == 0 else { throw CredentialStoreError.save }
        } catch {
            unlink(temporary)
            throw CredentialStoreError.save
        }
    }
}

extension AppModel {
    /// The update-source names the shared core understands.
    var coreUpdateSource: String {
        switch preferences.updateSource {
        case "cnb": return "cnb"
        case "site": return "site"
        case "gh-proxy": return "ghproxy"
        case "ghfast": return "ghfast"
        case "official": return "github"
        default: return "cnb"
        }
    }

    func wireTranslationEngine() {
        core.onCallback = { [weak self] method, parameters in
            guard let self, method == "offline.translate" else {
                throw CoreFailure(code: "callback", message: "暂时无法完成这项操作，请重试。")
            }
            return try await self.offlineEngine.translate(parameters)
        }
        core.onEvent = { [weak self] name, payload in
            guard let self else { return }
            switch name {
            case "translation.status": if self.translating { self.translationStatus = payload["message"].text }
            case "translation.models.status": self.translationModelStatus = payload["message"].text
            default: break
            }
        }
    }

    func configureTranslation() async {
        let saved = TranslationAPIFile.load()
        let config: J = saved.map { J.object($0.mapValues(J.string)) } ?? .null
        if let state = try? await core.request("translation.configure", ["config": config, "updateSource": .string(coreUpdateSource)]) {
            translationState = state
        }
    }

    func refreshTranslationState() async {
        if let state = try? await core.request("translation.state") { translationState = state }
    }

    func saveTranslationAPI(_ value: [String: String]?) async throws {
        try TranslationAPIFile.save(value)
        await configureTranslation()
    }

    func testTranslationAPI(_ value: [String: String]) async throws -> String {
        try await core.request("translation.test", ["config": .object(value.mapValues(J.string))], timeout: 70)["text"].text
    }

    func downloadChineseToEnglishModel() async {
        translationModelStatus = "正在准备下载…"
        do {
            translationState = try await core.request("translation.models.download", ["updateSource": .string(coreUpdateSource)], timeout: 1800)
            translationModelStatus = "中译英离线模型已下载。"
        } catch { translationModelStatus = error.localizedDescription }
    }

    func removeChineseToEnglishModel() async {
        do {
            translationState = try await core.request("translation.models.remove")
            translationModelStatus = "已删除中译英离线模型。"
        } catch { translationModelStatus = error.localizedDescription }
    }

    func openTranslationSettings() { settingsPage = "翻译"; sheet = .settings }
}

/// The 「翻译」 settings page: the basic offline engine, and the user's own optional online API.
struct TranslationSettingsPage: View {
    @ObservedObject var model: AppModel
    @State private var provider = ""
    @State private var values: [String: String] = [:]
    @State private var status = ""
    @State private var testing = false
    @State private var downloading = false

    private var providers: [J] { model.translationState["providers"].list }
    private var selected: J? { providers.first { $0["id"].text == provider } }
    private var offlineName: String { model.translationState["offlineName"].text.isEmpty ? "基础离线引擎" : model.translationState["offlineName"].text }
    private var hint: String { model.translationState["hint"].text.isEmpty ? "配置在线翻译 API 可获得更佳的长难句质量。" : model.translationState["hint"].text }

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            card(offlineName + "（免费 · 开箱即用）") {
                Text("不联网、不限次数，译文不会离开本机。基于 Firefox 的开源翻译模型（Bergamot）。").foregroundStyle(Palette.muted)
                Text(model.translationState["englishToChinese"].flag ? "英译中：✓ 已内置" : "英译中：模型缺失，请重新安装墨墨搜词。")
                HStack {
                    let ready = model.translationState["chineseToEnglish"].flag
                    let size = model.translationState["chineseToEnglishMegabytes"].integer
                    Text(ready ? "中译英：✓ 已下载" : "中译英：首次使用时自动下载（约 \(size) MB），也可以现在下载。")
                    Spacer()
                    if !model.translationState["chineseToEnglishBundled"].flag {
                        Button(downloading ? "下载中…" : ready ? "删除" : "下载") {
                            Task {
                                downloading = true
                                if ready { await model.removeChineseToEnglishModel() } else { await model.downloadChineseToEnglishModel() }
                                downloading = false
                            }
                        }.buttonStyle(PillButtonStyle()).disabled(downloading)
                    }
                }
                if !model.translationModelStatus.isEmpty { Text(model.translationModelStatus).font(.footnote).foregroundStyle(Palette.muted) }
                Text("💡 " + hint + "在下方填写你自己的免费 API 即可。").font(.system(size: 12.5, weight: .semibold)).foregroundStyle(Palette.deep)
            }
            card("在线翻译 API（可选）") {
                Text("使用你自己申请的免费额度。配置后优先使用在线翻译，在线服务不可用时自动改用\(offlineName)。").foregroundStyle(Palette.muted)
                MemoPicker(title: "翻译服务", selection: $provider,
                           options: [("", "不使用（仅用\(offlineName)）")] + providers.map { ($0["id"].text, $0["name"].text + " · " + $0["quota"].text) })
                    .frame(maxWidth: 420)
                if let info = selected {
                    Text("免费额度：" + info["quota"].text).font(.system(size: 12.5, weight: .semibold)).foregroundStyle(Palette.deep)
                    VStack(alignment: .leading, spacing: 3) {
                        ForEach(Array(info["steps"].list.enumerated()), id: \.offset) { index, step in
                            Text("\(index + 1). " + step.text).fixedSize(horizontal: false, vertical: true)
                        }
                    }.foregroundStyle(Palette.muted)
                    if !info["note"].text.isEmpty { Text(info["note"].text).font(.footnote).foregroundStyle(Palette.muted) }
                    Button(info["signupLabel"].text + " ↗") { if let url = URL(string: info["signupUrl"].text) { NSWorkspace.shared.open(url) } }
                        .buttonStyle(PillButtonStyle()).help(info["signupUrl"].text)
                    ForEach(info["fields"].list.indices, id: \.self) { index in
                        let field = info["fields"].list[index]
                        let id = field["id"].text
                        VStack(alignment: .leading, spacing: 4) {
                            Text(field["label"].text + (field["optional"].flag ? "（可选）" : "")).font(.system(size: 12.5, weight: .medium))
                            Group {
                                if field["secret"].flag { SecureField(field["placeholder"].text, text: binding(id)) }
                                else { TextField(field["placeholder"].text, text: binding(id)) }
                            }.textFieldStyle(.roundedBorder).frame(maxWidth: 420)
                        }
                    }
                } else {
                    Text("当前只使用\(offlineName)。").foregroundStyle(Palette.muted)
                }
                HStack(spacing: 8) {
                    Button("保存") { Task { await save() } }.buttonStyle(MemoButtonStyle(accent: true))
                    if selected != nil {
                        Button(testing ? "测试中…" : "测试连接") { Task { await test() } }.buttonStyle(PillButtonStyle()).disabled(testing)
                    }
                }
                if !status.isEmpty { Text(status).font(.system(size: 12.5)).fixedSize(horizontal: false, vertical: true) }
                Text("密钥只保存在本机，只会发送给你选择的翻译服务。墨墨搜词不内置任何翻译密钥。").font(.footnote).foregroundStyle(Palette.muted)
            }
        }
        .task {
            await model.refreshTranslationState()
            loadSaved()
        }
        .onChange(of: provider) { _ in fillDefaults(); status = "" }
    }

    private func card<Content: View>(_ title: String, @ViewBuilder content: () -> Content) -> some View {
        VStack(alignment: .leading, spacing: 9) {
            Text(title).font(.system(size: 14, weight: .semibold))
            content()
        }
        .font(.system(size: 13))
        .padding(15).frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.wash.opacity(0.45), in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).stroke(Palette.border))
    }

    private func binding(_ id: String) -> Binding<String> {
        Binding(get: { values[id] ?? "" }, set: { values[id] = $0 })
    }

    private func loadSaved() {
        let saved = TranslationAPIFile.load() ?? [:]
        provider = saved["provider"] ?? ""
        values = saved
        fillDefaults()
    }

    private func fillDefaults() {
        guard let info = selected else { return }
        for field in info["fields"].list where (values[field["id"].text] ?? "").isEmpty && !field["default"].text.isEmpty {
            values[field["id"].text] = field["default"].text
        }
    }

    private func draft() -> [String: String]? {
        guard let info = selected else { return nil }
        var result = ["provider": provider]
        for field in info["fields"].list { result[field["id"].text] = (values[field["id"].text] ?? "").trimmingCharacters(in: .whitespacesAndNewlines) }
        return result
    }

    private func missingRequired(_ value: [String: String]) -> Bool {
        guard let info = selected else { return false }
        return info["fields"].list.contains { !$0["optional"].flag && (value[$0["id"].text] ?? "").isEmpty }
    }

    private func save() async {
        let value = draft()
        if let value, missingRequired(value) { status = "请先填写必填项。"; return }
        do {
            try await model.saveTranslationAPI(value)
            status = value == nil ? "已关闭在线翻译，之后只使用\(offlineName)。" : "✓ 已保存。之后的翻译会优先使用\(selected?["name"].text ?? "在线翻译")。"
        } catch { status = error.localizedDescription }
    }

    private func test() async {
        guard let value = draft() else { return }
        if missingRequired(value) { status = "请先填写必填项。"; return }
        testing = true; status = "正在测试…"
        do { status = "✓ 连接成功。测试译文：" + (try await model.testTranslationAPI(value)) }
        catch { status = "✗ " + error.localizedDescription }
        testing = false
    }
}
