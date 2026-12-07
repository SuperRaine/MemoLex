using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MemoLex.Core;

public sealed record StoredMnemonic(string Id,string NoteType,string Text,string? CloudId=null,string Origin="local",string? AccountKey=null);
public sealed record MorphemeFamilyMember(string Word,string Meaning);
public sealed record MorphemeQuickLookup(string Form,IReadOnlyList<string> Meanings,IReadOnlyList<MorphemeFamilyMember> Members);

public sealed class MnemonicStore(string? userPath=null,string? bundledPath=null)
{
    private readonly string _userPath=userPath??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MemoLex","mnemonics.user.json");
    private readonly string _bundledPath=bundledPath??Path.Combine(ApplicationPaths.RuntimeDirectory,"data","mnemonics.json");
    private Dictionary<string,StoredMnemonic[]> _bundled=new(StringComparer.OrdinalIgnoreCase),_saved=new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string,(string Word,string Meaning)[]>? _morphemeIndex;
    private readonly object _gate=new();
    private bool _loaded,_writeBlocked;
    public string? LoadWarning {get;private set;}
    public int BundledCount=>_bundled.Count;
    public (int NoteCount,int WordCount) SavedNoteStats(string? accountKey)
    {
        lock(_gate)
        {
            var words=0;var notes=0;
            foreach(var kv in _saved)
            {
                var relevant=kv.Value.Where(n=>n.Origin!="cloud"||(accountKey!=null&&n.AccountKey==accountKey)).ToArray();
                if(relevant.Length>0){words++;notes+=relevant.Length;}
            }
            return (notes,words);
        }
    }
    // Every count, drawer, quick reference and practice round reads the same rows.
    // Senses: a form with several handbook entries (in- 否定 / in- 向内) splits by entry;
    // any other form splits by the glosses its notes give (port: 搬运 / 携带 / 港口 / 份额),
    // see GlossSenses. A form whose glosses form one group shows the same total under
    // 「本词义」 and 「全部义项」.
    private IReadOnlyList<(string Word,string Meaning,string Sense)> FamilyRows(string form)
    {
        var key=MnemonicParts.NormalizeFormKey(form);
        if(key.Length<2)return [];
        Dictionary<string,(string Word,string Meaning)[]> index;
        lock(_gate){index=_morphemeIndex??=BuildMorphemeIndex(_bundled);}
        var entries=RootAffixGuide.EntriesForForm(key);
        var entryIds=entries.Select(entry=>entry.Id).ToHashSet(StringComparer.Ordinal);
        var keys=new List<string>{key};
        foreach(var entry in entries)
        {
            if(entry.Id is "pre-multi" or "root-tele")continue;
            foreach(var variant in entry.Variants)
            {
                var normalized=MnemonicParts.NormalizeFormKey(variant);
                if(normalized.Length>=2&&!keys.Contains(normalized,StringComparer.OrdinalIgnoreCase))keys.Add(normalized);
            }
        }
        var rows=new List<(string Word,string Meaning,string Sense)>();
        foreach(var variant in keys)
        {
            if(!index.TryGetValue(variant,out var list))continue;
            // en- and em- belong only to the en-/em- entries, so every gloss under either
            // spelling is part of the same family. im- also spells in- 否定, which only
            // contributes the rows that match one of this form's entries.
            var ownSpelling=variant==key||RootAffixGuide.EntriesForForm(variant).All(entry=>entryIds.Contains(entry.Id));
            foreach(var (word,meaning) in list)
            {
                var guide=entries.Count==0?null:RootAffixGuide.FindByForm(variant,meaning);
                if(!ownSpelling&&(guide==null||!entryIds.Contains(guide.Id)))continue;
                rows.Add((word,meaning,SenseKey(entries,guide,meaning)));
            }
        }
        if(entries.Count>1)return rows;
        var groups=SenseGroups(key,entries,rows);
        return rows.Select(row=>(row.Word,row.Meaning,"sense:"+groups.GetValueOrDefault(row.Meaning,row.Meaning))).ToArray();
    }

    // A single handbook entry that lists several senses (con-: 共同、一起；加强、完全) anchors the
    // grouping of the notes' glosses, see GlossSenses.Group.
    private static Dictionary<string,string> SenseGroups(string key,IReadOnlyList<RootAffixEntry> entries,IEnumerable<(string Word,string Meaning,string Sense)> rows)
    {
        var list=rows as IReadOnlyCollection<(string Word,string Meaning,string Sense)>??rows.ToArray();
        var glosses=list.Select(row=>row.Meaning).ToArray();
        if(entries.Count!=1)return GlossSenses.Group(glosses);
        // Senses that share a character (触碰；接触) are one sense written two ways.
        var anchors=new List<string>();
        foreach(var sense in (RootAffixGuide.QuickSenses(key).FirstOrDefault()?.Meaning??"").Split('；',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            var same=anchors.FindIndex(a=>GlossSenses.Similar(a,sense));
            if(same>=0)anchors[same]+="、"+sense;else anchors.Add(sense);
        }
        // Only senses the notes actually use (3 words or more) split the family; otherwise
        // the glosses group by themselves as before.
        while(anchors.Count>1)
        {
            var groups=GlossSenses.Group(glosses,anchors);
            var used=anchors.Where(a=>list.Where(row=>groups.GetValueOrDefault(row.Meaning)==a)
                .Select(row=>row.Word).Distinct(StringComparer.OrdinalIgnoreCase).Count()>=3).ToList();
            if(used.Count==anchors.Count)return groups;
            anchors=used;
        }
        return GlossSenses.Group(glosses);
    }

    private static string SenseKey(IReadOnlyList<RootAffixEntry> entries,RootAffixEntry? guide,string meaning) =>
        entries.Count<=1?"":guide!=null&&entries.Any(entry=>entry.Id==guide.Id)?guide.Id:"gloss:"+meaning;

    private static IReadOnlyList<(string Word,string Meaning)> UniqueWords(IEnumerable<(string Word,string Meaning,string Sense)> rows,string excludeWord="") =>
        rows.Where(row=>!row.Word.Equals(excludeWord,StringComparison.OrdinalIgnoreCase))
            .DistinctBy(row=>row.Word,StringComparer.OrdinalIgnoreCase)
            .OrderBy(row=>row.Word.Length).ThenBy(row=>row.Word,StringComparer.OrdinalIgnoreCase)
            .Select(row=>(row.Word,row.Meaning)).ToArray();

    private IReadOnlyList<(string Word,string Meaning)> FamilyEntries(string form,string meaning,string excludeWord="")
    {
        var rows=FamilyRows(form);
        if(rows.Count==0)return [];
        var key=MnemonicParts.NormalizeFormKey(form);
        var entries=RootAffixGuide.EntriesForForm(key);
        if(string.IsNullOrWhiteSpace(meaning))return UniqueWords(rows,excludeWord);
        string sense;
        if(entries.Count>1)sense=SenseKey(entries,RootAffixGuide.FindByForm(key,meaning),meaning);
        else
        {
            var groups=SenseGroups(key,entries,rows);
            // A handbook line (搬运、携带、港口) is matched to the sense of its first clause.
            // One that fits none of the notes' senses (-ese 某地的人、语言…) covers the whole family.
            if(GlossSenses.Match(meaning,groups) is not {} label)return UniqueWords(rows,excludeWord);
            sense="sense:"+label;
        }
        return UniqueWords(rows.Where(row=>row.Sense==sense),excludeWord);
    }

    /// <summary>Every word built with this form, as one flat list, plus its core meanings.</summary>
    public const string PartEntryPrefix="part:";

    /// <summary>
    /// A handbook card for a building block the handbook has no entry for (pioneer, ploy …),
    /// so every block can be opened in the handbook. It lists all of the block's meanings.
    /// </summary>
    public RootAffixEntry HandbookEntryFor(string form,string role,string contextMeaning)
    {
        var key=MnemonicParts.NormalizeFormKey(form);
        var meanings=QuickLookup(form,contextMeaning).Meanings;
        var category=key.EndsWith('-')?"prefix":key.StartsWith('-')?"suffix":"root";
        return new RootAffixEntry(PartEntryPrefix+key,category,"词族",form.Trim(),key,[key],
            string.IsNullOrWhiteSpace(role)?"词根":role,
            meanings.Count>0?string.Join("；",meanings):contextMeaning,
            $"手册暂无「{form.Trim()}」的专门讲解。点「词族」可查看用到它的全部单词。",
            false,[]);
    }

    /// <summary>
    /// The handbook entries for the building blocks of a word's own breakdown, in word order, with the
    /// breakdown as written (con-（加强）＋ sume（拿取）). Blocks the handbook has no entry for are left out
    /// of the entries but stay in the formula.
    /// </summary>
    public (string Formula,IReadOnlyList<RootAffixEntry> Entries)? HandbookEntriesForWord(string word)
    {
        var clean=(word??"").Trim();
        if(clean.Length<3||!clean.All(char.IsAsciiLetter))return null;
        foreach(var key in new[]{clean,clean.ToLowerInvariant()}.Distinct())
        {
            foreach(var note in Get(key))
            {
                var parts=MnemonicParts.Parse(key,note.NoteType,note.Text).FirstOrDefault()?.Parts;
                if(parts is not {Count:>0})continue;
                var entries=parts
                    .Select(part=>RootAffixGuide.FindById(part.GuideEntryId)??RootAffixGuide.FindByForm(part.Form,part.Meaning,part.Role))
                    .OfType<RootAffixEntry>()
                    .DistinctBy(entry=>entry.Id)
                    .ToArray();
                var formula=string.Join(" ＋ ",parts.Select(part=>string.IsNullOrWhiteSpace(part.Meaning)?part.Form:$"{part.Form}（{part.Meaning}）"));
                return (formula,entries);
            }
        }
        return null;
    }

    /// <summary>
    /// Builds the word-family index ahead of time, off the UI thread: otherwise the first handbook open
    /// or 词族 menu pays for it (about 0.2 s).
    /// </summary>
    public void WarmUpFamilies()
    {
        lock(_gate){_morphemeIndex??=BuildMorphemeIndex(_bundled);}
    }

    public MorphemeQuickLookup QuickLookup(string form,string contextMeaning,Func<string,string?>? lookupMeaning=null)
    {
        var key=MnemonicParts.NormalizeFormKey(form);
        var rows=FamilyRows(key);
        var entries=RootAffixGuide.EntriesForForm(key);
        var meanings=new List<string>();
        if(entries.Count>1)
        {
            meanings.AddRange(RootAffixGuide.QuickSenses(key).Select(sense=>sense.Meaning));
            // Notes whose gloss fits none of the handbook entries form their own sense.
            meanings.AddRange(rows.Where(row=>row.Sense.StartsWith("gloss:",StringComparison.Ordinal)).Select(row=>row.Meaning));
        }
        else
        {
            // One label per sense, the most used sense first.
            meanings.AddRange(rows.GroupBy(row=>row.Sense).OrderByDescending(group=>group.DistinctBy(row=>row.Word,StringComparer.OrdinalIgnoreCase).Count())
                .Select(group=>group.Key["sense:".Length..]));
            if(meanings.Count==0&&contextMeaning.Length>0)meanings.Add(contextMeaning);
        }
        var members=UniqueWords(rows).Select(row=>FamilyMember(row,lookupMeaning)).ToArray();
        return new(form.Trim(),meanings.Where(m=>m.Length>0).Distinct().ToArray(),members);
    }

    public int CountMorphemeFamily(string form,string meaning,string excludeWord="") =>
        FamilyEntries(form,meaning,excludeWord).Count;

    public IReadOnlyList<string> FindMorphemeExamples(string form,string meaning,string excludeWord,int maxCount=3) =>
        FamilyEntries(form,meaning,excludeWord).Take(maxCount).Select(item=>item.Word).ToArray();

    public IReadOnlyList<MorphemeFamilyMember> FindMorphemeFamily(string form,string meaning,string excludeWord,Func<string,string?>? lookupMeaning=null,int maxCount=int.MaxValue) =>
        FamilyEntries(form,meaning,excludeWord).Take(maxCount).Select(item=>FamilyMember(item,lookupMeaning)).ToArray();

    private static MorphemeFamilyMember FamilyMember((string Word,string Meaning) item,Func<string,string?>? lookupMeaning)
    {
        var gloss=CompactMeaning(lookupMeaning?.Invoke(item.Word));
        return new MorphemeFamilyMember(item.Word,gloss.Length>0?gloss:item.Meaning);
    }
    public IReadOnlyList<MorphemePracticeMember> FindMorphemePracticeMembers(
        string form,
        string meaning,
        string currentWord,
        Func<string,string?> lookupMeaning,
        IReadOnlySet<string>? priorityWords=null,
        int maxCount=60,
        Random? random=null,
        IReadOnlyCollection<string>? extraWords=null)
    {
        var key=MnemonicParts.NormalizeFormKey(form);
        if(key.Length<2||maxCount<2)return [];
        var keySet=RootAffixGuide.GetSearchKeys(form,meaning).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var family=FamilyEntries(form,meaning).ToList();
        // A handbook entry's own examples join the pool, so an entry whose notes break down few
        // words (-ese: journalese only) can still be practised.
        foreach(var word in extraWords??[])
            if(!string.IsNullOrWhiteSpace(word)&&!family.Any(row=>row.Word.Equals(word,StringComparison.OrdinalIgnoreCase)))
                family.Add((word.Trim(),meaning));
        if(family.Count<2)return [];

        // Draw a fresh sample of the whole family each round. Words the user has
        // met are mixed in at random positions instead of being pinned to the top.
        random??=Random.Shared;
        var pool=family.OrderBy(_=>random.Next()).ToList();
        var chosen=new List<MorphemePracticeMember>(Math.Min(maxCount,pool.Count));
        var usedPrompts=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var (candidateWord,morphemeMeaning) in pool)
        {
            if(chosen.Count>=maxCount)break;
            var rawMeaning=lookupMeaning(candidateWord);
            var gloss=CompactMeaning(rawMeaning);
            if(gloss.Length==0)continue;

            var breakdown=FindBreakdownForMorpheme(candidateWord,keySet,MnemonicParts.ExtractPrimaryPos(rawMeaning));
            IReadOnlyList<MorphemeSegment> segments;
            string explanation;
            if(breakdown!=null)
            {
                segments=breakdown.Parts.Select(p=>new MorphemeSegment(
                    p.Form,
                    p.Meaning,
                    keySet.Contains(MnemonicParts.NormalizeFormKey(p.Form)),
                    p.Role)).ToArray();
                explanation=breakdown.Explanation;
            }
            else
            {
                segments=BuildFallbackSegments(candidateWord,key,morphemeMeaning,MnemonicParts.ExtractPrimaryPos(rawMeaning));
                explanation=gloss;
            }

            var isUser=priorityWords?.Contains(candidateWord)==true||candidateWord.Equals(currentWord,StringComparison.OrdinalIgnoreCase);
            var prompt=MorphemeGroupPractice.BuildPromptMeaning(rawMeaning??gloss,explanation,candidateWord);
            // Two words with the same prompt could not be told apart in a question.
            if(prompt.Length<2||!usedPrompts.Add(prompt))continue;
            chosen.Add(new MorphemePracticeMember(candidateWord,gloss,prompt,explanation,segments,isUser));
        }
        return chosen;
    }
    private MnemonicBreakdown? FindBreakdownForMorpheme(string word,HashSet<string> normalizedKeys,string? primaryPos=null)
    {
        var notes=Get(word);
        foreach(var note in notes)
        {
            if(MnemonicTypes.Normalize(note.NoteType) is not ("词根词缀" or "派生" or "合成"))continue;
            foreach(var b in MnemonicParts.Parse(word,note.NoteType,note.Text,wordPrimaryPos:primaryPos))
            {
                if(b.Parts.Any(p=>normalizedKeys.Contains(MnemonicParts.NormalizeFormKey(p.Form))))
                    return b;
            }
        }
        return null;
    }
    private static IReadOnlyList<MorphemeSegment> BuildFallbackSegments(string word,string normalizedKey,string rootMeaning,string? primaryPos=null)
    {
        var core=normalizedKey.Trim('-');
        var idx=core.Length>0?word.IndexOf(core,StringComparison.OrdinalIgnoreCase):-1;
        var role=normalizedKey.EndsWith('-')?"前缀":normalizedKey.StartsWith('-')?"后缀":"词根";
        if(idx<0)return [new(word,rootMeaning,true,role)];
        var list=new List<MorphemeSegment>(3);
        if(idx>0)
        {
            var pre=word[..idx]+"-";
            list.Add(new(pre,"",false,MnemonicParts.ClassifyRole(pre,"",0,2,primaryPos)));
        }
        list.Add(new(word.Substring(idx,core.Length),rootMeaning,true,role));
        if(idx+core.Length<word.Length)
        {
            var suf="-"+word[(idx+core.Length)..];
            list.Add(new(suf,"",false,MnemonicParts.ClassifyRole(suf,"",list.Count,list.Count+1,primaryPos)));
        }
        return list;
    }
    private static string CompactMeaning(string? meaning)
    {
        if(string.IsNullOrWhiteSpace(meaning))return "";
        var firstLine=meaning.Replace("\r\n","\n").Replace('\r','\n').Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).FirstOrDefault()??"";
        return firstLine.Length<=48?firstLine:firstLine[..48]+"…";
    }
    private static HashSet<char> MeaningCharacters(string text)
    {
        var chars=new HashSet<char>();
        foreach(var ch in text)
        {
            if(ch is >= '\u4e00' and <= '\u9fff' && ch is not ('的' or '表' or '示' or '词' or '根' or '缀' or '尾' or '后' or '前' or '名' or '动' or '形' or '副' or '容' or '状' or '态' or '性' or '质' or '行' or '为' or '过' or '程' or '结' or '果' or '使' or '人' or '物' or '者' or '地' or '之' or '或' or '与' or '和' or '某'))
                chars.Add(ch);
        }
        return chars;
    }
    private static bool SharesMeaning(HashSet<char> targetChars,string candidateMeaning)
    {
        foreach(var ch in candidateMeaning)
            if(targetChars.Contains(ch))return true;
        return false;
    }
    private static Dictionary<string,(string Word,string Meaning)[]> BuildMorphemeIndex(Dictionary<string,StoredMnemonic[]> bundled)
    {
        var buckets=new Dictionary<string,List<(string Word,string Meaning)>>(StringComparer.OrdinalIgnoreCase);
        foreach(var (word,notes) in bundled)
        {
            if(string.IsNullOrWhiteSpace(word))continue;
            foreach(var note in notes)
            {
                if(MnemonicTypes.Normalize(note.NoteType) is not ("词根词缀" or "派生" or "合成"))continue;
                var breakdowns=MnemonicParts.Parse(word,note.NoteType,note.Text);
                foreach(var breakdown in breakdowns)
                {
                    foreach(var part in breakdown.Parts)
                    {
                        if(part.Meaning.Length==0)continue;
                        var key=MnemonicParts.NormalizeFormKey(part.Form);
                        if(key.Length<2)continue;
                        if(!buckets.TryGetValue(key,out var list))buckets[key]=list=[];
                        list.Add((word,part.Meaning));
                    }
                }
            }
        }
        return buckets.ToDictionary(
            pair=>pair.Key,
            pair=>pair.Value.OrderBy(item=>item.Word.Length).ThenBy(item=>item.Word,StringComparer.OrdinalIgnoreCase).ToArray(),
            StringComparer.OrdinalIgnoreCase);
    }
    public Task LoadAsync()=>Task.Run(()=>
    {
        lock(_gate)
        {
            if(_loaded)return;
            if(File.Exists(_bundledPath))_bundled=Read(_bundledPath,out _);
            var updatedTypes=false;
            try{if(File.Exists(_userPath))_saved=Read(_userPath,out updatedTypes);}
            catch(Exception error)when(error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
            {LoadWarning="本地个人助记文件读取失败，原文件已保留；暂时无法覆盖保存。";_writeBlocked=true;}
            if(!_writeBlocked)
            {
                if(updatedTypes)
                {
                    try{Write(_saved);}
                    catch(Exception error)when(error is IOException or UnauthorizedAccessException)
                    {LoadWarning="助记分类已更新，本地文件暂未保存。";}
                }
                MigrateGeneratedNotes();
            }
            _loaded=true;
        }
    });
    private sealed record RevisionManifest(int Schema,string BundleSha256,Dictionary<string,string[]> KnownGeneratedNotes);
    private void MigrateGeneratedNotes()
    {
        var path=Path.Combine(Path.GetDirectoryName(_bundledPath)!,"mnemonics.revisions.json");
        if(_saved.Count==0||!File.Exists(path))return;
        try
        {
            var manifest=JsonSerializer.Deserialize<RevisionManifest>(File.ReadAllText(path));
            if(manifest is not {Schema:1}||manifest.KnownGeneratedNotes is null)return;
            using(var stream=File.OpenRead(_bundledPath))
                if(!Convert.ToHexString(SHA256.HashData(stream)).Equals(manifest.BundleSha256,StringComparison.OrdinalIgnoreCase))return;
            var known=new Dictionary<string,string[]>(manifest.KnownGeneratedNotes,StringComparer.OrdinalIgnoreCase);
            var next=new Dictionary<string,StoredMnemonic[]>(_saved,StringComparer.OrdinalIgnoreCase);
            var changed=false;var contentChanged=false;
            foreach(var (word,entries) in _saved)
            {
                if(!known.TryGetValue(word,out var hashes)||!_bundled.TryGetValue(word,out var bundled)||bundled.Length==0)continue;
                static bool Generated(StoredMnemonic note)=>note.CloudId is null&&note.AccountKey is null&&note.Origin is "local" or "builtin";
                StoredMnemonic? Current(StoredMnemonic note)=>Generated(note)?bundled.FirstOrDefault(item=>item.Id==note.Id&&item.Text==note.Text):null;
                bool Replaceable(StoredMnemonic note)=>Generated(note)&&(Current(note)!=null||hashes.Contains(
                    Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(word.ToLowerInvariant()+"\0"+note.Id+"\0"+note.Text))),StringComparer.OrdinalIgnoreCase));
                var personalIds=entries.Where(note=>note.Origin!="cloud"&&!Replaceable(note)).Select(note=>note.Id).ToHashSet(StringComparer.Ordinal);
                var replacements=bundled.Where(note=>!personalIds.Contains(note.Id)).ToArray();
                // A bundle can retain an older note alongside a new one. Once both
                // are present, update their labels in place instead of appending
                // the newer note again at every launch. Preserve personal entries.
                if(replacements.All(item=>entries.Any(note=>Generated(note)&&note.Id==item.Id&&note.Text==item.Text)))
                {
                    var relabeled=entries.Select(note=>Current(note) is {} current?note with {NoteType=current.NoteType}:note).ToArray();
                    if(!entries.SequenceEqual(relabeled)){next[word]=relabeled;changed=true;}
                    continue;
                }
                var replaced=false;var updated=new List<StoredMnemonic>();
                foreach(var note in entries)
                {
                    if(Replaceable(note))
                    {if(!replaced)updated.AddRange(replacements);replaced=true;}
                    else updated.Add(note);
                }
                if(replaced&&!entries.SequenceEqual(updated))
                {
                    next[word]=updated.ToArray();changed=true;
                    if(!entries.Select(n=>n with {NoteType=""}).SequenceEqual(updated.Select(n=>n with {NoteType=""})))contentChanged=true;
                }
            }
            if(!changed)return;
            if(contentChanged)
            {
                var backup=_userPath+".before-bundled-update-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+"-"+Guid.NewGuid().ToString("N")+".bak";
                File.Copy(_userPath,backup,false);
            }
            Write(next);_saved=next;
        }
        catch(Exception error)when(error is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {LoadWarning="新版助记暂未替换本地旧内容，原助记已保留。";}
    }
    private static Dictionary<string,StoredMnemonic[]> Read(string path,out bool updatedTypes)
    {
        var entries=JsonSerializer.Deserialize<Dictionary<string,StoredMnemonic[]>>(File.ReadAllText(path))??[];
        var result=entries.Where(item=>!string.IsNullOrWhiteSpace(item.Key)&&item.Value!=null)
            .ToDictionary(item=>item.Key,item=>item.Value.Where(note=>note!=null&&!string.IsNullOrWhiteSpace(note.Text)).Select(NormalizeType).ToArray(),StringComparer.OrdinalIgnoreCase);
        updatedTypes=entries.Any(item=>item.Value?.Any(note=>note!=null&&note.NoteType!=MnemonicTypes.Normalize(note.NoteType))==true);
        return result;
    }
    private static StoredMnemonic NormalizeType(StoredMnemonic note)=>note with {NoteType=MnemonicTypes.Normalize(note.NoteType)};
    private void Write(Dictionary<string,StoredMnemonic[]> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_userPath))!);
        var temporary=_userPath+".tmp";
        File.WriteAllText(temporary,JsonSerializer.Serialize(entries));File.Move(temporary,_userPath,true);
    }
    public IReadOnlyList<StoredMnemonic> Get(string word)
    {
        lock(_gate)return (_saved.TryGetValue(word.Trim(),out var edited)?edited:_bundled.GetValueOrDefault(word.Trim())??[]).ToArray();
    }
    public IReadOnlyList<StoredMnemonic> Get(string word,string? accountKey)
    {
        lock(_gate)
        {
            if(_saved.TryGetValue(word.Trim(),out var saved))
            {
                var cloud=saved.Where(n=>n.Origin=="cloud"&&accountKey!=null&&n.AccountKey==accountKey).ToArray();
                if(cloud.Length>0)return cloud;
                var local=saved.Where(n=>n.Origin!="cloud").ToArray();if(local.Length>0)return local;
            }
            return (_bundled.GetValueOrDefault(word.Trim())??[]).ToArray();
        }
    }
    public void SaveCloud(string word,IEnumerable<StoredMnemonic> notes,string accountKey)
    {
        lock(_gate)
        {
            var existing=_saved.GetValueOrDefault(word.Trim())??[];
            Save(word,existing.Where(n=>n.Origin!="cloud"||n.AccountKey!=accountKey)
                .Concat(notes.Select(n=>n with {Origin="cloud",AccountKey=accountKey})));
        }
    }
    public void SaveEdit(string word,StoredMnemonic note,string? accountKey)
    {
        lock(_gate)
        {
            var existing=(_saved.GetValueOrDefault(word.Trim())??[]).ToList();
            existing.RemoveAll(n=>n.Id==note.Id&&(n.Origin!="cloud"||n.AccountKey==accountKey));
            existing.Add(note);Save(word,existing);
        }
    }
    public void Save(string word,IEnumerable<StoredMnemonic> notes)
    {
        word=word.Trim();if(word.Length is <1 or >100)throw new ArgumentException("请输入有效单词。");
        var records=notes.Select(NormalizeType).ToArray();if(records.Any(note=>string.IsNullOrWhiteSpace(note.Text)||note.Text.Length>20000))throw new ArgumentException("助记需为 1–20000 个字符。");
        lock(_gate)
        {
            if(!_loaded)throw new InvalidOperationException("请先读取本地助记，再保存修改。");
            if(_writeBlocked)throw new IOException(LoadWarning);
            if(_saved.TryGetValue(word,out var previous)&&previous.SequenceEqual(records))return;
            var next=new Dictionary<string,StoredMnemonic[]>(_saved,StringComparer.OrdinalIgnoreCase){[word]=records};
            Write(next);_saved=next;
        }
    }
}
