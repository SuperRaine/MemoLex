using System.IO;
using System.Text.Json;

namespace MemoLex.Core;

/// <summary>
/// A handbook quiz round in progress. <see cref="Selected"/> is the option picked for the current
/// question, or -1 while it is still unanswered.
/// </summary>
public sealed record RootAffixQuizProgress(
    string Scope,
    IReadOnlyList<RootAffixQuizQuestion> Questions,
    int Index,
    int Correct,
    int Selected);

/// <summary>Keeps the unfinished handbook quiz round so it continues where it was left.</summary>
public sealed class RootAffixQuizProgressStore(string path)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly object _gate = new();

    public string FilePath => path;
    public bool Exists => File.Exists(path);
    public long FileSizeBytes
    {
        get
        {
            try { return File.Exists(path) ? new FileInfo(path).Length : 0; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return 0; }
        }
    }

    public RootAffixQuizProgress? Load()
    {
        lock (_gate)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var progress = JsonSerializer.Deserialize<RootAffixQuizProgress>(File.ReadAllText(path), Json);
                if (progress?.Questions is not { Count: > 0 } questions) return null;
                // A finished or corrupt round starts over.
                if (progress.Index < 0 || progress.Index >= questions.Count) return null;
                return progress;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return null;
            }
        }
    }

    public void Save(RootAffixQuizProgress progress)
    {
        lock (_gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var temp = path + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(progress, Json));
                File.Move(temp, path, true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Progress is a convenience; a failed save only means the next visit starts a new round.
            }
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }
}
