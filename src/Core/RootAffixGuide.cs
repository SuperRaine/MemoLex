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
            "汉字看到「氵」知道和水有关、看到「木」知道和树有关；英语长单词也不是死背字母，而是由「前缀 + 词根 + 后缀」三部分拼出来的。",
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
                "第 1 步（先认 73 组入门词根词缀）：切换到上方「前后缀」或「词根」，勾选「只看零基础必学」先混个眼熟，再用「入门小测」2 分钟刷一遍；熟了再看「进阶高频」，「扩展」条目留到查词时对照。",
                "第 2 步（查词时点词根词缀）：主界面查词看到「词根拆解」彩色卡片后，点任意一个可看构词含义；点「在手册中查看」打开它的讲解、常见变体和例词。",
                "第 3 步（整组串记不混）：点「词族 ▾」把同源词放一起看（「本词义」只列同一个意思的词，「全部义项」列出全部），点「练这组」做 1 分钟同根辨析小测，把 export / import / transport 一次分清。"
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
        new("pre-re", "prefix", "方向与时间", "re-", "re-", ["re-", "red-"], "前缀",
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
        new("pre-pro", "prefix", "方向与时间", "pro-", "pro-", ["pro-", "pur-"], "前缀",
            "向前、在前；赞成",
            "核心画面是「往前推进」：progress 进步（往前走）、promote 促进/晋升（往前推）、project 投射/项目。",
            true,
            [
                new("progress", "pro-（向前）＋ gress（走）", "进步；进展"),
                new("promote", "pro-（向前）＋ mot（移动）＋ -e", "促进；晋升"),
                new("protect", "pro-（在前）＋ tect（遮盖）", "保护")
            ]),
        new("pre-sub", "prefix", "方向与时间", "sub- / sup- / suc-", "sub-", ["sub-", "sup-", "suc-", "suf-", "sus-", "sug-"], "前缀",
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
        new("pre-inter", "prefix", "方向与时间", "inter-", "inter-", ["inter-", "enter-"], "前缀",
            "在……之间、相互",
            "记住 Internet（互联网络）和 international（国际的＝国与国之间），就能秒记 inter-！",
            true,
            [
                new("international", "inter-（之间）＋ nation（国家）＋ -al", "国际的"),
                new("interact", "inter-（相互）＋ act（行动）", "互动；相互作用"),
                new("interview", "inter-（互相）＋ view（看）", "面试；采访")
            ]),
        new("pre-trans", "prefix", "方向与时间", "trans-", "trans-", ["trans-", "tra-"], "前缀",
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
            "共同、一起；加强、完全",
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
        new("suf-ment", "suffix", "名词后缀", "-ment", "-ment", ["-ment", "-ament", "-iment"], "名词后缀",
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
        new("suf-ity", "suffix", "名词后缀", "-ity / -ty", "-ity", ["-ity", "-ty", "-ety", "-osity", "-ality", "-ability", "-ibility"], "名词后缀",
            "性质、程度、状态",
            "和 -ness 功能相近，常接在偏书面形容词后：able → ability，active → activity，possible → possibility。",
            true,
            [
                new("ability", "abil(able 变体) ＋ -ity", "n. 能力"),
                new("activity", "activ(e)（活跃的）＋ -ity", "n. 活动"),
                new("reality", "real（真实的）＋ -ity", "n. 现实")
            ]),
        new("suf-er", "suffix", "名词后缀", "-er / -or", "-er", ["-er", "-or", "-ator", "-ier", "-r"], "名词后缀",
            "做某事的人或机器",
            "动词后加 -er / -or 变成「执行者或工具」：teach → teacher 老师，act → actor 演员，print → printer 打印机。",
            true,
            [
                new("teacher", "teach（教）＋ -er（人）", "n. 老师"),
                new("actor", "act（表演）＋ -or（人）", "n. 演员"),
                new("computer", "comput(e)（计算）＋ -er（设备）", "n. 计算机")
            ]),
        new("suf-ist", "suffix", "名词后缀", "-ist", "-ist", ["-ist", "-ast"], "名词后缀",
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
        new("suf-ance", "suffix", "名词后缀", "-ance / -ence", "-ance", ["-ance", "-ence", "-ancy", "-ency", "-iency"], "名词后缀",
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
        new("suf-ous", "suffix", "形容词后缀", "-ous / -ious / -eous", "-ous", ["-ous", "-ious", "-eous", "-uous", "-aneous"], "形容词后缀",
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
        new("suf-ic", "suffix", "形容词后缀", "-ic / -ical", "-ic", ["-ic", "-ical", "-etic", "-tic", "-atic"], "形容词后缀",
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
        new("suf-ize", "suffix", "动词后缀", "-ize / -ise", "-ize", ["-ize", "-ise", "-ization"], "动词后缀",
            "使成为、……化",
            "接上 -ize，civil（文明的）变成 civilize（使文明）。有些词要按动作来记，如 emphasize 是突出重点。许多词也有 -ise 的英式拼法。",
            true,
            [
                new("modernize", "modern（现代）＋ -ize（使……化）", "v. 使现代化"),
                new("realize", "real（真实）＋ -ize", "v. 实现；意识到"),
                new("emphasize", "emphasis 去 -is ＋ -ize", "v. 强调；着重指出")
            ]),
        new("suf-ify", "suffix", "动词后缀", "-ify / -fy", "-ify", ["-ify", "-fy", "-ific-", "-ification", "-ific"], "动词后缀",
            "使变成、……化",
            "把形容词或名词变成动词「使变得……」：simple → simplify 简化，pure → purify 净化，beauty → beautify 美化。",
            true,
            [
                new("simplify", "simpl(e)（简单）＋ -ify（使）", "v. 简化"),
                new("identify", "ident（相同）＋ -ify", "v. 识别；确认"),
                new("clarify", "clar（清楚）＋ -ify", "v. 澄清；阐明")
            ]),
        new("suf-ate", "suffix", "动词后缀", "-ate", "-ate", ["-ate", "-iate", "-ulate", "-uate", "-itate", "-icate"], "动/形后缀",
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
        new("root-vis", "root", "高频核心词根", "vis / vid", "vis", ["vis", "vid", "view"], "词根",
            "看、看见",
            "从熟悉的 video（视频）和 visit（拜访＝去看）记住 vis / vid＝看！",
            true,
            [
                new("visible", "vis（看）＋ -ible（能……的）", "可见的"),
                new("vision", "vis（看）＋ -ion", "视力；愿景"),
                new("supervise", "super-（从上）＋ vis（看）＋ -e", "监督"),
                new("provide", "pro-（提前）＋ vid（看）＋ -e", "提供；准备")
            ]),
        new("root-spect", "root", "高频核心词根", "spect / spic / pect / pic", "spect", ["spect", "spic", "pect", "pic", "spec"], "词根",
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
        new("root-struct", "root", "高频核心词根", "struct", "struct", ["struct", "stru", "struct-"], "词根",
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
        new("root-pos", "root", "高频核心词根", "pos / pose / pon", "pose", ["pose", "pos", "pon", "posit"], "词根",
            "放、放置",
            "从 position（位置＝放的地方）记住 pos/pose/pon＝放：放一起 compose 组成，放外面 expose 暴露，放对面 oppose 反对，往后放 postpone 推迟。",
            true,
            [
                new("compose", "com-（一起）＋ pose（放）", "组成；作曲"),
                new("expose", "ex-（向外）＋ pose（放）", "暴露；揭露"),
                new("oppose", "op-（相对）＋ pose（放）", "反对"),
                new("deposit", "de-（向下）＋ pos（放）＋ -it", "存款；沉淀")
            ]),
        new("root-mit", "root", "高频核心词根", "mit / miss", "miss", ["mit", "miss", "mitt", "mise"], "词根",
            "送、发、放出",
            "记住 mission（任务＝派出去办的事）和 message！允许通过 permit，送进去 admit 承认，送出去 submit 提交，发射出去 emit。",
            true,
            [
                new("permit", "per-（通过）＋ mit（送）", "允许；许可证"),
                new("admit", "ad-（向内）＋ mit（放进）", "承认；准许进入"),
                new("submit", "sub-（向下）＋ mit（送）", "提交；屈服"),
                new("dismiss", "dis-（分开）＋ miss（送走）", "解散；解雇")
            ]),
        new("root-duc", "root", "高频核心词根", "duc / duct", "duct", ["duc", "duct", "duce"], "词根",
            "引导、带领",
            "教育 educate 就是把潜能「引导出来」（e-＋duc），介绍 introduce 是「引进去」，生产 produce 是「往前引出」。",
            true,
            [
                new("introduce", "intro-（向内）＋ duc（引）＋ -e", "介绍；引入"),
                new("produce", "pro-（向前）＋ duc（引出）＋ -e", "生产；产出"),
                new("educate", "e-（向外）＋ duc（引导）＋ -ate", "教育"),
                new("conduct", "con-（共同）＋ duct（引导）", "指挥；实施")
            ]),
        new("root-cept", "root", "高频核心词根", "cap / cept / ceiv / ceit", "cept", ["cept", "cap", "ceiv", "cip", "ceit", "ceive", "capt"], "词根",
            "拿、取、抓",
            "高频变身词根：accept 拿过来（接受），except 拿到外面（除了），receive 拿回来（收到），concept 拿到一起的想法（概念）。",
            false,
            [
                new("accept", "ac-（向）＋ cept（拿取）", "接受"),
                new("except", "ex-（向外）＋ cept（拿）", "除……之外"),
                new("concept", "con-（一起）＋ cept（抓）", "概念"),
                new("receive", "re-（回）＋ ceiv（拿）＋ -e", "收到")
            ]),
        new("root-cess", "root", "高频核心词根", "ced / ceed / cess", "cess", ["cess", "ced", "ceed", "cede"], "词根",
            "走、前进、让步",
            "往前走 proceed / process（过程），走进去 access（通道），走超过 exceed（超出），紧跟着走 succeed（成功）。",
            false,
            [
                new("process", "pro-（向前）＋ cess（走）", "过程；处理"),
                new("access", "ac-（朝向）＋ cess（走）", "接近；通道"),
                new("succeed", "suc-（紧跟在后）＋ ceed（走）", "成功；继承"),
                new("exceed", "ex-（向外）＋ ceed（走）", "超过")
            ]),
        new("root-vent", "root", "高频核心词根", "ven / vent", "vent", ["vent", "ven", "vene"], "词根",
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
        new("root-sist", "root", "高频核心词根", "sist / stat / sta", "sist", ["sist", "stat", "sta", "stitut", "stant", "stabil", "stabl", "statut"], "词根",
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
        new("root-clud", "root", "高频核心词根", "clud / clus", "clus", ["clud", "clus", "clude"], "词根",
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
        new("root-gress", "root", "高频核心词根", "grad / gress", "gress", ["grad", "gress", "grade"], "词根",
            "步、走、级别",
            "从 grade（年级/等级）记住 grad/gress＝步！一步步向前 progress（进步），一步步来 gradual（逐渐的），大步朝别人冲去 aggressive（有攻击性的）。",
            false,
            [
                new("progress", "pro-（向前）＋ gress（步）", "进步；进展"),
                new("gradual", "grad（步）＋ -ual", "逐渐的"),
                new("aggressive", "ag-（朝向）＋ gress（步）＋ -ive", "有进取心的；好斗的")
            ]),
        new("root-mot", "root", "高频核心词根", "mov / mot / mob", "mot", ["mot", "mov", "mob", "emote", "mobil", "mot-"], "词根",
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
        new("root-tain", "root", "高频核心词根", "tain / ten / tin", "tain", ["tain", "ten", "tin", "tinu"], "词根",
            "握住、保持",
            "装在里面握住 contain（包含），用手托住维持 maintain（维持），抓到手 obtain（获得），留住不放 retain（保留），持续握住 continue。",
            false,
            [
                new("contain", "con-（一起）＋ tain（容纳/握）", "包含；容纳"),
                new("maintain", "main（手）＋ tain（握持）", "维持；维修"),
                new("obtain", "ob-（向）＋ tain（拿到）", "获得"),
                new("retain", "re-（向回）＋ tain（保留）", "保留；保持")
            ]),
        new("root-plic", "root", "高频核心词根", "plic / ply / plex", "plic", ["plic", "ply", "plex", "ploy"], "词根",
            "折叠、重叠",
            "叠在一起很复杂 complicate / complex（复杂的），一层层套用 apply（应用/申请），暗藏在褶皱里 imply（暗示），回答折回去 reply。",
            false,
            [
                new("apply", "ap-（向）＋ ply（贴合）", "申请；应用"),
                new("imply", "im-（在里面）＋ ply（折藏）", "暗示"),
                new("complex", "com-（一起）＋ plex（重叠）", "复杂的"),
                new("duplicate", "du（二）＋ plic（叠）＋ -ate", "复制；双倍的")
            ]),
        new("root-fin", "root", "高频核心词根", "fin", "fin", ["fin", "fine"], "词根",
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
        new("root-cred", "root", "高频核心词根", "cred", "cred", ["cred", "credit"], "词根",
            "相信、信用",
            "从 credit card（信用卡）记住 cred＝相信！不敢相信 incredible（难以置信的），值得相信 credible（可信的）。",
            false,
            [
                new("credit", "cred（信任）＋ -it", "信用；学分；赞扬"),
                new("incredible", "in-（不）＋ cred（信）＋ -ible", "难以置信的"),
                new("credible", "cred（信）＋ -ible", "可信的")
            ]),
        new("root-aud", "root", "高频核心词根", "aud / audi", "aud", ["aud", "audi", "audit"], "词根",
            "听",
            "从 audio（音频）记住 aud＝听！听众 audience，听得见的 audible，当面听账 audit（审计/旁听）。",
            false,
            [
                new("audience", "audi（听）＋ -ence", "观众；听众"),
                new("audio", "audi（听）＋ -o", "音频的；声音"),
                new("audible", "aud（听）＋ -ible", "听得见的")
            ]),
        new("root-voc", "root", "高频核心词根", "voc / vok", "voc", ["voc", "vok", "voke"], "词根",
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
        new("pre-contra", "prefix", "否定与反向", "contra- / counter-", "contra-", ["contra-", "counter-", "contro-"], "前缀",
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
        new("suf-ure", "suffix", "名词后缀", "-ure", "-ure", ["-ure", "-ture", "-ature"], "名词后缀",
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
        new("root-volv", "root", "高频核心词根", "volv / volut", "volv", ["volv", "volu", "volut", "volve"], "词根",
            "卷；转动",
            "用 revolve 的转圈来记。evolve 原有展开的意思，现常表示逐步发展或演化。",
            false,
            [
                new("revolve", "re-（再、回）＋ volv（转）＋ -e", "旋转；绕转"),
                new("evolve", "e-（向外）＋ volv（卷）＋ -e", "演化；逐步发展"),
                new("convolution", "con-（一起）＋ volut（卷）＋ -ion", "盘绕；卷积")
            ]),
        new("root-metr", "root", "希腊构词成分", "metr / -meter / -metry", "metr", ["metr", "-meter", "-metry", "meter", "metre"], "词根",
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
        new("root-tribut", "root", "阅读与出版", "tribut", "tribut", ["tribut", "tribute", "distribut"], "词根",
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
        new("root-cord", "root", "表达与感知", "cord", "cord", ["cord", "cour"], "词根",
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
        new("root-ple", "root", "高频核心词根", "ple / plet", "ple", ["ple", "plet", "plete", "plent"], "词根",
            "填满",
            "ple / plet 是「填满」：complete 全部填满＝完成，complement 补满的东西＝补充，supplement 从下面补满＝补品。",
            false,
            [
                new("complete", "com-（完全）＋ ple（填满）＋ -te", "完成；完整的"),
                new("supplement", "sup-（从下、补上）＋ ple（填满）＋ -ment（事物）", "增补；补品"),
                new("complement", "com-（完全）＋ ple（填满）＋ -ment（事物）", "补充；补足物")
            ]),
        new("root-sens", "root", "表达与感知", "sens", "sens", ["sens", "sent", "sense"], "词根",
            "感觉",
            "sens 是「感觉」：sense 感觉，sensitive 敏感的，sensible 有感觉、懂分寸的＝明智的。",
            false,
            [
                new("sense", "sens（感觉）＋ -e", "感觉；意识"),
                new("sensitive", "sens（感觉）＋ -itive（有……倾向的）", "敏感的；易受影响的"),
                new("consensus", "con-（共同）＋ sens（感觉、意见）＋ -us（名词词尾）", "一致；共识")
            ]),
        new("root-gener", "root", "高频核心词根", "gener", "gener", ["gener", "gen", "-gen", "gener-"], "词根",
            "产生、种类",
            "gener 是「产生；种类」：generate 产生，generation 同一批出生的人＝一代人，general 涉及整个种类的＝总体的。",
            false,
            [
                new("generate", "gener（产生）＋ -ate（使）", "产生；引起"),
                new("generation", "gener（产生）＋ -ation（行为、结果）", "一代人；产生"),
                new("general", "gener（种类）＋ -al（……的）", "一般的；总体的")
            ]),
        new("root-leg", "root", "社会与公民", "leg", "leg", ["leg", "legis", "legislat", "legitim"], "词根",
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
        new("root-nat", "root", "高频核心词根", "nat", "nat", ["nat", "natur"], "词根",
            "出生",
            "nat 是「出生」：native 出生地的＝本地的，nation 同一出生的人群＝国家、民族，nature 生来就有的＝自然、本性。",
            false,
            [
                new("native", "nat（出生）＋ -ive（……的）", "本地的；本国的"),
                new("nation", "nat（出生）＋ -ion（集合、状态）", "国家；民族"),
                new("nature", "nat（出生）＋ -ure（状态、性质）", "自然；本性")
            ]),
        new("root-serv", "root", "高频核心词根", "serv", "serv", ["serv", "serve"], "词根",
            "服务、侍奉",
            "serv 是「服务、侍奉；守护」：servant 仆人，service 服务，observe 一直守着看＝观察、遵守。",
            false,
            [
                new("servant", "serv（服务、侍奉）＋ -ant（人）", "仆人；公务员"),
                new("service", "serv（服务）＋ -ice（名词词尾）", "服务；服役"),
                new("observe", "ob-（朝向）＋ serv（留意、守）＋ -e", "观察；遵守")
            ]),
        new("root-flu", "root", "高频核心词根", "flu", "flu", ["flu", "fluct"], "词根",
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
        new("root-electr", "root", "高频核心词根", "electr", "electr", ["electr", "electro-"], "词根",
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
        new("root-path", "root", "表达与感知", "path", "path", ["path", "-pathy"], "词根",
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
        new("root-mod", "root", "程度与数量", "mod", "mod", ["mod", "moder"], "词根",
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
        new("root-grat", "root", "表达与感知", "grat", "grat", ["grat", "grac", "grace"], "词根",
            "感激、愉快",
            "grat 是「感激、使愉快」：grateful 感激的，gratitude 感激之情，congratulate 一起表示高兴＝祝贺。",
            false,
            [
                new("grateful", "grat(e)（感激）＋ -ful（充满……的）", "感激的"),
                new("gratitude", "grat（感激）＋ -itude（状态）", "感激之情"),
                new("congratulate", "con-（共同）＋ grat（愉快）＋ -ulate（动词词尾）", "祝贺")
            ]),
        new("root-oper", "root", "高频核心词根", "oper", "oper", ["oper", "operat"], "词根",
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
        new("root-val", "root", "高频核心词根", "val", "val", ["val", "valu", "valid", "vail"], "词根",
            "价值、力量",
            "val 是「价值；强壮」：value 价值，valuable 有价值的，evaluate 估出价值＝评估，valid 有力的＝有效的。",
            false,
            [
                new("value", "val（价值）＋ -ue", "价值；重视"),
                new("evaluate", "e-（向外）＋ val（价值）＋ -uate（使）", "评价；估价"),
                new("valid", "val（力量）＋ -id（……的）", "有效的；正当的")
            ]),
        new("root-termin", "root", "方向与时间", "termin", "termin", ["termin", "termine"], "词根",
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
        new("root-prim", "root", "程度与数量", "prim", "prim", ["prim", "princip"], "词根",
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
        new("root-techn", "root", "高频核心词根", "techn", "techn", ["techn", "techn-"], "词根",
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
        new("root-simil", "root", "程度与数量", "simil / simul", "simil", ["simil", "simul", "simult"], "词根",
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
        new("root-cert", "root", "表达与感知", "cert", "cert", ["cert", "certain"], "词根",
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
        new("root-fort", "root", "程度与数量", "fort", "fort", ["fort", "force"], "词根",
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
        new("root-patr", "root", "社会与公民", "patr", "patr", ["patr", "patri"], "词根",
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
        new("pre-fore", "prefix", "方向与时间", "fore-", "fore-", ["fore-", "fore"], "前缀",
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
        new("pre-mono", "prefix", "共同与数量", "mono-", "mono-", ["mono-", "mon-"], "前缀",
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
        new("pre-psycho", "prefix", "希腊构词成分", "psycho- / psych-", "psycho-", ["psycho-", "psych-", "psych"], "前缀",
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
        new("suf-ary", "suffix", "形容词后缀", "-ary", "-ary", ["-ary", "-arian", "-itarian"], "形容词后缀",
            "与……有关的；相关的人或物",
            "-ary 多构成形容词「与……有关的」，也可表示人、物或场所：military 军事的，documentary 纪录的；纪录片，library 放书的地方＝图书馆。",
            false,
            [
                new("military", "milit（士兵）＋ -ary（与……有关的）", "adj. 军事的"),
                new("library", "libr（书）＋ -ary（场所）", "n. 图书馆"),
                new("primary", "prim（第一）＋ -ary（与……有关的）", "adj. 主要的；初级的")
            ]),
        new("suf-ory", "suffix", "形容词后缀", "-ory", "-ory", ["-ory", "-atory"], "形容词后缀",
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
        new("suf-ian", "suffix", "名词后缀", "-ian", "-ian", ["-ian", "-an"], "名词后缀",
            "……的人；……的",
            "-ian 表示「……人；……的」：musician 音乐家，politician 政治家，Canadian 加拿大人；加拿大的。",
            false,
            [
                new("musician", "music（音乐）＋ -ian（……的人）", "n. 音乐家"),
                new("politician", "politic（政治的）＋ -ian（……的人）", "n. 政治家"),
                new("Italian", "Ital(y)（意大利）＋ -ian（……的；……人）", "adj. 意大利的；n. 意大利人")
            ]),
        new("suf-acy", "suffix", "名词后缀", "-acy", "-acy", ["-acy", "-cy"], "名词后缀",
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
        new("suf-ess", "suffix", "名词后缀", "-ess", "-ess", ["-ess", "-ress"], "名词后缀",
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
        new("suf-itude", "suffix", "名词后缀", "-itude", "-itude", ["-itude", "-tude"], "名词后缀",
            "性质、状态、程度",
            "-itude 把形容词变成抽象名词：grateful → gratitude 感激，apt → aptitude 天资，altitude 高度。",
            false,
            [
                new("altitude", "alt（高）＋ -itude（状态、程度）", "n. 高度；高地"),
                new("gratitude", "grat（使愉快、使满意）＋ -itude（状态、程度）", "n. 感激"),
                new("latitude", "lat（宽）＋ -itude（程度）", "n. 纬度；界限")
            ]),
        new("root-sume", "root", "高频核心词根", "sume / sumpt", "sume", ["sume", "sumpt"], "词根",
            "拿取、承担",
            "sume 表示「拿取、承担」：assume ＝ 假定，consume ＝ 消耗，assumption ＝ 假定。也写作 sumpt。",
            false,
            [
                new("assume", "as-（向自己）＋ sume（拿取）", "假定；承担"),
                new("consume", "con-（完全）＋ sume（拿取）", "消耗；使…著迷"),
                new("assumption", "as-（向自己）＋ sumpt（拿取）＋ -ion（行为、结果）", "假定")
            ]),
        new("root-scend", "root", "高频核心词根", "scend / scens", "scend", ["scend", "scens"], "词根",
            "攀爬",
            "scend 表示「攀爬」：descend ＝ 下降，ascend ＝ 上升，transcend ＝ 超越。也写作 scens。",
            false,
            [
                new("descend", "de-（向下）＋ scend（攀登、移动）", "下降；下来"),
                new("ascend", "a-（向）＋ scend（攀登）", "上升；登高"),
                new("transcend", "trans-（越过）＋ scend（攀登）", "超越；胜过")
            ]),
        new("root-sert", "root", "高频核心词根", "sert", "sert", ["sert"], "词根",
            "连接、插入",
            "sert 表示「连接、插入」：insert ＝ 插入，assert ＝ 断言，assertive ＝ 断定的。",
            false,
            [
                new("insert", "in-（向内）＋ sert（连接、放入）", "插入；嵌入"),
                new("assert", "as-（向、加强）＋ sert（连接）", "断言；主张"),
                new("assertive", "as-（向、加强）＋ sert（连接）＋ -ive（有……作用或倾向的）", "断定的；自信的")
            ]),
        new("root-claim", "root", "表达与感知", "claim / clam", "claim", ["claim", "clam"], "词根",
            "喊叫",
            "claim 表示「喊叫」：exclaim ＝ 呼喊，proclaim ＝ 声明，exclamation ＝ 呼喊。也写作 clam。",
            false,
            [
                new("exclaim", "ex-（向外）＋ claim（喊叫）", "呼喊；大声叫嚷"),
                new("proclaim", "pro-（向前）＋ claim（喊叫）", "声明；宣告"),
                new("exclamation", "ex-（向外）＋ clam（喊叫）＋ -ation（行为、状态或结果）", "呼喊")
            ]),
        new("root-strict", "root", "高频核心词根", "strict / strain / string", "strict", ["strict", "strain", "string"], "词根",
            "拉紧、约束",
            "strict 表示「拉紧、约束」：district ＝ 区域，restrict ＝ 限制，restriction ＝ 约束。也写作 strain、string。",
            false,
            [
                new("district", "dis-（分开）＋ strict（约束、划定）", "区域；行政区"),
                new("restrict", "re-（向回、再次）＋ strict（拉紧）", "限制；限定"),
                new("restriction", "re-（向回、再次）＋ strict（拉紧）＋ -ion（行为、过程或结果）", "约束；管制")
            ]),
        new("root-quir", "root", "高频核心词根", "quir / quisit / quest", "quir", ["quir", "quisit", "quest"], "词根",
            "寻求、询问",
            "quir 表示「寻求、询问」：question ＝ 问题，acquire ＝ 获得，request ＝ 请求。也写作 quisit、quest。",
            false,
            [
                new("question", "quest（寻找）＋ -ion（行为、状态或结果）", "问题；询问"),
                new("acquire", "ac-（向、加强）＋ quir（寻求）＋ -e（词尾）", "获得；学到"),
                new("request", "re-（向回、再次）＋ quest（寻找）", "请求；需要")
            ]),
        new("root-prehens", "root", "高频核心词根", "prehens / prise", "prehens", ["prehens", "prise"], "词根",
            "抓住、拿取",
            "prehens 表示「抓住、拿取」：surprise ＝ 惊奇，enterprise ＝ 事业，comprehension ＝ 理解。也写作 prise。",
            false,
            [
                new("surprise", "sur-（在上、突然）＋ prise（拿取）", "惊奇；突然袭击"),
                new("enterprise", "enter-（在……之间）＋ prise（拿取、承担）", "事业；事业心"),
                new("comprehension", "com-（完全）＋ prehens（抓住）＋ -ion（状态）", "理解")
            ]),
        new("root-spond", "root", "表达与感知", "spond / spons", "spond", ["spond", "spons"], "词根",
            "承诺、回应",
            "spond 表示「承诺、回应」：sponsor ＝ 赞助，response ＝ 响应，sponsorship ＝ 赞 赞助。也写作 spons。",
            false,
            [
                new("sponsor", "spons（承诺）＋ -or（人）", "赞助"),
                new("response", "re-（回）＋ spons（应答）＋ e", "响应；反应"),
                new("sponsorship", "spons（承诺）＋ -or（人）＋ -ship（身份、关系或技能）", "赞 赞助；发起")
            ]),
        new("root-flict", "root", "高频核心词根", "flict", "flict", ["flict"], "词根",
            "打击",
            "flict 表示「打击」：conflict ＝ 冲突，inflict ＝ 把…强加给，infliction ＝ 施加。",
            false,
            [
                new("conflict", "con-（一起）＋ flict（打、击）", "冲突；争执"),
                new("inflict", "in-（向内、加到……上）＋ flict（打、击）", "把…强加给"),
                new("infliction", "in-（加到）＋ flict（打击）＋ -ion（行为）", "施加；施加的事物")
            ]),
        new("root-fess", "root", "表达与感知", "fess", "fess", ["fess"], "词根",
            "说、承认",
            "fess 表示「说、承认」：profession ＝ 职业，confess ＝ 承认，professional ＝ 职业的。",
            false,
            [
                new("profession", "pro-（公开）＋ fess（说、宣称）＋ -ion（行为）", "职业；声明"),
                new("confess", "con-（完全）＋ fess（说、承认）", "承认；坦白"),
                new("professional", "pro-（公开）＋ fess（说、宣称）＋ -ion（行为）＋ -al（与……有关的）", "职业的")
            ]),
        new("root-test", "root", "社会与公民", "test", "test", ["test"], "词根",
            "证明、作证",
            "test 表示「证明、作证」：protest ＝ 抗议，testify ＝ 作证，testimony ＝ （法庭上证人的）证词。",
            false,
            [
                new("protest", "pro-（公开、向前）＋ test（作证）", "抗议；断言"),
                new("testify", "test（证人、作证）＋ -ify（做）", "作证；证明"),
                new("testimony", "test（证人）＋ -imony（行为、内容）", "（法庭上证人的）证词；证明")
            ]),
        new("root-sure", "root", "程度与数量", "sure", "sure", ["sure"], "词根",
            "确定、安心",
            "sure 表示「确定、安心」：insure ＝ 确保，ensure ＝ 保证，assure ＝ 保证。",
            false,
            [
                new("insure", "in-（使）＋ sure（可靠、确定）", "确保；给…保险"),
                new("ensure", "en-（使成为）＋ sure（确定的）", "保证；使安全"),
                new("assure", "as-（加强）＋ sure（确信的）", "保证；担保")
            ]),
        new("root-fix", "root", "高频核心词根", "fix", "fix", ["fix"], "词根",
            "固定",
            "fix 表示「固定」：fixture ＝ 固定装置，fixed ＝ 固执的，affix ＝ 粘上。",
            false,
            [
                new("fixture", "fix（固定、连接）＋ -ture（行为、结果）", "固定装置；设备"),
                new("fixed", "fix（使固定、修理）＋ -ed（已经……的、具有……的）", "固执的"),
                new("affix", "af-（向、加到）＋ fix（固定）", "粘上；署名")
            ]),
        new("root-text", "root", "表达与感知", "text", "text", ["text"], "词根",
            "编织",
            "text 表示「编织」：textile ＝ 纺织品，pretext ＝ 托辞，context ＝ 上下文。",
            false,
            [
                new("textile", "text（编织）＋ -ile（与……有关的）", "纺织品"),
                new("pretext", "pre-（在前）＋ text（编织）", "托辞；借口"),
                new("context", "con-（一起）＋ text（编织）", "上下文；环境")
            ]),
        new("root-tail", "root", "高频核心词根", "tail", "tail", ["tail"], "词根",
            "切割",
            "tail 表示「切割」：tailor ＝ 剪裁，retail ＝ 零售，detail ＝ 细节。",
            false,
            [
                new("tailor", "tail（切）＋ -or（人）", "剪裁；使合适"),
                new("retail", "re-（分开）＋ tail（切）", "零售；转述"),
                new("detail", "de-（分开）＋ tail（切）", "细节")
            ]),
        new("root-it", "root", "方向与时间", "it", "it", ["it"], "词根",
            "走",
            "it 表示「走」：exit ＝ 出口，circuit ＝ 巡回，ambition ＝ 野心。",
            false,
            [
                new("exit", "ex-（向外）＋ it（走）", "出口；退场"),
                new("circuit", "circ（周围）＋ it（走）", "巡回；线路"),
                new("ambition", "ambi-（周围）＋ it（走）＋ -ion（行为）", "野心；抱负")
            ]),
        new("root-via", "root", "位置与方向", "via / vi / vey", "via", ["via", "vi", "vey"], "词根",
            "道路",
            "via 表示「道路」：convey ＝ 传达，obvious ＝ 明显的，previous ＝ 以前的。也写作 vi、vey。",
            false,
            [
                new("convey", "con-（一起、完全）＋ vey（运送、道路）", "传达；让与"),
                new("obvious", "ob-（在面前）＋ vi（路）＋ -ous（……的）", "明显的；平淡无奇的"),
                new("previous", "pre-（在前）＋ vi（路）＋ -ous（……的）", "以前的；早先的")
            ]),
        new("root-front", "root", "位置与方向", "front", "front", ["front"], "词根",
            "前面、额头",
            "front 表示「前面、额头」：frontier ＝ 边界，confront ＝ 遭遇，confrontation ＝ 对抗。",
            false,
            [
                new("frontier", "front（前面）＋ -ier（地带词尾）", "边界；国境"),
                new("confront", "con-（相向）＋ front（正面）", "遭遇；比较"),
                new("confrontation", "con-（相向）＋ front（正面）＋ -ation（行为、过程或结果）", "对抗")
            ]),
        new("root-lig", "root", "高频核心词根", "lig", "lig", ["lig"], "词根",
            "捆绑",
            "lig 表示「捆绑」：oblige ＝ 强制，obliged ＝ 感激的，obligation ＝ 义务。",
            false,
            [
                new("oblige", "ob-（向）＋ lig（绑）＋ e", "强制；赐"),
                new("obliged", "ob-（向）＋ lig（绑）＋ e", "感激的；有责任的"),
                new("obligation", "ob-（向）＋ lig（绑）＋ e", "义务；责任")
            ]),
        new("root-hab", "root", "高频核心词根", "hab / habit / hib", "hab", ["hab", "habit", "hib"], "词根",
            "持有；居住",
            "hab 表示「持有」或「居住」：habit ＝ 习惯，prohibit ＝ 阻止，exhibition ＝ 展览。它有几个不同的义项，看例词判断用的是哪一个。也写作 habit、hib。",
            false,
            [
                new("habit", "hab（持有、保持）＋ -it（词尾）", "习惯；嗜好"),
                new("prohibit", "pro-（在前）＋ hib（持、挡）＋ -it（词尾）", "阻止"),
                new("exhibition", "ex-（向外）＋ hib（拿、持有）＋ -it（词尾）＋ -ion（行为、过程或结果）", "展览；表现")
            ]),
        new("root-stead", "root", "位置与方向", "stead", "stead", ["stead"], "词根",
            "位置、稳固",
            "stead 表示「位置、稳固」：instead ＝ 代替，steady ＝ 稳定的，steadily ＝ 稳定地。",
            false,
            [
                new("instead", "in（在里面）＋ stead（位置）", "代替；反而"),
                new("steady", "stead（位置、站）＋ -y（……的）", "稳定的；不变的"),
                new("steadily", "stead(y→i)（位置）＋ -ly（……地）", "稳定地；稳固地")
            ]),
        new("root-organ", "root", "高频核心词根", "organ", "organ", ["organ"], "词根",
            "器官、组织",
            "organ 表示「器官、组织」：organise ＝ 组织起来，organic ＝ 有机的，organism ＝ 有机体。",
            false,
            [
                new("organise", "organ（器官）＋ -ise（使）", "组织起来；组织工会"),
                new("organic", "organ（器官、组织）＋ -ic（与……有关的）", "有机的；器官的"),
                new("organism", "organ（器官、组织）＋ -ism（思想、制度或行为方式）", "有机体；生物体")
            ]),
        new("root-und", "root", "高频核心词根", "und", "und", ["und"], "词根",
            "波浪、涌动",
            "und 表示「波浪、涌动」：abundant ＝ 充裕的，abundance ＝ 大量，redundant ＝ 因人员过剩而被解雇的。",
            false,
            [
                new("abundant", "ab-（向外）＋ und（水波）＋ -ant（……的）", "充裕的；丰富的"),
                new("abundance", "ab-（向外）＋ und（水波）＋ -ance（状态名词词尾）", "大量"),
                new("redundant", "red-（向回、过度）＋ und（水波）＋ -ant（……的）", "因人员过剩而被解雇的；不需要的")
            ]),
        new("root-orn", "root", "表达与感知", "orn", "orn", ["orn"], "词根",
            "装饰",
            "orn 表示「装饰」：ornament ＝ 装饰，ornamental ＝ 装饰的，adorn ＝ 装饰。",
            false,
            [
                new("ornament", "orn（装饰）＋ -ament（物品）", "装饰；装饰物"),
                new("ornamental", "orn（装饰）＋ -ament（物品）＋ -al（与……有关的）", "装饰的"),
                new("adorn", "ad-（加到、向）＋ orn（装饰）", "装饰；使生色")
            ]),
        new("root-verb", "root", "表达与感知", "verb", "verb", ["verb"], "词根",
            "词语",
            "verb 表示「词语」：adverb ＝ 副词，verbal ＝ 口头的，proverb ＝ 谚语。",
            false,
            [
                new("adverb", "ad-（添加到）＋ verb（词、动词）", "副词"),
                new("verbal", "verb（词、言语）＋ -al（与……有关的）", "口头的；言语的"),
                new("proverb", "pro-（向前）＋ verb（词、言语）", "谚语；众所周知的人或事")
            ]),
        new("root-agon", "root", "社会与公民", "agon", "agon", ["agon"], "词根",
            "争斗",
            "agon 表示「争斗」：agony ＝ 极大的痛苦，antagonism ＝ 对抗，antagonist ＝ 敌手。",
            false,
            [
                new("agony", "agon（搏斗、挣扎）＋ -y（状态名词词尾）", "极大的痛苦；苦恼"),
                new("antagonism", "ant-（反对、相对）＋ agon（争斗）＋ -ism（状态）", "对抗"),
                new("antagonist", "ant-（相对、反对）＋ agon（争斗）＋ -ist（人）", "敌手；对手")
            ]),
        new("root-preci", "root", "程度与数量", "preci", "preci", ["preci"], "词根",
            "价值、价格",
            "preci 表示「价值、价格」：precious ＝ 宝贵的，appreciate ＝ 欣赏，depreciate ＝ 贬值。",
            false,
            [
                new("precious", "preci（价格、价值）＋ -ous（具有……的）", "宝贵的；珍贵的"),
                new("appreciate", "ap-（加强）＋ preci（价值、价格）＋ -ate（动词词尾）", "欣赏；赏识"),
                new("depreciate", "de-（下降）＋ preci（价值）＋ -ate（使）", "贬值；减价")
            ]),
        new("root-vol", "root", "表达与感知", "vol / volunt", "vol", ["vol", "volunt"], "词根",
            "意愿",
            "vol 表示「意愿」：volunteer ＝ 志愿者，voluntary ＝ 自愿的，benevolent ＝ 好心肠的。也写作 volunt。",
            false,
            [
                new("volunteer", "volunt（意愿）＋ -eer（人）", "志愿者"),
                new("voluntary", "volunt（意愿）＋ -ary（与……有关的）", "自愿的；义务的"),
                new("benevolent", "bene（好）＋ vol（意愿）＋ -ent（形容词词尾）", "好心肠的；与人为善的")
            ]),
        new("root-later", "root", "位置与方向", "later", "later", ["later"], "词根",
            "边、侧面",
            "later 表示「边、侧面」：lateral ＝ 侧面的，bilateral ＝ 双边的，unilateral ＝ 单方面的。",
            false,
            [
                new("lateral", "later（边、侧面）＋ -al（与……有关的）", "侧面的"),
                new("bilateral", "bi-（二）＋ later（边、侧面）＋ -al（与……有关的）", "双边的；左右对称的"),
                new("unilateral", "uni-（一）＋ later（边、侧）＋ -al（……的）", "单方面的；单边的")
            ]),
        new("root-sect", "root", "高频核心词根", "sect", "sect", ["sect"], "词根",
            "切割",
            "sect 表示「切割」：insect ＝ 昆虫，section ＝ 章节，sector ＝ 部门。",
            false,
            [
                new("insect", "in-（切入）＋ sect（切）", "昆虫；卑鄙的人"),
                new("section", "sect（切）＋ -ion（行为、状态或结果）", "章节；地区"),
                new("sector", "sect（切）＋ -or（人或事物）", "部门；部分")
            ]),
        new("root-cas", "root", "高频核心词根", "cas", "cas", ["cas"], "词根",
            "落下、碰到",
            "cas 表示「落下、碰到」：casual ＝ 不在意的，occasion ＝ 场合，occasional ＝ 偶尔的。",
            false,
            [
                new("casual", "cas（落下、碰到）＋ -ual（……的）", "不在意的；临时的"),
                new("occasion", "oc-（对着、临近）＋ cas（落下）＋ -ion（行为、状态或结果）", "场合；时机"),
                new("occasional", "oc-（对着、临近）＋ cas（落下）＋ -ion（行为、状态或结果）＋ -al（与……有关的）", "偶尔的")
            ]),
        new("root-colon", "root", "社会与公民", "colon", "colon", ["colon"], "词根",
            "殖民地",
            "colon 表示「殖民地」：colonial ＝ 殖民地居民，colonist ＝ 殖民者，colonize ＝ 将…开拓为殖民地。",
            false,
            [
                new("colonial", "colon(y→i)（殖民地）＋ -al（与……有关的）", "殖民地居民"),
                new("colonist", "colon（殖民地）＋ -ist（人）", "殖民者；殖民地居民"),
                new("colonize", "colon（殖民地）＋ -ize（使、从事）", "将…开拓为殖民地；移于殖民地")
            ]),
        new("root-ment", "root", "表达与感知", "ment", "ment", ["ment"], "词根",
            "心智、思考",
            "ment 表示「心智、思考」：mention ＝ 说起，mental ＝ 精神的，comment ＝ 评论。",
            false,
            [
                new("mention", "ment（心智）＋ -ion（行为、状态或结果）", "说起；提到"),
                new("mental", "ment（心智、头脑）＋ -al（相关的）", "精神的；脑力的"),
                new("comment", "com-（一起、加强）＋ ment（思考）", "评论；意见")
            ]),
        new("root-polit", "root", "社会与公民", "polit / polit-", "polit", ["polit", "polit-"], "词根",
            "城市、公民",
            "polit 表示「城市、公民」：politics ＝ 政治，political ＝ 政治的，politician ＝ 政治家。也写作 polit-。",
            false,
            [
                new("politics", "polit（城市）＋ -ics（活动、学科）", "政治；政治活动"),
                new("political", "polit-（城市）＋ -ical（与……有关的）", "政治的；政治上的"),
                new("politician", "polit-（城市）＋ -ic（……的）＋ -ian（相关从业者）", "政治家；政客")
            ]),
        new("root-vag", "root", "位置与方向", "vag", "vag", ["vag"], "词根",
            "漫游、不定",
            "vag 表示「漫游、不定」：vague ＝ 不明确的，extravagant ＝ 奢侈的，extravagance ＝ 奢侈。",
            false,
            [
                new("vague", "vag（游走、无定处）＋ -ue（词尾）", "不明确的；含糊的"),
                new("extravagant", "extra-（超出）＋ vag（游走、偏离）＋ -ant（……的、相关的人）", "奢侈的；过度的"),
                new("extravagance", "extra-（超出）＋ vag（游走）＋ -ance（行为）", "奢侈；挥霍")
            ]),
        new("root-fil", "root", "高频核心词根", "fil", "fil", ["fil"], "词根",
            "线",
            "fil 表示「线」：file ＝ 文件，profile ＝ 概述，filament ＝ 细丝。",
            false,
            [
                new("file", "fil（线）＋ -e（词尾）", "文件；档案"),
                new("profile", "pro-（向前）＋ fil（线）＋ -e（词尾）", "概述；简介"),
                new("filament", "fil（线）＋ -ament（物）", "细丝；灯丝")
            ]),
        new("root-init", "root", "方向与时间", "init / initi / initiat", "init", ["init", "initi", "initiat"], "词根",
            "开始",
            "init 表示「开始」：initial ＝ 最初的，initiative ＝ 自发的，initiate ＝ 开始。也写作 initi、initiat。",
            false,
            [
                new("initial", "init（开始）＋ -ial（与……有关的）", "最初的；字首的"),
                new("initiative", "initiat(e)（开始、发起）＋ -ive（有……作用或倾向的）", "自发的"),
                new("initiate", "init（开始）＋ -iate（动词词尾）", "开始；发起")
            ]),
        new("root-mater", "root", "社会与公民", "mater / matr", "mater", ["mater", "matr", "matern"], "词根",
            "母亲、母体",
            "mater 表示「母亲、母体」：material ＝ 物质的，materialism ＝ 唯物主义，materialize ＝ 具体化。也写作 matr。",
            false,
            [
                new("material", "mater（母体、来源）＋ -ial（相关的）", "物质的；重要的"),
                new("materialism", "mater（母体、来源）＋ -ial（相关的）＋ -ism（思想、制度或行为方式）", "唯物主义；唯物论"),
                new("materialize", "mater（母体、来源）＋ -ial（相关的）＋ -ize（使成为……）", "具体化；成为现实")
            ]),
        new("root-neutr", "root", "程度与数量", "neutr", "neutr", ["neutr"], "词根",
            "两者都不、中立",
            "neutr 表示「两者都不、中立」：neutral ＝ 中立的，neutralize ＝ 使中立，neutrally ＝ 中立。",
            false,
            [
                new("neutral", "neutr（两者都不）＋ -al（……的）", "中立的；中立国的"),
                new("neutralize", "neutr（两者都不）＋ -al（……的）＋ -ize（使成为……）", "使中立；使无效"),
                new("neutrally", "neutr（两者都不）＋ -al（……的）＋ -ly（……地）", "中立；保持中立")
            ]),
        new("root-optim", "root", "程度与数量", "optim", "optim", ["optim"], "词根",
            "最好",
            "optim 表示「最好」：optimistic ＝ 乐观的，optimum ＝ 最适宜的，optimal ＝ 最理想的。",
            false,
            [
                new("optimistic", "optim（最好）＋ -ist（持某观点的人）＋ -ic（与……有关的）", "乐观的"),
                new("optimum", "optim（最好）＋ -um（名词词尾）", "最适宜的"),
                new("optimal", "optim（最好）＋ -al（……的）", "最理想的；最佳的")
            ]),
        new("root-pessim", "root", "程度与数量", "pessim", "pessim", ["pessim"], "词根",
            "最坏",
            "pessim 表示「最坏」：pessimistic ＝ 悲观的，pessimism ＝ 悲观，pessimist ＝ 悲观主义者。",
            false,
            [
                new("pessimistic", "pessim（最坏）＋ -ist（持某观点的人）＋ -ic（与……有关的）", "悲观的；悲观主义的"),
                new("pessimism", "pessim（最坏）＋ -ism（态度）", "悲观；厌世主义"),
                new("pessimist", "pessim（最坏）＋ -ist（持某观点的人）", "悲观主义者")
            ]),
        new("root-pot", "root", "程度与数量", "pot", "pot", ["pot"], "词根",
            "能力、力量",
            "pot 表示「能力、力量」：potential ＝ 潜在的，potent ＝ 强有力的，potentiality ＝ 可能力。",
            false,
            [
                new("potential", "pot（能、有力量）＋ -ent（具有……的）＋ -ial（……的）", "潜在的"),
                new("potent", "pot（能力）＋ -ent（……的、相关的人）", "强有力的；有效的"),
                new("potentiality", "pot（能、有力量）＋ -ent（具有……的）＋ -ial（……的）＋ -ity（性质、程度）", "可能力")
            ]),
        new("root-pass", "root", "高频核心词根", "pass", "pass", ["pass"], "词根",
            "经过；感受、忍受",
            "pass 表示「经过」或「感受、忍受」：passage ＝ 通路，passport ＝ 护照，passive ＝ 被动的。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("passage", "pass（经过、越过）＋ -age（行为、集合或数量）", "通路；走廊"),
                new("passport", "pass（通过）＋ port（港口、关口）", "护照；手段"),
                new("passive", "pass（承受）＋ -ive（……的）", "被动的；被动语态的")
            ]),
        new("root-put", "root", "表达与感知", "put", "put", ["put"], "词根",
            "计算、思考",
            "put 表示「计算、思考」：computer ＝ 电脑，deputy ＝ 代理人，dispute ＝ 争论。",
            false,
            [
                new("computer", "com-（共同、加强）＋ put（计算、考量）＋ -e（词尾）", "电脑；计算机"),
                new("deputy", "de-（离开、向下）＋ put（计算、考量）＋ -y（名词或形容词词尾）", "代理人"),
                new("dispute", "dis-（分开、否定）＋ put（计算、考量）＋ -e（词尾）", "争论；辩驳")
            ]),
        new("root-par", "root", "高频核心词根", "par / pare", "par", ["par", "pare"], "词根",
            "准备、安排；相等；出现",
            "par 表示「准备、安排」或「相等」或「出现」：prepare ＝ 准备，compare ＝ 比较，separate ＝ 使分离。它有几个不同的义项，看例词判断用的是哪一个。也写作 pare。",
            false,
            [
                new("prepare", "pre-（预先）＋ par（安排、备好）＋ e", "准备；使适合"),
                new("compare", "com-（一起）＋ pare（相等）", "比较；对照"),
                new("separate", "se-（分开）＋ par（准备、安排）＋ -ate（动词词尾）", "使分离；使分居")
            ]),
        new("root-min", "root", "程度与数量", "min / minim", "min", ["min", "minim"], "词根",
            "小；突出",
            "min 表示「小」或「突出」：minus ＝ 减，minimum ＝ 最小量，minority ＝ 少数民族。它有几个不同的义项，看例词判断用的是哪一个。也写作 minim。",
            false,
            [
                new("minus", "min（小）＋ -us（词尾）", "减"),
                new("minimum", "minim（最小）＋ -um（名词词尾）", "最小量；最小值"),
                new("minority", "min（小）＋ -or（人或事物）＋ -ity（性质、程度）", "少数民族；少数派")
            ]),
        new("root-not", "root", "表达与感知", "not", "not", ["not"], "词根",
            "标记、知道",
            "not 表示「标记、知道」：notice ＝ 通知，notify ＝ 通告，notion ＝ 概念。",
            false,
            [
                new("notice", "not（标记）＋ -ice（行为、事物词尾）", "通知；注意"),
                new("notify", "not（知道、标记）＋ -ify（使）", "通告；公布"),
                new("notion", "not（知道）＋ -ion（认识、事物）", "概念；见解")
            ]),
        new("root-top", "root", "位置与方向", "top", "top", ["top"], "词根",
            "地方",
            "top 表示「地方」：topic ＝ 题目，utopia ＝ 乌托邦（理想中最美好的社会），toponym ＝ 地名。",
            false,
            [
                new("topic", "top（地方）＋ -ic（相关内容）", "题目；主题（等于theme）"),
                new("utopia", "u-（无）＋ top（地方）＋ -ia（状态；病症）", "乌托邦（理想中最美好的社会）"),
                new("toponym", "top（地方）＋ onym（名字）", "地名；部位名称")
            ]),
        new("root-rig", "root", "高频核心词根", "rig", "rig", ["rig"], "词根",
            "硬、僵",
            "rig 表示「硬、僵」：rigid ＝ 严格的，rigorous ＝ 严格的，rigour ＝ 严格。",
            false,
            [
                new("rigid", "rig（硬、僵）＋ -id（……的）", "严格的；僵硬的"),
                new("rigorous", "rig（僵硬的）＋ -or（人或事物）＋ -ous（具有……性质的）", "严格的；严酷的"),
                new("rigour", "rig（硬、严格）＋ -our（性质、状态）", "严格；严厉")
            ]),
        new("root-bat", "root", "高频核心词根", "bat", "bat", ["bat"], "词根",
            "打、击",
            "bat 表示「打、击」：debate ＝ 辩论，combat ＝ 与…战斗，batter ＝ 击球手。",
            false,
            [
                new("debate", "de-（加强）＋ bat（打、争）＋ -e（词尾）", "辩论"),
                new("combat", "com-（一起、相互）＋ bat（打、击）", "与…战斗；反对"),
                new("batter", "bat（用球棒击打）＋ -er（做某事的人或工具）", "击球手")
            ]),
        new("root-ton", "root", "表达与感知", "ton", "ton", ["ton"], "词根",
            "声音、音调",
            "ton 表示「声音、音调」：monotony ＝ 单调，tonal ＝ 音调的，astonish ＝ 使惊讶。",
            false,
            [
                new("monotony", "mono-（单一）＋ ton（音调）＋ -y（状态）", "单调；千篇一律"),
                new("tonal", "ton(e)（音调）＋ -al（与……有关的）", "音调的；色调的"),
                new("astonish", "as-（加强）＋ ton（声音）＋ -ish（动词词尾）", "使惊讶")
            ]),
        new("root-cycl", "root", "位置与方向", "cycl / cycle", "cycl", ["cycl", "cycle"], "词根",
            "圆、轮",
            "cycl 表示「圆、轮」：bicycle ＝ 自行车，cycle ＝ 循环，cyclic ＝ 环的。也写作 cycle。",
            false,
            [
                new("bicycle", "bi-（二）＋ cycle（轮、循环）", "自行车"),
                new("cycle", "cycl（圆、轮）＋ -e（词尾）", "循环；周期"),
                new("cyclic", "cycle（轮转）＋ -ic（与……有关的）", "环的；循环的")
            ]),
        new("root-her", "root", "高频核心词根", "her / here / hes", "her", ["her", "here", "hes"], "词根",
            "粘附",
            "her 表示「粘附」：adhere ＝ 坚持，coherent ＝ 连贯的，inherent ＝ 固有的。也写作 here、hes。",
            false,
            [
                new("adhere", "ad-（向）＋ here（粘、贴）", "坚持；粘着"),
                new("coherent", "co-（共同）＋ her（粘附）＋ -ent（……的、相关的人）", "连贯的；凝聚性的"),
                new("inherent", "in-（向内、进入）＋ her（粘附）＋ -ent（……的、相关的人）", "固有的；内在的")
            ]),
        new("root-merc", "root", "社会与公民", "merc / commerc", "merc", ["merc", "commerc"], "词根",
            "买卖、商品",
            "merc 表示「买卖、商品」：commerce ＝ 贸易，commercial ＝ 商业的，commercially ＝ 商业地。也写作 commerc。",
            false,
            [
                new("commerce", "com-（共同、相互）＋ merc（买卖、商品）＋ -e（词尾）", "贸易"),
                new("commercial", "commerc(e)（商业、商务）＋ -ial（与……有关的）", "商业的"),
                new("commercially", "commerc(e)（商业、商务）＋ -ial（与……有关的）", "商业地")
            ]),
        new("root-pet", "root", "高频核心词根", "pet / petit / compet", "pet", ["pet", "petit", "compet"], "词根",
            "追求、寻求",
            "pet 表示「追求、寻求」：compete ＝ 竞争，competence ＝ 能力，repetition ＝ 重复。也写作 petit、compet。",
            false,
            [
                new("compete", "com-（一起）＋ pet（追求）＋ e", "竞争；比赛"),
                new("competence", "com-（一起、相合）＋ pet（追求、达到）＋ -ence（状态）", "能力；（法院的）权限"),
                new("repetition", "re-（再次）＋ petit（追求、做）＋ -ion（行为）", "重复；复制品")
            ]),
        new("root-feder", "root", "社会与公民", "feder", "feder", ["feder"], "词根",
            "联盟",
            "feder 表示「联盟」：federal ＝ 联邦的，confederate ＝ 同党，federally ＝ 同盟地。",
            false,
            [
                new("federal", "feder（盟约、联合）＋ -al（相关的）", "联邦的；同盟的"),
                new("confederate", "con-（共同）＋ feder（盟约）＋ -ate（词尾）", "同党；共犯"),
                new("federally", "feder（盟约、联合）＋ -al（相关的）＋ -ly（……地）", "同盟地；联邦地")
            ]),
        new("root-sult", "root", "高频核心词根", "sult", "sult", ["sult"], "词根",
            "跳",
            "sult 表示「跳」：result ＝ 结果，insult ＝ 侮辱，resultant ＝ 因而发生的。",
            false,
            [
                new("result", "re-（向回、出来）＋ sult（跳）", "结果；成绩"),
                new("insult", "in-（向、在上面）＋ sult（跳）", "侮辱；辱骂"),
                new("resultant", "re-（向回、出来）＋ sult（跳）＋ -ant（做……的；相关的人）", "因而发生的")
            ]),
        new("root-corpor", "root", "社会与公民", "corpor", "corpor", ["corpor"], "词根",
            "身体、团体",
            "corpor 表示「身体、团体」：corporate ＝ 社团的，incorporate ＝ 合并，corporal ＝ 肉体的。",
            false,
            [
                new("corporate", "corpor（身体、整体）＋ -ate（动词或形容词词尾）", "社团的"),
                new("incorporate", "in-（向内、进入）＋ corpor（身体、整体）＋ -ate（动词或形容词词尾）", "合并；组成公司"),
                new("corporal", "corpor（身体、整体）＋ -al（相关的）", "肉体的；身体的")
            ]),
        new("root-priv", "root", "社会与公民", "priv / privat", "priv", ["priv", "privat"], "词根",
            "个人的、私有的",
            "priv 表示「个人的、私有的」：privilege ＝ 特权，privacy ＝ 秘密，deprive ＝ 使丧失。也写作 privat。",
            false,
            [
                new("privilege", "priv(i)（私人）＋ lege（法律）", "特权；荣幸"),
                new("privacy", "priv（个人的）＋ -acy（状态）", "秘密；隐私"),
                new("deprive", "de-（去掉）＋ priv（个人的）＋ -e（词尾）", "使丧失")
            ]),
        new("root-dign", "root", "社会与公民", "dign", "dign", ["dign"], "词根",
            "值得、尊贵",
            "dign 表示「值得、尊贵」：dignity ＝ 尊严，indignant ＝ 愤怒的，indignation ＝ 愤怒。",
            false,
            [
                new("dignity", "dign（值得、尊贵）＋ -ity（性质）", "尊严；高贵"),
                new("indignant", "in-（不）＋ dign（值得、正当）＋ -ant（……的）", "愤怒的"),
                new("indignation", "in-（不）＋ dign（值得、尊严）＋ -ation（情感、状态）", "愤怒")
            ]),
        new("root-mens", "root", "程度与数量", "mens", "mens", ["mens"], "词根",
            "测量",
            "mens 表示「测量」：dimension ＝ 尺寸，immense ＝ 巨大的，dimensional ＝ 尺寸的。",
            false,
            [
                new("dimension", "di-（分开、量出）＋ mens（测量）＋ -ion（行为、过程或结果）", "尺寸；次元"),
                new("immense", "im-（不）＋ mens（测量）＋ e", "巨大的；无边无际的"),
                new("dimensional", "di-（分开、量出）＋ mens（测量）＋ -ion（行为、过程或结果）＋ -al（与……有关的）", "尺寸的；量纲的")
            ]),
        new("root-integr", "root", "程度与数量", "integr", "integr", ["integr"], "词根",
            "完整",
            "integr 表示「完整」：integrate ＝ 使结合成为整体，integral ＝ 构成整体所必需的，integrity ＝ 正直。",
            false,
            [
                new("integrate", "integr（完整）＋ -ate（使）", "使结合成为整体"),
                new("integral", "integr（完整）＋ -al（……的）", "构成整体所必需的"),
                new("integrity", "integr（完整）＋ -ity（状态、品质）", "正直；诚实")
            ]),
        new("root-stinct", "root", "高频核心词根", "stinct / sting", "stinct", ["stinct", "sting", "stingu"], "词根",
            "刺、标记",
            "stinct 表示「刺、标记」：instinct ＝ 本能，distinct ＝ 清楚的，distinctly ＝ 清楚地。也写作 sting。",
            false,
            [
                new("instinct", "in-（向内）＋ stinct（刺、刺激）", "本能；天性"),
                new("distinct", "di-（分开）＋ stinct（刺、标记）", "清楚的；明显的"),
                new("distinctly", "di-（分开）＋ stinct（刺、标记）＋ -ly（……地）", "清楚地")
            ]),
        new("root-merg", "root", "位置与方向", "merg / merge / emerg", "merg", ["merg", "merge", "emerg"], "词根",
            "沉入、浸没",
            "merg 表示「沉入、浸没」：emerge ＝ 浮现，submerge ＝ 淹没，emergency ＝ 紧急情况。也写作 merge、emerg。",
            false,
            [
                new("emerge", "e-（向外）＋ merge（沉入、浸入）", "浮现；暴露"),
                new("submerge", "sub-（在下、次于）＋ merge（沉入、浸入）", "淹没；把…浸入"),
                new("emergency", "emerg（沉入）＋ -ency（事态）", "紧急情况")
            ]),
        new("root-empt", "root", "高频核心词根", "empt", "empt", ["empt"], "词根",
            "拿取、买",
            "empt 表示「拿取、买」：exempt ＝ 免除，preempt ＝ 先占，exemption ＝ 免除（税）。",
            false,
            [
                new("exempt", "ex-（向外）＋ empt（拿）", "免除；豁免"),
                new("preempt", "pre-（预先）＋ empt（拿、买）", "先占；先取"),
                new("exemption", "ex-（向外）＋ empt（拿）＋ -ion（行为、过程或结果）", "免除（税）")
            ]),
        new("root-err", "root", "高频核心词根", "err", "err", ["err"], "词根",
            "走偏、犯错",
            "err 表示「走偏、犯错」：error ＝ 错误，erroneous ＝ 错误的，erratum ＝ （印刷或书写中的）错误。",
            false,
            [
                new("error", "err（走偏、犯错）＋ -or（行为、结果）", "错误；误差"),
                new("erroneous", "err（走偏、犯错）＋ -oneous（形容词词尾）", "错误的"),
                new("erratum", "err（弄错）＋ -atum（拉丁语过去分词名词化形式）", "（印刷或书写中的）错误；排错")
            ]),
        new("root-face", "root", "位置与方向", "face", "face", ["face"], "词根",
            "面、脸",
            "face 表示「面、脸」：surface ＝ 表面，facet ＝ 面，interface ＝ 界面。",
            false,
            [
                new("surface", "sur-（上面）＋ face（面）", "表面；外观"),
                new("facet", "face（面）＋ -et（小）", "面；方面"),
                new("interface", "inter-（相互、之间）＋ face（面）", "界面；接口")
            ]),
        new("root-hap", "root", "社会与公民", "hap", "hap", ["hap"], "词根",
            "运气、偶然",
            "hap 表示「运气、偶然」：happy ＝ 高兴的，happen ＝ 发生，hapless ＝ 运气不好的。",
            false,
            [
                new("happy", "hap（运气、好运）＋ -y（有……特点的）", "高兴的；幸福的"),
                new("happen", "hap（偶然、机会）＋ -en（动词词尾）", "发生；碰巧"),
                new("hapless", "hap（运气）＋ -less（缺少……的）", "运气不好的")
            ]),
        new("root-journ", "root", "方向与时间", "journ", "journ", ["journ"], "词根",
            "日、一天",
            "journ 表示「日、一天」：journey ＝ 旅行，journalist ＝ 记日志者，journal ＝ 日报。",
            false,
            [
                new("journey", "journ（日）＋ -ey（活动词尾）", "旅行；行程"),
                new("journalist", "journ（日）＋ -al（相关的）＋ -ist（从事某事或持某主张的人）", "记日志者；新闻工作者"),
                new("journal", "journ（日）＋ -al（相关的）", "日报；日记")
            ]),
        new("root-bol", "root", "高频核心词根", "bol", "bol", ["bol"], "词根",
            "投、抛",
            "bol 表示「投、抛」：symbol ＝ 符号，metabolic ＝ 新陈代谢的，metabolism ＝ 新陈代谢。",
            false,
            [
                new("symbol", "sym-（一起）＋ bol（投、放）", "符号；象征"),
                new("metabolic", "meta-（改变）＋ bol（投、转变）＋ -ic（……的）", "新陈代谢的"),
                new("metabolism", "meta-（改变）＋ bol（投、转变）＋ -ism（过程）", "新陈代谢")
            ]),
        new("root-orig", "root", "方向与时间", "orig", "orig", ["orig"], "词根",
            "升起、开始",
            "orig 表示「升起、开始」：origin ＝ 出身，original ＝ 原物，originate ＝ 发起。",
            false,
            [
                new("origin", "orig（升起、产生）＋ -in（名词词尾）", "出身；原点"),
                new("original", "orig（升起、产生）＋ -in（名词词尾）＋ -al（与……有关的）", "原物；原作"),
                new("originate", "orig（升起、产生）＋ -in（名词词尾）＋ -ate（使……、进行……）", "发起；开始")
            ]),
        new("root-reg", "root", "社会与公民", "reg", "reg", ["reg"], "词根",
            "统治、管理",
            "reg 表示「统治、管理」：regime ＝ 政权，regiment ＝ 把…编成团，regimental ＝ 团的。",
            false,
            [
                new("regime", "reg（统治、管理）＋ -ime（体系词尾）", "政权；社会制度"),
                new("regiment", "reg（管理、指挥）＋ -iment（组织、事物）", "把…编成团；严格地管制"),
                new("regimental", "reg（管理、指挥）＋ -iment（组织、事物）＋ -al（与……有关的）", "团的")
            ]),
        new("root-urb", "root", "社会与公民", "urb", "urb", ["urb"], "词根",
            "城市",
            "urb 表示「城市」：urban ＝ 城市的，suburb ＝ 郊区，urbanise ＝ 使都市化。",
            false,
            [
                new("urban", "urb（城市）＋ -an（……的）", "城市的；住在都市的"),
                new("suburb", "sub-（在下、次于）＋ urb（城市）", "郊区；边缘"),
                new("urbanise", "urb（城市）＋ -an（……的）＋ -ise（使成为……）", "使都市化；使文雅")
            ]),
        new("root-util", "root", "高频核心词根", "util", "util", ["util"], "词根",
            "使用、有用",
            "util 表示「使用、有用」：utility ＝ 效用，utilize ＝ 利用，utilise ＝ 利用。",
            false,
            [
                new("utility", "util(e)（使用）＋ -ity（性质、程度）", "效用；实用"),
                new("utilize", "util（有用）＋ -ize（使、做）", "利用"),
                new("utilise", "util（有用）＋ -ise（使、做）", "利用；使用（等于utilize）")
            ]),
        new("root-ver", "root", "表达与感知", "ver / verif", "ver", ["ver", "verif"], "词根",
            "真实",
            "ver 表示「真实」：very ＝ 十足的，verify ＝ 核实，verdict ＝ 裁定。也写作 verif。",
            false,
            [
                new("very", "ver（真实）＋ -y（多……的、有……特征的）", "十足的；恰好是"),
                new("verify", "ver（真实）＋ -ify（使成为、查明）", "核实；查证"),
                new("verdict", "ver（真实）＋ dict（说）", "裁定；结论")
            ]),
        new("root-viol", "root", "社会与公民", "viol", "viol", ["viol"], "词根",
            "暴力、侵犯",
            "viol 表示「暴力、侵犯」：violent ＝ 猛烈的，violate ＝ 违反，violence ＝ 激烈。",
            false,
            [
                new("violent", "viol（强力）＋ -ent（……的）", "猛烈的；暴力的"),
                new("violate", "viol（暴力、侵害）＋ -ate（做）", "违反；侵犯"),
                new("violence", "viol（强力、猛烈）＋ -ence（行为、状态）", "激烈；暴力")
            ]),
        new("root-cumul", "root", "程度与数量", "cumul", "cumul", ["cumul"], "词根",
            "堆积",
            "cumul 表示「堆积」：accumulate ＝ 堆积，cumulative ＝ 累积的，accumulation ＝ 积聚。",
            false,
            [
                new("accumulate", "ac-（向、加强）＋ cumul（堆）＋ -ate（动词词尾）", "堆积；积累"),
                new("cumulative", "cumul（堆）＋ -ate（使……）＋ -ive（……的）", "累积的"),
                new("accumulation", "ac-（向、加强）＋ cumul（堆）＋ -ate（动词词尾）＋ -ion（行为、结果）", "积聚；累积")
            ]),
        new("root-cus", "root", "社会与公民", "cus / cuse", "cus", ["cus", "cuse"], "词根",
            "原因、指控",
            "cus 表示「原因、指控」：excuse ＝ 理由，excusable ＝ 可原谅的，accuse ＝ 控告。也写作 cuse。",
            false,
            [
                new("excuse", "ex-（除去）＋ cus（指责）＋ e", "理由；借口"),
                new("excusable", "ex-（除去）＋ cus（指责）＋ e", "可原谅的"),
                new("accuse", "ac-（朝、针对）＋ cus（原因）＋ -e（词尾）", "控告；控诉")
            ]),
        new("root-mir", "root", "表达与感知", "mir", "mir", ["mir"], "词根",
            "惊奇、赞叹",
            "mir 表示「惊奇、赞叹」：admire ＝ 欣赏，miracle ＝ 奇迹，admirable ＝ 令人钦佩的。",
            false,
            [
                new("admire", "ad-（向）＋ mir（惊奇）＋ e（词尾）", "欣赏；钦佩"),
                new("miracle", "mir（惊奇）＋ -acle（事物词尾）", "奇迹；惊人的事例"),
                new("admirable", "ad-（向）＋ mir（惊奇）＋ e（词尾）", "令人钦佩的；令人赞赏的")
            ]),
        new("root-propri", "root", "社会与公民", "propri", "propri", ["propri"], "词根",
            "自己的、专有的",
            "propri 表示「自己的、专有的」：appropriate ＝ 适当的，appropriation ＝ 拨付，appropriately ＝ 适当地。",
            false,
            [
                new("appropriate", "ap-（向）＋ propri（自己的）＋ -ate（形容词或动词词尾）", "适当的"),
                new("appropriation", "ap-（向）＋ propri（自己的）＋ -ation（行为名词后缀）", "拨付；拨款"),
                new("appropriately", "ap-（向）＋ propri（自己的）＋ -ate（形容词或动词词尾）＋ -ly（……地）", "适当地")
            ]),
        new("root-nom", "root", "社会与公民", "nom", "nom", ["nom", "-nomy"], "词根",
            "规则、管理",
            "nom 表示「规则、管理」：astronomy ＝ 天文学，astronomer ＝ 天文学家，autonomous ＝ 自治的。",
            false,
            [
                new("astronomy", "astro-（星）＋ nom（规律）＋ -y（学科）", "天文学"),
                new("astronomer", "astro-（星）＋ nom（规律）＋ -er（研究者）", "天文学家"),
                new("autonomous", "auto-（自己）＋ nom（规则、治理）＋ -ous（……的）", "自治的")
            ]),
        new("root-sphere", "root", "位置与方向", "sphere", "sphere", ["sphere"], "词根",
            "球、球体",
            "sphere 表示「球、球体」：atmosphere ＝ 大气，atmospheric ＝ 大气的，hemisphere ＝ 半球。",
            false,
            [
                new("atmosphere", "atmo（蒸汽、气体）＋ sphere（球、球层）", "大气；空气"),
                new("atmospheric", "atmo（蒸汽、气体）＋ sphere（球、球层）", "大气的；大气层的"),
                new("hemisphere", "hemi-（一半）＋ sphere（球）", "半球")
            ]),
        new("root-ped", "root", "高频核心词根", "ped", "ped", ["ped"], "词根",
            "脚",
            "ped 表示「脚」：pedestrian ＝ 步行者，pedal ＝ 踩踏板，bipedal ＝ 两足动物的。",
            false,
            [
                new("pedestrian", "ped（脚）＋ -estrian（走行相关的）", "步行者"),
                new("pedal", "ped（脚）＋ -al（相关的）", "踩踏板；骑车"),
                new("bipedal", "bi-（二）＋ ped（脚）＋ -al（……的）", "两足动物的；二足的")
            ]),
        new("root-calcul", "root", "程度与数量", "calcul / calculat", "calcul", ["calcul", "calculat"], "词根",
            "计算",
            "calcul 表示「计算」：calculation ＝ 计算，calculating ＝ 精明的，calculate ＝ 计算。也写作 calculat。",
            false,
            [
                new("calculation", "calculat(e)（计算、预测）＋ -ion（行为、过程或结果）", "计算；估计"),
                new("calculating", "calculat(e)（计算、预测）＋ -ing（具有……特点的）", "精明的；有心计的"),
                new("calculate", "calcul（计算）＋ -ate（动词词尾）", "计算；估计")
            ]),
        new("root-caut", "root", "表达与感知", "caut", "caut", ["caut"], "词根",
            "小心、警惕",
            "caut 表示「小心、警惕」：caution ＝ 小心，cautious ＝ 谨慎的，cautiously ＝ 小心地。",
            false,
            [
                new("caution", "caut（留心、警惕）＋ -ion（行为名词词尾）", "小心；警告"),
                new("cautious", "caut（留心、警惕）＋ -ious（有……性质的）", "谨慎的；十分小心的"),
                new("cautiously", "caut（留心、警惕）＋ -ious（有……性质的）＋ -ly（……地）", "小心地")
            ]),
        new("root-cret", "root", "高频核心词根", "cret", "cret", ["cret"], "词根",
            "分开、辨别",
            "cret 表示「分开、辨别」：secret ＝ 秘密，secretive ＝ 遮遮掩掩的，secretly ＝ 秘密地。",
            false,
            [
                new("secret", "se-（分开）＋ cret（挑选、分开）", "秘密；秘诀"),
                new("secretive", "se-（分开）＋ cret（挑选、分开）＋ -ive（有……作用或倾向的）", "遮遮掩掩的"),
                new("secretly", "se-（分开）＋ cret（挑选、分开）＋ -ly（……地）", "秘密地；背地里")
            ]),
        new("root-tempor", "root", "方向与时间", "tempor", "tempor", ["tempor"], "词根",
            "时间",
            "tempor 表示「时间」：temporary ＝ 临时的，contemporary ＝ 当代的，temporal ＝ 现世的。",
            false,
            [
                new("temporary", "tempor（时间）＋ -ary（相关的、相关事物）", "临时的"),
                new("contemporary", "con-（共同）＋ tempor（时间）＋ -ary（构成形容词）", "当代的；同时代的"),
                new("temporal", "tempor（时间）＋ -al（相关的）", "现世的；暂时的")
            ]),
        new("root-vict", "root", "社会与公民", "vict", "vict", ["vict"], "词根",
            "征服、战胜",
            "vict 表示「征服、战胜」：victory ＝ 胜利，convict ＝ 证明…有罪，conviction ＝ 确信。",
            false,
            [
                new("victory", "vict（战胜）＋ -ory（名词词尾）", "胜利；克服"),
                new("convict", "con-（完全）＋ vict（战胜）", "证明…有罪；宣告…有罪"),
                new("conviction", "con-（完全）＋ vict（战胜）＋ -ion（行为、过程或结果）", "确信；定罪")
            ]),
        new("root-crimin", "root", "社会与公民", "crimin", "crimin", ["crimin"], "词根",
            "罪；辨别",
            "crimin 表示「罪」或「辨别」：criminal ＝ 罪犯，discriminate ＝ 分别，discrimination ＝ 歧视。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("criminal", "crimin（罪行）＋ -al（相关的人、相关的）", "罪犯"),
                new("discriminate", "dis-（分开）＋ crimin（辨别）＋ -ate（动词词尾）", "分别"),
                new("discrimination", "dis-（分开）＋ crimin（辨别）＋ -ate（动词词尾）＋ -ion（行为、结果）", "歧视；辨别")
            ]),
        new("root-fend", "root", "社会与公民", "fend", "fend", ["fend"], "词根",
            "打击、防御",
            "fend 表示「打击、防御」：defend ＝ 防护，offend ＝ 冒犯，defendant ＝ 被告。",
            false,
            [
                new("defend", "de-（离开、挡开）＋ fend（击）", "防护；辩护"),
                new("offend", "of-（朝、对着）＋ fend（击打）", "冒犯；使…不愉快"),
                new("defendant", "de-（离开、挡开）＋ fend（击）＋ -ant（做……的；相关的人）", "被告")
            ]),
        new("root-monstr", "root", "表达与感知", "monstr", "monstr", ["monstr"], "词根",
            "显示",
            "monstr 表示「显示」：demonstrate ＝ 证明，demonstration ＝ 示范，demonstrative ＝ 公开表露感情的。",
            false,
            [
                new("demonstrate", "de-（完全）＋ monstr（展示）＋ -ate（动词词尾）", "证明；演示"),
                new("demonstration", "de-（完全）＋ monstr（展示）＋ -ate（动词词尾）＋ -ion（行为、结果）", "示范；表达"),
                new("demonstrative", "de-（完全）＋ monstr（展示）＋ -ate（动词词尾）＋ -ive（……的）", "公开表露感情的；感情外露的")
            ]),
        new("root-rid", "root", "表达与感知", "rid", "rid", ["rid"], "词根",
            "笑",
            "rid 表示「笑」：ridicule ＝ 嘲笑，deride ＝ 嘲笑，ridiculous ＝ 可笑的。",
            false,
            [
                new("ridicule", "rid（笑）＋ -icule（带轻蔑的小事物词尾）", "嘲笑；愚弄"),
                new("deride", "de-（离开、向下）＋ rid（笑）＋ -e（词尾）", "嘲笑；嘲弄"),
                new("ridiculous", "rid（笑）＋ -icule（带轻蔑的小事物词尾）", "可笑的")
            ]),
        new("root-vast", "root", "程度与数量", "vast", "vast", ["vast"], "词根",
            "空、荒废；巨大",
            "vast 表示「空、荒废」或「巨大」：vastness ＝ 巨大，devastate ＝ 毁坏，vastly ＝ 广大地。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("vastness", "vast（巨大）＋ -ness（性质、状态）", "巨大；广漠"),
                new("devastate", "de-（完全）＋ vast（荒空）＋ -ate（使）", "毁坏；使荒芜"),
                new("vastly", "vast（巨大的）＋ -ly（……地）", "广大地；极大地")
            ]),
        new("root-divid", "root", "高频核心词根", "divid", "divid", ["divid"], "词根",
            "分开",
            "divid 表示「分开」：divide ＝ 分开，individual ＝ 单独的，dividend ＝ 股息。",
            false,
            [
                new("divide", "divid（分开）＋ -e（词尾）", "分开；划分"),
                new("individual", "in-（不）＋ divid（分开）＋ -ual（与……有关的）", "单独的；一个人的"),
                new("dividend", "divid（分）＋ -end（应被……的）", "股息；被除数")
            ]),
        new("root-lev", "root", "高频核心词根", "lev", "lev", ["lev"], "词根",
            "轻、举起",
            "lev 表示「轻、举起」：relevant ＝ 有关的，elevator ＝ 电梯，elevate ＝ 举起。",
            false,
            [
                new("relevant", "re-（向回、加强）＋ lev（举起、抬高）＋ -ant（形容词后缀）", "有关的；中肯的"),
                new("elevator", "e-（向上、向外）＋ lev（轻、举起）＋ -ate（使）＋ -or（人或物）", "电梯；升降舵"),
                new("elevate", "e-（向上、向外）＋ lev（轻、举起）＋ -ate（使）", "举起；提升")
            ]),
        new("root-extrem", "root", "位置与方向", "extrem", "extrem", ["extrem"], "词根",
            "最外端",
            "extrem 表示「最外端」：extreme ＝ 极端的，extremity ＝ 端点，extremism ＝ 极端主义。",
            false,
            [
                new("extreme", "extrem（最外端）＋ -e（词尾）", "极端的；极度的"),
                new("extremity", "extrem(e)（最外端）＋ -ity（性质、程度）", "端点；手和足"),
                new("extremism", "extrem(e)（极端的）＋ -ism（思想、制度或行为倾向）", "极端主义；过激论")
            ]),
        new("root-frag", "root", "高频核心词根", "frag", "frag", ["frag"], "词根",
            "打破",
            "frag 表示「打破」：fragile ＝ 脆的，fragment ＝ 碎片，fragmentary ＝ 碎片的。",
            false,
            [
                new("fragile", "frag（打破）＋ -ile（有……能力的）", "脆的；易碎的"),
                new("fragment", "frag（打破）＋ -ment（结果、事物）", "碎片；片断或不完整部分"),
                new("fragmentary", "frag（打破）＋ -ment（结果、事物）＋ -ary（与……有关的）", "碎片的；片断的")
            ]),
        new("root-ident", "root", "程度与数量", "ident", "ident", ["ident", "ident-"], "词根",
            "相同",
            "ident 表示「相同」：identity ＝ 身份，identification ＝ 确认，identify ＝ 识别。",
            false,
            [
                new("identity", "ident（相同、同一）＋ -ity（性质）", "身份；同一性"),
                new("identification", "ident（相同、身份）＋ -ific-（使、辨定）＋ -ation（过程）", "确认；鉴定"),
                new("identify", "ident（相同）＋ -ify（使、确定）", "识别；确定")
            ]),
        new("root-irrit", "root", "表达与感知", "irrit", "irrit", ["irrit"], "词根",
            "刺激、激怒",
            "irrit 表示「刺激、激怒」：irritate ＝ 激怒，irritable ＝ 易怒的，irritating ＝ 气人的。",
            false,
            [
                new("irritate", "irrit（刺激、激怒）＋ -ate（动词词尾）", "激怒；刺激"),
                new("irritable", "irrit（激怒、刺激）＋ -able（容易……的）", "易怒的"),
                new("irritating", "irrit（刺激、激怒）＋ -ate（动词词尾）", "气人的；起刺激作用的")
            ]),
        new("root-jud", "root", "社会与公民", "jud", "jud", ["jud", "judic"], "词根",
            "判断、审判",
            "jud 表示「判断、审判」：judge ＝ 判断，judgement ＝ 判断，prejudice ＝ 成见。",
            false,
            [
                new("judge", "jud（法律判断）＋ -ge（词尾）", "判断；审判"),
                new("judgement", "jud（法律判断）＋ -ge（词尾）＋ -ment（行为、结果或状态）", "判断；判决"),
                new("prejudice", "pre-（预先）＋ jud（判断）＋ -ice（状态）", "成见")
            ]),
        new("root-margin", "root", "位置与方向", "margin", "margin", ["margin"], "词根",
            "边缘",
            "margin 表示「边缘」：marginal ＝ 边缘的，marginalized ＝ 使边缘化，marginally ＝ 在栏外。",
            false,
            [
                new("marginal", "margin（边缘）＋ -al（与……有关的）", "边缘的；末端的"),
                new("marginalized", "margin（边缘）＋ -al（相关的）＋ -ize（使）＋ -ed（已……的）", "使边缘化；忽略"),
                new("marginally", "margin（边缘）＋ -al（与……有关的）", "在栏外；在边缘")
            ]),
        new("root-maxim", "root", "程度与数量", "maxim", "maxim", ["maxim"], "词根",
            "最大",
            "maxim 表示「最大」：maximum ＝ 极大，maximize ＝ 取…最大值，maximal ＝ 最全面的。",
            false,
            [
                new("maximum", "maxim（最大）＋ -um（名词词尾）", "极大；最大量"),
                new("maximize", "maxim（最大）＋ -ize（使）", "取…最大值；对…极为重视"),
                new("maximal", "maxim（最大）＋ -al（……的）", "最全面的；最高的")
            ]),
        new("root-mon", "root", "表达与感知", "mon", "mon", ["mon"], "词根",
            "提醒、警告",
            "mon 表示「提醒、警告」：monument ＝ 纪念碑，summon ＝ 召唤，monumental ＝ 纪念碑的。",
            false,
            [
                new("monument", "mon（提醒）＋ -ument（物品）", "纪念碑；历史遗迹"),
                new("summon", "sum-（从下、暗中）＋ mon（提醒、告知）", "召唤；召集"),
                new("monumental", "mon（提醒）＋ -ument（物品）＋ -al（与……有关的）", "纪念碑的；作为纪念的")
            ]),
        new("root-cens", "root", "社会与公民", "cens", "cens", ["cens"], "词根",
            "评估、审查",
            "cens 表示「评估、审查」：censor ＝ 审查，census ＝ 人口普查，censorship ＝ 审查员的职权。",
            false,
            [
                new("censor", "cens（评估、审查）＋ -or（人）", "审查"),
                new("census", "cens（评估、登记）＋ -us（词尾）", "人口普查；户口普查"),
                new("censorship", "cens（评估、审查）＋ -or（人）＋ -ship（身份、关系或技能）", "审查员的职权；审查（制度）")
            ]),
        new("root-celebr", "root", "社会与公民", "celebr", "celebr", ["celebr"], "词根",
            "庆祝、隆重",
            "celebr 表示「庆祝、隆重」：celebrate ＝ 庆祝，celebrity ＝ 名人，celebration ＝ 庆祝。",
            false,
            [
                new("celebrate", "celebr（庆祝）＋ -ate（动词词尾）", "庆祝"),
                new("celebrity", "celebr（出名、庆祝）＋ -ity（状态、相关的人）", "名人；名声"),
                new("celebration", "celebr（庆祝）＋ -ate（动词词尾）＋ -ion（行为、结果）", "庆祝；庆祝会（仪式）")
            ]),
        new("root-circ", "root", "位置与方向", "circ", "circ", ["circ", "circul"], "词根",
            "圆、环绕",
            "circ 表示「圆、环绕」：circle ＝ 圆，circus ＝ 马戏团，circuit ＝ 巡回。",
            false,
            [
                new("circle", "circ（圆、环绕）＋ -le（小称词尾）", "圆；圆形物"),
                new("circus", "circ（圆、圈）＋ -us（词尾）", "马戏团；马戏"),
                new("circuit", "circ（圆）＋ it（走）", "巡回；线路")
            ]),
        new("root-authent", "root", "社会与公民", "authent", "authent", ["authent"], "词根",
            "真正的、原作的",
            "authent 表示「真正的、原作的」：authentic ＝ 真的，authenticate ＝ 证明是真实的、可靠的或有效的，authenticity ＝ 可靠性。",
            false,
            [
                new("authentic", "authent（本人、原本）＋ -ic（……的）", "真的；可靠的"),
                new("authenticate", "authent（本人、原本）＋ -ic（……的）＋ -ate（使……、进行……）", "证明是真实的、可靠的或有效的"),
                new("authenticity", "authent（本人、原本）＋ -ic（……的）＋ -ity（性质、程度）", "可靠性；确实性")
            ]),
        new("root-brilli", "root", "表达与感知", "brilli", "brilli", ["brilli"], "词根",
            "闪光",
            "brilli 表示「闪光」：brilliant ＝ 闪光的，brilliance ＝ （卓越的）才华，brilliantly ＝ 辉煌地。",
            false,
            [
                new("brilliant", "brilli（闪光）＋ -ant（处于……状态的）", "闪光的；光辉的"),
                new("brilliance", "brilli(ant)（光辉的）＋ -ance（性质名词词尾）", "（卓越的）才华；光亮"),
                new("brilliantly", "brilli（闪光）＋ -ant（处于……状态的）＋ -ly（……地）", "辉煌地；光亮地")
            ]),
        new("root-capit", "root", "位置与方向", "capit", "capit", ["capit"], "词根",
            "头",
            "capit 表示「头」：capital ＝ 首都，capitalism ＝ 资本主义，capitalist ＝ 资本家。",
            false,
            [
                new("capital", "capit（头）＋ -al（相关的）", "首都；大写字母"),
                new("capitalism", "capit（头）＋ -al（相关的）＋ -ism（思想、制度或行为方式）", "资本主义"),
                new("capitalist", "capit（头）＋ -al（相关的）＋ -ist（从事某事或持某主张的人）", "资本家；资本主义者")
            ]),
        new("root-ministr", "root", "社会与公民", "ministr", "ministr", ["ministr"], "词根",
            "服务、管理",
            "ministr 表示「服务、管理」：administrate ＝ 经营，administration ＝ 实行，administrative ＝ 行政的。",
            false,
            [
                new("administrate", "ad-（向、为）＋ ministr（服务、管理）＋ -ate（动词词尾）", "经营；实施"),
                new("administration", "ad-（向、为）＋ ministr（服务、管理）＋ -ate（动词词尾）＋ -ion（行为、结果）", "实行；管理"),
                new("administrative", "ad-（向、为）＋ ministr（服务、管理）＋ -ate（动词词尾）＋ -ive（……的）", "行政的；经营的")
            ]),
        new("root-fili", "root", "社会与公民", "fili", "fili", ["fili"], "词根",
            "儿子、子女",
            "fili 表示「儿子、子女」：affiliate ＝ （使）附属，affiliated ＝ 附属的，affiliation ＝ 加入。",
            false,
            [
                new("affiliate", "af-（使、向）＋ fili（儿子）＋ -ate（动词词尾）", "（使）附属；加入"),
                new("affiliated", "af-（向）＋ fili（儿子）＋ -ate（使成为）＋ -ed（……的）", "附属的；有关连的"),
                new("affiliation", "af-（使、向）＋ fili（儿子）＋ -ate（动词词尾）＋ -ion（行为、结果）", "加入；入会")
            ]),
        new("root-ali", "root", "程度与数量", "ali / alter / altern", "ali", ["ali", "alter", "altern"], "词根",
            "其他、另一个；轮流",
            "ali 表示「其他、另一个」或「轮流」：alien ＝ 外国的，alternate ＝ 交替，alteration ＝ 改动。它有几个不同的义项，看例词判断用的是哪一个。也写作 alter、altern。",
            false,
            [
                new("alien", "ali（其他）＋ -en（形容词词尾）", "外国的；相异的"),
                new("alternate", "altern（轮流）＋ -ate（词尾）", "交替；轮流"),
                new("alteration", "alter（另一个、其他）＋ -ation（行为、过程或结果）", "改动")
            ]),
        new("root-calor", "root", "程度与数量", "calor", "calor", ["calor"], "词根",
            "热",
            "calor 表示「热」：calory ＝ 卡路里（热量单位），caloric ＝ 热量的。",
            false,
            [
                new("calory", "calor（热）＋ -y（名词词尾）", "卡路里（热量单位）"),
                new("caloric", "calor（热）＋ -ic（……的）", "热量的；卡的")
            ]),
        new("root-decor", "root", "表达与感知", "decor", "decor", ["decor"], "词根",
            "装饰",
            "decor 表示「装饰」：decorate ＝ 装饰，decoration ＝ 装饰，decorative ＝ （物体或建筑）装饰性的。",
            false,
            [
                new("decorate", "decor（装饰、美观）＋ -ate（使）", "装饰；布置"),
                new("decoration", "decor（装饰、美观）＋ -ate（使）＋ -ion（行为、结果）", "装饰；装饰品"),
                new("decorative", "decor（装饰、美观）＋ -ate（使）＋ -ive（……的）", "（物体或建筑）装饰性的")
            ]),
        new("root-creas", "root", "程度与数量", "creas", "creas", ["creas"], "词根",
            "生长、增加",
            "creas 表示「生长、增加」：increase ＝ 增加，decrease ＝ 减少，increasingly ＝ 日益。",
            false,
            [
                new("increase", "in-（向内、加强）＋ creas（生长、增加）＋ -e", "增加；提高"),
                new("decrease", "de-（向下、减少）＋ creas（生长、增加）＋ -e", "减少；减少量"),
                new("increasingly", "in-（进入）＋ creas（生长）＋ -ing（具有……特点的）＋ -ly（……地）", "日益")
            ]),
        new("root-creat", "root", "高频核心词根", "creat", "creat", ["creat"], "词根",
            "创造",
            "creat 表示「创造」：creature ＝ 动物，creative ＝ 创造性的，creation ＝ 创造。",
            false,
            [
                new("creature", "creat(e)（创造、建造）＋ -ure（行为、状态或结果）", "动物；人"),
                new("creative", "creat(e)（创造、建造）＋ -ive（有……作用或倾向的）", "创造性的"),
                new("creation", "creat(e)（创造、建造）＋ -ion（行为、过程或结果）", "创造；创作物")
            ]),
        new("root-pred", "root", "社会与公民", "pred", "pred", ["pred"], "词根",
            "掠夺",
            "pred 表示「掠夺」：predator ＝ 食肉动物，predatory ＝ 食肉的，depredation ＝ 掠夺。",
            false,
            [
                new("predator", "pred（掠夺、捕获）＋ -ator（行为者）", "食肉动物；掠夺者"),
                new("predatory", "pred（掠夺、捕获）＋ -ator（行为者）＋ -y（有……特点的）", "食肉的；掠夺的"),
                new("depredation", "de-（加强、拿走）＋ pred（掠夺）＋ -ation（行为）", "掠夺；破坏")
            ]),
        new("root-plor", "root", "表达与感知", "plor", "plor", ["plor"], "词根",
            "哭喊",
            "plor 表示「哭喊」：implore ＝ 恳求或乞求，deplore ＝ 悲叹，deplorable ＝ 可叹的。",
            false,
            [
                new("implore", "im-（向、加强）＋ plor（哭喊）＋ -e", "恳求或乞求"),
                new("deplore", "de-（加强）＋ plor（哭）＋ -e（词尾）", "悲叹；谴责"),
                new("deplorable", "de-（加强）＋ plor（哭）＋ -e（词尾）", "可叹的；凄惨的")
            ]),
        new("root-sper", "root", "表达与感知", "sper", "sper", ["sper"], "词根",
            "希望",
            "sper 表示「希望」：desperate ＝ 令人绝望的，desperately ＝ 拼命地，prosper ＝ 繁盛。",
            false,
            [
                new("desperate", "de-（失去）＋ sper（希望）＋ -ate（……的）", "令人绝望的；非常严重的"),
                new("desperately", "de-（失去）＋ sper（希望）＋ -ate（……的）＋ -ly（……地）", "拼命地；绝望地"),
                new("prosper", "pro-（顺着）＋ sper（希望）", "繁盛；成功")
            ]),
        new("root-destin", "root", "方向与时间", "destin", "destin", ["destin"], "词根",
            "确定、注定",
            "destin 表示「确定、注定」：destination ＝ 目的地，destiny ＝ 命运，destined ＝ 命定的。",
            false,
            [
                new("destination", "destin（指定去向）＋ -ation（地点、结果）", "目的地"),
                new("destiny", "destin（确定、安排）＋ -y（名词词尾）", "命运"),
                new("destined", "destin(e)（注定、预定）＋ -ed（已经……的、具有……的）", "命定的；注定的")
            ]),
        new("root-tach", "root", "高频核心词根", "tach", "tach", ["tach"], "词根",
            "系、附着",
            "tach 表示「系、附着」：detach ＝ 分离，detachable ＝ 可分开的，detachment ＝ 冷漠。",
            false,
            [
                new("detach", "de-（分开）＋ tach（系、附着）", "分离；派遣"),
                new("detachable", "de-（分开）＋ tach（系、附着）＋ -able（能……的、值得……的）", "可分开的"),
                new("detachment", "de-（分开）＋ tach（系、附着）＋ -ment（行为、结果或状态）", "冷漠；公正")
            ]),
        new("root-vot", "root", "社会与公民", "vot", "vot", ["vot"], "词根",
            "发誓、许愿",
            "vot 表示「发誓、许愿」：devote ＝ 奉献，devotion ＝ 热爱，voter ＝ 选举人。",
            false,
            [
                new("devote", "de-（完全）＋ vot（许愿、立誓）＋ e", "奉献；致力于"),
                new("devotion", "de-（完全）＋ vot（许愿、立誓）＋ e", "热爱；献身"),
                new("voter", "vot(e)（发誓）＋ -er（做某事的人或工具）", "选举人；有投票权者")
            ]),
        new("root-orient", "root", "位置与方向", "orient", "orient", ["orient"], "词根",
            "东方、定方向",
            "orient 表示「东方、定方向」：disorient ＝ 使（某人）迷失方向，reorient ＝ 使适应，orientation ＝ 方向。",
            false,
            [
                new("disorient", "dis-（去掉）＋ orient（定方向）", "使（某人）迷失方向"),
                new("reorient", "re-（重新、再次）＋ orient（确定方向）", "使适应；再调整"),
                new("orientation", "orient（东方；定方向）＋ -ate（使……）＋ -ion（行为、结果）", "方向；定向")
            ]),
        new("root-eco", "root", "社会与公民", "eco", "eco", ["eco", "eco-"], "词根",
            "家、生态环境",
            "eco 表示「家、生态环境」：economy ＝ 经济，economic ＝ 经济的，ecological ＝ 生态（学）的。",
            false,
            [
                new("economy", "eco（栖居地、环境）＋ -nomy（规则、管理）", "经济；经济情况"),
                new("economic", "eco（家、资源）＋ nom（管理、规则）＋ -ic（相关的）", "经济的；经济学的"),
                new("ecological", "eco（栖息环境）＋ log（研究）＋ -ical（相关的）", "生态（学）的")
            ]),
        new("root-ego", "root", "表达与感知", "ego", "ego", ["ego"], "词根",
            "自我",
            "ego 表示「自我」：egoism ＝ 利己主义，egoist ＝ 自我主义者。",
            false,
            [
                new("egoism", "ego（自己）＋ -ism（思想、制度或行为方式）", "利己主义"),
                new("egoist", "ego（自己）＋ -ist（从事某事或持某主张的人）", "自我主义者；利己主义者")
            ]),
        new("root-limin", "root", "位置与方向", "limin", "limin", ["limin"], "词根",
            "门槛",
            "limin 表示「门槛」：eliminate ＝ 消除，preliminary ＝ 初步的，elimination ＝ 排除。",
            false,
            [
                new("eliminate", "e-（向外）＋ limin（门槛）＋ -ate（使）", "消除；忽略"),
                new("preliminary", "pre-（在前）＋ limin（门槛）＋ -ary（相关的）", "初步的；预备的"),
                new("elimination", "e-（向外）＋ limin（门槛）＋ -ate（使）＋ -ion（行为、结果）", "排除；除去")
            ]),
        new("root-gage", "root", "社会与公民", "gage", "gage", ["gage"], "词根",
            "抵押、保证",
            "gage 表示「抵押、保证」：engage ＝ 雇佣，mortgage ＝ 抵押，engagement ＝ 订婚。",
            false,
            [
                new("engage", "en-（使进入）＋ gage（承诺、保证）", "雇佣；吸引"),
                new("mortgage", "mort（死、终止）＋ gage（抵押、担保）", "抵押"),
                new("engagement", "en-（使进入）＋ gage（承诺、保证）＋ -ment（行为、结果或状态）", "订婚；约会")
            ]),
        new("root-viron", "root", "位置与方向", "viron", "viron", ["viron"], "词根",
            "周围",
            "viron 表示「周围」：environment ＝ 环境，environmental ＝ 自然环境的。",
            false,
            [
                new("environment", "en-（在……中）＋ viron（圈、周围）＋ -ment（行为、结果或状态）", "环境"),
                new("environmental", "en-（在……中）＋ viron（圈、周围）＋ -ment（行为、结果或状态）＋ -al（与……有关的）", "自然环境的；环保的")
            ]),
        new("root-libr", "root", "表达与感知", "libr", "libr", ["libr"], "词根",
            "书；平衡",
            "libr 表示「书」或「平衡」：library ＝ 图书馆，librarian ＝ 图书馆馆长，equilibrium ＝ 平衡。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("library", "libr（书）＋ -ary（存放某物的地方）", "图书馆；文库"),
                new("librarian", "libr（书）＋ -arian（从事相关工作的人）", "图书馆馆长；图书馆管理员"),
                new("equilibrium", "equi-（相等）＋ libr（天平）＋ -ium（状态）", "平衡；（心情、感情等）平静")
            ]),
        new("root-radic", "root", "高频核心词根", "radic", "radic", ["radic"], "词根",
            "根",
            "radic 表示「根」：radical ＝ 根本的，eradicate ＝ 摧毁，eradication ＝ 根除。",
            false,
            [
                new("radical", "radic（根）＋ -al（相关的）", "根本的；激进的"),
                new("eradicate", "e-（向外）＋ radic（根）＋ -ate（动词或形容词词尾）", "摧毁"),
                new("eradication", "e-（向外）＋ radic（根）＋ -ate（使……、进行……）＋ -ion（行为、结果）", "根除；消灭")
            ]),
        new("root-eth", "root", "社会与公民", "eth", "eth", ["eth"], "词根",
            "风俗、品格",
            "eth 表示「风俗、品格」：ethical ＝ 道德的，ethic ＝ 道德规范，ethically ＝ 伦理（学）上。",
            false,
            [
                new("ethical", "eth（风俗、品格）＋ -ic（……的）＋ -al（与……有关的）", "道德的；伦理的"),
                new("ethic", "eth（风俗、品格）＋ -ic（……的）", "道德规范；伦理"),
                new("ethically", "eth（风俗、品格）＋ -ic（……的）＋ -al（与……有关的）＋ -ly（……地）", "伦理（学）上")
            ]),
        new("root-vac", "root", "程度与数量", "vac / vacu / void", "vac", ["vac", "vacu", "void"], "词根",
            "空",
            "vac 表示「空」：avoid ＝ 避免，vacant ＝ 空的，vacuum ＝ 真空。也写作 vacu、void。",
            false,
            [
                new("avoid", "a-（使）＋ void（空的）", "避免；避开"),
                new("vacant", "vac（空）＋ -ant（……的、相关的人）", "空的；空闲的"),
                new("vacuum", "vacu（空）＋ -um（名词词尾）", "真空；真空吸尘器")
            ]),
        new("root-vad", "root", "高频核心词根", "vad / vas", "vad", ["vad", "vas"], "词根",
            "走",
            "vad 表示「走」：invade ＝ 侵略，invasion ＝ 侵犯，evade ＝ 逃避。也写作 vas。",
            false,
            [
                new("invade", "in-（向内、进入）＋ vad（走）＋ -e（词尾）", "侵略；侵袭"),
                new("invasion", "in-（向内）＋ vas（走）＋ -ion（行为）", "侵犯；入侵"),
                new("evade", "e-（向外）＋ vad（走）＋ -e（词尾）", "逃避；规避")
            ]),
        new("root-excel", "root", "程度与数量", "excel", "excel", ["excel"], "词根",
            "超出、胜过",
            "excel 表示「超出、胜过」：excellent ＝ 优秀的，excellence ＝ 优秀，excellently ＝ 优秀地。",
            false,
            [
                new("excellent", "excel（胜过、优于）＋ -ent（做……的；相关的人）", "优秀的"),
                new("excellence", "excel（胜过、擅长）＋ -lence（性质名词词尾）", "优秀；长处"),
                new("excellently", "excel（胜过、优于）＋ -ent（做……的；相关的人）", "优秀地；杰出地")
            ]),
        new("root-ert", "root", "高频核心词根", "ert", "ert", ["ert"], "词根",
            "伸出、用力",
            "ert 表示「伸出、用力」：exert ＝ 运用，exertion ＝ 努力，inertia ＝ 惯性。",
            false,
            [
                new("exert", "ex-（向外）＋ ert（伸出）", "运用；施以影响"),
                new("exertion", "ex-（向外）＋ ert（伸出）＋ -ion（行为、过程或结果）", "努力；发挥"),
                new("inertia", "in-（不、缺乏）＋ ert（伸出）＋ -ia（状态名词后缀）", "惯性；惰性")
            ]),
        new("root-haust", "root", "高频核心词根", "haust", "haust", ["haust"], "词根",
            "抽出、汲取",
            "haust 表示「抽出、汲取」：exhaust ＝ 耗尽，exhaustion ＝ 精疲力竭，exhaustive ＝ 全面的。",
            false,
            [
                new("exhaust", "ex-（向外）＋ haust（抽、汲取）", "耗尽；排出"),
                new("exhaustion", "ex-（向外）＋ haust（抽、汲取）＋ -ion（行为、过程或结果）", "精疲力竭；疲劳"),
                new("exhaustive", "ex-（向外）＋ haust（抽、汲取）＋ -ive（有……作用或倾向的）", "全面的")
            ]),
        new("root-femin", "root", "社会与公民", "femin", "femin", ["femin"], "词根",
            "女性",
            "femin 表示「女性」：feminine ＝ 女性的，feminism ＝ 女权运动，feminist ＝ 女权主义者。",
            false,
            [
                new("feminine", "femin（女性）＋ -ine（与……有关的）", "女性的；妇女（似）的"),
                new("feminism", "femin（女性）＋ -ism（主张、思想）", "女权运动；女权主义"),
                new("feminist", "femin（女性）＋ -ist（某种主张的支持者）", "女权主义者")
            ]),
        new("root-fertil", "root", "高频核心词根", "fertil", "fertil", ["fertil"], "词根",
            "肥沃、能生产",
            "fertil 表示「肥沃、能生产」：fertilizer ＝ 肥料，fertility ＝ （土地的）肥沃，fertiliser ＝ 化肥（等于fertilizer）。",
            false,
            [
                new("fertilizer", "fertil(e)（肥沃的）＋ -ize（使……）", "肥料"),
                new("fertility", "fertil(e)（肥沃）＋ -ity（性质、程度）", "（土地的）肥沃；肥力"),
                new("fertiliser", "fertil(e)（肥沃的）＋ -ise（使……）", "化肥（等于fertilizer）")
            ]),
        new("root-fortun", "root", "社会与公民", "fortun", "fortun", ["fortun"], "词根",
            "运气、财富",
            "fortun 表示「运气、财富」：fortune ＝ 运气，fortunate ＝ 交好运的，fortunately ＝ 幸运地。",
            false,
            [
                new("fortune", "fortun（机遇、运气）＋ -e（词尾）", "运气；财富"),
                new("fortunate", "fortun（运气）＋ -ate（拥有……的）", "交好运的；幸运的"),
                new("fortunately", "fortun（运气）＋ -ate（拥有……的）＋ -ly（……地）", "幸运地；幸亏")
            ]),
        new("root-frustr", "root", "表达与感知", "frustr", "frustr", ["frustr"], "词根",
            "徒劳",
            "frustr 表示「徒劳」：frustrate ＝ 使不成功，frustrating ＝ 使人沮丧的，frustration ＝ 挫折。",
            false,
            [
                new("frustrate", "frustr（徒劳、受骗）＋ -ate（使）", "使不成功；使受挫折"),
                new("frustrating", "frustr（徒劳、受骗）＋ -ate（使）", "使人沮丧的；令人泄气的"),
                new("frustration", "frustr（徒劳、受骗）＋ -ate（使）＋ -ion（行为、结果）", "挫折；失败")
            ]),
        new("root-genu", "root", "高频核心词根", "genu", "genu", ["genu"], "词根",
            "天生的、真正的",
            "genu 表示「天生的、真正的」：genuine ＝ 真实的，genuinely ＝ 真正地，genuineness ＝ 真正。",
            false,
            [
                new("genuine", "genu（天生、本来）＋ -ine（……的）", "真实的；诚恳的"),
                new("genuinely", "genu（天生、本来）＋ -ine（……的）＋ -ly（……地）", "真正地；诚实地"),
                new("genuineness", "genu（天生、本来）＋ -ine（……的）＋ -ness（性质、状态）", "真正；真挚")
            ]),
        new("root-govern", "root", "社会与公民", "govern", "govern", ["govern"], "词根",
            "统治、掌舵",
            "govern 表示「统治、掌舵」：government ＝ 政府，governor ＝ 统治者，governance ＝ 统治。",
            false,
            [
                new("government", "govern（统治、支配）＋ -ment（行为、结果或状态）", "政府；治理的形式"),
                new("governor", "govern（统治、支配）＋ -or（做某事的人或装置）", "统治者；调节器"),
                new("governance", "govern（治理）＋ -ance（方式、过程）", "统治；管理")
            ]),
        new("root-harmon", "root", "表达与感知", "harmon", "harmon", ["harmon"], "词根",
            "和谐",
            "harmon 表示「和谐」：harmonise ＝ 使 … 和谐，harmonious ＝ 和谐的，philharmonic ＝ 爱好音乐的。",
            false,
            [
                new("harmonise", "harmon（和谐）＋ -ise（使）", "使 … 和谐；协调"),
                new("harmonious", "harmon(y→i)（和谐）＋ -ous（具有……性质的）", "和谐的；和睦的"),
                new("philharmonic", "phil-（爱）＋ harmon（和谐）＋ -ic（……的）", "爱好音乐的；交响乐团的")
            ]),
        new("root-horr", "root", "表达与感知", "horr", "horr", ["horr"], "词根",
            "发抖、害怕",
            "horr 表示「发抖、害怕」：horrible ＝ 可怕的，horror ＝ 惊骇，horrify ＝ 使恐惧。",
            false,
            [
                new("horrible", "horr（发抖、恐惧）＋ -ible（令人……的）", "可怕的；极讨厌的"),
                new("horror", "horr（发抖）＋ -or（人或事物）", "惊骇；惨状"),
                new("horrify", "horr（发抖）＋ -ify（使成为）", "使恐惧；惊骇")
            ]),
        new("root-humil", "root", "程度与数量", "humil", "humil", ["humil"], "词根",
            "低",
            "humil 表示「低」：humiliate ＝ 使 … 蒙羞，humility ＝ 谦卑，humiliation ＝ 丢脸。",
            false,
            [
                new("humiliate", "humil（低）＋ -iate（使）", "使 … 蒙羞；使丢脸"),
                new("humility", "humil（低、谦逊）＋ -ity（品质）", "谦卑"),
                new("humiliation", "humil（低）＋ -iate（使）", "丢脸；蒙羞")
            ]),
        new("root-idi", "root", "表达与感知", "idi", "idi", ["idi"], "词根",
            "自己的、个人的",
            "idi 表示「自己的、个人的」：idiom ＝ 成语，idiot ＝ 白痴，idiotic ＝ 白痴的。",
            false,
            [
                new("idiom", "idi（自己的）＋ -om（事物词尾）", "成语；土话"),
                new("idiot", "idi（自己的）＋ -ot（人）", "白痴；笨蛋"),
                new("idiotic", "idi（自己的）＋ -ot（人）", "白痴的；愚蠢的")
            ]),
        new("root-gnor", "root", "表达与感知", "gnor", "gnor", ["gnor", "gnost"], "词根",
            "知道",
            "gnor 表示「知道」：ignore ＝ 驳回诉讼，ignorant ＝ 无知的，ignorance ＝ 无知。",
            false,
            [
                new("ignore", "i-（不）＋ gnor（知道）＋ -e（词尾）", "驳回诉讼"),
                new("ignorant", "i-（不）＋ gnor（知道）＋ -ant（处于……状态的）", "无知的；愚昧的"),
                new("ignorance", "i-（不）＋ gnor（知道）＋ -ance（状态）", "无知；愚昧")
            ]),
        new("root-imit", "root", "表达与感知", "imit", "imit", ["imit"], "词根",
            "模仿",
            "imit 表示「模仿」：imitate ＝ 模仿，imitation ＝ 模仿，imitative ＝ 模仿的。",
            false,
            [
                new("imitate", "imit（模仿）＋ -ate（做）", "模仿；仿造"),
                new("imitation", "imit（模仿）＋ -ate（做）＋ -ion（行为、结果）", "模仿；仿制品"),
                new("imitative", "imit（模仿）＋ -ate（做）＋ -ive（……的）", "模仿的")
            ]),
        new("root-imperi", "root", "社会与公民", "imperi", "imperi", ["imperi"], "词根",
            "帝国、统治",
            "imperi 表示「帝国、统治」：imperial ＝ 皇帝的，imperialism ＝ 帝国主义，imperialist ＝ 帝国主义者。",
            false,
            [
                new("imperial", "imperi（统治、帝国）＋ -al（……的）", "皇帝的；帝国的"),
                new("imperialism", "imperi（统治、帝国）＋ -al（……的）＋ -ism（思想、制度或行为方式）", "帝国主义"),
                new("imperialist", "imperi（统治、帝国）＋ -al（……的）＋ -ist（从事某事或持某主张的人）", "帝国主义者")
            ]),
        new("root-flate", "root", "高频核心词根", "flate", "flate", ["flate"], "词根",
            "吹",
            "flate 表示「吹」：inflate ＝ 使充气，inflation ＝ （充气而引起的）膨胀，inflatable ＝ 必须充气才能使用的。",
            false,
            [
                new("inflate", "in-（向内）＋ flate（吹）", "使充气；使通货膨胀"),
                new("inflation", "in-（向内）＋ flate（吹）", "（充气而引起的）膨胀；通货膨胀"),
                new("inflatable", "in-（向内）＋ flate（吹）", "必须充气才能使用的；可充气的")
            ]),
        new("root-insul", "root", "位置与方向", "insul", "insul", ["insul"], "词根",
            "岛",
            "insul 表示「岛」：insulate ＝ 隔离，insulator ＝ 绝缘、隔热或隔音等的物质或装置，insulation ＝ 隔离。",
            false,
            [
                new("insulate", "insul（岛）＋ -ate（使）", "隔离；使绝缘"),
                new("insulator", "insul（岛）＋ -ate（使）＋ -or（人或物）", "绝缘、隔热或隔音等的物质或装置"),
                new("insulation", "insul（岛）＋ -ate（使）＋ -ion（行为、结果）", "隔离；绝缘")
            ]),
        new("root-intim", "root", "位置与方向", "intim", "intim", ["intim"], "词根",
            "最里面的",
            "intim 表示「最里面的」：intimate ＝ 亲密的，intimacy ＝ 亲密，intimately ＝ 熟悉地。",
            false,
            [
                new("intimate", "intim（最里面）＋ -ate（……的）", "亲密的；私人的"),
                new("intimacy", "intim（最里面、亲近）＋ -acy（关系、状态）", "亲密；亲昵行为"),
                new("intimately", "intim（最里面）＋ -ate（……的）＋ -ly（……地）", "熟悉地；亲密地")
            ]),
        new("root-tuit", "root", "表达与感知", "tuit", "tuit", ["tuit"], "词根",
            "看、注视",
            "tuit 表示「看、注视」：intuition ＝ 直觉，intuitive ＝ 有直觉力的，intuitively ＝ 直觉地。",
            false,
            [
                new("intuition", "in-（向内）＋ tuit（看）＋ -ion（认识）", "直觉；凭直觉感知的知识"),
                new("intuitive", "in-（向内）＋ tuit（看）＋ -ive（……的）", "有直觉力的；凭直觉获知的"),
                new("intuitively", "in-（向内）＋ tuit（看）＋ -ive（……的）＋ -ly（……地）", "直觉地；直观地")
            ]),
        new("root-vestig", "root", "高频核心词根", "vestig", "vestig", ["vestig"], "词根",
            "足迹",
            "vestig 表示「足迹」：investigate ＝ 调查，investigator ＝ 调查者，investigation ＝ 调查。",
            false,
            [
                new("investigate", "in-（进入、沿着）＋ vestig（足迹）＋ -ate（动词词尾）", "调查；研究"),
                new("investigator", "in-（进入、沿着）＋ vestig（足迹）＋ -ate（动词词尾）＋ -or（人或物）", "调查者；审查者"),
                new("investigation", "in-（进入、沿着）＋ vestig（足迹）＋ -ate（动词词尾）＋ -ion（行为、结果）", "调查")
            ]),
        new("root-vest", "root", "社会与公民", "vest", "vest", ["vest"], "词根",
            "衣服、穿",
            "vest 表示「衣服、穿」：invest ＝ 投资，investment ＝ 投资，investor ＝ 投资者。",
            false,
            [
                new("invest", "in-（向内、进入）＋ vest（穿衣、衣服）", "投资；耗费"),
                new("investment", "in-（向内、进入）＋ vest（穿衣、衣服）＋ -ment（行为、结果或状态）", "投资"),
                new("investor", "in-（向内、进入）＋ vest（穿衣、衣服）＋ -or（做某事的人或装置）", "投资者")
            ]),
        new("root-herit", "root", "社会与公民", "herit", "herit", ["herit"], "词根",
            "继承",
            "herit 表示「继承」：inherit ＝ 继承，heritage ＝ 遗产，inheritance ＝ 继承物。",
            false,
            [
                new("inherit", "in-（进入）＋ herit（继承人）", "继承；遗传而得"),
                new("heritage", "herit（继承）＋ -age（事物集合）", "遗产；传统"),
                new("inheritance", "in-（进入）＋ herit（继承人）＋ -ance（行为、状态）", "继承物")
            ]),
        new("root-hospit", "root", "社会与公民", "hospit", "hospit", ["hospit"], "词根",
            "客人、接待",
            "hospit 表示「客人、接待」：hospital 原是接待客人和病人的地方＝医院，hospitality 待客之道＝殷勤好客，hospitable 好客的。",
            false,
            [
                new("hospital", "hospit（客人）＋ -al（场所词尾）", "医院"),
                new("hospitality", "hospit（接待客人）＋ -ality（性质）", "殷勤；（提供给客人的）食宿招待"),
                new("hospitable", "hospit（接待）＋ -able（……的）", "热情友好的；适宜的")
            ]),
        new("root-lumin", "root", "表达与感知", "lumin / lustr", "lumin", ["lumin", "lustr"], "词根",
            "光、照亮",
            "lumin 表示「光、照亮」：illustrate ＝ 给…加插图，luminous ＝ 发光的，illuminate ＝ 使明亮。也写作 lustr。",
            false,
            [
                new("illustrate", "il-（使、加强）＋ lustr（照亮）＋ -ate（动词词尾）", "给…加插图；说明"),
                new("luminous", "lumin（光）＋ -ous（具有……的）", "发光的；明亮的"),
                new("illuminate", "il-（向、加强）＋ lumin（光）＋ -ate（使）", "使明亮；照亮")
            ]),
        new("root-mun", "root", "社会与公民", "mun / immun", "mun", ["mun", "immun"], "词根",
            "公共的、义务",
            "mun 表示「公共的、义务」：immune ＝ 免疫的，immunity ＝ 免疫力，immunize ＝ 使免疫。也写作 immun。",
            false,
            [
                new("immune", "im-（不、免于）＋ mun（义务、负担）＋ -e（词尾）", "免疫的；免于……的"),
                new("immunity", "immun(e)（公共的）＋ -ity（性质、程度）", "免疫力；免除"),
                new("immunize", "immun(e)（公共的）＋ -ize（使成为……）", "使免疫；赋予免疫性")
            ]),
        new("root-milit", "root", "社会与公民", "milit", "milit", ["milit"], "词根",
            "军事、作战",
            "milit 表示「军事、作战」：military ＝ 军事的，militant ＝ 好战的，militia ＝ 义勇军。",
            false,
            [
                new("military", "milit（士兵、战争）＋ -ary（相关的）", "军事的；军人的"),
                new("militant", "milit（作战）＋ -ant（……的、人）", "好战的"),
                new("militia", "milit（军事）＋ -ia（集体名词词尾）", "义勇军；国民军")
            ]),
        new("root-nav", "root", "位置与方向", "nav / naut", "nav", ["nav", "naut"], "词根",
            "船、航行",
            "nav 表示「船、航行」：navy ＝ 海军，astronaut ＝ 宇航员，naval ＝ 海军的。也写作 naut。",
            false,
            [
                new("navy", "nav（船）＋ -y（名词或形容词词尾）", "海军"),
                new("astronaut", "astro（星、太空）＋ naut（航行者）", "宇航员"),
                new("naval", "nav（船）＋ -al（与……有关的）", "海军的；军舰的")
            ]),
        new("root-liter", "root", "表达与感知", "liter / litera", "liter", ["liter", "litera"], "词根",
            "字母、文字",
            "liter 表示「字母、文字」：literary ＝ 文学的，literature ＝ 文学，literal ＝ 逐字的。也写作 litera。",
            false,
            [
                new("literary", "litera（字母、阅读）＋ -ry（词尾）", "文学的；精通文学的"),
                new("literature", "litera（字母、阅读）＋ -ture（行为、结果）", "文学；文献"),
                new("literal", "liter（字母、文字）＋ -al（……的）", "逐字的；字面上的")
            ]),
        new("root-imag", "root", "表达与感知", "imag / imagin", "imag", ["imag", "imagin"], "词根",
            "形象、想象",
            "imag 表示「形象、想象」：imagine ＝ 想像，image ＝ 影像，imaginary ＝ 想像中的。也写作 imagin。",
            false,
            [
                new("imagine", "imag（形象、相似）＋ -ine（相关的）", "想像；猜想"),
                new("image", "imag（形象、相似）＋ -e（词尾）", "影像；肖像"),
                new("imaginary", "imagin（想象）＋ -ary（……的）", "想像中的")
            ]),
        new("root-narr", "root", "表达与感知", "narr / narrat", "narr", ["narr", "narrat"], "词根",
            "讲述",
            "narr 表示「讲述」：narrate ＝ 讲（故事），narrator ＝ 叙述者，narration ＝ 叙述。也写作 narrat。",
            false,
            [
                new("narrate", "narr（讲述、使知道）＋ -ate（动词词尾）", "讲（故事）"),
                new("narrator", "narr（讲述、使知道）＋ -ate（动词词尾）＋ -or（人或物）", "叙述者；解说员"),
                new("narration", "narrat(e)（讲述）＋ -ion（行为、过程或结果）", "叙述；故事")
            ]),
        new("root-prov", "root", "表达与感知", "prov / prove", "prov", ["prov", "prove"], "词根",
            "证明、检验",
            "prov 表示「证明、检验」：approve ＝ 批准，approval ＝ 赞成，disprove ＝ 反驳。也写作 prove。",
            false,
            [
                new("approve", "ap-（加强）＋ prove（证明、检验）", "批准；赞成"),
                new("approval", "ap-（加强）＋ prove（证明、检验）", "赞成；批准"),
                new("disprove", "dis-（解除、分开）＋ prove（证实）", "反驳")
            ]),
        new("root-lud", "root", "表达与感知", "lud / lus", "lud", ["lud", "lus"], "词根",
            "玩、戏弄",
            "lud 表示「玩、戏弄」：illusion ＝ 幻觉，delusion ＝ 错觉，elude ＝ 逃避。也写作 lus。",
            false,
            [
                new("illusion", "il-（不）＋ lus（玩）＋ -ion（行为、状态或结果）", "幻觉；错误的观念或信仰"),
                new("delusion", "de-（离开、向下）＋ lus（玩）＋ -ion（行为、状态或结果）", "错觉；幻想"),
                new("elude", "e-（向外）＋ lud（玩）＋ -e（词尾）", "逃避")
            ]),
        new("root-phys", "root", "高频核心词根", "phys / physic / physio", "phys", ["phys", "physic", "physio"], "词根",
            "自然、身体",
            "phys 表示「自然、身体」：physics ＝ 物理学，physical ＝ 身体的，physically ＝ 体格上。也写作 physic、physio。",
            false,
            [
                new("physics", "phys（自然）＋ -ics（学科）", "物理学；物理现象"),
                new("physical", "phys（自然、身体）＋ -ical（相关的）", "身体的；物质的"),
                new("physically", "phys（自然、身体）＋ -ical（相关的）＋ -ly（……地）", "体格上；完全地")
            ]),
        new("root-soph", "root", "表达与感知", "soph / sophist", "soph", ["soph", "sophist"], "词根",
            "智慧",
            "soph 表示「智慧」：philosopher ＝ 哲学家，sophisticated ＝ 老练的，philosophical ＝ 哲学的。也写作 sophist。",
            false,
            [
                new("philosopher", "philo（爱）＋ soph（智慧）＋ -er（人）", "哲学家；思想家"),
                new("sophisticated", "sophist（智者、诡辩者）＋ -icate（使……）", "老练的；老于世故的"),
                new("philosophical", "philo（爱）＋ soph（智慧）＋ -ical（与……有关的）", "哲学的；达观的")
            ]),
        new("root-phil", "root", "表达与感知", "phil / philo", "phil", ["phil", "philo"], "词根",
            "爱",
            "phil 表示「爱」：philosophy ＝ 哲学，philosopher ＝ 哲学家，philanthropy ＝ 博爱主义。也写作 philo。",
            false,
            [
                new("philosophy", "philo（爱）＋ sophy（智慧）", "哲学；人生哲学"),
                new("philosopher", "philo（爱）＋ soph（智慧）＋ -er（人）", "哲学家；思想家"),
                new("philanthropy", "phil（爱）＋ anthrop（人）＋ -y（名词后缀）", "博爱主义；善心")
            ]),
        new("root-iatr", "root", "社会与公民", "iatr", "iatr", ["iatr"], "词根",
            "治疗、医生",
            "iatr 表示「治疗、医生」：psychiatric ＝ 精神病的，paediatrics ＝ 小儿科，psychiatrist ＝ 精神病专家。",
            false,
            [
                new("psychiatric", "psych（心理）＋ iatr（治疗）＋ -ic（……的）", "精神病的；治疗精神病的"),
                new("paediatrics", "paed（儿童）＋ iatr（治疗）＋ -ics（学科）", "小儿科"),
                new("psychiatrist", "psych（心理）＋ iatr（治疗）＋ -ist（专业人员）", "精神病专家")
            ]),
        new("root-mort", "root", "社会与公民", "mort", "mort", ["mort"], "词根",
            "死亡",
            "mort 表示「死亡」：mortal ＝ 凡人，mortgage ＝ 抵押，mortality ＝ 死亡率。",
            false,
            [
                new("mortal", "mort（死亡）＋ -al（与……有关的）", "凡人"),
                new("mortgage", "mort（死、终止）＋ gage（抵押、担保）", "抵押"),
                new("mortality", "mort（死亡）＋ -al（与……有关的）＋ -ity（性质、程度）", "死亡率；死亡数目")
            ]),
        new("root-celer", "root", "程度与数量", "celer", "celer", ["celer"], "词根",
            "快速",
            "celer 表示「快速」：accelerate ＝ （使）加快，decelerate ＝ （使）减速，acceleration ＝ 加速。",
            false,
            [
                new("accelerate", "ac-（加强）＋ celer（快）＋ -ate（使……）", "（使）加快"),
                new("decelerate", "de-（降低）＋ celer（快）＋ -ate（动词后缀）", "（使）减速"),
                new("acceleration", "ac-（加强）＋ celer（快）＋ -ate（使……）＋ -ion（行为、结果）", "加速；促进")
            ]),
        new("root-cav", "root", "位置与方向", "cav", "cav", ["cav"], "词根",
            "空、洞",
            "cav 表示「空、洞」：cavity ＝ 洞，excavate ＝ 挖掘，excavation ＝ 挖掘。",
            false,
            [
                new("cavity", "cav（空、洞）＋ -ity（状态、空间名词词尾）", "洞；腔"),
                new("excavate", "ex-（向外）＋ cav（空洞）＋ -ate（使……）", "挖掘；开凿"),
                new("excavation", "ex-（向外）＋ cav（空、洞）＋ -ate（使……）＋ -ion（行为、结果）", "挖掘；发掘")
            ]),
        new("root-clin", "root", "位置与方向", "clin / cline", "clin", ["clin", "cline"], "词根",
            "倾斜、躺",
            "clin 表示「倾斜、躺」：clinic ＝ 诊所，decline ＝ 下降，incline ＝ 倾斜。也写作 cline。",
            false,
            [
                new("clinic", "clin（床、躺卧）＋ -ic（相关的）", "诊所；临床"),
                new("decline", "de-（离开、向下）＋ cline（倾斜）", "下降；衰退"),
                new("incline", "in-（向内、进入）＋ cline（倾斜）", "倾斜；倾向")
            ]),
        new("root-lapse", "root", "高频核心词根", "lapse / laps", "lapse", ["lapse", "laps"], "词根",
            "滑落",
            "lapse 表示「滑落」：collapse ＝ 倒塌，elapse ＝ 时间过去，relapse ＝ 再度堕落。也写作 laps。",
            false,
            [
                new("collapse", "col-（一起）＋ lapse（滑落、倒下）", "倒塌；瓦解"),
                new("elapse", "e-（向外、离去）＋ lapse（滑落）", "时间过去；消逝"),
                new("relapse", "re-（再次）＋ lapse（跌落、失误）", "再度堕落；再陷邪道")
            ]),
        new("root-sembl", "root", "程度与数量", "sembl", "sembl", ["sembl"], "词根",
            "相像；聚集",
            "sembl 表示「相像」或「聚集」：resemble ＝ 类似，resemblance ＝ 相似，assemble ＝ 集合。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("resemble", "re-（加强）＋ sembl（相像）＋ e", "类似"),
                new("resemblance", "re-（加强）＋ sembl（相像）＋ e", "相似"),
                new("assemble", "as-（向、使）＋ sembl（相像）＋ e（词尾）", "集合；装配")
            ]),
        new("root-merit", "root", "社会与公民", "merit", "merit", ["merit"], "词根",
            "应得、功绩",
            "merit 表示「应得、功绩」：meritorious ＝ 值得称赞的，meritocracy ＝ 知识界精华，meritocratic ＝ 精英管理的。",
            false,
            [
                new("meritorious", "merit（功绩）＋ -orious（具有……的）", "值得称赞的"),
                new("meritocracy", "merit（才干、功绩）＋ -ocracy（治理、选拔制度）", "知识界精华"),
                new("meritocratic", "merit（才能、功绩）＋ o（连接元音）＋ crat（掌权）＋ -ic（……的）", "精英管理的；贤能统治的")
            ]),
        new("root-meteor", "root", "位置与方向", "meteor", "meteor", ["meteor"], "词根",
            "高空、天气",
            "meteor 表示「高空、天气」：meteorology ＝ 气象学，meteorologist ＝ 气象学者，meteorite ＝ 陨星。",
            false,
            [
                new("meteorology", "meteor（大气现象）＋ -ology（学科）", "气象学"),
                new("meteorologist", "meteor（高空）＋ o（连接元音）＋ log（研究）＋ -ist（专家）", "气象学者"),
                new("meteorite", "meteor（高空）＋ -ite（石、物质）", "陨星")
            ]),
        new("root-mor", "root", "社会与公民", "mor", "mor", ["mor"], "词根",
            "风俗、品行",
            "mor 表示「风俗、品行」：moral ＝ 道德的，morality ＝ 道德，sophomore ＝ （中等、专科学校或大学的）二年级。",
            false,
            [
                new("moral", "mor（风俗）＋ -al（相关的）", "道德的；精神上的"),
                new("morality", "mor（风俗）＋ -al（相关的）＋ -ity（性质、程度）", "道德；品行"),
                new("sophomore", "soph（聪明、有学问）＋ mor（风俗）＋ -e（词尾）", "（中等、专科学校或大学的）二年级")
            ]),
        new("root-mount", "root", "位置与方向", "mount", "mount", ["mount"], "词根",
            "山、升高",
            "mount 表示「山、升高」：mountain ＝ 山脉，mountainous ＝ 多山的，mounting ＝ 装备。",
            false,
            [
                new("mountain", "mount（山、高起处）＋ -ain（名词词尾）", "山脉；山"),
                new("mountainous", "mount（山、高起处）＋ -ain（名词词尾）＋ -ous（具有……性质的）", "多山的；巨大的"),
                new("mounting", "mount（上升、装上）＋ -ing（活动、过程或事物）", "装备；上马")
            ]),
        new("root-nerv", "root", "高频核心词根", "nerv / neur", "nerv", ["nerv", "neur"], "词根",
            "神经",
            "nerv 表示「神经」：nervous ＝ 神经的，neuron ＝ 神经元，neurology ＝ 神经病学。也写作 neur。",
            false,
            [
                new("nervous", "nerv(e)（神经）＋ -ous（具有……性质的）", "神经的；紧张不安的"),
                new("neuron", "neur（神经）＋ -on（单位、细胞）", "神经元"),
                new("neurology", "neur（神经）＋ -ology（学科）", "神经病学")
            ]),
        new("root-numer", "root", "程度与数量", "numer", "numer", ["numer"], "词根",
            "数",
            "numer 表示「数」：numerous ＝ 许多的，numerical ＝ 数字的，numerically ＝ 数字上。",
            false,
            [
                new("numerous", "numer（数）＋ -ous（有……性质的）", "许多的"),
                new("numerical", "numer（数）＋ -ic（……的）＋ -al（与……有关的）", "数字的；用数字表示的"),
                new("numerically", "numer（数）＋ -ic（……的）＋ -al（与……有关的）＋ -ly（……地）", "数字上；用数表示地")
            ]),
        new("root-scur", "root", "表达与感知", "scur", "scur", ["scur"], "词根",
            "暗",
            "scur 表示「暗」：obscure ＝ 无名的，obscurity ＝ 不明，obscurely ＝ 费解地。",
            false,
            [
                new("obscure", "ob-（遮挡）＋ scur（暗）＋ e", "无名的；鲜为人知的"),
                new("obscurity", "ob-（遮挡）＋ scur（暗）＋ e", "不明；晦涩或不明的事物"),
                new("obscurely", "ob-（遮挡）＋ scur（暗）＋ e", "费解地；隐匿地")
            ]),
        new("root-occup", "root", "位置与方向", "occup", "occup", ["occup"], "词根",
            "占据",
            "occup 表示「占据」：occupation ＝ 工作，occupational ＝ 职业的，occupancy ＝ 占有。",
            false,
            [
                new("occupation", "occup（占据）＋ -ation（行为、状态）", "工作；职业"),
                new("occupational", "occup（占据）＋ -ation（行为、状态）＋ -al（与……有关的）", "职业的"),
                new("occupancy", "occup（占据）＋ -ancy（状态）", "占有；占用")
            ]),
        new("root-orb", "root", "位置与方向", "orb", "orb", ["orb"], "词根",
            "圆、轨道",
            "orb 表示「圆、轨道」：orbit ＝ 轨道，orbital ＝ 轨道的。",
            false,
            [
                new("orbit", "orb（圆）＋ -it（事物、运动词尾）", "轨道；眼眶"),
                new("orbital", "orb（圆）＋ -it（事物、运动词尾）＋ -al（与……有关的）", "轨道的；眼窝的")
            ]),
        new("root-sever", "root", "表达与感知", "sever", "sever", ["sever"], "词根",
            "严肃、严格",
            "sever 表示「严肃、严格」：persevere ＝ 坚忍，severity ＝ 严格，perseverance ＝ 坚持不懈。",
            false,
            [
                new("persevere", "per-（始终、完全）＋ sever（严肃、严格）＋ -e（词尾）", "坚忍"),
                new("severity", "sever(e)（严肃）＋ -ity（性质、程度）", "严格；严重"),
                new("perseverance", "per-（始终、完全）＋ sever（严肃、严格）＋ -e（词尾）", "坚持不懈；不屈不挠")
            ]),
        new("root-suas", "root", "表达与感知", "suas / suad", "suas", ["suas", "suad"], "词根",
            "劝说",
            "suas 表示「劝说」：persuasion ＝ 说服，persuasive ＝ 能说服的，persuasively ＝ 口才好地。也写作 suad。",
            false,
            [
                new("persuasion", "per-（完全）＋ suas（劝说）＋ -ion（行为、结果）", "说服；信念"),
                new("persuasive", "per-（完全）＋ suas（劝说）＋ -ive（有……作用的）", "能说服的；善于游说的"),
                new("persuasively", "per-（完全）＋ suas（劝说）＋ -ive（有……作用的）＋ -ly（……地）", "口才好地")
            ]),
        new("root-pract", "root", "高频核心词根", "pract", "pract", ["pract"], "词根",
            "做、实践",
            "pract 表示「做、实践」：practical ＝ 明智的，practically ＝ 几乎，practicality ＝ 实际。",
            false,
            [
                new("practical", "pract（做、实践）＋ -ic（……的）＋ -al（与……有关的）", "明智的；实际的"),
                new("practically", "pract（做、实践）＋ -ic（……的）＋ -al（与……有关的）＋ -ly（……地）", "几乎；简直"),
                new("practicality", "pract（做、实践）＋ -ic（……的）＋ -al（与……有关的）＋ -ity（性质、程度）", "实际；实用")
            ]),
        new("root-pun", "root", "社会与公民", "pun", "pun", ["pun"], "词根",
            "惩罚",
            "pun 表示「惩罚」：punish ＝ 严厉对待，punishment ＝ 处罚，punishable ＝ （人或罪行）该处罚的。",
            false,
            [
                new("punish", "pun（处罚）＋ -ish（动词词尾）", "严厉对待；惩罚"),
                new("punishment", "pun（处罚）＋ -ish（动词词尾）＋ -ment（行为、结果或状态）", "处罚"),
                new("punishable", "pun（处罚）＋ -ish（动词词尾）＋ -able（能……的、值得……的）", "（人或罪行）该处罚的；可惩罚的")
            ]),
        new("root-pur", "root", "程度与数量", "pur", "pur", ["pur"], "词根",
            "纯净",
            "pur 表示「纯净」：purity ＝ 纯净，purify ＝ 净化，puritan ＝ 清教徒的。",
            false,
            [
                new("purity", "pur(e)（纯的、纯净的）＋ -ity（性质、程度）", "纯净；纯洁"),
                new("purify", "pur(e)（纯的、纯净的）＋ -ify（使成为……）", "净化；使纯净"),
                new("puritan", "pur（纯洁）＋ -itan（主张者）", "清教徒的")
            ]),
        new("root-ration", "root", "表达与感知", "ration", "ration", ["ration"], "词根",
            "推理、计算",
            "ration 表示「推理、计算」：rational ＝ 理性的，rationale ＝ 理由，rationally ＝ 理性地。",
            false,
            [
                new("rational", "ration（推理、计算）＋ -al（相关的）", "理性的；合理的"),
                new("rationale", "ration（理性、计算）＋ -ale（名词词尾）", "理由；逻辑依据"),
                new("rationally", "ration（推理、计算）＋ -al（相关的）＋ -ly（……地）", "理性地")
            ]),
        new("root-luct", "root", "表达与感知", "luct", "luct", ["luct"], "词根",
            "挣扎",
            "luct 表示「挣扎」：reluctant ＝ 不情愿的，reluctance ＝ 不愿意，reluctantly ＝ 不情愿地。",
            false,
            [
                new("reluctant", "re-（反向）＋ luct（挣扎、抗争）＋ -ant（做……的；相关的人）", "不情愿的"),
                new("reluctance", "re-（反向）＋ luct（挣扎、抗争）＋ -ance（行为、状态）", "不愿意；勉强"),
                new("reluctantly", "re-（反向）＋ luct（挣扎、抗争）＋ -ant（做……的；相关的人）＋ -ly（……地）", "不情愿地；勉强地")
            ]),
        new("root-venge", "root", "社会与公民", "venge", "venge", ["venge"], "词根",
            "报复",
            "venge 表示「报复」：vengeance ＝ 复仇，revenge ＝ 复仇，revengeful ＝ 燃起复仇念头。",
            false,
            [
                new("vengeance", "venge（报仇）＋ -ance（行为、状态）", "复仇；报仇"),
                new("revenge", "re-（回）＋ venge（报复）", "复仇；报复"),
                new("revengeful", "re-（回）＋ venge（报复）＋ -ful（充满……的）", "燃起复仇念头；深藏仇念的")
            ]),
        new("root-rot", "root", "位置与方向", "rot", "rot", ["rot"], "词根",
            "转动",
            "rot 表示「转动」：rotate ＝ 旋转，rotary ＝ 旋转的，rotation ＝ 旋转。",
            false,
            [
                new("rotate", "rot（转）＋ -ate（动词或形容词词尾）", "旋转；循环"),
                new("rotary", "rot（转动）＋ -ary（……的）", "旋转的；轮流的"),
                new("rotation", "rot（转）＋ -ate（使……、进行……）＋ -ion（行为、结果）", "旋转；循环")
            ]),
        new("root-sal", "root", "高频核心词根", "sal", "sal", ["sal"], "词根",
            "盐",
            "sal 表示「盐」：salary ＝ 薪水，saline ＝ 盐的，salient ＝ 突出的。",
            false,
            [
                new("salary", "sal（盐）＋ -ary（名词词尾）", "薪水"),
                new("saline", "sal（盐）＋ -ine（含……的）", "盐的；含盐分的"),
                new("salient", "sal（盐）＋ -ient（……的）", "突出的；跳跃的")
            ]),
        new("root-san", "root", "社会与公民", "san", "san", ["san"], "词根",
            "健康",
            "san 表示「健康」：sane ＝ 神志正常的，sanitary ＝ 卫生的，sanitation ＝ 卫生系统或设备。",
            false,
            [
                new("sane", "san（健康）＋ -e（词尾）", "神志正常的；健全的"),
                new("sanitary", "san（健康）＋ -itary（相关的）", "卫生的"),
                new("sanitation", "san（健康）＋ -itation（措施、过程）", "卫生系统或设备")
            ]),
        new("root-sen", "root", "方向与时间", "sen", "sen", ["sen"], "词根",
            "年老",
            "sen 表示「年老」：senior ＝ 高级的，senate ＝ （诸如美国、澳大利亚、法国的）参，seniority ＝ 年长。",
            false,
            [
                new("senior", "sen（年老）＋ -ior（较……的）", "高级的；年长的"),
                new("senate", "sen（年长）＋ -ate（动词或形容词词尾）", "（诸如美国、澳大利亚、法国的）参"),
                new("seniority", "sen（年老）＋ -ior（较……的）＋ -ity（性质、程度）", "年长；职位高")
            ]),
        new("root-speci", "root", "程度与数量", "speci", "speci", ["speci"], "词根",
            "种类",
            "speci 表示「种类」：specific ＝ 特殊的，specifically ＝ 特有地，specious ＝ 似是而非的。",
            false,
            [
                new("specific", "speci（种类）＋ fic（做、造成）", "特殊的；明确的"),
                new("specifically", "speci（种类）＋ fic（做、造成）＋ -ally（……地、在……方面）", "特有地；明确地"),
                new("specious", "speci（种类）＋ -ous（具有……的）", "似是而非的；外表美观的")
            ]),
        new("root-stagn", "root", "位置与方向", "stagn", "stagn", ["stagn"], "词根",
            "静止的水",
            "stagn 表示「静止的水」：stagnant ＝ 停滞的，stagnate ＝ 停滞，stagnation ＝ 停滞。",
            false,
            [
                new("stagnant", "stagn（积水、停住）＋ -ant（……的）", "停滞的；污浊的"),
                new("stagnate", "stagn（不流动的水）＋ -ate（变得）", "停滞"),
                new("stagnation", "stagn（不流动的水）＋ -ate（变得）＋ -ion（行为、结果）", "停滞")
            ]),
        new("root-stup", "root", "表达与感知", "stup", "stup", ["stup"], "词根",
            "发呆",
            "stup 表示「发呆」：stupid ＝ 愚蠢的，stupidly ＝ 愚蠢地，stupidity ＝ 愚笨。",
            false,
            [
                new("stupid", "stup（发呆、麻木）＋ -id（……的）", "愚蠢的；麻木的"),
                new("stupidly", "stup（发呆、麻木）＋ -id（……的）＋ -ly（……地）", "愚蠢地"),
                new("stupidity", "stup（发呆、麻木）＋ -id（……的）＋ -ity（性质、程度）", "愚笨；愚蠢的行为")
            ]),
        new("root-theor", "root", "表达与感知", "theor", "theor", ["theor"], "词根",
            "观察、思考",
            "theor 表示「观察、思考」：theoretical ＝ 理论的，theoretically ＝ 理论上，theorize ＝ 建立理论或学说。",
            false,
            [
                new("theoretical", "theor（观察、思考）＋ -etic（……的）＋ -al（与……有关的）", "理论的；推想的"),
                new("theoretically", "theor（观察、思考）＋ -etic（……的）＋ -al（与……有关的）＋ -ly（……地）", "理论上"),
                new("theorize", "theor(y)（观察）＋ -ize（做）", "建立理论或学说；推理")
            ]),
        new("root-trem", "root", "表达与感知", "trem", "trem", ["trem"], "词根",
            "发抖",
            "trem 表示「发抖」：tremble ＝ 战栗，tremendous ＝ 极大的，tremendously ＝ 惊人地。",
            false,
            [
                new("tremble", "trem（发抖）＋ -ble（动词词尾）", "战栗；焦虑"),
                new("tremendous", "trem（发抖）＋ -endous（令人……的）", "极大的；绝妙的"),
                new("tremendously", "trem（发抖）＋ -endous（令人……的）＋ -ly（……地）", "惊人地；非常")
            ]),
        new("root-urg", "root", "表达与感知", "urg", "urg", ["urg"], "词根",
            "驱使、催促",
            "urg 表示「驱使、催促」：urgent ＝ 紧急的，urgency ＝ 催促，urgently ＝ 急切地。",
            false,
            [
                new("urgent", "urg(e)（驱策、力劝）＋ -ent（做……的；相关的人）", "紧急的；急迫的"),
                new("urgency", "urg（催促、紧迫）＋ -ency（状态）", "催促；紧急"),
                new("urgently", "urg(e)（驱策、力劝）＋ -ent（做……的；相关的人）", "急切地；迫切地")
            ]),
        new("root-veget", "root", "高频核心词根", "veget", "veget", ["veget"], "词根",
            "生长、活力",
            "veget 表示「生长、活力」：vegetable ＝ 蔬菜，vegetation ＝ 植物（总称），vegetarian ＝ 素食者。",
            false,
            [
                new("vegetable", "veget（生长）＋ -able（能……的、值得……的）", "蔬菜；生活单调的人"),
                new("vegetation", "veget（生长）＋ -ate（生长、活动）＋ -ion（行为、结果）", "植物（总称）；草木"),
                new("vegetarian", "veget（生长）＋ -arian（某种主张的实践者）", "素食者")
            ]),
        new("root-vibr", "root", "高频核心词根", "vibr", "vibr", ["vibr"], "词根",
            "振动",
            "vibr 表示「振动」：vibrate ＝ 振动，vibrant ＝ 振动的，vibration ＝ 震动。",
            false,
            [
                new("vibrate", "vibr（摇动）＋ -ate（动词词尾）", "振动；颤动"),
                new("vibrant", "vibr（振动）＋ -ant（……的）", "振动的；响亮的"),
                new("vibration", "vibr（摇动）＋ -ate（动词词尾）＋ -ion（行为、结果）", "震动；颤动")
            ]),
        new("root-dox", "root", "表达与感知", "dox", "dox", ["dox"], "词根",
            "观点、信念",
            "dox 表示「观点、信念」：paradox ＝ 悖论，orthodox ＝ 正统的，paradoxically ＝ 反论。",
            false,
            [
                new("paradox", "para-（旁边、异常）＋ dox（意见、信念）", "悖论；似非而是的论点"),
                new("orthodox", "ortho-（正确、正）＋ dox（意见、信仰）", "正统的；惯常的"),
                new("paradoxically", "para-（旁边、异常）＋ dox（意见、信念）＋ -ical（与……有关的）＋ -ly（……地）", "反论")
            ]),
        new("root-od", "root", "位置与方向", "od", "od", ["od"], "词根",
            "路",
            "od 表示「路」：period ＝ 周期，periodic ＝ 周期的，periodical ＝ 期刊。",
            false,
            [
                new("period", "peri-（周围）＋ od（路、行程）", "周期；时期"),
                new("periodic", "peri-（周围）＋ od（路、行程）＋ -ic（与……有关的）", "周期的"),
                new("periodical", "peri-（周围）＋ od（路、行程）＋ -ical（与……有关的）", "期刊")
            ]),
        new("root-sil", "root", "表达与感知", "sil", "sil", ["sil"], "词根",
            "安静",
            "sil 表示「安静」：silent ＝ 沉默的，silence ＝ 寂静，silently ＝ 静静地。",
            false,
            [
                new("silent", "sil（静）＋ -ent（……的）", "沉默的；寂静的"),
                new("silence", "sil（静、不发声）＋ -ence（状态）", "寂静；无声状态"),
                new("silently", "sil（静）＋ -ent（……的）＋ -ly（……地）", "静静地；默默地")
            ]),
        new("root-sacr", "root", "社会与公民", "sacr", "sacr", ["sacr"], "词根",
            "神圣",
            "sacr 表示「神圣」：sacred ＝ 神圣的，sacrifice ＝ 牺牲，sacredness ＝ 神圣。",
            false,
            [
                new("sacred", "sacr（神圣）＋ -ed（有……性质的）", "神圣的；庄严的"),
                new("sacrifice", "sacr（神圣）＋ fic（做）＋ -e（词尾）", "牺牲；祭品"),
                new("sacredness", "sacr（神圣）＋ -ed（有……性质的）＋ -ness（性质、状态）", "神圣")
            ]),
        new("root-schol", "root", "社会与公民", "schol", "schol", ["schol"], "词根",
            "学校、学习",
            "schol 表示「学校、学习」：scholar ＝ 学者，scholarship ＝ 奖学金，scholarly ＝ 学术性的。",
            false,
            [
                new("scholar", "schol（学习、学校）＋ -ar（人）", "学者；奖学金获得者"),
                new("scholarship", "schol（学习、学校）＋ -ar（人）＋ -ship（身份、关系或技能）", "奖学金；学问"),
                new("scholarly", "schol（学习、学校）＋ -ar（人）＋ -ly（像……的、有……特点的）", "学术性的；学究气的")
            ]),
        new("root-splend", "root", "表达与感知", "splend", "splend", ["splend"], "词根",
            "发光",
            "splend 表示「发光」：splendid ＝ 辉煌的，splendor ＝ 光彩，splendidly ＝ 壮丽地。",
            false,
            [
                new("splendid", "splend（发光）＋ -id（……的）", "辉煌的；极好的"),
                new("splendor", "splend（发光、辉煌）＋ -or（状态）", "光彩；显赫"),
                new("splendidly", "splend（发光）＋ -id（……的）＋ -ly（……地）", "壮丽地；极好地")
            ]),
        new("root-stimul", "root", "表达与感知", "stimul", "stimul", ["stimul"], "词根",
            "刺激",
            "stimul 表示「刺激」：stimulus ＝ 刺激，stimulant ＝ 兴奋剂，stimulation ＝ 刺激。",
            false,
            [
                new("stimulus", "stimul（刺）＋ -us（名词词尾）", "刺激；激励"),
                new("stimulant", "stimul（刺、激起）＋ -ant（起作用的物）", "兴奋剂；刺激物"),
                new("stimulation", "stimul（刺、激起）＋ -ate（使）＋ -ion（行为、结果）", "刺激；激发")
            ]),
        new("root-toler", "root", "表达与感知", "toler", "toler", ["toler"], "词根",
            "忍受",
            "toler 表示「忍受」：tolerate ＝ 忍受，tolerance ＝ 宽容，tolerant ＝ 容忍的。",
            false,
            [
                new("tolerate", "toler（忍受）＋ -ate（动词词尾）", "忍受；默许"),
                new("tolerance", "toler（忍受）＋ -ance（能力、态度）", "宽容；忍耐力"),
                new("tolerant", "toler（忍受、容许）＋ -ant（……的）", "容忍的；忍耐的")
            ]),
        new("root-tim", "root", "表达与感知", "tim", "tim", ["tim"], "词根",
            "害怕",
            "tim 表示「害怕」：timid ＝ 羞怯的，timidity ＝ 胆怯，timidly ＝ 胆小地。",
            false,
            [
                new("timid", "tim（害怕）＋ -id（……的）", "羞怯的；胆小的"),
                new("timidity", "tim（害怕）＋ -id（……的）＋ -ity（性质、程度）", "胆怯；羞怯"),
                new("timidly", "tim（害怕）＋ -id（……的）＋ -ly（……地）", "胆小地；羞怯地")
            ]),
        new("root-prud", "root", "表达与感知", "prud", "prud", ["prud"], "词根",
            "审慎",
            "prud 表示「审慎」：prudent ＝ 谨慎的，prudently ＝ 谨慎地，prudence ＝ 审慎。",
            false,
            [
                new("prudent", "prud（预见、审慎）＋ -ent（……的）", "谨慎的；节俭的"),
                new("prudently", "prud（预见、审慎）＋ -ent（……的）", "谨慎地；慎重地"),
                new("prudence", "prud（审慎）＋ -ence（品质）", "审慎")
            ]),
        new("root-quant", "root", "程度与数量", "quant", "quant", ["quant"], "词根",
            "数量",
            "quant 表示「数量」：quantify ＝ 量化，quantifiable ＝ 可以计量的，quantity ＝ 量。",
            false,
            [
                new("quantify", "quant（多少、数量）＋ -ify（使成为）", "量化；为…定量"),
                new("quantifiable", "quant（多少、数量）＋ -ify（使成为）", "可以计量的"),
                new("quantity", "quant（数量）＋ -ity（性质、程度）", "量；总量")
            ]),
        new("root-qual", "root", "程度与数量", "qual", "qual", ["qual"], "词根",
            "性质",
            "qual 表示「性质」：qualification ＝ 合格证书，qualify ＝ 使具有资格，quality ＝ 质量。",
            false,
            [
                new("qualification", "qual（何种性质）＋ -ific-（使具有）＋ -ation（结果）", "合格证书；资格"),
                new("qualify", "qual（性质、条件）＋ -ify（使具备）", "使具有资格；证明…合格"),
                new("quality", "qual（性质）＋ -ity（性质）", "质量；特性")
            ]),
        new("root-fid", "root", "社会与公民", "fid / fide", "fid", ["fid", "fide"], "词根",
            "信任",
            "fid 表示「信任」：confident ＝ 确信的，confidential ＝ 秘密的，confide ＝ 吐露。也写作 fide。",
            false,
            [
                new("confident", "con-（完全）＋ fid（信任）＋ -ent（形容词词尾）", "确信的；有信心的"),
                new("confidential", "con-（完全）＋ fid（信任）＋ -ent-（状态词干）＋ -ial（……的）", "秘密的；机密的"),
                new("confide", "con-（完全）＋ fide（信任）", "吐露；委托")
            ]),
        new("root-labor", "root", "社会与公民", "labor / laborat", "labor", ["labor", "laborat"], "词根",
            "劳动",
            "labor 表示「劳动」：laborer ＝ 劳动者，laboratory ＝ 实验室，elaborate ＝ 详尽说明。也写作 laborat。",
            false,
            [
                new("laborer", "labor（劳动）＋ -er（做某事的人或工具）", "劳动者；工人"),
                new("laboratory", "laborat（劳动）＋ -ory（相关的、相关场所）", "实验室"),
                new("elaborate", "e-（向外）＋ laborat（劳动）＋ -e（词尾）", "详尽说明")
            ]),
        new("root-proxim", "root", "位置与方向", "proxim", "proxim", ["proxim"], "词根",
            "最近",
            "proxim 表示「最近」：approximately ＝ 近似地，approximate ＝ 近似的，proximity ＝ 接近。",
            false,
            [
                new("approximately", "ap-（向）＋ proxim（最近的）＋ -ate（……的、使……）＋ -ly（……地）", "近似地"),
                new("approximate", "ap-（向）＋ proxim（最近的）＋ -ate（……的、使……）", "近似的"),
                new("proximity", "proxim（最近）＋ -ity（状态）", "接近")
            ]),
        new("pre-ana", "prefix", "希腊语词成分", "ana-", "ana-", ["ana-"], "前缀",
            "分开、向上；按照",
            "ana- 表示「分开、向上」或「按照」：analyze ＝ 对…进行分析，analysis ＝ 细察，analyse ＝ 分析。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("analyze", "ana-（分开）＋ lyz（松开、分解）＋ -e（词尾）", "对…进行分析"),
                new("analysis", "ana-（分开）＋ lys（松开、分解）＋ -is（名词词尾）", "细察；分析"),
                new("analyse", "ana-（分开）＋ lyse（松开、分解）", "分析；分解")
            ]),
        new("pre-cata", "prefix", "希腊语词成分", "cata-", "cata-", ["cata-"], "前缀",
            "向下、完全",
            "cata- 表示「向下、完全」：catalogue ＝ 目录，catastrophe ＝ 大灾难，catalog ＝ 目录。",
            false,
            [
                new("catalogue", "cata-（按顺序、向下）＋ logue（列举、记录）", "目录；系列"),
                new("catastrophe", "cata-（向下、彻底）＋ stroph（转）＋ -e（词尾）", "大灾难；大祸"),
                new("catalog", "cata-（按顺序、向下）＋ log（列举、记录）", "目录；登记")
            ]),
        new("pre-apo", "prefix", "希腊语词成分", "apo-", "apo-", ["apo-"], "前缀",
            "离开",
            "apo- 表示「离开」：apology ＝ 道歉，apologize ＝ 道歉，apologise ＝ 道歉（同 apologize）。",
            false,
            [
                new("apology", "apo-（离开、针对）＋ log（言语、论说）＋ -y（名词词尾）", "道歉；谢罪"),
                new("apologize", "apo-（离开、说开）＋ log（说、话）＋ -ize（使成为、……化）", "道歉"),
                new("apologise", "apo-（离开、说开）＋ log（说、话）＋ -ise（使成为、……化）", "道歉（同 apologize）")
            ]),
        new("pre-exo", "prefix", "希腊语词成分", "exo-", "exo-", ["exo-"], "前缀",
            "外部",
            "exo- 表示「外部」：exotic ＝ 外来的，exothermic ＝ 发热的，exoskeleton ＝ 外骨骼。",
            false,
            [
                new("exotic", "exo-（外部）＋ -tic（……的）", "外来的；异国的"),
                new("exothermic", "exo-（向外）＋ therm（热）＋ -ic（与……相关的）", "发热的"),
                new("exoskeleton", "exo-（外部）＋ skeleton（骨架）", "外骨骼；皮骨骼")
            ]),
        new("pre-ec", "prefix", "方向与时间", "ec-", "ec-", ["ec-"], "前缀",
            "向外",
            "ec- 表示「向外」：anecdote ＝ 奇闻，eccentric ＝ 古怪的，anecdotal ＝ 轶事的。",
            false,
            [
                new("anecdote", "an-（不）＋ ec-（向外）＋ dot（给、发表）＋ -e（词尾）", "奇闻；轶事"),
                new("eccentric", "ec-（向外）＋ centr（中心）＋ -ic（……的、与……相关的）", "古怪的；异乎寻常的"),
                new("anecdotal", "an-（不）＋ ec-（向外）＋ dot（给、发表）＋ -e（词尾）", "轶事的；多轶事的")
            ]),
        new("pre-aero", "prefix", "希腊语词成分", "aero-", "aero-", ["aero-"], "前缀",
            "空气、航空",
            "aero- 表示「空气、航空」：aeroplane ＝ 飞机，aerospace ＝ 宇宙空间，aeronautics ＝ 航空（学）的。",
            false,
            [
                new("aeroplane", "aero-（空气、航空）＋ plane（飞机）", "飞机"),
                new("aerospace", "aero-（空气、航空）＋ space（空间）", "宇宙空间；航空航天学"),
                new("aeronautics", "aero-（空气）＋ naut（航行者）＋ -ics（学科、技术）", "航空（学）的")
            ]),
        new("pre-anthropo", "prefix", "希腊语词成分", "anthropo-", "anthropo-", ["anthropo-"], "前缀",
            "人类",
            "anthropo- 表示「人类」：anthropology ＝ 人类学，anthropologist ＝ 人类学家，anthropocentric ＝ 人类中心说的。",
            false,
            [
                new("anthropology", "anthropo-（人、人类）＋ -logy（研究、学科）", "人类学"),
                new("anthropologist", "anthropo-（人类）＋ log（研究）＋ -ist（研究者）", "人类学家"),
                new("anthropocentric", "anthropo-（人类）＋ centr（中心）＋ -ic（与……相关的）", "人类中心说的")
            ]),
        new("pre-archaeo", "prefix", "希腊语词成分", "archaeo-", "archaeo-", ["archaeo-"], "前缀",
            "古代",
            "archaeo- 表示「古代」：archaeology ＝ 考古学，archaeological ＝ 考古学的，archaeologist ＝ 考古学家。",
            false,
            [
                new("archaeology", "archaeo-（古代）＋ -logy（学科、研究）", "考古学"),
                new("archaeological", "archaeo-（古代）＋ log（研究）＋ -ical（相关的）", "考古学的；考古学上的"),
                new("archaeologist", "archaeo-（古代）＋ log（研究）＋ -ist（人）", "考古学家")
            ]),
        new("pre-aristo", "prefix", "希腊语词成分", "aristo-", "aristo-", ["aristo-"], "前缀",
            "最好的",
            "aristo- 表示「最好的」：aristocrat ＝ 贵族，aristocracy ＝ 贵族，aristocratic ＝ 贵族的。",
            false,
            [
                new("aristocrat", "aristo-（最好的）＋ -crat（掌权者）", "贵族；有贵族气派的人"),
                new("aristocracy", "aristo-（最好的）＋ -cracy（统治）", "贵族；贵族阶级"),
                new("aristocratic", "aristo-（最好的）＋ -crat（掌权者）＋ -ic（与……有关的）", "贵族的；贵族气派的")
            ]),
        new("pre-astro", "prefix", "希腊语词成分", "astro-", "astro-", ["astro-"], "前缀",
            "星星",
            "astro- 表示「星星」：astronomy ＝ 天文学，astronomer ＝ 天文学家，astrophysics ＝ 天体物理学。",
            false,
            [
                new("astronomy", "astro-（星）＋ nom（规律）＋ -y（学科）", "天文学"),
                new("astronomer", "astro-（星）＋ nom（规律）＋ -er（研究者）", "天文学家"),
                new("astrophysics", "astro-（星星）＋ physics（物理学）", "天体物理学")
            ]),
        new("pre-demo", "prefix", "希腊语词成分", "demo-", "demo-", ["demo-"], "前缀",
            "人民",
            "demo- 表示「人民」：democracy ＝ 民主国家，democrat ＝ 民主政体论者，demographic ＝ 人口统计学的。",
            false,
            [
                new("democracy", "demo-（人民）＋ -cracy（统治、政体）", "民主国家；民主"),
                new("democrat", "demo-（人民）＋ -crat（主张某种治理的人）", "民主政体论者；民主主义者"),
                new("demographic", "demo-（人口）＋ graph（记录）＋ -ic（……的）", "人口统计学的")
            ]),
        new("pre-proto", "prefix", "希腊语词成分", "proto-", "proto-", ["proto-"], "前缀",
            "最初",
            "proto- 表示「最初」：prototype ＝ 原型，protocol ＝ 协议。",
            false,
            [
                new("prototype", "proto-（最初）＋ type（模型、样式）", "原型"),
                new("protocol", "proto-（最初）＋ col（粘合、附上）", "协议；草案")
            ]),
        new("pre-stereo", "prefix", "希腊语词成分", "stereo-", "stereo-", ["stereo-"], "前缀",
            "立体",
            "stereo- 表示「立体」：stereophonic ＝ 立体声的，stereotype ＝ 老套。",
            false,
            [
                new("stereophonic", "stereo-（立体）＋ phon（声音）＋ -ic（与……相关的）", "立体声的；立体效果的"),
                new("stereotype", "stereo-（立体）＋ type（字模、类型）", "老套")
            ]),
        new("pre-hydro", "prefix", "希腊语词成分", "hydro-", "hydro-", ["hydro-"], "前缀",
            "水",
            "hydro- 表示「水」：hydrogen ＝ 氢，hydroelectricity ＝ 水力电，hydrochloric ＝ 含氢和氯的。",
            false,
            [
                new("hydrogen", "hydro-（水）＋ -gen（产生）", "氢"),
                new("hydroelectricity", "hydro-（水）＋ electricity（电力）", "水力电"),
                new("hydrochloric", "hydro-（水）＋ chlor（氯）＋ -ic（与……有关的）", "含氢和氯的")
            ]),
        new("pre-ambi", "prefix", "位置与方向", "ambi-", "ambi-", ["ambi-"], "前缀",
            "两边、周围",
            "ambi- 表示「两边、周围」：ambition ＝ 野心，ambiguous ＝ 模棱两可的，ambiguously ＝ 含糊不清地。",
            false,
            [
                new("ambition", "ambi-（周围）＋ it（走）＋ -ion（行为）", "野心；抱负"),
                new("ambiguous", "ambi-（两边）＋ ig（走、驱动）＋ -uous（……的）", "模棱两可的；含糊不清的"),
                new("ambiguously", "ambi-（两边）＋ ig（走、驱动）＋ -uous（……的）", "含糊不清地")
            ]),
        new("pre-self", "prefix", "共同与数量", "self-", "self-", ["self-"], "前缀",
            "自己",
            "self- 表示「自己」：self-defense ＝ 正当防卫，self-sufficient ＝ 自足的，self-discipline ＝ 自我训练。",
            false,
            [
                new("self-defense", "self-（自己）＋ defense（防卫）", "正当防卫"),
                new("self-sufficient", "self-（自己）＋ sufficient（充足的）", "自足的；极为自负的"),
                new("self-discipline", "self-（自己）＋ discipline（纪律）", "自我训练；自我修养")
            ]),
        new("pre-out", "prefix", "位置与方向", "out-", "out-", ["out-"], "前缀",
            "向外；超过",
            "out- 表示「向外」或「超过」：outcry ＝ 尖叫，outlaw ＝ 歹徒，outdo ＝ 胜过。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("outcry", "out-（向外、超过）＋ cry（叫喊）", "尖叫；强烈抗议"),
                new("outlaw", "out-（向外、超过）＋ law（法律的制约）", "歹徒"),
                new("outdo", "out-（超过）＋ do（做）", "胜过；超过")
            ]),
        new("pre-with", "prefix", "否定与反向", "with-", "with-", ["with-"], "前缀",
            "向后、离开",
            "with- 表示「向后、离开」：withdraw ＝ 撤消，withhold ＝ 保留，withdrawal ＝ 撤退。",
            false,
            [
                new("withdraw", "with-（向回、离开）＋ draw（拉）", "撤消；收回"),
                new("withhold", "with-（向回、阻止）＋ hold（拿住）", "保留；抑制"),
                new("withdrawal", "with-（向回、离开）＋ draw（拉）＋ -al（与……有关的）", "撤退；退回")
            ]),
        new("pre-for", "prefix", "否定与反向", "for-", "for-", ["for-"], "前缀",
            "离开、禁止",
            "for- 表示「离开、禁止」：forget ＝ 忘记，forbid ＝ 禁止，forgettable ＝ 容易被忘的。",
            false,
            [
                new("forget", "for-（离开）＋ get（得到、抓住）", "忘记；忽略"),
                new("forbid", "for-（否定、阻止）＋ bid（命令、说）", "禁止；妨碍"),
                new("forgettable", "for-（离开）＋ get（得到、抓住）", "容易被忘的")
            ]),
        new("pre-neg", "prefix", "否定与反向", "neg- / neg", "neg-", ["neg-", "neg"], "前缀",
            "否定",
            "neg- 表示「否定」：negate ＝ 否定，negation ＝ 否定，neglect ＝ 疏忽。也写作 neg。",
            false,
            [
                new("negate", "neg（不、否定）＋ -ate（使）", "否定；取消"),
                new("negation", "neg（不、否定）＋ -ate（使）＋ -ion（行为、结果）", "否定；拒绝"),
                new("neglect", "neg-（否定）＋ lect（挑取、注意）", "疏忽；忽略")
            ]),
        new("pre-mid", "prefix", "位置与方向", "mid-", "mid-", ["mid-"], "前缀",
            "中间",
            "mid- 表示「中间」：midday ＝ 中午，midnight ＝ 午夜，midmorning ＝ 早晨。",
            false,
            [
                new("midday", "mid-（中间）＋ day（一天）", "中午；正午"),
                new("midnight", "mid-（中间）＋ night（夜）", "午夜"),
                new("midmorning", "mid-（中间）＋ morning（上午）", "早晨")
            ]),
        new("pre-ultra", "prefix", "程度与数量", "ultra-", "ultra-", ["ultra-"], "前缀",
            "超出、极端",
            "ultra- 表示「超出、极端」：ultrasonic ＝ （声波）超声的，ultraviolet ＝ （光）紫外的，ultrasound ＝ 超音。",
            false,
            [
                new("ultrasonic", "ultra-（超出）＋ sonic（声音的）", "（声波）超声的；超音波的"),
                new("ultraviolet", "ultra-（超过）＋ violet（紫色）", "（光）紫外的"),
                new("ultrasound", "ultra-（超出）＋ sound（声音）", "超音；超声波扫描检查")
            ]),
        new("pre-milli", "prefix", "程度与数量", "milli-", "milli-", ["milli-"], "前缀",
            "千分之一",
            "milli- 表示「千分之一」：millimeter ＝ 毫米，milligram ＝ 毫克，milligramme ＝ 毫克（等于milligram）。",
            false,
            [
                new("millimeter", "milli-（千分之一）＋ meter（米）", "毫米"),
                new("milligram", "milli-（千分之一）＋ gram（克）", "毫克"),
                new("milligramme", "milli-（千分之一）＋ gramme（克）", "毫克（等于milligram）")
            ]),
        new("pre-kilo", "prefix", "程度与数量", "kilo / kilo-", "kilo", ["kilo", "kilo-"], "前缀",
            "千",
            "kilo 表示「千」：kilogram ＝ 公斤，kilometre ＝ 千米，kilometer ＝ =kilometre 公里。也写作 kilo-。",
            false,
            [
                new("kilogram", "kilo-（千）＋ gram（克）", "公斤；千克"),
                new("kilometre", "kilo（一千）＋ metre（米）", "千米"),
                new("kilometer", "kilo-（千）＋ meter（米）", "=kilometre 公里")
            ]),
        new("pre-centi", "prefix", "程度与数量", "centi-", "centi-", ["centi-"], "前缀",
            "百分之一",
            "centi- 表示「百分之一」：centigrade ＝ 摄氏，centimeter ＝ 厘米。",
            false,
            [
                new("centigrade", "centi-（百）＋ grade（度、级）", "摄氏"),
                new("centimeter", "centi-（百分之一）＋ meter（米）", "厘米")
            ]),
        new("pre-bene", "prefix", "程度与数量", "bene- / bene", "bene-", ["bene-", "bene", "ben-"], "前缀",
            "好",
            "bene- 表示「好」：benefit ＝ 利益，beneficial ＝ 有益的，benefactor ＝ 恩人。也写作 bene。",
            false,
            [
                new("benefit", "bene（好）＋ fit（做）", "利益；救济金"),
                new("beneficial", "bene-（好）＋ fic（做）＋ -ial（……的）", "有益的"),
                new("benefactor", "bene-（好）＋ fact（做）＋ -or（人）", "恩人；捐助者")
            ]),
        new("suf-ine", "suffix", "名词后缀", "-ine", "-ine", ["-ine"], "名词后缀",
            "……的；某类物质",
            "-ine 表示「……的」或「某类物质」：medicine ＝ 药，doctrine ＝ 教义，imagine ＝ 想像。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("medicine", "medic（医治）＋ -ine（事物、学问）", "n. 药；医学"),
                new("doctrine", "doctr（教导）＋ -ine（某类物质）", "n. 教义；学说"),
                new("imagine", "imag（形象、相似）＋ -ine（……的）", "vt. 想像；猜想")
            ]),
        new("suf-on", "suffix", "名词后缀", "-on", "-on", ["-on"], "名词后缀",
            "人或事物；微粒",
            "-on 表示「人或事物」或「微粒」：union ＝ 联合，electronic ＝ 电子的，electron ＝ 电子。它有几个不同的义项，看例词判断用的是哪一个。",
            false,
            [
                new("union", "uni（一）＋ -on（人或事物）", "n. 联合；联盟"),
                new("electronic", "electr（电）＋ -on（微粒）＋ -ic（与……有关的）", "adj. 电子的；电子学的"),
                new("electron", "electr（电）＋ -on（微粒）", "n. 电子")
            ]),
        new("suf-istic", "suffix", "形容词后缀", "-istic", "-istic", ["-istic"], "形容词后缀",
            "有……特征的",
            "-istic 表示「有……特征的」：characteristic ＝ 典型的，anachronistic ＝ 时代错误的，autistic ＝ 孤僻的。",
            false,
            [
                new("characteristic", "character（性格、特点）＋ -istic（有……性质的）", "adj. 典型的；特有的"),
                new("anachronistic", "ana-（向回、偏离）＋ chron（时间）＋ -istic（有……特征的）", "adj. 时代错误的"),
                new("autistic", "aut（自己）＋ -istic（有……特征的）", "adj. 孤僻的；孤独症的")
            ]),
        new("suf-ior", "suffix", "形容词后缀", "-ior", "-ior", ["-ior"], "形容词后缀",
            "较……的",
            "-ior 表示「较……的」：senior ＝ 高级的，junior ＝ 年少的，superior ＝ 上级的。",
            false,
            [
                new("senior", "sen（年老）＋ -ior（较……的）", "adj. 高级的；年长的"),
                new("junior", "jun（年轻）＋ -ior（比较级成分）", "adj. 年少的；后进的"),
                new("superior", "super（上）＋ -ior（比较词尾）", "adj. 上级的；高傲的")
            ]),
        new("suf-ice", "suffix", "名词后缀", "-ice", "-ice", ["-ice"], "名词后缀",
            "性质、行为",
            "-ice 表示「性质、行为」：notice ＝ 通知，justice ＝ 正义，noticeable ＝ 显而易见的。",
            false,
            [
                new("notice", "not（标记）＋ -ice（性质）", "n. 通知；注意"),
                new("justice", "just（公正的）＋ -ice（性质、制度）", "n. 正义；司法"),
                new("noticeable", "not（标记）＋ -ice（性质）＋ -able（能……的、值得……的）", "adj. 显而易见的；显著的")
            ]),
        new("suf-ern", "suffix", "形容词后缀", "-ern", "-ern", ["-ern"], "形容词后缀",
            "……方向的",
            "-ern 表示「……方向的」：western ＝ 西方的，northern ＝ 北方的，southern ＝ 南方的。",
            false,
            [
                new("western", "west（西方）＋ -ern（方向的）", "adj. 西方的；有西方特征的"),
                new("northern", "north（北方）＋ -ern（方向的）", "adj. 北方的；北部的"),
                new("southern", "south（南方）＋ -ern（方向相关的）", "adj. 南方的；南的")
            ]),
        new("suf-teen", "suffix", "名词后缀", "-teen", "-teen", ["-teen"], "名词后缀",
            "十几",
            "-teen 表示「十几」：sixteen ＝ 十六的，fifteen ＝ （数字）15，thirteen ＝ 十三。",
            false,
            [
                new("sixteen", "six（六）＋ -teen（十几）", "adj. 十六的"),
                new("fifteen", "fif（five 五的变化形式）＋ -teen（十几）", "num. （数字）15"),
                new("thirteen", "thir（three 三的变化形式）＋ -teen（十几）", "n. 十三；十三个")
            ]),
        new("suf-is", "suffix", "名词后缀", "-is", "-is", ["-is"], "名词后缀",
            "过程、状态",
            "-is 表示「过程、状态」：synthesis ＝ 综合，photosynthesis ＝ 光合作用，analysis ＝ 细察。",
            false,
            [
                new("synthesis", "syn-（一起）＋ thes（放）＋ -is（过程）", "n. 综合；合成"),
                new("photosynthesis", "photo-（光）＋ syn-（一起）＋ thes（放置）＋ -is（过程）", "n. 光合作用"),
                new("analysis", "ana-（分开）＋ lys（松开、分解）＋ -is（过程）", "n. 细察；分析")
            ]),
        new("suf-ium", "suffix", "名词后缀", "-ium", "-ium", ["-ium", "-arium"], "名词后缀",
            "元素、场所等名词",
            "-ium 表示「元素、场所等名词」：bacterium ＝ 细菌，sodium ＝ 钠（11号元素，symposium ＝ 讨论会。",
            false,
            [
                new("bacterium", "bacter（小杆）＋ -ium（单数名词词尾）", "n. 细菌"),
                new("sodium", "sod（苏打）＋ -ium（金属元素词尾）", "n. 钠（11号元素"),
                new("symposium", "sym-（共同）＋ pos（饮）＋ -ium（活动、场所）", "n. 讨论会")
            ]),
        new("suf-cracy", "suffix", "名词后缀", "-cracy / -crat", "-cracy", ["-cracy", "-crat"], "名词后缀",
            "统治；统治者",
            "-cracy 表示「统治」或「统治者」：democracy ＝ 民主国家，bureaucracy ＝ 政府机构，democrat ＝ 民主政体论者。它有几个不同的义项，看例词判断用的是哪一个。也写作 -crat。",
            false,
            [
                new("democracy", "demo-（人民）＋ -cracy（统治、政体）", "n. 民主国家；民主"),
                new("bureaucracy", "bureau（官署、办公机构）＋ -cracy（统治、政体）", "n. 政府机构；官僚主义"),
                new("democrat", "demo-（人民）＋ -crat（统治）", "n. 民主政体论者；民主主义者")
            ]),
        new("suf-archy", "suffix", "名词后缀", "-archy", "-archy", ["-archy"], "名词后缀",
            "统治",
            "-archy 表示「统治」：hierarchy ＝ 等级制度，anarchy ＝ 无政府状态，monarchy ＝ 君主政体。",
            false,
            [
                new("hierarchy", "hier（神圣、祭司）＋ -archy（统治）", "n. 等级制度；统治集团"),
                new("anarchy", "an-（无）＋ -archy（统治）", "n. 无政府状态；混乱"),
                new("monarchy", "mon-（一个）＋ -archy（统治制度）", "n. 君主政体；君主政治")
            ]),
        new("suf-scope", "suffix", "名词后缀", "-scope", "-scope", ["-scope"], "名词后缀",
            "观察仪器",
            "-scope 表示「观察仪器」：telescope ＝ 望远镜，microscope ＝ 显微镜，telescopic ＝ 望远镜式的。",
            false,
            [
                new("telescope", "tele-（远）＋ -scope（观察仪器）", "n. 望远镜"),
                new("microscope", "micro-（微小）＋ -scope（观察仪器）", "n. 显微镜"),
                new("telescopic", "tele-（远）＋ -scope（观察仪器）", "adj. 望远镜式的；远视的")
            ]),
        new("suf-ster", "suffix", "名词后缀", "-ster", "-ster", ["-ster"], "名词后缀",
            "从事……的人",
            "-ster 表示「从事……的人」：youngster ＝ 年轻人，gangster ＝ 歹徒，pollster ＝ 民意测验专家。",
            false,
            [
                new("youngster", "young（年轻的）＋ -ster（人）", "n. 年轻人；（尤指）少年"),
                new("gangster", "gang（帮派）＋ -ster（从事者）", "n. 歹徒；恶棍"),
                new("pollster", "poll（民意调查）＋ -ster（从事者）", "n. 民意测验专家")
            ]),
        new("suf-ling", "suffix", "名词后缀", "-ling", "-ling", ["-ling"], "名词后缀",
            "小、亲昵的人",
            "-ling 表示「小、亲昵的人」：darling ＝ 心爱的人，sibling ＝ 兄弟姊妹，seedling ＝ 秧苗。",
            false,
            [
                new("darling", "dar（亲爱）＋ -ling（小、亲昵的人）", "n. 心爱的人"),
                new("sibling", "sib（亲属、血缘）＋ -ling（人）", "n. 兄弟姊妹；民族成员"),
                new("seedling", "seed（种子）＋ -ling（幼小者）", "n. 秧苗；树苗")
            ]),
        new("suf-ot", "suffix", "名词后缀", "-ot", "-ot", ["-ot"], "名词后缀",
            "人",
            "-ot 表示「人」：idiot ＝ 白痴，patriot ＝ 爱国者，patriotic ＝ 爱国的。",
            false,
            [
                new("idiot", "idi（私人的、自己的）＋ -ot（人）", "n. 白痴；笨蛋"),
                new("patriot", "patri（父辈的土地、祖国）＋ -ot（人）", "n. 爱国者"),
                new("patriotic", "patri（父辈的土地、祖国）＋ -ot（人）＋ -ic（与……有关的）", "adj. 爱国的")
            ]),
        new("suf-ade", "suffix", "名词后缀", "-ade", "-ade", ["-ade"], "名词后缀",
            "动作、事物",
            "-ade 表示「动作、事物」：cascade ＝ 小瀑布，lemonade ＝ 柠檬水，decade ＝ 十年。",
            false,
            [
                new("cascade", "casc（落下）＋ -ade（动作、事物）", "n. 小瀑布；喷流"),
                new("lemonade", "lemon（柠檬）＋ -ade（动作）", "n. 柠檬水"),
                new("decade", "dec（十）＋ -ade（动作）", "n. 十年；十")
            ]),
        new("suf-icle", "suffix", "名词后缀", "-icle", "-icle", ["-icle"], "名词后缀",
            "小东西",
            "-icle 表示「小东西」：particle ＝ 颗粒，vehicle ＝ 车辆，chronicle ＝ 年代记。",
            false,
            [
                new("particle", "part（部分）＋ -icle（小物）", "n. 颗粒；质点"),
                new("vehicle", "veh（载运）＋ -icle（小东西）", "n. 车辆；交通工具"),
                new("chronicle", "chron（时间）＋ -icle（小东西）", "n. 年代记；记录")
            ]),
        new("suf-oon", "suffix", "名词后缀", "-oon", "-oon", ["-oon"], "名词后缀",
            "大的东西",
            "-oon 表示「大的东西」：balloon ＝ 激增，cartoon ＝ 卡通片，cartoonist ＝ 漫画家。",
            false,
            [
                new("balloon", "ball（球）＋ -oon（大称词尾）", "vi. 激增；膨胀如气球"),
                new("cartoon", "cart（纸）＋ -oon（大称词尾）", "n. 卡通片；连环漫画"),
                new("cartoonist", "cart（纸）＋ -oon（大称词尾）", "n. 漫画家")
            ]),
        new("suf-itis", "suffix", "名词后缀", "-itis", "-itis", ["-itis"], "名词后缀",
            "炎症",
            "-itis 表示「炎症」：arthritis ＝ 关节炎，bronchitis ＝ 支气管炎。",
            false,
            [
                new("arthritis", "arthr（关节）＋ -itis（炎症）", "n. 关节炎"),
                new("bronchitis", "bronch（支气管）＋ -itis（炎症）", "n. 支气管炎")
            ]),
        new("suf-phobia", "suffix", "名词后缀", "-phobia", "-phobia", ["-phobia"], "名词后缀",
            "恐惧、厌恶",
            "-phobia 表示「恐惧、厌恶」：xenophobia ＝ 对外国人的憎恶，claustrophobia ＝ 幽闭恐怖。",
            false,
            [
                new("xenophobia", "xeno-（外国的、陌生的）＋ -phobia（恐惧）", "n. 对外国人的憎恶"),
                new("claustrophobia", "claustro-（封闭空间）＋ -phobia（恐惧）", "n. 幽闭恐怖")
            ]),
        new("suf-osis", "suffix", "名词后缀", "-osis", "-osis", ["-osis"], "名词后缀",
            "病症、过程",
            "-osis 表示「病症、过程」：tuberculosis ＝ 肺结核，metamorphosis ＝ 变形（尤指从蛹变为昆虫）。",
            false,
            [
                new("tuberculosis", "tuber（块茎、结节）＋ cul（小）＋ -osis（病）", "n. 肺结核"),
                new("metamorphosis", "meta-（改变）＋ morph（形态）＋ -osis（过程）", "n. 变形（尤指从蛹变为昆虫）")
            ]),
        new("suf-let", "suffix", "名词后缀", "-let", "-let", ["-let"], "名词后缀",
            "小东西",
            "-let 表示「小东西」：leaflet ＝ 传单，booklet ＝ 小册子。",
            false,
            [
                new("leaflet", "leaf（叶、页）＋ -let（小）", "n. 传单；小叶"),
                new("booklet", "book（书）＋ -let（小的事物）", "n. 小册子")
            ]),
        new("suf-ule", "suffix", "名词后缀", "-ule / -icule", "-ule", ["-ule", "-icule"], "名词后缀",
            "小东西",
            "-ule 表示「小东西」：capsule ＝ 胶囊，module ＝ 单元，ridicule ＝ 嘲笑。也写作 -icule。",
            false,
            [
                new("capsule", "caps（盒子）＋ -ule（小）", "n. 胶囊；太空舱"),
                new("module", "mod（尺度、标准）＋ -ule（小）", "n. 单元；（宇宙飞船上各个独立的）舱"),
                new("ridicule", "rid（笑）＋ -icule（小东西）", "vt. 嘲笑；愚弄")
            ]),
        new("suf-cle", "suffix", "名词后缀", "-cle / -acle", "-cle", ["-cle", "-acle"], "名词后缀",
            "物、小东西",
            "-cle 表示「物、小东西」：article ＝ 物品，miracle ＝ 奇迹，obstacle ＝ 障碍。也写作 -acle。",
            false,
            [
                new("article", "arti（关节、部分）＋ -cle（小部分）", "n. 物品；文章"),
                new("miracle", "mir（惊奇）＋ -acle（事物词尾）", "n. 奇迹；惊人的事例"),
                new("obstacle", "ob-（在前面）＋ sta（站）＋ -cle（事物）", "n. 障碍；妨害物")
            ]),
        new("suf-ulent", "suffix", "形容词后缀", "-ulent", "-ulent", ["-ulent"], "形容词后缀",
            "充满……的",
            "-ulent 表示「充满……的」：turbulent ＝ 骚动的，fraudulent ＝ 欺骗的。",
            false,
            [
                new("turbulent", "turb（搅动、混乱）＋ -ulent（充满……的）", "adj. 骚动的；骚乱的"),
                new("fraudulent", "fraud（欺诈）＋ -ulent（充满……的）", "adj. 欺骗的")
            ]),
        new("suf-acious", "suffix", "形容词后缀", "-acious", "-acious", ["-acious"], "形容词后缀",
            "有……倾向的、多……的",
            "-acious 表示「有……倾向的、多……的」：vivacious ＝ 活泼的，loquacious ＝ 爱说话的。",
            false,
            [
                new("vivacious", "viv（活、有生气）＋ -acious（具有……特征）", "adj. 活泼的"),
                new("loquacious", "loqu（说）＋ -acious（有……倾向的）", "adj. 爱说话的")
            ]),
        new("suf-atile", "suffix", "形容词后缀", "-atile", "-atile", ["-atile"], "形容词后缀",
            "容易……的",
            "-atile 表示「容易……的」：volatile ＝ （人或其情绪）不稳定的，volatility ＝ 不稳定性，versatile ＝ 多才多艺的。",
            false,
            [
                new("volatile", "vol（飞）＋ -atile（容易……的）", "adj. （人或其情绪）不稳定的；易变的"),
                new("volatility", "vol（飞）＋ -atile（容易……的）＋ -ity（性质）", "n. 不稳定性；挥发性（度）"),
                new("versatile", "vers（转）＋ -atile（容易……的）", "adj. 多才多艺的；通用的")
            ]),
        new("suf-aire", "suffix", "名词后缀", "-aire", "-aire", ["-aire"], "名词后缀",
            "拥有……的人",
            "-aire 表示「拥有……的人」：millionaire ＝ 百万富翁，billionaire ＝ 亿万富翁。",
            false,
            [
                new("millionaire", "million（百万）＋ -aire（拥有……的人）", "n. 百万富翁"),
                new("billionaire", "billion（十亿）＋ -aire（拥有……的人）", "n. 亿万富翁")
            ]),
        new("pre-eu", "prefix", "希腊语词成分", "eu-", "eu-", ["eu-"], "前缀",
            "好、美",
            "eu- 表示「好、美」：euphemism ＝ 委婉语，euphonious ＝ 悦耳的。",
            false,
            [
                new("euphemism", "eu-（好、悦耳）＋ phem（说话）＋ -ism（表达方式）", "委婉语；委婉说法"),
                new("euphonious", "eu-（好的）＋ phon（声音）＋ -ious（具有……性质的、多……的）", "悦耳的")
            ]),
        new("pre-epi", "prefix", "希腊语词成分", "epi- / ep-", "epi-", ["epi-", "ep-"], "前缀",
            "在……之上、在……之间",
            "epi- 表示「在……之上、在……之间」：episode ＝ 插曲，epidemic ＝ 流行的，eponym ＝ 名字被用于命名地方的人。也写作 ep-。",
            false,
            [
                new("episode", "epi-（另外、加上）＋ -sode（进入）", "插曲；插话"),
                new("epidemic", "epi-（在……之上）＋ dem（人们）＋ -ic（相关的）", "流行的；传染性的"),
                new("eponym", "ep-（在……之上）＋ onym（名字）", "名字被用于命名地方的人")
            ]),
        new("pre-pan", "prefix", "希腊语词成分", "pan-", "pan-", ["pan-"], "前缀",
            "全部、泛",
            "pan- 表示「全部、泛」：panorama ＝ 全景，pandemic ＝ （疾病）在全国（或世界）流行的。",
            false,
            [
                new("panorama", "pan-（全部）＋ -orama（所见景象）", "全景；全景画"),
                new("pandemic", "pan-（全部）＋ dem（人们）＋ -ic（相关的）", "（疾病）在全国（或世界）流行的")
            ]),
        new("pre-ortho", "prefix", "希腊语词成分", "ortho-", "ortho-", ["ortho-"], "前缀",
            "正、直",
            "ortho- 表示「正、直」：orthodox ＝ 正统的，orthography ＝ 正确拼字。",
            false,
            [
                new("orthodox", "ortho-（正确、正）＋ dox（意见、信仰）", "正统的；惯常的"),
                new("orthography", "ortho-（正确、规范）＋ -graphy（书写）", "正确拼字")
            ]),
        new("pre-archi", "prefix", "希腊语词成分", "archi-", "archi-", ["archi-"], "前缀",
            "首要、主要",
            "archi- 表示「首要、主要」：architect ＝ 建筑师，architecture ＝ 建筑学。",
            false,
            [
                new("architect", "archi-（主要、首席）＋ tect（建造者）", "建筑师；缔造者"),
                new("architecture", "archi-（主要）＋ tect（建造）＋ -ure（活动、结果）", "建筑学；结构")
            ]),
        new("pre-infra", "prefix", "位置与方向", "infra-", "infra-", ["infra-"], "前缀",
            "在……之下",
            "infra- 表示「在……之下」：infrastructure ＝ 基础，infrared ＝ 红外线。",
            false,
            [
                new("infrastructure", "infra-（在下面）＋ structure（结构）", "基础；基础设施"),
                new("infrared", "infra-（在……以下）＋ red（红色）", "红外线")
            ]),
        new("pre-neuro", "prefix", "希腊语词成分", "neuro-", "neuro-", ["neuro-"], "前缀",
            "神经",
            "neuro- 表示「神经」：neurobiology ＝ 神经生物学，neuroscientist ＝ 神经系统科学家。",
            false,
            [
                new("neurobiology", "neuro-（神经）＋ bio（生命）＋ -logy（研究）", "神经生物学"),
                new("neuroscientist", "neuro-（神经）＋ scientist（科学家）", "神经系统科学家")
            ]),
        new("pre-radio", "prefix", "程度与数量", "radio-", "radio-", ["radio-"], "前缀",
            "辐射、无线电",
            "radio- 表示「辐射、无线电」：radioactive ＝ 放射性的，radioactivity ＝ 放射（性）。",
            false,
            [
                new("radioactive", "radio-（辐射）＋ active（起作用的）", "放射性的"),
                new("radioactivity", "radio-（辐射）＋ activ(e)（起作用的）＋ -ity（性质、状态）", "放射（性）；辐射能")
            ]),
        new("pre-zoo", "prefix", "希腊语词成分", "zoo-", "zoo-", ["zoo-"], "前缀",
            "动物",
            "zoo- 表示「动物」：zoology ＝ 动物学，zoological ＝ 动物学的。",
            false,
            [
                new("zoology", "zoo-（动物）＋ -logy（研究、学科）", "动物学；动物区系"),
                new("zoological", "zoo-（动物）＋ log（研究）＋ -ical（相关的）", "动物学的；关于动物的")
            ]),
        new("pre-topo", "prefix", "希腊语词成分", "topo-", "topo-", ["topo-"], "前缀",
            "地方",
            "topo- 表示「地方」：topography ＝ 地志，topographer ＝ 地志学者。",
            false,
            [
                new("topography", "topo-（地方、地形）＋ -graphy（描绘、记录）", "地志；地形学"),
                new("topographer", "topo-（地方）＋ graph（记录、描绘）＋ -er（从事此事的人）", "地志学者")
            ]),
        new("pre-du", "prefix", "程度与数量", "du-", "du-", ["du-"], "前缀",
            "二、双",
            "du- 表示「二、双」：duplicate ＝ 副本，duplication ＝ 复制。",
            false,
            [
                new("duplicate", "du-（二）＋ plic（折）＋ -ate（动词、形容词词尾）", "副本"),
                new("duplication", "du-（二）＋ plic（折）＋ -ate（动词、形容词词尾）＋ -ion（行为、结果）", "复制")
            ]),
        new("pre-mini", "prefix", "程度与数量", "mini-", "mini-", ["mini-"], "前缀",
            "小型",
            "mini- 表示「小型」：minibus ＝ 小型公共汽车，miniskirt ＝ 迷你短裙。",
            false,
            [
                new("minibus", "mini-（小型的）＋ bus（公共汽车）", "小型公共汽车；中客车"),
                new("miniskirt", "mini-（短小的）＋ skirt（裙子）", "迷你短裙")
            ]),
        new("pre-oxy", "prefix", "希腊语词成分", "oxy-", "oxy-", ["oxy-"], "前缀",
            "氧、酸",
            "oxy- 表示「氧、酸」：oxygen ＝ 氧气，oxytocin ＝ 催产素。",
            false,
            [
                new("oxygen", "oxy-（酸）＋ -gen（产生）", "氧气"),
                new("oxytocin", "oxy-（氧）＋ toc（分娩）＋ -in（物质）", "催产素；脑下垂体后叶荷尔蒙之一种")
            ]),
        new("pre-horti", "prefix", "位置与方向", "horti-", "horti-", ["horti-"], "前缀",
            "园圃",
            "horti- 表示「园圃」：horticulture ＝ 园艺学，horticultural ＝ 园艺的。",
            false,
            [
                new("horticulture", "horti-（园圃）＋ culture（栽培）", "园艺学"),
                new("horticultural", "horti-（园圃）＋ cultur(e)（栽培）＋ -al（……的）", "园艺的")
            ]),
        new("root-patern", "root", "社会与公民", "patern", "patern", ["patern"], "词根",
            "父亲",
            "patern 表示「父亲」：paternal ＝ 父亲的，paternity ＝ 父亲的身份。",
            false,
            [
                new("paternal", "patern（父亲）＋ -al（与……有关的）", "父亲的；得自父亲的"),
                new("paternity", "patern（父亲）＋ -ity（身份、状态）", "父亲的身份")
            ]),
        new("root-glot", "root", "表达与感知", "glot", "glot", ["glot"], "词根",
            "舌头、语言",
            "glot 表示「舌头、语言」：polyglot ＝ 通晓数种语言的人，monoglot ＝ 只熟悉一种语言的。",
            false,
            [
                new("polyglot", "poly-（多）＋ glot（舌头、语言）", "通晓数种语言的人"),
                new("monoglot", "mono-（一种）＋ glot（舌头、语言）", "只熟悉一种语言的；使用单一语言的")
            ]),
        new("root-verg", "root", "位置与方向", "verg", "verg", ["verg"], "词根",
            "倾向、转向",
            "verg 表示「倾向、转向」：converge ＝ 集中于一点，convergence ＝ 集中。",
            false,
            [
                new("converge", "con-（一起）＋ verg（倾向、转向）＋ e", "集中于一点；聚合"),
                new("convergence", "con-（一起）＋ verg（倾向、转向）＋ -ence（名词后缀）", "集中；集合")
            ]),
        new("root-demn", "root", "社会与公民", "demn", "demn", ["demn"], "词根",
            "损害、判罪",
            "demn 表示「损害、判罪」：condemn ＝ 判刑，condemnation ＝ 谴责。",
            false,
            [
                new("condemn", "con-（加强）＋ demn（判罪）", "判刑；谴责"),
                new("condemnation", "con-（加强）＋ demn（判罪）＋ -ation（行为、过程或结果）", "谴责；定罪")
            ]),
        new("root-cruc", "root", "位置与方向", "cruc", "cruc", ["cruc"], "词根",
            "十字、交叉",
            "cruc 表示「十字、交叉」：crucial ＝ 决定性的，crucially ＝ 决定性的。",
            false,
            [
                new("crucial", "cruc（十字、交叉点）＋ -ial（……的）", "决定性的；重要的"),
                new("crucially", "cruc（十字、交叉点）＋ -ial（……的）＋ -ly（……地）", "决定性的；关键的")
            ]),
        new("root-liqu", "root", "高频核心词根", "liqu", "liqu", ["liqu"], "词根",
            "流动、液体",
            "liqu 表示「流动、液体」：liquid ＝ 液体的，liquor ＝ 酒。",
            false,
            [
                new("liquid", "liqu（流动、液化）＋ -id（有……性质的）", "液体的；清澈的"),
                new("liquor", "liqu（液体、流动）＋ -or（做某事的人或机器）", "酒；液体")
            ]),
        new("root-nutri", "root", "高频核心词根", "nutri", "nutri", ["nutri"], "词根",
            "滋养",
            "nutri 表示「滋养」：nutrition ＝ 营养，nutrient ＝ 营养物。",
            false,
            [
                new("nutrition", "nutri（滋养）＋ -tion（过程、学问）", "营养"),
                new("nutrient", "nutri（滋养）＋ -ent（起作用的物）", "营养物；滋养物")
            ]),
        new("root-nunci", "root", "表达与感知", "nunci", "nunci", ["nunci"], "词根",
            "宣告、说出",
            "nunci 表示「宣告、说出」：pronunciation ＝ 发音，denunciation ＝ 谴责。",
            false,
            [
                new("pronunciation", "pro-（向外）＋ nunci（宣布、说出）＋ -ation（行为、方式）", "发音；读音"),
                new("denunciation", "de-（向下）＋ nunci（宣布、说出）＋ -ation（行为）", "谴责")
            ]),
        new("root-nect", "root", "高频核心词根", "nect", "nect", ["nect"], "词根",
            "连接、捆绑",
            "nect 表示「连接、捆绑」：connect ＝ 连接，connection ＝ 联系。",
            false,
            [
                new("connect", "con-（一起）＋ nect（捆、结）", "连接；联合"),
                new("connection", "con-（一起）＋ nect（捆、结）＋ -ion（行为、过程或结果）", "联系；关系")
            ]),
        new("root-sanct", "root", "社会与公民", "sanct", "sanct", ["sanct"], "词根",
            "神圣",
            "sanct 表示「神圣」：sanctuary ＝ 圣所，sanction ＝ 制裁。",
            false,
            [
                new("sanctuary", "sanct（神圣）＋ -uary（场所）", "圣所；耶路撒冷的神殿"),
                new("sanction", "sanct（神圣）＋ -ion（行为或结果）", "制裁；认可")
            ]),
        new("root-rogat", "root", "表达与感知", "rogat", "rogat", ["rogat"], "词根",
            "询问、要求",
            "rogat 表示「询问、要求」：interrogate ＝ 询问，interrogation ＝ 讯问（审问）的行为实例。",
            false,
            [
                new("interrogate", "inter-（之间、相互）＋ rogat（询问、要求）＋ -e（词尾）", "询问"),
                new("interrogation", "inter-（之间、相互）＋ rogat（询问、要求）＋ -ion（行为、结果）", "讯问（审问）的行为实例")
            ]),
        new("root-robor", "root", "程度与数量", "robor", "robor", ["robor"], "词根",
            "力量",
            "robor 表示「力量」：corroborate ＝ 证实，corroboration ＝ 进一步的证实。",
            false,
            [
                new("corroborate", "cor-（加强）＋ robor（力量）＋ -ate（使……）", "证实"),
                new("corroboration", "cor-（加强）＋ robor（力量）＋ -ation（过程或结果）", "进一步的证实；进一步的证据")
            ]),
        new("root-stroph", "root", "位置与方向", "stroph", "stroph", ["stroph"], "词根",
            "转",
            "stroph 表示「转」：catastrophe ＝ 大灾难，catastrophic ＝ 灾难性的。",
            false,
            [
                new("catastrophe", "cata-（向下、彻底）＋ stroph（转）＋ -e（词尾）", "大灾难；大祸"),
                new("catastrophic", "cata-（向下、彻底）＋ stroph（转）＋ -ic（……的）", "灾难性的；惨重的")
            ]),
        new("root-ultim", "root", "程度与数量", "ultim", "ultim", ["ultim"], "词根",
            "最远、最后",
            "ultim 表示「最远、最后」：ultimate ＝ 最后的，ultimately ＝ 最后。",
            false,
            [
                new("ultimate", "ultim（最远、最后）＋ -ate（……的）", "最后的；最好的"),
                new("ultimately", "ultim（最远、最后）＋ -ate（……的）＋ -ly（……地）", "最后；最终")
            ]),
        new("root-virt", "root", "社会与公民", "virt", "virt", ["virt"], "词根",
            "力量、美德",
            "virt 表示「力量、美德」：virtual ＝ 实质上的，virtually ＝ 实际上。",
            false,
            [
                new("virtual", "virt（能力、实效）＋ -ual（……的）", "实质上的；虚拟的"),
                new("virtually", "virt（能力、实效）＋ -ual（……的）＋ -ly（……地）", "实际上；事实上")
            ]),
        new("root-vertebr", "root", "高频核心词根", "vertebr", "vertebr", ["vertebr"], "词根",
            "脊椎",
            "vertebr 表示「脊椎」：vertebrate ＝ 脊椎动物，invertebrate ＝ 无脊椎动物。",
            false,
            [
                new("vertebrate", "vertebr（脊椎）＋ -ate（具有……的）", "脊椎动物"),
                new("invertebrate", "in-（无）＋ vertebr（脊椎）＋ -ate（形容词后缀）", "无脊椎动物")
            ]),
        new("root-olesc", "root", "高频核心词根", "olesc", "olesc", ["olesc"], "词根",
            "生长",
            "olesc 表示「生长」：adolescent ＝ 青春期的，adolescence ＝ 青春期。",
            false,
            [
                new("adolescent", "ad-（向）＋ olesc（长大）＋ -ent（处于过程中的）", "青春期的；青少年的"),
                new("adolescence", "ad-（向）＋ olesc（生长、长大）＋ -ence（状态、时期）", "青春期")
            ]),
        new("root-penetr", "root", "位置与方向", "penetr", "penetr", ["penetr"], "词根",
            "进入内部",
            "penetr 表示「进入内部」：penetrate ＝ 穿过，penetration ＝ 侵入。",
            false,
            [
                new("penetrate", "penetr（进入内部）＋ -ate（动词词尾）", "穿过；了解"),
                new("penetration", "penetr（进入内部）＋ -ate（动词词尾）＋ -ion（行为、结果）", "侵入；渗透")
            ]),
        new("root-perpet", "root", "程度与数量", "perpet / perpetu", "perpet", ["perpet", "perpetu"], "词根",
            "持续、永久",
            "perpet 表示「持续、永久」：perpetual ＝ 永久的，perpetuate ＝ 使永存，perpetuity ＝ 永久。也写作 perpetu。",
            false,
            [
                new("perpetual", "perpet（持续向前）＋ -ual（……的）", "永久的；永恒的"),
                new("perpetuate", "perpetu（连续、永久）＋ -ate（使）", "使永存；使人记住不忘"),
                new("perpetuity", "perpetu（永久）＋ -ity（状态）", "永久；永恒")
            ]),
        new("root-decim", "root", "程度与数量", "decim", "decim", ["decim"], "词根",
            "十分之一",
            "decim 表示「十分之一」：decimal ＝ 小数的，decimation ＝ 多数人的杀害。",
            false,
            [
                new("decimal", "decim（十分之一）＋ -al（相关的）", "小数的；十进位的"),
                new("decimation", "decim（十分之一）＋ -ate（做……）＋ -ion（行为、结果）", "多数人的杀害；大量毁灭")
            ]),
        new("root-culmin", "root", "位置与方向", "culmin", "culmin", ["culmin"], "词根",
            "顶点",
            "culmin 表示「顶点」：culminate ＝ 达到极点，culmination ＝ 顶点。",
            false,
            [
                new("culminate", "culmin（顶点）＋ -ate（动词词尾）", "达到极点"),
                new("culmination", "culmin（顶点）＋ -ate（动词词尾）＋ -ion（行为、结果）", "顶点；高潮")
            ]),
        new("root-athl", "root", "社会与公民", "athl", "athl", ["athl"], "词根",
            "竞赛",
            "athl 表示「竞赛」：athlete ＝ 运动员，athletic ＝ 运动的。",
            false,
            [
                new("athlete", "athl（竞赛、奖品）＋ -ete（参赛者的词尾）", "运动员；身强力壮的人"),
                new("athletic", "athl（竞赛、奖品）＋ -et(e)（参赛者）＋ -ic（……的）", "运动的；体格健壮的")
            ]),
        new("root-articul", "root", "表达与感知", "articul", "articul", ["articul"], "词根",
            "关节、分节",
            "articul 表示「关节、分节」：articulate ＝ 发音清晰的，articulation ＝ 清晰度。",
            false,
            [
                new("articulate", "articul（关节、分节）＋ -ate（使……、……的）", "发音清晰的；善于表达的"),
                new("articulation", "articul（关节、分节）＋ -ate（使……、……的）＋ -ion（行为、结果）", "清晰度；咬合")
            ]),
        new("root-arbitr", "root", "社会与公民", "arbitr", "arbitr", ["arbitr"], "词根",
            "裁决",
            "arbitr 表示「裁决」：arbitrate ＝ 仲裁，arbitration ＝ 仲裁。",
            false,
            [
                new("arbitrate", "arbitr（裁决、仲裁）＋ -ate（动词词尾）", "仲裁"),
                new("arbitration", "arbitr（裁决、仲裁）＋ -ate（动词词尾）＋ -ion（行为、结果）", "仲裁；公断")
            ]),
        new("root-atroc", "root", "表达与感知", "atroc", "atroc", ["atroc"], "词根",
            "残酷、可怕",
            "atroc 表示「残酷、可怕」：atrocity ＝ 暴行，atrocious ＝ 恶毒的。",
            false,
            [
                new("atrocity", "atroc（凶残、残酷）＋ -ity（性质或行为名词词尾）", "暴行；凶恶"),
                new("atrocious", "atroc（残酷、可怕）＋ -ious（……的）", "恶毒的；残忍的")
            ]),
        new("root-fabul", "root", "表达与感知", "fabul", "fabul", ["fabul"], "词根",
            "故事、寓言",
            "fabul 表示「故事、寓言」：fabulous ＝ 难以置信的，fabulously ＝ 难以置信地。",
            false,
            [
                new("fabulous", "fabul（故事、寓言）＋ -ous（……的）", "难以置信的；传说的"),
                new("fabulously", "fabul（故事、寓言）＋ -ous（……的）＋ -ly（……地）", "难以置信地；惊人地")
            ]),
        new("root-fragr", "root", "表达与感知", "fragr", "fragr", ["fragr"], "词根",
            "散发香气",
            "fragr 表示「散发香气」：fragrant ＝ 芳香的，fragrance ＝ 香味。",
            false,
            [
                new("fragrant", "fragr（散发香气）＋ -ant（……的）", "芳香的；愉快的"),
                new("fragrance", "fragr（散发香气）＋ -ance（性质、气味）", "香味")
            ]),
        new("root-friger", "root", "表达与感知", "friger", "friger", ["friger"], "词根",
            "冷",
            "friger 表示「冷」：refrigerator ＝ 冰箱，refrigeration ＝ 制冷。",
            false,
            [
                new("refrigerator", "re-（加强）＋ friger（冷）＋ -ate（使……）＋ -or（人或物）", "冰箱"),
                new("refrigeration", "re-（加强）＋ friger（冷）＋ -ate（使……）＋ -ion（行为、结果）", "制冷；冷藏")
            ]),
        new("root-glor", "root", "社会与公民", "glor", "glor", ["glor"], "词根",
            "光荣",
            "glor 表示「光荣」：glorious ＝ 值得称道的，gloriously ＝ 光荣地。",
            false,
            [
                new("glorious", "glor(y→i)（光荣、荣耀）＋ -ous（具有……性质的）", "值得称道的；光荣的"),
                new("gloriously", "glor(y→i)（光荣、荣耀）＋ -ous（具有……性质的）＋ -ly（……地）", "光荣地；辉煌地")
            ]),
        new("root-hibern", "root", "高频核心词根", "hibern", "hibern", ["hibern"], "词根",
            "冬天",
            "hibern 表示「冬天」：hibernate ＝ （某些动物）冬眠，hibernation ＝ 冬眠。",
            false,
            [
                new("hibernate", "hibern（冬天）＋ -ate（度过、进入状态）", "（某些动物）冬眠"),
                new("hibernation", "hibern（冬天）＋ -ate（度过、进入状态）＋ -ion（行为、结果）", "冬眠；避寒")
            ]),
        new("root-singul", "root", "程度与数量", "singul", "singul", ["singul"], "词根",
            "单个",
            "singul 表示「单个」：singular ＝ 单数的，singularity ＝ 异常。",
            false,
            [
                new("singular", "singul（单个）＋ -ar（……的）", "单数的；单一的"),
                new("singularity", "singul（单个）＋ -ar（……的）＋ -ity（性质、程度）", "异常；奇点")
            ]),
        new("root-suprem", "root", "程度与数量", "suprem", "suprem", ["suprem"], "词根",
            "最高",
            "suprem 表示「最高」：supreme ＝ 最高的，supremacy ＝ 至高。",
            false,
            [
                new("supreme", "suprem（最高）＋ -e（拼写词尾）", "最高的；至上的"),
                new("supremacy", "suprem（最高）＋ -acy（地位）", "至高；最高权力")
            ]),
        new("root-strenu", "root", "程度与数量", "strenu", "strenu", ["strenu"], "词根",
            "有力、费力",
            "strenu 表示「有力、费力」：strenuous ＝ 费力的，strenuously ＝ 奋发地。",
            false,
            [
                new("strenuous", "strenu（有力、积极）＋ -ous（……的）", "费力的；须用力应付的"),
                new("strenuously", "strenu（有力、积极）＋ -ous（……的）＋ -ly（……地）", "奋发地；费力地")
            ]),
        new("root-matur", "root", "高频核心词根", "matur", "matur", ["matur"], "词根",
            "成熟",
            "matur 表示「成熟」：maturity ＝ 成熟，maturation ＝ 化脓。",
            false,
            [
                new("maturity", "matur(e)（成熟）＋ -ity（性质、程度）", "成熟；到期"),
                new("maturation", "matur(e)（成熟）＋ -ation（过程）", "化脓；成熟")
            ]),
        new("root-mascul", "root", "社会与公民", "mascul", "mascul", ["mascul"], "词根",
            "男性",
            "mascul 表示「男性」：masculine ＝ 男性的，masculinity ＝ 男性。",
            false,
            [
                new("masculine", "mascul（男性）＋ -ine（……的）", "男性的；阳性的"),
                new("masculinity", "mascul（男性）＋ -ine（……的）＋ -ity（性质、状态）", "男性；男子气")
            ]),
        new("root-majest", "root", "社会与公民", "majest", "majest", ["majest"], "词根",
            "威严",
            "majest 表示「威严」：majesty ＝ 威严，majestic ＝ 宏伟的。",
            false,
            [
                new("majesty", "majest（伟大、尊严）＋ -y（性质）", "威严；雄伟"),
                new("majestic", "majest（威严）＋ -ic（……的）", "宏伟的；庄严的")
            ]),
        new("root-myster", "root", "表达与感知", "myster", "myster", ["myster"], "词根",
            "秘密、神秘",
            "myster 表示「秘密、神秘」：mysterious ＝ 神秘的，mysteriously ＝ 神秘地。",
            false,
            [
                new("mysterious", "myster(y→i)（秘密、神秘）＋ -ous（具有……性质的）", "神秘的；难以理解的"),
                new("mysteriously", "myster(y→i)（秘密、神秘）＋ -ous（具有……性质的）＋ -ly（……地）", "神秘地；诡秘地")
            ]),
        new("root-ethn", "root", "社会与公民", "ethn", "ethn", ["ethn"], "词根",
            "民族",
            "ethn 表示「民族」：ethnic ＝ 种族的，ethnicity ＝ 种族划分。",
            false,
            [
                new("ethnic", "ethn（民族、族群）＋ -ic（……的）", "种族的；人种的"),
                new("ethnicity", "ethn（民族、族群）＋ -ic（……的）＋ -ity（性质、程度）", "种族划分；属于少数民族")
            ]),
        new("root-funct", "root", "高频核心词根", "funct", "funct", ["funct"], "词根",
            "执行、作用",
            "funct 表示「执行、作用」：function ＝ 功能，functional ＝ 功能的。",
            false,
            [
                new("function", "funct（执行、履行）＋ -ion（行为、状态或结果）", "功能；函数"),
                new("functional", "funct（执行、履行）＋ -ion（行为、状态或结果）＋ -al（与……有关的）", "功能的；实用的")
            ]),
        new("root-chiev", "root", "高频核心词根", "chiev", "chiev", ["chiev"], "词根",
            "头、尽头",
            "chiev 表示「头、尽头」：achieve ＝ 完成，achievement ＝ 完成，achievable ＝ 做得成的。",
            false,
            [
                new("achieve", "a-（到）＋ chiev（头、尽头）＋ e（词尾）", "完成；达到"),
                new("achievement", "a-（到）＋ chiev（头、尽头）＋ e（词尾）＋ -ment（行为、结果）", "完成；成就"),
                new("achievable", "a-（到）＋ chiev（头、尽头）＋ -able（能……的）", "做得成的")
            ])
    ];

    private static readonly Dictionary<string, IReadOnlyList<RootAffixEntry>> VariantLookup = BuildVariantLookup();

    // The curated core (高频前后缀 / 核心词根) ends before root-sume; the entries from there on
    // extend the handbook to the building blocks the built-in mnemonics use (扩展词根词缀).
    private const string FirstExtendedId = "root-sume";
    private static readonly HashSet<string> ExtendedIds =
        Entries.SkipWhile(entry => entry.Id != FirstExtendedId).Select(entry => entry.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether the entry is one of the 扩展 entries rather than the curated core.</summary>
    public static bool IsExtended(RootAffixEntry entry) => ExtendedIds.Contains(entry.Id);

    public static int CoreCount => Entries.Count - ExtendedIds.Count;
    public static int ExtendedCount => ExtendedIds.Count;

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
    /// (the entries in the mistake book); other scopes put up to a quarter of the round on those entries
    /// when the scope contains them, so missed ones come back sooner. Wrong options never share a core character with the answer, so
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
            "prefix" => Entries.Where(e => e.Category == "prefix" && e.Id != "pre-multi" && !IsExtended(e)).ToArray(),
            "suffix" => Entries.Where(e => e.Category == "suffix" && !IsExtended(e)).ToArray(),
            "root" => Entries.Where(e => e.Category == "root" && e.Id != "root-tele" && !IsExtended(e)).ToArray(),
            "extended" => Entries.Where(IsExtended).ToArray(),
            "all" => Entries.Where(e => e.Id is not ("pre-multi" or "root-tele")).ToArray(),
            _ => Entries.Where(e => e.IsStarter).ToArray()
        };
        if (pool.Length < 4) pool = Entries.Where(e => e.IsStarter).ToArray();

        var size = Math.Clamp(count, 4, Math.Min(12, pool.Length));
        var missedIds = new HashSet<string>(onlyEntryIds ?? [], StringComparer.OrdinalIgnoreCase);
        var missedInScope = pool.Where(e => missedIds.Contains(e.Id)).OrderBy(_ => rng.Next()).Take(Math.Max(1, size / 4)).ToArray();
        var selected = missedInScope
            .Concat(pool.Except(missedInScope).OrderBy(_ => rng.Next()))
            .Take(size)
            .OrderBy(_ => rng.Next())
            .ToArray();
        return selected.Select((entry, i) => BuildQuestion(entry, i, rng)).ToArray();
    }

    /// <summary>
    /// 错题重练: each missed entry is asked again with the options it had when it was missed (in a new
    /// order); an older mistake saved without its options gets a fresh question.
    /// Prioritizes higher-weight mistakes first and skips entries already reviewed today by default.
    /// </summary>
    public static IReadOnlyList<RootAffixQuizQuestion> BuildMistakeQuiz(
        IReadOnlyList<MistakeBookItem> mistakes,
        int count = 8,
        Random? rng = null,
        bool excludeReviewedToday = true,
        DateTimeOffset? now = null)
    {
        rng ??= Random.Shared;
        var picked = MistakeBookStore.PickPriorityItems(mistakes, 0, excludeReviewedToday, now, rng)
            .Select(m => (Item: m, Entry: (m.ContextItemId ?? "").StartsWith(MistakeBookStore.GuideItemPrefix, StringComparison.Ordinal)
                ? FindById(m.ContextItemId![MistakeBookStore.GuideItemPrefix.Length..]) : null))
            .Where(x => x.Entry != null)
            .GroupBy(x => x.Entry!.Id).Select(g => g.First())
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
        }).ToArray();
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
                _ => $"词根「{target.Form}」（常见于 {sampleWords}）的核心含义是什么？"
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
