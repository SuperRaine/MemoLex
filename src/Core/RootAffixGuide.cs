namespace MemoLex.Core;

public sealed record RootAffixExample(string Word, string Formula, string Meaning);
public sealed record RootAffixSense(string EntryId, string Meaning);

public sealed record RootAffixLesson(
    string Id,
    string StepTag,
    string Title,
    string Summary,
    IReadOnlyList<string> Points,
    IReadOnlyList<RootAffixExample> Demos);

public sealed record RootAffixEntry(
    string Id,
    string Category,
    string Group,
    string Form,
    string PrimaryKey,
    IReadOnlyList<string> Variants,
    string Role,
    string Meaning,
    string BeginnerTip,
    bool IsStarter,
    IReadOnlyList<RootAffixExample> Examples);

public sealed record RootAffixQuizQuestion(
    string Prompt,
    string BadgeForm,
    string BadgeRole,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation,
    IReadOnlyList<string> RelatedWords,
    string EntryId = "");

public sealed record RootAffixGuideItemView(
    RootAffixEntry Entry,
    int FamilyCount,
    IReadOnlyList<MorphemeFamilyMember> FamilyPreview,
    bool CanPractice);

public static class RootAffixGuide
{
    public static IReadOnlyList<RootAffixLesson> Lessons { get; } =
    [
        new(
            "what-is",
            "第 1 步 · 认识概念",
            "词根词缀是什么？就像汉字的「偏旁 + 字干」",
            "汉字看到「氵」知道和水有关、看到「木」知道和树有关；英语长单词也不是死背字母，而是由「前缀 + 词根 + 后缀」三块积木拼出来的。",
            [
                "前缀（Prefix）站在单词最前面：主要改变方向、时间或正反意思，通常不改变词性。比如 un-（不）＋ happy（开心的）→ unhappy（不开心的）。",
                "词根（Root）是单词的灵魂：决定最核心的含义。记住一个词根 port（搬运），就能串起 import（进口）、export（出口）、transport（运输）、portable（便携的）。",
                "后缀（Suffix）站在单词最后面：主要决定词性（名词、动词、形容词还是副词）。比如 -tion 多是名词，-able 多是形容词，-ly 多是副词。"
            ],
            [
                new("uncomfortable", "un-（不）＋ comfort（舒适）＋ -able（……的）", "不舒服的"),
                new("export", "ex-（向外）＋ port（搬运）", "出口；输出"),
                new("review", "re-（再、回头）＋ view（看）", "复习；回顾")
            ]),
        new(
            "pos-radar",
            "第 2 步 · 一眼看词性",
            "前缀看方向，后缀定词性：阅读遇生词先扫尾",
            "即使还不认识中间的词根，只要认出常见前缀和后缀，也能在阅读和做题时立刻判断这个词是肯定还是否定、该填名词还是形容词。",
            [
                "看到名词后缀 -tion / -sion / -ment / -ness / -ity / -ance / -er / -or / -ist：八成是名词（行为、状态或人）。",
                "看到形容词后缀 -able / -ful / -less / -ous / -ive / -al / -ic：多译为「……的」，用来修饰名词。",
                "看到动词后缀 -ize / -ify / -ate / -en，或动词前缀 en- / em-：多译为「使……、……化」。",
                "看到副词后缀 -ly（接在形容词后）：多译为「……地」，用来修饰动词或形容词（注意 friendly、lovely 接在名词后是形容词）。"
            ],
            [
                new("careless", "care（小心）＋ -less（无……的）", "adj. 粗心的"),
                new("modernize", "modern（现代的）＋ -ize（使……化）", "v. 使现代化"),
                new("happiness", "happ(y→i)（快乐）＋ -ness（名词后缀）", "n. 幸福；快乐")
            ]),
        new(
            "spelling-rules",
            "第 3 步 · 4 条常见变形",
            "为什么前缀和词根偶尔会「变脸」？记住 4 条顺口规律",
            "很多初学者卡在「明明都是表示不，为什么 sometimes 是 in-，sometimes 是 im- / il- / ir-」。其实几乎都是为了读起来顺口。",
            [
                "① 前缀同化（为了好读）：in- 在 b/p/m 前变 im-（impossible），在 l 前变 il-（illegal），在 r 前变 ir-（irregular）；ad- 常变成后接字母的双写（accept / attract / arrive）；con- 常变 com- / col- / cor- / co-。",
                "② 词尾去 e / y 变 i：加元音开头的后缀时，词尾不发音的 e 常省略（create → creation，use → usable）；辅音＋y 结尾常把 y 变 i（happy → happiness）。",
                "③ 词根元音微调：同一个词根在不同词里元音可能微变，比如 cap / cept / ceiv 都表示「拿、取」（capture / accept / receive），fac / fect / fic 都表示「做」（factory / affect / efficient）。",
                "④ 避开「假拆词」：不要强行把每个短词都硬拆（如 carpet 不是 car＋pet）。软件里只有真正同源的词根词缀才提供拆解，不适合拆的词会用联想/谐音帮你记。"
            ],
            [
                new("impossible", "im-（in- 在 p 前变体：不）＋ possible（可能的）", "不可能的"),
                new("accept", "ac-（ad- 在 c 前变体：向）＋ cept（拿取）", "接受"),
                new("creation", "creat(e)（创造，去 e）＋ -ion（名词后缀）", "创造；作品")
            ]),
        new(
            "study-path",
            "第 4 步 · 三步上手",
            "零基础怎么用墨墨搜词练词根词缀最省力？",
            "不需要一口气死背几百个生僻词根。按下面三步顺手积累，查 50 个词就能明显感觉「词越背越熟」。",
            [
                "第 1 步（先认 30 个入门积木）：切换到上方「入门词缀」筛「零基础必学」，先混个眼熟，再用「入门小测」2 分钟刷一遍。",
                "第 2 步（查词时点积木）：主界面查词看到「词根拆解」彩色积木后，点任意一块可看该词根/词缀的入门提示、常见变体和同根词。",
                "第 3 步（整组串记不混）：点「同根词家族」把同源词放一起看，点「练这组」做 1 分钟同根辨析小测，把 export / import / transport 一次分清。"
            ],
            [
                new("transport", "trans-（跨越）＋ port（搬运）", "运输；运送"),
                new("inspect", "in-（向内）＋ spect（看）", "检查；视察"),
                new("predict", "pre-（预先）＋ dict（说）", "预测；预言")
            ])
    ];

    public static IReadOnlyList<RootAffixEntry> Entries { get; } =
    [
        // ==================== 前缀：否定与反向 ====================
        new("pre-un", "prefix", "否定与反向", "un-", "un-", ["un-"], "否定前缀",
            "不、非；做相反动作",
            "最常用的否定前缀，接在形容词前表「不……」，接在动词前表「解开、取消」（如 unlock 开锁）。",
            true,
            [
                new("unhappy", "un-（不）＋ happy（开心的）", "不开心的"),
                new("unable", "un-（不）＋ able（能够的）", "不能的"),
                new("unlock", "un-（解开）＋ lock（锁）", "开锁；解锁")
            ]),
        new("pre-in-neg", "prefix", "否定与反向", "in- / im- / il- / ir-", "in-", ["in-", "im-", "il-", "ir-"], "否定前缀",
            "不、无、非",
            "为了发音顺口会随后面首字母变身：b/p/m 前变 im-，l 前变 il-，r 前变 ir-；其余多用 in-。",
            true,
            [
                new("incorrect", "in-（不）＋ correct（正确的）", "不正确的"),
                new("impossible", "im-（不）＋ possible（可能的）", "不可能的"),
                new("illegal", "il-（不）＋ legal（合法的）", "非法的"),
                new("irregular", "ir-（不）＋ regular（规律的）", "不规则的")
            ]),
        new("pre-dis", "prefix", "否定与反向", "dis-", "dis-", ["dis-", "di-", "dif-"], "否定前缀",
            "不、相反；分开、去除",
            "既可表示「相反/否定」（agree → disagree），也常表示「分散、拿走」（appear → disappear 消失）。",
            true,
            [
                new("disagree", "dis-（不）＋ agree（同意）", "不同意"),
                new("disappear", "dis-（相反）＋ appear（出现）", "消失"),
                new("discover", "dis-（揭开）＋ cover（盖子）", "发现")
            ]),
        new("pre-mis", "prefix", "否定与反向", "mis-", "mis-", ["mis-"], "否定前缀",
            "错、误、坏",
            "一眼就能认出的「搞错了」前缀，直接接在熟悉动词前：理解错、听错、放错地方。",
            true,
            [
                new("mistake", "mis-（错）＋ take（拿、理解）", "错误；误解"),
                new("misunderstand", "mis-（错）＋ understand（理解）", "误解"),
                new("mislead", "mis-（错）＋ lead（引导）", "误导")
            ]),
        new("pre-non", "prefix", "否定与反向", "non-", "non-", ["non-"], "否定前缀",
            "非、无、不",
            "比 un-/in- 更中性客观，只表示「不属于这一类」，不带贬义（如 nonstop 直达的、nonfiction 非虚构）。",
            true,
            [
                new("nonstop", "non-（无）＋ stop（停顿）", "直达的；不停的"),
                new("nonsense", "non-（无）＋ sense（意义）", "胡说；废话"),
                new("nonprofit", "non-（非）＋ profit（盈利）", "非营利的")
            ]),
        new("pre-de", "prefix", "否定与反向", "de-", "de-", ["de-"], "否定前缀",
            "向下、减少、去掉、反向",
            "常带「往下降」或「把……去掉」的画面：decrease 下降、decode 解码、deforest 砍伐森林。",
            true,
            [
                new("decrease", "de-（向下）＋ crease（增长）", "减少；降低"),
                new("decode", "de-（去掉/解开）＋ code（密码）", "解码"),
                new("defrost", "de-（去除）＋ frost（霜）", "除霜；解冻")
            ]),
        new("pre-anti", "prefix", "否定与反向", "anti-", "anti-", ["anti-", "ant-"], "否定前缀",
            "反对、对抗、防……",
            "像中文里的「抗/反/防」：antivirus 杀毒（抗病毒）、antiwar 反战。",
            false,
            [
                new("antivirus", "anti-（对抗）＋ virus（病毒）", "防病毒的"),
                new("antibiotic", "anti-（抗）＋ bio（生命/细菌）＋ -tic", "抗生素"),
                new("antisocial", "anti-（反）＋ social（社交的）", "反社会的")
            ]),

        // ==================== 前缀：方向、位置与时间 ====================
        new("pre-re", "prefix", "方向与时间", "re-", "re-", ["re-"], "前缀",
            "再一次、重新；向回、返回",
            "英语最高频前缀之一，牢记两个核心方向：①「再一次」（rebuild 重建）②「向回」（return 返回）。",
            true,
            [
                new("review", "re-（再、回头）＋ view（看）", "复习；回顾"),
                new("rebuild", "re-（重新）＋ build（建造）", "重建"),
                new("return", "re-（向回）＋ turn（转）", "返回；归还")
            ]),
        new("pre-pre", "prefix", "方向与时间", "pre-", "pre-", ["pre-"], "前缀",
            "在……之前、预先",
            "时间或位置都在「前面」：preview 预习（提前看）、predict 预言（提前说）、prepare 准备。",
            true,
            [
                new("preview", "pre-（预先）＋ view（看）", "预习；预告"),
                new("predict", "pre-（预先）＋ dict（说）", "预测；预言"),
                new("prepare", "pre-（预先）＋ pare（安排）", "准备")
            ]),
        new("pre-post", "prefix", "方向与时间", "post-", "post-", ["post-"], "前缀",
            "在……之后",
            "和 pre- 是一对反义前缀：prewar 战前 ↔ postwar 战后，postgraduate 研究生（毕业后继续深造）。",
            false,
            [
                new("postwar", "post-（在……后）＋ war（战争）", "战后的"),
                new("postpone", "post-（向后）＋ pone（放）", "推迟；延期"),
                new("postgraduate", "post-（在……后）＋ graduate（本科毕业）", "研究生")
            ]),
        new("pre-ex", "prefix", "方向与时间", "ex- / e- / ef-", "ex-", ["ex-", "e-", "ef-"], "前缀",
            "向外、出；前任的",
            "核心画面是「向外走」：exit 出口、export 出口、express 表达（把心里话压出来）。加连字符还表「前任」（ex-president）。",
            true,
            [
                new("export", "ex-（向外）＋ port（搬运）", "出口；输出"),
                new("express", "ex-（向外）＋ press（压）", "表达；快车"),
                new("emerge", "e-（向外）＋ merge（沉没）", "浮现；出现")
            ]),
        new("pre-in-dir", "prefix", "方向与时间", "in- / im-（向内）", "in-", ["in-", "im-", "il-", "ir-"], "前缀",
            "向内、进入、在……里面",
            "和表示「不」的 in- 长得一样，但接在动作词根前常表「往里」：import 进口（往里运）、inspect 检查（往里细看）。",
            true,
            [
                new("import", "im-（向内）＋ port（搬运）", "进口；导入"),
                new("include", "in-（在内部）＋ clude（关闭）", "包含；包括"),
                new("inspect", "in-（向内）＋ spect（看）", "检查；视察")
            ]),
        new("pre-pro", "prefix", "方向与时间", "pro-", "pro-", ["pro-"], "前缀",
            "向前、在前；赞成",
            "核心画面是「往前推进」：progress 进步（往前走）、promote 促进/晋升（往前推）、project 投射/项目。",
            true,
            [
                new("progress", "pro-（向前）＋ gress（走）", "进步；进展"),
                new("promote", "pro-（向前）＋ mot（移动）＋ -e", "促进；晋升"),
                new("protect", "pro-（在前）＋ tect（遮盖）", "保护")
            ]),
        new("pre-sub", "prefix", "方向与时间", "sub- / sup- / suc-", "sub-", ["sub-", "sup-", "suc-", "suf-", "sus-"], "前缀",
            "在……下面、次级的、暗中",
            "核心画面是「在下方托住或次一级」：subway 地铁（地下通道）、subtitle 副标题/字幕、support 支持（从下面托住）。",
            true,
            [
                new("subway", "sub-（在下方）＋ way（路）", "地铁；地下通道"),
                new("subtitle", "sub-（次级/下方）＋ title（标题）", "副标题；字幕"),
                new("support", "sup-（在下方）＋ port（承载）", "支持；支撑")
            ]),
        new("pre-super", "prefix", "方向与时间", "super- / sur-", "super-", ["super-", "sur-"], "前缀",
            "在……之上、超级、超过",
            "和 sub- 相对，表示「高于普通」：supermarket 超市、supervise 监督（从上面看）、survive 幸存（活得超过灾难）。",
            false,
            [
                new("supermarket", "super-（超级）＋ market（市场）", "超市"),
                new("supervise", "super-（从上面）＋ vis（看）＋ -e", "监督；管理"),
                new("survive", "sur-（超过）＋ viv（活）＋ -e", "幸存；存活")
            ]),
        new("pre-inter", "prefix", "方向与时间", "inter-", "inter-", ["inter-"], "前缀",
            "在……之间、相互",
            "记住 Internet（互联网络）和 international（国际的＝国与国之间），就能秒记 inter-！",
            true,
            [
                new("international", "inter-（之间）＋ nation（国家）＋ -al", "国际的"),
                new("interact", "inter-（相互）＋ act（行动）", "互动；相互作用"),
                new("interview", "inter-（互相）＋ view（看）", "面试；采访")
            ]),
        new("pre-trans", "prefix", "方向与时间", "trans-", "trans-", ["trans-"], "前缀",
            "跨越、转移、改变",
            "画面是从 A 岸跨到 B 岸：transport 运输、translate 翻译（跨语言转换）、transform 改造变形。",
            true,
            [
                new("transport", "trans-（跨越）＋ port（搬运）", "运输；交通"),
                new("translate", "trans-（转换）＋ late（带来）", "翻译"),
                new("transform", "trans-（转变）＋ form（形状）", "改变形态；改造")
            ]),
        new("pre-over", "prefix", "方向与时间", "over-", "over-", ["over-"], "前缀",
            "过度、超过；在上方、翻转",
            "常表示「过头了」或「跨过去」：overwork 过度劳累、overcome 克服（跨过困难）、oversleep 睡过头。",
            false,
            [
                new("overcome", "over-（越过）＋ come（来）", "克服；战胜"),
                new("overwork", "over-（过度）＋ work（工作）", "过度劳累"),
                new("overlook", "over-（从上方越过）＋ look（看）", "忽视；俯瞰")
            ]),
        new("pre-under", "prefix", "方向与时间", "under-", "under-", ["under-"], "前缀",
            "在……下方；不足、低估",
            "和 over- 相反：underground 地下、underestimate 低估、underline 画下划线。",
            false,
            [
                new("underground", "under-（在下面）＋ ground（地面）", "地下的；地铁"),
                new("underestimate", "under-（不足）＋ estimate（估计）", "低估"),
                new("underline", "under-（在下方）＋ line（线）", "画下划线；强调")
            ]),
        new("pre-ad", "prefix", "方向与时间", "ad- / ac- / ap- / at- / as-", "ad-", ["ad-", "ac-", "af-", "ag-", "al-", "ap-", "ar-", "as-", "at-"], "前缀",
            "朝向、接近、加强",
            "遇到 a＋双写辅音（ac-/af-/ap-/at-/as-）十有八九是 ad- 变身！表示「朝某个方向去」或「加强动作」。",
            false,
            [
                new("adapt", "ad-（向）＋ apt（适合）", "适应；改编"),
                new("accept", "ac-（朝向）＋ cept（拿取）", "接受"),
                new("attract", "at-（向）＋ tract（拉）", "吸引")
            ]),
        new("pre-ab", "prefix", "方向与时间", "ab- / abs-", "ab-", ["ab-", "abs-"], "前缀",
            "离开、偏离、脱离",
            "画面是「从正常轨道偏离出去」：abnormal 反常的（偏离标准）、absent 缺席的（人不在这里）。",
            false,
            [
                new("abnormal", "ab-（偏离）＋ normal（正常的）", "异常的；反常的"),
                new("absent", "abs-（离开）＋ ent（存在）", "缺席的；心不在焉的"),
                new("absorb", "ab-（吸走）＋ sorb（吸收）", "吸收；吸引注意")
            ]),
        new("pre-per", "prefix", "方向与时间", "per-", "per-", ["per-"], "前缀",
            "贯穿、彻底、始终",
            "画面是「从头到尾穿透过去」：perfect 完美的（彻底做好）、persist 坚持（始终站住）、permanent 永久的。",
            false,
            [
                new("perfect", "per-（彻底）＋ fect（做）", "完美的"),
                new("persist", "per-（始终）＋ sist（站立）", "坚持；持续"),
                new("permit", "per-（通过）＋ mit（送、放行）", "允许；许可证")
            ]),

        // ==================== 前缀：共同、使动与数量 ====================
        new("pre-con", "prefix", "共同与数量", "con- / com- / col- / cor- / co-", "con-", ["con-", "com-", "col-", "cor-", "co-"], "前缀",
            "共同、一起；加强",
            "和 in- 一样会顺口变身：b/p/m 前变 com-（combine），l 前变 col-（collect），r 前变 cor-（correct），元音前常变 co-（cooperate）。",
            true,
            [
                new("connect", "con-（一起）＋ nect（系、连）", "连接；联系"),
                new("combine", "com-（共同）＋ bi（二）＋ -ne", "结合；联合"),
                new("cooperate", "co-（共同）＋ operate（操作）", "合作")
            ]),
        new("pre-en", "prefix", "共同与数量", "en- / em-", "en-", ["en-", "em-"], "动词前缀",
            "使成为、使具有",
            "少数会改变词性的前缀！把名词或形容词变成动词（在 b/p 前变 em-）：rich → enrich 使丰富，power → empower 赋能。",
            true,
            [
                new("encourage", "en-（给予、使有）＋ courage（勇气）", "鼓励"),
                new("enable", "en-（使）＋ able（能够）", "使能够"),
                new("empower", "em-（使具有）＋ power（权力）", "授权；赋能")
            ]),
        new("pre-en-in", "prefix", "位置与方向", "en- / em-", "em-", ["en-", "em-"], "前缀",
            "向内、投入",
            "表示把某物放入、把人带入某个范围或状态。embed 是把东西嵌入，employ 可联想把人力投入工作。",
            false,
            [
                new("employ", "em-（向内、投入）＋ ploy（折、使用）", "雇用；使用"),
                new("embed", "em-（进入）＋ bed（安放处）", "嵌入"),
                new("entangle", "en-（使陷入）＋ tangle（乱团）", "使缠住；使陷入困境")
            ]),
        new("pre-en-within", "prefix", "位置与方向", "en- / em-", "em-", ["en-", "em-"], "前缀",
            "在内、在……中",
            "表示事物所处的位置或状态。希腊语 en 在 emphasis 中保留了这层意思，可以想成让重点在话中显出来。",
            false,
            [
                new("emphasis", "em-（在内）＋ phas（显现）＋ -is", "强调；重点"),
                new("energy", "en-（在内）＋ erg（工作）＋ -y", "能量；精力")
            ]),
        new("pre-syn", "prefix", "共同与数量", "syn- / sym-", "syn-", ["syn-", "sym-"], "前缀",
            "一起、共同",
            "synthesis 把不同部分放在一起；symphony 让不同乐器一起发声。在 p、b 等音前，syn- 常写成 sym-。",
            false,
            [
                new("synthesis", "syn-（一起）＋ thes（放置）＋ -is", "综合；合成"),
                new("symphony", "sym-（一起）＋ -phony（声音）", "交响曲")
            ]),
        new("pre-auto", "prefix", "共同与数量", "auto-", "auto-", ["auto-"], "前缀",
            "自己、自动",
            "生活中天天见到：automatic 自动的、autobiography 自传（自己写自己的生命故事）。",
            false,
            [
                new("automatic", "auto-（自动）＋ mat（动）＋ -ic", "自动的"),
                new("automobile", "auto-（自己）＋ mobile（移动）", "汽车"),
                new("autograph", "auto-（自己）＋ graph（写）", "亲笔签名")
            ]),
        new("pre-multi", "prefix", "共同与数量", "uni- / bi- / tri- / multi- / semi-", "multi-", ["multi-", "uni-", "bi-", "tri-", "semi-"], "前缀",
            "数量：一 / 二 / 三 / 多 / 半",
            "一组超实用的数量前缀：uni- 一（uniform 统一服装）、bi- 二（bicycle 两轮车）、tri- 三（triangle 三角形）、multi- 多（multimedia 多媒体）、semi- 半（semifinal 半决赛）。",
            false,
            [
                new("uniform", "uni-（一）＋ form（形状）", "制服；统一的"),
                new("bicycle", "bi-（二）＋ cycle（轮、圆）", "自行车"),
                new("multimedia", "multi-（多）＋ media（媒体）", "多媒体")
            ]),

        // ==================== 后缀：名词后缀 ====================
        new("suf-tion", "suffix", "名词后缀", "-ion / -tion / -sion / -ation", "-ion", ["-ion", "-tion", "-sion", "-ation", "-ition"], "名词后缀",
            "行为、过程或结果",
            "英语出镜率最高的名词后缀，常把动词变成对应抽象名词：act → action，create → creation，decide → decision。",
            true,
            [
                new("action", "act（行动）＋ -ion（名词后缀）", "n. 行动；动作"),
                new("education", "educat(e)（教育）＋ -ion", "n. 教育"),
                new("information", "inform（通知）＋ -ation", "n. 信息")
            ]),
        new("suf-ment", "suffix", "名词后缀", "-ment", "-ment", ["-ment"], "名词后缀",
            "行为、结果或机构",
            "直接接在动词后面构成名词，非常好认：develop → development，move → movement，agree → agreement。",
            true,
            [
                new("development", "develop（发展）＋ -ment", "n. 发展；开发"),
                new("agreement", "agree（同意）＋ -ment", "n. 协议；同意"),
                new("achievement", "achieve（实现）＋ -ment", "n. 成就")
            ]),
        new("suf-ing", "suffix", "名词或形容词后缀", "-ing", "-ing", ["-ing"], "后缀",
            "活动、过程或事物；具有……特点的；令人……的；正在进行的；构成介词",
            "先看 -ing 在句中的作用：is working 表示正在工作，swimming 可指游泳这项活动，a pioneering study 则是开创性的研究。",
            true,
            [
                new("working", "work（工作）＋ -ing", "正在工作"),
                new("swimming", "swim（游泳）＋ -ing", "游泳这项活动"),
                new("pioneering", "pioneer（开拓）＋ -ing", "开创性的")
            ]),
        new("suf-ness", "suffix", "名词后缀", "-ness", "-ness", ["-ness"], "名词后缀",
            "性质、状态",
            "最规矩的名词后缀，几乎都是「形容词 ＋ -ness」：kind → kindness（善良），dark → darkness（黑暗）。",
            true,
            [
                new("kindness", "kind（善良的）＋ -ness", "n. 善良；好意"),
                new("happiness", "happ(y→i)（快乐的）＋ -ness", "n. 幸福"),
                new("awareness", "aware（意识到的）＋ -ness", "n. 意识")
            ]),
        new("suf-ity", "suffix", "名词后缀", "-ity / -ty", "-ity", ["-ity", "-ty", "-ety"], "名词后缀",
            "性质、程度、状态",
            "和 -ness 功能相近，常接在偏书面形容词后：able → ability，active → activity，possible → possibility。",
            true,
            [
                new("ability", "abil(able 变体) ＋ -ity", "n. 能力"),
                new("activity", "activ(e)（活跃的）＋ -ity", "n. 活动"),
                new("reality", "real（真实的）＋ -ity", "n. 现实")
            ]),
        new("suf-er", "suffix", "名词后缀", "-er / -or", "-er", ["-er", "-or"], "名词后缀",
            "做某事的人或机器",
            "动词后加 -er / -or 变成「执行者或工具」：teach → teacher 老师，act → actor 演员，print → printer 打印机。",
            true,
            [
                new("teacher", "teach（教）＋ -er（人）", "n. 老师"),
                new("actor", "act（表演）＋ -or（人）", "n. 演员"),
                new("computer", "comput(e)（计算）＋ -er（设备）", "n. 计算机")
            ]),
        new("suf-ist", "suffix", "名词后缀", "-ist", "-ist", ["-ist"], "名词后缀",
            "专家、从业者、某主张者",
            "常表示「某个领域的专业人士或主义者」，常与 -ism 成对出现：art → artist 艺术家，science → scientist 科学家。",
            true,
            [
                new("artist", "art（艺术）＋ -ist（人）", "n. 艺术家"),
                new("scientist", "scient（科学）＋ -ist", "n. 科学家"),
                new("tourist", "tour（旅行）＋ -ist", "n. 游客")
            ]),
        new("suf-ism", "suffix", "名词后缀", "-ism", "-ism", ["-ism"], "名词后缀",
            "主义、学说、现象",
            "常译为「……主义 / ……现象」：realism 现实主义，tourism 旅游业，criticism 批评。",
            false,
            [
                new("tourism", "tour（旅行）＋ -ism（行业/现象）", "n. 旅游业"),
                new("realism", "real（现实）＋ -ism（主义）", "n. 现实主义"),
                new("optimism", "optim（最佳）＋ -ism", "n. 乐观主义")
            ]),
        new("suf-ance", "suffix", "名词后缀", "-ance / -ence", "-ance", ["-ance", "-ence", "-ancy", "-ency"], "名词后缀",
            "行为、状态、性质",
            "常与形容词后缀 -ant / -ent 一一对应：important → importance，different → difference，confident → confidence。",
            true,
            [
                new("importance", "import（重要）＋ -ance", "n. 重要性"),
                new("difference", "differ（不同）＋ -ence", "n. 差异"),
                new("acceptance", "accept（接受）＋ -ance", "n. 接受；认可")
            ]),
        new("suf-ship", "suffix", "名词后缀", "-ship / -hood", "-ship", ["-ship", "-hood"], "名词后缀",
            "关系、身份、时期",
            "-ship 表关系/身份（friendship 友谊、leadership 领导力）；-hood 表人生阶段或群体（childhood 童年、neighborhood 街区）。",
            false,
            [
                new("friendship", "friend（朋友）＋ -ship（关系）", "n. 友谊"),
                new("leadership", "leader（领导）＋ -ship（身份/能力）", "n. 领导力"),
                new("childhood", "child（儿童）＋ -hood（时期）", "n. 童年")
            ]),
        new("suf-age", "suffix", "名词后缀", "-age", "-age", ["-age"], "名词后缀",
            "集合、状态、费用或过程",
            "不是「年龄」哦！作后缀常表集合或过程：package 包裹、shortage 短缺、marriage 婚姻、postage 邮费。",
            false,
            [
                new("shortage", "short（短缺）＋ -age", "n. 不足；短缺"),
                new("package", "pack（打包）＋ -age", "n. 包裹；套餐"),
                new("marriage", "marr(y→i)（结婚）＋ -age", "n. 婚姻")
            ]),
        new("suf-logy", "suffix", "名词后缀", "-logy / -ology", "-logy", ["-logy", "-ology"], "名词后缀",
            "……学、研究",
            "看到 -logy 几乎都是「一门学科」：biology 生物学、psychology 心理学、technology 技术学。",
            false,
            [
                new("biology", "bio（生命）＋ -logy（学科）", "n. 生物学"),
                new("technology", "techno（技艺）＋ -logy", "n. 科技；技术"),
                new("ecology", "eco（生态）＋ -logy", "n. 生态学")
            ]),

        // ==================== 后缀：形容词后缀 ====================
        new("suf-able", "suffix", "形容词后缀", "-able / -ible", "-able", ["-able", "-ible"], "形容词后缀",
            "能……的、值得……的",
            "记作「能够 able」就绝对不会忘！readable 可读的，comfortable 舒适的，visible 看得见的。",
            true,
            [
                new("comfortable", "comfort（舒适）＋ -able", "adj. 舒适的"),
                new("acceptable", "accept（接受）＋ -able", "adj. 可接受的"),
                new("visible", "vis（看）＋ -ible（能……的）", "adj. 可见的")
            ]),
        new("suf-ful", "suffix", "形容词后缀", "-ful", "-ful", ["-ful"], "形容词后缀",
            "充满……的、有……的",
            "就是 full 去掉一个 l，表「满满都是」：helpful 有帮助的，useful 有用的，careful 仔细的。",
            true,
            [
                new("helpful", "help（帮助）＋ -ful（充满）", "adj. 有帮助的"),
                new("careful", "care（小心）＋ -ful", "adj. 仔细的"),
                new("powerful", "power（力量）＋ -ful", "adj. 强大的")
            ]),
        new("suf-less", "suffix", "形容词后缀", "-less", "-less", ["-less"], "形容词后缀",
            "无……的、没有……的",
            "和 -ful 是天生反义搭档：useful 有用的 ↔ useless 无用的，careful 仔细的 ↔ careless 粗心的。",
            true,
            [
                new("useless", "use（用处）＋ -less（无）", "adj. 无用的"),
                new("careless", "care（小心）＋ -less（无）", "adj. 粗心的"),
                new("homeless", "home（家）＋ -less（无）", "adj. 无家可归的")
            ]),
        new("suf-ous", "suffix", "形容词后缀", "-ous / -ious / -eous", "-ous", ["-ous", "-ious", "-eous", "-uous"], "形容词后缀",
            "具有……性质的、多……的",
            "非常典型的形容词尾：danger → dangerous 危险的，fame → famous 著名的，curious 好奇的。",
            true,
            [
                new("dangerous", "danger（危险）＋ -ous", "adj. 危险的"),
                new("famous", "fam(e)（名声）＋ -ous", "adj. 著名的"),
                new("various", "var(y→i)（变化）＋ -ous", "adj. 各种各样的")
            ]),
        new("suf-ive", "suffix", "形容词后缀", "-ive / -ative", "-ive", ["-ive", "-ative", "-itive"], "形容词后缀",
            "有……作用的、有……倾向的",
            "动词变形容词的高频后缀：act → active 活跃的，create → creative 有创造力的，attract → attractive 迷人的。",
            true,
            [
                new("active", "act（行动）＋ -ive", "adj. 活跃的；积极的"),
                new("creative", "creat(e)（创造）＋ -ive", "adj. 有创造力的"),
                new("effective", "effect（效果）＋ -ive", "adj. 有效的")
            ]),
        new("suf-al", "suffix", "形容词后缀", "-al / -ial / -ual", "-al", ["-al", "-ial", "-ual"], "形容词后缀",
            "与……有关的（偶尔构成名词）",
            "主要把名词变成「……的」：nation → national 国家的，nature → natural 自然的（少数动词＋-al 是名词，如 arrive → arrival 到达）。",
            true,
            [
                new("national", "nation（国家）＋ -al", "adj. 国家的"),
                new("natural", "natur(e)（自然）＋ -al", "adj. 自然的"),
                new("personal", "person（个人）＋ -al", "adj. 个人的")
            ]),
        new("suf-ic", "suffix", "形容词后缀", "-ic / -ical", "-ic", ["-ic", "-ical"], "形容词后缀",
            "……的、与……相关的",
            "常见于学科与特征形容词：basic 基础的，scientific 科学的，economic 经济的，practical 实用的。",
            false,
            [
                new("basic", "bas(e)（基础）＋ -ic", "adj. 基础的"),
                new("historic", "histor(y)（历史）＋ -ic", "adj. 历史性的"),
                new("practical", "practic(e)（实践）＋ -al", "adj. 实用的")
            ]),
        new("suf-ant", "suffix", "形容词后缀", "-ant / -ent", "-ent", ["-ant", "-ent"], "形/名后缀",
            "……的；也可表示做某事的人",
            "大多是形容词（important 重要的、different 不同的），少数指人或物（student 学生、assistant 助手）。",
            false,
            [
                new("different", "differ（不同）＋ -ent", "adj. 不同的"),
                new("confident", "con-＋fid（信任）＋ -ent", "adj. 自信的"),
                new("assistant", "assist（协助）＋ -ant（人）", "n. 助手")
            ]),
        new("suf-y", "suffix", "形容词后缀", "-y", "-y", ["-y"], "形容词后缀",
            "多……的、有……特征的",
            "接在常见名词后面变「……的」：sun → sunny 晴朗的，rain → rainy 多雨的，health → healthy 健康的。",
            false,
            [
                new("healthy", "health（健康）＋ -y", "adj. 健康的"),
                new("lucky", "luck（运气）＋ -y", "adj. 幸运的"),
                new("noisy", "nois(e)（噪音）＋ -y", "adj. 吵闹的")
            ]),

        // ==================== 后缀：动词与副词后缀 ====================
        new("suf-ize", "suffix", "动词后缀", "-ize / -ise", "-ize", ["-ize", "-ise"], "动词后缀",
            "使成为、……化",
            "接上 -ize，civil（文明的）变成 civilize（使文明）。有些词要按动作来记，如 emphasize 是突出重点。许多词也有 -ise 的英式拼法。",
            true,
            [
                new("modernize", "modern（现代）＋ -ize（使……化）", "v. 使现代化"),
                new("realize", "real（真实）＋ -ize", "v. 实现；意识到"),
                new("emphasize", "emphasis 去 -is ＋ -ize", "v. 强调；着重指出")
            ]),
        new("suf-ify", "suffix", "动词后缀", "-ify / -fy", "-ify", ["-ify", "-fy"], "动词后缀",
            "使变成、……化",
            "把形容词或名词变成动词「使变得……」：simple → simplify 简化，pure → purify 净化，beauty → beautify 美化。",
            true,
            [
                new("simplify", "simpl(e)（简单）＋ -ify（使）", "v. 简化"),
                new("identify", "ident（相同）＋ -ify", "v. 识别；确认"),
                new("clarify", "clar（清楚）＋ -ify", "v. 澄清；阐明")
            ]),
        new("suf-ate", "suffix", "动词后缀", "-ate", "-ate", ["-ate"], "动/形后缀",
            "使……、进行……（也作形容词尾）",
            "考试高频动词尾：create 创造、educate 教育、accelerate 加速（少数也作形容词，如 accurate 准确的）。",
            true,
            [
                new("educate", "e-（引出）＋ duc（引导）＋ -ate", "v. 教育"),
                new("activate", "activ(e)（活跃）＋ -ate", "v. 激活"),
                new("create", "cre（生长）＋ -ate", "v. 创造")
            ]),
        new("suf-en", "suffix", "动词后缀", "-en", "-en", ["-en"], "动词后缀",
            "使变得……",
            "接在常见形容词后面变成「使更……」：wide → widen 加宽，short → shorten 缩短，strength → strengthen 加强。",
            false,
            [
                new("widen", "wid(e)（宽）＋ -en（使）", "v. 加宽"),
                new("shorten", "short（短）＋ -en（使）", "v. 缩短"),
                new("strengthen", "strength（力量）＋ -en", "v. 加强")
            ]),
        new("suf-ly", "suffix", "副词后缀", "-ly", "-ly", ["-ly"], "副词后缀",
            "……地（接在名词后则成形容词）",
            "最常见的副词标志：quick → quickly 快速地，easy → easily 容易地；但接在名词后是形容词（friendly 友好的、daily 每日的）。",
            true,
            [
                new("quickly", "quick（快的）＋ -ly（……地）", "adv. 快速地"),
                new("actually", "actual（实际的）＋ -ly", "adv. 实际上"),
                new("friendly", "friend（名词：朋友）＋ -ly", "adj. 友好的")
            ]),
        new("suf-ward", "suffix", "副词后缀", "-ward / -wards", "-ward", ["-ward", "-wards"], "副词后缀",
            "朝……方向",
            "一眼认出方向感：forward 向前，backward 向后，upward 向上，homeward 朝家的方向。",
            false,
            [
                new("forward", "for-（前）＋ -ward（方向）", "adv. 向前"),
                new("backward", "back（后）＋ -ward", "adv. 向后"),
                new("upward", "up（上）＋ -ward", "adv./adj. 向上（的）")
            ]),

        // ==================== 高频核心词根（零基础必学 + 进阶高频） ====================
        new("root-port", "root", "高频核心词根", "port", "port", ["port"], "词根",
            "搬运、携带、港口",
            "最经典的入门词根！想象码头（port）里来回搬运货物：往里运 import、往外运 export、跨地运 transport、能拎走 portable。",
            true,
            [
                new("import", "im-（向内）＋ port（搬运）", "进口；导入"),
                new("export", "ex-（向外）＋ port（搬运）", "出口"),
                new("transport", "trans-（跨越）＋ port（搬运）", "运输"),
                new("portable", "port（携带）＋ -able（能……的）", "便携的")
            ]),
        new("root-vis", "root", "高频核心词根", "vis / vid", "vis", ["vis", "vid"], "词根",
            "看、看见",
            "从熟悉的 video（视频）和 visit（拜访＝去看）记住 vis / vid＝看！",
            true,
            [
                new("visible", "vis（看）＋ -ible（能……的）", "可见的"),
                new("vision", "vis（看）＋ -ion", "视力；愿景"),
                new("supervise", "super-（从上）＋ vis（看）＋ -e", "监督"),
                new("provide", "pro-（提前）＋ vid（看）＋ -e", "提供；准备")
            ]),
        new("root-spect", "root", "高频核心词根", "spect / spic / pect / pic", "spect", ["spect", "spic", "pect", "pic"], "词根",
            "看、观察",
            "和 vis 一样表「看」，侧重「注视、审视」：往里看 inspect 检查，回头看 respect 尊重，往外看 expect 期待。",
            true,
            [
                new("inspect", "in-（向内）＋ spect（看）", "检查；视察"),
                new("respect", "re-（再/回头）＋ spect（看）", "尊重"),
                new("expect", "ex-（向外）＋ pect（看，是 spect 的变体）", "期待；预料"),
                new("aspect", "a-（朝向）＋ spect（看）", "方面；外貌")
            ]),
        new("root-dict", "root", "高频核心词根", "dict / dic", "dict", ["dict", "dic"], "词根",
            "说、宣告",
            "从 dictionary（词典＝解释话语的书）记住 dict＝说！提前说 predict，反着说 contradict，照着说 dictate。",
            true,
            [
                new("predict", "pre-（预先）＋ dict（说）", "预测；预言"),
                new("contradict", "contra-（相反）＋ dict（说）", "反驳；矛盾"),
                new("indicate", "in-（指向）＋ dic（说）＋ -ate", "表明；指出")
            ]),
        new("root-act", "root", "高频核心词根", "act / ag / agit", "act", ["act", "ag", "agit"], "词根",
            "做、行动、驱动",
            "act 本身就是独立词（行动、表演），衍生出超大家族：active 活跃、react 反应、interact 互动、agent 代理人。",
            true,
            [
                new("action", "act（行动）＋ -ion", "行动；动作"),
                new("react", "re-（回、反）＋ act（行动）", "反应"),
                new("interact", "inter-（相互）＋ act（行动）", "互动"),
                new("agitate", "agit（驱动、摇动）＋ -ate", "搅动；鼓动")
            ]),
        new("root-fact", "root", "高频核心词根", "fact / fect / fic", "fact", ["fact", "fect", "fic", "fac"], "词根",
            "做、制造",
            "从 factory（工厂＝制造东西的地方）记住 fact，元音一变就是 fect / fic：perfect 彻底做好，effect 做出的结果，efficient 高效的。",
            true,
            [
                new("factory", "fact（制造）＋ -ory（场所）", "工厂"),
                new("affect", "af-（向）＋ fect（做、作用）", "影响"),
                new("efficient", "ef-（出）＋ fic（做）＋ -ient", "高效的")
            ]),
        new("root-form", "root", "高频核心词根", "form", "form", ["form"], "词根",
            "形状、形成",
            "记住 form＝形状：统一形状 uniform，改变形状 transform，往里塑造信息 inform，按规矩塑形 formal。",
            true,
            [
                new("inform", "in-（向内）＋ form（塑造）", "通知；告知"),
                new("transform", "trans-（转变）＋ form（形状）", "转变；改造"),
                new("reform", "re-（重新）＋ form（塑造）", "改革")
            ]),
        new("root-press", "root", "高频核心词根", "press", "press", ["press"], "词根",
            "压、按",
            "就是常见词 press（按压、印刷）！往里压 impress（留下深刻印象），往外压 express（表达），往下压 depress（沮丧）。",
            true,
            [
                new("express", "ex-（向外）＋ press（压）", "表达；快递"),
                new("impress", "im-（向内）＋ press（压印）", "使印象深刻"),
                new("depress", "de-（向下）＋ press（压）", "使沮丧；压低"),
                new("compress", "com-（一起）＋ press（压）", "压缩")
            ]),
        new("root-struct", "root", "高频核心词根", "struct", "struct", ["struct"], "词根",
            "建造、搭建",
            "画面是搭积木盖房子：一起搭 construct 建造，往下拆 destruct 破坏，往里建知识 instruct 指导，搭出的架子 structure 结构。",
            true,
            [
                new("structure", "struct（建造）＋ -ure", "结构；建筑物"),
                new("construct", "con-（共同）＋ struct（建造）", "建造；构建"),
                new("instruct", "in-（向内）＋ struct（构建）", "指导；教授"),
                new("destroy", "de-（向下）＋ stroy（struct 变体）", "破坏")
            ]),
        new("root-rupt", "root", "高频核心词根", "rupt", "rupt", ["rupt"], "词根",
            "破、裂、断",
            "画面感超强的词根！银行破了 bankrupt 破产，火山向外喷破 erupt 爆发，中间打断 interrupt 打断，突然断开 abrupt。",
            true,
            [
                new("interrupt", "inter-（中间）＋ rupt（断）", "打断；中断"),
                new("erupt", "e-（向外）＋ rupt（破）", "爆发；喷发"),
                new("bankrupt", "bank（银行）＋ rupt（破）", "破产的"),
                new("abrupt", "ab-（分开）＋ rupt（断）", "突然的；唐突的")
            ]),
        new("root-tract", "root", "高频核心词根", "tract", "tract", ["tract"], "词根",
            "拉、拖、抽",
            "想象拖拉机 tractor！拉过来 attract 吸引，往外抽 extract 提取，往回拉 retract 撤回，把注意力拉偏 distract 分心。",
            true,
            [
                new("attract", "at-（向）＋ tract（拉）", "吸引"),
                new("distract", "dis-（分开）＋ tract（拉）", "使分心"),
                new("extract", "ex-（向外）＋ tract（抽拉）", "提取；摘录"),
                new("contract", "con-（拉到一起）＋ tract（拉）", "合同；收缩")
            ]),
        new("root-fer", "root", "高频核心词根", "fer", "fer", ["fer"], "词根",
            "带来、拿、承载",
            "高中和四六级最爱考的词根之一：offer 提供，prefer 更喜欢（放在前面），transfer 转移，differ 不同（分开拿），refer 提及。",
            true,
            [
                new("prefer", "pre-（在前）＋ fer（拿）", "更喜欢"),
                new("transfer", "trans-（跨越）＋ fer（带）", "转移；转账"),
                new("offer", "of-（向）＋ fer（带去）", "提供"),
                new("differ", "dif-（分开）＋ fer（带）", "不同；有差异")
            ]),
        new("root-ject", "root", "高频核心词根", "ject", "ject", ["ject"], "词根",
            "投、扔、射",
            "想象喷气机 jet 把东西高速扔出去：往回扔 reject 拒绝，往里打 inject 注射，往前投 project 项目/投影，对面扔 object 反对/物体。",
            true,
            [
                new("reject", "re-（向回）＋ ject（扔）", "拒绝"),
                new("inject", "in-（向内）＋ ject（射）", "注射；注入"),
                new("project", "pro-（向前）＋ ject（投射）", "项目；投影"),
                new("object", "ob-（相对）＋ ject（扔）", "物体；反对")
            ]),
        new("root-pos", "root", "高频核心词根", "pos / pose / pon", "pose", ["pose", "pos", "pon"], "词根",
            "放、放置",
            "从 position（位置＝放的地方）记住 pos/pose/pon＝放：放一起 compose 组成，放外面 expose 暴露，放对面 oppose 反对，往后放 postpone 推迟。",
            true,
            [
                new("compose", "com-（一起）＋ pose（放）", "组成；作曲"),
                new("expose", "ex-（向外）＋ pose（放）", "暴露；揭露"),
                new("oppose", "op-（相对）＋ pose（放）", "反对"),
                new("deposit", "de-（向下）＋ pos（放）＋ -it", "存款；沉淀")
            ]),
        new("root-mit", "root", "高频核心词根", "mit / miss", "miss", ["mit", "miss"], "词根",
            "送、发、放出",
            "记住 mission（任务＝派出去办的事）和 message！允许通过 permit，送进去 admit 承认，送出去 submit 提交，发射出去 emit。",
            true,
            [
                new("permit", "per-（通过）＋ mit（送）", "允许；许可证"),
                new("admit", "ad-（向内）＋ mit（放进）", "承认；准许进入"),
                new("submit", "sub-（向下）＋ mit（送）", "提交；屈服"),
                new("dismiss", "dis-（分开）＋ miss（送走）", "解散；解雇")
            ]),
        new("root-duc", "root", "高频核心词根", "duc / duct", "duct", ["duc", "duct"], "词根",
            "引导、带领",
            "教育 educate 就是把潜能「引导出来」（e-＋duc），介绍 introduce 是「引进去」，生产 produce 是「往前引出」。",
            true,
            [
                new("introduce", "intro-（向内）＋ duc（引）＋ -e", "介绍；引入"),
                new("produce", "pro-（向前）＋ duc（引出）＋ -e", "生产；产出"),
                new("educate", "e-（向外）＋ duc（引导）＋ -ate", "教育"),
                new("conduct", "con-（共同）＋ duct（引导）", "指挥；实施")
            ]),
        new("root-cept", "root", "高频核心词根", "cap / cept / ceiv / ceit", "cept", ["cept", "cap", "ceiv", "cip", "ceit"], "词根",
            "拿、取、抓",
            "高频变身词根：accept 拿过来（接受），except 拿到外面（除了），receive 拿回来（收到），concept 拿到一起的想法（概念）。",
            false,
            [
                new("accept", "ac-（向）＋ cept（拿取）", "接受"),
                new("except", "ex-（向外）＋ cept（拿）", "除……之外"),
                new("concept", "con-（一起）＋ cept（抓）", "概念"),
                new("receive", "re-（回）＋ ceiv（拿）＋ -e", "收到")
            ]),
        new("root-cess", "root", "高频核心词根", "ced / ceed / cess", "cess", ["cess", "ced", "ceed"], "词根",
            "走、前进、让步",
            "往前走 proceed / process（过程），走进去 access（通道），走超过 exceed（超出），紧跟着走 succeed（成功）。",
            false,
            [
                new("process", "pro-（向前）＋ cess（走）", "过程；处理"),
                new("access", "ac-（朝向）＋ cess（走）", "接近；通道"),
                new("succeed", "suc-（紧跟在后）＋ ceed（走）", "成功；继承"),
                new("exceed", "ex-（向外）＋ ceed（走）", "超过")
            ]),
        new("root-vent", "root", "高频核心词根", "ven / vent", "vent", ["vent", "ven"], "词根",
            "来、到来",
            "走进来 invent（发明＝找到新点子），走出来 event（事件），挡在前面不让来 prevent（阻止），聚在一起 convene。",
            false,
            [
                new("event", "e-（出来）＋ vent（来）", "事件；大事"),
                new("prevent", "pre-（在前）＋ vent（来）", "阻止；预防"),
                new("invent", "in-（进入）＋ vent（来到）", "发明"),
                new("adventure", "ad-（向）＋ vent（来）＋ -ure", "冒险")
            ]),
        new("root-vers", "root", "高频核心词根", "vert / vers", "vers", ["vers", "vert"], "词根",
            "转、转向",
            "往回转 reverse（相反），转向不同方向 diverse（多样的），合转向一处 universe（宇宙），聊天你来我往 converse。",
            false,
            [
                new("reverse", "re-（向回）＋ vers（转）＋ -e", "反转；相反的"),
                new("diverse", "di-（分开）＋ vers（转）＋ -e", "多样的"),
                new("convert", "con-（全部）＋ vert（转）", "转换；转变"),
                new("universe", "uni-（一）＋ vers（转）＋ -e", "宇宙")
            ]),
        new("root-sist", "root", "高频核心词根", "sist / stat / sta", "sist", ["sist", "stat", "sta"], "词根",
            "站立、停留",
            "和 stand 同源！站旁边帮忙 assist（协助），站对面挡住 resist（抵抗），始终站稳 persist（坚持），站在一起组成 consist。",
            false,
            [
                new("assist", "as-（向旁）＋ sist（站）", "协助；帮助"),
                new("resist", "re-（反）＋ sist（站）", "抵抗；忍住"),
                new("persist", "per-（始终）＋ sist（站）", "坚持"),
                new("consist", "con-（共同）＋ sist（站）", "由……组成")
            ]),
        new("root-tend", "root", "高频核心词根", "tend / tens / tent", "tend", ["tend", "tens", "tent"], "词根",
            "伸展、拉紧、趋向",
            "往外伸 extend（延长），把注意力伸向 attend（出席/注意），内心伸向打算 intend（打算），拉得很紧 tension（紧张）。",
            false,
            [
                new("extend", "ex-（向外）＋ tend（伸）", "延伸；扩大"),
                new("attend", "at-（向）＋ tend（伸展注意）", "参加；照料"),
                new("intend", "in-（向内）＋ tend（伸）", "打算；意图"),
                new("tension", "tens（拉紧）＋ -ion", "紧张；张力")
            ]),
        new("root-pend", "root", "高频核心词根", "pend / pens", "pend", ["pend", "pens"], "词根",
            "悬挂、称量、花费",
            "古时称金银要挂在天平上，所以 pend / pens 兼有「挂」和「花钱」：depend 挂在下面（依赖），suspend 吊起（暂停），expense 花出去（开销）。",
            false,
            [
                new("depend", "de-（向下）＋ pend（挂）", "依靠；取决于"),
                new("independent", "in-（不）＋ depend ＋ -ent", "独立的"),
                new("suspend", "sus-（在下方）＋ pend（挂）", "暂停；悬挂"),
                new("expense", "ex-（向外）＋ pens（花费）＋ -e", "费用；开支")
            ]),
        new("root-graph", "root", "高频核心词根", "graph / gram", "graph", ["graph", "gram"], "词根",
            "写、画、记录",
            "用光来画 photograph（照片），写地球模样 geography（地理），写人生故事 biography（传记），写出的图 diagram（图表）。",
            false,
            [
                new("photograph", "photo（光）＋ graph（画）", "照片"),
                new("geography", "geo（地球）＋ graph（写画）＋ -y", "地理"),
                new("biography", "bio（生命）＋ graph（写）＋ -y", "传记"),
                new("paragraph", "para-（旁边）＋ graph（写）", "段落")
            ]),
        new("root-scrib", "root", "高频核心词根", "scrib / script", "script", ["scrib", "script"], "词根",
            "写、抄写",
            "照着写下来 describe（描述），提前写好药方 prescribe（开处方），签在下面 subscribe（订阅），手写稿 manuscript。",
            false,
            [
                new("describe", "de-（向下）＋ scrib（写）＋ -e", "描述"),
                new("subscribe", "sub-（在下面）＋ scrib（写/签名）＋ -e", "订阅；赞成"),
                new("prescribe", "pre-（提前）＋ scrib（写）＋ -e", "开处方；规定")
            ]),
        new("root-log", "root", "高频核心词根", "log / logue", "log", ["log", "logue"], "词根",
            "说、言语、道理",
            "两人对说 dialogue（对话），说抱歉的话 apology（道歉），合乎道理 logic（逻辑），列清单目录 catalog。",
            false,
            [
                new("dialogue", "dia-（相互）＋ logue（说、话语）", "对话"),
                new("apology", "apo-（离开）＋ log（说）＋ -y", "道歉"),
                new("logic", "log（道理）＋ -ic", "逻辑")
            ]),
        new("root-clud", "root", "高频核心词根", "clud / clus", "clus", ["clud", "clus"], "词根",
            "关闭、包围",
            "和 close（关）同源！关在里面 include（包含），关在外面 exclude（排除），全部合上收尾 conclude（得出结论）。",
            false,
            [
                new("include", "in-（向内）＋ clud（关）＋ -e", "包含"),
                new("exclude", "ex-（向外）＋ clud（关）＋ -e", "排除"),
                new("conclude", "con-（全部）＋ clud（关上）＋ -e", "总结；断定")
            ]),
        new("root-sid", "root", "高频核心词根", "sid / sed / sess", "sid", ["sid", "sed", "sess"], "词根",
            "坐、停留",
            "和 sit 同源！坐在最前面主持 president（总统/校长），长期坐住下来 reside（居住），大家坐在一起开会 session（会议/学期）。",
            false,
            [
                new("president", "pre-（在前）＋ sid（坐）＋ -ent", "总统；主席；校长"),
                new("reside", "re-（停留）＋ sid（坐）＋ -e", "居住"),
                new("session", "sess（坐）＋ -ion", "会议；一段时间")
            ]),
        new("root-gress", "root", "高频核心词根", "grad / gress", "gress", ["grad", "gress"], "词根",
            "步、走、级别",
            "从 grade（年级/等级）记住 grad/gress＝步！一步步向前 progress（进步），一步步来 gradual（逐渐的），大步朝别人冲去 aggressive（有攻击性的）。",
            false,
            [
                new("progress", "pro-（向前）＋ gress（步）", "进步；进展"),
                new("gradual", "grad（步）＋ -ual", "逐渐的"),
                new("aggressive", "ag-（朝向）＋ gress（步）＋ -ive", "有进取心的；好斗的")
            ]),
        new("root-mot", "root", "高频核心词根", "mov / mot / mob", "mot", ["mot", "mov", "mob"], "词根",
            "移动、推动",
            "从 move（移动）和 movie（电影＝会动的画面）记住它！往前推 promote（促进），推远 remote（遥远的），内心波动 emotion（情绪）。",
            false,
            [
                new("emotion", "e-（向外）＋ mot（动）＋ -ion", "情绪；情感"),
                new("promote", "pro-（向前）＋ mot（动）＋ -e", "促进；晋升"),
                new("remote", "re-（向后）＋ mot（移）＋ -e", "遥远的；远程的"),
                new("mobile", "mob（动）＋ -ile", "可移动的；手机")
            ]),
        new("root-pel", "root", "高频核心词根", "pel / puls", "pel", ["pel", "puls"], "词根",
            "推、驱使",
            "往外赶走 expel（开除/排出），往前推 propel（推进），心里一股冲动 impulse（冲动），强迫去做 compel。",
            false,
            [
                new("expel", "ex-（向外）＋ pel（推）", "驱逐；开除"),
                new("compel", "com-（加强）＋ pel（推）", "强迫；迫使"),
                new("impulse", "im-（向内）＋ puls（推）＋ -e", "冲动；脉冲")
            ]),
        new("root-tain", "root", "高频核心词根", "tain / ten / tin", "tain", ["tain", "ten", "tin"], "词根",
            "握住、保持",
            "装在里面握住 contain（包含），用手托住维持 maintain（维持），抓到手 obtain（获得），留住不放 retain（保留），持续握住 continue。",
            false,
            [
                new("contain", "con-（一起）＋ tain（容纳/握）", "包含；容纳"),
                new("maintain", "main（手）＋ tain（握持）", "维持；维修"),
                new("obtain", "ob-（向）＋ tain（拿到）", "获得"),
                new("retain", "re-（向回）＋ tain（保留）", "保留；保持")
            ]),
        new("root-plic", "root", "高频核心词根", "plic / ply / plex", "plic", ["plic", "ply", "plex"], "词根",
            "折叠、重叠",
            "叠在一起很复杂 complicate / complex（复杂的），一层层套用 apply（应用/申请），暗藏在褶皱里 imply（暗示），回答折回去 reply。",
            false,
            [
                new("apply", "ap-（向）＋ ply（贴合）", "申请；应用"),
                new("imply", "im-（在里面）＋ ply（折藏）", "暗示"),
                new("complex", "com-（一起）＋ plex（重叠）", "复杂的"),
                new("duplicate", "du（二）＋ plic（叠）＋ -ate", "复制；双倍的")
            ]),
        new("root-fin", "root", "高频核心词根", "fin", "fin", ["fin"], "词根",
            "结束、界限、范围",
            "从 finish（完成）和 final（最终的）记住 fin＝界限/终点！划定界限 define（下定义），划定在里面 confine（限制），没有界限 infinite（无限的）。",
            false,
            [
                new("final", "fin（终点）＋ -al", "最终的"),
                new("define", "de-（向下划）＋ fin（界限）＋ -e", "定义；界定"),
                new("confine", "con-（全部）＋ fin（界限）＋ -e", "限制；禁闭"),
                new("infinite", "in-（无）＋ fin（界限）＋ -ite", "无限的")
            ]),
        new("root-man", "root", "高频核心词根", "man / manu", "man", ["man", "manu"], "词根",
            "手、手工",
            "注意作词根时常表「手」而不是「男人」！手工做的 manual（手动的/手册），手把手打理 manage（管理），手工制造 manufacture。",
            false,
            [
                new("manual", "manu（手）＋ -al", "手动的；手册"),
                new("manage", "man（手）＋ -age", "管理；设法做到"),
                new("manufacture", "manu（手）＋ fact（制造）＋ -ure", "制造；生产")
            ]),
        new("root-sign", "root", "高频核心词根", "sign", "sign", ["sign"], "词根",
            "记号、标志、签字",
            "就是常见词 sign（标志、签名）！提前画好蓝图记号 design（设计），分配任务打上名字 assign（分配），签字离职 resign（辞职），有重要意义 significant。",
            false,
            [
                new("design", "de-（画下）＋ sign（标记）", "设计"),
                new("assign", "as-（向）＋ sign（标记）", "分配；指派"),
                new("resign", "re-（退回）＋ sign（签字）", "辞职"),
                new("significant", "sign（标志）＋ fic（做）＋ -ant", "重要的；显著的")
            ]),
        new("root-cred", "root", "高频核心词根", "cred", "cred", ["cred"], "词根",
            "相信、信用",
            "从 credit card（信用卡）记住 cred＝相信！不敢相信 incredible（难以置信的），值得相信 credible（可信的）。",
            false,
            [
                new("credit", "cred（信任）＋ -it", "信用；学分；赞扬"),
                new("incredible", "in-（不）＋ cred（信）＋ -ible", "难以置信的"),
                new("credible", "cred（信）＋ -ible", "可信的")
            ]),
        new("root-aud", "root", "高频核心词根", "aud / audi", "aud", ["aud", "audi"], "词根",
            "听",
            "从 audio（音频）记住 aud＝听！听众 audience，听得见的 audible，当面听账 audit（审计/旁听）。",
            false,
            [
                new("audience", "audi（听）＋ -ence", "观众；听众"),
                new("audio", "audi（听）＋ -o", "音频的；声音"),
                new("audible", "aud（听）＋ -ible", "听得见的")
            ]),
        new("root-voc", "root", "高频核心词根", "voc / vok", "voc", ["voc", "vok"], "词根",
            "声音、喊、召唤",
            "和 voice（声音）同源！词汇 vocabulary，大声支持 advocate（提倡），往外唤起回忆 evoke（唤起），激怒 provoke。",
            false,
            [
                new("vocabulary", "voc（词/声）＋ -abulary", "词汇；词汇量"),
                new("advocate", "ad-（向）＋ voc（喊）＋ -ate", "提倡；拥护者"),
                new("provoke", "pro-（向前）＋ vok（喊/激）＋ -e", "激怒；引发")
            ]),
        new("root-cur", "root", "高频核心词根", "cur / curr / curs", "cur", ["cur", "curr", "curs"], "词根",
            "跑、流；关心",
            "① 跑/流动：current 水流/当前的，occur 跑过来发生，course 跑道/课程。② 关心：accurate 细心照料→准确的，secure 无忧的→安全的。",
            false,
            [
                new("current", "curr（流动）＋ -ent", "当前的；水流"),
                new("occur", "oc-（向）＋ cur（跑）", "发生；出现"),
                new("accurate", "ac-（加强）＋ cur（细心）＋ -ate", "准确的")
            ]),
        new("root-viv", "root", "高频核心词根", "viv / vit / bio", "viv", ["viv", "vit", "bio"], "词根",
            "生命、活",
            "拉丁词根 viv/vit 和希腊词根 bio 都表「生命」：survive 幸存，vivid 栩栩如生的，vital 至关重要的，vitamin 维生素，biology 生物学。",
            false,
            [
                new("survive", "sur-（超过）＋ viv（活）＋ -e", "幸存"),
                new("vivid", "viv（活）＋ -id", "生动的；鲜明的"),
                new("vital", "vit（生命）＋ -al", "至关重要的"),
                new("biology", "bio（生命）＋ -logy（学科）", "生物学")
            ]),
        new("root-tele", "root", "高频核心词根", "tele / geo / micro", "tele", ["tele", "geo", "micro", "tele-", "geo-", "micro-"], "词根",
            "远（tele）/ 地球（geo）/ 微小（micro）",
            "三个最容易在科技和日常词里秒认的希腊词根：tele- 远（telephone 电话、television 电视）、geo- 地球（geography 地理）、micro- 微小（microwave 微波）。",
            false,
            [
                new("telephone", "tele（远）＋ phone（声音）", "电话"),
                new("geography", "geo（地球）＋ graphy（写画）", "地理"),
                new("microwave", "micro（微）＋ wave（波）", "微波；微波炉")
            ]),
        new("pre-circum", "prefix", "方向与时间", "circum-", "circum-", ["circum-"], "前缀",
            "在四周；环绕",
            "先想画一个圈。circumference 量绕一圈的长度，circumspect 是做决定前先看一圈。",
            true,
            [
                new("circumference", "circum-（环绕）＋ fer（带）＋ -ence", "周长"),
                new("circumspect", "circum-（四周）＋ spect（看）", "谨慎周详的"),
                new("circumscribe", "circum-（环绕）＋ scrib（写、划）＋ -e", "限制；作外接图形")
            ]),
        new("pre-retro", "prefix", "方向与时间", "retro-", "retro-", ["retro-"], "前缀",
            "向后；回到过去",
            "和 re- 的「再次」区分。retro- 常指方向向后或时间回到过去，例如法律向过去生效。",
            false,
            [
                new("retroactive", "retro-（向过去）＋ active（起作用的）", "有追溯效力的"),
                new("retrograde", "retro-（向后）＋ grad（走）＋ -e", "逆行的"),
                new("retrospective", "retro-（向后）＋ spect（看）＋ -ive", "回顾性的")
            ]),
        new("pre-intro", "prefix", "方向与时间", "intro-", "intro-", ["intro-"], "前缀",
            "向内；进入",
            "记 introduce 这个熟词。introduce 是引进，introvert 是把注意力转向内在。",
            true,
            [
                new("introduce", "intro-（向内）＋ duc（引导）＋ -e", "介绍；引进"),
                new("introvert", "intro-（向内）＋ vert（转）", "内向的人"),
                new("introspect", "intro-（向内）＋ spect（看）", "自省")
            ]),
        new("pre-contra", "prefix", "否定与反向", "contra- / counter-", "contra-", ["contra-", "counter-"], "前缀",
            "相反；对抗",
            "contradict 是说出反对意见，counterattack 是针对攻击再发起反击。",
            true,
            [
                new("contradict", "contra-（相反）＋ dict（说）", "反驳；与……矛盾"),
                new("counterattack", "counter-（反击）＋ attack（攻击）", "反击"),
                new("counterproductive", "counter-（相反）＋ productive（富有成效的）", "适得其反的")
            ]),
        new("pre-hypo", "prefix", "程度与数量", "hypo-", "hypo-", ["hypo-"], "前缀",
            "低于；不足",
            "医学词里常表低于正常范围。hypothermia 是体温过低，和同表温度的 hyperthermia 方向相反。",
            false,
            [
                new("hypothermia", "hypo-（偏低）＋ therm（热）＋ -ia", "低体温症"),
                new("hypoglycemia", "hypo-（偏低）＋ glyc（糖）＋ -emia（血液状态）", "低血糖")
            ]),
        new("pre-hyper", "prefix", "程度与数量", "hyper-", "hyper-", ["hyper-"], "前缀",
            "超过正常；过度",
            "把 hyper- 和 hypo- 成对记。hyperactive 是过度活跃，hypertension 是血压持续偏高。",
            false,
            [
                new("hyperactive", "hyper-（过度）＋ active（活跃的）", "过度活跃的"),
                new("hypertension", "hyper-（过高）＋ tension（压力）", "高血压"),
                new("hyperthermia", "hyper-（过高）＋ therm（热）＋ -ia", "体温过高")
            ]),
        new("suf-ee", "suffix", "名词后缀", "-ee", "-ee", ["-ee"], "名词后缀",
            "接受某动作或处于某状态的人",
            "用 employer / employee 对照记。-er 常是发出动作的一方，-ee 常是接收的一方。escapee 等也可以是动作的发出者。",
            true,
            [
                new("employee", "employ（雇用）＋ -ee（受雇者）", "雇员"),
                new("trainee", "train（训练）＋ -ee（受训者）", "受训者；实习生"),
                new("interviewee", "interview（面试）＋ -ee（受访者）", "受访者；应试者")
            ]),
        new("suf-ery", "suffix", "名词后缀", "-ery / -ry", "-ery", ["-ery", "-ry"], "名词后缀",
            "行为、活动、场所或事物的集合",
            "看词干判断用途。bake 变成 bakery（做烘焙的地方），trick 变成 trickery（耍花招的行为）。",
            true,
            [
                new("bakery", "bak(e)（烘焙）＋ -ery（场所）", "面包店"),
                new("trickery", "trick（耍花招）＋ -ery（行为）", "欺骗；诡计"),
                new("savagery", "savage（野蛮的）＋ -ry（行为）", "野蛮；残暴")
            ]),
        new("suf-ure", "suffix", "名词后缀", "-ure", "-ure", ["-ure"], "名词后缀",
            "动作、状态或结果",
            "常把一个动作变成可以指称的事件或结果。depart 是离开，departure 可以指一次出发。",
            true,
            [
                new("departure", "depart（离开）＋ -ure（动作）", "出发；离开"),
                new("failure", "fail（失败）＋ -ure（结果）", "失败"),
                new("closure", "clos(e)（关闭）＋ -ure（结果）", "关闭；结束")
            ]),
        new("suf-esque", "suffix", "形容词后缀", "-esque", "-esque", ["-esque"], "形容词后缀",
            "像……的；具有……风格的",
            "先看前面的人名或名词，再说这种风格像谁或像什么。picturesque 常形容景物美得像画。",
            false,
            [
                new("picturesque", "pictur(e)（图画）＋ -esque（像……的）", "如画的"),
                new("Kafkaesque", "Kafka（卡夫卡）＋ -esque（具有……风格）", "卡夫卡式的")
            ]),
        new("suf-escent", "suffix", "形容词后缀", "-escent", "-escent", ["-escent"], "形容词后缀",
            "开始变成某状态；逐渐变化",
            "看到 -escent，可想象状态正在发展。obsolescent 表示逐渐过时，obsolete 表示已经过时。",
            false,
            [
                new("obsolescent", "obsol-（废用）＋ -escent（逐渐变得）", "逐渐过时的"),
                new("convalescent", "conval-（恢复健康）＋ -escent（逐渐变得）", "康复中的")
            ]),
        new("root-solv", "root", "高频核心词根", "solv / solut", "solv", ["solv", "solut", "solu"], "词根",
            "解开；溶解",
            "解开问题就是 solve，把物质在液体里解开就是 dissolve。solut 常见于名词 solution、dissolution。",
            true,
            [
                new("dissolve", "dis-（分开）＋ solv（解开）＋ -e", "溶解；解散"),
                new("dissolution", "dis-（分开）＋ solut（解开）＋ -ion", "解散；溶解"),
                new("soluble", "solu（溶解）＋ -ble（可以……的）", "可溶的")
            ]),
        new("root-flect", "root", "高频核心词根", "flect / flex", "flect", ["flect", "flex"], "词根",
            "弯曲；转向",
            "想象一束光碰到镜面折返。reflect 表示反射，deflect 表示偏离原方向，flex 表示弯曲。",
            true,
            [
                new("reflect", "re-（回）＋ flect（转向）", "反射；反思"),
                new("deflect", "de-（偏离）＋ flect（转向）", "使偏转"),
                new("flexible", "flex（弯曲）＋ -ible（可以……的）", "柔韧的；灵活的")
            ]),
        new("root-cis", "root", "高频核心词根", "cis / cid / -cide", "cis", ["cis", "cid", "-cide"], "词根",
            "切开；杀害",
            "认出 cis 常与切割有关，如 incision。-cide 一般看前半截判断消灭的对象，如 insecticide。",
            false,
            [
                new("incision", "in-（向内）＋ cis（切）＋ -ion", "切口"),
                new("excise", "ex-（向外）＋ cis（切）＋ -e", "切除"),
                new("insecticide", "insecti-（昆虫）＋ -cide（杀灭）", "杀虫剂")
            ]),
        new("root-cogn", "root", "高频核心词根", "cogn / cognit", "cogn", ["cogn", "cognit"], "词根",
            "认识；知道",
            "先把 cogn 和「认出来」连在一起。有 cogn 的 recognize 是认出，cognitive 和人的认知活动有关。",
            true,
            [
                new("recognize", "re-（再次）＋ cogn（认识）＋ -ize", "认出；认可"),
                new("cognition", "cognit（认识）＋ -ion", "认知"),
                new("cognitive", "cognit（认识）＋ -ive", "认知的")
            ]),
        new("root-phon", "root", "希腊构词成分", "phon / phono- / -phone / -phony", "phon", ["phon", "phono", "phono-", "-phone", "-phony"], "词根",
            "声音；语音",
            "从 phone 想到声音。同样发音的词是 homophones，研究音系的是 phonology。",
            true,
            [
                new("homophone", "homo-（相同）＋ -phone（声音）", "同音词"),
                new("phonology", "phon（语音）＋ -ology（学科）", "音系学"),
                new("cacophony", "caco-（坏、刺耳）＋ -phony（声音）", "刺耳的混杂声音")
            ]),
        new("root-chron", "root", "希腊构词成分", "chron / chrono-", "chron", ["chron", "chrono", "chrono-"], "词根",
            "时间",
            "chronology 把事件按时间排好，synchronize 让多个动作对上同一时间。",
            true,
            [
                new("chronology", "chron（时间）＋ -ology（学科）", "年代顺序；年代学"),
                new("synchronize", "syn-（同一）＋ chron（时间）＋ -ize", "使同步"),
                new("chronometer", "chrono-（时间）＋ -meter（测量仪器）", "精密计时器")
            ]),
        new("root-morph", "root", "希腊构词成分", "morph / morpho-", "morph", ["morph", "morpho", "morpho-"], "词根",
            "形态；结构",
            "morph 描述形态。amorphous 的 a- 表示缺少固定形状，metamorphosis 的 meta- 提示形态发生转变。",
            true,
            [
                new("amorphous", "a-（无）＋ morph（形状）＋ -ous", "无定形的"),
                new("morphology", "morph（形态）＋ -ology（学科）", "形态学"),
                new("metamorphosis", "meta-（改变）＋ morph（形态）＋ -osis", "蜕变；变态发育")
            ]),
        new("root-therm", "root", "希腊构词成分", "therm / thermo-", "therm", ["therm", "thermo", "thermo-"], "词根",
            "热；温度",
            "从 thermometer（温度计）记住 therm。thermostat 用来控温，geothermal 说的是地球内部的热。",
            true,
            [
                new("thermometer", "thermo-（温度）＋ -meter（测量仪器）", "温度计"),
                new("geothermal", "geo-（地球）＋ therm（热）＋ -al", "地热的"),
                new("thermostat", "thermo-（温度）＋ stat（使保持）", "恒温器；温控器")
            ]),
        new("root-onym", "root", "希腊构词成分", "onym", "onym", ["onym", "-onym"], "词根",
            "名字；名称；词",
            "pseudonym 是化名，homonym 指发音或拼写相同而意思不同的词。",
            true,
            [
                new("pseudonym", "pseud-（假的）＋ onym（名字）", "笔名；化名"),
                new("homonym", "hom-（相同）＋ onym（名字、词）", "同形或同音异义词"),
                new("toponym", "top-（地方）＋ onym（名字）", "地名")
            ]),
        new("root-loqu", "root", "高频核心词根", "loqu / locu / locut", "loqu", ["loqu", "locu", "locut"], "词根",
            "说话；言语",
            "看到 loqu，先想有人开口说话。loquacious 是说得多，soliloquy 是独自说。",
            false,
            [
                new("loquacious", "loqu（说）＋ -acious（有……倾向的）", "多话的"),
                new("soliloquy", "soli-（独自）＋ loqu（说）＋ -y", "独白"),
                new("interlocutor", "inter-（互相）＋ locut（说）＋ -or", "对话者")
            ]),
        new("root-tang", "root", "高频核心词根", "tang / tact / tig", "tang", ["tang", "tact", "tig"], "词根",
            "触碰；接触",
            "tangible 是摸得到的，tactile 和触觉有关，contiguous 形容边界彼此接触。",
            false,
            [
                new("tangible", "tang（触碰）＋ -ible（可以……的）", "可触摸的；实在的"),
                new("tactile", "tact（接触）＋ -ile（……的）", "触觉的"),
                new("contiguous", "con-（一起）＋ tig（接触）＋ -uous", "毗邻的")
            ]),
        new("root-volv", "root", "高频核心词根", "volv / volut", "volv", ["volv", "volu", "volut"], "词根",
            "卷；转动",
            "用 revolve 的转圈来记。evolve 原有展开的意思，现常表示逐步发展或演化。",
            false,
            [
                new("revolve", "re-（再、回）＋ volv（转）＋ -e", "旋转；绕转"),
                new("evolve", "e-（向外）＋ volv（卷）＋ -e", "演化；逐步发展"),
                new("convolution", "con-（一起）＋ volut（卷）＋ -ion", "盘绕；卷积")
            ]),
        new("root-metr", "root", "希腊构词成分", "metr / -meter / -metry", "metr", ["metr", "-meter", "-metry"], "词根",
            "测量",
            "-meter 常指仪器，-metry 常指测量过程或方法。thermometer 是仪器，photometry 是测光。",
            true,
            [
                new("thermometer", "thermo-（温度）＋ -meter（仪器）", "温度计"),
                new("perimeter", "peri-（周围）＋ -meter（测量）", "周长；外围"),
                new("photometry", "photo-（光）＋ -metry（测量）", "光度测量")
            ]),
        new("root-lingu", "root", "高频核心词根", "lingu", "lingu", ["lingu"], "词根",
            "舌；语言",
            "从 bilingual 想到会两种语言。把 bi- 换成 multi-，就得到 multilingual。",
            true,
            [
                new("bilingual", "bi-（两）＋ lingu（语言）＋ -al", "双语的"),
                new("multilingual", "multi-（多）＋ lingu（语言）＋ -al", "多语种的"),
                new("lingual", "lingu（舌、语言）＋ -al", "舌的；语言的")
            ]),
        new("pre-meta", "prefix", "位置与方向", "meta-", "meta-", ["meta-"], "前缀",
            "改变、超越；关于同类对象本身",
            "metamorphosis 中是形态改变，metadata 中表示描述数据本身的信息。",
            true,
            [
                new("metadata", "meta-（关于数据本身）＋ data（数据）", "元数据"),
                new("metamorphosis", "meta-（改变）＋ morph（形态）＋ -osis", "蜕变")
            ]),
        new("suf-ese", "suffix", "名词后缀", "-ese", "-ese", ["-ese"], "名词或形容词后缀",
            "某地的人、语言或某领域的行话",
            "用 Japanese 记语言和所属地，用 journalese 记专业写作里特有的套语。",
            true,
            [
                new("Japanese", "Japan（日本）＋ -ese", "日语；日本的；日本人"),
                new("journalese", "journal（期刊、新闻业）＋ -ese（行话）", "新闻行话")
            ]),
        new("suf-oid", "suffix", "名词或形容词后缀", "-oid", "-oid", ["-oid"], "名词或形容词后缀",
            "类似……的；呈……形态的物体",
            "先辨认前面的参照物。humanoid 是像人的，spheroid 是近似球形的物体。",
            false,
            [
                new("humanoid", "human（人）＋ -oid（类似……）", "类人的；类人形物体"),
                new("spheroid", "spher(e)（球）＋ -oid（类似……）", "球状体")
            ]),
        new("root-pagin", "root", "阅读与出版", "pagin", "pagin", ["pagin"], "词根",
            "页；书的页面",
            "知道 page 表示页之后，再认书面词干 pagin。paginate 是给页面编排页码或分页。",
            false,
            [
                new("paginate", "pagin（页）＋ -ate", "分页；编页码"),
                new("pagination", "pagin（页）＋ -ation", "分页；页码编排")
            ]),
        new("root-biblio", "root", "阅读与出版", "biblio-", "biblio-", ["biblio", "biblio-"], "词根",
            "书；书籍",
            "看到 biblio 先想到书籍。bibliography 记录书目，bibliophile 指爱书的人。",
            true,
            [
                new("bibliography", "biblio-（书）＋ -graphy（记录）", "书目；参考文献"),
                new("bibliophile", "biblio-（书）＋ -phile（爱好者）", "爱书人"),
                new("bibliographic", "biblio-（书）＋ graph（记录）＋ -ic", "书目的")
            ]),
        new("root-photo", "root", "新闻与媒体", "photo-", "photo-", ["photo", "photo-"], "词根",
            "光；照片；摄影",
            "photograph 用光记录图像，photojournalist 用照片报道新闻。先知道「光」，再记摄影语境。",
            true,
            [
                new("photograph", "photo-（光）＋ graph（记录）", "照片；拍照"),
                new("photojournalist", "photo-（摄影）＋ journal（新闻）＋ -ist", "摄影记者"),
                new("photometry", "photo-（光）＋ -metry（测量）", "光度测量")
            ]),
        new("root-tribut", "root", "阅读与出版", "tribut", "tribut", ["tribut", "tribute"], "词根",
            "给予；分配；归属",
            "contribute 是出一份力，attribute 是把事物归给某一来源。新闻报道的 attribution 常指注明来源。",
            true,
            [
                new("contribute", "con-（一起）＋ tribut（给予）＋ -e", "贡献；投稿"),
                new("attribute", "at-（向）＋ tribut（归给）＋ -e", "归因于；归属于"),
                new("attribution", "at-（向）＋ tribut（归给）＋ -ion", "归属；来源标注")
            ]),
        new("root-semin", "root", "新闻与媒体", "semin", "semin", ["semin"], "词根",
            "种子；播撒",
            "把信息想象成种子。disseminate 是向多处散播信息，seminal 常形容为后来的成果播下种子的事物。",
            false,
            [
                new("disseminate", "dis-（四处分开）＋ semin（种子）＋ -ate", "传播；散布"),
                new("seminal", "semin（种子）＋ -al", "有开创性的；种子的")
            ]),
        new("root-typ", "root", "阅读与出版", "typ / typo-", "typ", ["typ", "type", "typo-"], "词根",
            "印出的形状；字模；类型",
            "typography 里的 typo- 指印刷字形，常说的 a typo 则是打字错误。type 单用还可指类型。",
            false,
            [
                new("typography", "typo-（字形）＋ -graphy（呈现）", "字体排印"),
                new("typographic", "typo-（字形）＋ graph（呈现）＋ -ic", "排印的"),
                new("typify", "typ(e)（类型）＋ -ify（体现）", "是……的典型")
            ]),
        new("root-civ", "root", "社会与公民", "civ", "civ", ["civ"], "词根",
            "公民",
            "拉丁语 civis 指公民。civic duty 是公民义务，civil law 是民法；civil 形容言行时还指有礼貌的。",
            true,
            [
                new("civic", "civ（公民）＋ -ic（与……有关的）", "公民的；市政的"),
                new("civil", "civ（公民）＋ -il（……的）", "公民的；民事的；有礼貌的"),
                new("civilize", "civ ＋ -il ＋ -ize（使成为）", "使文明；使开化")
            ]),
        new("suf-il", "suffix", "形容词后缀", "-il / -ile", "-il", ["-il", "-ile"], "形容词后缀",
            "与……有关的；具有……性质或能力的",
            "拉丁语形容词词尾 -ilis 在英语中有 -il 和 -ile 两种拼写。civil 中的 -il 把「公民」变成「公民的」，fragile 中的 -ile 表示容易被打破。",
            false,
            [
                new("civil", "civ（公民）＋ -il", "公民的；民事的"),
                new("fragile", "frag（打破）＋ -ile", "易碎的"),
                new("mobile", "mob（移动）＋ -ile", "可移动的")
            ]),
        new("root-phas", "root", "表达与感知", "phas / phat", "phas", ["phas", "phat"], "词根",
            "显现、显示",
            "emphasis 指话里突出的重点。记 emphasize 时可先认出名词 emphasis，把 -is 换成 -ize；在同族的 emphatic 中，词干写作 emphat-。",
            false,
            [
                new("emphasis", "em-（在内）＋ phas（显现）＋ -is", "强调；重点"),
                new("emphasize", "em- ＋ phas ＋ -ize（使成为）", "强调；着重指出"),
                new("emphatic", "em- ＋ phat ＋ -ic（……的）", "语气强烈的；明确的")
            ]),
        new("root-thes", "root", "高频核心词根", "thes / thet", "thes", ["thes", "thet"], "词根",
            "放置、提出",
            "thesis 是摆出来供讨论的论点。synthesis 把几个部分放在一起，synthetic 则形容合成出来的东西。",
            false,
            [
                new("thesis", "thes（提出）＋ -is", "论点；论文"),
                new("synthesis", "syn-（一起）＋ thes ＋ -is", "综合；合成"),
                new("synthetic", "syn- ＋ thet（放置）＋ -ic", "合成的；人造的")
            ]),
        new("root-medic", "root", "高频核心词根", "medic", "medic", ["medic"], "词根",
            "治疗；医药",
            "medic 属于医药词族。medicate 是用药，medical 形容与医学或医疗有关的事物。",
            true,
            [
                new("medical", "medic（医药）＋ -al", "医学的；医疗的"),
                new("medicate", "medic（治疗）＋ -ate", "给……用药"),
                new("medication", "medic（医药）＋ -ation", "药物；药物治疗")
            ]),
        new("root-ann", "root", "程度与数量", "ann / enn", "ann", ["ann", "enn"], "词根",
            "年",
            "ann 和 enn 都是「年」：annual 是每年的，anniversary 是周年纪念日，millennium 是一千年（mill 千 ＋ enn 年）。",
            false,
            [
                new("annual", "ann（年）＋ -ual（……的）", "年度的；每年的"),
                new("annually", "ann（年）＋ -ual（……的）＋ -ly（……地）", "一年一次；每年"),
                new("millennium", "mill（千）＋ enn（年）＋ -ium（时期）", "一千年；太平盛世")
            ]),
        new("root-lect", "root", "高频核心词根", "lect", "lect", ["lect"], "词根",
            "挑选、读",
            "lect 是「挑选、读」：select 分开挑出来＝挑选，collect 挑到一起＝收集，lecture 原指「读给人听」＝讲座。",
            false,
            [
                new("collect", "col-（共同）＋ lect（挑选、读）", "收集；募捐"),
                new("elect", "e-（向外）＋ lect（挑选、读）", "选出的；当选的"),
                new("select", "se-（分开、离开）＋ lect（挑选、读）", "挑选；选拔")
            ]),
        new("root-rect", "root", "高频核心词根", "rect", "rect", ["rect"], "词根",
            "直、正",
            "rect 是「直、正」：correct 弄正＝改正，direct 笔直地＝直接的，rectangle 四角都「正」的图形＝长方形。",
            false,
            [
                new("correct", "cor-（加强）＋ rect（直、正）", "改正；正确的"),
                new("direct", "di-（完全）＋ rect（直、正）", "直接的；指导"),
                new("rectangle", "rect（直、正）＋ angle（角）", "长方形；矩形")
            ]),
        new("root-medi", "root", "位置与方向", "medi", "medi", ["medi"], "词根",
            "中间",
            "medi 是「中间」：medium 中等的，media 处在中间传话的＝媒体，immediate 中间没有隔着＝立即的。",
            false,
            [
                new("immediately", "im-（不）＋ medi（中间）＋ -ate（……的）＋ -ly（……地）", "立即；直接地"),
                new("media", "medi（居中、居间）＋ -a（拉丁语中性复数词尾）", "媒体；媒质"),
                new("medium", "medi（中间）＋ -um（词尾）", "中间的；半生熟的")
            ]),
        new("root-centr", "root", "位置与方向", "centr", "centr", ["centr"], "词根",
            "中心",
            "centr 就是 centre / center（中心）：central 中心的，concentrate 聚到中心＝集中，eccentric 偏离中心＝古怪的。",
            false,
            [
                new("central", "centr（中心）＋ -al（……的）", "中心的；主要的"),
                new("concentrate", "con-（一起）＋ centr（中心）＋ -ate（动词词尾）", "集中；专心"),
                new("eccentric", "ec-（向外）＋ centr（中心）＋ -ic（……的）", "古怪的；异乎寻常的")
            ]),
        new("root-soci", "root", "社会与公民", "soci", "soci", ["soci"], "词根",
            "同伴、群体",
            "soci 是「同伴、群体」：social 社会的，society 一群伙伴＝社会，associate 去和……做伴＝联系、交往。",
            false,
            [
                new("social", "soci（同伴、群体）＋ -al（……的）", "社会的；社交的"),
                new("society", "soci（伙伴）＋ -ety（集合、状态）", "社会；社团"),
                new("associate", "as-（向）＋ soci（伙伴）＋ -ate（动词词尾）", "联系；交往")
            ]),
        new("root-cord", "root", "表达与感知", "cord", "cord", ["cord"], "词根",
            "心",
            "cord 是「心」：accord 心向一处＝一致，discord 心分开＝不和，cordial 发自内心的＝热诚的。",
            false,
            [
                new("accord", "ac-（朝向）＋ cord（心）", "一致；符合"),
                new("record", "re-（回）＋ cord（心）", "记录；唱片"),
                new("cordial", "cord（心）＋ -ial（……的）", "热诚的；友好的")
            ]),
        new("root-just", "root", "社会与公民", "just", "just", ["just"], "词根",
            "恰当、正确",
            "just 是「公正、恰当」：justice 公正，justify 证明……是正当的，adjust 调整到恰当＝调节。",
            false,
            [
                new("justice", "just（公正的）＋ -ice（性质）", "正义；司法"),
                new("adjust", "ad-（使达到）＋ just（恰当、正确）", "调整；适应"),
                new("justify", "just（公正）＋ -ify（使）", "证明……正当")
            ]),
        new("root-opt", "root", "高频核心词根", "opt", "opt", ["opt"], "词根",
            "选择",
            "opt 是「选择」：option 选项，optional 可选的，adopt 选来归自己＝采用、收养。注意 optical（视觉的）里的 opt 是「眼」，属另一个来源。",
            false,
            [
                new("adopt", "ad-（朝向）＋ opt（选择）", "收养；采取"),
                new("optional", "opt（选择）＋ -ion（行为、过程或结果）＋ -al（与……有关的）", "可选择的"),
                new("option", "opt（选择）＋ -ion（行为、过程或结果）", "选择权；选项")
            ]),
        new("root-tect", "root", "高频核心词根", "tect", "tect", ["tect"], "词根",
            "覆盖",
            "tect 是「覆盖」：protect 在前面盖住＝保护，detect 把盖子揭开＝发现、侦查。",
            false,
            [
                new("protect", "pro-（在前）＋ tect（覆盖）", "保护；警戒"),
                new("detective", "de-（去掉）＋ tect（覆盖）＋ -ive（有……作用或倾向的）", "侦探"),
                new("protection", "pro-（在前）＋ tect（覆盖）＋ -ion（行为、过程或结果）", "保护；贸易保护措施")
            ]),
        new("root-ple", "root", "高频核心词根", "ple / plet", "ple", ["ple", "plet"], "词根",
            "填满",
            "ple / plet 是「填满」：complete 全部填满＝完成，complement 补满的东西＝补充，supplement 从下面补满＝补品。",
            false,
            [
                new("complete", "com-（完全）＋ ple（填满）＋ -te", "完成；完整的"),
                new("supplement", "sup-（从下、补上）＋ ple（填满）＋ -ment（事物）", "增补；补品"),
                new("complement", "com-（完全）＋ ple（填满）＋ -ment（事物）", "补充；补足物")
            ]),
        new("root-sens", "root", "表达与感知", "sens", "sens", ["sens"], "词根",
            "感觉",
            "sens 是「感觉」：sense 感觉，sensitive 敏感的，sensible 有感觉、懂分寸的＝明智的。",
            false,
            [
                new("sense", "sens（感觉）＋ -e", "感觉；意识"),
                new("sensitive", "sens（感觉）＋ -itive（有……倾向的）", "敏感的；易受影响的"),
                new("consensus", "con-（共同）＋ sens（感觉、意见）＋ -us（名词词尾）", "一致；共识")
            ]),
        new("root-gener", "root", "高频核心词根", "gener", "gener", ["gener"], "词根",
            "产生、种类",
            "gener 是「产生；种类」：generate 产生，generation 同一批出生的人＝一代人，general 涉及整个种类的＝总体的。",
            false,
            [
                new("generate", "gener（产生）＋ -ate（使）", "产生；引起"),
                new("generation", "gener（产生）＋ -ation（行为、结果）", "一代人；产生"),
                new("general", "gener（种类）＋ -al（……的）", "一般的；总体的")
            ]),
        new("root-leg", "root", "社会与公民", "leg", "leg", ["leg"], "词根",
            "法律",
            "leg 是「法律」：legal 合法的，illegal 不合法的，legislation 立法。leg 有时也表示「派遣」或「读」，看例词判断。",
            false,
            [
                new("legal", "leg（法律）＋ -al（……的）", "合法的；法律的"),
                new("illegal", "il-（不）＋ leg（法律）＋ -al（……的）", "非法的"),
                new("legalize", "leg（法律）＋ -al（……的）＋ -ize（使）", "使合法化")
            ]),
        new("root-liber", "root", "社会与公民", "liber", "liber", ["liber"], "词根",
            "自由",
            "liber 是「自由」：liberal 开明的、自由的，liberty 自由，liberate 使自由＝解放。",
            false,
            [
                new("liberty", "liber（自由）＋ -ty（性质、状态）", "自由；许可"),
                new("liberal", "liber（自由）＋ -al（……的）", "自由的；开明的"),
                new("liberate", "liber（自由）＋ -ate（使）", "解放；释放")
            ]),
        new("root-nat", "root", "高频核心词根", "nat", "nat", ["nat"], "词根",
            "出生",
            "nat 是「出生」：native 出生地的＝本地的，nation 同一出生的人群＝国家、民族，nature 生来就有的＝自然、本性。",
            false,
            [
                new("native", "nat（出生）＋ -ive（……的）", "本地的；本国的"),
                new("nation", "nat（出生）＋ -ion（集合、状态）", "国家；民族"),
                new("nature", "nat（出生）＋ -ure（状态、性质）", "自然；本性")
            ]),
        new("root-serv", "root", "高频核心词根", "serv", "serv", ["serv"], "词根",
            "服务、侍奉",
            "serv 是「服务、侍奉；守护」：servant 仆人，service 服务，observe 一直守着看＝观察、遵守。",
            false,
            [
                new("servant", "serv（服务、侍奉）＋ -ant（人）", "仆人；公务员"),
                new("service", "serv（服务）＋ -ice（名词词尾）", "服务；服役"),
                new("observe", "ob-（朝向）＋ serv（留意、守）＋ -e", "观察；遵守")
            ]),
        new("root-flu", "root", "高频核心词根", "flu", "flu", ["flu"], "词根",
            "流",
            "flu 是「流」：fluent 说话像流水＝流利的，fluid 流体，influence 流进去＝影响。",
            false,
            [
                new("influence", "in-（向内）＋ flu（流）＋ -ence（作用）", "影响；感染"),
                new("fluent", "flu（流）＋ -ent（……的）", "流畅的；液态的"),
                new("fluency", "flu（流）＋ -ency（状态）", "流畅")
            ]),
        new("root-memor", "root", "表达与感知", "memor", "memor", ["memor"], "词根",
            "记忆",
            "memor 是「记忆」：memory 记忆，memorize 记住，memorial 用来纪念的＝纪念碑。",
            false,
            [
                new("memory", "memor（记忆）＋ -y（名词或形容词词尾）", "记忆；回忆"),
                new("memorial", "memor(y→i)（记忆、纪念）＋ -al（与……有关的）", "纪念物；纪念碑"),
                new("memorize", "memor（记忆）＋ -ize（使、进行）", "记住；记忆")
            ]),
        new("root-sequ", "root", "方向与时间", "sequ / secut", "sequ", ["sequ", "secut"], "词根",
            "跟随",
            "sequ / secut 是「跟随」：sequence 一个跟一个＝顺序，consequence 随之而来的＝后果，consecutive 一个接一个的＝连续的。",
            false,
            [
                new("sequence", "sequ（跟随）＋ -ence（状态）", "顺序；序列"),
                new("consequence", "con-（一起）＋ sequ（跟随）＋ -ence（结果）", "结果；后果"),
                new("consecutive", "con-（一起）＋ secut（跟随）＋ -ive（……的）", "连续的")
            ]),
        new("root-sol", "root", "程度与数量", "sol", "sol", ["sol"], "词根",
            "单独的",
            "sol 是「单独、独自」：sole 唯一的，solitary 独自的，solo 独唱、单独表演。",
            false,
            [
                new("solitude", "sol（单独）＋ -itude（状态）", "孤独；独处"),
                new("solitary", "sol（单独）＋ -itary（……的）", "独自的；孤独的"),
                new("desolate", "de-（加强）＋ sol（单独的）＋ -ate（……的）", "荒凉的；孤寂的")
            ]),
        new("root-electr", "root", "高频核心词根", "electr", "electr", ["electr"], "词根",
            "电",
            "electr 是「电」：electric 电的，electricity 电力，electronic 电子的。",
            false,
            [
                new("electric", "electr（电）＋ -ic（……的）", "电的；导电的"),
                new("electronic", "electr（电）＋ -on（微粒）＋ -ic（与……有关的）", "电子的；电子学的"),
                new("electrical", "electr（电）＋ -ic（……的）＋ -al（与……有关的）", "用电的；与电有关的")
            ]),
        new("root-migr", "root", "方向与时间", "migr", "migr", ["migr"], "词根",
            "迁移",
            "migr 是「迁移」：migrate 迁徙，immigrant 迁进来的人＝移民，emigrate 迁出去＝移居外国。",
            false,
            [
                new("migrate", "migr（迁移）＋ -ate（动词词尾）", "迁移；移居"),
                new("immigrant", "im-（向内）＋ migr（迁移）＋ -ant（人）", "移民"),
                new("immigration", "im-（向内）＋ migr（迁移）＋ -ation（行为）", "移民；移居入境")
            ]),
        new("root-path", "root", "表达与感知", "path", "path", ["path"], "词根",
            "感受、痛苦",
            "path 在构词里是「感受、痛苦」：sympathy 共同感受＝同情，apathy 没有感受＝冷漠，pathetic 引起痛苦感受的＝可怜的。",
            false,
            [
                new("sympathize", "sym-（共同）＋ path（感受）＋ -ize（进行）", "同情"),
                new("sympathetic", "sym-（共同）＋ path（感受、痛苦）＋ -etic（……的）", "表示同情的；赞同的"),
                new("pathetic", "path（感受、痛苦）＋ -etic（引起……的）", "可怜的；感伤的")
            ]),
        new("root-nov", "root", "方向与时间", "nov", "nov", ["nov"], "词根",
            "新",
            "nov 是「新」：novel 新奇的；小说，novelty 新鲜事物，innovate 引入新东西＝创新。",
            false,
            [
                new("novel", "nov（新）＋ -el", "新奇的；小说"),
                new("innovate", "in-（进入）＋ nov（新）＋ -ate（使）", "创新；革新"),
                new("renovation", "re-（重新）＋ nov（新）＋ -ation（行为）", "翻新；修复")
            ]),
        new("root-mechan", "root", "高频核心词根", "mechan", "mechan", ["mechan"], "词根",
            "机械、工具",
            "mechan 是「机械」：machine 的近亲。mechanic 机修工，mechanical 机械的，mechanism 机制、机械装置。",
            false,
            [
                new("mechanic", "mechan（机械）＋ -ic（人）", "技工；机修工"),
                new("mechanical", "mechan（机械）＋ -ical（……的）", "机械的；呆板的"),
                new("mechanism", "mechan（机械）＋ -ism（体系）", "机制；机械装置")
            ]),
        new("root-terr", "root", "位置与方向", "terr", "terr", ["terr"], "词根",
            "土地",
            "terr 是「土地」：territory 领土，terrain 地形，Mediterranean 在陆地中间的海＝地中海。注意 terrible、terror 里的 terr 是「恐惧」，属另一个来源。",
            false,
            [
                new("territory", "terr（土地）＋ -itory（场所）", "领土；领域"),
                new("terrain", "terr（土地）＋ -ain（区域）", "地形；地带"),
                new("Mediterranean", "medi（中间）＋ terr（土地）＋ -anean（……的）", "地中海（的）")
            ]),
        new("root-norm", "root", "社会与公民", "norm", "norm", ["norm"], "词根",
            "标准",
            "norm 是「标准、规范」：normal 合乎标准的＝正常的，abnormal 偏离标准的＝反常的，enormous 超出标准的＝巨大的。",
            false,
            [
                new("normal", "norm（标准）＋ -al（……的）", "正常的；正规的"),
                new("abnormal", "ab-（偏离）＋ norm（标准）＋ -al（……的）", "反常的；不正常的"),
                new("enormous", "e-（超出）＋ norm（标准）＋ -ous（……的）", "巨大的")
            ]),
        new("root-apt", "root", "高频核心词根", "apt", "apt", ["apt"], "词根",
            "适合",
            "apt 是「适合」：adapt 使适合＝适应，aptitude 适合做某事的能力＝天资。",
            false,
            [
                new("adapt", "ad-（向）＋ apt（适合）", "使适应；改编"),
                new("adaptation", "ad-（向）＋ apt（适合）＋ -ation（行为、过程或结果）", "改编；改编成的作品"),
                new("aptitude", "apt（适合）＋ -itude（性质、状态）", "天资；天生的才能")
            ]),
        new("root-equ", "root", "程度与数量", "equ", "equ", ["equ"], "词根",
            "相等",
            "equ 是「相等」：equal 相等的，equality 平等，equation 两边相等的式子＝方程。",
            false,
            [
                new("equal", "equ（相等）＋ -al（相关的）", "相等的；胜任的"),
                new("equality", "equ（相等）＋ -al（相关的）＋ -ity（性质、程度）", "平等；相等"),
                new("adequate", "ad-（向、达到）＋ equ（相等）＋ -ate（形容词词尾）", "适当的；胜任的")
            ]),
        new("root-spir", "root", "表达与感知", "spir", "spir", ["spir"], "词根",
            "呼吸",
            "spir 是「呼吸、气息」：inspire 吸进灵气＝激励，spirit 气息＝精神，expire 呼出最后一口气＝到期。",
            false,
            [
                new("spirit", "spir（呼吸）＋ -it", "精神；心灵"),
                new("inspire", "in-（向内）＋ spir（呼吸）＋ -e", "鼓舞；激发"),
                new("inspiration", "in-（向内）＋ spir（呼吸）＋ -ation（行为、结果）", "灵感；鼓舞")
            ]),
        new("root-cit", "root", "表达与感知", "cit", "cit", ["cit"], "词根",
            "唤起",
            "cit 是「唤起、引起」：excite 唤出来＝使兴奋，recite 重新唤起＝背诵，cite 唤来作证＝引用。",
            false,
            [
                new("excite", "ex-（向外）＋ cit（唤起）＋ -e", "使兴奋；激起"),
                new("recite", "re-（再）＋ cit（唤起）＋ -e", "背诵；朗诵"),
                new("excitement", "ex-（向外）＋ cit（唤起）＋ -e ＋ -ment（状态）", "兴奋；激动")
            ]),
        new("root-mod", "root", "程度与数量", "mod", "mod", ["mod"], "词根",
            "尺度、方式",
            "mod 是「尺度、方式」：model 样板、模型，modest 有分寸的＝谦虚的，modify 按尺度调整＝修改。",
            false,
            [
                new("modest", "mod（尺度、分寸）＋ -est（形容词词尾）", "谦虚的；适度的"),
                new("modify", "mod（尺度、方式）＋ -ify（使）", "修改；更改"),
                new("module", "mod（尺度、标准）＋ -ule（小）", "单元；舱")
            ]),
        new("root-fus", "root", "高频核心词根", "fus", "fus", ["fus"], "词根",
            "倾泻、熔化",
            "fus 是「倒、流；熔化」：confuse 倒在一起＝使困惑，refuse 倒回去＝拒绝，fusion 熔合。",
            false,
            [
                new("confuse", "con-（一起）＋ fus（倾泻）＋ -e", "使困惑；混淆"),
                new("refuse", "re-（向回）＋ fus（倾泻）＋ -e", "拒绝"),
                new("confusion", "con-（一起）＋ fus（倾泻）＋ -ion（行为、状态）", "困惑；混乱")
            ]),
        new("root-gest", "root", "高频核心词根", "gest", "gest", ["gest"], "词根",
            "带、处理",
            "gest 是「带、运送」：suggest 从下面带出想法＝建议，digest 把食物分开运走＝消化，congestion 带到一起堵住＝拥堵。",
            false,
            [
                new("suggest", "sug-（从下面）＋ gest（带、提出）", "提议；启发"),
                new("suggestion", "sug-（从下面）＋ gest（带、提出）＋ -ion（行为、过程或结果）", "建议；意见"),
                new("digest", "di-（分开）＋ gest（带、处理）", "消化；吸收")
            ]),
        new("root-grat", "root", "表达与感知", "grat", "grat", ["grat"], "词根",
            "感激、愉快",
            "grat 是「感激、使愉快」：grateful 感激的，gratitude 感激之情，congratulate 一起表示高兴＝祝贺。",
            false,
            [
                new("grateful", "grat(e)（感激）＋ -ful（充满……的）", "感激的"),
                new("gratitude", "grat（感激）＋ -itude（状态）", "感激之情"),
                new("congratulate", "con-（共同）＋ grat（愉快）＋ -ulate（动词词尾）", "祝贺")
            ]),
        new("root-oper", "root", "高频核心词根", "oper", "oper", ["oper"], "词根",
            "工作",
            "oper 是「工作、运作」：operate 操作、运转，operation 手术、运作，cooperate 一起工作＝合作。",
            false,
            [
                new("operate", "oper（工作）＋ -ate（动词词尾）", "操作；动手术"),
                new("operation", "oper（工作）＋ -ation（行为）", "操作；手术"),
                new("cooperate", "co-（共同）＋ oper（工作）＋ -ate（动词词尾）", "合作；协作")
            ]),
        new("root-ordin", "root", "高频核心词根", "ordin", "ordin", ["ordin"], "词根",
            "顺序、等级",
            "ordin 是「顺序、等级」：ordinary 按常规顺序的＝普通的，coordinate 排在同一等级＝协调，subordinate 等级在下的＝下属。",
            false,
            [
                new("ordinary", "ordin（顺序、等级）＋ -ary（……的）", "普通的；平常的"),
                new("coordinate", "co-（共同）＋ ordin（顺序、等级）＋ -ate（动词词尾）", "协调；使配合"),
                new("subordinate", "sub-（在下）＋ ordin（等级）＋ -ate（……的）", "下级的；下属")
            ]),
        new("root-crit", "root", "表达与感知", "crit", "crit", ["crit"], "词根",
            "判断",
            "crit 是「判断、分辨」：critic 评论家，critical 关键的、批判的，criticize 批评。",
            false,
            [
                new("critic", "crit（判断）＋ -ic（人）", "批评家；评论家"),
                new("critical", "crit（判断）＋ -ical（……的）", "关键的；批判的"),
                new("criticize", "crit（判断）＋ -ic ＋ -ize（使）", "批评；评论")
            ]),
        new("root-domin", "root", "社会与公民", "domin", "domin", ["domin"], "词根",
            "掌控、主人",
            "domin 是「主人、掌控」：dominate 支配，dominant 占主导的，predominant 占优势的。",
            false,
            [
                new("dominate", "domin（掌控、主人）＋ -ate（动词或形容词词尾）", "支配；控制"),
                new("dominant", "domin（掌控、主人）＋ -ant（……的、相关的人）", "支配的；占优势的"),
                new("predominate", "pre-（在前）＋ domin（掌控、主人）＋ -ate（动词或形容词词尾）", "占支配地位")
            ]),
        new("root-cent", "root", "程度与数量", "cent", "cent", ["cent"], "词根",
            "百",
            "cent 是「百」：century 一百年＝世纪，percent 每一百＝百分之……，centimetre 百分之一米＝厘米。",
            false,
            [
                new("century", "cent（百）＋ -ury（集合、时期）", "世纪；一百分"),
                new("percent", "per-（贯穿、完全）＋ cent（百）", "百分比；百分数"),
                new("percentage", "per-（贯穿、完全）＋ cent（百）＋ -age（行为、集合或数量）", "百分比；比例")
            ]),
        new("root-loc", "root", "位置与方向", "loc", "loc", ["loc"], "词根",
            "地方",
            "loc 是「地方」：local 当地的，locate 找到位置＝定位，location 位置。",
            false,
            [
                new("local", "loc（地方）＋ -al（……的）", "当地的；本地的"),
                new("locate", "loc（地方）＋ -ate（动词词尾）", "定位；位于"),
                new("allocate", "al-（向）＋ loc（地方）＋ -ate（动词词尾）", "分配；拨出")
            ]),
        new("root-val", "root", "高频核心词根", "val", "val", ["val"], "词根",
            "价值、力量",
            "val 是「价值；强壮」：value 价值，valuable 有价值的，evaluate 估出价值＝评估，valid 有力的＝有效的。",
            false,
            [
                new("value", "val（价值）＋ -ue", "价值；重视"),
                new("evaluate", "e-（向外）＋ val（价值）＋ -uate（使）", "评价；估价"),
                new("valid", "val（力量）＋ -id（……的）", "有效的；正当的")
            ]),
        new("root-termin", "root", "方向与时间", "termin", "termin", ["termin"], "词根",
            "终点",
            "termin 是「终点、界限」：terminal 终点站，terminate 使终止，determine 定下界限＝决定。",
            false,
            [
                new("terminal", "termin（终点）＋ -al", "终点站；终端"),
                new("terminate", "termin（终点）＋ -ate（使）", "终止；结束"),
                new("determine", "de-（加强）＋ termin（界限）＋ -e", "决定；确定")
            ]),
        new("root-punct", "root", "高频核心词根", "punct", "punct", ["punct"], "词根",
            "点",
            "punct 是「点；刺」：punctual 准点的＝守时的，punctuation 加点的符号＝标点。",
            false,
            [
                new("punctual", "punct（点）＋ -ual（……的）", "准时的；守时的"),
                new("punctuate", "punct（点）＋ -uate（使）", "加标点；不时打断"),
                new("punctuation", "punct（点）＋ -uation（行为、结果）", "标点符号")
            ]),
        new("root-anim", "root", "表达与感知", "anim", "anim", ["anim"], "词根",
            "生命、气息",
            "anim 是「生命、气息」：animal 有生命的＝动物，animate 赋予生命＝使有生气，animation 动画。",
            false,
            [
                new("animal", "anim（生命）＋ -al", "动物"),
                new("animate", "anim（生命）＋ -ate（使）", "使有生气；有生命的"),
                new("animation", "anim（生命）＋ -ation（行为、结果）", "动画；活泼")
            ]),
        new("root-mand", "root", "社会与公民", "mand / mend", "mand", ["mand", "mend"], "词根",
            "命令",
            "mand 是「命令；托付」：command 命令，demand 要求，recommend 托付给人＝推荐。",
            false,
            [
                new("command", "com-（加强）＋ mand（命令）", "命令；指挥"),
                new("demand", "de-（加强）＋ mand（命令）", "要求；需要"),
                new("recommend", "re-（加强）＋ com-（共同）＋ mend（托付）", "推荐；建议")
            ]),
        new("root-sci", "root", "表达与感知", "sci", "sci", ["sci"], "词根",
            "知道",
            "sci 是「知道」：science 知识＝科学，conscious 知道的＝意识到的，conscience 内心知道对错＝良心。",
            false,
            [
                new("science", "sci（知道、认识）＋ -ence（知识、体系）", "科学；理科"),
                new("conscious", "con-（清楚、完全）＋ sci（知道）＋ -ous（有……性质的）", "意识到的"),
                new("consciousness", "con-（清楚、完全）＋ sci（知道）＋ -ous（有……性质的）＋ -ness（性质、状态）", "意识；知觉")
            ]),
        new("root-fund", "root", "高频核心词根", "fund / found", "fund", ["fund", "found"], "词根",
            "底部、基础",
            "fund 是「底部、基础」：fundamental 基础的，found 打下基础＝建立，foundation 地基、基金会。",
            false,
            [
                new("fundamental", "fund（底部、基础）＋ -ament ＋ -al（……的）", "基本的；根本的"),
                new("foundation", "found（基础）＋ -ation（行为、结果）", "基础；地基；基金会"),
                new("found", "found（打下基础）", "建立；创办")
            ]),
        new("root-prim", "root", "程度与数量", "prim", "prim", ["prim"], "词根",
            "第一、最初",
            "prim 是「第一、最初」：primary 首要的、初级的，prime 首要的，primitive 最初的＝原始的。",
            false,
            [
                new("primary", "prim(e)（第一、最初）＋ -ary（与……有关的）", "主要的；初级的"),
                new("primitive", "prim（最初）＋ -itive（……的）", "原始的；简陋的"),
                new("prime", "prim（第一、最初）＋ -e（拼写词尾）", "基本的；最好的")
            ]),
        new("root-popul", "root", "社会与公民", "popul", "popul", ["popul"], "词根",
            "人民、大众",
            "popul 是「人民」：popular 受大众喜爱的，population 人口，populous 人口多的。",
            false,
            [
                new("popular", "popul（人民、大众）＋ -ar（与……有关的）", "流行的；受欢迎的"),
                new("population", "popul（人民）＋ -ate（动词词尾）", "人口；居民"),
                new("popularity", "popul（人民、大众）＋ -ar（与……有关的）＋ -ity（性质、程度）", "普遍；受欢迎")
            ]),
        new("root-techn", "root", "高频核心词根", "techn", "techn", ["techn"], "词根",
            "技艺",
            "techn 是「技艺、技术」：technique 技巧，technical 技术的，technology 技术学＝科技。",
            false,
            [
                new("technology", "techn（技术）＋ -ology（学科）", "科技；工艺"),
                new("technique", "techn（技艺）＋ -ique（名词词尾）", "技术；技巧"),
                new("technical", "techn（技艺）＋ -ical（……的）", "技术的；专业的")
            ]),
        new("root-mut", "root", "方向与时间", "mut", "mut", ["mut"], "词根",
            "改变、交换",
            "mut 是「改变、交换」：mutual 相互交换的＝相互的，commute 往返交换地点＝通勤，mutation 突变。",
            false,
            [
                new("mutual", "mut（交换）＋ -ual（……的）", "相互的；共同的"),
                new("commute", "com-（加强）＋ mut（改变、交换）＋ -e", "通勤；折算"),
                new("mutation", "mut（改变）＋ -ation（行为、结果）", "突变；变化")
            ]),
        new("root-simil", "root", "程度与数量", "simil / simul", "simil", ["simil", "simul"], "词根",
            "相似",
            "simil / simul 是「相似、同样」：similar 相似的，similarity 相似之处，simulate 模仿得相似＝模拟。",
            false,
            [
                new("similar", "simil（相似）＋ -ar（……的）", "相似的"),
                new("assimilate", "as-（向）＋ simil（相似）＋ -ate（使）", "吸收；同化"),
                new("simulate", "simul（相似）＋ -ate（使）", "模拟；假装")
            ]),
        new("root-clar", "root", "表达与感知", "clar", "clar", ["clar"], "词根",
            "清楚",
            "clar 是「清楚」：clarify 弄清楚＝澄清，declare 公开说清楚＝宣布，clarity 清晰。",
            false,
            [
                new("clarify", "clar（清楚）＋ -ify（使）", "澄清；阐明"),
                new("declare", "de-（加强）＋ clar（清楚）＋ -e", "宣布；声明"),
                new("clarity", "clar（清楚）＋ -ity（性质）", "清晰；明确")
            ]),
        new("root-cert", "root", "表达与感知", "cert", "cert", ["cert"], "词根",
            "确定",
            "cert 是「确定」：certain 确定的，certify 证实，certificate 证明书。",
            false,
            [
                new("certain", "cert（确定）＋ -ain", "确定的；某个"),
                new("certify", "cert（确定）＋ -ify（使）", "证明；证实"),
                new("certificate", "cert（确定）＋ -ific（使）＋ -ate（名词词尾）", "证明书；证书")
            ]),
        new("root-jur", "root", "社会与公民", "jur", "jur", ["jur"], "词根",
            "法律、宣誓",
            "jur 是「法律、发誓」：jury 宣过誓的审判团＝陪审团，injure 违背法理地对待＝伤害，justice 也来自同一家族。",
            false,
            [
                new("injure", "in-（不、违反）＋ jur（法律）＋ -e（词尾）", "伤害"),
                new("injury", "in-（不、违反）＋ jur（权利、法律）＋ -y（结果、状态）", "伤害；受伤处"),
                new("jury", "jur（法律）＋ -y（名词或形容词词尾）", "陪审团；评判委员会")
            ]),
        new("root-magn", "root", "程度与数量", "magn", "magn", ["magn"], "词根",
            "大",
            "magn 是「大」：magnify 放大，magnificent 宏伟的，magnitude 大小、规模。",
            false,
            [
                new("magnificent", "magn（大）＋ fic（做）＋ -ent（……的）", "壮丽的；宏伟的"),
                new("magnify", "magn（大）＋ -ify（使成为）", "放大；赞美"),
                new("magnitude", "magn（大）＋ -itude（程度）", "巨大；重要性")
            ]),
        new("root-dur", "root", "方向与时间", "dur", "dur", ["dur"], "词根",
            "持续、持久",
            "dur 是「持续、坚硬」：during 在……持续期间，durable 耐用的，endure 坚持住＝忍受。",
            false,
            [
                new("during", "dur（持续）＋ -ing（构成介词）", "在…的时候"),
                new("endure", "en-（使、保持）＋ dur（硬、持久）＋ -e（词尾）", "忍耐；容忍"),
                new("durable", "dur（持续、坚硬）＋ -able（能够……的）", "耐用的")
            ]),
        new("root-tort", "root", "高频核心词根", "tort", "tort", ["tort"], "词根",
            "扭",
            "tort 是「扭」：distort 扭歪＝歪曲，torture 扭打折磨＝酷刑，retort 把话扭回去＝反驳。",
            false,
            [
                new("torture", "tort（扭）＋ -ure（行为、结果）", "折磨；拷问"),
                new("retort", "re-（向回、再次）＋ tort（扭转）", "反驳；曲颈瓶"),
                new("distort", "dis-（分开、偏离）＋ tort（扭）", "扭曲；曲解")
            ]),
        new("root-turb", "root", "高频核心词根", "turb", "turb", ["turb"], "词根",
            "搅动",
            "turb 是「搅动、扰乱」：disturb 打扰，turbulent 动荡的，disturbance 骚乱。",
            false,
            [
                new("disturb", "dis-（分开、打乱）＋ turb（搅动）", "打扰；妨碍"),
                new("turbine", "turb（旋转、搅动）＋ -ine（相关的）", "涡轮；涡轮机"),
                new("turbulent", "turb（搅动、混乱）＋ -ulent（充满……的）", "骚动的；骚乱的")
            ]),
        new("root-greg", "root", "社会与公民", "greg", "greg", ["greg"], "词根",
            "群",
            "greg 是「群」：aggregate 聚成一群＝总计，segregate 从群里分开＝隔离，congregate 聚集。",
            false,
            [
                new("segregate", "se-（分开）＋ greg（群）＋ -ate（动词词尾）", "隔离；分开"),
                new("aggregate", "ag-（向）＋ greg（群）＋ -ate（动词词尾）", "总计；聚集"),
                new("congregate", "con-（一起）＋ greg（群）＋ -ate（动词词尾）", "聚集；集合")
            ]),
        new("root-radi", "root", "高频核心词根", "radi", "radi", ["radi"], "词根",
            "光线、辐射",
            "radi 是「光线、辐射」：radiate 放射，radiation 辐射，radio 靠电波辐射传播＝无线电。",
            false,
            [
                new("radio", "radi（射线、辐射）＋ -o", "无线电；收音机"),
                new("radiate", "radi（光线）＋ -ate（动词词尾）", "辐射；散发"),
                new("radiation", "radi（光线）＋ -ation（行为、结果）", "辐射；放射")
            ]),
        new("root-regul", "root", "社会与公民", "regul", "regul", ["regul"], "词根",
            "规则",
            "regul 是「规则、标尺」：regular 有规律的，regulate 用规则管理＝调节，regulation 规章。",
            false,
            [
                new("regular", "regul（规则）＋ -ar（……的）", "有规律的；定期的"),
                new("regulate", "regul（规则）＋ -ate（使）", "调节；管理"),
                new("regulation", "regul（规则）＋ -ation（行为、结果）", "规章；管理")
            ]),
        new("root-firm", "root", "表达与感知", "firm", "firm", ["firm"], "词根",
            "牢固",
            "firm 是「牢固、坚定」：confirm 使牢固＝确认，affirm 坚定地说＝断言，infirm 不牢固的＝体弱的。",
            false,
            [
                new("firmly", "firm（牢固）＋ -ly（……地）", "坚定地；坚固地"),
                new("confirm", "con-（完全、加强）＋ firm（牢固）", "确认；批准"),
                new("affirm", "af-（加强）＋ firm（牢固）", "断言；肯定")
            ]),
        new("root-fort", "root", "程度与数量", "fort", "fort", ["fort"], "词根",
            "力量",
            "fort 是「力量、强」：effort 使出力量＝努力，comfort 一起给力量＝安慰，fortify 加强。",
            false,
            [
                new("effort", "ef-（向外）＋ fort（力量）", "努力；尝试"),
                new("comfort", "com-（加强）＋ fort（力量）", "安慰；舒适"),
                new("fortify", "fort（强）＋ -ify（使）", "加强；增强")
            ]),
        new("root-vari", "root", "方向与时间", "vari", "vari", ["vari"], "词根",
            "变化、不同",
            "vari 是「变化、不同」：vary 变化，various 各种各样的，variety 多样性。",
            false,
            [
                new("variety", "vari（不同）＋ -ety（状态、集合）", "种类；多样"),
                new("various", "vari（变化、不同）＋ -ous（……的）", "各种各样的；多方面的"),
                new("invariably", "in-（不）＋ vari（变化）＋ -ably（以……方式）", "不变地；总是")
            ]),
        new("root-nomin", "root", "社会与公民", "nomin", "nomin", ["nomin"], "词根",
            "名字",
            "nomin 是「名字」：nominate 提名，nomination 提名，nominal 名义上的。",
            false,
            [
                new("nominal", "nomin（名字）＋ -al（相关的）", "名义上的；有名无实的"),
                new("nominate", "nomin（名字）＋ -ate（动词或形容词词尾）", "提名；任命"),
                new("nominee", "nomin（名字、提名）＋ -ee（接受行为的人）", "被任命者；被提名的人")
            ]),
        new("root-patr", "root", "社会与公民", "patr", "patr", ["patr"], "词根",
            "父亲、祖国",
            "patr 是「父亲；祖国」：patriot 爱国者，patron 像父亲一样的支持者＝赞助人，patriotic 爱国的。",
            false,
            [
                new("patriot", "patr（祖国）＋ -iot（人）", "爱国者"),
                new("patron", "patr（父亲）＋ -on（人）", "赞助人；老主顾"),
                new("patronage", "patr（父亲）＋ -on（人）＋ -age（行为）", "赞助；光顾")
            ]),
        new("pre-ob", "prefix", "位置与方向", "ob- / oc- / of- / op-", "ob-", ["ob-", "oc-", "of-", "op-"], "前缀",
            "朝向、对着",
            "ob- 是「朝着、对着；反对」，会随后面的字母变成 oc- / of- / op-：object 扔向对面＝反对，obstacle 站在对面的东西＝障碍，oppose 放在对面＝反对。",
            false,
            [
                new("object", "ob-（对着）＋ ject（投掷）", "物体；反对"),
                new("obstacle", "ob-（对着）＋ st（站）＋ -acle（物）", "障碍；妨碍"),
                new("oppose", "op-（对着）＋ pose（放）", "反对；对抗")
            ]),
        new("pre-fore", "prefix", "方向与时间", "fore-", "fore-", ["fore-"], "前缀",
            "在前、预先",
            "fore- 就是 before 的「前」：forecast 预报，foresee 预见，forehead 头的前部＝额头。",
            false,
            [
                new("foresee", "fore-（在前、预先）＋ see（看见）", "预知；预见"),
                new("forecast", "fore-（预先、前面）＋ cast（预测）", "预报；预示"),
                new("forehead", "fore-（预先、前面）＋ head（最前的部分）", "前额")
            ]),
        new("pre-se", "prefix", "位置与方向", "se-", "se-", ["se-"], "前缀",
            "分开、离开",
            "se- 是「分开、离开」：separate 分开，select 分出来挑＝挑选，secure 离开忧虑＝安全的。",
            false,
            [
                new("separate", "se-（分开）＋ par（安排）＋ -ate（动词词尾）", "分开；分离的"),
                new("select", "se-（分开）＋ lect（挑选）", "挑选；选拔"),
                new("secure", "se-（离开）＋ cur（忧虑）＋ -e", "安全的；牢固的")
            ]),
        new("pre-para", "prefix", "位置与方向", "para-", "para-", ["para-"], "前缀",
            "在旁边",
            "para- 是「在旁边」：parallel 并排的＝平行的，paragraph 写在旁边的分段记号＝段落，paramedic 医护辅助人员。",
            false,
            [
                new("parallel", "para-（在旁）＋ allel（彼此、另一个）", "平行线；对比"),
                new("paragraph", "para-（在旁边）＋ graph（写、记号）", "段落；节"),
                new("paradox", "para-（旁边、异常）＋ dox（意见、信念）", "悖论；似非而是的论点")
            ]),
        new("pre-be", "prefix", "共同与数量", "be-", "be-", ["be-"], "动词前缀",
            "使、加强",
            "be- 能把名词、形容词变成动词或加强语气：little → belittle 贬低，friend → befriend 和……交朋友，ware（小心）→ beware 当心。",
            false,
            [
                new("believe", "be-（加强）＋ lieve（珍爱、看重）", "信任；料想"),
                new("beloved", "be-（加强）＋ loved（被爱的）", "心爱的；挚爱的"),
                new("beware", "be-（使、遍及）＋ ware（小心）", "当心")
            ]),
        new("pre-extra", "prefix", "位置与方向", "extra-", "extra-", ["extra-"], "前缀",
            "超出、在……之外",
            "extra- 是「超出、在……之外」：extraordinary 超出寻常的＝非凡的，extracurricular 课外的，extraterrestrial 地球之外的＝外星的。",
            false,
            [
                new("extraordinary", "extra-（超出）＋ ordinary（普通的）", "非凡的；特别的"),
                new("extravagant", "extra-（超出）＋ vag（游走）＋ -ant（……的）", "奢侈的；过度的"),
                new("extracurricular", "extra-（在……之外）＋ curricular（课程的）", "课外的")
            ]),
        new("pre-mono", "prefix", "共同与数量", "mono-", "mono-", ["mono-"], "前缀",
            "单一",
            "mono- 是「单一、独」：monopoly 独家出售＝垄断，monotonous 只有一个音调的＝单调的，monologue 独白。",
            false,
            [
                new("monopoly", "mono-（单独）＋ pol（卖）＋ -y（状态）", "垄断；专卖"),
                new("monotonous", "mono-（单一）＋ ton（音调）＋ -ous（……的）", "单调的；无变化的"),
                new("monologue", "mono-（单独）＋ logue（说话）", "独白")
            ]),
        new("pre-bio", "prefix", "希腊构词成分", "bio-", "bio-", ["bio-"], "前缀",
            "生命、生物",
            "bio- 是「生命、生物」：biology 生物学，biography 写一个人的一生＝传记，antibiotic 抗生素。",
            false,
            [
                new("biology", "bio-（生命、生物）＋ -logy（研究、学科）", "生物学；生物"),
                new("biography", "bio-（人生、生命）＋ -graphy（书写、记录）", "传记"),
                new("autobiography", "auto-（自己）＋ bio-（生命、人生）＋ -graphy（书写、记录）", "自传")
            ]),
        new("pre-dia", "prefix", "位置与方向", "dia-", "dia-", ["dia-"], "前缀",
            "穿过、之间",
            "dia- 是「穿过、在……之间」：dialogue 在两人之间说＝对话，diameter 穿过圆心量＝直径，diagnose 看穿病情＝诊断。",
            false,
            [
                new("dialogue", "dia-（之间）＋ logue（说话）", "对话；交流"),
                new("diameter", "dia-（穿过）＋ meter（测量）", "直径"),
                new("diagram", "dia-（穿过）＋ gram（写、画）", "图表；图解")
            ]),
        new("pre-an", "prefix", "否定与反向", "an- / a-（无）", "an-", ["an-"], "否定前缀",
            "无、不",
            "an- / a- 是希腊来源的「无、不」：anarchy 无政府状态，anonymous 无名的＝匿名的，atypical 不典型的。",
            false,
            [
                new("anarchy", "an-（无）＋ archy（统治）", "无政府状态；混乱"),
                new("anonymous", "an-（无）＋ onym（名字）＋ -ous（……的）", "匿名的；无名的"),
                new("atypical", "a-（不）＋ typical（典型的）", "非典型的")
            ]),
        new("pre-a", "prefix", "方向与时间", "a-（处于）", "a-", ["a-"], "前缀",
            "处于……状态",
            "a- 加在名词、动词前表示「处于……状态、在……上」：asleep 睡着的，alive 活着的，ahead 在前面，aboard 在船上。",
            false,
            [
                new("alive", "a-（处于……状态）＋ live（活）", "活着的；活泼的"),
                new("awake", "a-（处于、使进入）＋ wake（醒）", "觉醒；醒来"),
                new("asleep", "a-（处于）＋ sleep（睡眠）", "睡着的；麻木的")
            ]),
        new("pre-psycho", "prefix", "希腊构词成分", "psycho- / psych-", "psycho-", ["psycho-", "psych-"], "前缀",
            "心理",
            "psycho- 是「心理、精神」：psychology 心理学，psychologist 心理学家，psychiatrist 精神科医生。",
            false,
            [
                new("psychology", "psycho-（心理）＋ -logy（学科）", "心理学；心理"),
                new("psychological", "psycho-（心理）＋ log（研究）＋ -ical（……的）", "心理的；精神的"),
                new("psychologist", "psycho-（心理）＋ log（研究）＋ -ist（专家）", "心理学家")
            ]),
        new("pre-poly", "prefix", "共同与数量", "poly-", "poly-", ["poly-"], "前缀",
            "多",
            "poly- 是希腊来源的「多」：polygon 多边形，polysyllable 多音节词，polytechnic 多科技术的＝理工学院。",
            false,
            [
                new("polygon", "poly-（多）＋ gon（角）", "多边形"),
                new("polymer", "poly-（多）＋ mer（部分）", "聚合物"),
                new("polyglot", "poly-（多）＋ glot（语言）", "通晓多种语言的人")
            ]),
        new("pre-peri", "prefix", "位置与方向", "peri-", "peri-", ["peri-"], "前缀",
            "周围",
            "peri- 是「周围」：period 绕一圈的时间＝时期，perimeter 周长，periphery 周边。",
            false,
            [
                new("period", "peri-（周围）＋ od（路、行程）", "周期；时期"),
                new("periodic", "peri-（周围）＋ od（路、行程）＋ -ic（与……有关的）", "周期的"),
                new("perimeter", "peri-（周围）＋ -meter（测量）", "周边；周围")
            ]),
        new("pre-mal", "prefix", "否定与反向", "mal-", "mal-", ["mal-"], "否定前缀",
            "坏、不良",
            "mal- 是「坏、不良、错误」：malfunction 运转不良＝故障，malnutrition 营养不良，malicious 恶意的。",
            false,
            [
                new("malpractice", "mal-（坏、不当）＋ practice（执业、行为）", "玩忽职守"),
                new("maltreat", "mal-（不良、错误）＋ treat（对待）", "虐待；滥用"),
                new("malfunction", "mal-（不良、错误）＋ function（运转）", "故障；失灵")
            ]),
        new("pre-homo", "prefix", "共同与数量", "homo-", "homo-", ["homo-"], "前缀",
            "相同",
            "homo- 是「相同」：homogeneous 同种类的＝同质的，homonym 同形同音异义词。和「人」无关。",
            false,
            [
                new("homogeneous", "homo-（相同）＋ gene（种类）＋ -ous（……的）", "同性质的"),
                new("homograph", "homo-（相同）＋ graph（写）", "同形异义词"),
                new("homogenize", "homo-（相同）＋ gen（种类）＋ -ize（使）", "使类同；使…均质")
            ]),
        new("pre-equi", "prefix", "共同与数量", "equi-", "equi-", ["equi-"], "前缀",
            "相等",
            "equi- 是「相等」：equivalent 价值相等的＝等价的，equilibrium 平衡，equator 把地球分成相等两半的线＝赤道。",
            false,
            [
                new("equivalent", "equi-（相等）＋ val（价值、力量）＋ -ent（……的）", "等同的"),
                new("equilibrium", "equi-（相等）＋ libr（天平）＋ -ium（状态）", "平衡；平静"),
                new("equivocal", "equi-（相等）＋ voc（声音、说法）＋ -al（……的）", "模棱两可的；模糊的")
            ]),
        new("suf-ary", "suffix", "形容词后缀", "-ary", "-ary", ["-ary"], "形容词后缀",
            "与……有关的；相关的人或物",
            "-ary 多构成形容词「与……有关的」，也可表示人、物或场所：military 军事的，documentary 纪录的；纪录片，library 放书的地方＝图书馆。",
            false,
            [
                new("military", "milit（士兵）＋ -ary（与……有关的）", "adj. 军事的"),
                new("library", "libr（书）＋ -ary（场所）", "n. 图书馆"),
                new("primary", "prim（第一）＋ -ary（与……有关的）", "adj. 主要的；初级的")
            ]),
        new("suf-ory", "suffix", "形容词后缀", "-ory", "-ory", ["-ory"], "形容词后缀",
            "与……有关的；相关场所",
            "-ory 多构成形容词「与……有关的」，也可以是场所：satisfactory 令人满意的，compulsory 强制的，laboratory 实验室。",
            false,
            [
                new("factory", "fact（制作）＋ -ory（场所）", "n. 工厂"),
                new("laboratory", "laborat（工作）＋ -ory（场所）", "n. 实验室"),
                new("satisfactory", "satisfact（满足）＋ -ory（……的）", "adj. 令人满意的")
            ]),
        new("suf-ish", "suffix", "形容词后缀", "-ish", "-ish", ["-ish"], "形容词后缀",
            "像……的；有……特点的",
            "-ish 加在名词、形容词后表示「像……的、有点……的」：childish 孩子气的，selfish 自私的，reddish 微红的。国名后表示语言或民族：English、British。",
            false,
            [
                new("childish", "child（孩子）＋ -ish（像……的）", "adj. 孩子气的"),
                new("selfish", "self（自己）＋ -ish（有……特点的）", "adj. 自私的"),
                new("foolish", "fool（傻瓜）＋ -ish（像……的）", "adj. 愚蠢的")
            ]),
        new("suf-ian", "suffix", "名词后缀", "-ian", "-ian", ["-ian"], "名词后缀",
            "……的人；……的",
            "-ian 表示「……人；……的」：musician 音乐家，politician 政治家，Canadian 加拿大人；加拿大的。",
            false,
            [
                new("musician", "music（音乐）＋ -ian（……的人）", "n. 音乐家"),
                new("politician", "politic（政治的）＋ -ian（……的人）", "n. 政治家"),
                new("Italian", "Ital(y)（意大利）＋ -ian（……的；……人）", "adj. 意大利的；n. 意大利人")
            ]),
        new("suf-acy", "suffix", "名词后缀", "-acy", "-acy", ["-acy"], "名词后缀",
            "性质、状态",
            "-acy 把形容词变成名词，表示性质、状态：accurate → accuracy 准确性，private → privacy 隐私，democracy 民主。",
            false,
            [
                new("accuracy", "accur(ate)（准确的）＋ -acy（性质）", "n. 准确性"),
                new("privacy", "priv(ate)（私人的）＋ -acy（状态）", "n. 隐私；独处"),
                new("literacy", "liter（文字）＋ -acy（状态）", "n. 读写能力")
            ]),
        new("suf-ics", "suffix", "名词后缀", "-ics", "-ics", ["-ics"], "名词后缀",
            "学科、技术",
            "-ics 表示「学科、技术」，形式像复数但常作单数用：physics 物理学，economics 经济学，mathematics 数学。",
            false,
            [
                new("physics", "phys（自然）＋ -ics（学科）", "n. 物理学；物理现象"),
                new("mathematics", "mathemat（学习、知识）＋ -ics（学科）", "n. 数学"),
                new("politics", "polit（城市、公共事务）＋ -ics（活动、学科）", "n. 政治；政治活动")
            ]),
        new("suf-graphy", "suffix", "名词后缀", "-graphy", "-graphy", ["-graphy"], "名词后缀",
            "书写、记录",
            "-graphy 来自 graph（写、画），表示「书写、记录的学问或作品」：geography 描绘地球＝地理，photography 摄影，biography 传记。",
            false,
            [
                new("geography", "geo-（地球、土地）＋ -graphy（描绘、记录）", "n. 地理"),
                new("biography", "bio-（人生、生命）＋ -graphy（书写、记录）", "n. 传记"),
                new("autobiography", "auto-（自己）＋ bio-（生命、人生）＋ -graphy（书写、记录）", "n. 自传")
            ]),
        new("suf-some", "suffix", "形容词后缀", "-some", "-some", ["-some"], "形容词后缀",
            "引起……的；有……倾向的",
            "-some 构成形容词，表示「引起……的、有……倾向的」：troublesome 惹麻烦的，tiresome 令人厌倦的，handsome 原指好用的＝英俊的。",
            false,
            [
                new("awesome", "awe（敬畏）＋ -some（引起……的）", "adj. 令人敬畏的；令人惊叹的"),
                new("troublesome", "trouble（烦恼、麻烦）＋ -some（引起……的）", "adj. 令人烦恼的；讨厌的"),
                new("tiresome", "tire（使疲倦、使厌烦）＋ -some（引起……的）", "adj. 烦人的；令人讨厌的")
            ]),
        new("suf-th", "suffix", "名词后缀", "-th", "-th", ["-th"], "名词后缀",
            "性质、状态",
            "-th 把形容词或动词变成名词：grow → growth 增长，wide → width 宽度，true → truth 真相。也用于序数词：fourth、tenth。",
            false,
            [
                new("growth", "grow（生长）＋ -th（状态）", "n. 增长；发展"),
                new("width", "wid(e)（宽的）＋ -th（性质、度量）", "n. 宽度"),
                new("truth", "tru(e)（真实的）＋ -th（性质、状态）", "n. 真相；真理")
            ]),
        new("suf-ia", "suffix", "名词后缀", "-ia", "-ia", ["-ia"], "名词后缀",
            "状态；病症",
            "-ia 常见于学术和医学词，表示状态、病症或领域：insomnia 失眠，nostalgia 怀旧，media 媒体。",
            false,
            [
                new("insomnia", "in-（无）＋ somn（睡眠）＋ -ia（状态）", "n. 失眠症"),
                new("pneumonia", "pneumon（肺）＋ -ia（疾病）", "n. 肺炎"),
                new("nostalgia", "nost（回家）＋ alg（痛）＋ -ia（状态）", "n. 怀旧；乡愁")
            ]),
        new("suf-ar", "suffix", "形容词后缀", "-ar", "-ar", ["-ar"], "形容词后缀",
            "……的",
            "-ar 构成形容词「……的」：popular 大众的，similar 相似的，circular 圆形的。少数词里表示人：scholar 学者，liar 说谎者。",
            false,
            [
                new("popular", "popul（人民、大众）＋ -ar（与……有关的）", "adj. 流行的；受欢迎的"),
                new("similar", "simil（相似）＋ -ar（形容词词尾）", "adj. 相似的"),
                new("solar", "sol（太阳）＋ -ar（相关的）", "adj. 太阳的；日光的")
            ]),
        new("suf-et", "suffix", "名词后缀", "-et / -ette", "-et", ["-et", "-ette"], "名词后缀",
            "小",
            "-et / -ette 是「小」：pocket 小口袋，booklet 小册子，cigarette 小雪茄＝香烟。",
            false,
            [
                new("pocket", "pock（袋）＋ -et（小）", "n. 衣袋；口袋"),
                new("packet", "pack（包）＋ -et（小）", "n. 小包；数据包"),
                new("booklet", "book（书）＋ -let（小）", "n. 小册子")
            ]),
        new("suf-ess", "suffix", "名词后缀", "-ess", "-ess", ["-ess"], "名词后缀",
            "女性",
            "-ess 表示女性：actress 女演员，hostess 女主人，princess 公主，waitress 女服务员。",
            false,
            [
                new("actress", "act(o)r（演员）＋ -ess（女性）", "n. 女演员"),
                new("hostess", "host（主人）＋ -ess（女性）", "n. 女主人"),
                new("princess", "prince（王子）＋ -ess（女性）", "n. 公主；王妃")
            ]),
        new("suf-dom", "suffix", "名词后缀", "-dom", "-dom", ["-dom"], "名词后缀",
            "状态、领域",
            "-dom 表示「状态、身份、领域」：free → freedom 自由，wise → wisdom 智慧，king → kingdom 王国。",
            false,
            [
                new("wisdom", "wis(e)（明智的、慎虑的）＋ -dom（状态、领域）", "n. 智慧；明智"),
                new("freedom", "free（自由的）＋ -dom（状态、领域）", "n. 自由；直率"),
                new("kingdom", "king（国王、君主）＋ -dom（状态、领域）", "n. 王国；领域")
            ]),
        new("suf-eer", "suffix", "名词后缀", "-eer", "-eer", ["-eer"], "名词后缀",
            "从事……的人",
            "-eer 表示「从事……的人」：engineer 工程师，volunteer 志愿者，pioneer 先驱。",
            false,
            [
                new("engineer", "engine（机械）＋ -eer（专业人员）", "n. 工程师"),
                new("volunteer", "volunt（意愿）＋ -eer（人）", "n. 志愿者"),
                new("pioneer", "pion（步兵）＋ -eer（人）", "n. 先驱；开拓者")
            ]),
        new("suf-itude", "suffix", "名词后缀", "-itude", "-itude", ["-itude"], "名词后缀",
            "性质、状态、程度",
            "-itude 把形容词变成抽象名词：grateful → gratitude 感激，apt → aptitude 天资，altitude 高度。",
            false,
            [
                new("altitude", "alt（高）＋ -itude（状态、程度）", "n. 高度；高地"),
                new("gratitude", "grat（使愉快、使满意）＋ -itude（状态、程度）", "n. 感激"),
                new("latitude", "lat（宽）＋ -itude（程度）", "n. 纬度；界限")
            ])
    ];

    private static readonly Dictionary<string, IReadOnlyList<RootAffixEntry>> VariantLookup = BuildVariantLookup();

    private static Dictionary<string, IReadOnlyList<RootAffixEntry>> BuildVariantLookup()
    {
        var map = new Dictionary<string, List<RootAffixEntry>>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in Entries)
        {
            foreach (var variant in entry.Variants)
            {
                var key = MnemonicParts.NormalizeFormKey(variant);
                if (!map.TryGetValue(key, out var list))
                    map[key] = list = [];
                if (!list.Contains(entry))
                    list.Add(entry);
            }
        }
        return map.ToDictionary(pair => pair.Key, pair => (IReadOnlyList<RootAffixEntry>)pair.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
    }

    public static RootAffixEntry? FindById(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return Entries.FirstOrDefault(e => e.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// How a handbook entry appears in the mistake book: its form, plus its first sense when another
    /// entry is written the same way (in- / im-（不） and in- / im-（向内）).
    /// </summary>
    public static string MistakeLabel(RootAffixEntry entry)
    {
        var shared = Entries.Count(other => other.Form.Equals(entry.Form, StringComparison.OrdinalIgnoreCase)) > 1;
        var sense = entry.Meaning.Split(['、', '；', '，'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? entry.Meaning;
        return shared ? $"{entry.Form}（{sense}）" : entry.Form;
    }

    /// <summary>Handbook entries the mistake book holds from the quiz.</summary>
    public static IReadOnlyList<string> MistakeEntryIds(IEnumerable<MistakeBookItem> items) =>
        items.Select(item => item.ContextItemId ?? "")
            .Where(id => id.StartsWith(MistakeBookStore.GuideItemPrefix, StringComparison.Ordinal))
            .Select(id => id[MistakeBookStore.GuideItemPrefix.Length..])
            .Where(id => FindById(id) != null)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    /// <summary>All handbook entries that list this spelling, in handbook order.</summary>
    public static IReadOnlyList<RootAffixEntry> EntriesForForm(string? form)
    {
        if (string.IsNullOrWhiteSpace(form)) return [];
        return VariantLookup.TryGetValue(MnemonicParts.NormalizeFormKey(form), out var entries) ? entries : [];
    }

    public static IReadOnlyList<RootAffixSense> QuickSenses(string form, string? contextEntryId = null)
    {
        var key = MnemonicParts.NormalizeFormKey(form);
        if (!VariantLookup.TryGetValue(key, out var entries)) return [];
        return entries.OrderByDescending(entry => entry.Id == contextEntryId)
            .Select(entry => new RootAffixSense(entry.Id, entry.Id switch
            {
                "pre-multi" => key switch { "uni-" => "一、单一", "bi-" => "二、双", "tri-" => "三", "semi-" => "半", _ => "多" },
                "root-tele" => key.Trim('-') switch { "geo" => "地球、土地", "micro" => "微小", _ => "远、远距离" },
                _ => entry.Meaning
            })).ToArray();
    }

    public static RootAffixEntry? FindByForm(string? form, string? meaning = null, string? role = null)
    {
        if (string.IsNullOrWhiteSpace(form)) return null;
        var key = MnemonicParts.NormalizeFormKey(form);
        if (!VariantLookup.TryGetValue(key, out var matches) || matches.Count == 0)
            return null;
        if (matches.Count == 1)
            return matches[0];

        // Disambiguate polysemous forms such as in-/im- (negation vs inward).
        var roleText = role ?? "";
        var meaningText = meaning ?? "";
        if (key is "em-" or "en-")
        {
            var sense = EnSense(meaningText);
            return sense == null ? null : matches.First(entry => entry.Id == sense);
        }
        if (roleText.Contains("否定") || meaningText.Contains('不') || meaningText.Contains('无') || meaningText.Contains('非'))
        {
            var neg = matches.FirstOrDefault(m => m.Role.Contains("否定"));
            if (neg != null) return neg;
        }
        if (meaningText.Contains('内') || meaningText.Contains('里') || meaningText.Contains('入') || meaningText.Contains('进'))
        {
            var inward = matches.FirstOrDefault(m => !m.Role.Contains("否定") && (m.Meaning.Contains('内') || m.Meaning.Contains('入')));
            if (inward != null) return inward;
        }
        return matches[0];
    }

    internal static string? EnSense(string meaning)
    {
        if (meaning.Contains("使成为") || meaning.Contains("使具有")) return "pre-en";
        if (meaning.Contains('入') || meaning.Contains("向内")) return "pre-en-in";
        if (meaning.Contains('内') || meaning.Contains('里') || meaning.StartsWith("在") && meaning.Contains('中'))
            return "pre-en-within";
        return string.IsNullOrWhiteSpace(meaning) || meaning.Contains('使') ? "pre-en" : null;
    }

    /// <summary>Returns canonical and variant keys for cognate lookup while keeping polysemous forms safe via meaning matching.</summary>
    public static IReadOnlyList<string> GetSearchKeys(string form, string? meaning = null, string? role = null)
    {
        var primary = MnemonicParts.NormalizeFormKey(form);
        if (primary.Length < 2) return [];
        var entry = FindByForm(form, meaning, role);
        if (entry == null || entry.Variants.Count <= 1)
            return [primary];
        // Do not cross-merge multi-concept bundles (like uni-/bi-/tri-/multi- or tele/geo/micro).
        if (entry.Id is "pre-multi" or "root-tele")
            return [primary];

        var keys = new List<string>(entry.Variants.Count + 1) { primary };
        foreach (var variant in entry.Variants)
        {
            var normalized = MnemonicParts.NormalizeFormKey(variant);
            if (normalized.Length >= 2 && !keys.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                keys.Add(normalized);
        }
        return keys;
    }

    public static string RoleBeginnerNote(string role) => role switch
    {
        "否定前缀" => "前缀 · 把词义转向否定或相反，通常不改词性",
        "动词前缀" => "前缀 · 把名词或形容词转化为动词",
        "前缀" => "前缀 · 改变方向、时间或程度，通常不改词性",
        "名词后缀" => "后缀 · 把单词变成名词（人、事物、行为或状态）",
        "形容词后缀" => "后缀 · 把单词变成形容词（多译作「……的」）",
        "动词后缀" => "后缀 · 把单词变成动词（多译作「使……、……化」）",
        "副词后缀" => "后缀 · 把形容词变成副词（多译作「……地」）",
        "数词后缀" => "后缀 · 构成序数词或倍数词",
        "词根" => "词根 · 决定单词的核心意思，可串联整组同源词",
        _ when role.Contains("后缀") => "后缀 · 主要决定单词的词性",
        _ when role.Contains("前缀") => "前缀 · 主要调节词义方向或正反",
        _ => "构词成分"
    };

    public static IReadOnlyList<RootAffixEntry> Search(string? query, string? category = null, bool starterOnly = false)
    {
        var q = (query ?? "").Trim();
        var cat = (category ?? "").Trim().ToLowerInvariant();
        return Entries.Where(entry =>
        {
            if (starterOnly && !entry.IsStarter) return false;
            if (cat is "prefix" or "root" or "suffix" && !entry.Category.Equals(cat, StringComparison.OrdinalIgnoreCase))
                return false;
            if (q.Length == 0) return true;
            return entry.Form.Contains(q, StringComparison.OrdinalIgnoreCase)
                || entry.Variants.Any(v => v.Contains(q, StringComparison.OrdinalIgnoreCase))
                || entry.Meaning.Contains(q, StringComparison.OrdinalIgnoreCase)
                || entry.Role.Contains(q, StringComparison.OrdinalIgnoreCase)
                || entry.Group.Contains(q, StringComparison.OrdinalIgnoreCase)
                || entry.BeginnerTip.Contains(q, StringComparison.OrdinalIgnoreCase)
                || entry.Examples.Any(ex => ex.Word.Contains(q, StringComparison.OrdinalIgnoreCase) || ex.Meaning.Contains(q, StringComparison.OrdinalIgnoreCase));
        }).ToArray();
    }

    public static IReadOnlyList<RootAffixGuideItemView> BuildGuideItems(
        MnemonicStore store,
        Func<string, string?> lookupMeaning,
        string? query = null,
        string? category = null,
        bool starterOnly = false)
    {
        var matched = Search(query, category, starterOnly);
        var result = new List<RootAffixGuideItemView>(matched.Count);
        foreach (var entry in matched)
        {
            var family = store.FindMorphemeFamily(entry.PrimaryKey, entry.Meaning, "", lookupMeaning, 10);
            var totalCount = store.CountMorphemeFamily(entry.PrimaryKey, entry.Meaning);
            var canPractice = totalCount >= 2;
            result.Add(new RootAffixGuideItemView(entry, Math.Max(totalCount, family.Count), family, canPractice));
        }
        return result;
    }

    /// <summary>
    /// Builds a round of handbook questions. Scope "mistakes" quizzes only <paramref name="onlyEntryIds"/>
    /// (the entries in the mistake book). Wrong options never share a core character with the answer, so
    /// 「向内、投入」 is not offered next to 「向内、进入」.
    /// </summary>
    public static IReadOnlyList<RootAffixQuizQuestion> BuildStarterQuiz(string scope = "starter", int count = 8, int? seed = null,
        IReadOnlyCollection<string>? onlyEntryIds = null)
    {
        var rng = seed.HasValue ? new Random(seed.Value) : Random.Shared;
        var key = scope.Trim().ToLowerInvariant();
        if (key == "mistakes")
        {
            var ids = new HashSet<string>(onlyEntryIds ?? [], StringComparer.OrdinalIgnoreCase);
            // count 0 reviews every missed entry.
            var missed = Entries.Where(e => ids.Contains(e.Id)).OrderBy(_ => rng.Next()).Take(count <= 0 ? int.MaxValue : count).ToArray();
            return missed.Select((entry, i) => BuildQuestion(entry, i, rng)).ToArray();
        }
        var pool = key switch
        {
            "prefix" => Entries.Where(e => e.Category == "prefix" && e.Id != "pre-multi").ToArray(),
            "suffix" => Entries.Where(e => e.Category == "suffix").ToArray(),
            "root" => Entries.Where(e => e.Category == "root" && e.Id != "root-tele").ToArray(),
            "all" => Entries.Where(e => e.Id is not ("pre-multi" or "root-tele")).ToArray(),
            _ => Entries.Where(e => e.IsStarter).ToArray()
        };
        if (pool.Length < 4) pool = Entries.Where(e => e.IsStarter).ToArray();

        var selected = pool.OrderBy(_ => rng.Next()).Take(Math.Clamp(count, 4, Math.Min(12, pool.Length))).ToArray();
        return selected.Select((entry, i) => BuildQuestion(entry, i, rng)).ToArray();
    }

    /// <summary>
    /// 错题重练: each missed entry is asked again with the options it had when it was missed (in a new
    /// order); an older mistake saved without its options gets a fresh question.
    /// </summary>
    public static IReadOnlyList<RootAffixQuizQuestion> BuildMistakeQuiz(IReadOnlyList<MistakeBookItem> mistakes, int count = 8, Random? rng = null)
    {
        rng ??= Random.Shared;
        var picked = mistakes
            .Select(m => (Item: m, Entry: (m.ContextItemId ?? "").StartsWith(MistakeBookStore.GuideItemPrefix, StringComparison.Ordinal)
                ? FindById(m.ContextItemId![MistakeBookStore.GuideItemPrefix.Length..]) : null))
            .Where(x => x.Entry != null)
            .GroupBy(x => x.Entry!.Id).Select(g => g.First())
            .OrderByDescending(x => x.Item.Weight + rng.NextDouble() * 3)
            .Take(count <= 0 ? int.MaxValue : count)
            .ToArray();
        return picked.Select((x, i) =>
        {
            var entry = x.Entry!;
            if (x.Item.QuizOptions is { Count: >= 2 } options && x.Item.QuizAnswer is { } answer && options.Contains(answer))
            {
                var shuffled = options.OrderBy(_ => rng.Next()).ToArray();
                return new RootAffixQuizQuestion(
                    string.IsNullOrWhiteSpace(x.Item.ContextSentence) ? $"「{entry.Form}」通常表示什么含义？" : x.Item.ContextSentence!,
                    entry.Form,
                    entry.Role,
                    shuffled,
                    Array.IndexOf(shuffled, answer),
                    $"正确答案：{answer}。{entry.Form}（{entry.Role}）＝「{entry.Meaning}」。{entry.BeginnerTip}",
                    entry.Examples.Select(e => e.Word).ToArray(),
                    entry.Id);
            }
            return BuildQuestion(entry, i, rng);
        }).OrderBy(_ => rng.Next()).ToArray();
    }

    // Three wrong options that do not mean the same as the answer, preferring the target's own category.
    private static List<string> WrongOptions(IEnumerable<(string Option, string Meaning)> sameCategory, IEnumerable<(string Option, string Meaning)> others,
        string answerOption, string answerMeaning, Random rng)
    {
        bool Distinct((string Option, string Meaning) c) =>
            !c.Option.Equals(answerOption, StringComparison.OrdinalIgnoreCase) && !GlossSenses.Similar(c.Meaning, answerMeaning);
        var picked = new List<string>();
        foreach (var source in new[] { sameCategory, others })
        {
            foreach (var c in source.Where(Distinct).OrderBy(_ => rng.Next()))
            {
                if (picked.Count >= 3) break;
                // Wrong options must not mean the same as each other either.
                if (picked.Any(p => p.Equals(c.Option, StringComparison.OrdinalIgnoreCase))) continue;
                picked.Add(c.Option);
            }
        }
        return picked;
    }

    private static RootAffixQuizQuestion BuildQuestion(RootAffixEntry target, int i, Random rng)
    {
        {
            var useWordDeduction = i % 3 == 2 && target.Examples.Count > 0;
            if (useWordDeduction)
            {
                var ex = target.Examples[rng.Next(target.Examples.Count)];
                (string, string) Pair(RootAffixExample other) => (other.Meaning, other.Meaning);
                var distractorPool = WrongOptions(
                    Entries.Where(e => e.Id != target.Id && e.Category == target.Category).SelectMany(e => e.Examples)
                        .Where(other => !other.Word.Equals(ex.Word, StringComparison.OrdinalIgnoreCase)).Select(Pair),
                    Entries.Where(e => e.Id != target.Id && e.Category != target.Category).SelectMany(e => e.Examples).Select(Pair),
                    ex.Meaning, ex.Meaning, rng);
                if (distractorPool.Count == 3)
                {
                    var options = distractorPool.Append(ex.Meaning).OrderBy(_ => rng.Next()).ToArray();
                    var correctIdx = Array.IndexOf(options, ex.Meaning);
                    var roleWord = target.Category switch { "prefix" => "前缀", "suffix" => "后缀", _ => "词根" };
                    return new RootAffixQuizQuestion(
                        $"已知{roleWord}「{target.Form}」表示「{target.Meaning}」，推测单词 {ex.Word} 最可能的意思是？",
                        ex.Word,
                        $"{target.Form} · {target.Role}",
                        options,
                        correctIdx,
                        $"{ex.Word} ＝ {ex.Formula} → {ex.Meaning}。{target.BeginnerTip}",
                        target.Examples.Select(e => e.Word).ToArray(),
                        target.Id);
                }
            }

            // Standard recognition question: given morpheme + familiar examples, identify core meaning / POS.
            var correctOption = target.Category == "suffix"
                ? $"{target.Role} · 表「{target.Meaning}」"
                : target.Meaning;
            (string, string) Option(RootAffixEntry e) => (e.Category == "suffix" ? $"{e.Role} · 表「{e.Meaning}」" : e.Meaning, e.Meaning);
            var wrongOptions = WrongOptions(
                Entries.Where(e => e.Id != target.Id && e.Category == target.Category).Select(Option),
                Entries.Where(e => e.Id != target.Id && e.Category != target.Category && (e.Category == "suffix") == (target.Category == "suffix")).Select(Option),
                correctOption, target.Meaning, rng);

            var finalOptions = wrongOptions.Append(correctOption).OrderBy(_ => rng.Next()).ToArray();
            var answerIdx = Array.IndexOf(finalOptions, correctOption);
            var sampleWords = string.Join("、", target.Examples.Take(3).Select(e => e.Word));
            var prompt = target.Category switch
            {
                "prefix" => $"前缀「{target.Form}」（常见于 {sampleWords}）通常表示什么含义？",
                "suffix" => $"单词末尾出现「{target.Form}」（如 {sampleWords}），通常是什么词性、表示什么？",
                _ => $"核心词根「{target.Form}」（常见于 {sampleWords}）的核心含义是什么？"
            };
            return new RootAffixQuizQuestion(
                prompt,
                target.Form,
                target.Role,
                finalOptions,
                answerIdx,
                $"{target.Form}（{target.Role}）＝「{target.Meaning}」。{target.BeginnerTip}",
                target.Examples.Select(e => e.Word).ToArray(),
                target.Id);
        }
    }
}
