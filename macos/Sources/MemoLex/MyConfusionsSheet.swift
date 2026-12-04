import AppKit
import SwiftUI

/// 「我的形近词」: every pair the user added, newest first, to look up either word, open 形近区分 for the
/// pair or remove it. Opened from the 形近区分 sheet and from 「设置 → 数据与缓存」; the wording comes
/// from the core (UserConfusionText).
struct MyConfusionsSheet: View {
    @ObservedObject var model: AppModel
    @State private var list: J = .null
    @State private var filterText = ""
    @State private var appliedFilter = ""
    @State private var status = ""

    private var text: J { list["text"] }
    private var pairs: [J] { list["pairs"].list }
    private var shownPairs: [J] {
        let query = appliedFilter.trimmed
        guard !query.isEmpty else { return pairs }
        return pairs.filter {
            $0["a"].text.localizedCaseInsensitiveContains(query) || $0["b"].text.localizedCaseInsensitiveContains(query)
        }
    }

    var body: some View {
        VStack(spacing: 0) {
            DialogHeader(title: text["listTitle"].text) { model.sheet = nil }
            VStack(alignment: .leading, spacing: 10) {
                HStack(alignment: .lastTextBaseline, spacing: 10) {
                    Text(text["listTitle"].text).font(.system(size: 20, weight: .bold))
                    if !pairs.isEmpty {
                        Text(text["listCount"].text.replacingOccurrences(of: "{count}", with: "\(pairs.count)"))
                            .font(.system(size: 12.5))
                            .foregroundStyle(Palette.muted)
                    }
                }
                Text(text["listIntro"].text)
                    .font(.system(size: 12))
                    .foregroundStyle(Palette.muted)
                    .fixedSize(horizontal: false, vertical: true)

                if !pairs.isEmpty {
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
                }

                ScrollView {
                    if list != .null && shownPairs.isEmpty {
                        Text(pairs.isEmpty ? text["listEmpty"].text : text["listNoMatch"].text)
                            .font(.system(size: 12.5))
                            .foregroundStyle(Palette.muted)
                            .multilineTextAlignment(.center)
                            .frame(maxWidth: .infinity)
                            .padding(.top, 30)
                    } else {
                        LazyVStack(alignment: .leading, spacing: 8) {
                            ForEach(Array(shownPairs.enumerated()), id: \.offset) { index, pair in
                                card(pair)
                                    .hoverOutline()
                                    .staggeredAppear(index)
                            }
                        }
                        .padding(.trailing, 4)
                    }
                }

                if !status.isEmpty {
                    Text(status).font(.system(size: 11.5)).foregroundStyle(Palette.muted)
                }
            }
            .padding(22)
        }
        .frame(width: 640, height: min(620, (NSScreen.main?.visibleFrame.height ?? 700) - 80))
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
        .font(.system(size: 13))
        .noFocusRing()
        .task { await load() }
    }

    private func card(_ pair: J) -> some View {
        let a = pair["a"].text, b = pair["b"].text
        return HStack(alignment: .center, spacing: 10) {
            VStack(alignment: .leading, spacing: 5) {
                HStack(alignment: .top, spacing: 18) {
                    word(a, meaning: pair["meaningA"].text)
                    word(b, meaning: pair["meaningB"].text)
                }
                Text(pair["added"].text)
                    .font(.system(size: 10.5))
                    .foregroundStyle(Palette.muted)
            }
            Spacer(minLength: 8)
            Button(text["compare"].text) {
                model.sheet = nil
                model.openWordContrast(word: a, mode: "similar", focusWord: b)
            }
            .buttonStyle(PillButtonStyle())
            Button(text["remove"].text) {
                Task {
                    _ = try? await model.core.request("confusion.remove", ["a": .string(a), "b": .string(b)])
                    status = text["removed"].text.replacingOccurrences(of: "{a}", with: a).replacingOccurrences(of: "{b}", with: b)
                    await load()
                }
            }
            .buttonStyle(PillButtonStyle())
        }
        .padding(.horizontal, 14).padding(.vertical, 10)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Palette.paper, in: RoundedRectangle(cornerRadius: 11, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 11, style: .continuous).strokeBorder(Palette.border, lineWidth: 0.75))
    }

    private func word(_ value: String, meaning: String) -> some View {
        let brief = meaning.replacingOccurrences(of: "\n", with: "；")
        return VStack(alignment: .leading, spacing: 2) {
            Button(value) {
                model.sheet = nil
                model.lookup(value)
            }
            .buttonStyle(.plain)
            .font(.system(size: 16, weight: .semibold))
            .foregroundStyle(Palette.deep)
            .help("查 \(value)")
            if !brief.isEmpty {
                Text(brief.count > 48 ? String(brief.prefix(46)) + "…" : brief)
                    .font(.system(size: 11.5))
                    .foregroundStyle(Palette.muted)
                    .lineLimit(2)
            }
        }
        .frame(maxWidth: 230, alignment: .leading)
    }

    private func load() async {
        list = (try? await model.core.request("confusion.list")) ?? .null
    }
}
