import SwiftUI

enum MorphemeRolePalette {
    static func colors(for role: String) -> (bg: Color, border: Color, fg: Color) {
        if role.contains("动词") || role.contains("动/") || role.contains("/动") {
            return (Color(red: 0.06, green: 0.68, blue: 0.44).opacity(0.14), Color(red: 0.06, green: 0.68, blue: 0.44).opacity(0.38), Color(red: 0.05, green: 0.49, blue: 0.33))
        }
        if role.contains("副词") || role.contains("副/") || role.contains("/副") {
            return (Color(red: 0.56, green: 0.24, blue: 0.86).opacity(0.13), Color(red: 0.56, green: 0.24, blue: 0.86).opacity(0.36), Color(red: 0.47, green: 0.14, blue: 0.78))
        }
        if role.contains("形容词") || role.contains("形/") || role.contains("/形") {
            return (Color(red: 0.94, green: 0.60, blue: 0.05).opacity(0.15), Color(red: 0.94, green: 0.60, blue: 0.05).opacity(0.42), Color(red: 0.68, green: 0.35, blue: 0.03))
        }
        if role.contains("名词") || role.contains("名/") || role.contains("/名") {
            return (Color(red: 0.05, green: 0.56, blue: 0.86).opacity(0.13), Color(red: 0.05, green: 0.56, blue: 0.86).opacity(0.36), Color(red: 0.02, green: 0.42, blue: 0.64))
        }
        if role.contains("否定") {
            return (Color(red: 0.90, green: 0.20, blue: 0.34).opacity(0.13), Color(red: 0.90, green: 0.20, blue: 0.34).opacity(0.38), Color(red: 0.74, green: 0.10, blue: 0.24))
        }
        if role.contains("数词") {
            return (Color(red: 0.06, green: 0.64, blue: 0.60).opacity(0.14), Color(red: 0.06, green: 0.64, blue: 0.60).opacity(0.36), Color(red: 0.05, green: 0.46, blue: 0.43))
        }
        if role == "前缀" || role == "后缀" || role == "词缀" {
            return (Palette.accent.opacity(0.13), Palette.accent.opacity(0.35), Palette.deep)
        }
        return (Palette.muted.opacity(0.12), Palette.border, Palette.muted)
    }
}

struct MnemonicPartsView: View {
    let breakdowns: [J]
    var lookupWord: ((String) -> Void)? = nil
    var loadFamily: ((String, String) async -> [J])? = nil
    var practiceGroup: ((String, String) -> Void)? = nil
    var openGuide: ((String?) -> Void)? = nil
    var openPartGuide: ((J) -> Void)? = nil
    var loadQuickLookup: ((String, String) async -> J?)? = nil

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            ForEach(breakdowns.indices, id: \.self) { index in
                MnemonicBreakdownView(
                    breakdown: breakdowns[index],
                    lookupWord: lookupWord,
                    loadFamily: loadFamily,
                    practiceGroup: practiceGroup,
                    openGuide: openGuide,
                    openPartGuide: openPartGuide,
                    loadQuickLookup: loadQuickLookup
                )
            }
        }
    }
}

private struct MnemonicBreakdownView: View {
    let breakdown: J
    let lookupWord: ((String) -> Void)?
    let loadFamily: ((String, String) async -> [J])?
    let practiceGroup: ((String, String) -> Void)?
    let openGuide: ((String?) -> Void)?
    let openPartGuide: ((J) -> Void)?
    let loadQuickLookup: ((String, String) async -> J?)?
    @State private var selected: Set<Int> = []
    @State private var familyGuidePart: J? = nil
    @State private var familyKey: String? = nil
    @State private var familyTitle = ""
    @State private var familyPart: (form: String, meaning: String)? = nil
    @State private var familyMembers: [J] = []
    @State private var loadingFamily = false
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    var body: some View {
        let parts = breakdown["parts"].list
        let word = breakdown["word"].text
        let clickableIndices = Set(parts.indices.filter { !parts[$0]["meaning"].text.isEmpty })
        let allLit = selected.isEmpty
        let chosenParts: [J] = allLit ? [] : selected.sorted().compactMap { parts.indices.contains($0) ? parts[$0] : nil }
        let detail: String = {
            if allLit {
                return breakdown["explanation"].text
            }
            let lines = chosenParts.map { part -> String in
                let focus = part["focusExplanation"].text
                if !focus.isEmpty { return focus }
                return "\(part["form"].text) · \(part["meaning"].text)"
            }
            return lines.isEmpty ? breakdown["explanation"].text : lines.joined(separator: "\n")
        }()
        let cognateExamples: [String] = {
            var seen = Set<String>()
            var result: [String] = []
            for part in chosenParts {
                for item in part["examples"].list {
                    let text = item.text
                    if !text.isEmpty, seen.insert(text.lowercased()).inserted {
                        result.append(text)
                    }
                }
            }
            return Array(result.prefix(6))
        }()

        VStack(alignment: .leading, spacing: 8) {
            MorphemeFlowLayout(spacing: 7, lineSpacing: 8, expandLast: true, lastMinWidth: 185) {
                ForEach(parts.indices, id: \.self) { index in
                    let part = parts[index]
                    let form = part["form"].text
                    let meaning = part["meaning"].text
                    let role = part["role"].text
                    let focus = part["focusExplanation"].text
                    if index > 0 {
                        Text("＋")
                            .font(.system(size: 14, weight: .bold))
                            .foregroundStyle(Palette.accent.opacity(0.82))
                            .accessibilityHidden(true)
                    }
                    if meaning.isEmpty {
                        Text(form)
                            .font(.system(size: 14.5, weight: .bold))
                            .foregroundStyle(Palette.muted)
                            .padding(.horizontal, 11)
                            .padding(.vertical, 7)
                            .background(Palette.paper, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border, lineWidth: 1.5))
                    } else {
                        MorphemeChipCard(
                            form: form,
                            meaning: meaning,
                            role: role,
                            tooltip: focus.isEmpty ? meaning : focus,
                            lit: allLit || selected.contains(index),
                            active: !allLit && selected.contains(index),
                            reduceMotion: reduceMotion
                        ) {
                            withAnimation(reduceMotion ? nil : .spring(response: 0.26, dampingFraction: 0.78)) {
                                familyKey = nil
                                familyMembers = []
                                if allLit {
                                    selected = [index]
                                } else if selected.contains(index) {
                                    if selected.count == 1 {
                                        selected.removeAll()
                                    } else {
                                        selected.remove(index)
                                    }
                                } else {
                                    selected.insert(index)
                                    if selected.count >= clickableIndices.count {
                                        selected.removeAll()
                                    }
                                }
                            }
                        }
                    }
                }
                Text("→")
                    .font(.system(size: 14.5, weight: .bold))
                    .foregroundStyle(Palette.accent.opacity(0.82))
                    .accessibilityHidden(true)
                VStack(alignment: .leading, spacing: 6) {
                    Button {
                        if !selected.isEmpty {
                            withAnimation(reduceMotion ? nil : .spring(response: 0.26, dampingFraction: 0.78)) {
                                selected.removeAll()
                                familyKey = nil
                                familyMembers = []
                            }
                        }
                    } label: {
                        VStack(alignment: .leading, spacing: 1) {
                            if !word.isEmpty {
                                Text(word)
                                    .font(.system(size: 13.5, weight: .bold))
                                    .foregroundStyle(Palette.ink)
                            }
                            Text(detail)
                                .font(.system(size: 12.5))
                                .foregroundStyle(Palette.deep)
                                .multilineTextAlignment(.leading)
                                .fixedSize(horizontal: false, vertical: true)
                                .id(detail)
                                .transition(.opacity)
                                .animation(reduceMotion ? nil : .easeOut(duration: 0.18), value: detail)
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)
                    }
                    .buttonStyle(.plain)
                    .help("点击还原完整构词解释")

                    if allLit {
                        let primaryForm = breakdown["primaryFamilyForm"].text
                        let primaryMeaning = breakdown["primaryFamilyMeaning"].text
                        let primaryCount = breakdown["primaryFamilyCount"].integer
                        let familyLabel = breakdown["primaryFamilyLabel"].text
                        MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                            Text("点词根词缀看详解")
                                .font(.system(size: 10.5))
                                .foregroundStyle(Palette.muted.opacity(0.85))
                            familyMenu(parts.sorted { a, _ in a["form"].text == primaryForm })
                            if !primaryForm.isEmpty, primaryCount >= 2, let practiceGroup {
                                Button("练这组") { practiceGroup(primaryForm, primaryMeaning) }
                                    .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                                    .help("用「\(primaryForm)」本词义的\(familyLabel)做辨析练习")
                            }
                        }
                    }

                    if !allLit && chosenParts.count == 1 {
                        let p = chosenParts[0]
                        let roleHint = p["roleHint"].text
                        let variantSummary = p["variantSummary"].text
                        let beginnerTip = p["beginnerTip"].text
                        if !roleHint.isEmpty || !variantSummary.isEmpty || !beginnerTip.isEmpty {
                            VStack(alignment: .leading, spacing: 2.5) {
                                if !roleHint.isEmpty {
                                    Text(roleHint)
                                        .font(.system(size: 11, weight: .semibold))
                                        .foregroundStyle(Palette.ink)
                                }
                                if !variantSummary.isEmpty {
                                    Text("常见拼写变体：\(variantSummary)")
                                        .font(.system(size: 11))
                                        .foregroundStyle(Palette.deep)
                                }
                                if !beginnerTip.isEmpty {
                                    Text("入门记法：\(beginnerTip)")
                                        .font(.system(size: 11.5))
                                        .foregroundStyle(Palette.muted)
                                        .fixedSize(horizontal: false, vertical: true)
                                }
                            }
                            .padding(.horizontal, 9).padding(.vertical, 6)
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .background(Palette.paper.opacity(0.9), in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.75))
                        }
                    }

                    if !allLit && lookupWord != nil && (!cognateExamples.isEmpty
                            || chosenParts.contains { $0["familyTotal"].integer > 0 }) {
                        MorphemeFlowLayout(spacing: 5, lineSpacing: 5, expandLast: false) {
                            if !cognateExamples.isEmpty {
                                Text(chosenParts.count == 1 ? "本词义的\(chosenParts[0]["familyLabel"].text)：" : "所选词根词缀的例词：")
                                    .font(.system(size: 11))
                                    .foregroundStyle(Palette.muted)
                                ForEach(cognateExamples, id: \.self) { ex in
                                    Button(ex) { lookupWord?(ex) }
                                        .buttonStyle(PillButtonStyle())
                                        .help("点击查询「\(ex)」")
                                }
                            }
                            familyMenu(chosenParts)
                            if chosenParts.count == 1, let practiceGroup, chosenParts[0]["familyCount"].integer >= 2 {
                                let part = chosenParts[0]
                                Button("练这组") { practiceGroup(part["form"].text, part["meaning"].text) }
                                    .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                                    .help("用「\(part["form"].text)」本词义的\(part["familyLabel"].text)做辨析练习")
                            }
                        }
                    }
                }
                .padding(.horizontal, 11)
                .padding(.vertical, 6)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(
                    LinearGradient(
                        colors: [Palette.wash, Palette.wash.opacity(0.55)],
                        startPoint: .topLeading,
                        endPoint: .bottomTrailing
                    ),
                    in: RoundedRectangle(cornerRadius: 10, style: .continuous)
                )
                .overlay(
                    RoundedRectangle(cornerRadius: 10, style: .continuous)
                        .strokeBorder(Palette.accent.opacity(0.42), lineWidth: 1)
                )
            }
            .padding(.vertical, 2)

            if familyKey != nil, !familyMembers.isEmpty {
                VStack(alignment: .leading, spacing: 8) {
                    HStack {
                        Text(familyTitle)
                            .font(.system(size: 11.5, weight: .semibold))
                            .foregroundStyle(Palette.deep)
                        Spacer()
                        if let part = familyGuidePart, let openPartGuide {
                            Button("打开手册") { openPartGuide(part) }
                                .buttonStyle(PillButtonStyle())
                                .help("在词根词缀手册中查看入门讲解")
                        }
                        if let practiceGroup, let part = familyPart {
                            Button("练这组") { practiceGroup(part.form, part.meaning) }
                                .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                                .help("对比这组词的构词和释义")
                        }
                    }
                    MorphemeFlowLayout(spacing: 7, lineSpacing: 7, expandLast: false) {
                        ForEach(Array(familyMembers.enumerated()), id: \.offset) { _, member in
                            let memberWord = member["word"].text
                            let memberMeaning = member["meaning"].text
                            Button { lookupWord?(memberWord) } label: {
                                VStack(alignment: .leading, spacing: 2) {
                                    Text(memberWord)
                                        .font(.system(size: 13, weight: .bold))
                                        .foregroundStyle(Palette.deep)
                                    Text(memberMeaning)
                                        .font(.system(size: 11))
                                        .foregroundStyle(Palette.muted)
                                        .lineLimit(nil).fixedSize(horizontal: false, vertical: true)
                                }
                                .frame(maxWidth: 168, alignment: .leading)
                                .padding(.horizontal, 9).padding(.vertical, 6)
                                .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                                .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))
                            }
                            .buttonStyle(.plain)
                            .noFocusRing()
                            .help("\(memberWord)\n\(memberMeaning)")
                        }
                    }
                }
                .padding(12)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Palette.paper.opacity(0.9), in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.9))
            }
        }
    }
    /// One 「词族 ▾」 menu: for each block, the words sharing this word's sense (本词义) and every
    /// word built with the block (全部义项). A single-sense block has one list and one entry.
    @ViewBuilder private func familyMenu(_ parts: [J]) -> some View {
        let word = breakdown["word"].text
        var seen = Set<String>()
        let matches = parts.filter { !$0["meaning"].text.isEmpty && $0["familyTotal"].integer > 0 && seen.insert($0["form"].text.lowercased()).inserted }
        if !matches.isEmpty {
            Menu {
                ForEach(matches.indices, id: \.self) { index in
                    let part = matches[index]
                    let label = part["familyLabel"].text
                    let scoped = part["familyCount"].integer
                    let total = part["familyTotal"].integer
                    Section("\(part["form"].text)（\(part["role"].text)）") {
                        if scoped == total {
                            Button("全部\(label)（\(total)）· 本词义已包含全部") { showScoped(part, word: word) }
                        } else {
                            if scoped > 0 {
                                Button("本词义的\(label)（\(scoped)）· \(part["meaning"].text)") { showScoped(part, word: word) }
                            }
                            Button("全部义项的\(label)（\(total)）") { showQuickLookup(part) }
                        }
                        if let openPartGuide {
                            Button("在手册中查看") { openPartGuide(part) }
                        }
                    }
                }
            } label: {
                Text(loadingFamily ? "加载中…" : "词族")
            }
            .menuStyle(.borderlessButton)
            .fixedSize()
            .disabled(loadingFamily)
            .help("查看这个词根词缀的同根词、同前缀词或同后缀词")
        }
    }

    /// 「本词义」: the words that use this block in the same sense as the current word.
    private func showScoped(_ part: J, word: String) {
        guard let loadFamily else { return }
        let form = part["form"].text
        let meaning = part["meaning"].text
        let key = "\(form)|\(meaning)"
        if familyKey == key {
            familyKey = nil
            familyPart = nil
            familyMembers = []
            return
        }
        loadingFamily = true
        Task {
            let items = await loadFamily(form, meaning)
            loadingFamily = false
            guard !items.isEmpty else { return }
            familyTitle = "\(form) 在 \(word) 中表示「\(meaning)」 · 这个义项的\(part["familyLabel"].text)共 \(items.count) 个"
            familyPart = items.count >= 2 ? (form, meaning) : nil
            familyGuidePart = part
            familyMembers = items
            familyKey = key
        }
    }

    /// 「全部义项」: one flat list of every word built with this form, across all its senses.
    private func showQuickLookup(_ part: J) {
        guard let loadQuickLookup else { return }
        let form = part["form"].text
        let meaning = part["meaning"].text
        let key = "quick|\(form.lowercased())"
        if familyKey == key {
            familyKey = nil
            familyPart = nil
            familyMembers = []
            return
        }
        loadingFamily = true
        Task {
            let result = await loadQuickLookup(form, meaning)
            loadingFamily = false
            guard let result, !result["members"].list.isEmpty else { return }
            let meanings = result["meanings"].list.map(\.text).filter { !$0.isEmpty }
            let label = part["familyLabel"].text
            familyTitle = "\(form) · 全部义项（\(meanings.isEmpty ? meaning : meanings.joined(separator: "；"))）的\(label)共 \(result["members"].list.count) 个"
            familyPart = part["familyCount"].integer >= 2 ? (form, meaning) : nil
            familyGuidePart = part
            familyMembers = result["members"].list
            familyKey = key
        }
    }
}

private struct MorphemeChipCard: View {
    let form: String
    let meaning: String
    let role: String
    let tooltip: String
    let lit: Bool
    let active: Bool
    let reduceMotion: Bool
    let action: () -> Void
    @State private var hovered = false

    private var roleColors: (bg: Color, border: Color, fg: Color) {
        MorphemeRolePalette.colors(for: role)
    }

    var body: some View {
        let highlighted = lit || hovered
        let shape = RoundedRectangle(cornerRadius: 9, style: .continuous)
        let rc = roleColors
        Button(action: action) {
            VStack(alignment: .leading, spacing: 2) {
                HStack(alignment: .center, spacing: 5) {
                    Text(form)
                        .fixedSize()
                        .font(.system(size: 14, weight: .bold))
                        .foregroundStyle(Palette.deep)
                    if !role.isEmpty {
                        Text(role)
                            .fixedSize()
                            .font(.system(size: 9.5, weight: .semibold))
                            .foregroundStyle(rc.fg)
                            .padding(.horizontal, 5)
                            .padding(.vertical, 1.5)
                            .background(rc.bg, in: RoundedRectangle(cornerRadius: 5, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 5, style: .continuous).strokeBorder(rc.border, lineWidth: 0.7))
                    }
                }
                Text(meaning)
                    .font(.system(size: 11))
                    .foregroundStyle(Palette.muted)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .padding(.horizontal, 9)
            .padding(.vertical, 5)
            .background(highlighted ? Palette.wash.opacity(active ? 1.0 : 0.78) : Palette.paper, in: shape)
            .overlay(
                shape.strokeBorder(
                    active ? Palette.accent : (highlighted ? Palette.accent.opacity(0.78) : Palette.border),
                    lineWidth: 1.3
                )
            )
            .shadow(color: highlighted ? Palette.accent.opacity(active ? 0.20 : 0.11) : .clear, radius: active ? 7 : 4, y: 2)
            .scaleEffect(active && !reduceMotion ? 1.03 : 1)
            .offset(y: (highlighted) && !reduceMotion ? -1.5 : 0)
            .animation(reduceMotion ? nil : .spring(response: 0.24, dampingFraction: 0.78), value: hovered)
            .animation(reduceMotion ? nil : .spring(response: 0.24, dampingFraction: 0.78), value: active)
            .animation(reduceMotion ? nil : .spring(response: 0.24, dampingFraction: 0.78), value: lit)
        }
        .buttonStyle(.plain)
        .noFocusRing()
        .onHover { hovered = $0 }
        .accessibilityLabel("\(form)，\(role)，\(meaning)")
        .accessibilityAddTraits(active ? .isSelected : [])
        .help(tooltip)
    }
}

struct MorphemeFlowLayout: Layout {
    var spacing: CGFloat = 7
    var lineSpacing: CGFloat = 8
    var expandLast: Bool = true
    var lastMinWidth: CGFloat = 185

    func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
        let maxWidth = proposal.width ?? .infinity
        let count = subviews.count
        var rows: [[CGSize]] = [[]]
        var rowWidth: CGFloat = 0

        for (idx, subview) in subviews.enumerated() {
            let isLast = expandLast && idx == count - 1
            if isLast && maxWidth.isFinite {
                let remaining = rows[rows.count - 1].isEmpty ? maxWidth : maxWidth - rowWidth - spacing
                let targetWidth: CGFloat
                if !rows[rows.count - 1].isEmpty && remaining < lastMinWidth {
                    rows.append([])
                    rowWidth = 0
                    targetWidth = maxWidth
                } else {
                    targetWidth = max(1, remaining)
                }
                let size = subview.sizeThatFits(ProposedViewSize(width: targetWidth, height: nil))
                if !rows[rows.count - 1].isEmpty { rowWidth += spacing }
                rows[rows.count - 1].append(CGSize(width: targetWidth, height: size.height))
                rowWidth += targetWidth
            } else {
                let size = subview.sizeThatFits(ProposedViewSize(width: maxWidth.isFinite ? maxWidth : nil, height: nil))
                if !rows[rows.count - 1].isEmpty && rowWidth + spacing + size.width > maxWidth {
                    rows.append([size])
                    rowWidth = size.width
                } else {
                    if !rows[rows.count - 1].isEmpty { rowWidth += spacing }
                    rows[rows.count - 1].append(size)
                    rowWidth += size.width
                }
            }
        }

        var totalHeight: CGFloat = 0
        var widest: CGFloat = 0
        for (idx, row) in rows.enumerated() {
            let width = row.reduce(0) { $0 + $1.width } + CGFloat(max(0, row.count - 1)) * spacing
            let height = row.map(\.height).max() ?? 0
            widest = max(widest, width)
            if idx > 0 { totalHeight += lineSpacing }
            totalHeight += height
        }
        return CGSize(width: maxWidth.isFinite ? maxWidth : widest, height: totalHeight)
    }

    func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        let maxWidth = bounds.width
        let count = subviews.count
        var rows: [[(LayoutSubview, CGSize)]] = [[]]
        var rowWidth: CGFloat = 0

        for (idx, subview) in subviews.enumerated() {
            let isLast = expandLast && idx == count - 1
            if isLast {
                let remaining = rows[rows.count - 1].isEmpty ? maxWidth : maxWidth - rowWidth - spacing
                let targetWidth: CGFloat
                if !rows[rows.count - 1].isEmpty && remaining < lastMinWidth {
                    rows.append([])
                    rowWidth = 0
                    targetWidth = maxWidth
                } else {
                    targetWidth = max(1, remaining)
                }
                let size = subview.sizeThatFits(ProposedViewSize(width: targetWidth, height: nil))
                if !rows[rows.count - 1].isEmpty { rowWidth += spacing }
                rows[rows.count - 1].append((subview, CGSize(width: targetWidth, height: size.height)))
                rowWidth += targetWidth
            } else {
                let size = subview.sizeThatFits(ProposedViewSize(width: maxWidth, height: nil))
                if !rows[rows.count - 1].isEmpty && rowWidth + spacing + size.width > maxWidth {
                    rows.append([(subview, size)])
                    rowWidth = size.width
                } else {
                    if !rows[rows.count - 1].isEmpty { rowWidth += spacing }
                    rows[rows.count - 1].append((subview, size))
                    rowWidth += size.width
                }
            }
        }

        var y = bounds.minY
        for row in rows {
            let rowHeight = row.map(\.1.height).max() ?? 0
            var x = bounds.minX
            for (subview, size) in row {
                let itemY = y + (rowHeight - size.height) / 2
                subview.place(
                    at: CGPoint(x: x, y: itemY),
                    proposal: ProposedViewSize(width: min(size.width, maxWidth), height: size.height)
                )
                x += size.width + spacing
            }
            y += rowHeight + lineSpacing
        }
    }
}
