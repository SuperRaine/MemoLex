using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using MemoLex.Core;

namespace MemoLex.Services;

public sealed record TodayStudyPlan(
    string Day,
    int Target,
    int Finished,
    IReadOnlyList<TodayStudyItem> Items,
    bool NewTruncated = false,
    bool ReviewTruncated = false,
    bool SyncMismatch = false,
    int? PendingReviewTotal = null)
{
    public int PendingNewCount => Items.Count(item => item.IsNew && !item.IsFinished);
    public int PendingReviewCount => Items.Count(item => !item.IsNew && !item.IsFinished);
    public int EffectivePendingReviewCount => PendingReviewTotal is int total && total > PendingReviewCount ? total : PendingReviewCount;
    public bool HasExactReviewCount => !ReviewTruncated || PendingReviewTotal.HasValue;
    public bool IsTruncated => NewTruncated || ReviewTruncated;
    public int TotalKnownCount => Finished + PendingNewCount + EffectivePendingReviewCount;
    public bool NeedsSync => SyncMismatch || (Target > 0 && TotalKnownCount == 0);
    public int? NewWordsNeeded =>
        Target > 0 && !NeedsSync && ((!NewTruncated && HasExactReviewCount) || Target <= TotalKnownCount)
            ? Math.Max(0, Target - TotalKnownCount)
            : null;
}

public sealed record TodayStudyCandidates(IReadOnlyList<Vocabulary> Words, int Excluded);
public sealed record TodayStudyBatch(int Selected, int Eligible, int? Added)
{
    public string Summary => Added == null ? "添加结果待确认，请在墨墨背单词核对后再试"
        : Eligible == 0 ? "所选单词都已加入计划或已学过"
        : Added == Selected ? $"已提交 {Added} 个新词，手机端同步后可查看"
        : $"墨墨接收 {Added} 个新词，另有 {Selected - Added} 个未加入";
}

public sealed partial class MaiMemoClient
{
    internal const int StudyBatchLimit = 1000;
    internal const int StudyMaxPages = 5;
    internal const int StudyMaxItems = StudyBatchLimit * StudyMaxPages;
    private static readonly TimeSpan BeijingOffset = TimeSpan.FromHours(8);
    private static readonly DateTimeOffset MinStudyRecordDate = new(2010, 1, 1, 0, 0, 0, BeijingOffset);

    private readonly record struct DueRecordSummary(string Id, DateTimeOffset? NextStudyDate, bool IsWellFamiliar);
    private readonly record struct OverflowBoundary(DateTimeOffset Date, int TotalCount, HashSet<string> SampledIds);

    internal static string TodayPlanDay() => DateTimeOffset.UtcNow.ToOffset(BeijingOffset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public Task<TodayStudyPlan> GetTodayPlanAsync(CancellationToken cancellationToken = default) =>
        GetTodayPlanAsync(progress: null, cancellationToken);

    public async Task<TodayStudyPlan> GetTodayPlanAsync(IProgress<string>? progress, CancellationToken cancellationToken = default)
    {
        using var account = BeginAccountOperation();
        var day = TodayPlanDay();
        var data = await SendAsync(HttpMethod.Post, "memo/study/get_study_progress", null, cancellationToken);
        if (!data.TryGetProperty("progress", out var progressNode) || progressNode.ValueKind != JsonValueKind.Object
            || !progressNode.TryGetProperty("finished", out var done) || done.ValueKind != JsonValueKind.Number || !done.TryGetInt32(out var finished) || finished < 0
            || !progressNode.TryGetProperty("total", out var total) || total.ValueKind != JsonValueKind.Number || !total.TryGetInt32(out var target) || target < 0)
            throw new MaiMemoException("墨墨未返回完整的今日学习进度");

        // Fast path: when daily target <= 1000, a single unfiltered fetch usually returns every item.
        if (target <= StudyBatchLimit)
        {
            var singleBatch = await GetTodayItemsAsync(cancellationToken);
            if (singleBatch.Count < StudyBatchLimit)
            {
                CheckStudyDay(day);
                var syncMismatch = finished != singleBatch.Count(item => item.IsFinished);
                return new(day, target, finished, singleBatch, NewTruncated: false, ReviewTruncated: false, SyncMismatch: syncMismatch);
            }
        }

        // Partitioned path (> 1000 target or >= 1000 total items): fetch unfinished new & review separately
        // so completed words never consume the 1000-item API cap and new words are never hidden behind reviews.
        var pendingNew = await GetTodayItemsAsync(isFinished: false, isNew: true, cancellationToken);
        var pendingReview = await GetTodayItemsAsync(isFinished: false, isNew: false, cancellationToken);

        var knownById = new Dictionary<string, TodayStudyItem>(pendingNew.Count + pendingReview.Count, StringComparer.Ordinal);
        foreach (var item in pendingNew.Concat(pendingReview))
            knownById.TryAdd(item.Id, item);

        var newTruncated = pendingNew.Count == StudyBatchLimit;
        var reviewTruncated = pendingReview.Count == StudyBatchLimit;
        int? pendingReviewTotal = null;

        // Multi-page expansion: when pending reviews hit the 1000-item API cap, paginate due study records
        // (up to StudyMaxPages = 5 pages / 5000 words) and cross-check unseen IDs against get_today_items.
        if (reviewTruncated)
        {
            (reviewTruncated, pendingReviewTotal) = await ExpandPendingReviewsAsync(day, knownById, progress, cancellationToken);
        }

        var ordered = knownById.Values.Where(item => !item.IsFinished).OrderBy(item => item.Order).ToArray();
        CheckStudyDay(day);
        return new(day, target, finished, ordered, NewTruncated: newTruncated, ReviewTruncated: reviewTruncated, SyncMismatch: false, PendingReviewTotal: pendingReviewTotal);
    }

    private async Task<(bool ReviewTruncated, int? PendingReviewTotal)> ExpandPendingReviewsAsync(
        string day,
        Dictionary<string, TodayStudyItem> knownById,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        try
        {
            var rangeEnd = ParseBeijingDayEnd(day);
            progress?.Report("待复习超过 1000 词，正在统计待复习总量…");
            var dueTotal = await CountDueRecordsAsync(MinStudyRecordDate, rangeEnd, cancellationToken);
            if (dueTotal <= 0)
                return (true, null);

            var recordsById = new Dictionary<string, DueRecordSummary>(Math.Min(dueTotal, StudyMaxItems), StringComparer.Ordinal);
            var overflowBoundaries = new List<OverflowBoundary>();
            var overflowDates = new HashSet<DateTimeOffset>();
            var cursor = MinStudyRecordDate;
            var reachedRangeEnd = false;
            var pagesScanned = 0;
            var maxAttempts = StudyMaxPages * 4;

            for (var attempt = 0; attempt < maxAttempts && pagesScanned < StudyMaxPages && recordsById.Count < StudyMaxItems; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (cursor > rangeEnd)
                {
                    reachedRangeEnd = true;
                    break;
                }

                progress?.Report($"待复习超过 1000 词，正在分页读取第 {pagesScanned + 1}/{StudyMaxPages} 页…");
                var page = await QueryDueRecordsPageAsync(cursor, rangeEnd, cancellationToken);
                pagesScanned++;
                foreach (var record in page)
                    recordsById[record.Id] = record;

                if (page.Count < StudyBatchLimit)
                {
                    reachedRangeEnd = true;
                    break;
                }

                var accountedBeforeBoundary = CountAccountedDueRecords(recordsById, overflowBoundaries, overflowDates);
                if (accountedBeforeBoundary >= dueTotal)
                {
                    reachedRangeEnd = true;
                    break;
                }

                var boundary = page.Where(record => record.NextStudyDate.HasValue)
                    .Select(record => record.NextStudyDate!.Value)
                    .DefaultIfEmpty()
                    .Max();
                if (boundary == default)
                    break;

                if (boundary < cursor)
                {
                    // Some backends round start timestamps to ms, s, or whole Beijing days.
                    if (cursor - boundary < TimeSpan.FromMilliseconds(1))
                    {
                        cursor = boundary.AddMilliseconds(1);
                        pagesScanned--;
                        continue;
                    }
                    if (cursor - boundary < TimeSpan.FromSeconds(1))
                    {
                        cursor = boundary.AddSeconds(1);
                        pagesScanned--;
                        continue;
                    }
                    if (boundary.ToOffset(BeijingOffset).TimeOfDay == TimeSpan.Zero && cursor - boundary < TimeSpan.FromDays(1))
                    {
                        cursor = boundary.AddDays(1);
                        pagesScanned--;
                        continue;
                    }
                    break;
                }

                var boundaryCount = await CountDueRecordsAsync(boundary, boundary, cancellationToken);
                if (boundaryCount > StudyBatchLimit)
                {
                    var sampledIds = page.Where(record => record.NextStudyDate == boundary)
                        .Select(record => record.Id)
                        .ToHashSet(StringComparer.Ordinal);
                    if (sampledIds.Count < StudyBatchLimit)
                    {
                        var boundarySample = await QueryDueRecordsPageAsync(boundary, boundary, cancellationToken);
                        foreach (var record in boundarySample)
                        {
                            recordsById[record.Id] = record;
                            if (record.NextStudyDate == boundary) sampledIds.Add(record.Id);
                        }
                    }
                    if (overflowDates.Add(boundary))
                        overflowBoundaries.Add(new OverflowBoundary(boundary, boundaryCount, sampledIds));
                }
                else
                {
                    var collectedAtBoundary = recordsById.Values.Count(record => record.NextStudyDate == boundary);
                    if (collectedAtBoundary < boundaryCount)
                    {
                        var fullBoundary = await QueryDueRecordsPageAsync(boundary, boundary, cancellationToken);
                        foreach (var record in fullBoundary)
                            recordsById[record.Id] = record;
                    }
                }

                if (CountAccountedDueRecords(recordsById, overflowBoundaries, overflowDates) >= dueTotal)
                {
                    reachedRangeEnd = true;
                    break;
                }

                var nextCursor = boundary.AddTicks(1);
                if (nextCursor <= cursor)
                    break;
                cursor = nextCursor;
                if (cursor > rangeEnd)
                {
                    reachedRangeEnd = true;
                    break;
                }
            }

            if (!reachedRangeEnd && CountAccountedDueRecords(recordsById, overflowBoundaries, overflowDates) >= dueTotal)
                reachedRangeEnd = true;

            var unseenIds = recordsById.Keys.Where(id => !knownById.ContainsKey(id)).ToArray();
            var checkedCount = 0;
            foreach (var chunk in unseenIds.Chunk(StudyBatchLimit))
            {
                cancellationToken.ThrowIfCancellationRequested();
                checkedCount += chunk.Length;
                progress?.Report($"正在核对今日待复习词表（{checkedCount}/{unseenIds.Length}）…");
                var data = await SendAsync(HttpMethod.Post, "memo/study/get_today_items", new { voc_ids = chunk, limit = chunk.Length }, cancellationToken);
                foreach (var item in ParseToday(data, chunk.Length))
                    knownById[item.Id] = item;
            }

            var loadedPendingReviews = knownById.Values.Count(item => !item.IsNew && !item.IsFinished);
            if (reachedRangeEnd && overflowBoundaries.Count == 0)
                return (false, null);

            if (reachedRangeEnd && overflowBoundaries.Count > 0)
            {
                var allBoundariesPure = overflowBoundaries.All(boundary =>
                    boundary.SampledIds.Count >= StudyBatchLimit
                    && boundary.SampledIds.All(id =>
                        recordsById.TryGetValue(id, out var record)
                        && !record.IsWellFamiliar
                        && knownById.TryGetValue(id, out var item)
                        && !item.IsNew
                        && !item.IsFinished));

                if (allBoundariesPure)
                {
                    var confirmedOutsideOverflow = recordsById.Values.Count(record =>
                        (!record.NextStudyDate.HasValue || !overflowDates.Contains(record.NextStudyDate.Value))
                        && knownById.TryGetValue(record.Id, out var item)
                        && !item.IsNew
                        && !item.IsFinished);
                    var estimatedTotal = Math.Max(loadedPendingReviews, confirmedOutsideOverflow + overflowBoundaries.Sum(b => b.TotalCount));
                    if (loadedPendingReviews >= estimatedTotal)
                        return (false, null);
                    return (true, estimatedTotal);
                }
            }

            return (true, null);
        }
        catch (MaiMemoException ex) when (ex.StatusCode != HttpStatusCode.Unauthorized)
        {
            return (true, null);
        }
    }

    private static int CountAccountedDueRecords(
        Dictionary<string, DueRecordSummary> recordsById,
        List<OverflowBoundary> overflowBoundaries,
        HashSet<DateTimeOffset> overflowDates)
    {
        if (overflowBoundaries.Count == 0) return recordsById.Count;
        var outside = recordsById.Values.Count(record => !record.NextStudyDate.HasValue || !overflowDates.Contains(record.NextStudyDate.Value));
        return outside + overflowBoundaries.Sum(boundary => boundary.TotalCount);
    }

    private async Task<int> CountDueRecordsAsync(DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken)
    {
        var body = new
        {
            next_study_date = new
            {
                start = start.ToOffset(BeijingOffset).ToString("O", CultureInfo.InvariantCulture),
                end = end.ToOffset(BeijingOffset).ToString("O", CultureInfo.InvariantCulture)
            },
            as_count = true,
            limit = StudyBatchLimit
        };
        var data = await SendAsync(HttpMethod.Post, "memo/study/query_study_records", body, cancellationToken);
        if (!data.TryGetProperty("count", out var count) || count.ValueKind != JsonValueKind.Number || !count.TryGetInt32(out var value) || value < 0)
            throw new MaiMemoException("墨墨未返回有效的待复习数量");
        return value;
    }

    private async Task<IReadOnlyList<DueRecordSummary>> QueryDueRecordsPageAsync(DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken)
    {
        var body = new
        {
            next_study_date = new
            {
                start = start.ToOffset(BeijingOffset).ToString("O", CultureInfo.InvariantCulture),
                end = end.ToOffset(BeijingOffset).ToString("O", CultureInfo.InvariantCulture)
            },
            as_count = false,
            limit = StudyBatchLimit
        };
        var data = await SendAsync(HttpMethod.Post, "memo/study/query_study_records", body, cancellationToken);
        var output = new List<DueRecordSummary>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in ReadStudyArray(data, "records", StudyBatchLimit))
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var id = Text(item, "voc_id");
            if (!IsStudyId(id) || !ids.Add(id)) continue;
            var date = ParseBeijingTimestamp(Text(item, "next_study_date"));
            var familiar = item.TryGetProperty("tags", out var tags) && HasTag(tags, "WELL_FAMILIAR");
            output.Add(new DueRecordSummary(id, date, familiar));
        }
        return output;
    }

    private static bool HasTag(JsonElement tags, string expected) =>
        (tags.ValueKind == JsonValueKind.String && string.Equals(tags.GetString(), expected, StringComparison.Ordinal))
        || (tags.ValueKind == JsonValueKind.Array && tags.EnumerateArray().Any(tag => tag.ValueKind == JsonValueKind.String && string.Equals(tag.GetString(), expected, StringComparison.Ordinal)));

    private static DateTimeOffset ParseBeijingDayEnd(string day)
    {
        var date = DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new DateTimeOffset(date.Year, date.Month, date.Day, 23, 59, 59, 999, BeijingOffset);
    }

    private static DateTimeOffset? ParseBeijingTimestamp(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var hasExplicitZone = raw.EndsWith('Z') || raw.EndsWith('z')
            || (raw.Length > 10 && (raw.IndexOf('+', 10) >= 0 || raw.IndexOf('-', 10) >= 0));
        if (hasExplicitZone)
            return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed) ? parsed : null;
        return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)
            ? new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), BeijingOffset)
            : null;
    }

    public async Task<TodayStudyCandidates> GetTodayCandidatesAsync(string? notepadId, string? input, CancellationToken cancellationToken = default)
    {
        using var account = BeginAccountOperation();
        var day = TodayPlanDay();
        IReadOnlyList<string> spellings;
        if (!string.IsNullOrWhiteSpace(notepadId))
        {
            var pad = await GetNotepadAsync(notepadId, cancellationToken);
            spellings = pad.Words.SelectMany(word => word.Split([',', '，', ';', '；'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(word => word.Length <= 200 && !word.Any(char.IsControl)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        else
        {
            spellings = NotepadContent.ParseWords(input ?? "");
            if (spellings.Count > StudyBatchLimit) throw new ArgumentException("一次最多输入 1000 个单词");
        }

        var eligible = new List<Vocabulary>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in spellings.Chunk(StudyBatchLimit))
        {
            var data = await SendAsync(HttpMethod.Post, "memo/vocabulary/query", new { spellings = chunk }, cancellationToken);
            var exact = chunk.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var candidates = ReadStudyArray(data, "voc", chunk.Length).Select(item => new Vocabulary(Text(item, "id"), Text(item, "spelling")))
                .Where(item => IsStudyId(item.Id) && exact.Contains(item.Spelling) && seen.Add(item.Id)).ToArray();
            var available = await UnplannedIdsAsync(candidates.Select(item => item.Id).ToArray(), cancellationToken);
            eligible.AddRange(candidates.Where(item => available.Contains(item.Id)));
        }

        CheckStudyDay(day);
        return new(eligible, spellings.Count - eligible.Count);
    }

    public async Task<TodayStudyBatch> AddTodayBatchAsync(IReadOnlyList<string> selectedIds, string day, CancellationToken cancellationToken = default)
    {
        using var account = BeginAccountOperation();
        if (selectedIds.Count is < 1 or > StudyBatchLimit || selectedIds.Any(id => !IsStudyId(id)))
            throw new ArgumentException("请选择 1 到 1000 个有效单词");

        var ids = selectedIds.Distinct(StringComparer.Ordinal).ToArray();
        await _writeGate.WaitAsync(cancellationToken);
        try
        {
            CheckStudyDay(day);
            var available = await UnplannedIdsAsync(ids, cancellationToken);
            var words = ids.Where(available.Contains).Select(id => new { id }).ToArray();
            CheckStudyDay(day);
            if (words.Length == 0) return new(ids.Length, 0, 0);

            try
            {
                var data = await SendAsync(HttpMethod.Post, "memo/study/add_words", new { words, advance = true }, cancellationToken);
                var added = data.TryGetProperty("added_count", out var count) && count.ValueKind == JsonValueKind.Number
                    && count.TryGetInt32(out var value) && value >= 0 && value <= words.Length ? (int?)value : null;
                return new(ids.Length, words.Length, added);
            }
            catch (StudyAddUncertainException)
            {
                return new(ids.Length, words.Length, null);
            }
        }
        finally { _writeGate.Release(); }
    }

    private async Task<HashSet<string>> UnplannedIdsAsync(string[] ids, CancellationToken cancellationToken)
    {
        var remaining = ids.ToHashSet(StringComparer.Ordinal);
        if (remaining.Count == 0) return remaining;

        var today = await SendAsync(HttpMethod.Post, "memo/study/get_today_items", new { voc_ids = ids, limit = ids.Length }, cancellationToken);
        foreach (var item in ParseToday(today, ids.Length))
            if (!remaining.Remove(item.Id)) throw new MaiMemoException("墨墨返回的今日词表与所选单词不一致，请刷新后重试");

        if (remaining.Count == 0) return remaining;
        var unknown = remaining.ToArray();
        var history = await SendAsync(HttpMethod.Post, "memo/study/query_study_records", new { voc_ids = unknown, limit = unknown.Length }, cancellationToken);
        foreach (var item in ReadStudyArray(history, "records", unknown.Length))
            if (!remaining.Remove(Text(item, "voc_id"))) throw new MaiMemoException("墨墨返回的学习记录与所选单词不一致，请刷新后重试");

        return remaining;
    }

    private static JsonElement.ArrayEnumerator ReadStudyArray(JsonElement data, string field, int maximum)
    {
        if (!data.TryGetProperty(field, out var value) || value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > maximum)
            throw new MaiMemoException("墨墨返回的数据不完整，请稍后重试");
        return value.EnumerateArray();
    }

    private static bool IsStudyId(string? id) => id is { Length: > 0 and <= 200 } && !string.IsNullOrWhiteSpace(id) && !id.Any(char.IsControl);

    private static void CheckStudyDay(string day)
    {
        if (day != TodayPlanDay()) throw new MaiMemoException("日期已变更，请刷新今日学习后重试");
    }
}
