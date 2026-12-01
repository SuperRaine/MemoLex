import SwiftUI

struct MorphemeGroupPracticeView: View {
    @ObservedObject var model: AppModel
    let group: J
    @State private var questions: [J] = []
    @State private var currentIndex = 0
    @State private var firstTryCorrect = 0
    @State private var answeredCorrectly = false
    @State private var missedCurrent = false
    @State private var wrongPicked: Set<String> = []
    @State private var showAffixHint = false
    @State private var feedback = ""
    @State private var feedbackCorrect = false
    @State private var finished = false
    @State private var spellingText = ""
    @State private var spellingAttempts = 0
    @State private var recordedMiss = false

    private var rootForm: String { group["rootForm"].text }
    private var rootMeaning: String { group["rootMeaning"].text }
    private var members: [J] { group["members"].list }
    /// The question itself: `answer` and `choices` are indexes into `members`.
    private var question: J? {
        guard !finished, questions.indices.contains(currentIndex) else { return nil }
        return questions[currentIndex]
    }
    /// The member being asked for.
    private var currentQuestion: J? {
        guard let question, members.indices.contains(question["answer"].integer) else { return nil }
        return members[question["answer"].integer]
    }
    private var isSpelling: Bool { question.map { $0["choices"].list.isEmpty } ?? false }
    /// A handbook-quiz question replayed with its Chinese meaning options.
    private var isTextQuestion: Bool { currentQuestion?["isText"].flag ?? false }
    private var choiceMembers: [J] {
        (question?["choices"].list ?? []).map(\.integer).filter { members.indices.contains($0) }.map { members[$0] }
    }
    private var reviewMembers: [J] {
        var seen = Set<Int>()
        return questions.map { $0["answer"].integer }.filter { members.indices.contains($0) && seen.insert($0).inserted }.map { members[$0] }
    }
    /// Set for a mixed 「练这组」 mistake review, whose questions each use their own family.
    private var mixedTitle: String { group["title"].text }

    private var subtitle: String {
        if !mixedTitle.isEmpty {
            return rootForm == "词根词缀错题"
                ? "共 \(group["questions"].list.count) 题，答错过的题目按当时的选项重做，其余题目从词族中出题。"
                : "共 \(group["questions"].list.count) 题，每题的选项都来自这个单词所在的词族。"
        }
        let family = group["familyCount"].integer
        if members.count == 2 { return "这组只有两个词，看释义拼出单词。" }
        if family > members.count { return "词族共 \(family) 个词，本轮随机取 \(members.count) 个；每题重新抽取答案和选项。" }
        return "词族共 \(members.count) 个词；每题重新抽取答案和选项。"
    }

    var body: some View {
        let cols = Array(repeating: GridItem(.flexible(), spacing: 10), count: 2)
        VStack(spacing: 0) {
            DialogHeader(title: mixedTitle.isEmpty ? "\(group["formKind"].text)「\(rootForm)」同组辨析" : mixedTitle) { model.sheet = nil }
            VStack(alignment: .leading, spacing: 12) {
                HStack(alignment: .center, spacing: 10) {
                    VStack(alignment: .leading, spacing: 3) {
                        Text(mixedTitle.isEmpty ? "\(group["formKind"].text) \(rootForm)（\(rootMeaning)）· 词族辨析" : mixedTitle)
                            .font(.system(size: 19, weight: .bold))
                        Text(subtitle)
                            .font(.system(size: 11.5))
                            .foregroundStyle(Palette.muted)
                    }
                    Spacer()
                    let doneCount = finished ? questions.count : (currentIndex + (answeredCorrectly ? 1 : 0))
                    Text("一次答对 \(firstTryCorrect) / \(doneCount)")
                        .font(.system(size: 11.5, weight: .semibold))
                        .foregroundStyle(Palette.deep)
                        .padding(.horizontal, 10).padding(.vertical, 4)
                        .background(Palette.wash, in: Capsule())
                        .overlay(Capsule().strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.8))
                    Button("重新出题") { startQuiz(newRound: true) }
                        .buttonStyle(MemoButtonStyle(compact: true))
                }

                // Question card
                VStack(alignment: .leading, spacing: 8) {
                    HStack {
                        Text(finished
                             ? "本轮练习完成"
                             : "第 \(currentIndex + 1) / \(max(1, questions.count)) 题 · \(isSpelling ? "拼写单词" : isTextQuestion ? "选择正确的含义" : "选择对应的英文单词")")
                            .font(.system(size: 11.5, weight: .semibold))
                            .foregroundStyle(Palette.deep)
                        Spacer()
                        if !finished && !answeredCorrectly && !isTextQuestion {
                            Button("词缀提示") { showAffixHint = true }
                                .buttonStyle(PillButtonStyle())
                                .help("查看本题正确答案的词缀线索")
                        }
                    }

                    if finished {
                        Text(firstTryCorrect == questions.count
                             ? "全部答对！本轮 \(questions.count) 题都是一次答对。"
                             : "完成本轮练习（一次答对 \(firstTryCorrect) / \(questions.count)），下面是本轮出现过的答案。")
                            .font(.system(size: 17, weight: .bold))
                            .fixedSize(horizontal: false, vertical: true)
                    } else if let current = currentQuestion {
                        Text(isSpelling ? "拼出表示「\(current["promptMeaning"].text)」的单词"
                             : !(question?["prompt"].text ?? "").isEmpty ? question?["prompt"].text ?? ""
                             : "哪个词表示「\(current["promptMeaning"].text)」？")
                            .font(.system(size: 18, weight: .bold))
                            .fixedSize(horizontal: false, vertical: true)
                        if showAffixHint {
                            Text(affixHintText(for: current))
                                .font(.system(size: 12))
                                .foregroundStyle(Palette.deep)
                        }
                    }

                    if !feedback.isEmpty {
                        Text(feedback)
                            .font(.system(size: 12.5, weight: .semibold))
                            .foregroundStyle(feedbackCorrect
                                             ? Color(red: 0.06, green: 0.54, blue: 0.36)
                                             : Color(red: 0.78, green: 0.16, blue: 0.26))
                            .fixedSize(horizontal: false, vertical: true)
                    }
                }
                .padding(16)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Palette.wash.opacity(0.65), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.85))

                ScrollView {
                    if finished {
                        LazyVGrid(columns: cols, spacing: 10) {
                            ForEach(Array(reviewMembers.enumerated()), id: \.offset) { index, member in
                                memberCard(member: member, index: index, revealAll: true)
                            }
                        }
                        .padding(.vertical, 2)
                    } else if isSpelling, let current = currentQuestion {
                        VStack(alignment: .leading, spacing: 8) {
                            Text(answeredCorrectly ? current["word"].text : "\(current["word"].text.count) 个字母 · 含「\(rootForm.trimmingCharacters(in: CharacterSet(charactersIn: "-")))」")
                                .font(.system(size: 15, weight: .semibold))
                                .foregroundStyle(Palette.muted)
                            HStack(spacing: 8) {
                                TextField("输入单词", text: $spellingText)
                                    .textFieldStyle(.roundedBorder)
                                    .font(.system(size: 18))
                                    .disabled(answeredCorrectly)
                                    .onSubmit { checkSpelling() }
                                Button("检查") { checkSpelling() }
                                    .buttonStyle(MemoButtonStyle(accent: true))
                                    .disabled(answeredCorrectly)
                            }
                        }
                        .padding(.horizontal, 4).padding(.top, 6)
                    } else {
                        LazyVGrid(columns: cols, spacing: 10) {
                            ForEach(Array(choiceMembers.enumerated()), id: \.offset) { index, member in
                                memberCard(member: member, index: index, revealAll: answeredCorrectly)
                            }
                        }
                        .padding(.vertical, 2)
                    }
                }

                HStack {
                    Text(finished
                         ? "「再练一轮」会重新抽题。点卡片上的「查词」可回主界面查看完整例句与助记。"
                         : answeredCorrectly
                            ? "按空格或回车进入下一题，也可点卡片上的「查词」深入查看"
                            : isSpelling
                                ? "输入后按回车检查，拼错两次会显示答案"
                                : !mixedTitle.isEmpty ? "快捷键：数字键 1–\(choiceMembers.count) 选择"
                                : "快捷键：数字键 1–\(choiceMembers.count) 选择单词 · 每题的答案和选项都重新抽取")
                        .font(.system(size: 11))
                        .foregroundStyle(Palette.muted)
                    Spacer()
                    if answeredCorrectly || finished {
                        Button(finished ? "再练一轮" : (currentIndex + 1 < questions.count ? "下一题 →" : "查看总结")) {
                            advance()
                        }
                        .buttonStyle(MemoButtonStyle(accent: true))
                        .keyboardShortcut(.return, modifiers: [])
                    }
                }
            }
            .padding(22)
            .overlay {
                Group {
                    if !finished && !answeredCorrectly && !isSpelling {
                        ForEach(Array(choiceMembers.prefix(4).enumerated()), id: \.offset) { idx, member in
                            Button("") { selectChoice(member) }
                                .keyboardShortcut(KeyEquivalent(Character("\(idx + 1)")), modifiers: [])
                        }
                    } else if finished || answeredCorrectly {
                        Button("") { advance() }
                            .keyboardShortcut(.space, modifiers: [])
                    }
                }
                .opacity(0)
                .frame(width: 0, height: 0)
                .allowsHitTesting(false)
            }
        }
        .frame(width: 740, height: min(650, (NSScreen.main?.visibleFrame.height ?? 760) - 60))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .onAppear { startQuiz(newRound: false) }
    }

    private func memberCard(member: J, index: Int, revealAll: Bool) -> some View {
        let word = member["word"].text
        let meaning = member["meaning"].text
        let isAnswer = currentQuestion?["word"].text.caseInsensitiveCompare(word) == .orderedSame
        let isWrong = wrongPicked.contains(word.lowercased())
        let isText = member["isText"].flag
        let showDetail = (revealAll || isWrong) && !isText

        let bgColor: Color = {
            if revealAll && isAnswer { return Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14) }
            if isWrong { return Color(red: 0.96, green: 0.25, blue: 0.37).opacity(0.11) }
            return Palette.paper
        }()
        let borderColor: Color = {
            if revealAll && isAnswer { return Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.65) }
            if isWrong { return Color(red: 0.96, green: 0.25, blue: 0.37).opacity(0.55) }
            return Palette.border
        }()

        return VStack(alignment: .leading, spacing: 7) {
            HStack(spacing: 6) {
                if !finished {
                    Text("\(index + 1)")
                        .font(.system(size: 10.5, weight: .bold))
                        .foregroundStyle(Palette.muted)
                        .frame(width: 20, height: 20)
                        .background(Palette.wash, in: Circle())
                }
                Text(word)
                    .font(.system(size: isText ? 13.5 : 16.5, weight: isText ? .semibold : .bold))
                    .foregroundStyle(Palette.ink)
                    .fixedSize(horizontal: false, vertical: true)
                Spacer(minLength: 4)
                // Question cards carry no hints: no 查过/收藏 tag, and 查词 only in the round summary.
                if finished && !isText {
                    Button("查词") {
                        model.sheet = nil
                        model.lookup(word)
                    }
                    .buttonStyle(PillButtonStyle())
                    .help("在主界面查看「\(word)」")
                }
            }

            let segments = member["segments"].list
            MorphemeFlowLayout(spacing: 4, lineSpacing: 4, expandLast: false) {
                ForEach(Array(segments.enumerated()), id: \.offset) { segIdx, seg in
                    if segIdx > 0 {
                        Text("+")
                            .font(.system(size: 10.5, weight: .bold))
                            .foregroundStyle(Palette.accent.opacity(0.8))
                    }
                    let isRoot = seg["isTargetRoot"].flag
                    let segMeaning = seg["meaning"].text
                    let segRole = seg["role"].text
                    VStack(alignment: .leading, spacing: 1) {
                        HStack(spacing: 4) {
                            Text(seg["form"].text)
                                .font(.system(size: 13, weight: .bold))
                                .foregroundStyle(isRoot ? Palette.muted : Palette.deep)
                            if showDetail && !isRoot && !segRole.isEmpty {
                                Text(segRole)
                                    .fixedSize()
                                    .font(.system(size: 8.5, weight: .semibold))
                                    .foregroundStyle(Palette.deep.opacity(0.85))
                            }
                        }
                        if showDetail && !segMeaning.isEmpty {
                            Text(segMeaning)
                                .font(.system(size: 9.5))
                                .foregroundStyle(Palette.muted)
                        }
                    }
                    .padding(.horizontal, 6).padding(.vertical, 2)
                    .background(isRoot ? Palette.canvas : Palette.wash, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 6, style: .continuous).strokeBorder(isRoot ? Palette.border : Palette.accent.opacity(0.32), lineWidth: 0.8))
                }
            }

            if isText {
                // A meaning option is its own text: nothing more to reveal.
                EmptyView()
            } else if showDetail {
                Text(meaning)
                    .font(.system(size: 12))
                    .foregroundStyle(isAnswer && revealAll ? Palette.ink : Palette.muted)
                    .lineSpacing(2)
                    .multilineTextAlignment(.leading)
                    .fixedSize(horizontal: false, vertical: true)
            } else {
                Text("点击选择此词")
                    .font(.system(size: 11))
                    .foregroundStyle(Palette.muted.opacity(0.75))
            }
            Spacer(minLength: 0)
        }
        .padding(12)
        .frame(maxWidth: .infinity, minHeight: 110, alignment: .topLeading)
        .background(bgColor, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(borderColor, lineWidth: (revealAll && isAnswer) ? 1.5 : 0.9))
        .contentShape(RoundedRectangle(cornerRadius: 11, style: .continuous))
        .onTapGesture {
            if !finished && !answeredCorrectly { selectChoice(member) }
        }
    }

    private func affixHintText(for member: J) -> String {
        let affixes = member["segments"].list.filter { !$0["isTargetRoot"].flag }
        if affixes.isEmpty {
            return "构词线索：\(member["explanation"].text)"
        }
        let pieces = affixes.map { seg -> String in
            let form = seg["form"].text
            let mean = seg["meaning"].text
            let role = seg["role"].text
            let tag = role.isEmpty ? "" : "\(role)："
            return mean.isEmpty ? (role.isEmpty ? form : "\(form)（\(role)）") : "\(form)（\(tag)\(mean)）"
        }
        return "词缀线索：" + pieces.joined(separator: " ＋ ")
    }

    private func startQuiz(newRound: Bool) {
        let provided = group["questions"].list
        if !mixedTitle.isEmpty {
            // A mixed review keeps each question's own family options; only the order changes.
            questions = newRound ? provided.shuffled() : provided
        } else {
            questions = newRound || provided.isEmpty ? Self.buildRound(memberCount: members.count, count: max(provided.count, 10), clashes: group["clashes"].list.map { Set($0.list.map { $0.integer }) }) : provided
        }
        currentIndex = 0
        firstTryCorrect = 0
        answeredCorrectly = false
        missedCurrent = false
        wrongPicked = []
        showAffixHint = false
        feedback = ""
        feedbackCorrect = false
        finished = false
        spellingText = ""
        spellingAttempts = 0
        recordedMiss = false
    }

    /// Mirrors MorphemeGroupPractice.BuildRound in the shared core: each answer is drawn
    /// independently and each question gets its own options; two words means spelling.
    /// clashes[i]: members never shown with member i (synonyms, spelling variants).
    static func buildRound(memberCount: Int, count: Int, clashes: [Set<Int>] = []) -> [J] {
        guard memberCount >= 2 else { return [] }
        func clash(_ a: Int, _ b: Int) -> Bool { a < clashes.count && clashes[a].contains(b) }
        var result: [J] = []
        var previous = Set<Int>()
        for _ in 0..<count {
            let answer = Int.random(in: 0..<memberCount)
            if memberCount == 2 {
                result.append(.object(["answer": .number(Double(answer)), "choices": .array([])]))
                continue
            }
            // Synonyms of the answer, or of another option, are never shown together.
            let usable = (0..<memberCount).filter { $0 != answer && !clash($0, answer) }.count
            if usable <= 1 {
                result.append(.object(["answer": .number(Double(answer)), "choices": .array([])]))
                continue
            }
            var choices: [Int] = []
            for _ in 0..<8 {
                var others: [Int] = []
                for i in (0..<memberCount).shuffled() where others.count < 3 {
                    if i == answer || clash(i, answer) || others.contains(where: { clash($0, i) }) { continue }
                    others.append(i)
                }
                choices = (others + [answer]).shuffled()
                if usable < 4 || Set(choices) != previous { break }
            }
            previous = Set(choices)
            result.append(.object(["answer": .number(Double(answer)), "choices": .array(choices.map { .number(Double($0)) })]))
        }
        return result
    }

    // 「练这组」 mistakes go to the mistake book's 练这组 category, one per word, with the word's own family.
    private func recordMiss(_ current: J, answer: String) {
        guard !recordedMiss else { return }
        recordedMiss = true
        let word = current["word"].text
        // A word from a 词根词缀 mistake review counts toward that handbook entry.
        let guide = current["guideEntryId"].text
        if !guide.isEmpty {
            // Keep the options shown, so the review asks this question the same way.
            let shown = choiceMembers.map { $0["word"].text }
            let asked = question?["prompt"].text ?? ""
            var params: [String: J] = [
                "entryId": .string(guide), "correct": .bool(false), "chosen": .string(answer),
                "prompt": .string(asked.isEmpty ? "哪个词表示「\(current["promptMeaning"].text)」？" : asked), "answer": .string(word),
                "kind": .string(current["isText"].flag ? "text" : "word")
            ]
            if shown.count >= 2 { params["options"] = J.strings(shown) }
            Task {
                _ = try? await model.core.request("guideQuiz.record", params)
                await model.refreshMistakeBook()
            }
            return
        }
        let form = current["groupForm"].text.isEmpty ? rootForm : current["groupForm"].text
        let sense = current["groupForm"].text.isEmpty ? rootMeaning : current["groupMeaning"].text
        let kind = form.hasSuffix("-") ? "前缀" : form.hasPrefix("-") ? "后缀" : "词根"
        let prompt = "\(kind)「\(form)」：哪个词表示「\(current["promptMeaning"].text)」？"
        Task {
            _ = await model.recordMistakeWrong(word: word, reason: "group", wrongInput: answer,
                                               contextSentence: prompt, contextTranslation: current["explanation"].text,
                                               contextItemId: "group:\(form)|\(sense)")
        }
    }

    private func markCorrect(_ word: String, explanation: String) {
        answeredCorrectly = true
        if !missedCurrent {
            firstTryCorrect += 1
            let guide = currentQuestion?["guideEntryId"].text ?? ""
            if guide.isEmpty {
                Task { _ = await model.recordMistakeRight(word: word, category: "group") }
            } else {
                Task {
                    _ = try? await model.core.request("guideQuiz.record", ["entryId": .string(guide), "correct": .bool(true)])
                    await model.refreshMistakeBook()
                }
            }
        }
        let isText = currentQuestion?["isText"].flag ?? false
        feedback = isText ? "✓ 正确！\(explanation)" : "✓ 正确！\(word)：\(explanation)"
        feedbackCorrect = true
        if !isText { model.speakWord(word, accent: .american) }
    }

    private func checkSpelling() {
        guard !finished, !answeredCorrectly, let current = currentQuestion else { return }
        let typed = spellingText.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !typed.isEmpty else { return }
        let word = current["word"].text
        if typed.caseInsensitiveCompare(word) == .orderedSame {
            markCorrect(word, explanation: current["explanation"].text)
            return
        }
        missedCurrent = true
        recordMiss(current, answer: typed)
        spellingAttempts += 1
        feedbackCorrect = false
        if spellingAttempts >= 2 {
            answeredCorrectly = true
            feedback = "✗ 正确拼写是 \(word)：\(current["explanation"].text)"
            model.speakWord(word, accent: .american)
        } else {
            feedback = "✗ 「\(typed)」拼得不对，再试一次。"
        }
    }

    private func selectChoice(_ picked: J) {
        guard !finished, !answeredCorrectly, let current = currentQuestion else { return }
        let pickedWord = picked["word"].text
        let currentWord = current["word"].text
        if pickedWord.caseInsensitiveCompare(currentWord) == .orderedSame {
            markCorrect(currentWord, explanation: current["explanation"].text)
        } else {
            missedCurrent = true
            recordMiss(current, answer: pickedWord)
            wrongPicked.insert(pickedWord.lowercased())
            feedback = picked["isText"].flag ? "✗ 「\(pickedWord)」不对，再看看其他选项。"
                : picked["promptMeaning"].text.isEmpty ? "✗ \(pickedWord) 不对，再看看其他词。"
                : "✗ \(pickedWord) 表示「\(picked["promptMeaning"].text)」，再看看其他词缀！"
            feedbackCorrect = false
        }
    }

    private func advance() {
        if finished {
            startQuiz(newRound: true)
            return
        }
        guard answeredCorrectly else { return }
        currentIndex += 1
        answeredCorrectly = false
        missedCurrent = false
        wrongPicked = []
        showAffixHint = false
        feedback = ""
        spellingText = ""
        spellingAttempts = 0
        recordedMiss = false
        if currentIndex >= questions.count { finished = true }
    }
}
