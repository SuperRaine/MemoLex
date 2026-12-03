import AppKit
import SwiftUI

struct RootAffixGuideView: View {
    @ObservedObject var model: AppModel
    @State private var activeTab = 0
    @State private var lessons: [J] = []
    @State private var entries: [J] = []
    @State private var loading = true
    @State private var searchQuery = ""
    @State private var starterOnly = false
    @State private var groupFilter = "ALL"
    @State private var focusEntryID: String? = nil
    @State private var partRow: J? = nil
    @State private var expandedFamilies: [String: [J]] = [:]
    @State private var loadingFamilies: Set<String> = []

    // Starter quiz state
    @State private var quizScope = "starter"
    @State private var quizQuestions: [J] = []
    @State private var quizIndex = 0
    @State private var quizCorrect = 0
    @State private var quizAnswered = false
    @State private var quizSelected = -1
    @State private var quizFinished = false
    @State private var quizMistakeCount = 0

    // Handbook wording comes from the core (RootAffixGuideText), shared with Windows.
    @State private var ui: J = .null
    // The breakdown of a word typed in the search box: its header line and handbook entry ids.
    @State private var wordMatch: J = .null

    private var tabTitles: [String] { ui["tabs"].list.map(\.text) }
    private func t(_ key: String) -> String { ui[key].text }
    private func options(_ key: String) -> [(String, String)] { ui[key].list.map { ($0["key"].text, $0["label"].text) } }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: t("title")) { model.sheet = nil }
            VStack(alignment: .leading, spacing: 12) {
                HStack(alignment: .center, spacing: 10) {
                    VStack(alignment: .leading, spacing: 3) {
                        Text(t("title"))
                            .font(.system(size: 19, weight: .bold))
                        Text(t("subtitle"))
                            .font(.system(size: 11.5))
                            .foregroundStyle(Palette.muted)
                    }
                    Spacer()
                    if !entries.isEmpty {
                        Text(t("badge"))
                            .font(.system(size: 11, weight: .semibold))
                            .foregroundStyle(Palette.deep)
                            .padding(.horizontal, 10).padding(.vertical, 4)
                            .background(Palette.wash, in: Capsule())
                            .overlay(Capsule().strokeBorder(Palette.accent.opacity(0.28), lineWidth: 0.8))
                    }
                }

                // Segmented top tabs
                HStack(spacing: 3) {
                    ForEach(tabTitles.indices, id: \.self) { index in
                        let active = activeTab == index
                        Button {
                            focusEntryID = nil
                            switchTab(index)
                        } label: {
                            Text(tabTitles[index])
                                .font(.system(size: 12.5, weight: active ? .semibold : .medium))
                                .foregroundStyle(active ? Palette.deep : Palette.muted)
                                .padding(.horizontal, 14).frame(height: 29)
                                .background(active ? Palette.paper : Color.clear, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                                .shadow(color: active ? Color.black.opacity(0.08) : .clear, radius: 3, y: 1)
                                .contentShape(Rectangle())
                        }
                        .buttonStyle(.plain)
                    }
                }
                .padding(3)
                .background(Palette.wash.opacity(0.75), in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border.opacity(0.8), lineWidth: 0.75))

                if loading {
                    HStack(spacing: 8) {
                        ProgressView().controlSize(.small)
                        Text("正在加载…").foregroundStyle(Palette.muted)
                    }
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
                } else {
                    switch activeTab {
                    case 0: introTab
                    case 1: catalogTab(mode: "affix")
                    case 2: catalogTab(mode: "root")
                    default: quizTab
                    }
                }
            }
            .padding(20)
        }
        .frame(width: 860, height: min(710, (NSScreen.main?.visibleFrame.height ?? 780) - 48))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .task { await loadGuide() }
    }

    private func loadGuide() async {
        loading = true
        focusEntryID = model.rootAffixFocusID
        partRow = model.rootAffixPartEntry
        if let result = try? await model.core.request("mnemonic.guide") {
            lessons = result["lessons"].list
            entries = result["entries"].list
            ui = result["text"]
        }
        loading = false
        if model.rootAffixOpenMistakeQuiz {
            model.rootAffixOpenMistakeQuiz = false
            quizScope = "mistakes"
            activeTab = 3
            await startQuiz()
            return
        }
        if let part = partRow {
            switchTab(part["entry"]["category"].text == "root" ? 2 : 1)
            await toggleFamily(for: part["entry"], forceExpand: true)
            return
        }
        if let focus = focusEntryID, !focus.isEmpty,
           let matched = entries.first(where: { $0["entry"]["id"].text.caseInsensitiveCompare(focus) == .orderedSame }) {
            let cat = matched["entry"]["category"].text
            switchTab(cat == "root" ? 2 : 1)
            await toggleFamily(for: matched["entry"], forceExpand: true)
        }
    }

    private func switchTab(_ index: Int) {
        if activeTab != index {
            activeTab = index
            if index == 1 || index == 2 {
                groupFilter = "ALL"
            }
        }
        if index == 3 && quizQuestions.isEmpty {
            Task { if !(await resumeQuiz()) { await startQuiz() } }
        }
    }

    // MARK: - Tab 0: 零基础入门
    private var introTab: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 10) {
                ForEach(Array(lessons.enumerated()), id: \.offset) { _, lesson in
                    VStack(alignment: .leading, spacing: 8) {
                        HStack(spacing: 8) {
                            Text(lesson["stepTag"].text)
                                .fixedSize()
                                .font(.system(size: 10.5, weight: .semibold))
                                .foregroundStyle(Palette.deep)
                                .padding(.horizontal, 8).padding(.vertical, 2.5)
                                .background(Palette.wash, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                            Text(lesson["title"].text)
                                .font(.system(size: 15, weight: .bold))
                                .foregroundStyle(Palette.ink)
                        }
                        Text(lesson["summary"].text)
                            .font(.system(size: 12.5))
                            .foregroundStyle(Palette.muted)
                            .fixedSize(horizontal: false, vertical: true)
                        VStack(alignment: .leading, spacing: 5) {
                            ForEach(Array(lesson["points"].list.enumerated()), id: \.offset) { _, pt in
                                HStack(alignment: .top, spacing: 6) {
                                    Text("•").font(.system(size: 13, weight: .bold)).foregroundStyle(Palette.deep)
                                    Text(pt.text)
                                        .font(.system(size: 12.5))
                                        .foregroundStyle(Palette.ink)
                                        .lineSpacing(2)
                                        .fixedSize(horizontal: false, vertical: true)
                                }
                            }
                        }
                        let demos = lesson["demos"].list
                        if !demos.isEmpty {
                            MorphemeFlowLayout(spacing: 8, lineSpacing: 7, expandLast: false) {
                                ForEach(Array(demos.enumerated()), id: \.offset) { _, demo in
                                    let targetWord = demo["word"].text
                                    Button {
                                        model.sheet = nil
                                        model.lookup(targetWord)
                                    } label: {
                                        VStack(alignment: .leading, spacing: 2) {
                                            HStack(spacing: 6) {
                                                Text(targetWord).font(.system(size: 13, weight: .bold)).foregroundStyle(Palette.deep)
                                                Text(demo["meaning"].text).font(.system(size: 11.5)).foregroundStyle(Palette.ink)
                                            }
                                            Text(demo["formula"].text).font(.system(size: 11)).foregroundStyle(Palette.muted)
                                        }
                                        .padding(.horizontal, 10).padding(.vertical, 6)
                                        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                                        .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))
                                    }
                                    .buttonStyle(.plain)
                                    .help("点击在主界面查看「\(targetWord)」")
                                }
                            }
                            .padding(.top, 2)
                        }
                    }
                    .padding(14)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))
                }

                HStack(spacing: 10) {
                    Spacer()
                    Button(t("browseStarter")) {
                        starterOnly = true
                        switchTab(1)
                    }
                    .buttonStyle(PillButtonStyle(compact: false))
                    Button(t("startQuiz")) {
                        switchTab(3)
                    }
                    .buttonStyle(MemoButtonStyle(accent: true))
                }
                .padding(.top, 4)
            }
            .padding(.trailing, 4)
        }
    }

    // MARK: - Tab 1 & 2: 前后缀 / 词根
    private func catalogTab(mode: String) -> some View {
        let filtered = filteredEntries(mode: mode)
        let subFilters = options(mode == "affix" ? "affixFilters" : "rootFilters")
        let matchHeader = currentWordMatch ? wordMatch["header"].text : ""

        return VStack(alignment: .leading, spacing: 9) {
            HStack(spacing: 10) {
                HStack(spacing: 7) {
                    Image(systemName: "magnifyingglass").font(.system(size: 12)).foregroundStyle(Palette.muted)
                    TextField(t("searchHint"), text: $searchQuery)
                        .textFieldStyle(.plain)
                }
                .help(t("searchTooltip"))
                .padding(.horizontal, 10).frame(height: 33).controlSurface()
                Toggle(t("starterOnly"), isOn: $starterOnly).toggleStyle(.checkbox)
            }

            MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                ForEach(subFilters, id: \.0) { key, label in
                    let active = groupFilter == key
                    Button(label) { groupFilter = key }
                        .buttonStyle(MemoButtonStyle(accent: active, compact: true))
                }
            }

            ScrollView {
                if !matchHeader.isEmpty {
                    Text(matchHeader)
                        .font(.system(size: 12.5, weight: .semibold))
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(.bottom, 4)
                }
                if filtered.isEmpty {
                    Text(t("emptyResult"))
                        .foregroundStyle(Palette.muted)
                        .padding(14)
                        .frame(maxWidth: .infinity, alignment: .leading)
                } else {
                    LazyVStack(alignment: .leading, spacing: 9) {
                        ForEach(Array(filtered.enumerated()), id: \.offset) { _, row in
                            entryCard(row: row)
                        }
                    }
                    .padding(.trailing, 4)
                }
            }
        }
        .task(id: searchQuery) { await refreshWordMatch() }
    }

    /// Whether the breakdown in wordMatch belongs to what is in the search box now.
    private var currentWordMatch: Bool {
        !wordMatch["word"].text.isEmpty && wordMatch["word"].text.caseInsensitiveCompare(searchQuery.trimmed) == .orderedSame
    }

    /// Looks up the breakdown of a word typed in the search box once typing pauses.
    private func refreshWordMatch() async {
        let query = searchQuery.trimmed
        guard query.count >= 3, query.allSatisfy({ $0.isASCII && $0.isLetter }) else {
            wordMatch = .null
            return
        }
        try? await Task.sleep(nanoseconds: 250_000_000)
        if Task.isCancelled { return }
        wordMatch = (try? await model.core.request("mnemonic.guideWord", ["word": .string(query)])) ?? .null
    }

    private func filteredEntries(mode: String) -> [J] {
        let q = searchQuery.trimmed.lowercased()
        var list = entries.filter { row in
            let entry = row["entry"]
            let cat = entry["category"].text
            if starterOnly && !entry["isStarter"].flag { return false }
            if mode == "root" {
                if cat != "root" { return false }
                if groupFilter == "STARTER" && !entry["isStarter"].flag { return false }
                if groupFilter == "ADVANCED" && (entry["isStarter"].flag || row["extended"].flag) { return false }
                if groupFilter == "EXTENDED" && !row["extended"].flag { return false }
            } else {
                if cat == "root" { return false }
                if groupFilter == "CORE" {
                    if row["extended"].flag { return false }
                } else if groupFilter == "EXTENDED" {
                    if !row["extended"].flag { return false }
                } else if groupFilter == "prefix" || groupFilter == "suffix" {
                    if cat != groupFilter { return false }
                } else if groupFilter != "ALL" && entry["group"].text != groupFilter {
                    return false
                }
            }
            if q.isEmpty { return true }
            if entry["form"].text.lowercased().contains(q)
                || entry["meaning"].text.lowercased().contains(q)
                || entry["role"].text.lowercased().contains(q)
                || entry["group"].text.lowercased().contains(q)
                || entry["beginnerTip"].text.lowercased().contains(q) {
                return true
            }
            if entry["variants"].list.contains(where: { $0.text.lowercased().contains(q) }) { return true }
            return entry["examples"].list.contains(where: {
                $0["word"].text.lowercased().contains(q) || $0["meaning"].text.lowercased().contains(q)
            })
        }
        // A word's own blocks come first, from either tab.
        let matchIDs = currentWordMatch ? wordMatch["entryIds"].list.map(\.text) : []
        if !matchIDs.isEmpty {
            let matched = matchIDs.compactMap { id in entries.first { $0["entry"]["id"].text == id } }
            list = matched + list.filter { !matchIDs.contains($0["entry"]["id"].text) }
        }
        if let part = partRow, part["entry"]["id"].text == focusEntryID,
           (part["entry"]["category"].text == "root") == (mode == "root") {
            return [part] + list
        }
        guard let focus = focusEntryID, !focus.isEmpty else { return list }
        return list.sorted { a, b in
            let aHit = a["entry"]["id"].text.caseInsensitiveCompare(focus) == .orderedSame
            let bHit = b["entry"]["id"].text.caseInsensitiveCompare(focus) == .orderedSame
            return aHit && !bHit
        }
    }

    private func entryCard(row: J) -> some View {
        let entry = row["entry"]
        let id = entry["id"].text
        let form = entry["form"].text
        let primaryKey = entry["primaryKey"].text
        let role = entry["role"].text
        let meaning = entry["meaning"].text
        let tip = entry["beginnerTip"].text
        let isStarter = entry["isStarter"].flag
        // 内置词族 lists every sense of the form; 练这组 practises the entry's own sense.
        let familyCount = row["familyCount"].integer
        let practiceCount = row["practiceCount"].integer
        let practiceMeaning = row["practiceMeaning"].text.isEmpty ? meaning : row["practiceMeaning"].text
        let highlighted = focusEntryID?.caseInsensitiveCompare(id) == .orderedSame
        let rc = MorphemeRolePalette.colors(for: role)
        let expandedMembers = expandedFamilies[id]

        return VStack(alignment: .leading, spacing: 7) {
            MorphemeFlowLayout(spacing: 7, lineSpacing: 5, expandLast: false) {
                Text(form)
                    .fixedSize()
                    .font(.system(size: 16, weight: .bold))
                    .foregroundStyle(Palette.deep)
                Text(role)
                    .fixedSize()
                    .font(.system(size: 10, weight: .semibold))
                    .foregroundStyle(rc.fg)
                    .padding(.horizontal, 6).padding(.vertical, 2)
                    .background(rc.bg, in: RoundedRectangle(cornerRadius: 5, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 5, style: .continuous).strokeBorder(rc.border, lineWidth: 0.7))
                if isStarter {
                    Text(t("starterTag"))
                        .fixedSize()
                        .font(.system(size: 9.5, weight: .semibold))
                        .foregroundStyle(Color(red: 0.05, green: 0.49, blue: 0.33))
                        .padding(.horizontal, 6).padding(.vertical, 2)
                        .background(Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.14), in: RoundedRectangle(cornerRadius: 5, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 5, style: .continuous).strokeBorder(Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.35), lineWidth: 0.7))
                } else if row["extended"].flag {
                    Text(t("extendedTag"))
                        .fixedSize()
                        .font(.system(size: 9.5, weight: .semibold))
                        .foregroundStyle(Palette.muted)
                        .padding(.horizontal, 6).padding(.vertical, 2)
                        .background(Palette.wash, in: RoundedRectangle(cornerRadius: 5, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 5, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.7))
                        .help(t("extendedTooltip"))
                }
                if familyCount > 0 {
                    Button(loadingFamilies.contains(id) ? "加载中…" : (expandedMembers != nil ? "收起词族" : "内置词族 (\(familyCount))")) {
                        Task { await toggleFamily(for: entry, forceExpand: false) }
                    }
                    .buttonStyle(PillButtonStyle())
                    .disabled(loadingFamilies.contains(id))
                    .help(t("familyTooltip"))
                }
                if practiceCount >= 2 {
                    Button(t("practiceButton")) {
                        model.sheet = nil
                        model.openMorphemePractice(form: primaryKey, meaning: practiceMeaning, currentWord: model.word)
                    }
                    .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                }
            }

            Text(t("meaningLabel") + meaning)
                .font(.system(size: 13, weight: .semibold))
                .foregroundStyle(Palette.ink)
            Text(t("tipLabel") + tip)
                .font(.system(size: 12))
                .foregroundStyle(Palette.muted)
                .lineSpacing(2)
                .fixedSize(horizontal: false, vertical: true)

            MorphemeFlowLayout(spacing: 7, lineSpacing: 6, expandLast: false) {
                ForEach(Array(entry["examples"].list.enumerated()), id: \.offset) { _, ex in
                    let targetWord = ex["word"].text
                    Button {
                        model.sheet = nil
                        model.lookup(targetWord)
                    } label: {
                        VStack(alignment: .leading, spacing: 1.5) {
                            HStack(spacing: 5) {
                                Text(targetWord).font(.system(size: 12.5, weight: .bold)).foregroundStyle(Palette.deep)
                                Text(ex["meaning"].text).font(.system(size: 11)).foregroundStyle(Palette.ink)
                            }
                            Text(ex["formula"].text).font(.system(size: 10.5)).foregroundStyle(Palette.muted)
                        }
                        .padding(.horizontal, 9).padding(.vertical, 5)
                        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))
                    }
                    .buttonStyle(.plain)
                    .help("点击在主界面查看「\(targetWord)」")
                }
            }

            if let members = expandedMembers, !members.isEmpty {
                // The example cards above are already part of the family: list only the rest.
                let shown = Set(entry["examples"].list.map { $0["word"].text.lowercased() })
                let rest = members.filter { !shown.contains($0["word"].text.lowercased()) }
                Divider().overlay(Palette.border.opacity(0.75))
                MorphemeFlowLayout(spacing: 6, lineSpacing: 6, expandLast: false) {
                    ForEach(Array(rest.enumerated()), id: \.offset) { _, m in
                        let targetWord = m["word"].text
                        let mMeaning = m["meaning"].text
                        Button {
                            model.sheet = nil
                            model.lookup(targetWord)
                        } label: {
                            VStack(alignment: .leading, spacing: 1.5) {
                                Text(targetWord).font(.system(size: 12.5, weight: .bold)).foregroundStyle(Palette.deep)
                                Text(mMeaning).font(.system(size: 10.5)).foregroundStyle(Palette.muted).fixedSize(horizontal: false, vertical: true)
                            }
                            .frame(maxWidth: 160, alignment: .leading)
                            .padding(.horizontal, 8).padding(.vertical, 5)
                            .background(Palette.paper, in: RoundedRectangle(cornerRadius: 7, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
                        }
                        .buttonStyle(.plain)
                        .help("\(targetWord)\n\(mMeaning)")
                    }
                }
            }
        }
        .padding(13)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(highlighted ? Palette.wash.opacity(0.8) : Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(highlighted ? Palette.accent : Palette.border, lineWidth: highlighted ? 1.5 : 0.85))
    }

    private func toggleFamily(for entry: J, forceExpand: Bool) async {
        let id = entry["id"].text
        if !forceExpand && expandedFamilies[id] != nil {
            expandedFamilies.removeValue(forKey: id)
            return
        }
        loadingFamilies.insert(id)
        let list = await model.lookupMorphemeFamily(form: entry["primaryKey"].text, meaning: "", excludeWord: "")
        loadingFamilies.remove(id)
        if !list.isEmpty {
            expandedFamilies[id] = list
        }
    }

    // MARK: - Tab 3: 入门小测
    private var quizTab: some View {
        var scopes = options("quizScopes")
        if quizMistakeCount > 0 || quizScope == "mistakes" { scopes.append(("mistakes", "\(t("mistakeScope")) (\(quizMistakeCount))")) }
        return VStack(alignment: .leading, spacing: 10) {
            HStack(alignment: .top) {
                MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                    ForEach(scopes, id: \.0) { key, label in
                        Button(label) {
                            quizScope = key
                            Task { await startQuiz() }
                        }
                        .buttonStyle(MemoButtonStyle(accent: quizScope == key, compact: true))
                        .help(key == "mistakes" ? t("mistakeScopeTooltip") : "")
                    }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                Button(t("newRound")) { Task { await startQuiz() } }
                    .buttonStyle(PillButtonStyle())
            }

            ScrollView {
                if quizFinished {
                    VStack(alignment: .leading, spacing: 10) {
                        Text(t(quizCorrect == quizQuestions.count ? "quizPerfect" : "quizDone")
                             .replacingOccurrences(of: "{correct}", with: "\(quizCorrect)")
                             .replacingOccurrences(of: "{total}", with: "\(quizQuestions.count)"))
                            .font(.system(size: 19, weight: .bold))
                        Text(t(quizCorrect >= max(1, quizQuestions.count - 1) ? "perfectAdvice" : "retryAdvice"))
                            .font(.system(size: 13))
                            .foregroundStyle(Palette.muted)
                        Button(t("anotherRound")) { Task { await startQuiz() } }
                            .buttonStyle(MemoButtonStyle(accent: true))
                            .keyboardShortcut(.return, modifiers: [])
                    }
                    .padding(18)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(Palette.wash.opacity(0.65), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                    .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.accent.opacity(0.32), lineWidth: 0.9))
                } else if quizQuestions.indices.contains(quizIndex) {
                    let q = quizQuestions[quizIndex]
                    let options = q["options"].list
                    let correctIdx = q["correctIndex"].integer
                    VStack(alignment: .leading, spacing: 10) {
                        VStack(alignment: .leading, spacing: 8) {
                            HStack {
                                Text(t("quizProgress")
                                    .replacingOccurrences(of: "{index}", with: "\(quizIndex + 1)")
                                    .replacingOccurrences(of: "{total}", with: "\(quizQuestions.count)"))
                                    .font(.system(size: 11.5)).foregroundStyle(Palette.muted)
                                Spacer()
                                Text("已答对 \(quizCorrect) / \(quizIndex + (quizAnswered ? 1 : 0))")
                                    .font(.system(size: 11.5, weight: .semibold)).foregroundStyle(Palette.deep)
                            }
                            HStack(spacing: 8) {
                                Text(q["badgeForm"].text)
                                    .font(.system(size: 18, weight: .bold))
                                    .foregroundStyle(Palette.deep)
                                    .padding(.horizontal, 11).padding(.vertical, 4)
                                    .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
                                    .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.accent.opacity(0.35), lineWidth: 1))
                                let rc = MorphemeRolePalette.colors(for: q["badgeRole"].text)
                                Text(q["badgeRole"].text)
                                    .fixedSize()
                                    .font(.system(size: 10.5, weight: .semibold))
                                    .foregroundStyle(rc.fg)
                                    .padding(.horizontal, 7).padding(.vertical, 3)
                                    .background(rc.bg, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                                    .overlay(RoundedRectangle(cornerRadius: 6, style: .continuous).strokeBorder(rc.border, lineWidth: 0.75))
                            }
                            Text(q["prompt"].text)
                                .font(.system(size: 16, weight: .semibold))
                                .fixedSize(horizontal: false, vertical: true)
                        }
                        .padding(16)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .background(Palette.wash.opacity(0.65), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.accent.opacity(0.3), lineWidth: 0.9))

                        ForEach(Array(options.enumerated()), id: \.offset) { idx, opt in
                            let bg: Color = {
                                if !quizAnswered { return Palette.paper }
                                if idx == correctIdx { return Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.15) }
                                if idx == quizSelected { return Color(red: 0.96, green: 0.25, blue: 0.37).opacity(0.12) }
                                return Palette.paper
                            }()
                            let bd: Color = {
                                if !quizAnswered { return Palette.border }
                                if idx == correctIdx { return Color(red: 0.08, green: 0.72, blue: 0.48).opacity(0.65) }
                                if idx == quizSelected { return Color(red: 0.96, green: 0.25, blue: 0.37).opacity(0.55) }
                                return Palette.border
                            }()
                            Button { answerQuiz(idx) } label: {
                                HStack(spacing: 10) {
                                    Text("\(idx + 1).").font(.system(size: 13.5, weight: .bold)).foregroundStyle(Palette.deep)
                                    Text(opt.text).font(.system(size: 14)).foregroundStyle(Palette.ink).multilineTextAlignment(.leading)
                                    Spacer()
                                }
                                .padding(.horizontal, 14).padding(.vertical, 11)
                                .background(bg, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                                .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(bd, lineWidth: 1.1))
                            }
                            .buttonStyle(.plain)
                        }

                        if quizAnswered {
                            let right = quizSelected == correctIdx
                            VStack(alignment: .leading, spacing: 8) {
                                Text(t(right ? "rightPrefix" : "wrongPrefix") + " " + q["explanation"].text)
                                    .font(.system(size: 12.5, weight: .semibold))
                                    .foregroundStyle(right ? Color(red: 0.06, green: 0.54, blue: 0.36) : Color(red: 0.78, green: 0.16, blue: 0.26))
                                    .fixedSize(horizontal: false, vertical: true)
                                let words = q["relatedWords"].list.map(\.text)
                                if !words.isEmpty {
                                    MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                                        Text(t("exampleWordsLabel")).font(.system(size: 11)).foregroundStyle(Palette.muted)
                                        ForEach(words.prefix(4), id: \.self) { w in
                                            Button(w) {
                                                model.sheet = nil
                                                model.lookup(w)
                                            }
                                            .buttonStyle(PillButtonStyle())
                                        }
                                    }
                                }
                            }
                            .padding(12)
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 10, style: .continuous))
                            .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.85))

                            HStack {
                                Spacer()
                                Button(t(quizIndex + 1 < quizQuestions.count ? "nextQuestion" : "showResult")) {
                                    advanceQuiz()
                                }
                                .buttonStyle(MemoButtonStyle(accent: true))
                                .keyboardShortcut(.return, modifiers: [])
                            }
                        }
                    }
                    .overlay {
                        Group {
                            if !quizAnswered {
                                ForEach(0..<min(4, options.count), id: \.self) { idx in
                                    Button("") { answerQuiz(idx) }
                                        .keyboardShortcut(KeyEquivalent(Character("\(idx + 1)")), modifiers: [])
                                }
                            } else {
                                Button("") { advanceQuiz() }
                                    .keyboardShortcut(.space, modifiers: [])
                            }
                        }
                        .opacity(0)
                        .frame(width: 0, height: 0)
                        .allowsHitTesting(false)
                    }
                }
            }
        }
    }

    /// Questions in a mistake review, as set in the mistake book (0 reviews every entry).
    private var mistakeQuizCount: Int {
        UserDefaults.standard.object(forKey: "mistakeLimit.morpheme") as? Int ?? 8
    }

    private func startQuiz() async {
        let count = quizScope == "mistakes" ? mistakeQuizCount : 8
        if let result = try? await model.core.request("mnemonic.guideQuiz", ["scope": .string(quizScope), "count": .number(Double(count))]) {
            quizQuestions = result.list
        }
        if quizQuestions.isEmpty && quizScope == "mistakes" {
            // Nothing left to review: go back to the starter set.
            quizScope = "starter"
            if let result = try? await model.core.request("mnemonic.guideQuiz", ["scope": .string(quizScope), "count": .number(8)]) {
                quizQuestions = result.list
            }
        }
        quizIndex = 0
        quizCorrect = 0
        quizAnswered = false
        quizSelected = -1
        quizFinished = false
        await saveQuizProgress()
        await refreshQuizMistakes()
    }

    /// Continue an unfinished round from the last visit.
    private func resumeQuiz() async -> Bool {
        guard let state = try? await model.core.request("guideQuiz.state") else { return false }
        quizMistakeCount = state["mistakeCount"].integer
        let saved = state["progress"]
        let questions = saved["questions"].list
        guard !questions.isEmpty, questions.indices.contains(saved["index"].integer) else { return false }
        quizScope = saved["scope"].text.isEmpty ? "starter" : saved["scope"].text
        quizQuestions = questions
        quizIndex = saved["index"].integer
        quizCorrect = saved["correct"].integer
        quizSelected = saved["selected"].integer
        quizAnswered = quizSelected >= 0
        quizFinished = false
        return true
    }

    private func refreshQuizMistakes() async {
        if let state = try? await model.core.request("guideQuiz.state") {
            quizMistakeCount = state["mistakeCount"].integer
        }
    }

    private func saveQuizProgress() async {
        if quizFinished || quizQuestions.isEmpty {
            _ = try? await model.core.request("guideQuiz.clearProgress")
            return
        }
        _ = try? await model.core.request("guideQuiz.saveProgress", [
            "scope": .string(quizScope),
            "questions": .array(quizQuestions),
            "index": .number(Double(quizIndex)),
            "correct": .number(Double(quizCorrect)),
            "selected": .number(Double(quizAnswered ? quizSelected : -1))
        ])
    }

    private func answerQuiz(_ idx: Int) {
        guard !quizFinished, !quizAnswered, quizQuestions.indices.contains(quizIndex) else { return }
        quizAnswered = true
        quizSelected = idx
        let question = quizQuestions[quizIndex]
        let correctIndex = question["correctIndex"].integer
        let options = question["options"].list.map(\.text)
        if idx == correctIndex {
            quizCorrect += 1
        }
        // Wrong answers go to the mistake book's 词根词缀 category; right answers count toward removal.
        Task {
            _ = try? await model.core.request("guideQuiz.record", [
                "entryId": .string(question["entryId"].text),
                "correct": .bool(idx == correctIndex),
                "chosen": .string(options.indices.contains(idx) ? options[idx] : ""),
                "prompt": .string(question["prompt"].text),
                "answer": .string(options.indices.contains(correctIndex) ? options[correctIndex] : ""),
                // The options shown, so the review asks the question the same way.
                "options": J.strings(options), "kind": .string("text")
            ])
            await model.refreshMistakeBook()
            await saveQuizProgress()
            await refreshQuizMistakes()
        }
    }

    private func advanceQuiz() {
        if quizFinished {
            Task { await startQuiz() }
            return
        }
        guard quizAnswered else { return }
        quizIndex += 1
        quizAnswered = false
        quizSelected = -1
        if quizIndex >= quizQuestions.count {
            quizFinished = true
        }
        Task { await saveQuizProgress() }
    }
}
