import AppKit
import SwiftUI

/// Full-featured visual 「学习统计看板」 on macOS aggregating all local & synced learning modules
/// via the shared `dashboard.summary` core RPC (LearningStats.Build).
struct LearningDashboardView: View {
    @ObservedObject var model: AppModel
    @State private var summary: J = .null
    @State private var loading = true

    private var flashcardMastered: Int {
        guard let progress = model.loadFlashcardProgress() else { return 0 }
        return max(0, progress.cursor - progress.queue.count)
    }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: "学习统计看板") { model.sheet = nil }
            ScrollView {
                VStack(alignment: .leading, spacing: 14) {
                    headerSection
                    examCountdownSection
                    if summary == .null {
                        HStack(spacing: 8) {
                            ProgressView().controlSize(.small)
                            Text("正在汇总全部学习数据…")
                                .font(.system(size: 12.5))
                                .foregroundStyle(Palette.muted)
                        }
                        .frame(maxWidth: .infinity, minHeight: 200)
                    } else {
                        kpiGridSection
                        dailyStackedChartSection
                        donutGaugesSection
                        deepAnalyticsSection
                        moduleProgressSection
                        topRepeatedSection
                    }
                }
                .padding(22)
            }
        }
        .frame(width: 840, height: min(740, max(560, (NSScreen.main?.visibleFrame.height ?? 800) - 50)))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .task {
            await loadSummary()
        }
    }

    private var headerSection: some View {
        HStack(alignment: .center, spacing: 10) {
            VStack(alignment: .leading, spacing: 3) {
                Text("学习统计看板").font(.system(size: 22, weight: .bold))
                Text("汇总查词、错题本、我的形近词、例句自测、拼写易错、助记与卡片自测等全部学习数据。")
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.muted)
            }
            Spacer(minLength: 8)
            Button("错题本") { model.openMistakeBook() }
                .buttonStyle(PillButtonStyle())
            Button("我的形近词") { model.openMyConfusions() }
                .buttonStyle(PillButtonStyle())
            Button("我的例句") { model.openMySentences() }
                .buttonStyle(PillButtonStyle())
        }
    }

    @ViewBuilder
    private var examCountdownSection: some View {
        if model.preferences.showCountdown {
            let cal = Calendar.current
            let daysLeft = max(0, cal.dateComponents([.day], from: cal.startOfDay(for: Date()), to: cal.startOfDay(for: model.preferences.examDate)).day ?? 0)
            HStack {
                Text("目标考试：\(model.preferences.examName.trimmed.isEmpty ? "考试" : model.preferences.examName.trimmed)")
                    .font(.system(size: 12.5, weight: .semibold))
                Spacer()
                Text("还剩 \(daysLeft) 天")
                    .font(.system(size: 13.5, weight: .bold))
            }
            .foregroundStyle(Color(red: 0.65, green: 0.34, blue: 0.03))
            .padding(.horizontal, 14).padding(.vertical, 9)
            .background(Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.14), in: RoundedRectangle(cornerRadius: 10, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(Color(red: 0.96, green: 0.62, blue: 0.04).opacity(0.35), lineWidth: 0.8))
        }
    }

    private var kpiGridSection: some View {
        let mistakes = summary["mistakes"]
        let confusions = summary["confusions"]
        let sentences = summary["sentences"]
        let mnemonics = summary["mnemonics"]
        let spelling = summary["spellingPatterns"]
        let cols = Array(repeating: GridItem(.flexible(), spacing: 8), count: 3)

        return LazyVGrid(columns: cols, spacing: 8) {
            kpiCard(
                "连续活跃",
                value: "\(summary["activeStreakDays"].integer) 天",
                hint: "今日活跃 \(summary["todayTotalActions"].integer) 项 · 查词 \(summary["todayLookups"].integer)",
                tint: hexColor("#0EA5E9")
            )
            kpiCard(
                "累计查词",
                value: "\(summary["totalLookups"].integer)",
                hint: "共 \(summary["uniqueWordsLookedUp"].integer) 词 · 反复查 \(summary["repeatedWordsCount"].integer) 词",
                tint: hexColor("#14B8A6")
            )
            kpiCard(
                "错题本待巩固",
                value: "\(mistakes["totalPending"].integer)",
                hint: "今日已复习 \(mistakes["reviewedToday"].integer) · 待复习 \(mistakes["dueToday"].integer)",
                tint: hexColor("#F43F5E"),
                action: { model.openMistakeBook() }
            )
            kpiCard(
                "我的形近词",
                value: "\(confusions["totalGroups"].integer) 组",
                hint: "共 \(confusions["totalUniqueWords"].integer) 词 · 已掌握 \(confusions["masteredGroups"].integer) 组",
                tint: hexColor("#F59E0B"),
                action: { model.openMyConfusions() }
            )
            kpiCard(
                "收藏例句",
                value: "\(sentences["totalCount"].integer) 条",
                hint: "云端 \(sentences["cloudCount"].integer) · 本机 \(sentences["localCount"].integer) · 覆盖 \(sentences["distinctWords"].integer) 词",
                tint: hexColor("#10B981"),
                action: { model.openMySentences() }
            )
            kpiCard(
                "助记与拼写易错",
                value: "\(mnemonics["savedNoteCount"].integer) / \(spelling["activePatterns"].integer)",
                hint: "个人助记 \(mnemonics["savedNoteCount"].integer) 条 · 拼写易错 \(spelling["activePatterns"].integer) 词",
                tint: hexColor("#8B5CF6")
            )
        }
    }

    private var dailyStackedChartSection: some View {
        let points = summary["dailyActivity14"].list
        let sum14 = points.reduce(0) { $0 + $1["total"].integer }
        let maxVal = max(1, points.map { $0["total"].integer }.max() ?? 1)

        return sectionCard("近 14 天综合学习趋势", badge: "近 14 天累计 \(sum14) 项 · 近 7 天查词 \(summary["weekLookups"].integer)") {
            VStack(alignment: .leading, spacing: 10) {
                HStack(spacing: 14) {
                    legendDot("查词", hex: "#0EA5E9")
                    legendDot("错题复习", hex: "#F43F5E")
                    legendDot("形近抽测", hex: "#F59E0B")
                    legendDot("例句学习", hex: "#10B981")
                }

                HStack(alignment: .bottom, spacing: 6) {
                    ForEach(Array(points.enumerated()), id: \.offset) { idx, pt in
                        let total = pt["total"].integer
                        let lookups = pt["lookups"].integer
                        let mRev = pt["mistakeReviews"].integer
                        let cTest = pt["confusionTests"].integer
                        let sAct = pt["sentenceActivity"].integer
                        let isToday = pt["isToday"].flag
                        let barH = total == 0 ? 4.0 : max(10.0, 76.0 * Double(total) / Double(maxVal))

                        VStack(spacing: 4) {
                            Text(total > 0 ? "\(total)" : "")
                                .font(.system(size: 9.5, weight: .semibold))
                                .foregroundStyle(isToday ? Palette.deep : Palette.muted)
                                .frame(height: 13)

                            if total == 0 {
                                RoundedRectangle(cornerRadius: 2, style: .continuous)
                                    .fill(Palette.border)
                                    .frame(width: 18, height: 4)
                            } else {
                                let segs: [(count: Int, hex: String)] = [
                                    (sAct, "#10B981"),
                                    (cTest, "#F59E0B"),
                                    (mRev, "#F43F5E"),
                                    (lookups, "#0EA5E9")
                                ].filter { $0.count > 0 }

                                VStack(spacing: 0) {
                                    ForEach(Array(segs.enumerated()), id: \.offset) { _, seg in
                                        Rectangle()
                                            .fill(hexColor(seg.hex))
                                            .frame(height: max(2.0, barH * Double(seg.count) / Double(total)))
                                    }
                                }
                                .frame(width: 18, height: barH)
                                .clipShape(RoundedRectangle(cornerRadius: 4, style: .continuous))
                            }

                            Text(isToday ? "今天" : (idx % 2 == 1 ? pt["label"].text : ""))
                                .font(.system(size: 9.5, weight: isToday ? .bold : .regular))
                                .foregroundStyle(isToday ? Palette.ink : Palette.muted)
                                .frame(height: 13)
                        }
                        .frame(maxWidth: .infinity)
                        .help("\(pt["dateKey"].text)（共 \(total) 项）\n查词 \(lookups) · 错题复习 \(mRev) · 形近抽测 \(cTest) · 例句 \(sAct)")
                    }
                }
                .frame(height: 118, alignment: .bottom)
            }
        }
    }

    private var donutGaugesSection: some View {
        let conf = summary["confusions"]
        let mist = summary["mistakes"]
        let today = summary["todayProgress"]
        let confAcc: Int? = conf["accuracyPercent"] == .null ? nil : conf["accuracyPercent"].integer
        let mistAcc: Int? = mist["accuracyPercent"] == .null ? nil : mist["accuracyPercent"].integer
        let todayQueue = today["totalQueueToday"].integer
        let todayPct: Int? = todayQueue > 0 ? today["completionPercent"].integer : (summary["todayTotalActions"].integer > 0 ? 100 : nil)
        let cols = Array(repeating: GridItem(.flexible(), spacing: 8), count: 3)

        return LazyVGrid(columns: cols, spacing: 8) {
            donutGaugeCard(
                title: "形近词抽测正确率",
                percent: confAcc,
                centerSub: confAcc != nil ? "正确率" : "暂无记录",
                detail: conf["totalRight"].integer + conf["totalWrong"].integer > 0
                    ? "累计答对 \(conf["totalRight"].integer) · 答错 \(conf["totalWrong"].integer)\n已掌握 \(conf["masteredGroups"].integer) / \(conf["totalGroups"].integer) 组"
                    : "在「我的形近词」发起抽测后自动统计",
                tint: hexColor("#F59E0B")
            )
            donutGaugeCard(
                title: "错题本复习正确率",
                percent: mistAcc,
                centerSub: mistAcc != nil ? "正确率" : "暂无记录",
                detail: mist["totalRight"].integer + mist["totalWrong"].integer > 0
                    ? "累计答对 \(mist["totalRight"].integer) · 答错 \(mist["totalWrong"].integer)\n当前待巩固 \(mist["totalPending"].integer) 项"
                    : "在「错题本」复习后自动统计",
                tint: hexColor("#0EA5E9")
            )
            donutGaugeCard(
                title: "今日巩固完成度",
                percent: todayPct,
                centerSub: "今日进度",
                detail: todayQueue > 0
                    ? "今日已测 \(today["completedToday"].integer) / \(todayQueue)\n（错题 \(mist["reviewedToday"].integer) + 形近词 \(conf["testedToday"].integer)）"
                    : "当前暂无待复习错题与形近词",
                tint: hexColor("#10B981")
            )
        }
    }

    private var deepAnalyticsSection: some View {
        let mist = summary["mistakes"]
        let conf = summary["confusions"]
        let weakWords = mist["topWeakWords"].list

        return HStack(alignment: .top, spacing: 12) {
            sectionCard("错题本分布", badge: "待巩固 \(mist["totalPending"].integer) · 今日已复习 \(mist["reviewedToday"].integer)") {
                VStack(alignment: .leading, spacing: 10) {
                    VStack(alignment: .leading, spacing: 6) {
                        Text("错题来源分布")
                            .font(.system(size: 11.5, weight: .semibold))
                            .foregroundStyle(Palette.muted)
                        horizontalCategoryBars(mist["categories"].list, total: mist["totalPending"].integer)
                    }

                    VStack(alignment: .leading, spacing: 6) {
                        Text("掌握难度分布")
                            .font(.system(size: 11.5, weight: .semibold))
                            .foregroundStyle(Palette.muted)
                        segmentedDistributionBar(mist["tiers"].list, emptyMessage: "错题本暂无待巩固记录，继续保持！")
                    }

                    if !weakWords.isEmpty {
                        VStack(alignment: .leading, spacing: 6) {
                            Text("优先攻克薄弱词（点击查词）")
                                .font(.system(size: 11.5, weight: .semibold))
                                .foregroundStyle(Palette.muted)
                            MorphemeFlowLayout(spacing: 6, lineSpacing: 5, expandLast: false) {
                                ForEach(Array(weakWords.enumerated()), id: \.offset) { _, w in
                                    let word = w["word"].text
                                    Button("\(word) · \(w["levelLabel"].text)") {
                                        model.sheet = nil
                                        model.lookup(word)
                                    }
                                    .buttonStyle(PillButtonStyle())
                                    .help("来源：\(w["categoryLabel"].text) · 错 \(w["wrongCount"].integer) / 对 \(w["rightCount"].integer)（点击查词）")
                                }
                            }
                        }
                    }
                }
            }

            sectionCard("我的形近词掌握全景", badge: "共 \(conf["totalGroups"].integer) 组 · \(conf["totalUniqueWords"].integer) 词") {
                VStack(alignment: .leading, spacing: 10) {
                    VStack(alignment: .leading, spacing: 6) {
                        Text("7 档掌握状态占比")
                            .font(.system(size: 11.5, weight: .semibold))
                            .foregroundStyle(Palette.muted)
                        segmentedDistributionBar(conf["tiers"].list, emptyMessage: "尚未收藏形近词，可在查词页或「我的形近词」添加。")
                    }

                    LazyVGrid(columns: [GridItem(.flexible(), spacing: 6), GridItem(.flexible(), spacing: 6)], spacing: 6) {
                        miniStatTile("形近词组 / 多词组", value: "\(conf["totalGroups"].integer) 组（多词 \(conf["multiWordGroups"].integer)）")
                        miniStatTile("覆盖单词总数", value: "\(conf["totalUniqueWords"].integer) 词")
                        miniStatTile("今日已测 / 待测", value: "\(conf["testedToday"].integer) / \(conf["dueToday"].integer)")
                        miniStatTile("已掌握词组", value: "\(conf["masteredGroups"].integer) 组")
                    }
                }
            }
        }
    }

    private var moduleProgressSection: some View {
        let sent = summary["sentences"]
        let spell = summary["spellingPatterns"]
        let mnem = summary["mnemonics"]
        let mod = summary["modules"]
        let sentQuizTotal = sent["quizTotal"].integer
        let sentRatio: Double = sentQuizTotal > 0 ? Double(sent["quizCompleted"].integer) / Double(sentQuizTotal) : (sent["totalCount"].integer > 0 ? 1.0 : 0.0)
        let rootTotal = mod["rootQuizTotal"].integer
        let rootRatio: Double? = rootTotal > 0 ? Double(mod["rootQuizCompleted"].integer) / Double(rootTotal) : nil
        let stubTotal = mod["stubbornTotal"].integer
        let stubMastered = mod["flashcardMastered"].integer
        let stubRatio: Double = stubTotal > 0 ? Double(stubMastered) / Double(stubTotal) : (stubMastered > 0 ? 1.0 : 0.0)
        let spellKinds = spell["kinds"].list

        return LazyVGrid(columns: [GridItem(.flexible(), spacing: 8), GridItem(.flexible(), spacing: 8)], spacing: 8) {
            moduleCard(
                title: "我的例句与自测",
                value: "\(sent["totalCount"].integer) 条",
                detail: sentQuizTotal > 0
                    ? "云端 \(sent["cloudCount"].integer) · 本机 \(sent["localCount"].integer) · 复习 \(sent["totalReviews"].integer) 次\n例句自测：已完成 \(sent["quizCompleted"].integer) / \(sentQuizTotal)（对 \(sent["quizCorrect"].integer) · 错 \(sent["quizWrong"].integer)）"
                    : "云端 \(sent["cloudCount"].integer) · 本机 \(sent["localCount"].integer) · 覆盖 \(sent["distinctWords"].integer) 词 · 复习 \(sent["totalReviews"].integer) 次",
                ratio: sentRatio,
                tint: hexColor("#10B981")
            ) {
                EmptyView()
            }

            moduleCard(
                title: "拼写易错模式",
                value: "\(spell["activePatterns"].integer) 词",
                detail: spell["activePatterns"].integer > 0
                    ? "累计拼写失误 \(spell["totalSlips"].integer) 次，按错因归类如下："
                    : "暂无待巩固的拼写易错模式记录。",
                ratio: nil,
                tint: hexColor("#F43F5E")
            ) {
                if !spellKinds.isEmpty {
                    MorphemeFlowLayout(spacing: 5, lineSpacing: 4, expandLast: false) {
                        ForEach(Array(spellKinds.enumerated()), id: \.offset) { _, k in
                            let c = hexColor(k["colorHex"].text)
                            Text("\(k["label"].text) \(k["count"].integer)")
                                .font(.system(size: 10.5, weight: .semibold))
                                .foregroundStyle(c)
                                .padding(.horizontal, 6).padding(.vertical, 2)
                                .background(Palette.paper, in: RoundedRectangle(cornerRadius: 6, style: .continuous))
                                .overlay(RoundedRectangle(cornerRadius: 6, style: .continuous).strokeBorder(c.opacity(0.65), lineWidth: 0.75))
                        }
                    }
                }
            }

            moduleCard(
                title: "词根词缀与助记",
                value: "\(mnem["savedNoteCount"].integer) 助记",
                detail: rootTotal > 0
                    ? "小测进行中：\(mod["rootQuizCompleted"].integer) / \(rootTotal)（答对 \(mod["rootQuizCorrect"].integer)）· 手册错题 \(mod["rootMistakeCount"].integer)\n个人/云端助记：\(mnem["savedNoteCount"].integer) 条（覆盖 \(mnem["savedWordCount"].integer) 词）"
                    : "词根词缀手册错题 \(mod["rootMistakeCount"].integer) 项\n个人/云端助记：\(mnem["savedNoteCount"].integer) 条（覆盖 \(mnem["savedWordCount"].integer) 词）",
                ratio: rootRatio,
                tint: hexColor("#8B5CF6")
            ) {
                EmptyView()
            }

            moduleCard(
                title: "顽固词卡片自测",
                value: "\(stubMastered) 已掌握",
                detail: stubTotal > 0
                    ? "卡片自测已掌握 \(stubMastered) / \(stubTotal) 个顽固词（\(Int(round(100.0 * min(1.0, max(0.0, stubRatio)))))%）"
                    : (stubMastered > 0 ? "卡片自测已累计掌握 \(stubMastered) 个单词" : "登录墨墨账号并完成卡片自测后将在此展示进度"),
                ratio: stubRatio,
                tint: hexColor("#0EA5E9")
            ) {
                EmptyView()
            }
        }
    }

    private var topRepeatedSection: some View {
        let topWords = summary["topRepeatedWords"].list
        return sectionCard("最常复查的词", badge: "反复查词（≥3次）共 \(summary["repeatedWordsCount"].integer) 个") {
            if topWords.isEmpty {
                Text("暂无重复查询 2 次以上的单词，继续查词积累吧！")
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.muted)
            } else {
                MorphemeFlowLayout(spacing: 8, lineSpacing: 7, expandLast: false) {
                    ForEach(Array(topWords.enumerated()), id: \.offset) { _, item in
                        let w = item["word"].text
                        Button("\(w) · \(item["lookupCount"].integer) 次") {
                            model.sheet = nil
                            model.lookup(w)
                        }
                        .buttonStyle(PillButtonStyle(compact: false))
                        .help("点击复习「\(w)」（最近查询：\(item["displayTime"].text)）")
                    }
                }
            }
        }
    }

    // MARK: - Reusable Visual Building Blocks

    private func kpiCard(_ title: String, value: String, hint: String, tint: Color, action: (() -> Void)? = nil) -> some View {
        let content = VStack(alignment: .leading, spacing: 3) {
            Text(title).font(.system(size: 11, weight: .semibold)).foregroundStyle(Palette.muted)
            Text(value).font(.system(size: 21, weight: .bold)).foregroundStyle(tint)
            Text(hint).font(.system(size: 10.5)).foregroundStyle(Palette.muted).lineLimit(1)
        }
        .padding(11)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.wash.opacity(0.6), in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))

        return Group {
            if let action {
                Button(action: action) { content }
                    .buttonStyle(.plain)
                    .hoverOutline()
            } else {
                content
            }
        }
    }

    private func sectionCard<Content: View>(_ title: String, badge: String, @ViewBuilder content: () -> Content) -> some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack {
                Text(title).font(.system(size: 13.5, weight: .semibold))
                Spacer()
                Text(badge).font(.system(size: 11)).foregroundStyle(Palette.muted)
            }
            content()
        }
        .padding(15)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 12, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func donutGaugeCard(title: String, percent: Int?, centerSub: String, detail: String, tint: Color) -> some View {
        let clamped = Double(min(100, max(0, percent ?? 0))) / 100.0
        return HStack(spacing: 12) {
            ZStack {
                Circle()
                    .stroke(Palette.border, lineWidth: 8.5)
                if clamped > 0 {
                    Circle()
                        .trim(from: 0, to: clamped)
                        .stroke(tint, style: StrokeStyle(lineWidth: 8.5, lineCap: .round))
                        .rotationEffect(.degrees(-90))
                }
                VStack(spacing: 1) {
                    Text(percent.map { "\($0)%" } ?? "—")
                        .font(.system(size: 16, weight: .bold))
                        .foregroundStyle(percent != nil ? tint : Palette.muted)
                    Text(centerSub)
                        .font(.system(size: 9.5))
                        .foregroundStyle(Palette.muted)
                }
            }
            .frame(width: 78, height: 78)

            VStack(alignment: .leading, spacing: 4) {
                Text(title).font(.system(size: 12.5, weight: .semibold))
                Text(detail)
                    .font(.system(size: 11))
                    .foregroundStyle(Palette.muted)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
        .padding(11)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.wash.opacity(0.55), in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func segmentedDistributionBar(_ items: [J], emptyMessage: String) -> some View {
        let total = items.reduce(0) { $0 + $1["count"].integer }
        let nonZero = items.filter { $0["count"].integer > 0 }
        return VStack(alignment: .leading, spacing: 8) {
            if total == 0 {
                Text(emptyMessage).font(.system(size: 11.5)).foregroundStyle(Palette.muted)
            } else {
                GeometryReader { geo in
                    HStack(spacing: 1) {
                        ForEach(Array(nonZero.enumerated()), id: \.offset) { _, seg in
                            let cnt = seg["count"].integer
                            let pct = Int(round(100.0 * Double(cnt) / Double(total)))
                            Rectangle()
                                .fill(hexColor(seg["colorHex"].text))
                                .frame(width: max(3, (geo.size.width - CGFloat(max(0, nonZero.count - 1))) * CGFloat(cnt) / CGFloat(total)))
                                .help("\(seg["label"].text)：\(cnt)（\(pct)%）")
                        }
                    }
                }
                .frame(height: 13)
                .background(Palette.paper)
                .clipShape(Capsule())

                MorphemeFlowLayout(spacing: 10, lineSpacing: 4, expandLast: false) {
                    ForEach(Array(items.enumerated()), id: \.offset) { _, item in
                        let cnt = item["count"].integer
                        HStack(spacing: 4) {
                            Circle()
                                .fill(hexColor(item["colorHex"].text))
                                .opacity(cnt > 0 ? 1.0 : 0.35)
                                .frame(width: 8, height: 8)
                            Text("\(item["label"].text) \(cnt)")
                                .font(.system(size: 11))
                                .foregroundStyle(cnt > 0 ? Palette.ink : Palette.muted)
                        }
                    }
                }
            }
        }
    }

    private func horizontalCategoryBars(_ items: [J], total: Int) -> some View {
        let maxC = max(1, items.map { $0["count"].integer }.max() ?? 1)
        return VStack(spacing: 6) {
            ForEach(Array(items.enumerated()), id: \.offset) { _, item in
                let cnt = item["count"].integer
                let pct = total > 0 ? Int(round(100.0 * Double(cnt) / Double(total))) : 0
                HStack(spacing: 8) {
                    Text(item["label"].text)
                        .font(.system(size: 11.5))
                        .frame(width: 60, alignment: .leading)
                    GeometryReader { geo in
                        ZStack(alignment: .leading) {
                            Capsule().fill(Palette.paper)
                            if cnt > 0 {
                                Capsule()
                                    .fill(hexColor(item["colorHex"].text))
                                    .frame(width: max(6, geo.size.width * CGFloat(cnt) / CGFloat(maxC)))
                            }
                        }
                    }
                    .frame(height: 9)
                    Text(total > 0 ? "\(cnt) (\(pct)%)" : "0")
                        .font(.system(size: 10.5))
                        .foregroundStyle(Palette.muted)
                        .frame(width: 54, alignment: .trailing)
                }
            }
        }
    }

    private func miniStatTile(_ label: String, value: String) -> some View {
        VStack(alignment: .leading, spacing: 2) {
            Text(label).font(.system(size: 10.5)).foregroundStyle(Palette.muted)
            Text(value).font(.system(size: 13, weight: .bold))
        }
        .padding(.horizontal, 9).padding(.vertical, 7)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 8, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 8, style: .continuous).strokeBorder(Palette.border.opacity(0.8), lineWidth: 0.7))
    }

    private func moduleCard<Extra: View>(
        title: String,
        value: String,
        detail: String,
        ratio: Double?,
        tint: Color,
        @ViewBuilder extra: () -> Extra
    ) -> some View {
        VStack(alignment: .leading, spacing: 6) {
            HStack {
                Text(title).font(.system(size: 12.5, weight: .semibold))
                Spacer()
                Text(value).font(.system(size: 13, weight: .bold)).foregroundStyle(tint)
            }
            Text(detail)
                .font(.system(size: 11))
                .foregroundStyle(Palette.muted)
                .fixedSize(horizontal: false, vertical: true)
            if let ratio {
                let clamped = min(1.0, max(0.0, ratio))
                GeometryReader { geo in
                    ZStack(alignment: .leading) {
                        Capsule().fill(Palette.paper)
                        if clamped > 0 {
                            Capsule().fill(tint).frame(width: max(6, geo.size.width * CGFloat(clamped)))
                        }
                    }
                }
                .frame(height: 8)
            }
            extra()
        }
        .padding(12)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.canvas, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.8))
    }

    private func legendDot(_ label: String, hex: String) -> some View {
        HStack(spacing: 5) {
            RoundedRectangle(cornerRadius: 2.5, style: .continuous)
                .fill(hexColor(hex))
                .frame(width: 9, height: 9)
            Text(label).font(.system(size: 11)).foregroundStyle(Palette.muted)
        }
    }

    private func hexColor(_ hex: String) -> Color {
        let cleaned = hex.trimmingCharacters(in: CharacterSet(charactersIn: "# "))
        guard cleaned.count == 6, let value = UInt64(cleaned, radix: 16) else { return Palette.accent }
        let r = Double((value >> 16) & 0xFF) / 255.0
        let g = Double((value >> 8) & 0xFF) / 255.0
        let b = Double(value & 0xFF) / 255.0
        return Color(red: r, green: g, blue: b)
    }

    private func loadSummary() async {
        loading = true
        defer { loading = false }
        await model.refreshContextSentences()
        let formatter = DateFormatter()
        formatter.dateFormat = "MM/dd HH:mm"
        let histPayload: [J] = model.history.map { rec in
            .object([
                "word": .string(rec.word),
                "count": .number(Double(rec.count)),
                "timestamp": .number(rec.date.timeIntervalSince1970),
                "displayTime": .string(formatter.string(from: rec.date))
            ])
        }
        let req: [String: J] = [
            "history": .array(histPayload),
            "flashcardMastered": .number(Double(flashcardMastered)),
            "stubbornTotal": .number(Double(model.stubbornTotal))
        ]
        if let res = try? await model.core.request("dashboard.summary", req) {
            summary = res
        }
    }
}
