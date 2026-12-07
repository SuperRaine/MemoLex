import AppKit
import SwiftUI

/// Standalone 「我的形近词」 sheet: manage personal look-alike groups (2–20 words, manual add,
/// quick-pick look-alikes & derivatives, edit, search, filter, highlighted letter diffs, 形近区分),
/// browse the 440 common look-alike groups, and launch look-alike quizzes.
/// Shared wording comes from the core (UserConfusionText).
struct MyConfusionsSheet: View {
    private enum TabKind { case mine, common }
    private static let maxGroupSize = 20
    private static let maxMineChoices = 7
    private static let initialSimilarShown = 12
    private static let initialDerivShown = 10
    private static let levelFilters: [(key: String, label: String)] = [
        ("critical", "极易错"),
        ("veryhigh", "高频易错"),
        ("high", "重点易错"),
        ("medium", "待巩固"),
        ("low", "快掌握"),
        ("untested", "未抽测"),
        ("mastered", "已掌握")
    ]

    @ObservedObject var model: AppModel
    @ObservedObject private var preferences: Preferences
    @State private var list: J = .null
    @State private var commonGroups: [J] = []
    @State private var activeTab: TabKind = .mine
    @State private var selectedLevels: Set<String> = []
    @State private var filterText = ""
    @State private var appliedFilter = ""
    @State private var showAddPanel = false
    @State private var editingGroupKey: String? = nil
    @State private var draftWords: [String] = []
    @State private var draftInput = ""
    @State private var inputPreview = ""
    @State private var inputPreviewFound = true
    @State private var quickSuggestions: [J] = []
    @State private var similarExpanded = false
    @State private var derivExpanded = false
    @State private var loadingSuggestions = false
    @State private var addError = ""
    @State private var status = ""
    @State private var launchingQuiz = false
    @FocusState private var inputFocused: Bool

    private let limitChoices = [5, 10, 15, 20, 30, 0]

    init(model: AppModel) {
        self.model = model
        self.preferences = model.preferences
    }

    private var text: J { list["text"] }
    private var pairs: [J] { list["pairs"].list }
    private var commonCount: Int { max(commonGroups.count, list["commonCount"].integer) }

    private var highWeightCount: Int { pairs.filter { $0["weight"].integer >= 6 }.count }
    private var mediumWeightCount: Int { pairs.filter { let w = $0["weight"].integer; return w >= 3 && w < 6 }.count }
    private var untestedCount: Int { pairs.filter { $0["isUntested"].flag }.count }

    private var composerSeedWords: [String] {
        var seeds = draftWords
        for tok in splitInputTokens(draftInput) where tok.count >= 2 && isValidWordToken(tok) {
            if !seeds.contains(where: { $0.caseInsensitiveCompare(tok) == .orderedSame }) {
                seeds.append(tok)
            }
        }
        return seeds
    }

    private var suggestionQueryKey: String {
        "\(showAddPanel ? "1" : "0")|\(draftWords.joined(separator: ","))|\(draftInput.trimmed)"
    }

    private func levelCount(_ key: String) -> Int {
        pairs.filter { pairLevelKey($0) == key }.count
    }

    private func pairLevelKey(_ pair: J) -> String {
        let key = pair["levelKey"].text
        return key.isEmpty ? "untested" : key
    }

    private func pairWords(_ pair: J) -> [String] {
        let listed = pair["words"].list.map(\.text).filter { !$0.isEmpty }
        if listed.count >= 2 { return listed }
        return [pair["a"].text, pair["b"].text].filter { !$0.isEmpty }
    }

    private var levelFilteredMinePairs: [J] {
        guard !selectedLevels.isEmpty else { return pairs }
        return pairs.filter { selectedLevels.contains(pairLevelKey($0)) }
    }

    /// Display order only: quizzes still pick by weight. The core sends pairs in priority order.
    private var sortedMinePairs: [J] {
        let result = levelFilteredMinePairs
        guard preferences.myConfusionsSortNewest else { return result }
        return result.enumerated().sorted { lhs, rhs in
            let a = lhs.element["addedAt"].doubleValue, b = rhs.element["addedAt"].doubleValue
            return a != b ? a > b : lhs.offset < rhs.offset
        }.map(\.element)
    }

    private var shownPairs: [J] {
        let result = sortedMinePairs
        let query = appliedFilter.trimmed
        guard !query.isEmpty else { return result }
        return result.filter { pair in
            if pairWords(pair).contains(where: { $0.localizedCaseInsensitiveContains(query) }) { return true }
            if pair["members"].list.contains(where: {
                $0["word"].text.localizedCaseInsensitiveContains(query)
                    || $0["meaning"].text.localizedCaseInsensitiveContains(query)
            }) { return true }
            return pair["meaningA"].text.localizedCaseInsensitiveContains(query)
                || pair["meaningB"].text.localizedCaseInsensitiveContains(query)
        }
    }

    private var shownCommonGroups: [J] {
        let query = appliedFilter.trimmed
        guard !query.isEmpty else { return commonGroups }
        return commonGroups.filter { group in
            if group["sharedAnchor"].text.localizedCaseInsensitiveContains(query) { return true }
            return group["members"].list.contains {
                $0["word"].text.localizedCaseInsensitiveContains(query)
                    || $0["meaning"].text.localizedCaseInsensitiveContains(query)
                    || $0["hook"].text.localizedCaseInsensitiveContains(query)
            }
        }
    }

    private var targetQuizMinePairs: [J] {
        activeTab == .mine ? shownPairs : levelFilteredMinePairs
    }

    private var availableTodayPairs: [J] {
        targetQuizMinePairs.filter { !$0["testedToday"].flag }
    }

    private var allDoneToday: Bool {
        !targetQuizMinePairs.isEmpty && availableTodayPairs.isEmpty
    }

    private var quizButtonTitle: String {
        if launchingQuiz { return "正在出题…" }
        if pairs.isEmpty { return text["quizMineButton"].text }
        if targetQuizMinePairs.isEmpty { return "\(text["quizMineButton"].text) (0)" }
        if allDoneToday { return "今日已测完" }
        let limit = preferences.confusionQuizLimit
        let planned = limit > 0 ? min(limit, availableTodayPairs.count) : availableTodayPairs.count
        return "\(text["quizMineButton"].text) (\(planned))"
    }

    private var quizButtonDisabled: Bool {
        launchingQuiz || availableTodayPairs.isEmpty
    }

    private var quizButtonHelp: String {
        if pairs.isEmpty { return "抽测仅涉及已加入的形近词，请先添加或在「常用形近词」中整组加入" }
        if targetQuizMinePairs.isEmpty { return "当前所选范围中没有符合条件的形近词组，请勾选其他分类或点击「全部」" }
        if allDoneToday { return "当前所选范围的形近词组今天已全部抽测过，同一天内不重复抽取，明天会自动恢复" }
        return "仅抽测已加入「我的形近词」的词组（每组 1 题、单题至多 7 个选项，超 7 词优先抽高权重词，当天做过的不重复抽）"
    }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: text["listTitle"].text) { model.sheet = nil }
            VStack(alignment: .leading, spacing: 11) {
                headerRow
                if showAddPanel {
                    groupComposerPanel
                }
                toolbarCard
                listContent
                if !status.isEmpty {
                    Text(status)
                        .font(.system(size: 11.5))
                        .foregroundStyle(Palette.muted)
                }
            }
            .padding(22)
        }
        .frame(width: 800, height: min(700, max(540, (NSScreen.main?.visibleFrame.height ?? 760) - 60)))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .task {
            await load()
            await loadCommonGroups()
        }
        .onChange(of: model.myConfusionPairCount) { _ in
            Task { await load() }
        }
    }

    private var headerRow: some View {
        HStack(alignment: .center, spacing: 10) {
            VStack(alignment: .leading, spacing: 3) {
                Text(text["listTitle"].text).font(.system(size: 21, weight: .bold))
                Text(headerSummary)
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.muted)
            }
            Spacer(minLength: 8)
            Button(text["addPairButton"].text) {
                if showAddPanel && editingGroupKey == nil {
                    closeComposer()
                } else {
                    openComposer()
                }
            }
            .buttonStyle(PillButtonStyle())
            .help("手动创建形近词组，支持快捷选择形近词与派生词入组")

            Button(quizButtonTitle) {
                Task { await launchCurrentQuiz() }
            }
            .buttonStyle(MemoButtonStyle(accent: true, compact: true))
            .disabled(quizButtonDisabled)
            .help(quizButtonHelp)
        }
    }

    private var headerSummary: String {
        if pairs.isEmpty {
            return "还没有收藏形近词组 · 可直接添加或浏览 \(commonCount) 组\(text["commonTab"].text)"
        }
        let countLabel = text["listCount"].text.replacingOccurrences(of: "{count}", with: "\(pairs.count)")
        var parts = [countLabel]
        if highWeightCount > 0 { parts.append("重点易错 \(highWeightCount)") }
        if mediumWeightCount > 0 { parts.append("待巩固 \(mediumWeightCount)") }
        if untestedCount > 0 { parts.append("未抽测 \(untestedCount)") }
        parts.append("\(text["commonTab"].text) \(commonCount) 组")
        return parts.joined(separator: " · ")
    }

    private var groupComposerPanel: some View {
        let similarItems = quickSuggestions.filter { $0["sourceTag"].text == "形近" }
        let derivativeItems = quickSuggestions.filter { $0["sourceTag"].text == "派生" }

        return VStack(alignment: .leading, spacing: 8) {
            Text(editingGroupKey == nil
                 ? "创建形近词组（支持 2–20 个易混词；可从下方快捷选择形近词与派生词入组）"
                 : "编辑形近词组（保留当前掌握进度；可继续快捷选择形近词或派生词入组）")
                .font(.system(size: 12, weight: .semibold))
                .foregroundStyle(Palette.deep)

            HStack(spacing: 8) {
                TextField("输入英文单词（支持空格或逗号分隔多个），回车加入本组…", text: $draftInput)
                    .textFieldStyle(.plain)
                    .padding(.horizontal, 10).frame(height: 32)
                    .controlSurface()
                    .focused($inputFocused)
                    .onSubmit {
                        if draftInput.trimmed.isEmpty && draftWords.count >= 2 {
                            Task { await submitGroup() }
                        } else {
                            _ = commitInputWords(showError: true)
                        }
                    }

                Button("＋ 入组") {
                    _ = commitInputWords(showError: true)
                    inputFocused = true
                }
                .buttonStyle(PillButtonStyle())
                .help("把输入框里的单词加入下方词组")

                Button(editingGroupKey == nil ? "确认加入" : "保存修改") {
                    Task { await submitGroup() }
                }
                .buttonStyle(MemoButtonStyle(accent: true, compact: true))

                Button("收起") {
                    closeComposer()
                }
                .buttonStyle(PillButtonStyle())
            }

            if !inputPreview.isEmpty {
                Text(inputPreview)
                    .font(.system(size: 11.5))
                    .foregroundStyle(inputPreviewFound ? Palette.muted : Color(red: 0.72, green: 0.42, blue: 0.04))
                    .fixedSize(horizontal: false, vertical: true)
            }

            if !draftWords.isEmpty {
                MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                    ForEach(draftWords, id: \.self) { word in
                        Button {
                            draftWords.removeAll { $0.caseInsensitiveCompare(word) == .orderedSame }
                            addError = ""
                        } label: {
                            HStack(spacing: 4) {
                                Text(word)
                                    .font(.system(size: 12, weight: .semibold))
                                    .foregroundStyle(Palette.deep)
                                Text("×")
                                    .font(.system(size: 12, weight: .bold))
                                    .foregroundStyle(Palette.muted)
                            }
                            .padding(.horizontal, 9).padding(.vertical, 3.5)
                            .background(Palette.wash, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(Palette.accent.opacity(0.6), lineWidth: 0.85))
                        }
                        .buttonStyle(.plain)
                        .help("点击将 \(word) 移出本组")
                    }

                    Text(draftWords.count > Self.maxMineChoices
                         ? "已选 \(draftWords.count) 词（抽测单题至多显示 \(Self.maxMineChoices) 个高权重词）"
                         : "已选 \(draftWords.count) 词")
                        .font(.system(size: 11))
                        .foregroundStyle(draftWords.count > Self.maxMineChoices ? Palette.deep : Palette.muted)
                        .padding(.vertical, 4)
                }
            }

            if !composerSeedWords.isEmpty {
                VStack(alignment: .leading, spacing: 6) {
                    Text("快捷选择形近词入组（点击直接加入，含形近词与派生词）")
                        .font(.system(size: 11, weight: .semibold))
                        .foregroundStyle(Palette.deep)

                    if loadingSuggestions && quickSuggestions.isEmpty {
                        Text("正在联想形近词与派生词…")
                            .font(.system(size: 11.5))
                            .foregroundStyle(Palette.muted)
                    } else if similarItems.isEmpty && derivativeItems.isEmpty {
                        Text("暂未找到更多可联想的形近词或派生词，可继续手动输入单词加入。")
                            .font(.system(size: 11.5))
                            .foregroundStyle(Palette.muted)
                    } else {
                        VStack(alignment: .leading, spacing: 6) {
                            if !similarItems.isEmpty {
                                quickSuggestionRow(
                                    label: "形近词",
                                    items: similarItems,
                                    isDerivative: false,
                                    expanded: similarExpanded,
                                    initialLimit: Self.initialSimilarShown,
                                    onToggleExpand: { similarExpanded.toggle() }
                                )
                            }
                            if !derivativeItems.isEmpty {
                                quickSuggestionRow(
                                    label: "派生词",
                                    items: derivativeItems,
                                    isDerivative: true,
                                    expanded: derivExpanded,
                                    initialLimit: Self.initialDerivShown,
                                    onToggleExpand: { derivExpanded.toggle() }
                                )
                            }
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)
                    }
                }
                .padding(.horizontal, 10).padding(.vertical, 8)
                .background(Palette.paper, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.75))
            }

            if !addError.isEmpty {
                Text(addError)
                    .font(.system(size: 11.5, weight: .medium))
                    .foregroundStyle(Color(red: 0.78, green: 0.16, blue: 0.26))
            }
        }
        .padding(13)
        .background(Palette.wash.opacity(0.55), in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.accent.opacity(0.32), lineWidth: 0.85))
        .task(id: suggestionQueryKey) {
            await refreshPreviewAndSuggestions()
        }
    }

    private func quickSuggestionRow(
        label: String,
        items: [J],
        isDerivative: Bool,
        expanded: Bool,
        initialLimit: Int,
        onToggleExpand: @escaping () -> Void
    ) -> some View {
        let shownItems = expanded || items.count <= initialLimit ? items : Array(items.prefix(initialLimit))
        let remaining = items.count - shownItems.count
        let badgeFg = isDerivative
            ? Color(red: 0.43, green: 0.16, blue: 0.85)
            : Color(red: 0.04, green: 0.45, blue: 0.68)
        let badgeBg = isDerivative
            ? Color(red: 0.43, green: 0.16, blue: 0.85).opacity(0.12)
            : Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.13)
        let badgeBorder = isDerivative
            ? Color(red: 0.43, green: 0.16, blue: 0.85).opacity(0.35)
            : Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.38)

        return HStack(alignment: .top, spacing: 8) {
            Text(label)
                .font(.system(size: 10.5, weight: .semibold))
                .foregroundStyle(badgeFg)
                .padding(.horizontal, 6).padding(.vertical, 2.5)
                .background(badgeBg, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 6, style: .continuous).strokeBorder(badgeBorder, lineWidth: 0.7))
                .padding(.top, 2)

            MorphemeFlowLayout(spacing: 5, lineSpacing: 5, expandLast: false) {
                ForEach(Array(shownItems.enumerated()), id: \.offset) { _, cand in
                    let word = cand["word"].text
                    let meaning = cand["meaning"].text
                    let shortM = shortTagMeaning(meaning)
                    Button {
                        quickPickWord(word)
                    } label: {
                        HStack(spacing: 3) {
                            Text("＋ \(word)")
                                .font(.system(size: 11.5, weight: .semibold))
                                .foregroundStyle(Palette.ink)
                            if !shortM.isEmpty {
                                Text("· \(shortM)")
                                    .font(.system(size: 10.5))
                                    .foregroundStyle(Palette.muted)
                            }
                        }
                        .padding(.horizontal, 8).padding(.vertical, 3)
                        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.75))
                    }
                    .buttonStyle(.plain)
                    .help("\(word)（\(label)）：\(meaning)\n点击加入本组")
                }

                if items.count > initialLimit {
                    Button(expanded ? "收起部分" : "展开更多 (+\(remaining))") {
                        onToggleExpand()
                    }
                    .buttonStyle(.plain)
                    .font(.system(size: 11, weight: .semibold))
                    .foregroundStyle(Palette.deep)
                    .padding(.horizontal, 8).padding(.vertical, 3)
                    .background(Palette.wash, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(Palette.accent.opacity(0.6), lineWidth: 0.8))
                    .help(expanded ? "收起多余的\(label)" : "展开剩余 \(remaining) 个\(label)")
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    private var toolbarCard: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack(spacing: 4) {
                tabButton(.mine, title: "\(text["listTitle"].text) (\(pairs.count))")
                tabButton(.common, title: "\(text["commonTab"].text) (\(commonCount))")
            }
            .padding(3)
            .background(Palette.paper, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

            Text(activeTab == .mine ? text["listIntro"].text : text["commonIntro"].text)
                .font(.system(size: 11.5))
                .foregroundStyle(Palette.deep)
                .fixedSize(horizontal: false, vertical: true)

            HStack(spacing: 8) {
                HStack(spacing: 8) {
                    Image(systemName: "magnifyingglass").font(.system(size: 12.5)).foregroundStyle(Palette.muted)
                    TextField(text["listSearch"].text + "…", text: $filterText).textFieldStyle(.plain)
                }
                .padding(.horizontal, 10)
                .frame(height: 32)
                .controlSurface()
                .task(id: filterText) {
                    if !filterText.isEmpty { try? await Task.sleep(nanoseconds: 220_000_000) }
                    if !Task.isCancelled { appliedFilter = filterText }
                }

                if activeTab == .mine {
                    Picker("排序", selection: $preferences.myConfusionsSortNewest) {
                        Text("按易错程度").tag(false)
                        Text("最新加入").tag(true)
                    }
                    .pickerStyle(.menu)
                    .fixedSize()
                    .help("「我的形近词」列表的排列顺序（只影响显示，抽测仍按权重优先出题）")
                    .onChange(of: preferences.myConfusionsSortNewest) { _ in preferences.save() }
                }

                Picker("每次抽测", selection: $preferences.confusionQuizLimit) {
                    ForEach(limitChoices, id: \.self) { n in
                        Text(n == 0 ? "全部" : "\(n) 题").tag(n)
                    }
                }
                .pickerStyle(.menu)
                .fixedSize()
                .help("每次形近词抽测的题目数量上限（每组出 1 题）")
            }

            if activeTab == .mine {
                MorphemeFlowLayout(spacing: 5, lineSpacing: 5, expandLast: false) {
                    Text("抽测范围（可多选）")
                        .font(.system(size: 11))
                        .foregroundStyle(Palette.muted)
                        .padding(.vertical, 4)
                        .padding(.trailing, 2)
                    allLevelFilterChip
                    ForEach(Self.levelFilters, id: \.key) { item in
                        levelFilterChip(key: item.key, label: item.label, count: levelCount(item.key))
                    }
                }
            }
        }
        .padding(11)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private var listContent: some View {
        ScrollView {
            if activeTab == .mine {
                if list != .null && shownPairs.isEmpty {
                    emptyMineState
                } else {
                    LazyVStack(alignment: .leading, spacing: 8) {
                        ForEach(Array(shownPairs.enumerated()), id: \.offset) { index, pair in
                            mineCard(pair)
                                .hoverOutline()
                                .staggeredAppear(index)
                        }
                    }
                    .padding(.trailing, 4)
                }
            } else {
                if shownCommonGroups.isEmpty {
                    Text(text["listNoMatch"].text)
                        .font(.system(size: 12.5))
                        .foregroundStyle(Palette.muted)
                        .frame(maxWidth: .infinity)
                        .padding(.top, 30)
                } else {
                    LazyVStack(alignment: .leading, spacing: 9) {
                        ForEach(Array(shownCommonGroups.enumerated()), id: \.offset) { index, group in
                            commonGroupCard(group)
                                .hoverOutline()
                                .staggeredAppear(index)
                        }
                    }
                    .padding(.trailing, 4)
                }
            }
        }
    }

    private var emptyMineState: some View {
        VStack(spacing: 8) {
            Text(pairs.isEmpty ? "还没有收藏形近词组" : text["listNoMatch"].text)
                .font(.system(size: 15, weight: .semibold))
            Text(pairs.isEmpty ? text["listEmpty"].text : "可以清空筛选词或切换上方子筛选查看其他词组。")
                .font(.system(size: 12))
                .foregroundStyle(Palette.muted)
                .multilineTextAlignment(.center)
                .frame(maxWidth: 500)
            if pairs.isEmpty {
                HStack(spacing: 8) {
                    Button(text["addPairButton"].text) {
                        openComposer()
                    }
                    .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                    Button("浏览\(text["commonTab"].text)") { activeTab = .common }
                        .buttonStyle(PillButtonStyle())
                }
                .padding(.top, 6)
            }
        }
        .padding(.vertical, 30)
        .padding(.horizontal, 24)
        .frame(maxWidth: .infinity)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func levelPalette(_ key: String) -> (bg: Color, border: Color, fg: Color) {
        switch key {
        case "critical":
            return (
                Color(red: 0.78, green: 0.12, blue: 0.42).opacity(0.16),
                Color(red: 0.78, green: 0.12, blue: 0.42).opacity(0.46),
                Color(red: 0.62, green: 0.09, blue: 0.30)
            )
        case "veryhigh":
            return (
                Color(red: 0.88, green: 0.28, blue: 0.12).opacity(0.15),
                Color(red: 0.88, green: 0.28, blue: 0.12).opacity(0.44),
                Color(red: 0.72, green: 0.17, blue: 0.06)
            )
        case "high":
            return (
                Color(red: 0.90, green: 0.22, blue: 0.32).opacity(0.14),
                Color(red: 0.90, green: 0.22, blue: 0.32).opacity(0.42),
                Color(red: 0.76, green: 0.14, blue: 0.24)
            )
        case "medium":
            return (
                Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.14),
                Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.42),
                Color(red: 0.68, green: 0.36, blue: 0.04)
            )
        case "low":
            return (
                Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.14),
                Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.42),
                Color(red: 0.04, green: 0.45, blue: 0.68)
            )
        case "mastered":
            return (
                Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14),
                Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.42),
                Color(red: 0.05, green: 0.56, blue: 0.36)
            )
        default:
            return (Palette.paper, Palette.border, Palette.muted)
        }
    }

    private func weightLevelTag(_ weight: Int) -> (key: String, label: String)? {
        if weight >= 12 { return ("critical", "极易错") }
        if weight >= 9 { return ("veryhigh", "高频易错") }
        if weight >= 6 { return ("high", "重点易错") }
        if weight >= 3 { return ("medium", "待巩固") }
        return nil
    }

    private func mineCard(_ pair: J) -> some View {
        let a = pair["a"].text, b = pair["b"].text
        let words = pairWords(pair)
        let isMultiWord = pair["isMultiWord"].flag || words.count > 2
        let groupKey = pair["groupKey"].text
        let members = pair["members"].list
        let spansA = pair["spansA"].list.isEmpty ? [J.object(["text": .string(a), "highlight": .bool(false)])] : pair["spansA"].list
        let spansB = pair["spansB"].list.isEmpty ? [J.object(["text": .string(b), "highlight": .bool(false)])] : pair["spansB"].list
        let levelKey = pair["levelKey"].text
        let levelLabel = pair["levelLabel"].text.isEmpty ? "未抽测" : pair["levelLabel"].text
        let levelTip = pair["levelTip"].text
        let statsLabel = pair["statsLabel"].text
        let colors = levelPalette(levelKey)

        return VStack(alignment: .leading, spacing: 7) {
            // Top row: [level badge] [stats] [今日已测] [N 词] [date] ... [编辑] [形近区分] [移除]
            HStack(alignment: .center, spacing: 6) {
                Text(levelLabel)
                    .font(.system(size: 11, weight: levelKey == "untested" ? .semibold : .bold))
                    .foregroundStyle(colors.fg)
                    .padding(.horizontal, 8).padding(.vertical, 3)
                    .background(colors.bg, in: Capsule())
                    .overlay(Capsule().strokeBorder(colors.border, lineWidth: 0.85))
                    .help(levelTip)

                if !statsLabel.isEmpty {
                    Text(statsLabel)
                        .font(.system(size: 10.5))
                        .foregroundStyle(Palette.muted)
                        .padding(.horizontal, 7).padding(.vertical, 2)
                        .background(Palette.paper, in: Capsule())
                        .overlay(Capsule().strokeBorder(Palette.border, lineWidth: 0.7))
                }

                if pair["testedToday"].flag {
                    Text("今日已测")
                        .font(.system(size: 10.5))
                        .foregroundStyle(Color(red: 0.05, green: 0.56, blue: 0.36))
                        .padding(.horizontal, 7).padding(.vertical, 2)
                        .background(Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14), in: Capsule())
                        .overlay(Capsule().strokeBorder(Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.42), lineWidth: 0.7))
                        .help("今天已抽测过，同一天内不会重复抽取，明天自动恢复")
                }

                if isMultiWord {
                    Text("\(words.count) 词")
                        .font(.system(size: 10.5, weight: .semibold))
                        .foregroundStyle(Color(red: 0.04, green: 0.45, blue: 0.68))
                        .padding(.horizontal, 7).padding(.vertical, 2)
                        .background(Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.14), in: Capsule())
                        .overlay(Capsule().strokeBorder(Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.42), lineWidth: 0.7))
                        .help(words.count > Self.maxMineChoices
                              ? "共 \(words.count) 词；抽测时从本组抽题，单题至多 \(Self.maxMineChoices) 个选项，优先选高权重词"
                              : "共 \(words.count) 词；抽测时从本组内抽题并作为选项")
                }

                Text(pair["added"].text)
                    .font(.system(size: 11))
                    .foregroundStyle(Palette.muted)

                Spacer(minLength: 4)

                Button("编辑") {
                    openComposer(editing: pair)
                }
                .buttonStyle(PillButtonStyle())
                .help("编辑此形近词组，支持快捷选择形近词或派生词入组")

                Button(text["compare"].text) {
                    model.sheet = nil
                    model.openWordContrast(word: a, mode: "similar", focusWord: b)
                }
                .buttonStyle(PillButtonStyle())

                Button(text["remove"].text) {
                    Task {
                        if !groupKey.isEmpty {
                            _ = try? await model.core.request("confusion.removeGroup", ["groupKey": .string(groupKey)])
                        } else {
                            _ = try? await model.core.request("confusion.remove", ["a": .string(a), "b": .string(b)])
                        }
                        if editingGroupKey == groupKey && !groupKey.isEmpty {
                            closeComposer()
                        }
                        status = "已从我的形近词移除 \(formatGroupPreview(words))。"
                        await load()
                        await loadCommonGroups()
                        await model.refreshMyConfusionCount()
                    }
                }
                .buttonStyle(.plain)
                .font(.system(size: 11))
                .foregroundStyle(Palette.muted)
                .help("从\(text["listTitle"].text)中移除此词组")
            }

            if !isMultiWord {
                HStack(alignment: .top, spacing: 12) {
                    highlightedWordBlock(a, spans: spansA, meaning: pair["meaningA"].text, isTarget: true)
                    Text("↔")
                        .font(.system(size: 14, weight: .semibold))
                        .foregroundStyle(Palette.muted)
                        .padding(.top, 2)
                    highlightedWordBlock(b, spans: spansB, meaning: pair["meaningB"].text, isTarget: false)
                }
            } else {
                LazyVGrid(columns: [GridItem(.flexible(), spacing: 8), GridItem(.flexible(), spacing: 8)], spacing: 6) {
                    ForEach(Array(members.enumerated()), id: \.offset) { idx, member in
                        let w = member["word"].text
                        let spans = member["spans"].list.isEmpty
                            ? [J.object(["text": .string(w), "highlight": .bool(false)])]
                            : member["spans"].list
                        let meaning = member["meaning"].text
                        let memberWeight = member["weight"].integer
                        VStack(alignment: .leading, spacing: 2) {
                            HStack(alignment: .center, spacing: 6) {
                                Button {
                                    model.sheet = nil
                                    model.lookup(w)
                                } label: {
                                    HighlightedLettersView(spans: spans, isTarget: false, fontSize: 15)
                                }
                                .buttonStyle(.plain)
                                .help("查 \(w)")
                                Spacer(minLength: 2)
                                if let tag = weightLevelTag(memberWeight) {
                                    let p = levelPalette(tag.key)
                                    Text(tag.label)
                                        .font(.system(size: 9.5, weight: .semibold))
                                        .foregroundStyle(p.fg)
                                        .padding(.horizontal, 5).padding(.vertical, 1.5)
                                        .background(p.bg, in: RoundedRectangle(cornerRadius: 5, style: .continuous))
                                        .overlay(RoundedRectangle(cornerRadius: 5, style: .continuous).strokeBorder(p.border, lineWidth: 0.7))
                                }
                            }
                            if !meaning.isEmpty {
                                Text(meaning)
                                    .font(.system(size: 11.5))
                                    .foregroundStyle(Palette.ink)
                                    .lineLimit(2)
                                    .fixedSize(horizontal: false, vertical: true)
                            }
                        }
                        .padding(.horizontal, 9).padding(.vertical, 6)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border.opacity(0.8), lineWidth: 0.7))
                    }
                }
            }
        }
        .padding(.horizontal, 14).padding(.vertical, 11)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func commonGroupCard(_ group: J) -> some View {
        let members = group["members"].list
        let groupWords = members.map { $0["word"].text }.filter { !$0.isEmpty }
        let firstWord = groupWords.first ?? ""
        let secondWord = groupWords.count > 1 ? groupWords[1] : firstWord
        let isAdded = group["isAddedToMine"].flag

        return VStack(alignment: .leading, spacing: 8) {
            HStack(alignment: .center, spacing: 8) {
                Text(group["sharedAnchor"].text)
                    .font(.system(size: 13, weight: .semibold))
                    .foregroundStyle(Palette.ink)
                    .fixedSize(horizontal: false, vertical: true)
                Spacer(minLength: 8)
                if groupWords.count >= 2 {
                    Button(isAdded ? text["added"].text : text["add"].text) {
                        Task { await toggleCommonGroup(groupWords) }
                    }
                    .buttonStyle(PillButtonStyle())
                    .help(isAdded ? text["addedTooltip"].text : text["addTooltip"].text)
                }
                Button(text["compare"].text) {
                    model.sheet = nil
                    model.openWordContrast(word: firstWord, mode: "similar", focusWord: secondWord)
                }
                .buttonStyle(PillButtonStyle())
            }

            VStack(spacing: 5) {
                ForEach(Array(members.enumerated()), id: \.offset) { idx, member in
                    let word = member["word"].text
                    let spans = member["diffSpans"].list.isEmpty
                        ? [J.object(["text": .string(word), "highlight": .bool(false)])]
                        : member["diffSpans"].list
                    HStack(alignment: .top, spacing: 10) {
                        Button {
                            model.sheet = nil
                            model.lookup(word)
                        } label: {
                            HighlightedLettersView(spans: spans, isTarget: idx == 0, fontSize: 15)
                        }
                        .buttonStyle(.plain)
                        .frame(width: 145, alignment: .leading)
                        .help("查 \(word)")

                        VStack(alignment: .leading, spacing: 2) {
                            if !member["meaning"].text.isEmpty {
                                Text(member["meaning"].text)
                                    .font(.system(size: 12))
                                    .foregroundStyle(Palette.ink)
                                    .fixedSize(horizontal: false, vertical: true)
                            }
                            if !member["hook"].text.isEmpty {
                                Text(member["hook"].text)
                                    .font(.system(size: 11.5))
                                    .foregroundStyle(Palette.muted)
                                    .fixedSize(horizontal: false, vertical: true)
                            }
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)

                        Button("朗读") { model.speakWord(word, accent: .american) }
                            .buttonStyle(PillButtonStyle())
                    }
                    .padding(.horizontal, 10).padding(.vertical, 6)
                    .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border.opacity(0.8), lineWidth: 0.7))
                }
            }
        }
        .padding(.horizontal, 14).padding(.vertical, 11)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func highlightedWordBlock(_ value: String, spans: [J], meaning: String, isTarget: Bool) -> some View {
        let brief = briefMeaning(meaning)
        return VStack(alignment: .leading, spacing: 2) {
            Button {
                model.sheet = nil
                model.lookup(value)
            } label: {
                HighlightedLettersView(spans: spans, isTarget: isTarget, fontSize: 16)
            }
            .buttonStyle(.plain)
            .help("查 \(value)")
            if !brief.isEmpty {
                Text(brief)
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.ink)
                    .lineLimit(2)
            }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }

    private func briefMeaning(_ raw: String) -> String {
        let single = raw.replacingOccurrences(of: "\r\n", with: "\n").replacingOccurrences(of: "\n", with: "；")
        return single.count > 48 ? String(single.prefix(46)) + "…" : single
    }

    private func shortTagMeaning(_ raw: String) -> String {
        let posPrefixes = ["adj.", "adv.", "prep.", "pron.", "conj.", "interj.", "int.", "vt.", "vi.", "aux.", "art.", "det.", "num.", "part.", "ptcp.", "abbr.", "n.", "v."]
        var clean = raw
        for p in posPrefixes {
            clean = clean.replacingOccurrences(of: p, with: "")
        }
        let first = clean.split(whereSeparator: { $0 == "；" || $0 == ";" }).first.map { String($0).trimmed } ?? ""
        return first.count > 10 ? String(first.prefix(9)) + "…" : first
    }

    private func formatGroupPreview(_ words: [String]) -> String {
        words.count <= 4 ? words.joined(separator: " / ") : "\(words.prefix(3).joined(separator: " / ")) 等 \(words.count) 词"
    }

    private func splitInputTokens(_ raw: String) -> [String] {
        let separators = CharacterSet.whitespacesAndNewlines.union(CharacterSet(charactersIn: ",，;；、/"))
        return raw.components(separatedBy: separators).map(\.trimmed).filter { !$0.isEmpty }
    }

    private func isValidWordToken(_ token: String) -> Bool {
        !token.isEmpty && token.count <= 40 && token.unicodeScalars.contains {
            ($0.value >= 65 && $0.value <= 90) || ($0.value >= 97 && $0.value <= 122)
        }
    }

    private func openComposer(editing pair: J? = nil) {
        if let pair {
            let key = pair["groupKey"].text
            editingGroupKey = key.isEmpty ? nil : key
            draftWords = pairWords(pair)
        } else {
            editingGroupKey = nil
            draftWords = []
        }
        draftInput = ""
        inputPreview = ""
        inputPreviewFound = true
        similarExpanded = false
        derivExpanded = false
        addError = ""
        showAddPanel = true
        inputFocused = true
    }

    private func closeComposer() {
        showAddPanel = false
        editingGroupKey = nil
        draftWords = []
        draftInput = ""
        inputPreview = ""
        quickSuggestions = []
        similarExpanded = false
        derivExpanded = false
        addError = ""
    }

    @discardableResult
    private func commitInputWords(showError: Bool) -> Bool {
        let tokens = splitInputTokens(draftInput)
        guard !tokens.isEmpty else { return true }
        for tok in tokens {
            if !isValidWordToken(tok) {
                if showError { addError = "「\(tok)」不是有效的英文单词（最多 40 个字符）。" }
                return false
            }
        }
        var hitLimit = false
        for tok in tokens {
            if draftWords.contains(where: { $0.caseInsensitiveCompare(tok) == .orderedSame }) { continue }
            if draftWords.count >= Self.maxGroupSize {
                hitLimit = true
                break
            }
            draftWords.append(tok)
        }
        draftInput = ""
        inputPreview = ""
        addError = hitLimit && showError ? "每组最多可收藏 \(Self.maxGroupSize) 个形近词。" : ""
        return !hitLimit
    }

    private func quickPickWord(_ word: String) {
        _ = commitInputWords(showError: false)
        if !draftWords.contains(where: { $0.caseInsensitiveCompare(word) == .orderedSame }) {
            if draftWords.count >= Self.maxGroupSize {
                addError = "每组最多可收藏 \(Self.maxGroupSize) 个形近词。"
                return
            }
            draftWords.append(word)
        }
        addError = ""
        inputFocused = true
    }

    private func tabButton(_ kind: TabKind, title: String) -> some View {
        let selected = activeTab == kind
        return Button(title) {
            activeTab = kind
            if kind == .common && commonGroups.isEmpty {
                Task { await loadCommonGroups() }
            }
        }
        .buttonStyle(.plain)
        .font(.system(size: 12.5, weight: selected ? .bold : .regular))
        .foregroundStyle(selected ? Palette.deep : Palette.muted)
        .padding(.horizontal, 13).padding(.vertical, 5)
        .background(selected ? Palette.wash : Color.clear, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(selected ? Palette.accent.opacity(0.6) : Color.clear, lineWidth: 0.8))
    }

    private var allLevelFilterChip: some View {
        let selected = selectedLevels.isEmpty
        return Button("全部 (\(pairs.count))") { selectedLevels.removeAll() }
            .buttonStyle(.plain)
            .font(.system(size: 11.5, weight: selected ? .semibold : .regular))
            .foregroundStyle(selected ? Palette.deep : Palette.muted)
            .padding(.horizontal, 9).padding(.vertical, 4)
            .background(selected ? Palette.wash : Palette.paper, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(selected ? Palette.accent.opacity(0.6) : Palette.border, lineWidth: 0.8))
            .help("不限分类，抽测全部已加入的形近词")
    }

    private func levelFilterChip(key: String, label: String, count: Int) -> some View {
        let selected = selectedLevels.contains(key)
        return Button("\(label) (\(count))") {
            if selected { selectedLevels.remove(key) } else { selectedLevels.insert(key) }
        }
        .buttonStyle(.plain)
        .font(.system(size: 11.5, weight: selected ? .semibold : .regular))
        .foregroundStyle(selected ? Palette.deep : (count == 0 ? Palette.muted.opacity(0.65) : Palette.muted))
        .padding(.horizontal, 8.5).padding(.vertical, 4)
        .background(selected ? Palette.wash : Palette.paper, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(selected ? Palette.accent.opacity(0.6) : Palette.border, lineWidth: 0.8))
        .help("点击勾选或取消「\(label)」（可多选组合抽测）")
    }

    private func load() async {
        list = (try? await model.core.request("confusion.list")) ?? .null
        model.myConfusionPairCount = pairs.count
    }

    private func loadCommonGroups() async {
        if let result = try? await model.core.request("confusion.commonGroups") {
            commonGroups = result.list
        }
    }

    private func refreshPreviewAndSuggestions() async {
        guard showAddPanel else { return }
        let tokens = splitInputTokens(draftInput)
        if tokens.count != 1 || tokens[0].count < 2 {
            inputPreview = ""
            inputPreviewFound = true
        }
        let seeds = composerSeedWords
        if seeds.isEmpty {
            quickSuggestions = []
            loadingSuggestions = false
            return
        }
        loadingSuggestions = true
        try? await Task.sleep(nanoseconds: 170_000_000)
        guard !Task.isCancelled else { return }

        if tokens.count == 1 && tokens[0].count >= 2 {
            if let res = try? await model.core.request("confusion.preview", ["word": .string(tokens[0])]) {
                guard !Task.isCancelled else { return }
                let found = res["found"].flag
                inputPreviewFound = found
                inputPreview = found ? "\(res["word"].text)：\(briefMeaning(res["meaning"].text))" : "离线词库暂未收录此词，请核对拼写"
            }
        }
        if let sug = try? await model.core.request("confusion.suggestSimilar", ["words": J.strings(seeds)]) {
            guard !Task.isCancelled else { return }
            quickSuggestions = sug.list
        }
        loadingSuggestions = false
    }

    private func submitGroup() async {
        addError = ""
        guard commitInputWords(showError: true) else { return }
        guard draftWords.count >= 2 else {
            addError = "请至少加入 2 个不同的英文单词组成一组（可输入或点击下方快捷推荐入组）。"
            inputFocused = true
            return
        }

        let res: J?
        if let key = editingGroupKey {
            res = try? await model.core.request("confusion.updateGroup", [
                "groupKey": .string(key),
                "words": J.strings(draftWords)
            ])
        } else {
            res = try? await model.core.request("confusion.addGroup", [
                "words": J.strings(draftWords)
            ])
        }
        guard let res else {
            addError = "保存失败，请重试。"
            return
        }
        if res["ok"].flag {
            status = res["message"].text
            if editingGroupKey != nil {
                closeComposer()
            } else {
                draftWords = []
                draftInput = ""
                inputPreview = ""
                quickSuggestions = []
                selectedLevels.removeAll()
                inputFocused = true
            }
            activeTab = .mine
            await load()
            await loadCommonGroups()
            await model.refreshMyConfusionCount()
        } else {
            addError = res["error"].text
        }
    }

    private func toggleCommonGroup(_ words: [String]) async {
        guard let res = try? await model.core.request("confusion.toggleGroup", ["words": J.strings(words)]) else { return }
        status = res["message"].text
        await load()
        await loadCommonGroups()
        await model.refreshMyConfusionCount()
    }

    private func launchCurrentQuiz() async {
        guard !launchingQuiz, !availableTodayPairs.isEmpty else { return }
        launchingQuiz = true
        defer { launchingQuiz = false }
        let limit = preferences.confusionQuizLimit
        let keys = availableTodayPairs.map { $0["groupKey"].text }.filter { !$0.isEmpty }
        var req: [String: J] = [
            "scope": .string("mine"),
            "mode": .string(preferences.confusionQuizMode),
            "limit": .number(Double(limit))
        ]
        if !keys.isEmpty {
            req["groupKeys"] = J.strings(keys)
        } else {
            req["pairs"] = .array(availableTodayPairs.map { .object(["a": .string($0["a"].text), "b": .string($0["b"].text)]) })
        }
        _ = await model.startConfusionQuiz(request: req)
    }
}
