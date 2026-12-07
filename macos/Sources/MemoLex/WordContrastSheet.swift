import AppKit
import SwiftUI

struct WordContrastSheet: View {
    @ObservedObject var model: AppModel
    @State private var selectedWord: String? = nil
    @State private var confusionText: J = .null

    private var report: J { model.contrastReport ?? .null }
    private var isSimilar: Bool { report["mode"].text == "similar" }
    private var isDerivative: Bool { report["mode"].text == "derivative" }
    private var allowConfusionPair: Bool { isSimilar || isDerivative }
    private var modeTitle: String { report["modeTitle"].text }
    private var targetWord: String { report["targetWord"].text }
    private var items: [J] { report["items"].list }

    private var visibleItems: [J] {
        guard let selected = selectedWord, !selected.isEmpty else { return items }
        return items.filter { $0["word"].text.caseInsensitiveCompare(selected) == .orderedSame }
    }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: "\(modeTitle) · \(targetWord)") { model.sheet = nil }

            VStack(alignment: .leading, spacing: 10) {
                headerArea

                if items.count > 1 {
                    MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                        chipButton(label: "全部 (\(items.count))", value: nil)
                        ForEach(Array(items.enumerated()), id: \.offset) { _, item in
                            let w = item["word"].text
                            chipButton(label: w, value: w)
                        }
                    }
                }

                ScrollView {
                    if items.isEmpty {
                        Text(isSimilar ? "暂未收录该词的形近词。" : (isDerivative ? "暂未收录该词的派生词。" : "暂未收录该词的近义词。"))
                            .font(.system(size: 13))
                            .foregroundStyle(Palette.muted)
                            .frame(maxWidth: .infinity)
                            .padding(.top, 42)
                    } else {
                        LazyVStack(alignment: .leading, spacing: 10) {
                            ForEach(Array(visibleItems.enumerated()), id: \.offset) { index, item in
                                Group {
                                    if allowConfusionPair {
                                        similarCard(item)
                                    } else {
                                        synonymCard(item)
                                    }
                                }
                                .hoverOutline()
                                .staggeredAppear(index)
                            }
                        }
                        .id(selectedWord ?? "")
                        .padding(.trailing, 4)
                    }
                }
            }
            .padding(22)
        }
        .frame(width: 780, height: min(700, (NSScreen.main?.visibleFrame.height ?? 780) - 58))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .task {
            if allowConfusionPair { confusionText = (try? await model.core.request("confusion.text")) ?? .null }
        }
    }

    private var headerArea: some View {
        let phonetic = report["targetPhonetic"].text
        let meaning = report["targetMeaning"].text

        return VStack(alignment: .leading, spacing: 5) {
            HStack(spacing: 8) {
                Text("\(modeTitle) · \(targetWord)")
                    .font(.system(size: 19, weight: .bold))
                if !phonetic.isEmpty {
                    Text(phonetic)
                        .font(.system(size: 12.5))
                        .foregroundStyle(Palette.muted)
                }
                if !meaning.isEmpty {
                    Text(meaning)
                        .font(.system(size: 12.5))
                        .foregroundStyle(Palette.muted)
                        .lineLimit(1)
                }
                Spacer()
                if allowConfusionPair && confusionText != .null {
                    Button(confusionText["listTitle"].text) { model.sheet = .myConfusions }
                        .buttonStyle(PillButtonStyle())
                        .help(confusionText["listOpenTooltip"].text)
                        .padding(.trailing, 6)
                }
                Button("英音") { model.speakWord(targetWord, accent: .british) }
                    .buttonStyle(PillButtonStyle())
                Button("美音") { model.speakWord(targetWord, accent: .american) }
                    .buttonStyle(PillButtonStyle())
            }

            if !items.isEmpty {
                let listName = confusionText["listTitle"].text
                Text(isSimilar
                     ? "共 \(items.count) 个形近词 · 逐组高亮拼写差异并对比释义与巧记（点击单词跳转查词）"
                     : (isDerivative
                        ? "共 \(items.count) 个派生词 · 高亮词缀与拼写变化、对比词性释义，易混词对可加入\(listName.isEmpty ? "形近词列表" : listName)（点击单词跳转查词）"
                        : "共 \(items.count) 个近义词 · 对比同义下的用法方向、语域、词性与搭配（点击单词跳转查词）"))
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.muted)
            }
        }
    }

    private func chipButton(label: String, value: String?) -> some View {
        let active: Bool = {
            if let value, let selectedWord {
                return value.caseInsensitiveCompare(selectedWord) == .orderedSame
            }
            return value == nil && selectedWord == nil
        }()
        return Button(label) {
            selectedWord = value
        }
        .font(.system(size: 11.5, weight: active ? .semibold : .medium))
        .foregroundStyle(active ? Color.white : Palette.deep)
        .padding(.horizontal, 10).padding(.vertical, 4)
        .background(active ? Palette.accent : Palette.wash, in: Capsule())
        .overlay(Capsule().strokeBorder(active ? Palette.accent : Palette.accent.opacity(0.28), lineWidth: 0.8))
        .buttonStyle(.plain)
    }

    private func cardHeader(_ item: J, isFocused: Bool) -> some View {
        let word = item["word"].text
        let phonetic = item["phonetic"].text
        let posSummary = item["posSummary"].text
        let posDiff = posSummary.contains("不同")

        return HStack(spacing: 7) {
            Button(word) {
                model.sheet = nil
                model.lookup(word)
            }
            .buttonStyle(.plain)
            .font(.system(size: 16, weight: .bold))
            .foregroundStyle(Palette.deep)
            .help("点击查词「\(word)」")

            if !phonetic.isEmpty {
                Text(phonetic)
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.muted)
            }
            // The part-of-speech tag describes the word, so it stays beside it; only buttons go on the right.
            if !posSummary.isEmpty {
                headerTag(
                    posSummary,
                    bg: posDiff ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.14) : Palette.wash,
                    border: posDiff ? Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.42) : Palette.accent.opacity(0.32),
                    fg: posDiff ? Color(red: 0.70, green: 0.38, blue: 0.03) : Palette.deep
                )
            }
            Spacer()
            if allowConfusionPair {
                MyConfusionButton(model: model, first: targetWord, second: word)
            }
            Button("朗读") { model.speakWord(word, accent: .british) }
                .buttonStyle(PillButtonStyle())
                .help("朗读 \(word)")
        }
    }

    private func similarCard(_ item: J) -> some View {
        let word = item["word"].text
        let targetSpans = item["targetSpans"].list.isEmpty
            ? [J.object(["text": .string(targetWord), "highlight": .bool(false)])]
            : item["targetSpans"].list
        let candSpans = item["candidateSpans"].list.isEmpty
            ? [J.object(["text": .string(word), "highlight": .bool(false)])]
            : item["candidateSpans"].list
        let targetMeaning = report["targetMeaning"].text
        let candMeaning = item["meaning"].text
        let verdict = item["verdict"].text
        let leftCue = !report["targetMemoryHook"].text.trimmed.isEmpty
            ? report["targetMemoryHook"].text
            : report["targetMnemonic"].text
        let rightCue = !item["memoryHook"].text.trimmed.isEmpty
            ? item["memoryHook"].text
            : item["candidateMnemonic"].text
        let cueLabel = isDerivative ? "构词/助记：" : "巧记："

        let isFocused: Bool = {
            guard let focus = model.contrastFocusWord, !focus.isEmpty else { return false }
            return word.caseInsensitiveCompare(focus) == .orderedSame
        }()

        return VStack(alignment: .leading, spacing: 9) {
            cardHeader(item, isFocused: isFocused)

            HStack(alignment: .center, spacing: 14) {
                VStack(alignment: .leading, spacing: 2) {
                    Text("当前词").font(.system(size: 10.5)).foregroundStyle(Palette.muted)
                    highlightedWord(spans: targetSpans, isTarget: true)
                }
                .frame(maxWidth: .infinity, alignment: .leading)

                Text("↔")
                    .font(.system(size: 16, weight: .semibold))
                    .foregroundStyle(Palette.muted)

                VStack(alignment: .leading, spacing: 2) {
                    Text(isDerivative ? "派生词" : "形近词").font(.system(size: 10.5)).foregroundStyle(Palette.muted)
                    highlightedWord(spans: candSpans, isTarget: false)
                }
                .frame(maxWidth: .infinity, alignment: .leading)
            }
            .padding(.horizontal, 12).padding(.vertical, 8)
            .background(Palette.wash.opacity(0.65), in: RoundedRectangle(cornerRadius: 9, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 9, style: .continuous).strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.85))

            if isDerivative && !verdict.isEmpty {
                Text(verdict)
                    .font(.system(size: 12.5))
                    .foregroundStyle(Palette.ink)
                    .lineSpacing(3)
                    .fixedSize(horizontal: false, vertical: true)
                    .padding(.horizontal, 11).padding(.vertical, 8)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
            }

            HStack(alignment: .top, spacing: 9) {
                sideColumn(
                    title: targetWord,
                    primary: targetMeaning,
                    fullMeaning: nil,
                    phrases: [],
                    mnemonic: leftCue,
                    mnemonicLabel: cueLabel,
                    isTarget: true
                )
                sideColumn(
                    title: word,
                    primary: candMeaning,
                    fullMeaning: nil,
                    phrases: [],
                    mnemonic: rightCue,
                    mnemonicLabel: cueLabel,
                    isTarget: false
                )
            }
        }
        .padding(.horizontal, 14).padding(.vertical, 12)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(
            RoundedRectangle(cornerRadius: 11, style: .continuous)
                .strokeBorder(isFocused ? Palette.accent : Palette.border, lineWidth: isFocused ? 1.3 : 0.85)
        )
    }

    private func highlightedWord(spans: [J], isTarget: Bool) -> some View {
        HighlightedLettersView(spans: spans, isTarget: isTarget, fontSize: 16.5)
    }

    private func synonymCard(_ item: J) -> some View {
        let word = item["word"].text
        let verdict = item["verdict"].text
        let shared = item["sharedSenses"].list.map(\.text).filter { !$0.isEmpty }
        let targetUnique = item["targetUniqueSenses"].list.map(\.text).filter { !$0.isEmpty }
        let candUnique = item["candidateUniqueSenses"].list.map(\.text).filter { !$0.isEmpty }
        let targetUsageNote = item["targetUsageNote"].text.trimmed
        let candUsageNote = item["candidateUsageNote"].text.trimmed
        let targetPhrases = item["targetPhrases"].list.map(\.text).filter { !$0.isEmpty }
        let candPhrases = item["candidatePhrases"].list.map(\.text).filter { !$0.isEmpty }
        let candMeaning = item["meaning"].text
        let candMnemonic = item["candidateMnemonic"].text
        let targetMeaning = report["targetMeaning"].text
        let targetMnemonic = report["targetMnemonic"].text

        let leftPrimary = !targetUsageNote.isEmpty
            ? "用法：\(targetUsageNote)"
            : (targetUnique.isEmpty ? targetMeaning : "延伸：\(targetUnique.joined(separator: "、"))")
        let rightPrimary = !candUsageNote.isEmpty
            ? "用法：\(candUsageNote)"
            : (candUnique.isEmpty ? candMeaning : "延伸：\(candUnique.joined(separator: "、"))")

        let isFocused: Bool = {
            guard let focus = model.contrastFocusWord, !focus.isEmpty else { return false }
            return word.caseInsensitiveCompare(focus) == .orderedSame
        }()

        return VStack(alignment: .leading, spacing: 9) {
            cardHeader(item, isFocused: isFocused)

            if !verdict.isEmpty {
                Text(verdict)
                    .font(.system(size: 12.5))
                    .foregroundStyle(Palette.ink)
                    .lineSpacing(3)
                    .fixedSize(horizontal: false, vertical: true)
                    .padding(.horizontal, 11).padding(.vertical, 8)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
            }

            if !shared.isEmpty {
                HStack(alignment: .center, spacing: 5) {
                    Text("共通义：")
                        .font(.system(size: 11.5, weight: .semibold))
                        .foregroundStyle(Palette.muted)
                    MorphemeFlowLayout(spacing: 5, lineSpacing: 4, expandLast: false) {
                        ForEach(Array(shared.enumerated()), id: \.offset) { _, sense in
                            statusPill(
                                sense,
                                bg: Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.13),
                                border: Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.42),
                                fg: Color(red: 0.05, green: 0.56, blue: 0.36)
                            )
                        }
                    }
                }
            }

            HStack(alignment: .top, spacing: 9) {
                sideColumn(
                    title: targetWord,
                    primary: leftPrimary,
                    fullMeaning: targetMeaning,
                    phrases: targetPhrases,
                    mnemonic: targetMnemonic,
                    mnemonicLabel: "助记：",
                    isTarget: true
                )
                sideColumn(
                    title: word,
                    primary: rightPrimary,
                    fullMeaning: candMeaning,
                    phrases: candPhrases,
                    mnemonic: candMnemonic,
                    mnemonicLabel: "助记：",
                    isTarget: false
                )
            }
        }
        .padding(.horizontal, 14).padding(.vertical, 12)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(
            RoundedRectangle(cornerRadius: 11, style: .continuous)
                .strokeBorder(isFocused ? Palette.accent : Palette.border, lineWidth: isFocused ? 1.3 : 0.85)
        )
    }

    private func sideColumn(
        title: String,
        primary: String,
        fullMeaning: String?,
        phrases: [String],
        mnemonic: String,
        mnemonicLabel: String,
        isTarget: Bool
    ) -> some View {
        let isHighlightLine = primary.hasPrefix("用法：") || primary.hasPrefix("延伸：")
        return VStack(alignment: .leading, spacing: 4) {
            Text(title)
                .font(.system(size: 13, weight: .bold))
                .foregroundStyle(isTarget ? Palette.deep : Palette.ink)
            if !primary.isEmpty {
                Text(primary)
                    .font(.system(size: 12, weight: isHighlightLine ? .semibold : .regular))
                    .foregroundStyle(Palette.ink)
                    .lineSpacing(2)
                    .fixedSize(horizontal: false, vertical: true)
            }
            if let full = fullMeaning, !full.isEmpty, full != primary {
                Text(full)
                    .font(.system(size: 11.5))
                    .foregroundStyle(Palette.muted)
                    .lineSpacing(2)
                    .fixedSize(horizontal: false, vertical: true)
            }
            if !phrases.isEmpty {
                MorphemeFlowLayout(spacing: 5, lineSpacing: 4, expandLast: false) {
                    ForEach(Array(phrases.enumerated()), id: \.offset) { _, p in
                        softPill(p, accent: false)
                    }
                }
                .padding(.top, 2)
            }
            if !mnemonic.trimmed.isEmpty {
                Text("\(mnemonicLabel)\(mnemonic)")
                    .font(.system(size: 11.5))
                    .foregroundStyle(Palette.muted)
                    .lineSpacing(2)
                    .fixedSize(horizontal: false, vertical: true)
                    .padding(.top, 3)
            }
        }
        .padding(.horizontal, 10).padding(.vertical, 8)
        .frame(maxWidth: .infinity, alignment: .topLeading)
        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func softPill(_ text: String, accent: Bool) -> some View {
        Text(text)
            .font(.system(size: 10.5, weight: .semibold))
            .foregroundStyle(accent ? Palette.deep : Palette.muted)
            .padding(.horizontal, 7).padding(.vertical, 2)
            .background(accent ? Palette.wash : Palette.paper, in: Capsule())
            .overlay(Capsule().strokeBorder(accent ? Palette.accent.opacity(0.32) : Palette.border, lineWidth: 0.8))
    }

    /// A read-only tag beside the word in the card header. Rounded-rectangle corners, so it never reads as a button.
    private func headerTag(_ text: String, bg: Color, border: Color, fg: Color) -> some View {
        Text(text)
            .font(.system(size: 11.5, weight: .semibold))
            .foregroundStyle(fg)
            .lineLimit(1)
            .padding(.horizontal, 7).padding(.vertical, 3)
            .background(bg, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 6, style: .continuous).strokeBorder(border, lineWidth: 0.85))
            .fixedSize()
    }

    private func statusPill(_ text: String, bg: Color, border: Color, fg: Color) -> some View {
        Text(text)
            .font(.system(size: 11, weight: .semibold))
            .foregroundStyle(fg)
            .padding(.horizontal, 8).padding(.vertical, 3)
            .background(bg, in: Capsule())
            .overlay(Capsule().strokeBorder(border, lineWidth: 0.8))
    }
}

/// Adds a pair to 「我的形近词」 or removes it, for any pair. The wording comes from the core (UserConfusionText).
struct MyConfusionButton: View {
    @ObservedObject var model: AppModel
    let first: String
    let second: String
    var quizStyle = false
    @State private var state: J = .null
    @State private var added = false

    var body: some View {
        // A ZStack, not a Group: a Group with no content has nothing for .task to run on.
        ZStack {
            if state != .null {
                Button(label) { Task { await toggle() } }
                    .buttonStyle(PillButtonStyle())
                    .help(state["text"][added ? "addedTooltip" : "addTooltip"].text)
            }
        }
        .task(id: first + "|" + second) { await load() }
    }

    private var label: String {
        let text = state["text"]
        guard quizStyle else { return text[added ? "added" : "add"].text }
        return text[added ? "quizAdded" : "quizAdd"].text
            .replacingOccurrences(of: "{answer}", with: first)
            .replacingOccurrences(of: "{chosen}", with: second)
    }

    private func load() async {
        state = (try? await model.core.request("confusion.state", ["a": .string(first), "b": .string(second)])) ?? .null
        added = state["added"].flag
    }

    private func toggle() async {
        if let result = try? await model.core.request("confusion.toggle", ["a": .string(first), "b": .string(second)]) {
            withAnimation(.spring(response: 0.3, dampingFraction: 0.78)) { added = result["added"].flag }
            await model.refreshMyConfusionCount()
        }
    }
}

/// Shared monospaced letter-diff renderer for 形近区分, 我的形近词 and 形近词抽测.
struct HighlightedLettersView: View {
    let spans: [J]
    let isTarget: Bool
    var fontSize: CGFloat = 16.5

    var body: some View {
        let hlBg = isTarget
            ? Palette.accent.opacity(0.18)
            : Color(red: 0.90, green: 0.22, blue: 0.32).opacity(0.16)
        let hlFg = isTarget
            ? Palette.deep
            : Color(red: 0.76, green: 0.14, blue: 0.24)

        HStack(spacing: 1) {
            ForEach(Array(spans.enumerated()), id: \.offset) { _, span in
                let text = span["text"].text
                let hl = span["highlight"].flag
                if hl {
                    Text(text)
                        .font(.system(size: fontSize, weight: .bold, design: .monospaced))
                        .foregroundStyle(hlFg)
                        .padding(.horizontal, text.count <= 1 ? 2.5 : 3.5).padding(.vertical, 0.5)
                        .background(hlBg, in: RoundedRectangle(cornerRadius: 4, style: .continuous))
                } else {
                    Text(text)
                        .font(.system(size: fontSize, weight: .bold, design: .monospaced))
                        .foregroundStyle(Palette.ink)
                }
            }
        }
    }
}
