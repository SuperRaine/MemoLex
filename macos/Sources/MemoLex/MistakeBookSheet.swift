import AppKit
import SwiftUI

struct MistakeBookSheet: View {
    private enum BookTab: String {
        case spelling
        case sentence
        case morpheme
        case group
    }

    private enum SubFilter: String {
        case all
        case highWeight
    }

    private enum ActivePractice {
        case spelling([String])
        case sentence(questions: [J], filterWords: [String]?)
    }

    @ObservedObject var model: AppModel
    @State private var activeTab: BookTab = .spelling
    @State private var activeSubFilter: SubFilter = .all
    @State private var filterText = ""
    // The list filters with this copy, set once typing pauses.
    @State private var appliedFilter = ""
    @State private var activePractice: ActivePractice? = nil
    @State private var buildingQuiz = false
    @State private var addingToCloud = false
    @State private var noticeText = ""
    @State private var initializedTab = false
    // Questions per test, remembered for each book; 0 means every listed mistake.
    @AppStorage("mistakeLimit.spelling") private var spellingLimit = 20
    @AppStorage("mistakeLimit.sentence") private var sentenceLimit = 10
    @AppStorage("mistakeLimit.morpheme") private var morphemeLimit = 8
    @AppStorage("mistakeLimit.group") private var groupLimit = 10
    private let limitChoices = [5, 10, 15, 20, 30, 50, 0]

    private var quizLimit: Binding<Int> {
        switch activeTab {
        case .spelling: return $spellingLimit
        case .sentence: return $sentenceLimit
        case .morpheme: return $morphemeLimit
        case .group: return $groupLimit
        }
    }

    private func limited(_ available: Int) -> Int {
        quizLimit.wrappedValue > 0 ? min(quizLimit.wrappedValue, available) : available
    }

    private var spellingItems: [J] {
        model.mistakeItems.filter { item in
            let cat = item["category"].text.lowercased()
            if !cat.isEmpty { return cat == "spelling" }
            return item["lastReason"].text.contains("拼写")
        }
    }

    private var sentenceItems: [J] {
        model.mistakeItems.filter { item in
            let cat = item["category"].text.lowercased()
            if !cat.isEmpty { return cat == "sentence" }
            return item["lastReason"].text.contains("例句")
        }
    }

    private var morphemeItems: [J] {
        model.mistakeItems.filter { $0["category"].text.lowercased() == "morpheme" }
    }

    private var groupItems: [J] {
        model.mistakeItems.filter { $0["category"].text.lowercased() == "group" }
    }

    private var currentBookItems: [J] {
        switch activeTab {
        case .sentence: return sentenceItems
        case .morpheme: return morphemeItems
        case .group: return groupItems
        case .spelling: return spellingItems
        }
    }

    /// Handbook entry id of a quiz mistake ("guide:pre-in-dir"), nil for a 「练这组」 word.
    private func guideID(_ item: J) -> String? {
        let id = item["contextItemId"].text
        return id.hasPrefix("guide:") ? String(id.dropFirst(6)) : nil
    }

    /// Form and sense of the 「练这组」 group a word was missed in ("group:port|搬运").
    private func practiceGroup(_ item: J) -> (form: String, meaning: String)? {
        let id = item["contextItemId"].text
        guard id.hasPrefix("group:") else { return nil }
        let parts = id.dropFirst(6).split(separator: "|", maxSplits: 1).map(String.init)
        return parts.count == 2 ? (parts[0], parts[1]) : nil
    }

    private var highWeightCount: Int {
        currentBookItems.filter { $0["weight"].integer >= 6 }.count
    }

    private var filteredItems: [J] {
        let query = appliedFilter.trimmed
        return currentBookItems.filter { item in
            if activeSubFilter == .highWeight && item["weight"].integer < 6 { return false }
            guard !query.isEmpty else { return true }
            if item["word"].text.localizedCaseInsensitiveContains(query) { return true }
            if item["meaning"].text.localizedCaseInsensitiveContains(query) { return true }
            if item["lastWrongInput"].text.localizedCaseInsensitiveContains(query) { return true }
            return item["contextSentence"].text.localizedCaseInsensitiveContains(query)
        }
    }

    private var candidateItems: [J] {
        activeTab == .morpheme ? filteredItems.filter { guideID($0) != nil } : filteredItems
    }

    private var todayPendingItems: [J] {
        candidateItems.filter { !$0["reviewedToday"].flag }
    }

    private var allDoneToday: Bool {
        !candidateItems.isEmpty && todayPendingItems.isEmpty
    }

    private var isFiltered: Bool {
        activeSubFilter != .all || !appliedFilter.trimmed.isEmpty
    }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: activeHeaderTitle) { model.sheet = nil }
            switch activePractice {
            case .spelling(let words):
                StubbornFlashcardView(
                    core: model.core,
                    words: words,
                    title: "拼写错题 · 默写抽测",
                    persistsProgress: false,
                    preferences: model.preferences,
                    onSpeak: { model.speakWord($0, accent: $1) },
                    contextItemsByWord: model.contextSentenceMap,
                    onContextReviewed: { id in Task { await model.recordContextReview(id: id) } },
                    startInSpellingMode: true,
                    onMistakeChanged: { Task { await model.refreshMistakeBook() } }
                ) {
                    activePractice = nil
                    Task {
                        await model.markMistakeBookViewed()
                        await model.refreshMistakeBook()
                    }
                }
                .padding(22)
            case .sentence(let questions, let filterWords):
                ContextQuizView(
                    model: model,
                    initialQuestions: questions,
                    persistsProgress: false,
                    onRebuild: { retryIds in
                        let retrySet = Set(retryIds.map { $0.lowercased() })
                        let retryWords = questions
                            .filter { retrySet.contains($0["itemId"].text.lowercased()) }
                            .map { $0["answerBaseWord"].text }
                            .filter { !$0.isEmpty }
                        return await model.buildSentenceMistakeQuiz(
                            words: retryWords.isEmpty ? filterWords : retryWords,
                            includeReviewedToday: !retryWords.isEmpty)
                    },
                    onRebuildFreshAll: {
                        await model.buildSentenceMistakeQuiz(words: filterWords, limit: sentenceLimit)
                    }
                ) {
                    activePractice = nil
                    Task {
                        await model.markMistakeBookViewed()
                        await model.refreshMistakeBook()
                    }
                }
                .padding(22)
            case nil:
                listContent
            }
        }
        .frame(width: 780, height: min(690, (NSScreen.main?.visibleFrame.height ?? 780) - 60))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .task {
            await model.markMistakeBookViewed()
            await model.refreshMistakeBook()
            if !initializedTab {
                initializedTab = true
                if spellingItems.isEmpty && !sentenceItems.isEmpty {
                    activeTab = .sentence
                } else if spellingItems.isEmpty && sentenceItems.isEmpty && !morphemeItems.isEmpty {
                    activeTab = .morpheme
                } else if spellingItems.isEmpty && sentenceItems.isEmpty && morphemeItems.isEmpty && !groupItems.isEmpty {
                    activeTab = .group
                }
            }
        }
    }

    private var activeHeaderTitle: String {
        switch activePractice {
        case .spelling: return "拼写错题 · 默写抽测"
        case .sentence: return "例句错题 · 四选一抽测"
        case nil: return "错题本"
        }
    }

    private var listContent: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(alignment: .center, spacing: 8) {
                VStack(alignment: .leading, spacing: 3) {
                    Text("错题本").font(.system(size: 22, weight: .semibold))
                    Text(summaryText).font(.system(size: 12)).foregroundStyle(Palette.muted)
                }
                Spacer()
                if model.loggedIn && !model.selectedNotepadTitle.isEmpty {
                    Button(addingToCloud ? "加入中…" : "加入云词本") {
                        Task { await addFilteredToCloud() }
                    }
                    .buttonStyle(PillButtonStyle(compact: false))
                    .disabled(filteredItems.isEmpty || addingToCloud)
                    .help("将当前列表中的错题单词批量加入「\(model.selectedNotepadTitle)」")
                }

                Button(primaryPracticeTitle) {
                    Task { await startCurrentBookPractice() }
                }
                .buttonStyle(MemoButtonStyle(accent: true))
                .disabled(todayPendingItems.isEmpty || buildingQuiz)
                .help(allDoneToday
                      ? "当前列表中的错题今天已全部抽测过，同一天内不重复抽取，明天会自动恢复"
                      : activeTab == .morpheme
                      ? "优先抽高频易错词根词缀，同一天内做过的不重复抽取"
                      : activeTab == .group
                      ? "优先抽高频易错单词，同一天内做过的不重复抽取，每题从所在词族出选项"
                      : activeTab == .sentence
                      ? "优先抽高频易错例句题，同一天内做过的不重复抽取，答对自动巩固并逐步移出"
                      : "优先抽高频易错拼写词，同一天内做过的不重复抽取，多次拼对后自动移出")
            }

            HStack(spacing: 4) {
                bookTabButton(.spelling, title: "拼写错题 (\(spellingItems.count))")
                bookTabButton(.sentence, title: "例句错题 (\(sentenceItems.count))")
                bookTabButton(.morpheme, title: "词根词缀错题 (\(morphemeItems.count))")
                bookTabButton(.group, title: "练这组错题 (\(groupItems.count))")
                Spacer()
            }

            HStack(spacing: 8) {
                Image(systemName: "info.circle.fill")
                    .font(.system(size: 12.5))
                    .foregroundStyle(Palette.deep)
                Text(activeTab == .group
                     ? "「练这组」中答错的单词会自动收录到这里；抽测优先抽高频易错词且当天做过的不重复抽，或点单词旁的「练这组」练整组，多次答对后自动移出。"
                     : activeTab == .morpheme
                     ? "词根词缀入门小测中答错的题目会自动收录到这里；抽测优先抽高频易错题且当天做过的不重复抽，或点「练这组」重做并练词族，多次答对后自动移出。"
                     : activeTab == .sentence
                     ? "例句四选一自测中答错的题目会自动收录到这里；抽测优先抽高频易错题且当天做过的不重复抽，多次答对后自动移出。"
                     : "拼写默写中拼错的单词会自动收录到这里；点击「拼写抽测」集中默写，优先抽高频易错词且当天做过的不重复抽，多次拼对后自动移出。")
                    .font(.system(size: 11.5))
                    .foregroundStyle(Palette.deep)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .padding(.horizontal, 12).padding(.vertical, 8)
            .frame(maxWidth: .infinity, alignment: .leading)
            .background(Palette.wash.opacity(0.82), in: RoundedRectangle(cornerRadius: 10, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.8))

            if !noticeText.isEmpty {
                Text(noticeText)
                    .font(.system(size: 11.5, weight: .medium))
                    .foregroundStyle(Color(red: 0.05, green: 0.54, blue: 0.36))
            }

            HStack(spacing: 8) {
                HStack(spacing: 8) {
                    Image(systemName: "magnifyingglass").font(.system(size: 12.5)).foregroundStyle(Palette.muted)
                    TextField("筛选当前分类中的单词、释义或例句…", text: $filterText).textFieldStyle(.plain)
                }
                .padding(.horizontal, 10)
                .frame(height: 33)
                .controlSurface()
                .task(id: filterText) {
                    if !filterText.isEmpty { try? await Task.sleep(nanoseconds: 220_000_000) }
                    if !Task.isCancelled { appliedFilter = filterText }
                }

                subFilterChip(.all, title: "全部 (\(currentBookItems.count))")
                subFilterChip(.highWeight, title: "重点易错 (\(highWeightCount))")
                Picker("每次抽测", selection: quizLimit) {
                    ForEach(limitChoices, id: \.self) { n in
                        Text(n == 0 ? "全部" : "\(n) 题").tag(n)
                    }
                }
                .pickerStyle(.menu)
                .fixedSize()
                .help("这一类错题每次随机抽测的题目数")
            }
            .padding(10)
            .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

            ScrollView {
                if filteredItems.isEmpty {
                    VStack(spacing: 8) {
                        Image(systemName: currentBookItems.isEmpty ? "checkmark.seal" : "line.3.horizontal.decrease.circle")
                            .font(.system(size: 28))
                            .foregroundStyle(Palette.muted)
                        Text(currentBookItems.isEmpty
                             ? (activeTab == .group ? "暂无练这组错题" : activeTab == .morpheme ? "暂无词根词缀错题" : activeTab == .sentence ? "暂无例句错题" : "暂无拼写错题")
                             : "没有符合当前筛选条件的错题")
                            .font(.system(size: 15, weight: .semibold))
                        Text(currentBookItems.isEmpty
                             ? (activeTab == .group
                                ? "在「练这组」中答错的单词会自动收录到这里。"
                                : activeTab == .morpheme
                                ? "在词根词缀入门小测中答错的题目会自动收录到这里。"
                                : activeTab == .sentence
                                ? "在「例句四选一自测」中选错的题目会自动收录到这里，方便后续继续做选择题巩固。"
                                : "在「拼写默写」中输入有效英文但拼错的单词，会自动收录到这里方便集中抽测。")
                             : "可以清空搜索关键词或切换「全部」查看该分类下的其他错题。")
                            .font(.system(size: 12))
                            .foregroundStyle(Palette.muted)
                    }
                    .frame(maxWidth: .infinity)
                    .padding(.vertical, 44)
                    .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
                } else {
                    LazyVStack(alignment: .leading, spacing: 8) {
                        ForEach(Array(filteredItems.enumerated()), id: \.offset) { index, item in
                            mistakeCard(item)
                                .hoverOutline()
                                .staggeredAppear(index)
                        }
                    }
                    .padding(.trailing, 4)
                }
            }

            Text(activeTab == .group
                 ? "点击单词可跳转查词。"
                 : activeTab == .morpheme
                 ? "点击词根词缀可在手册中查看。"
                 : activeTab == .sentence
                 ? "点击单词可跳转查词；点击右上角「例句选择题抽测」继续用四选一选择题巩固例句错题。"
                 : "点击单词可跳转查词；点击右上角「拼写抽测」集中默写巩固拼写错题，熟练掌握后自动移出。")
                .font(.system(size: 11.5))
                .foregroundStyle(Palette.muted)
        }
        .padding(22)
    }

    private var summaryText: String {
        if spellingItems.isEmpty && sentenceItems.isEmpty && morphemeItems.isEmpty && groupItems.isEmpty {
            return "收录拼写默写、例句选择题、词根词缀小测和「练这组」的错题，多次答对后自动移出"
        }
        return "拼写 \(spellingItems.count) · 例句 \(sentenceItems.count) · 词根词缀 \(morphemeItems.count) · 练这组 \(groupItems.count)"
    }

    private var primaryPracticeTitle: String {
        if activeTab == .sentence && buildingQuiz { return "正在出题…" }
        if allDoneToday { return "今日已测完" }
        let available = todayPendingItems.count
        if activeTab == .morpheme {
            return available > 0 ? "随机错题抽测 (\(limited(available)))" : "随机错题抽测"
        }
        if activeTab == .group {
            return available > 0 ? "随机错题抽测 (\(limited(available)))" : "随机错题抽测"
        }
        if activeTab == .sentence {
            return available > 0 ? "例句选择题抽测 (\(limited(available)))" : "例句选择题抽测"
        }
        return available > 0 ? "拼写抽测 (\(limited(available)))" : "拼写抽测"
    }

    private func bookTabButton(_ tab: BookTab, title: String) -> some View {
        let selected = activeTab == tab
        return Button(title) {
            if activeTab != tab {
                activeTab = tab
                activeSubFilter = .all
                noticeText = ""
            }
        }
        .font(.system(size: 12.5, weight: selected ? .semibold : .regular))
        .foregroundStyle(selected ? Palette.deep : Palette.muted)
        .padding(.horizontal, 14)
        .padding(.vertical, 6)
        .background(selected ? Palette.wash : Palette.canvas, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(selected ? Palette.accent : Palette.border, lineWidth: selected ? 1.1 : 0.85))
        .buttonStyle(.plain)
    }

    private func subFilterChip(_ kind: SubFilter, title: String) -> some View {
        let selected = activeSubFilter == kind
        return Button(title) {
            activeSubFilter = kind
        }
        .font(.system(size: 11.5, weight: selected ? .semibold : .regular))
        .foregroundStyle(selected ? Palette.deep : Palette.muted)
        .padding(.horizontal, 10)
        .padding(.vertical, 5)
        .background(selected ? Palette.wash : Palette.paper, in: Capsule())
        .overlay(Capsule().strokeBorder(selected ? Palette.accent : Palette.border, lineWidth: 0.9))
        .buttonStyle(.plain)
    }

    private func weightPalette(_ weight: Int) -> (bg: Color, border: Color, fg: Color) {
        if weight >= 12 {
            return (
                Color(red: 0.78, green: 0.12, blue: 0.42).opacity(0.16),
                Color(red: 0.78, green: 0.12, blue: 0.42).opacity(0.46),
                Color(red: 0.62, green: 0.09, blue: 0.30)
            )
        }
        if weight >= 9 {
            return (
                Color(red: 0.88, green: 0.28, blue: 0.12).opacity(0.15),
                Color(red: 0.88, green: 0.28, blue: 0.12).opacity(0.44),
                Color(red: 0.72, green: 0.17, blue: 0.06)
            )
        }
        if weight >= 6 {
            return (
                Color(red: 0.90, green: 0.22, blue: 0.32).opacity(0.14),
                Color(red: 0.90, green: 0.22, blue: 0.32).opacity(0.45),
                Color(red: 0.76, green: 0.14, blue: 0.24)
            )
        }
        if weight >= 3 {
            return (
                Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.15),
                Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.44),
                Color(red: 0.70, green: 0.38, blue: 0.03)
            )
        }
        return (
            Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.14),
            Color(red: 0.06, green: 0.56, blue: 0.82).opacity(0.42),
            Color(red: 0.04, green: 0.45, blue: 0.68)
        )
    }

    private func mistakeCard(_ item: J) -> some View {
        let word = item["word"].text
        let weight = item["weight"].integer
        let wrongCount = item["wrongCount"].integer
        let rightCount = item["rightCount"].integer
        let lastWrongInput = item["lastWrongInput"].text
        let phonetic = item["phonetic"].text
        let meaning = item["meaning"].text.decodedLines.replacingOccurrences(of: "\n", with: "；")
        let sentence = item["contextSentence"].text
        let translation = item["contextTranslation"].text
        let isSentence = activeTab == .sentence
        let isMorpheme = activeTab == .morpheme || activeTab == .group
        let guide = activeTab == .morpheme ? guideID(item) : nil
        let group = activeTab == .group ? practiceGroup(item) : nil
        let wColors = weightPalette(weight)
        let fallbackLabel = weight >= 12 ? "极易错" : weight >= 9 ? "高频易错" : weight >= 6 ? "重点易错" : weight >= 3 ? "待巩固" : "快掌握"
        let levelLabel = item["levelLabel"].text.isEmpty ? fallbackLabel : item["levelLabel"].text
        let fallbackTip = weight >= 12
            ? "屡次答错（最高优先级），抽测时最优先出现，连续答对后将逐步降级并自动移出"
            : weight >= 9 ? "高频答错，抽测时会最先安排巩固，多次答对后将逐步降级并自动移出"
            : weight >= 6 ? "多次答错，抽测时会优先出现，多次答对后将自动移出"
            : weight >= 3 ? "抽测时会优先巩固，连续答对后将自动移出" : "已经快掌握了，再答对几次即可自动移出"
        let levelTip = item["levelTip"].text.isEmpty ? fallbackTip : item["levelTip"].text
        let reviewedToday = item["reviewedToday"].flag
        let statsLabel = rightCount > 0 ? "错 \(wrongCount) · 对 \(rightCount)" : "错 \(wrongCount) 次"

        return VStack(alignment: .leading, spacing: 6) {
            HStack(alignment: .center, spacing: 6) {
                Text(levelLabel)
                    .font(.system(size: 11, weight: .bold))
                    .foregroundStyle(wColors.fg)
                    .padding(.horizontal, 8).padding(.vertical, 3)
                    .background(wColors.bg, in: Capsule())
                    .overlay(Capsule().strokeBorder(wColors.border, lineWidth: 0.85))
                    .help(levelTip)

                Button(word) {
                    if let guide {
                        model.openRootAffixGuide(focusEntryID: guide)
                    } else {
                        model.sheet = nil
                        model.lookup(word)
                    }
                }
                .buttonStyle(PillButtonStyle())
                .help(guide != nil ? "在手册中查看「\(word)」" : "点击跳转到「\(word)」词条页")

                if !phonetic.isEmpty {
                    Text(phonetic)
                        .font(.system(size: 11.5))
                        .foregroundStyle(Palette.muted)
                }

                Text(statsLabel)
                    .font(.system(size: 10.5))
                    .foregroundStyle(Palette.muted)
                    .padding(.horizontal, 7).padding(.vertical, 2)
                    .background(Palette.paper, in: Capsule())
                    .overlay(Capsule().strokeBorder(Palette.border, lineWidth: 0.7))

                if reviewedToday {
                    Text("今日已测")
                        .font(.system(size: 10.5))
                        .foregroundStyle(Color(red: 0.05, green: 0.56, blue: 0.36))
                        .padding(.horizontal, 7).padding(.vertical, 2)
                        .background(Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14), in: Capsule())
                        .overlay(Capsule().strokeBorder(Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.42), lineWidth: 0.7))
                        .help("今天已抽测过，同一天内不会重复抽取，明天自动恢复")
                }

                Spacer(minLength: 4)

                if let guide {
                    Button("练这组") {
                        _ = guide
                        model.openGuideEntryPractice(word: word)
                    }
                    .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                    .help("只练「\(word)」：每题从它的词族中选出对应的单词")
                }

                if let group {
                    Button("练这组") {
                        model.openMorphemePractice(form: group.form, meaning: group.meaning, currentWord: "")
                    }
                    .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                    .help("重新练「\(group.form)」这组词")
                }

                if guide == nil {
                    Button("朗读") {
                        model.speakWord(word, accent: .american)
                    }
                    .buttonStyle(PillButtonStyle())
                    .help("播放美式发音")
                }

                Button("移出") {
                    Task { await model.removeMistake(word: word, category: activeTab.rawValue) }
                }
                .buttonStyle(.plain)
                .font(.system(size: 11))
                .foregroundStyle(Palette.muted)
                .help(activeTab == .group ? "从练这组错题中移出" : isMorpheme ? "从词根词缀错题中移出" : isSentence ? "从例句错题中移出" : "从拼写错题中移出")
            }

            if !lastWrongInput.trimmed.isEmpty {
                let wrongLabel = isSentence || isMorpheme ? "上次误选：\(lastWrongInput)" : "上次误拼：\(lastWrongInput)"
                Text(wrongLabel)
                    .font(.system(size: 11, weight: .medium))
                    .foregroundStyle(Color(red: 0.76, green: 0.14, blue: 0.24))
                    .padding(.horizontal, 8).padding(.vertical, 2.5)
                    .background(Color(red: 0.90, green: 0.22, blue: 0.32).opacity(0.11), in: Capsule())
            }

            if !meaning.trimmed.isEmpty {
                Text(meaning)
                    .font(.system(size: 13))
                    .foregroundStyle(Palette.ink)
                    .lineLimit(2)
                    .fixedSize(horizontal: false, vertical: true)
            }

            if (isSentence || isMorpheme) && !sentence.trimmed.isEmpty {
                VStack(alignment: .leading, spacing: 2) {
                    Text(sentence)
                        .font(.system(size: 12))
                        .foregroundStyle(Palette.ink)
                        .fixedSize(horizontal: false, vertical: true)
                    if !translation.trimmed.isEmpty {
                        Text(translation)
                            .font(.system(size: 11.5))
                            .foregroundStyle(Palette.muted)
                            .fixedSize(horizontal: false, vertical: true)
                    }
                }
                .padding(.horizontal, 10).padding(.vertical, 7)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Palette.paper.opacity(0.85), in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.7))
            }
        }
        .padding(.horizontal, 14).padding(.vertical, 10)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.wash.opacity(0.66), in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))
    }

    private func startCurrentBookPractice() async {
        guard !todayPendingItems.isEmpty else {
            noticeText = "当前列表中的错题今天已全部抽测过，同一天内不重复抽取。"
            return
        }
        if activeTab == .morpheme {
            let guideWords = todayPendingItems.map { $0["word"].text }.filter { !$0.isEmpty }
            model.openGuideMistakeQuiz(words: isFiltered ? guideWords : nil, limit: morphemeLimit)
            return
        }
        if activeTab == .group {
            model.openGroupMistakeQuiz(words: isFiltered ? todayPendingItems.map { $0["word"].text } : nil, limit: groupLimit)
            return
        }
        let filterWords = filteredItems.map { $0["word"].text }.filter { !$0.isEmpty }
        guard !filterWords.isEmpty else { return }
        noticeText = ""

        if activeTab == .sentence {
            buildingQuiz = true
            defer { buildingQuiz = false }
            let sampled = await model.sampleMistakeWords(filterWords: isFiltered ? filterWords : nil, limit: sentenceLimit, category: "sentence")
            if sampled.isEmpty {
                noticeText = "当前列表中的例句错题今天已全部抽测过，同一天内不重复抽取。"
                return
            }
            let questions = await model.buildSentenceMistakeQuiz(words: sampled)
            if questions.isEmpty {
                noticeText = "这些例句错题缺少对应例句，请先在「我的例句」中补充例句。"
                return
            }
            activePractice = .sentence(questions: questions, filterWords: isFiltered ? filterWords : nil)
        } else {
            let sampled = await model.sampleMistakeWords(filterWords: isFiltered ? filterWords : nil, limit: spellingLimit, category: "spelling")
            if sampled.isEmpty {
                noticeText = "当前列表中的拼写错题今天已全部抽测过，同一天内不重复抽取。"
                return
            }
            activePractice = .spelling(sampled)
        }
    }

    private func addFilteredToCloud() async {
        var seen = Set<String>()
        let words = filteredItems.map { $0["word"].text }.filter { w in
            let k = w.lowercased()
            return !k.isEmpty && seen.insert(k).inserted
        }
        guard !words.isEmpty else { return }
        addingToCloud = true
        defer { addingToCloud = false }
        do {
            let added = try await model.batchAddToNotepad(words)
            noticeText = added > 0
                ? "已将 \(added) 个错词加入云词本「\(model.selectedNotepadTitle)」。"
                : "当前筛选的错词都已在云词本「\(model.selectedNotepadTitle)」中。"
            model.status = noticeText
        } catch {
            noticeText = ""
            model.fail(error)
        }
    }
}
