import AppKit
import SwiftUI

struct HistoryView: View {
    @ObservedObject var model: AppModel
    @State private var filter = ""
    @State private var selected: Set<String> = []
    private var records: [SearchRecord] { model.history.filter { filter.trimmed.isEmpty || $0.word.localizedCaseInsensitiveContains(filter) } }
    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: "查词历史") { model.sheet = nil }
            VStack(alignment: .leading, spacing: 14) {
                HStack { Text("查词历史").font(.system(size: 23, weight: .semibold)); Spacer(); Text("\(model.history.count) 条记录").foregroundStyle(Palette.muted) }
                VStack(spacing: 10) {
                    HStack(spacing: 8) {
                        Image(systemName: "magnifyingglass").font(.system(size: 12.5)).foregroundStyle(Palette.muted)
                        TextField("筛选单词", text: $filter).textFieldStyle(.plain)
                    }.padding(.horizontal, 10).frame(height: 34).controlSurface()
                    HStack {
                        Button("全选当前结果") { selected = Set(records.map(\.id)) }
                        Button("删除选中") { model.removeHistory(selected); selected = [] }.disabled(selected.isEmpty)
                        Spacer()
                        Button("清空记录") { if confirm("清空查词历史？", "此操作仅删除本机的查词记录。", action: "清空") { model.clearHistory(); selected = [] } }
                    }.buttonStyle(MemoButtonStyle(compact: true))
                }
                .padding(12)
                .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
                List(selection: $selected) {
                    ForEach(records) { record in
                        HStack(spacing: 10) {
                            Button(record.word) { model.sheet = nil; model.lookup(record.word) }
                                .buttonStyle(.plain)
                                .font(.system(size: 14, weight: .semibold))
                                .foregroundStyle(Palette.deep)
                            Spacer()
                            Text(record.date, format: .dateTime.year().month().day().hour().minute())
                                .font(.system(size: 11)).foregroundStyle(Palette.muted)
                            Text("\(record.count) 次")
                                .font(.system(size: 11, weight: .semibold))
                                .foregroundStyle(Palette.deep)
                                .padding(.horizontal, 8).padding(.vertical, 2.5)
                                .background(Palette.wash, in: Capsule())
                        }.padding(.vertical, 6).tag(record.id)
                    }
                }.listStyle(.inset).overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).stroke(Palette.border))
            }.padding(23)
        }.frame(width: 700, height: 570).background(Palette.paper).font(.system(size: 13)).foregroundStyle(Palette.ink).noFocusRing()
    }
}

struct WordListMeaning: View {
    let core: CoreBridge
    let word: String
    let local: String?
    var concealed = false
    var lineByLine = false
    var fontSize: CGFloat? = nil
    let onResolved: (String) -> Void
    @State private var attempt: (word: String, result: J)?

    private var result: J? { attempt?.word == word ? attempt?.result : nil }
    private var wordToLookUp: String? { local == "" && !concealed && result == nil ? word : nil }
    private var display: String {
        if concealed { return "点击查看释义" }
        guard let local else { return "正在读取…" }
        if !local.isEmpty { return local }
        guard let result else { return "正在联网补查…" }
        let meaning = result["meaning"].text
        return meaning.isEmpty ? "暂无释义" : meaning
    }
    private var tooltip: String {
        guard !concealed, local == "", let result, !result["meaning"].text.isEmpty else { return display }
        return [display, result["sourceLabel"].text, result["sourceAttribution"].text]
            .filter { !$0.isEmpty }.joined(separator: "\n")
    }

    var body: some View {
        Group {
            if lineByLine {
                let lines = display.components(separatedBy: "\n")
                VStack(alignment: .leading, spacing: 2) {
                    ForEach(lines.indices, id: \.self) { index in Text(lines[index]).lineLimit(1) }
                }
            } else {
                Text(display).multilineTextAlignment(.leading).fixedSize(horizontal: false, vertical: true)
            }
        }.font(.system(size: fontSize ?? (lineByLine ? 13 : 12)))
            .foregroundStyle(concealed ? Palette.muted : Palette.ink)
            .frame(maxWidth: .infinity, alignment: .leading)
            .help(tooltip)
            .task(id: wordToLookUp) {
                guard let word = wordToLookUp else { return }
                let value = try? await core.request("dictionary.online", ["word": .string(word)], timeout: 60)
                guard !Task.isCancelled else { return }
                attempt = (word, value ?? .null)
                if let meaning = value?["meaning"].text, !meaning.isEmpty { onResolved(meaning) }
            }
    }
}

struct StubbornView: View {
    @ObservedObject var model: AppModel
    @ObservedObject private var preferences: Preferences
    init(model: AppModel) { self.model = model; self.preferences = model.preferences }
    @State private var filter = ""
    @State private var meanings: [String: String] = [:]
    @State private var onlineMeanings: [String: String] = [:]
    @State private var revealed: Set<String> = []
    @State private var practiceSession: (words: [String], persists: Bool)?
    private var visible: [J] { model.stubbornOrder.filter { value in
        let word = value["spelling"].text
        return filter.trimmed.isEmpty || word.localizedCaseInsensitiveContains(filter)
            || meanings[word, default: ""].localizedCaseInsensitiveContains(filter)
            || onlineMeanings[word, default: ""].localizedCaseInsensitiveContains(filter)
    } }
    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: "顽固单词") { model.sheet = nil }
            if let session = practiceSession {
                StubbornFlashcardView(
                    core: model.core,
                    words: session.words,
                    title: "顽固单词 · 卡片自测",
                    savedProgress: session.persists ? model.loadFlashcardProgress() : nil,
                    persistsProgress: session.persists,
                    preferences: model.preferences,
                    onSpeak: { model.speakWord($0, accent: $1) },
                    onSaveProgress: { model.saveFlashcardProgress($0) },
                    onClearProgress: { model.clearFlashcardProgress() },
                    contextItemsByWord: model.contextSentenceMap,
                    onContextReviewed: { id in Task { await model.recordContextReview(id: id) } },
                    onMistakeChanged: { Task { await model.refreshMistakeBook() } }
                ) { self.practiceSession = nil }
                    .padding(23)
            } else {
            VStack(alignment: .leading, spacing: 13) {
                HStack(alignment: .center) {
                    VStack(alignment: .leading, spacing: 5) {
                        Text("顽固单词").font(.system(size: 24, weight: .semibold))
                        Text("\(model.titleAccount) · \(visible.count) 个单词" + (model.showingCachedStubborn ? " · 本地缓存" : ""))
                            .font(.footnote).foregroundStyle(.secondary)
                    }
                    Spacer()
                    Button("卡片自测") {
                        practiceSession = (words: visible.map(\.spellingText), persists: filter.trimmed.isEmpty)
                    }
                        .buttonStyle(MemoButtonStyle(accent: true, compact: true)).disabled(visible.isEmpty)
                    Button(model.stubbornLoading ? "刷新中…" : model.loggedIn ? "刷新" : "账号设置") {
                        if model.loggedIn { Task { await model.refreshStubborn(force: true) } }
                        else { model.openAccountSettings() }
                    }.buttonStyle(MemoButtonStyle(compact: true)).disabled(model.stubbornLoading)
                }
                VStack(spacing: 10) {
                    TextField("筛选单词或释义", text: $filter).inputFrame()
                    HStack(spacing: 10) {
                        Text("排序").foregroundStyle(Palette.muted)
                        MemoPicker(title: "排序", selection: $preferences.stubbornSort,
                                   options: [("review", "复习时间"), ("alphabetical", "字母顺序"), ("random", "随机轮换")])
                            .frame(width: 136).onChange(of: preferences.stubbornSort) { _ in model.reorderStubborn() }
                        if model.preferences.stubbornSort == "alphabetical" { Button(model.preferences.alphabetDescending ? "Z–A" : "A–Z") { model.preferences.alphabetDescending.toggle(); model.reorderStubborn() }.buttonStyle(MemoButtonStyle(compact: true)) }
                        Spacer()
                        Toggle("遮住释义", isOn: $preferences.concealMeanings).toggleStyle(.switch).controlSize(.small).onChange(of: preferences.concealMeanings) { _ in revealed = []; preferences.save() }
                    }
                }
                .padding(12)
                .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
                VStack(spacing: 0) {
                    HStack(spacing: 10) {
                        Text("单词").frame(width: 180, alignment: .leading)
                        Text("释义").padding(.leading, 8)
                        Spacer()
                    }.font(.system(size: 11, weight: .semibold)).foregroundStyle(Palette.muted).padding(.horizontal, 12).frame(height: 32).background(Palette.wash)
                    Divider().overlay(Palette.border)
                    ScrollView {
                        LazyVStack(spacing: 2) { ForEach(visible, id: \.spellingText) { value in
                            let word = value["spelling"].text
                            HStack(alignment: .center, spacing: 10) {
                                Button(word) { model.sheet = nil; model.lookup(word) }.buttonStyle(.plain).font(.system(size: 14, weight: .semibold)).foregroundStyle(Palette.deep).frame(width: 180, alignment: .leading)
                                Button { if model.preferences.concealMeanings { if revealed.contains(word) { revealed.remove(word) } else { revealed.insert(word) } } } label: {
                                    let hidden = model.preferences.concealMeanings && !revealed.contains(word)
                                    WordListMeaning(core: model.core, word: word, local: meanings[word],
                                                    concealed: hidden, lineByLine: true) { onlineMeanings[word] = $0 }
                                        .padding(.horizontal, 8).padding(.vertical, 7)
                                        .background(hidden ? Palette.wash : Color.clear, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                                }.buttonStyle(.plain)
                            }.padding(.horizontal, 12).frame(minHeight: 36)
                        } }
                    }
                }
                .background(Palette.paper)
                .clipShape(RoundedRectangle(cornerRadius: 10, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))
                if model.stubbornLoading { ProgressView().controlSize(.small) }
                Text(stubbornStatus.statusMessage).font(.footnote).foregroundStyle(.secondary)
            }.padding(23)
            }
        }.frame(width: 730, height: min(650, (NSScreen.main?.visibleFrame.height ?? 760) - 60)).background(Palette.paper).foregroundStyle(Palette.ink).font(.system(size: 13)).tint(Palette.deep).noFocusRing()
            .onChange(of: model.activeAccountID) { _ in practiceSession = nil }
            .task { await model.refreshStubborn() }
            .task(id: model.stubbornWords.map { $0["spelling"].text }.joined(separator: "\n")) {
                if let rows = try? await model.core.request("dictionary.batch", ["content": .string(model.stubbornWords.map { $0["spelling"].text }.joined(separator: "\n"))]), !Task.isCancelled {
                    meanings = Dictionary(rows.list.map { ($0["word"].text, $0["meaning"].text) }, uniquingKeysWith: { first, _ in first })
                }
            }
    }
    private var stubbornStatus: String {
        if !model.canBrowseStubborn { return "登录墨墨账号后可查看顽固单词。" }
        if !model.loggedIn { return "可点击缓存中的单词查词。登录墨墨账号后可刷新列表。" }
        if !model.stubbornHint.isEmpty { return model.stubbornHint }
        return "点击单词查词。手机端同步学习数据后可刷新。"
    }
}
extension J { var spellingText: String { self["spelling"].text } }

struct MnemonicView: View {
    @ObservedObject var model: AppModel
    @State private var selected = ""
    @State private var type = "联想"
    @State private var text = ""
    @State private var id = UUID().uuidString
    @State private var cloudID: String?
    @State private var saving = false
    @State private var error = ""
    @State private var previewBreakdowns: [J] = []
    private let types = ["词根词缀", "固定搭配", "辨析", "语法", "联想", "合成", "近反义词", "派生", "词源", "谐音", "串记", "口诀", "扩展", "其他"]
    private var isMorphemeType: Bool { type == "词根词缀" || type == "派生" }
    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: "编辑助记") { model.sheet = nil }
            VStack(alignment: .leading, spacing: 12) {
                Text("\(model.word) · 编辑助记").font(.system(size: 22, weight: .semibold))
                VStack(alignment: .leading, spacing: 10) {
                    MemoPicker(title: "助记", selection: $selected, options: [("", "新建助记")] + model.notes.map { note in
                        (note["id"].text, note["noteType"].text + " · " + String(note["text"].text.prefix(35)))
                    }).onChange(of: selected) { value in load(value) }
                    HStack(spacing: 10) {
                        Text("分类").sectionLabel()
                        MemoPicker(title: "助记分类", selection: $type, options: types.map { ($0, $0) }).frame(width: 170)
                        Spacer()
                        Button("词根词缀速查") { model.openRootAffixGuide() }
                            .buttonStyle(PillButtonStyle())
                            .help("打开零基础词根词缀入门与速查手册")
                    }
                }
                .padding(12)
                .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

                if isMorphemeType {
                    MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                        Button("插入拆解模板") {
                            let template = "前缀-（含义）＋\(model.word)（核心义）→整词理解"
                            text = text.trimmed.isEmpty ? template : text + "\n" + template
                        }.buttonStyle(PillButtonStyle())
                        Button("＋") { text += "＋" }.buttonStyle(PillButtonStyle())
                        Button("（）") { text += "（）" }.buttonStyle(PillButtonStyle())
                        Button("→") { text += "→" }.buttonStyle(PillButtonStyle())
                        Text("写成「部件（意思）＋部件（意思）→整词理解」即可自动生成词根积木")
                            .font(.system(size: 11)).foregroundStyle(Palette.muted)
                    }
                }

                TextEditor(text: $text).font(.system(size: 15)).padding(8).frame(maxWidth: .infinity, maxHeight: .infinity).overlay(RoundedRectangle(cornerRadius: 10).stroke(Palette.border))

                if isMorphemeType {
                    VStack(alignment: .leading, spacing: 4) {
                        if let first = previewBreakdowns.first {
                            MorphemeFlowLayout(spacing: 5, lineSpacing: 5, expandLast: false) {
                                Text("实时预览：").font(.system(size: 11, weight: .semibold)).foregroundStyle(Palette.deep)
                                let parts = first["parts"].list
                                ForEach(Array(parts.enumerated()), id: \.offset) { idx, part in
                                    if idx > 0 {
                                        Text("＋").font(.system(size: 11, weight: .bold)).foregroundStyle(Palette.accent)
                                    }
                                    let role = part["role"].text
                                    let rc = MorphemeRolePalette.colors(for: role)
                                    HStack(spacing: 4) {
                                        Text(part["form"].text).fixedSize().font(.system(size: 11.5, weight: .bold)).foregroundStyle(Palette.deep)
                                        if !role.isEmpty {
                                            Text(role).fixedSize().font(.system(size: 9, weight: .semibold)).foregroundStyle(rc.fg)
                                                .padding(.horizontal, 4).padding(.vertical, 1)
                                                .background(rc.bg, in: RoundedRectangle(cornerRadius: 4, style: .continuous))
                                        }
                                        if !part["meaning"].text.isEmpty {
                                            Text(part["meaning"].text).font(.system(size: 10.5)).foregroundStyle(Palette.muted)
                                        }
                                    }
                                    .padding(.horizontal, 7).padding(.vertical, 2.5)
                                    .background(Palette.wash.opacity(0.75), in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                                }
                                Text("→").font(.system(size: 11, weight: .bold)).foregroundStyle(Palette.accent)
                                Text(first["explanation"].text).font(.system(size: 11.5)).foregroundStyle(Palette.ink)
                            }
                        } else {
                            Text("拆解预览：写成「re-（再次）＋view（看）→回头再看」即可实时预览彩色词根积木")
                                .font(.system(size: 11)).foregroundStyle(Palette.muted)
                        }
                    }
                    .padding(.horizontal, 10).padding(.vertical, 7)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.8))
                }

                Text(error.isEmpty ? "本地保存后离线也能查看；登录后可同步到墨墨。" : error).font(.system(size: 12)).foregroundStyle(error.isEmpty ? Palette.muted : .red)
                HStack(spacing: 8) {
                    Spacer()
                    Button("保存到本地") { Task { await save(cloud: false) } }
                        .buttonStyle(PillButtonStyle(compact: false))
                    Button("同步到墨墨") { Task { await save(cloud: true) } }
                        .buttonStyle(MemoButtonStyle(accent: true))
                        .disabled(!model.loggedIn)
                }.disabled(saving || text.trimmed.isEmpty || text.count > 20000)
            }.padding(21)
        }.frame(width: 710, height: 590).background(Palette.paper).foregroundStyle(Palette.ink).font(.system(size: 13)).noFocusRing()
            .onAppear { if let first = model.notes.first { selected = first["id"].text; load(selected) } }
            .task(id: "\(type)\n\(text)") {
                guard isMorphemeType, !text.trimmed.isEmpty else { previewBreakdowns = []; return }
                try? await Task.sleep(nanoseconds: 140_000_000)
                guard !Task.isCancelled else { return }
                if let res = try? await model.core.request("mnemonic.preview", ["word": .string(model.word), "noteType": .string(type), "text": .string(text)]) {
                    previewBreakdowns = res["breakdowns"].list
                }
            }
    }
    private func load(_ value: String) {
        guard let note = model.notes.first(where: { $0["id"].text == value }) else { id = UUID().uuidString; type = "联想"; text = ""; cloudID = nil; return }
        id = note["id"].text; type = note["noteType"].text; text = note["text"].text; cloudID = note["cloudId"].text.isEmpty ? nil : note["cloudId"].text
    }
    private func save(cloud: Bool) async { saving = true; do { try await model.saveMnemonic(id: id, type: type, text: text, cloud: cloud, cloudID: cloudID); model.sheet = nil } catch { self.error = error.localizedDescription }; saving = false }
}

struct NotebookView: View {
    @ObservedObject var model: AppModel
    @State private var tab = 0
    @State private var original = J.null
    @State private var title = ""
    @State private var brief = ""
    @State private var content = ""
    @State private var rows: [J] = []
    @State private var onlineMeanings: [String: String] = [:]
    @State private var selected: Set<String> = []
    @State private var filter = ""
    @State private var editing = false
    @State private var busy = false
    @State private var error = ""
    @State private var practiceSession: (words: [String], persists: Bool)?
    private var visible: [J] { rows.filter {
        let word = $0["word"].text
        return filter.isEmpty || word.localizedCaseInsensitiveContains(filter) || $0["meaning"].text.localizedCaseInsensitiveContains(filter)
            || onlineMeanings[word, default: ""].localizedCaseInsensitiveContains(filter)
    } }
    private var visibleWords: [String] {
        var seen = Set<String>()
        return visible.compactMap { row -> String? in
            guard !row["isChapter"].flag else { return nil }
            let w = row["word"].text
            return seen.insert(w.lowercased()).inserted ? w : nil
        }
    }
    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: "云词本") { model.sheet = nil }
            if let session = practiceSession {
                let scope = "notepad-" + original["id"].text
                StubbornFlashcardView(
                    core: model.core,
                    words: session.words,
                    title: "\(original["title"].text) · 卡片自测",
                    savedProgress: session.persists ? model.loadFlashcardProgress(scope: scope) : nil,
                    persistsProgress: session.persists,
                    preferences: model.preferences,
                    onSpeak: { model.speakWord($0, accent: $1) },
                    onSaveProgress: { model.saveFlashcardProgress($0, scope: scope) },
                    onClearProgress: { model.clearFlashcardProgress(scope: scope) },
                    contextItemsByWord: model.contextSentenceMap,
                    onContextReviewed: { id in Task { await model.recordContextReview(id: id) } },
                    onMistakeChanged: { Task { await model.refreshMistakeBook() } }
                ) { self.practiceSession = nil }
                    .padding(23)
            } else {
            VStack(alignment: .leading, spacing: 13) {
                HStack(spacing: 8) {
                    Text(original["title"].text).font(.system(size: 23, weight: .semibold))
                    Spacer()
                    Button("卡片自测") {
                        practiceSession = (words: visibleWords, persists: filter.trimmed.isEmpty)
                    }.buttonStyle(MemoButtonStyle(accent: true, compact: true)).disabled(visibleWords.isEmpty)
                    Button("重新载入") { Task { await reload() } }.buttonStyle(MemoButtonStyle(compact: true))
                }
                Picker("", selection: $tab) { Text("单词与释义").tag(0); Text("编辑词本").tag(1) }.pickerStyle(.segmented).labelsHidden()
                if tab == 0 { wordsPage } else { infoPage }
                Text(error).font(.system(size: 12)).foregroundStyle(.red)
            }.padding(23).disabled(busy)
            }
        }.frame(width: 820, height: min(700, (NSScreen.main?.visibleFrame.height ?? 800) - 60)).background(Palette.paper).foregroundStyle(Palette.ink).font(.system(size: 13)).toggleStyle(.checkbox).noFocusRing()
            .task { original = model.selectedPad; applyOriginal(); await describe() }
    }
    private var wordsPage: some View {
        VStack(alignment: .leading, spacing: 11) {
            VStack(spacing: 10) {
                HStack(spacing: 8) {
                    Image(systemName: "magnifyingglass").font(.system(size: 12.5)).foregroundStyle(Palette.muted)
                    TextField("筛选单词或释义", text: $filter).textFieldStyle(.plain)
                }.padding(.horizontal, 10).frame(height: 34).controlSurface()
                HStack {
                    Button("全选当前结果") { selected = Set(visible.filter { !$0["isChapter"].flag }.map { $0["word"].text }) }
                    Button("清除选择") { selected = [] }
                    Button("删除选中") { Task { await removeSelected() } }.disabled(selected.isEmpty)
                    Spacer()
                    Text("已选 \(selected.count) 个").font(.system(size: 11.5, weight: .semibold)).foregroundStyle(Palette.deep)
                        .padding(.horizontal, 9).padding(.vertical, 3)
                        .background(Palette.wash, in: Capsule())
                }.buttonStyle(MemoButtonStyle(compact: true))
            }
            .padding(12)
            .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
            List(selection: $selected) {
                ForEach(Array(visible.enumerated()), id: \.offset) { _, row in
                    if row["isChapter"].flag {
                        Text(row["word"].text).font(.system(size: 12, weight: .semibold)).foregroundStyle(Palette.muted).padding(.vertical, 5)
                    } else {
                        let word = row["word"].text
                        HStack(alignment: .firstTextBaseline, spacing: 14) {
                            Button(word) { model.sheet = nil; model.lookup(word) }
                                .buttonStyle(.plain).font(.system(size: 14, weight: .semibold)).foregroundStyle(Palette.deep).frame(width: 170, alignment: .leading)
                            WordListMeaning(core: model.core, word: word, local: row["meaning"].text) { onlineMeanings[word] = $0 }
                        }.padding(.vertical, 5).tag(word)
                    }
                }
            }.listStyle(.inset).frame(maxHeight: .infinity).overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).stroke(Palette.border))
            DisclosureGroup("添加 / 编辑词条与分组", isExpanded: $editing) {
                VStack(alignment: .leading, spacing: 9) { TextEditor(text: $content).font(.system(size: 13, design: .monospaced)).padding(6).frame(height: 150).overlay(RoundedRectangle(cornerRadius: 8).stroke(Palette.border)); HStack { Text("每行一个词，# 开头为分组。").font(.system(size: 11)).foregroundStyle(Palette.muted); Spacer(); Button("保存词表") { Task { await save(infoOnly: false) } }.buttonStyle(MemoButtonStyle(accent: true, compact: true)) } }.padding(.top, 9)
            }
            Text("按住 ⌘ 多选，按住 ⇧ 连选。").font(.system(size: 11)).foregroundStyle(Palette.muted)
        }
    }
    private var infoPage: some View {
        VStack(alignment: .leading, spacing: 12) {
            SettingsCard(title: "云词本信息") {
                Text("词本名称").sectionLabel(); TextField("名称", text: $title).inputFrame()
                Text("简介").sectionLabel(); TextEditor(text: $brief).font(.system(size: 14)).padding(8).frame(height: 150).overlay(RoundedRectangle(cornerRadius: 8).stroke(Palette.border))
                HStack { Spacer(); Button("保存词本信息") { Task { await save(infoOnly: true) } }.buttonStyle(MemoButtonStyle(accent: true)) }
            }
            Spacer()
        }
    }
    private func applyOriginal() { title = original["title"].text; brief = original["brief"].text; content = original["content"].text; selected = [] }
    private func describe() async { do { rows = try await model.core.request("dictionary.batch", ["content": .string(content)]).list } catch { self.error = error.localizedDescription } }
    private func reload() async { await model.selectNotepad(model.preferences.selectedNotepad); original = model.selectedPad; applyOriginal(); await describe() }
    private func save(infoOnly: Bool) async {
        let text = infoOnly ? original["content"].text : content
        if text.components(separatedBy: .newlines).allSatisfy({ $0.trimmed.isEmpty || $0.trimmed.hasPrefix("#") }) { await removeWhole(); return }
        busy = true
        do { try await model.saveNotebook(original: original, title: infoOnly ? title : original["title"].text, brief: infoOnly ? brief : original["brief"].text, content: text); original = model.selectedPad; applyOriginal(); await describe(); editing = false; error = "" }
        catch { self.error = error.localizedDescription }; busy = false
    }
    private func removeSelected() async {
        guard confirm("删除选中的 \(selected.count) 个单词？", "这些单词将从当前云词本移除。", action: "删除") else { return }
        do { let result = try await model.core.request("notepads.edit", ["content": .string(content), "words": .string(selected.joined(separator: "\n")), "action": .string("remove")]); content = result["content"].text; await save(infoOnly: false) }
        catch { self.error = error.localizedDescription }
    }
    private func removeWhole() async {
        let snapshot = original, account = model.activeAccountID
        guard confirm("删除「\(snapshot["title"].text)」？", "这次编辑会清空词本。确认后将删除整个云词本。", action: "删除词本"),
              account == model.activeAccountID else { return }
        busy = true
        defer { busy = false }
        do { try await model.deleteNotebook(original: snapshot) }
        catch { self.error = error.localizedDescription }
    }
}

@MainActor func confirm(_ title: String, _ message: String, action: String) -> Bool {
    let alert = NSAlert(); alert.messageText = title; alert.informativeText = message; alert.alertStyle = .warning; alert.addButton(withTitle: action); alert.addButton(withTitle: "取消")
    return alert.runModal() == .alertFirstButtonReturn
}

struct ContextSentenceEditorView: View {
    @ObservedObject var model: AppModel
    var body: some View {
        ContextSentenceEditorForm(
            model: model,
            editingItem: model.editingContextSentence,
            initialWord: model.editingContextSentence.flatMap { let w = $0["word"].text.trimmed; return w.isEmpty ? nil : w } ?? model.word,
            allowEditWord: false,
            onClose: { model.sheet = nil }
        )
        .frame(width: 710, height: 590)
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
    }
}

struct ContextSentenceEditorForm: View {
    @ObservedObject var model: AppModel
    var editingItem: J?
    var initialWord: String
    var allowEditWord: Bool = false
    var onClose: () -> Void

    @State private var itemID: String?
    @State private var cloudID: String?
    @State private var origin = "local"
    @State private var targetWord = ""
    @State private var sentence = ""
    @State private var translation = ""
    @State private var source = "自建例句"
    @State private var tagsText = ""
    @State private var saving = false
    @State private var error = ""

    private let quickSources = ["自建例句", "真题例句", "段落翻译", "阅读摘录"]
    private let quickTags = ["考研", "四级", "六级", "高考", "雅思", "托福"]

    private var isEdit: Bool { itemID != nil }
    private var isCloud: Bool { origin == "cloud" && !(cloudID ?? "").isEmpty }
    private var hasUnsyncedEdit: Bool { origin != "cloud" && !(cloudID ?? "").isEmpty }

    private var badgeTitle: String {
        if !isEdit { return "新建例句" }
        if isCloud { return "云端例句" }
        if hasUnsyncedEdit { return "待同步修改" }
        return "本地例句"
    }

    private var bannerHint: String {
        if isCloud { return "已与墨墨云端同步，点击「同步到墨墨」会直接更新云端内容。" }
        if hasUnsyncedEdit { return "本地修改尚未同步，点击「同步到墨墨」即可更新云端例句。" }
        if model.loggedIn { return "支持保存到本地离线自测，或一键同步到墨墨云端（手机端同步可见）。" }
        return "当前未登录墨墨账号，可先保存到本地，登录后随时同步到墨墨云端。"
    }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: isEdit ? "编辑例句" : "添加例句") { onClose() }
            VStack(alignment: .leading, spacing: 12) {
                HStack(alignment: .center, spacing: 10) {
                    let headingWord = targetWord.trimmed.isEmpty ? "" : "\(targetWord.trimmed) · "
                    Text("\(headingWord)\(isEdit ? "编辑例句" : "添加例句")")
                        .font(.system(size: 21, weight: .semibold))
                    Spacer()
                }

                HStack(spacing: 10) {
                    Text(badgeTitle)
                        .font(.system(size: 11, weight: .semibold))
                        .foregroundStyle(hasUnsyncedEdit ? Color(red: 0.65, green: 0.34, blue: 0.03) : Palette.deep)
                        .padding(.horizontal, 8).padding(.vertical, 3)
                        .background(hasUnsyncedEdit ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.16) : Palette.wash, in: Capsule())
                        .overlay(Capsule().strokeBorder(hasUnsyncedEdit ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.35) : Palette.accent.opacity(0.32), lineWidth: 0.8))
                    Text(bannerHint)
                        .font(.system(size: 12))
                        .foregroundStyle(Palette.muted)
                        .fixedSize(horizontal: false, vertical: true)
                    Spacer(minLength: 0)
                }
                .padding(.horizontal, 12).padding(.vertical, 9)
                .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

                if allowEditWord && !isEdit {
                    HStack(spacing: 8) {
                        Text("所属单词 *").font(.system(size: 12, weight: .semibold)).frame(width: 64, alignment: .leading)
                        TextField("输入英文单词或短语", text: $targetWord).inputFrame()
                    }
                }

                VStack(alignment: .leading, spacing: 5) {
                    Text("英文例句 *").font(.system(size: 12, weight: .semibold)).foregroundStyle(Palette.ink)
                    TextEditor(text: $sentence)
                        .font(.system(size: 14.5))
                        .padding(6)
                        .frame(minHeight: 84, maxHeight: 114)
                        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.9))
                }

                VStack(alignment: .leading, spacing: 5) {
                    Text("中文译文").font(.system(size: 12, weight: .semibold)).foregroundStyle(Palette.ink)
                    TextEditor(text: $translation)
                        .font(.system(size: 13.5))
                        .padding(6)
                        .frame(minHeight: 68, maxHeight: 92)
                        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.9))
                }

                VStack(alignment: .leading, spacing: 9) {
                    HStack(spacing: 8) {
                        Text("来源").font(.system(size: 12, weight: .semibold)).frame(width: 34, alignment: .leading)
                        TextField("自建例句", text: $source).inputFrame().frame(width: 170)
                        HStack(spacing: 5) {
                            ForEach(quickSources, id: \.self) { preset in
                                Button(preset) { source = preset }.buttonStyle(PillButtonStyle())
                            }
                        }
                        Spacer(minLength: 0)
                    }
                    HStack(spacing: 8) {
                        Text("标签").font(.system(size: 12, weight: .semibold)).frame(width: 34, alignment: .leading)
                        TextField("逗号或空格分隔", text: $tagsText).inputFrame().frame(width: 170)
                        HStack(spacing: 5) {
                            ForEach(quickTags, id: \.self) { tag in
                                Button(tag) { toggleTag(tag) }.buttonStyle(PillButtonStyle())
                            }
                        }
                        Spacer(minLength: 0)
                    }
                }
                .padding(12)
                .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

                Text(error.isEmpty ? "多个标签可用逗号或空格分隔；本地保存支持离线自测。" : error)
                    .font(.system(size: 12))
                    .foregroundStyle(error.isEmpty ? Palette.muted : .red)
                    .fixedSize(horizontal: false, vertical: true)

                HStack(spacing: 8) {
                    if let editing = editingItem, isEdit {
                        Button(isCloud ? "删除云端与本地例句" : "删除例句") {
                            Task { await deleteItem(editing) }
                        }
                        .buttonStyle(.plain)
                        .font(.system(size: 12, weight: .medium))
                        .foregroundStyle(Color(red: 0.82, green: 0.22, blue: 0.28))
                        .disabled(saving)
                    }
                    Spacer()
                    Button("取消") { onClose() }
                        .buttonStyle(MemoButtonStyle(compact: true))
                        .disabled(saving)
                    Button("保存到本地") { Task { await save(cloud: false) } }
                        .buttonStyle(PillButtonStyle(compact: false))
                        .disabled(saving || targetWord.trimmed.isEmpty || sentence.trimmed.isEmpty || sentence.count > 2000)
                    Button("同步到墨墨") { Task { await save(cloud: true) } }
                        .buttonStyle(MemoButtonStyle(accent: true))
                        .disabled(saving || !model.loggedIn || targetWord.trimmed.isEmpty || sentence.trimmed.isEmpty || sentence.count > 2000)
                        .help(model.loggedIn ? "保存到本地并同步到墨墨账号" : "请先在设置中登录墨墨账号")
                }
            }.padding(22)
        }
        .onAppear { loadInitial() }
    }

    private func loadInitial() {
        guard let item = editingItem else {
            itemID = nil
            cloudID = nil
            origin = "local"
            targetWord = initialWord.trimmed
            sentence = ""
            translation = ""
            source = "自建例句"
            tagsText = ""
            error = ""
            return
        }
        itemID = item["id"].text.isEmpty ? nil : item["id"].text
        cloudID = item["cloudId"].text.isEmpty ? nil : item["cloudId"].text
        origin = item["origin"].text.isEmpty ? "local" : item["origin"].text
        targetWord = item["word"].text.trimmed.isEmpty ? initialWord.trimmed : item["word"].text.trimmed
        sentence = item["sentence"].text
        translation = item["translation"].text
        source = item["source"].text.trimmed.isEmpty ? "自建例句" : item["source"].text
        let tags = item["tags"].list.map(\.text).filter { !$0.isEmpty }
        tagsText = tags.joined(separator: "，")
        error = ""
    }

    private func parsedTags() -> [String] {
        let separators = CharacterSet(charactersIn: ",，、;； \t\n\r")
        var seen = Set<String>()
        var result: [String] = []
        for raw in tagsText.components(separatedBy: separators) {
            let trimmed = raw.trimmed
            guard !trimmed.isEmpty else { continue }
            let key = trimmed.lowercased()
            if seen.insert(key).inserted {
                result.append(String(trimmed.prefix(30)))
                if result.count >= 10 { break }
            }
        }
        return result
    }

    private func toggleTag(_ tag: String) {
        var tags = parsedTags()
        if let idx = tags.firstIndex(where: { $0.caseInsensitiveCompare(tag) == .orderedSame }) {
            tags.remove(at: idx)
        } else if tags.count < 10 {
            tags.append(tag)
        }
        tagsText = tags.joined(separator: "，")
    }

    private func save(cloud: Bool) async {
        let cleanWord = targetWord.trimmed
        guard !cleanWord.isEmpty, cleanWord.count <= 100 else {
            error = "请先填写有效的英文单词。"
            return
        }
        let cleanSentence = sentence.trimmed
        guard !cleanSentence.isEmpty else {
            error = "请先填写英文例句内容。"
            return
        }
        let cleanSource = source.trimmed.isEmpty ? "自建例句" : source.trimmed
        saving = true
        error = ""
        defer { saving = false }
        do {
            try await model.saveContextSentenceEdit(
                word: cleanWord,
                id: itemID,
                sentence: cleanSentence,
                translation: translation.trimmed,
                source: cleanSource,
                tags: parsedTags(),
                cloud: cloud,
                cloudID: cloudID
            )
            onClose()
        } catch {
            self.error = error.localizedDescription
        }
    }

    private func deleteItem(_ item: J) async {
        saving = true
        error = ""
        defer { saving = false }
        do {
            if try await model.deleteContextSentence(item, rethrowOnError: true) {
                onClose()
            }
        } catch {
            self.error = error.localizedDescription
        }
    }
}
