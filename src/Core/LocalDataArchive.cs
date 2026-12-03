using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace MemoLex.Core;

/// <summary>A learning-data file the archive carries, where it lives on this computer and how its store re-reads it.</summary>
public sealed record LocalDataPart(string FileName, string Path, Action Reload)
{
    public string Label => LocalDataArchive.Label(FileName);
}

public sealed record LocalDataImportResult(IReadOnlyList<string> Imported, DateTimeOffset? ExportedAt);

/// <summary>An import that was refused; the message is for the user and nothing was written.</summary>
public sealed class LocalDataImportException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Exports the local learning data (错题本, 我的形近词, 拼写易错, 词根词缀小测进度, 本机例句) as one zip and
/// imports it again, on either app: the stores are the same core classes, so the files are the same.
/// Import replaces only the files the backup carries, keeps the replaced file as *.before-import and
/// checks every file before writing any.
/// </summary>
public static class LocalDataArchive
{
    public const int Format = 1;
    private const string ManifestName = "manifest.json";
    private const long MaxPartBytes = 64L * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>The files in an archive, in this order, with how the interface names them.</summary>
    public static readonly IReadOnlyList<(string FileName, string Label)> Files =
    [
        ("mistake-book.json", "错题本"),
        ("confusion-pairs.json", "我的形近词"),
        ("spelling-mistakes.json", "拼写易错记录"),
        ("root-affix-quiz.json", "词根词缀小测进度"),
        ("context-sentences.json", "本机例句")
    ];

    public static string Label(string fileName) =>
        Files.FirstOrDefault(f => f.FileName == fileName).Label ?? fileName;

    private sealed record Manifest(string App, int Format, DateTimeOffset ExportedAt, string[] Files);

    /// <summary>The zip, or null when none of the files exists yet. <paramref name="exported"/> names what it holds.</summary>
    public static byte[]? Export(IEnumerable<LocalDataPart> parts, out IReadOnlyList<string> exported)
    {
        var present = new List<(LocalDataPart Part, byte[] Bytes)>();
        foreach (var part in Order(parts))
        {
            if (!File.Exists(part.Path)) continue;
            using var stream = new FileStream(part.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            if (copy.Length > 0) present.Add((part, copy.ToArray()));
        }
        exported = present.Select(p => p.Part.Label).ToArray();
        if (present.Count == 0) return null;

        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            var manifest = new Manifest("MemoLex", Format, DateTimeOffset.Now, present.Select(p => p.Part.FileName).ToArray());
            Write(zip, ManifestName, JsonSerializer.SerializeToUtf8Bytes(manifest, Json));
            foreach (var (part, bytes) in present) Write(zip, part.FileName, bytes);
        }
        return output.ToArray();
    }

    /// <summary>
    /// Replaces the local files the backup carries and has their stores read them again.
    /// Throws <see cref="LocalDataImportException"/> with a message for the user when the file is not a backup
    /// or one of its files is damaged; nothing is written then.
    /// </summary>
    public static LocalDataImportResult Import(byte[] archive, IEnumerable<LocalDataPart> parts)
    {
        var incoming = new List<(LocalDataPart Part, byte[] Bytes)>();
        DateTimeOffset? exportedAt;
        try
        {
            using var zip = new ZipArchive(new MemoryStream(archive), ZipArchiveMode.Read);
            var manifest = Read(zip, ManifestName) is { } manifestBytes
                ? JsonSerializer.Deserialize<Manifest>(manifestBytes, Json)
                : null;
            if (manifest is not { App: "MemoLex" } || manifest.Format > Format)
                throw new LocalDataImportException(LocalDataText.ImportNotBackup);
            exportedAt = manifest.ExportedAt;
            foreach (var part in Order(parts))
            {
                if (Read(zip, part.FileName) is not { } bytes) continue;
                try { using var _ = JsonDocument.Parse(bytes); }
                catch (JsonException) { throw new LocalDataImportException(LocalDataText.ImportDamaged(part.Label)); }
                incoming.Add((part, bytes));
            }
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or NotSupportedException or IOException)
        {
            // Not a zip, or a zip without a readable manifest.
            throw new LocalDataImportException(LocalDataText.ImportNotBackup, error);
        }
        if (incoming.Count == 0) throw new LocalDataImportException(LocalDataText.ImportNothing);

        foreach (var (part, bytes) in incoming)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(part.Path))!);
            if (File.Exists(part.Path)) File.Copy(part.Path, part.Path + ".before-import", overwrite: true);
            var temp = part.Path + ".import";
            File.WriteAllBytes(temp, bytes);
            File.Move(temp, part.Path, overwrite: true);
            part.Reload();
        }
        return new LocalDataImportResult(incoming.Select(i => i.Part.Label).ToArray(), exportedAt);
    }

    private static IEnumerable<LocalDataPart> Order(IEnumerable<LocalDataPart> parts)
    {
        var list = parts.ToList();
        foreach (var (fileName, _) in Files)
            if (list.FirstOrDefault(p => p.FileName == fileName) is { } part) yield return part;
    }

    private static void Write(ZipArchive zip, string name, byte[] bytes)
    {
        using var entry = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
        entry.Write(bytes);
    }

    private static byte[]? Read(ZipArchive zip, string name)
    {
        var entry = zip.GetEntry(name);
        if (entry == null) return null;
        if (entry.Length > MaxPartBytes) throw new LocalDataImportException(LocalDataText.ImportDamaged(Label(name)));
        using var stream = entry.Open();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
