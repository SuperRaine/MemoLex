namespace MemoLex.Core;

public sealed record SearchHistoryStatEntry(
    string Word,
    int LookupCount,
    DateTimeOffset? LastSearched,
    string DisplayTime);

public sealed record DailyLearningPoint(
    string DateKey,
    string Label,
    bool IsToday,
    int Lookups,
    int MistakeReviews,
    int ConfusionTests,
    int SentenceActivity)
{
    public int Total => Lookups + MistakeReviews + ConfusionTests + SentenceActivity;
}

public sealed record StatBucketItem(
    string Key,
    string Label,
    int Count,
    string ColorHex);

public sealed record WeakWordSummary(
    string Word,
    string LevelKey,
    string LevelLabel,
    string CategoryLabel,
    int WrongCount,
    int RightCount);

public sealed record RepeatedWordSummary(
    string Word,
    int LookupCount,
    string DisplayTime);

public sealed record MistakeBookDashboardStats(
    int TotalPending,
    int ReviewedToday,
    int DueToday,
    int TotalRight,
    int TotalWrong,
    int? AccuracyPercent,
    StatBucketItem[] Categories,
    StatBucketItem[] Tiers,
    WeakWordSummary[] TopWeakWords);

public sealed record ConfusionDashboardStats(
    int TotalGroups,
    int MultiWordGroups,
    int TotalUniqueWords,
    int TestedToday,
    int DueToday,
    int MasteredGroups,
    int TotalRight,
    int TotalWrong,
    int? AccuracyPercent,
    StatBucketItem[] Tiers);

public sealed record SentenceDashboardStats(
    int TotalCount,
    int CloudCount,
    int LocalCount,
    int DistinctWords,
    int TotalReviews,
    int QuizCompleted,
    int QuizTotal,
    int QuizCorrect,
    int QuizWrong);

public sealed record SpellingPatternDashboardStats(
    int ActivePatterns,
    int TotalSlips,
    StatBucketItem[] Kinds);

public sealed record MnemonicDashboardStats(
    int SavedNoteCount,
    int SavedWordCount,
    int DictionaryMnemonicWords);

public sealed record PracticeModuleDashboardStats(
    int RootQuizCompleted,
    int RootQuizTotal,
    int RootQuizCorrect,
    int RootMistakeCount,
    int FlashcardMastered,
    int StubbornTotal);

public sealed record TodayProgressDashboardStats(
    int CompletedToday,
    int TotalQueueToday,
    int CompletionPercent);

public sealed record LearningStatsSnapshot(
    int ActiveStreakDays,
    int TodayTotalActions,
    int TodayLookups,
    int WeekLookups,
    long TotalLookups,
    int UniqueWordsLookedUp,
    int RepeatedWordsCount,
    DailyLearningPoint[] DailyActivity14,
    MistakeBookDashboardStats Mistakes,
    ConfusionDashboardStats Confusions,
    SentenceDashboardStats Sentences,
    SpellingPatternDashboardStats SpellingPatterns,
    MnemonicDashboardStats Mnemonics,
    PracticeModuleDashboardStats Modules,
    TodayProgressDashboardStats TodayProgress,
    RepeatedWordSummary[] TopRepeatedWords);

/// <summary>
/// Shared aggregator for the visual 「学习统计看板」 across Windows and macOS.
/// Pulls together lookup history, mistake book, look-alike groups, saved sentences &amp; context quiz,
/// spelling mistake patterns, custom mnemonics, root/affix quiz progress, and stubborn flashcard mastery.
/// </summary>
public static class LearningStats
{
    public static LearningStatsSnapshot Build(
        IReadOnlyList<SearchHistoryStatEntry> history,
        MistakeBookStore? mistakeBook,
        UserConfusionStore? myConfusions,
        ContextSentenceStore? contextSentences,
        ContextQuizProgressSnapshot? contextQuizProgress,
        SpellingMistakeStore? spellingMistakes,
        MnemonicStore? mnemonics,
        RootAffixQuizProgress? rootAffixProgress,
        string? accountKey,
        int flashcardMastered,
        int stubbornTotal,
        DateTimeOffset? now = null)
    {
        var current = (now ?? DateTimeOffset.Now).ToLocalTime();
        var today = current.Date;

        // 1. Lookup history
        var safeHistory = history ?? [];
        var totalLookups = safeHistory.Sum(h => (long)Math.Max(0, h.LookupCount));
        var uniqueLookups = safeHistory.Count;
        var repeatedCount = safeHistory.Count(h => h.LookupCount >= 3);
        var todayLookups = safeHistory.Count(h => h.LastSearched?.ToLocalTime().Date == today);
        var weekStart = today.AddDays(-6);
        var weekLookups = safeHistory.Count(h => h.LastSearched is { } dt && dt.ToLocalTime().Date >= weekStart && dt.ToLocalTime().Date <= today);
        var topRepeated = safeHistory
            .Where(h => h.LookupCount >= 2)
            .OrderByDescending(h => h.LookupCount)
            .ThenByDescending(h => h.LastSearched)
            .Take(8)
            .Select(h => new RepeatedWordSummary(h.Word, h.LookupCount, h.DisplayTime))
            .ToArray();

        // 2. Mistake book
        var allMistakes = mistakeBook?.List() ?? [];
        var mistakeReviewedToday = allMistakes.Count(i => i.IsReviewedToday(current));
        var mistakeDueToday = Math.Max(0, allMistakes.Count - mistakeReviewedToday);
        var mistakeRight = allMistakes.Sum(i => Math.Max(0, i.RightCount));
        var mistakeWrong = allMistakes.Sum(i => Math.Max(0, i.WrongCount));
        var mistakeTotalAttempts = mistakeRight + mistakeWrong;
        int? mistakeAcc = mistakeTotalAttempts > 0 ? (int)Math.Round(100.0 * mistakeRight / mistakeTotalAttempts) : null;

        static string NormalizeMistakeCat(string? cat) => cat switch
        {
            MistakeBookStore.CategorySentence => MistakeBookStore.CategorySentence,
            MistakeBookStore.CategoryMorpheme => MistakeBookStore.CategoryMorpheme,
            MistakeBookStore.CategoryGroup => MistakeBookStore.CategoryGroup,
            _ => MistakeBookStore.CategorySpelling
        };

        static string MistakeCatLabel(string cat) => cat switch
        {
            MistakeBookStore.CategorySentence => "例句自测",
            MistakeBookStore.CategoryMorpheme => "词根词缀",
            MistakeBookStore.CategoryGroup => "词族练习",
            _ => "拼写错题"
        };

        var mistakeCategories = new[]
        {
            new StatBucketItem(MistakeBookStore.CategorySpelling, "拼写错题", allMistakes.Count(i => NormalizeMistakeCat(i.Category) == MistakeBookStore.CategorySpelling), "#0EA5E9"),
            new StatBucketItem(MistakeBookStore.CategorySentence, "例句自测", allMistakes.Count(i => NormalizeMistakeCat(i.Category) == MistakeBookStore.CategorySentence), "#10B981"),
            new StatBucketItem(MistakeBookStore.CategoryMorpheme, "词根词缀", allMistakes.Count(i => NormalizeMistakeCat(i.Category) == MistakeBookStore.CategoryMorpheme), "#8B5CF6"),
            new StatBucketItem(MistakeBookStore.CategoryGroup, "词族练习", allMistakes.Count(i => NormalizeMistakeCat(i.Category) == MistakeBookStore.CategoryGroup), "#F59E0B")
        };

        var mistakeTiers = new[]
        {
            new StatBucketItem("critical", "极易错", allMistakes.Count(i => MistakeBookStore.LevelKey(i.Weight) == "critical"), "#DB2777"),
            new StatBucketItem("veryhigh", "高频易错", allMistakes.Count(i => MistakeBookStore.LevelKey(i.Weight) == "veryhigh"), "#EA580C"),
            new StatBucketItem("high", "重点易错", allMistakes.Count(i => MistakeBookStore.LevelKey(i.Weight) == "high"), "#E11D48"),
            new StatBucketItem("medium", "待巩固", allMistakes.Count(i => MistakeBookStore.LevelKey(i.Weight) == "medium"), "#D97706"),
            new StatBucketItem("low", "快掌握", allMistakes.Count(i => MistakeBookStore.LevelKey(i.Weight) == "low"), "#0284C7")
        };

        var topWeakWords = allMistakes
            .OrderByDescending(i => i.Weight)
            .ThenByDescending(i => i.WrongCount)
            .ThenByDescending(i => i.UpdatedAt)
            .Take(6)
            .Select(i => new WeakWordSummary(
                i.Word,
                MistakeBookStore.LevelKey(i.Weight),
                MistakeBookStore.LevelLabel(i.Weight),
                MistakeCatLabel(NormalizeMistakeCat(i.Category)),
                i.WrongCount,
                i.RightCount))
            .ToArray();

        var mistakeStats = new MistakeBookDashboardStats(
            allMistakes.Count, mistakeReviewedToday, mistakeDueToday, mistakeRight, mistakeWrong, mistakeAcc,
            mistakeCategories, mistakeTiers, topWeakWords);

        // 3. My Confusions
        var allConfusions = myConfusions?.All ?? [];
        var confMulti = allConfusions.Count(p => p.IsMultiWord);
        var confUniqueWords = allConfusions
            .SelectMany(p => p.MemberWords)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        var confTestedToday = allConfusions.Count(p => p.IsTestedToday(current));
        var confDueToday = Math.Max(0, allConfusions.Count - confTestedToday);
        var confMastered = allConfusions.Count(p => p.IsMastered);
        var confRight = allConfusions.Sum(p => Math.Max(0, p.RightCount));
        var confWrong = allConfusions.Sum(p => Math.Max(0, p.WrongCount));
        var confAttempts = confRight + confWrong;
        int? confAcc = confAttempts > 0 ? (int)Math.Round(100.0 * confRight / confAttempts) : null;

        var confTiers = new[]
        {
            new StatBucketItem("critical", "极易错", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "critical"), "#DB2777"),
            new StatBucketItem("veryhigh", "高频易错", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "veryhigh"), "#EA580C"),
            new StatBucketItem("high", "重点易错", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "high"), "#E11D48"),
            new StatBucketItem("medium", "待巩固", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "medium"), "#D97706"),
            new StatBucketItem("low", "快掌握", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "low"), "#0284C7"),
            new StatBucketItem("untested", "未抽测", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "untested"), "#94A3B8"),
            new StatBucketItem("mastered", "已掌握", allConfusions.Count(p => UserConfusionStore.LevelKey(p) == "mastered"), "#10B981")
        };

        var confusionStats = new ConfusionDashboardStats(
            allConfusions.Count, confMulti, confUniqueWords, confTestedToday, confDueToday, confMastered,
            confRight, confWrong, confAcc, confTiers);

        // 4. Context sentences & context quiz
        var sentences = contextSentences?.List(null, accountKey) ?? [];
        var cloudSentences = sentences.Count(s => s.IsCloud);
        var localSentences = Math.Max(0, sentences.Count - cloudSentences);
        var sentenceWords = sentences.Select(s => s.Word).Where(w => !string.IsNullOrWhiteSpace(w)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var sentenceReviews = sentences.Sum(s => Math.Max(0, s.ReviewCount));
        var cqTotal = contextQuizProgress?.Questions.Length ?? 0;
        var cqCompleted = contextQuizProgress == null ? 0 : Math.Clamp(contextQuizProgress.CurrentIndex, 0, cqTotal);
        var cqCorrect = contextQuizProgress?.CorrectCount ?? 0;
        var cqWrong = contextQuizProgress?.WrongCount ?? 0;

        var sentenceStats = new SentenceDashboardStats(
            sentences.Count, cloudSentences, localSentences, sentenceWords, sentenceReviews,
            cqCompleted, cqTotal, cqCorrect, cqWrong);

        // 5. Spelling mistake patterns
        var activeSpelling = spellingMistakes?.ListActive() ?? [];
        var totalSlips = activeSpelling.Sum(s => Math.Max(0, s.MistakeCount));
        static string SpellingKindLabel(string kind) => kind switch
        {
            "Transposition" => "字母颠倒",
            "DoubleLetter" => "双写易错",
            "VowelConfusion" => "元音混淆",
            "MissingLetter" => "漏写字母",
            "ExtraLetter" => "多写字母",
            "Substitution" => "字母替换",
            _ => "其他拼写"
        };
        static string SpellingKindColor(string kind) => kind switch
        {
            "Transposition" => "#F43F5E",
            "DoubleLetter" => "#F59E0B",
            "VowelConfusion" => "#8B5CF6",
            "MissingLetter" => "#0EA5E9",
            "ExtraLetter" => "#14B8A6",
            _ => "#64748B"
        };
        var spellingKinds = activeSpelling
            .GroupBy(s => string.IsNullOrWhiteSpace(s.Kind) ? "Other" : s.Kind, StringComparer.OrdinalIgnoreCase)
            .Select(g => new StatBucketItem(g.Key, SpellingKindLabel(g.Key), g.Count(), SpellingKindColor(g.Key)))
            .OrderByDescending(b => b.Count)
            .Take(5)
            .ToArray();
        var spellingStats = new SpellingPatternDashboardStats(activeSpelling.Count, totalSlips, spellingKinds);

        // 6. Mnemonics
        var (savedNotes, savedNoteWords) = mnemonics?.SavedNoteStats(accountKey) ?? (0, 0);
        var mnemonicStats = new MnemonicDashboardStats(savedNotes, savedNoteWords, mnemonics?.BundledCount ?? 0);

        // 7. Root/affix quiz & stubborn flashcards
        var rootTotal = rootAffixProgress?.Questions.Count ?? 0;
        var rootCompleted = rootAffixProgress == null ? 0 : Math.Clamp(rootAffixProgress.Index, 0, rootTotal);
        var rootCorrect = rootAffixProgress?.Correct ?? 0;
        var rootMistakes = allMistakes.Count(i => NormalizeMistakeCat(i.Category) == MistakeBookStore.CategoryMorpheme);
        var moduleStats = new PracticeModuleDashboardStats(
            rootCompleted, rootTotal, rootCorrect, rootMistakes,
            Math.Max(0, flashcardMastered), Math.Max(0, stubbornTotal));

        // 8. 14-day multi-source activity trend + streak
        var days14 = Enumerable.Range(0, 14).Select(i => today.AddDays(-13 + i)).ToArray();
        var dailyPoints = new DailyLearningPoint[14];
        for (var i = 0; i < 14; i++)
        {
            var day = days14[i];
            var lookups = safeHistory.Count(h => h.LastSearched?.ToLocalTime().Date == day);
            var mRev = allMistakes.Count(m =>
                m.LastReviewedAt?.ToLocalTime().Date == day
                || (m.LastReviewedAt == null && m.UpdatedAt != default && m.UpdatedAt.ToLocalTime().Date == day));
            var cTest = allConfusions.Count(p =>
                p.LastTested?.ToLocalTime().Date == day
                || (p.LastTested == null && p.Added.ToLocalTime().Date == day));
            var sAct = sentences.Count(s =>
                s.LastReviewedAt?.ToLocalTime().Date == day
                || (s.SavedAt != default && s.SavedAt.ToLocalTime().Date == day));
            dailyPoints[i] = new DailyLearningPoint(
                day.ToString("yyyy-MM-dd"),
                i == 13 ? "今天" : day.ToString("MM/dd"),
                i == 13,
                lookups, mRev, cTest, sAct);
        }

        // Compute consecutive active days ending today (or yesterday if nothing recorded yet today)
        var activeDates = new HashSet<DateTime>();
        foreach (var h in safeHistory) if (h.LastSearched is { } dt) activeDates.Add(dt.ToLocalTime().Date);
        foreach (var m in allMistakes)
        {
            if (m.LastReviewedAt is { } r) activeDates.Add(r.ToLocalTime().Date);
            if (m.UpdatedAt != default) activeDates.Add(m.UpdatedAt.ToLocalTime().Date);
        }
        foreach (var p in allConfusions)
        {
            if (p.LastTested is { } t) activeDates.Add(t.ToLocalTime().Date);
            activeDates.Add(p.Added.ToLocalTime().Date);
        }
        foreach (var s in sentences)
        {
            if (s.SavedAt != default) activeDates.Add(s.SavedAt.ToLocalTime().Date);
            if (s.LastReviewedAt is { } r) activeDates.Add(r.ToLocalTime().Date);
        }
        foreach (var sp in activeSpelling)
            if (sp.UpdatedAt != default) activeDates.Add(sp.UpdatedAt.ToLocalTime().Date);

        var streak = 0;
        var cursor = activeDates.Contains(today) ? today : today.AddDays(-1);
        while (activeDates.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        var todayActions = dailyPoints[^1].Total;
        var todayCompleted = mistakeReviewedToday + confTestedToday;
        var todayQueue = allMistakes.Count + allConfusions.Count;
        var todayPct = todayQueue > 0 ? (int)Math.Round(100.0 * todayCompleted / todayQueue) : (todayActions > 0 ? 100 : 0);
        var todayProgress = new TodayProgressDashboardStats(todayCompleted, todayQueue, Math.Clamp(todayPct, 0, 100));

        return new LearningStatsSnapshot(
            streak,
            todayActions,
            todayLookups,
            weekLookups,
            totalLookups,
            uniqueLookups,
            repeatedCount,
            dailyPoints,
            mistakeStats,
            confusionStats,
            sentenceStats,
            spellingStats,
            mnemonicStats,
            moduleStats,
            todayProgress,
            topRepeated);
    }
}
