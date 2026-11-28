import SwiftUI

enum TourTarget: Hashable { case search, roots, sentences, cloud, wordViewport }

struct TourTargets: PreferenceKey {
    static var defaultValue: [TourTarget: Anchor<CGRect>] = [:]
    static func reduce(value: inout [TourTarget: Anchor<CGRect>], nextValue: () -> [TourTarget: Anchor<CGRect>]) {
        value.merge(nextValue()) { _, new in new }
    }
}

extension View {
    func tourTarget(_ name: TourTarget) -> some View {
        transformAnchorPreference(key: TourTargets.self, value: .bounds) { targets, bounds in
            targets[name] = bounds
        }
    }
}

struct TourStep {
    let target: TourTarget
    let title: String
    let body: String
}

@MainActor extension AppModel {
    static let tourSteps: [TourStep] = [
        TourStep(target: .search, title: "查单词，再试试能否想起它",
                 body: "在搜索框输入 export 查释义，也可以输入「出口」反查英文。打开「先回想」后，再查同一个词时会先遮住释义，想好后按空格揭晓。"),
        TourStep(target: .roots, title: "拆开 export，记住一组词",
                 body: "在词条的「我的助记」里点「词根入门」。port 表示「搬运」。加上向外的 ex-，export 就是「出口」。换成向内的 im-，import 就是「进口」。"),
        TourStep(target: .sentences, title: "把读过的句子变成填空题",
                 body: "用「段落翻译」或「截图翻译」读文章。右键点击重点生词，选「收藏所在例句」。在「我的例句」点「开始自测」，从四个选项里填回原词。"),
        TourStep(target: .cloud, title: "把生词带到墨墨里复习",
                 body: "登录墨墨后，在这里选好云词本，再到词条页点「加入云词本」。想今天就学，点「今日新学」，随后可在「今日学习」查看。")
    ]

    func startTour() {
        sheet = nil
        page = .word
        showWindow?()
        tourIndex = 0
    }

    func setTourStep(_ index: Int) {
        guard Self.tourSteps.indices.contains(index) else {
            finishTour()
            return
        }
        if Self.tourSteps[index].target == .roots && recallMode { stopRecallMode() }
        tourIndex = index
    }

    func finishTour() {
        tourIndex = nil
        preferences.onboardingCompleted = true
        preferences.save()
    }
}

struct TourOverlay: View {
    @ObservedObject var model: AppModel
    var anchors: [TourTarget: Anchor<CGRect>]
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @FocusState private var tourFocused: Bool

    var body: some View {
        if let index = model.tourIndex, AppModel.tourSteps.indices.contains(index) {
            let step = AppModel.tourSteps[index]
            GeometryReader { geometry in
                let size = geometry.size
                let target = resolvedTarget(step: step, geometry: geometry)

                ZStack {
                    Color.black.opacity(0.001)
                        .contentShape(Rectangle())

                    Path { path in
                        path.addRect(CGRect(origin: .zero, size: size))
                        if !target.isEmpty {
                            path.addRoundedRect(in: target, cornerSize: CGSize(width: 11, height: 11))
                        }
                    }
                    .fill(Color.black.opacity(0.52), style: FillStyle(eoFill: true))
                    .allowsHitTesting(false)

                    if !target.isEmpty {
                        RoundedRectangle(cornerRadius: 11)
                            .strokeBorder(Palette.accent, lineWidth: 2)
                            .frame(width: target.width, height: target.height)
                            .position(x: target.midX, y: target.midY)
                            .allowsHitTesting(false)
                    }

                    TourCardLayout(target: target, preferLeft: step.target == .roots) {
                        card(step: step, index: index)
                    }
                }
                .focusable()
                .focused($tourFocused)
                .onAppear { tourFocused = true }
                .onExitCommand { model.finishTour() }
                .onMoveCommand { direction in
                    if direction == .left, index > 0 { model.setTourStep(index - 1) }
                    else if direction == .right { model.setTourStep(index + 1) }
                }
            }
        }
    }

    private func card(step: TourStep, index: Int) -> some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .center) {
                Text("快速引导 · \(index + 1) / \(AppModel.tourSteps.count)")
                    .font(.system(size: 11, weight: .semibold))
                    .foregroundStyle(Palette.deep)
                    .padding(.horizontal, 8)
                    .padding(.vertical, 3)
                    .background(Palette.wash, in: Capsule())
                Spacer()
                HStack(spacing: 4.5) {
                    ForEach(0..<AppModel.tourSteps.count, id: \.self) { i in
                        let active = i == index
                        Capsule()
                            .fill(active ? Palette.accent : Palette.border)
                            .frame(width: active ? 18 : 6, height: 6)
                            .contentShape(Rectangle())
                            .onTapGesture { model.setTourStep(i) }
                            .accessibilityLabel("第 \(i + 1) 步")
                    }
                }
            }

            VStack(alignment: .leading, spacing: 5) {
                Text(step.title)
                    .font(.system(size: 15.5, weight: .bold))
                    .foregroundStyle(Palette.ink)
                Text(step.body)
                    .font(.system(size: 12.5))
                    .lineSpacing(4)
                    .foregroundStyle(Palette.muted)
            }
            .fixedSize(horizontal: false, vertical: true)
            .padding(.top, 11)
            .id(index)
            .transition(.opacity)
            .animation(reduceMotion ? nil : .easeOut(duration: 0.1), value: index)

            HStack(alignment: .center) {
                Button("跳过引导") { model.finishTour() }
                    .buttonStyle(.plain)
                    .keyboardShortcut(.cancelAction)
                    .font(.system(size: 11.5))
                    .foregroundStyle(Palette.muted)
                Spacer()
                if index > 0 {
                    Button("上一步") { model.setTourStep(index - 1) }
                        .buttonStyle(MemoButtonStyle(compact: true))
                }
                Button(index == AppModel.tourSteps.count - 1 ? "开始使用" : "下一步") {
                    model.setTourStep(index + 1)
                }
                .buttonStyle(MemoButtonStyle(accent: true, compact: true))
                .keyboardShortcut(.defaultAction)
            }
            .padding(.top, 14)
        }
        .padding(.horizontal, 18)
        .padding(.vertical, 15)
        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 14, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 14, style: .continuous).strokeBorder(Palette.accent.opacity(0.45), lineWidth: 1.1))
    }

    private func resolvedTarget(step: TourStep, geometry: GeometryProxy) -> CGRect {
        guard let anchor = anchors[step.target] else { return .null }
        var bounds = geometry[anchor]
        if step.target == .roots, let viewport = anchors[.wordViewport] {
            bounds = bounds.intersection(geometry[viewport])
        }
        guard !bounds.isEmpty else { return .null }
        return bounds.insetBy(dx: -6, dy: -6).intersection(CGRect(origin: .zero, size: geometry.size))
    }
}

// Measure and place the card in the same layout pass, including when its text wraps.
private struct TourCardLayout: Layout {
    let target: CGRect
    let preferLeft: Bool

    func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
        proposal.replacingUnspecifiedDimensions()
    }

    func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        guard let card = subviews.first else { return }
        let margin: CGFloat = 14
        let gap: CGFloat = 14
        let width = min(336, max(1, bounds.width - margin * 2))
        let cardProposal = ProposedViewSize(width: width, height: nil)
        let height = card.sizeThatFits(cardProposal).height
        var x = (bounds.width - width) / 2
        var y = (bounds.height - height) / 2
        if !target.isEmpty {
            let leftFits = target.minX >= margin + width + gap
            let rightFits = target.maxX + gap + width + margin <= bounds.width
            if leftFits || rightFits {
                x = leftFits && (!rightFits || preferLeft) ? target.minX - gap - width : target.maxX + gap
                y = target.minY
            } else {
                x = target.midX - width / 2
                y = bounds.height - target.maxY >= target.minY ? target.maxY + gap : target.minY - gap - height
            }
        }
        let origin = CGPoint(x: bounds.minX + max(margin, min(x, bounds.width - width - margin)),
                             y: bounds.minY + max(margin, min(y, bounds.height - height - margin)))
        card.place(at: origin, anchor: .topLeading, proposal: cardProposal)
    }
}
