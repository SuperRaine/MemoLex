import AppKit
import SwiftUI

/// Interactive look-alike quiz sheet on macOS: supports 看义选词, 看词选义, 拼写区分 and 混合抽测,
/// displays pairwise highlighted letter differences and memory hooks after answering,
/// records results back to 「我的形近词」, and supports one-click retry of missed items.
struct ConfusionQuizView: View {
    @ObservedObject var model: AppModel
    let initialRound: J

    @State private var round: J
    @State private var currentMode: String
    @State private var currentIndex = 0
    @State private var firstTryCorrect = 0
    @State private var answered = false
    @State private var missedCurrent = false
    @State private var recordedResult = false
    @State private var spellingText = ""
    @State private var spellingAttempts = 0
    @State private var spellingStepIndex = 0
    @State private var spellingStepMissed = false
    @State private var spellingStepRevealed = false
    @State private var completedSpellingSteps: [(word: String, meaning: String, missed: Bool)] = []
    @State private var missedSpellingWords: Set<String> = []
    @State private var masteredSpellingWords: Set<String> = []
    @State private var wrongPickedWords: Set<String> = []
    @State private var missedQuestions: [J] = []
    @State private var finished = false
    @State private var showHint = false
    @State private var feedback = ""
    @State private var feedbackCorrect = false
    @State private var lastWrongPartner: String? = nil
    @State private var busyRebuilding = false

    private let modes: [(id: String, label: String)] = [
        ("meaning-to-word", "看义选词"),
        ("word-to-meaning", "看词选义"),
        ("spelling", "拼写区分"),
        ("mixed", "混合抽测")
    ]

    init(model: AppModel, initialRound: J) {
        self.model = model
        self.initialRound = initialRound
        _round = State(initialValue: initialRound)
        _currentMode = State(initialValue: initialRound["mode"].text.isEmpty ? "meaning-to-word" : initialRound["mode"].text)
    }

    private var questions: [J] { round["questions"].list }
    private var currentQuestion: J? {
        guard !finished, questions.indices.contains(currentIndex) else { return nil }
        return questions[currentIndex]
    }
    private var isSpelling: Bool { currentQuestion?["kind"].text == "spelling" }
    private var isWordToMeaning: Bool { currentQuestion?["kind"].text == "word-to-meaning" }

    private var subtitleText: String {
        let scope = round["scope"].text
        let scopeLabel = scope == "mine" ? "我的形近词" : scope == "group" ? "单组形近词" : "常用形近词"
        return "范围：\(scopeLabel) · 共 \(questions.count) 题 · 作答后展示红蓝差异字母对比与巧记"
    }

    var body: some View {
        let cols = Array(repeating: GridItem(.flexible(), spacing: 10), count: 2)
        VStack(spacing: 0) {
            DialogHeader(title: round["title"].text) { model.sheet = nil }
            VStack(alignment: .leading, spacing: 11) {
                headerRow
                modeBar
                promptCard
                ScrollView {
                    if finished {
                        summaryList
                    } else if let q = currentQuestion {
                        VStack(alignment: .leading, spacing: 11) {
                            if isSpelling {
                                spellingSection(q)
                            } else {
                                LazyVGrid(columns: cols, spacing: 10) {
                                    ForEach(Array(q["options"].list.enumerated()), id: \.offset) { index, opt in
                                        optionCard(q: q, opt: opt, index: index)
                                    }
                                }
                                .padding(.vertical, 2)
                            }
                            if answered && !q["diffs"].list.isEmpty {
                                diffRevealCard(q)
                            }
                        }
                        .padding(.trailing, 4)
                    }
                }
                footerRow
            }
            .padding(22)
            .overlay { keyboardOverlay }
        }
        .frame(width: 780, height: min(690, max(540, (NSScreen.main?.visibleFrame.height ?? 760) - 54)))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
    }

    private var headerRow: some View {
        HStack(alignment: .center, spacing: 10) {
            VStack(alignment: .leading, spacing: 2) {
                Text(round["title"].text).font(.system(size: 19.5, weight: .bold))
                Text(subtitleText).font(.system(size: 11.5)).foregroundStyle(Palette.muted)
            }
            Spacer()
            let doneCount = finished ? questions.count : (currentIndex + (answered ? 1 : 0))
            Text("一次答对 \(firstTryCorrect) / \(doneCount)")
                .font(.system(size: 11.5, weight: .semibold))
                .foregroundStyle(Palette.deep)
                .padding(.horizontal, 10).padding(.vertical, 4)
                .background(Palette.wash, in: Capsule())
                .overlay(Capsule().strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.8))
            Button("重新出题") { Task { await rebuild(mode: currentMode) } }
                .buttonStyle(MemoButtonStyle(compact: true))
                .disabled(busyRebuilding)
        }
    }

    private var modeBar: some View {
        HStack(spacing: 4) {
            ForEach(modes, id: \.id) { item in
                let active = currentMode == item.id
                Button(item.label) {
                    guard item.id != currentMode || finished else { return }
                    Task { await rebuild(mode: item.id) }
                }
                .buttonStyle(.plain)
                .font(.system(size: 11.5, weight: active ? .bold : .regular))
                .foregroundStyle(active ? Palette.deep : Palette.muted)
                .padding(.horizontal, 11).padding(.vertical, 4.5)
                .background(active ? Palette.wash : Color.clear, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(active ? Palette.accent.opacity(0.6) : Color.clear, lineWidth: 0.8))
                .disabled(busyRebuilding)
            }
        }
        .padding(3)
        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 9, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private var promptCard: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                Text(stepTitle)
                    .font(.system(size: 11.5, weight: .semibold))
                    .foregroundStyle(Palette.deep)
                Spacer()
                if let q = currentQuestion {
                    if answered || isWordToMeaning {
                        Button("朗读") { model.speakWord(q["answerWord"].text, accent: .american) }
                            .buttonStyle(PillButtonStyle())
                    }
                    if !answered {
                        Button("提示") { triggerHint(q) }
                            .buttonStyle(PillButtonStyle())
                            .help("查看音标/拼写线索并朗读发音（快捷键 H）")
                    }
                }
            }

            if finished {
                Text(firstTryCorrect == questions.count
                     ? "全部一次答对！本轮 \(questions.count) 组形近词区分得很稳。"
                     : "本轮完成：一次答对 \(firstTryCorrect) / \(questions.count)，共 \(missedQuestions.count) 题需要重点巩固。")
                    .font(.system(size: 17.5, weight: .bold))
                    .fixedSize(horizontal: false, vertical: true)
            } else if let q = currentQuestion {
                Text(questionHeadline(q))
                    .font(.system(size: 18.5, weight: .bold))
                    .fixedSize(horizontal: false, vertical: true)
                if showHint {
                    Text(hintLine(q))
                        .font(.system(size: 12))
                        .foregroundStyle(Palette.deep)
                        .fixedSize(horizontal: false, vertical: true)
                }
            }

            if !feedback.isEmpty {
                Text(feedback)
                    .font(.system(size: 12.5, weight: .semibold))
                    .foregroundStyle(feedbackCorrect
                                     ? Color(red: 0.06, green: 0.54, blue: 0.36)
                                     : Color(red: 0.78, green: 0.16, blue: 0.26))
                    .fixedSize(horizontal: false, vertical: true)
                if missedCurrent, let q = currentQuestion, let partner = partnerForSave(q) {
                    MyConfusionButton(model: model, first: q["answerWord"].text, second: partner, quizStyle: true)
                }
            }
        }
        .padding(16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.wash.opacity(0.65), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.85))
    }

    private func optionCard(q: J, opt: J, index: Int) -> some View {
        let word = opt["word"].text
        let isAnswer = word.caseInsensitiveCompare(q["answerWord"].text) == .orderedSame
        let isWrong = wrongPickedWords.contains(word.lowercased())

        let bgColor: Color = {
            if answered && isAnswer { return Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14) }
            if isWrong { return Color(red: 0.96, green: 0.25, blue: 0.37).opacity(0.11) }
            return Palette.paper
        }()
        let borderColor: Color = {
            if answered && isAnswer { return Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.65) }
            if isWrong { return Color(red: 0.96, green: 0.25, blue: 0.37).opacity(0.55) }
            return Palette.border
        }()

        return Button {
            if !finished && !answered { selectChoice(q: q, opt: opt) }
        } label: {
            VStack(alignment: .leading, spacing: 6) {
                HStack(spacing: 7) {
                    Text("\(index + 1)")
                        .font(.system(size: 10.5, weight: .bold))
                        .foregroundStyle(Palette.muted)
                        .frame(width: 20, height: 20)
                        .background(Palette.wash, in: Circle())
                    Text(isWordToMeaning ? opt["promptMeaning"].text : word)
                        .font(.system(size: isWordToMeaning ? 14 : 17.5, weight: isWordToMeaning ? .semibold : .bold))
                        .foregroundStyle(Palette.ink)
                        .fixedSize(horizontal: false, vertical: true)
                    Spacer(minLength: 4)
                }
                if answered || isWrong {
                    let phonetic = opt["phonetic"].text
                    let detail = isWordToMeaning
                        ? "\(word)\(phonetic.isEmpty ? "" : " \(phonetic)") · \(opt["meaning"].text)"
                        : "\(phonetic.isEmpty ? "" : "\(phonetic)  ")\(opt["meaning"].text)"
                    Text(detail)
                        .font(.system(size: 12))
                        .foregroundStyle(isAnswer && answered ? Palette.ink : Palette.muted)
                        .fixedSize(horizontal: false, vertical: true)
                        .padding(.leading, 27)
                } else {
                    Text(isWordToMeaning ? "点击选择此释义" : "点击选择此词")
                        .font(.system(size: 11))
                        .foregroundStyle(Palette.muted)
                        .padding(.leading, 27)
                }
            }
            .padding(12)
            .frame(maxWidth: .infinity, minHeight: 82, alignment: .topLeading)
            .background(bgColor, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(borderColor, lineWidth: answered && isAnswer ? 1.5 : 0.9))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
    }

    private func spellingSection(_ q: J) -> some View {
        let steps = spellingSteps(for: q)
        let active = currentSpellingStep(for: q)
        let phonetic = q["answerPhonetic"].text
        return VStack(alignment: .leading, spacing: 8) {
            if !completedSpellingSteps.isEmpty {
                MorphemeFlowLayout(spacing: 6, lineSpacing: 4, expandLast: false) {
                    Text("已拼出：")
                        .font(.system(size: 11.5))
                        .foregroundStyle(Palette.muted)
                        .padding(.vertical, 2)
                    ForEach(Array(completedSpellingSteps.enumerated()), id: \.offset) { _, done in
                        let fg = done.missed
                            ? Color(red: 0.68, green: 0.36, blue: 0.04)
                            : Color(red: 0.05, green: 0.56, blue: 0.36)
                        let bg = done.missed
                            ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.14)
                            : Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14)
                        let bd = done.missed
                            ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.42)
                            : Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.42)
                        Text("✓ \(done.word)")
                            .font(.system(size: 11.5, weight: .semibold))
                            .foregroundStyle(fg)
                            .padding(.horizontal, 7).padding(.vertical, 2)
                            .background(bg, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(bd, lineWidth: 0.7))
                            .help("\(done.word)：\(done.meaning)")
                    }
                }
            }

            Text(answered
                 ? (steps.count > 1
                    ? "本组共 \(steps.count) 词，下方可查看差异字母对比"
                    : "\(q["answerWord"].text)\(phonetic.isEmpty ? "" : "  \(phonetic)") — \(q["answerMeaning"].text)")
                 : active["spellingHint"].text)
                .font(.system(size: 14, weight: .semibold))
                .foregroundStyle(Palette.muted)
                .fixedSize(horizontal: false, vertical: true)
            HStack(spacing: 8) {
                TextField("输入英文拼写", text: $spellingText)
                    .textFieldStyle(.roundedBorder)
                    .font(.system(size: 18))
                    .disabled(answered)
                    .onSubmit { checkSpelling(q) }
                Button("检查") { checkSpelling(q) }
                    .buttonStyle(MemoButtonStyle(accent: true))
                    .disabled(answered)
                if !answered && spellingStepRevealed && spellingStepIndex + 1 < steps.count {
                    Button("下一个词 →") {
                        finishSpellingStep(q, step: active, missedThisStep: true, skippedAfterReveal: true)
                    }
                    .buttonStyle(PillButtonStyle())
                }
            }
        }
        .padding(.horizontal, 4).padding(.top, 4)
    }

    private func diffRevealCard(_ q: J) -> some View {
        let answerWord = q["answerWord"].text
        let firstPartner = q["sourcePartners"].list.first?.text ?? ""
        let anchor = q["groupAnchor"].text

        return VStack(alignment: .leading, spacing: 9) {
            HStack(spacing: 8) {
                Text(anchor.isEmpty ? "形近字母对比" : "形近对比 · \(anchor)")
                    .font(.system(size: 12.5, weight: .semibold))
                    .foregroundStyle(Palette.deep)
                    .fixedSize(horizontal: false, vertical: true)
                Spacer(minLength: 8)
                if !firstPartner.isEmpty {
                    MyConfusionButton(model: model, first: answerWord, second: firstPartner)
                    Button("形近区分") {
                        model.sheet = nil
                        model.openWordContrast(word: answerWord, mode: "similar", focusWord: firstPartner)
                    }
                    .buttonStyle(PillButtonStyle())
                }
                Button("查词") {
                    model.sheet = nil
                    model.lookup(answerWord)
                }
                .buttonStyle(PillButtonStyle())
            }

            ForEach(Array(q["diffs"].list.enumerated()), id: \.offset) { _, diff in
                VStack(alignment: .leading, spacing: 7) {
                    HStack(spacing: 12) {
                        HighlightedLettersView(spans: diff["answerSpans"].list, isTarget: true, fontSize: 16)
                            .frame(maxWidth: .infinity, alignment: .leading)
                        Text("↔").font(.system(size: 15, weight: .semibold)).foregroundStyle(Palette.muted)
                        HighlightedLettersView(spans: diff["partnerSpans"].list, isTarget: false, fontSize: 16)
                            .frame(maxWidth: .infinity, alignment: .leading)
                    }
                    .padding(.horizontal, 11).padding(.vertical, 7)
                    .background(Palette.wash.opacity(0.6), in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.8))

                    HStack(alignment: .top, spacing: 8) {
                        diffSideBox(word: answerWord, meaning: q["answerMeaning"].text, hook: q["answerHook"].text, isAnswer: true)
                        diffSideBox(word: diff["partnerWord"].text, meaning: diff["partnerMeaning"].text, hook: diff["partnerHook"].text, isAnswer: false)
                    }
                }
            }
        }
        .padding(13)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.accent.opacity(0.32), lineWidth: 0.85))
    }

    private func diffSideBox(word: String, meaning: String, hook: String, isAnswer: Bool) -> some View {
        VStack(alignment: .leading, spacing: 3) {
            Text(word)
                .font(.system(size: 12.5, weight: .bold))
                .foregroundStyle(isAnswer ? Palette.deep : Palette.ink)
            if !meaning.isEmpty {
                Text(meaning)
                    .font(.system(size: 11.5))
                    .foregroundStyle(Palette.ink)
                    .fixedSize(horizontal: false, vertical: true)
            }
            if !hook.isEmpty {
                Text("巧记：\(hook)")
                    .font(.system(size: 11))
                    .foregroundStyle(Palette.muted)
                    .fixedSize(horizontal: false, vertical: true)
                    .padding(.top, 2)
            }
        }
        .padding(9)
        .frame(maxWidth: .infinity, alignment: .topLeading)
        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.75))
    }

    private var summaryList: some View {
        let missedIDs = Set(missedQuestions.map { $0["id"].text })
        let ordered = questions.sorted {
            let a = missedIDs.contains($0["id"].text) ? 1 : 0
            let b = missedIDs.contains($1["id"].text) ? 1 : 0
            return a > b
        }
        return LazyVStack(alignment: .leading, spacing: 8) {
            ForEach(Array(ordered.enumerated()), id: \.offset) { _, q in
                let wasMissed = missedIDs.contains(q["id"].text)
                let answerWord = q["answerWord"].text
                let firstDiff = q["diffs"].list.first
                let firstPartner = q["sourcePartners"].list.first?.text ?? ""

                VStack(alignment: .leading, spacing: 6) {
                    HStack(spacing: 8) {
                        Text(wasMissed ? "本轮答错" : "一次答对")
                            .font(.system(size: 10.5, weight: .semibold))
                            .foregroundStyle(wasMissed ? Color(red: 0.78, green: 0.14, blue: 0.24) : Color(red: 0.05, green: 0.54, blue: 0.36))
                            .padding(.horizontal, 6.5).padding(.vertical, 2)
                            .background((wasMissed ? Color(red: 0.90, green: 0.22, blue: 0.32) : Color(red: 0.08, green: 0.72, blue: 0.48)).opacity(0.14), in: RoundedRectangle(cornerRadius: 6, style: .continuous))

                        if let diff = firstDiff {
                            HighlightedLettersView(spans: diff["answerSpans"].list, isTarget: true, fontSize: 15)
                            Text("↔").font(.system(size: 13)).foregroundStyle(Palette.muted)
                            HighlightedLettersView(spans: diff["partnerSpans"].list, isTarget: false, fontSize: 15)
                        } else {
                            Text(answerWord).font(.system(size: 15, weight: .bold))
                        }

                        Spacer(minLength: 6)
                        if !firstPartner.isEmpty {
                            MyConfusionButton(model: model, first: answerWord, second: firstPartner)
                            Button("形近区分") {
                                model.sheet = nil
                                model.openWordContrast(word: answerWord, mode: "similar", focusWord: firstPartner)
                            }
                            .buttonStyle(PillButtonStyle())
                        }
                        Button("查词") {
                            model.sheet = nil
                            model.lookup(answerWord)
                        }
                        .buttonStyle(PillButtonStyle())
                    }

                    let line = "\(answerWord)：\(q["answerMeaning"].text)"
                        + (firstDiff != nil ? "    |    \(firstDiff!["partnerWord"].text)：\(firstDiff!["partnerMeaning"].text)" : "")
                    Text(line)
                        .font(.system(size: 12))
                        .foregroundStyle(Palette.ink)
                        .fixedSize(horizontal: false, vertical: true)

                    if !q["answerHook"].text.isEmpty {
                        Text("巧记：\(q["answerHook"].text)")
                            .font(.system(size: 11.5))
                            .foregroundStyle(Palette.muted)
                            .fixedSize(horizontal: false, vertical: true)
                    }
                }
                .padding(12)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(wasMissed ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.45) : Palette.border, lineWidth: 0.85))
            }
        }
        .padding(.trailing, 4)
    }

    private var footerRow: some View {
        HStack {
            Text(footerHintText)
                .font(.system(size: 11))
                .foregroundStyle(Palette.muted)
            Spacer()
            if finished && !missedQuestions.isEmpty {
                Button("重练本轮错题 (\(missedQuestions.count))") {
                    Task { await retryMissed() }
                }
                .buttonStyle(MemoButtonStyle(accent: true))
                .disabled(busyRebuilding)
            }
            if answered || finished {
                Button(finished ? "再练一轮" : (currentIndex + 1 < questions.count ? "下一题 →" : "查看总结")) {
                    advance()
                }
                .buttonStyle(MemoButtonStyle(accent: !(finished && !missedQuestions.isEmpty)))
                .keyboardShortcut(.return, modifiers: [])
            }
        }
    }

    @ViewBuilder private var keyboardOverlay: some View {
        Group {
            if !finished && !answered && !isSpelling, let q = currentQuestion {
                let opts = q["options"].list
                ForEach(Array(opts.prefix(7).enumerated()), id: \.offset) { idx, opt in
                    Button("") { selectChoice(q: q, opt: opt) }
                        .keyboardShortcut(KeyEquivalent(Character("\(idx + 1)")), modifiers: [])
                }
                Button("") { triggerHint(q) }
                    .keyboardShortcut("h", modifiers: [])
            } else if finished || answered {
                Button("") { advance() }
                    .keyboardShortcut(.space, modifiers: [])
            }
        }
        .opacity(0)
        .frame(width: 0, height: 0)
        .allowsHitTesting(false)
    }

    private func spellingSteps(for q: J) -> [J] {
        let listed = q["spellingSteps"].list
        if !listed.isEmpty { return listed }
        return [.object([
            "word": .string(q["answerWord"].text),
            "phonetic": .string(q["answerPhonetic"].text),
            "meaning": .string(q["answerMeaning"].text),
            "promptMeaning": .string(q["promptMeaning"].text),
            "spellingHint": .string(q["spellingHint"].text)
        ])]
    }

    private func currentSpellingStep(for q: J) -> J {
        let steps = spellingSteps(for: q)
        let idx = min(max(0, spellingStepIndex), max(0, steps.count - 1))
        return steps[idx]
    }

    private var stepTitle: String {
        if finished { return "本轮抽测完成" }
        guard let q = currentQuestion else { return "" }
        let kindLabel = modes.first(where: { $0.id == q["kind"].text })?.label ?? "看义选词"
        if isSpelling && !answered {
            let steps = spellingSteps(for: q)
            if steps.count > 1 {
                return "第 \(currentIndex + 1) / \(max(1, questions.count)) 题 · \(kindLabel)（本组第 \(spellingStepIndex + 1) / \(steps.count) 词）"
            }
        }
        return "第 \(currentIndex + 1) / \(max(1, questions.count)) 题 · \(kindLabel)"
    }

    private var footerHintText: String {
        if finished { return "按回车或点「再练一轮」重新出题；答错的词对已置顶，可一键加入我的形近词。" }
        if answered { return "按空格或回车进入下一题" }
        if isSpelling {
            let stepsCount = currentQuestion.map { spellingSteps(for: $0).count } ?? 1
            return stepsCount > 1
                ? "拼写当前单词后按回车检查，拼对后自动切换本组下一个词（按权重排序）"
                : "输入拼写后按回车检查，拼错两次将揭晓答案"
        }
        let n = currentQuestion?["options"].list.count ?? 4
        return "快捷键：数字键 1–\(n) 选择 · H 查看提示"
    }

    private func questionHeadline(_ q: J) -> String {
        switch q["kind"].text {
        case "spelling":
            let steps = spellingSteps(for: q)
            if answered && steps.count > 1 {
                return "本组 \(steps.count) 个形近词拼写完成"
            }
            let active = currentSpellingStep(for: q)
            return "拼出表示「\(active["promptMeaning"].text)」的单词"
        case "word-to-meaning": return "「\(q["answerWord"].text)」的意思是？"
        default: return "哪个词表示「\(q["promptMeaning"].text)」？"
        }
    }

    private func hintLine(_ q: J) -> String {
        let word = q["answerWord"].text
        let phonetic = q["answerPhonetic"].text
        switch q["kind"].text {
        case "spelling":
            let active = currentSpellingStep(for: q)
            return "拼写线索：\(formatMask(active["word"].text))（\(active["spellingHint"].text)）"
        case "word-to-meaning":
            return phonetic.isEmpty ? "已朗读 \(word)，注意结合发音与拼写特征分辨" : "读音提示：\(word) \(phonetic)"
        default:
            return phonetic.isEmpty ? "提示：\(word.count) 个字母（已朗读发音）" : "音标提示：\(phonetic)（\(word.count) 个字母，已朗读发音）"
        }
    }

    private func formatMask(_ word: String) -> String {
        let chars = Array(word.trimmed)
        guard chars.count > 2 else { return String(repeating: "_", count: chars.count) }
        return "\(chars.first!) \(Array(repeating: "_", count: chars.count - 2).joined(separator: " ")) \(chars.last!)"
    }

    private func partnerForSave(_ q: J) -> String? {
        let p = lastWrongPartner ?? q["sourcePartners"].list.first?.text
        guard let p, !p.isEmpty, p.caseInsensitiveCompare(q["answerWord"].text) != .orderedSame else { return nil }
        return p
    }

    private func triggerHint(_ q: J) {
        showHint = true
        let wordToSpeak = q["kind"].text == "spelling" && !answered
            ? currentSpellingStep(for: q)["word"].text
            : q["answerWord"].text
        model.speakWord(wordToSpeak, accent: .american)
    }

    private func recordOutcome(_ q: J, firstTryRight: Bool, wrongChoice: String? = nil) {
        guard !recordedResult else { return }
        recordedResult = true
        let partners = q["sourcePartners"].list.map(\.text)
        let groupKey = q["groupKey"].text
        let missedList = Array(missedSpellingWords)
        let masteredList = Array(masteredSpellingWords)
        Task {
            await model.recordConfusionQuizResult(
                word: q["answerWord"].text,
                partners: partners,
                correct: firstTryRight,
                wrongChoice: wrongChoice,
                groupKey: groupKey.isEmpty ? nil : groupKey,
                missedWords: missedList,
                masteredStepWords: masteredList
            )
        }
    }

    private func markCorrect(_ q: J) {
        answered = true
        if !missedCurrent {
            firstTryCorrect += 1
            recordOutcome(q, firstTryRight: true)
        } else {
            recordOutcome(q, firstTryRight: false, wrongChoice: lastWrongPartner)
        }
        let phonetic = q["answerPhonetic"].text
        feedback = "✓ 正确！\(q["answerWord"].text)\(phonetic.isEmpty ? "" : " \(phonetic)")：\(q["answerMeaning"].text)"
        feedbackCorrect = true
        model.speakWord(q["answerWord"].text, accent: .american)
    }

    private func registerMiss(_ q: J, message: String, wrongPartner: String? = nil) {
        if let wrongPartner, !wrongPartner.isEmpty { lastWrongPartner = wrongPartner }
        if !missedCurrent {
            missedCurrent = true
            missedQuestions.append(q)
            recordOutcome(q, firstTryRight: false, wrongChoice: wrongPartner)
        }
        feedback = message
        feedbackCorrect = false
    }

    private func selectChoice(q: J, opt: J) {
        let pickedWord = opt["word"].text
        if pickedWord.caseInsensitiveCompare(q["answerWord"].text) == .orderedSame {
            markCorrect(q)
            return
        }
        wrongPickedWords.insert(pickedWord.lowercased())
        let msg = isWordToMeaning
            ? "✗ 「\(opt["promptMeaning"].text)」是 \(pickedWord) 的意思，不是 \(q["answerWord"].text)，再试试！"
            : "✗ \(pickedWord) 表示「\(opt["promptMeaning"].text)」，再仔细分辨一下！"
        registerMiss(q, message: msg, wrongPartner: pickedWord)
    }

    private func finishSpellingStep(_ q: J, step: J, missedThisStep: Bool, skippedAfterReveal: Bool = false) {
        let steps = spellingSteps(for: q)
        let stepWord = step["word"].text
        let stepPhonetic = step["phonetic"].text
        let stepMeaning = step["meaning"].text
        completedSpellingSteps.append((word: stepWord, meaning: stepMeaning, missed: missedThisStep))
        if missedThisStep {
            missedSpellingWords.insert(stepWord)
        } else {
            masteredSpellingWords.insert(stepWord)
        }

        if spellingStepIndex + 1 < steps.count {
            spellingStepIndex += 1
            spellingAttempts = 0
            spellingStepMissed = false
            spellingStepRevealed = false
            spellingText = ""
            showHint = false
            feedback = skippedAfterReveal
                ? "已记录 \(stepWord)（\(stepMeaning)）— 继续拼写本组第 \(spellingStepIndex + 1) / \(steps.count) 词"
                : "✓ 正确！\(stepWord)\(stepPhonetic.isEmpty ? "" : " \(stepPhonetic)")：\(stepMeaning) — 请继续拼写本组第 \(spellingStepIndex + 1) / \(steps.count) 词"
            feedbackCorrect = !skippedAfterReveal
            return
        }

        answered = true
        if !missedCurrent {
            firstTryCorrect += 1
            recordOutcome(q, firstTryRight: true)
            feedback = steps.count > 1
                ? "✓ 全部正确！本组 \(steps.count) 个形近词一次全部拼对。"
                : "✓ 正确！\(stepWord)\(stepPhonetic.isEmpty ? "" : " \(stepPhonetic)")：\(stepMeaning)"
            feedbackCorrect = true
        } else {
            recordOutcome(q, firstTryRight: false, wrongChoice: lastWrongPartner)
            feedback = skippedAfterReveal
                ? "✗ 正确拼写是 \(stepWord)：\(stepMeaning)（本组 \(steps.count) 词已完成）"
                : "✓ \(stepWord) 拼写正确！本组 \(steps.count) 词已全部完成，易错词已记录待巩固。"
            feedbackCorrect = !skippedAfterReveal
        }
    }

    private func checkSpelling(_ q: J) {
        guard !answered else { return }
        let typed = spellingText.trimmed
        guard !typed.isEmpty else { return }
        let steps = spellingSteps(for: q)
        let step = currentSpellingStep(for: q)
        let stepWord = step["word"].text
        let stepMeaning = step["meaning"].text
        if typed.caseInsensitiveCompare(stepWord) == .orderedSame {
            model.speakWord(stepWord, accent: .american)
            finishSpellingStep(q, step: step, missedThisStep: spellingStepMissed)
            return
        }
        spellingAttempts += 1
        spellingStepMissed = true
        missedSpellingWords.insert(stepWord)
        if !missedCurrent {
            missedCurrent = true
            missedQuestions.append(q)
        }

        let matchedStep = steps.first {
            $0["word"].text.caseInsensitiveCompare(stepWord) != .orderedSame
                && $0["word"].text.caseInsensitiveCompare(typed) == .orderedSame
        }
        let matchedDiff = q["diffs"].list.first { $0["partnerWord"].text.caseInsensitiveCompare(typed) == .orderedSame }
        let partnerHit = matchedStep?["word"].text
            ?? matchedDiff?["partnerWord"].text
            ?? q["sourcePartners"].list.map(\.text).first { $0.caseInsensitiveCompare(typed) == .orderedSame }
        let partnerMeaning = matchedStep?["meaning"].text ?? matchedDiff?["partnerMeaning"].text ?? ""
        if let partnerHit, !partnerHit.isEmpty {
            lastWrongPartner = partnerHit
            missedSpellingWords.insert(partnerHit)
        }

        if spellingAttempts >= 2 {
            model.speakWord(stepWord, accent: .american)
            if spellingStepIndex + 1 >= steps.count {
                finishSpellingStep(q, step: step, missedThisStep: true, skippedAfterReveal: true)
                return
            }
            spellingStepRevealed = true
            feedback = partnerHit != nil && !partnerMeaning.isEmpty
                ? "✗ 「\(typed)」是易混词（\(partnerMeaning)）；正确拼写是 \(stepWord)（\(stepMeaning)），请拼写正确以进入下一个词"
                : "✗ 正确拼写是 \(stepWord)（\(stepMeaning)），请拼写正确以进入下一个词"
            feedbackCorrect = false
            return
        }
        feedback = partnerHit != nil && !partnerMeaning.isEmpty
            ? "✗ 你拼成了易混词 \(partnerHit!)（\(partnerMeaning)），再试一次！"
            : "✗ 「\(typed)」拼得不对，再试一次（可点「提示」看字母线索）。"
        feedbackCorrect = false
    }

    private func advance() {
        if finished {
            Task { await rebuild(mode: currentMode) }
            return
        }
        guard answered else { return }
        currentIndex += 1
        resetQuestionState()
        if currentIndex >= questions.count { finished = true }
    }

    private func resetQuestionState() {
        answered = false
        missedCurrent = false
        recordedResult = false
        spellingText = ""
        spellingAttempts = 0
        spellingStepIndex = 0
        spellingStepMissed = false
        spellingStepRevealed = false
        completedSpellingSteps = []
        missedSpellingWords = []
        masteredSpellingWords = []
        wrongPickedWords = []
        showHint = false
        feedback = ""
        feedbackCorrect = false
        lastWrongPartner = nil
    }

    private func applyNewRound(_ next: J) {
        round = next
        currentMode = next["mode"].text.isEmpty ? currentMode : next["mode"].text
        currentIndex = 0
        firstTryCorrect = 0
        missedQuestions = []
        finished = false
        resetQuestionState()
    }

    private func rebuild(mode: String) async {
        guard !busyRebuilding else { return }
        busyRebuilding = true
        defer { busyRebuilding = false }
        if let next = await model.rebuildConfusionQuiz(mode: mode) {
            applyNewRound(next)
        } else if round["scope"].text == "mine" {
            feedback = "今天这些形近词已全部抽测过，同一天内不再重复抽取，明天会自动恢复。"
            feedbackCorrect = false
        }
    }

    private func retryMissed() async {
        guard !busyRebuilding, !missedQuestions.isEmpty else { return }
        busyRebuilding = true
        defer { busyRebuilding = false }
        if let next = await model.retryConfusionQuiz(missed: missedQuestions, mode: currentMode) {
            applyNewRound(next)
        }
    }
}
