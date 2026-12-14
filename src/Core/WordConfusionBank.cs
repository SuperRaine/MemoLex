namespace MemoLex.Core;

public sealed record ConfusionWordHook(string Word, string Hook, string? HighlightPart = null);

public sealed record ConfusionGroup(
    string SharedAnchor,
    ConfusionWordHook[] Members);

/// <summary>
/// High-frequency confusable word groups with memory-first differentiation hooks
/// (root/affix breakdown, visual letter cues, and associative mnemonics).
/// </summary>
public static class WordConfusionBank
{
    private static readonly ConfusionGroup[] Groups =
    [
        new("共同词根 sta / stat（站立、立足）· 抓后缀一眼分清", [
            new("statue", "statu + e → 雕像（站着不动）｜e 像一只鹅的雕塑", "e"),
            new("status", "statu + s → 地位、状态（站的位置）｜s 像地位曲曲折折上上下下", "s"),
            new("stature", "statu + re → 声望、身材（在人们心中站着的形象）｜re 记作「在人们心中」", "re"),
            new("statute", "statu + te → 法规、法令（国家立足的根本）｜te 记作「特别」，针对特别事项立法", "te"),
            new("station", "sta + tion → 车站、驻地（站着等车/驻守的地方）", "tion"),
            new("static", "sta + tic → 静止的、静电（保持站着不动）", "tic"),
            new("state", "stat + e → 状态、国家、陈述（站稳确立的局面）", "te")
        ]),
        new("ki- / kid- 形近组 · 拆开前后两截直接记住", [
            new("kidnap", "kid（孩子）+ nap（打盹）→ 趁孩子打盹偷偷带走 → 绑架、诱拐", "nap"),
            new("kinship", "kin（亲属、同族）+ -ship（关系）→ 亲属关系、血缘关系", "nship"),
            new("kidney", "kid（小孩）+ ney（谐音“泥”）→ 小孩用泥捏的一对豆形器官 → 肾脏", "ney"),
            new("kindred", "kin（亲属）+ -dred → 同族的、血缘相近的", "ndred"),
            new("kindle", "kind（火种柴火）+ -le → 点燃、激起（感情）", "ndle"),
            new("kinda", "kind of 的口语连读缩略 → 有点儿、稍微", "nda")
        ]),
        new("ad + a/o/e + pt · 只看中间一个元音字母", [
            new("adapt", "ad + apt（适合）→ 适应、改编｜a 记作「all around 到处适应」", "a"),
            new("adopt", "ad + opt（选择）→ 采纳、收养｜o 像圆圈「圈选出来」", "o"),
            new("adept", "ad + ept → 熟练的、内行的｜e 记作「expert 专家」", "e")
        ]),
        new("单 s 与双 ss · 多一个 s 多一份甜", [
            new("desert", "单 s 荒凉缺水 → 沙漠；把人丢在荒处 → 遗弃、抛弃", "s"),
            new("dessert", "双 ss（sweet sugar 双倍甜）→ 餐后甜点", "ss")
        ]),
        new("a / e / ef 词首之差 · 动作、结果与用力", [
            new("affect", "a 记作 act（动作）→ vt. 影响、感动", "a"),
            new("effect", "e 记作 end（结果）→ n. 效果、影响", "e"),
            new("effort", "ef（出）+ fort（力量）→ 使出力量 → 努力", "ef")
        ]),
        new("pal 与 ple 词尾 · 记「人」还是记「规则」", [
            new("principal", "结尾 pal（伙伴 = 人）→ 校长；主要的、首要的", "pal"),
            new("principle", "结尾 -ple 同 rule（规则）→ 原则、原理", "ple")
        ]),
        new("ary 与 ery 一字之差 · 停住 vs 信封", [
            new("stationary", "a 记作 at rest（停在原地）→ 静止的、不动的", "a"),
            new("stationery", "e 记作 envelope（信封）→ 文具、信纸", "e")
        ]),
        new("i 与 e 一字之差 · 赞美你 vs 补完整", [
            new("compliment", "i 记作「I like you」→ 赞美、恭维", "i"),
            new("complement", "e 记作「complete 完整」→ 补充、补足", "e")
        ]),
        new("qui- 三兄弟 · 看结尾 et / te / t", [
            new("quiet", "结尾 et（e 在 t 前，闭嘴安静）→ 安静的、轻声的", "et"),
            new("quite", "结尾 te（t 顶在前面，程度拉满）→ 相当、完全", "te"),
            new("quit", "最短没有 e，干脆停掉 → 退出、放弃、戒掉", "t")
        ]),
        new("双 oo 与单 o · 空间松动 vs 少了一个", [
            new("loose", "双 oo 空间宽敞松动 → 松的、宽松的", "oo"),
            new("lose", "单 o 丢掉了一个 o → 丢失、输掉", "o")
        ]),
        new("ai 与 ia 顺序 · 放牛呼吸空气 vs 天天写日记", [
            new("dairy", "d + air（户外空气放牛）→ 乳制品、奶牛场", "ai"),
            new("diary", "di（day 每天）+ ary → 日记、日记本", "ia")
        ]),
        new("el 与 le 顺序 · 展开双翅 vs 直角夹角", [
            new("angel", "结尾 el 像展开的翅膀 → 天使", "el"),
            new("angle", "结尾 le 像直角 L 的拐角 → 角度、视角", "le")
        ]),
        new("ar 与 er 词尾 · 祭台架子 vs 动手改动", [
            new("altar", "ar 像高台支架 → 祭坛、圣坛", "ar"),
            new("alter", "er 动词动作 → 改变、修改", "er")
        ]),
        new("broad（宽）与 board（板）· 字母 o/a 位置决定意思", [
            new("abroad", "a + broad（广阔海外）→ 在国外、到国外", "broad"),
            new("aboard", "a + board（登上船板/机舱）→ 在船/飞机/车上", "board"),
            new("broad", "ro 开口宽大 → 宽阔的、广泛的", "ro"),
            new("board", "oar（船桨）配木板 → 木板、登机、董事会", "oa")
        ]),
        new("cil 与 sel 词尾 · 市政委员会 vs 给建议的人", [
            new("council", "cil 联想 city（市政厅）→ 委员会、议会", "cil"),
            new("counsel", "sel 联想 tell（告知劝说）→ 劝告、忠告、法律顾问", "sel")
        ]),
        new("共同词根 migr（迁移）· 看前缀 e 出 / im 入", [
            new("emigrate", "e-（向外）+ migrate → 移居国外、迁出", "e"),
            new("immigrate", "im-（向内）+ migrate → 移居入境、迁入", "im"),
            new("migrate", "词根 migr（移动）→ 迁徙、移居", "migr")
        ]),
        new("共同词根 min（突出、逼近）· 看前缀区分远近", [
            new("eminent", "e-（向外突出）→ 杰出的、显赫的", "e"),
            new("imminent", "im-（压在眼前）→ 迫在眉睫的、即将发生的", "im"),
            new("prominent", "pro-（向前凸出）→ 显著的、突出的、著名的", "pro")
        ]),
        new("e- 与 il- 前缀 · 引出来 vs 不合法", [
            new("elicit", "e-（引出）+ licit → 引出、套出（回答/反应）", "e"),
            new("illicit", "il-（否定）+ licit（合法）→ 非法的、违禁的", "il")
        ]),
        new("e- 与 il- + 词根 lig/leg · 选得中 vs 读不出", [
            new("eligible", "e-（出）+ lig（选择）→ 能被选中的 → 合格的、有资格的", "e"),
            new("illegible", "il-（不）+ leg（读）→ 读不出来的 → 字迹模糊难辨的", "il")
        ]),
        new("de- / dis- 辨形 · 得体、下降与异议", [
            new("decent", "dec（得体）→ 体面的、像样的、正派的", "dec"),
            new("descent", "de-（向下）+ scend（爬）→ 下降、血统出身", "sc"),
            new("dissent", "dis-（分歧）+ sent（感觉/想法）→ 不同意见、异议", "ss")
        ]),
        new("少 e 与多 e · 道德原则 vs 鼓舞的能量", [
            new("moral", "无 e → 道德的、寓意", "al"),
            new("morale", "多一个 e（联想 energy 能量）→ 士气、斗志", "ale")
        ]),
        new("单 n 与双 nn · 个人属性 vs 集体人员", [
            new("personal", "-al 形容词尾 → 个人的、私人的", "al"),
            new("personnel", "双 nn + el（两个人手聚在一起）→ 全体人员、人事部门", "nnel")
        ]),
        new("pre-（在前）与 pro-（向前）+ 词根 ced（走）", [
            new("precede", "pre-（在前面）+ cede（走）→ 先于、在…之前", "pre"),
            new("proceed", "pro-（向前）+ ceed（走）→ 继续进行、前进", "pro")
        ]),
        new("pro- 与 per- + secute（追随）· 当庭起诉 vs 步步迫害", [
            new("prosecute", "pro-（在法庭前）+ secute → 起诉、控告", "pro"),
            new("persecute", "per-（一直追着不放）+ secute → 迫害、烦扰", "per")
        ]),
        new("firm（坚固）与 form（形状）· 抓核心词根", [
            new("confirm", "con- + firm（坚固）→ 让事实站稳 → 确认、证实", "firm"),
            new("conform", "con-（共同）+ form（形状）→ 形状保持一致 → 遵守、符合", "form")
        ]),
        new("共同词根 quire（寻求）· 看前缀 ac / in / re", [
            new("acquire", "ac-（去拿到）+ quire → 经过努力拿到手 → 获得、习得", "ac"),
            new("inquire", "in-（向内探问）+ quire → 打听、询问、调查", "in"),
            new("require", "re-（反复索要）+ quire → 需要、要求", "re")
        ]),
        new("ex- + pand / pend / tend · 摊开、花钱、拉长", [
            new("expand", "ex- + pand（联想平底锅 pan 摊平）→ 扩张、展开", "pand"),
            new("expend", "ex- + pend（同 spend 花钱）→ 花费、消耗", "pend"),
            new("extend", "ex- + tend（伸展拉长）→ 延伸、延长、提供", "tend")
        ]),
        new("-ic 与 -ical · 领域属性 vs 精打细算", [
            new("economic", "-ic 学科/领域 → 经济的、经济学的", "ic"),
            new("economical", "-ical（联想 cal 计算着花钱）→ 节俭的、省钱的、划算的", "ical")
        ]),
        new("respect 三兄弟 · 看后缀 -able / -ful / -ive", [
            new("respectable", "-able（值得被…）→ 值得尊敬的、体面的", "able"),
            new("respectful", "-ful（充满敬意）→ 恭敬的、有礼貌的", "ful"),
            new("respective", "-ive（各自对应的）→ 各自的、分别的", "ive")
        ]),
        new("consider 双胞胎 · 看后缀 -able / -ate", [
            new("considerable", "-able（大到值得考虑）→ 相当大的、可观的", "able"),
            new("considerate", "-ate（替别人着想的）→ 体贴的、考虑周到的", "ate")
        ]),
        new("sens- 双胞胎 · 理性判断 vs 敏锐易受刺激", [
            new("sensible", "-ible（有理智常识的）→ 明智的、合情理的", "ible"),
            new("sensitive", "-itive（对外界反应强烈）→ 敏感的、灵敏的", "itive")
        ]),
        new("imagin- 三兄弟 · 看后缀 -able / -ary / -ative", [
            new("imaginable", "-able（能被想到）→ 可想象的", "able"),
            new("imaginary", "-ary（虚构出来的）→ 虚构的、假想的", "ary"),
            new("imaginative", "-ative（富有想象力）→ 富有想象力的", "ative")
        ]),
        new("-ual 与 -uous · 时断时续 vs 连绵不断", [
            new("continual", "-ual（反复停了又来）→ 频繁的、时断时续的", "ual"),
            new("continuous", "-uous（u-o-u 连成一线）→ 连续不断的", "uous")
        ]),
        new("-ic 与 -ical · 载入史册 vs 历史相关", [
            new("historic", "-ic → 历史上著名的、具有重大历史意义的", "ic"),
            new("historical", "-ical → 历史上的、历史学的（如历史资料）", "ical")
        ]),
        new("-ial 与 -ious · 工业的 vs 勤奋的", [
            new("industrial", "industry + -al → 工业的、产业的", "ial"),
            new("industrious", "-ious（us 拼命干活）→ 勤奋的、刻苦的", "ious")
        ]),
        new("intense 与 intensive · 程度强烈 vs 集中密集", [
            new("intense", "词根 tens（拉紧）→ 强烈的、剧烈的、紧张的", "e"),
            new("intensive", "-ive（密集投入）→ 密集的、集中的、精深的", "ive")
        ]),
        new("liter-（文字）三兄弟 · 逐字、文学、识字", [
            new("literal", "-al → 字面上的、逐字的", "al"),
            new("literary", "-ary（文学艺术）→ 文学的、书面的", "ary"),
            new("literate", "-ate（受过教育的）→ 识字的、有文化的", "ate")
        ]),
        new("neglig-（忽视）双胞胎 · 人疏忽 vs 事微小", [
            new("negligent", "-ent（形容人粗心）→ 疏忽的、失职的", "ent"),
            new("negligible", "-ible（小到可以忽略）→ 微不足道的、可忽略的", "ible")
        ]),
        new("per-（穿透看）与 pro-（向前看）+ spective", [
            new("perspective", "per-（穿透看）→ 视角、观点、透视法", "per"),
            new("prospective", "pro-（向前看）→ 预期的、未来的、潜在的", "pro")
        ]),
        new("sure（确定）三兄弟 · 看前缀 as / en / in", [
            new("assure", "as-（向人说）→ 向某人保证、使确信", "as"),
            new("ensure", "en-（使成为）→ 确保、保证（某事发生）", "en"),
            new("insure", "in-（入保）→ 投保、给…上保险", "in")
        ]),
        new("rise（升起）四兄弟 · 区分及物与不及物", [
            new("arise", "a- + rise（vi.）→ 出现、产生（问题/机会）", "a"),
            new("arouse", "a- + rouse（vt.）→ 唤起、激起（兴趣/情绪）", "ou"),
            new("rise", "vi. 自己升起 → 上升、上涨（无宾语）", "i"),
            new("raise", "vt. 动手抬起 → 举起、提高、筹集（后接宾语）", "ai")
        ]),
        new("良心（名词）与清醒（形容词）", [
            new("conscience", "con- + science（内心的知晓）→ 良心、道德心", "ience"),
            new("conscious", "-ous 形容词尾 → 有意识的、清醒的", "ious")
        ]),
        new("costume（服装）与 custom（习俗）", [
            new("costume", "多一个 e（联想舞台戏服）→ 服装、戏装", "e"),
            new("custom", "无 e（日常惯例）→ 习俗、惯例；复数表海关", "om")
        ]),
        new("-ce（名词）与 -se（动词）", [
            new("device", "-ce 名词尾 → 装置、设备、手段", "ce"),
            new("devise", "-se 动词尾 → 设计、发明、想出", "se")
        ]),
        new("o（晒干成洞）与 a（air 气流）", [
            new("drought", "中间 o 像被烈日晒干的圆坑 → 干旱、旱灾", "o"),
            new("draught", "中间 a 联想 air（空气气流）→ 穿堂风、草图", "a")
        ]),
        new("ex-（外露）与 im-（内含）+ plicit（折叠）", [
            new("explicit", "ex-（摊在外面）→ 明确的、直截了当的", "ex"),
            new("implicit", "im-（折在里面）→ 含蓄的、隐含的", "im")
        ]),
        new("form（正式）与 former（以前）", [
            new("formally", "formal（正式的）+ -ly → 正式地", "a"),
            new("formerly", "former（从前的）+ -ly → 以前、从前", "er")
        ]),
        new("i（天才 genius）与 u（天然质朴）", [
            new("ingenious", "i 联想 genius（天才）→ 巧妙的、有独创性的", "i"),
            new("ingenuous", "u 像开口坦诚微笑 → 天真的、坦率的", "u")
        ]),
        new("单 t（更晚）与双 tt（后者）", [
            new("later", "单 t（late 比较级）→ 后来、更晚", "t"),
            new("latter", "双 tt（两者排在第二个）→ 后者、后半的", "tt"),
            new("lately", "-ly 副词 → 最近、近来", "ly")
        ]),
        new("med / met / ment 辨形 · 奖牌、干涉、金属、精神", [
            new("medal", "d 像圆形奖章 → 奖牌、勋章", "d"),
            new("meddle", "双 dd（多管闲事伸两只手）→ 干涉、乱动", "ddle"),
            new("metal", "t 像坚硬钢架 → 金属", "t"),
            new("mental", "ment（心智、头脑）→ 精神的、心理的", "nt")
        ]),
        new("pa 与 pe 词首 · 巡逻 vs 汽油", [
            new("patrol", "pa 记作「爬坡巡逻」→ 巡逻、巡查", "a"),
            new("petrol", "pe 来自 petroleum（石油）→ 汽油", "e")
        ]),
        new("a（walk 漫步）与 o（张嘴惊叹）", [
            new("wander", "a 联想 walk（漫步）→ 漫游、徘徊、走神", "a"),
            new("wonder", "o 像张大嘴惊奇 → 想知道、惊叹、奇迹", "o")
        ]),
        new("wea-（空气）与 whe-（疑问）", [
            new("weather", "含 air 的 a（大气变化）→ 天气、经受住", "ea"),
            new("whether", "wh- 疑问引导词 → 是否", "he")
        ]),
        new("voc（召唤）与 vac（空出）", [
            new("vocation", "voc（声音召唤 = 天职）→ 职业、使命", "o"),
            new("vacation", "vac（空出时间）→ 假期、休假", "a")
        ]),
        new("无 e（城市）与有 e（优雅礼节）", [
            new("urban", "词根 urb（城市）→ 城市的、都市的", "an"),
            new("urbane", "多一个 e（都市绅士风度）→ 温文尔雅的、有礼貌的", "ane")
        ]),
        new("war（警惕）与 wear（磨累）", [
            new("wary", "war（战时保持戒备）→ 谨慎的、警惕的", "a"),
            new("weary", "wear（磨损耗尽）→ 疲倦的、厌烦的", "ea")
        ]),
        new("ac 与 ca 字母顺序 · 神圣 vs 害怕", [
            new("sacred", "sacr（神圣，同 sacrifice）→ 神圣的、庄严的", "ac"),
            new("scared", "scare（惊吓）+ -d → 害怕的、恐惧的", "ca")
        ]),
        new("ck 与 ct 词尾 · 跑道踪迹 vs 大片土地", [
            new("track", "ck 联想脚印跑道 → 轨道、足迹、追踪", "ck"),
            new("tract", "tract（拉出一整片）→ 大片土地、小册子、消化道", "ct")
        ]),
        new("ai 与 ia 顺序 · 拖尾小径 vs 试验审判", [
            new("trail", "tail（尾巴）加 r → 拖着尾巴走出的小径、痕迹、追踪", "ai"),
            new("trial", "try（尝试、审理）的名词 → 试验、审判", "ia")
        ]),
        new("tread / thread / threat · 踩踏、穿线、威胁", [
            new("tread", "最短，双脚踩踏 → 踩、踏、步态", "d"),
            new("thread", "多 h 像穿针引线 → 线、线索、帖子串", "h"),
            new("threat", "含 eat（仿佛要吃掉你）→ 威胁、恐吓", "at")
        ]),
        new("同音三兄弟 · 引用、地点、视野", [
            new("cite", "c 像张嘴引用别人话 → 引用、举证", "c"),
            new("site", "sit（坐落之地）→ 地点、遗址、网站", "s"),
            new("sight", "see（看）的名词 → 视力、景象、看见", "gh")
        ]),
        new("ac / as / ex + cess/sess · 通道、评估、过度", [
            new("access", "ac-（去接近）+ cess（走）→ 通道、使用权、获取", "ac"),
            new("assess", "as- + sess（坐下来估价）→ 评估、评定", "as"),
            new("excess", "ex-（超出）+ cess（走）→ 过度、过量、超过", "ex")
        ]),
        new("ad-（迎面顶着）与 a-（转身避开）+ verse", [
            new("adverse", "ad-（迎面冲撞）→ 不利的、逆境的", "ad"),
            new("averse", "a-（转脸离开）→ 反对的、厌恶的", "a")
        ]),
        new("共同词根 lus（玩弄）· 暗指、幻觉、妄想", [
            new("allusion", "al-（暗中指向）→ 暗指、典故", "al"),
            new("illusion", "il-（眼前错觉）→ 幻觉、错觉", "il"),
            new("delusion", "de-（严重蒙蔽）→ 妄想、错觉", "de")
        ]),
        new("censor / censure / sensor · 审查、谴责、传感器", [
            new("censor", "-or（审查员）→ 审查、审查官", "or"),
            new("censure", "-ure（严厉指责）→ 谴责、责难", "ure"),
            new("sensor", "sense（感知）+ -or → 传感器", "s")
        ]),
        new("comprehensive（全面）与 comprehensible（可理解）", [
            new("comprehensive", "-ive（全包进来）→ 全面的、综合的", "ive"),
            new("comprehensible", "-ible（能够被理解）→ 可理解的、易懂的", "ible")
        ]),
        new("cred（相信）三兄弟 · 可信、可赞、轻信", [
            new("credible", "-ible（能够相信）→ 可信的、可靠的", "ible"),
            new("creditable", "credit（赞誉）+ -able → 值得称赞的", "itable"),
            new("credulous", "-ulous（太容易相信）→ 轻信的", "ulous")
        ]),
        new("cease（停止）与 ease（舒适）", [
            new("deceased", "de- + cease（生命停止）→ 已故的、亡故的", "ce"),
            new("diseased", "dis-（不）+ ease（舒适）→ 患病的、病态的", "se")
        ]),
        new("ee 相连（嘴严）与 e-t-e 隔开（分离）", [
            new("discreet", "双 ee 紧紧挨着，守口如瓶 → 谨慎的、审慎的", "ee"),
            new("discrete", "两个 e 被 t 隔开 → 离散的、分离的、不连续的", "ete")
        ]),
        new("a（双并列）与 e（举剑决斗）", [
            new("dual", "du（二）+ -al → 双重的、两部分的", "a"),
            new("duel", "e 联想剑刃交锋 → 决斗、激烈竞争", "e")
        ]),
        new("marit（婚姻）与 mart（战神）", [
            new("marital", "marit 联想 marry（结婚）→ 婚姻的、夫妻的", "it"),
            new("martial", "mart 来自战神 Mars → 军事的、武术的（martial arts）", "ti")
        ]),
        new("con- + tend / tent / text / test · 抓后半词根", [
            new("contend", "con- + tend（伸手争夺）→ 竞争、主张、争辩", "nd"),
            new("content", "con- + tent（装在里面）→ 内容；满足的", "nt"),
            new("context", "con- + text（织在一起的文本）→ 上下文、语境、背景", "xt"),
            new("contest", "con- + test（一起检验较量）→ 比赛、争夺、质疑", "st")
        ]),
        new("共同词根 spect（看）· 记前缀方向一目了然", [
            new("expect", "ex-（向外张望）+ spect → 期待、预料", "ex"),
            new("inspect", "in-（向里细看）+ spect → 检查、视察", "in"),
            new("respect", "re-（再三回头看）+ spect → 尊重、方面", "re"),
            new("suspect", "sus-（从下暗中看）+ spect → 怀疑、嫌疑人", "su"),
            new("aspect", "a-（朝向一面看）+ spect → 方面、外观", "a"),
            new("prospect", "pro-（向前远看）+ spect → 前景、展望", "pro")
        ]),
        new("共同词根 pos（放置）· 记前缀方向一目了然", [
            new("compose", "com-（放到一起）+ pose → 组成、创作、使平静", "com"),
            new("expose", "ex-（放到外面）+ pose → 暴露、揭露、接触", "ex"),
            new("impose", "im-（强压在上面）+ pose → 强加、征税", "im"),
            new("oppose", "op-（放到对面）+ pose → 反对、对抗", "op"),
            new("propose", "pro-（放到前面）+ pose → 提议、求婚", "pro"),
            new("dispose", "dis-（分开放掉）+ pose → 处理、安排", "dis"),
            new("suppose", "sup-（放在下面托底）+ pose → 假设、料想", "sup")
        ]),
        new("共同词根 tain（拿住、保持）· 记前缀方向一目了然", [
            new("contain", "con-（全部装住）+ tain → 包含、容纳、克制", "con"),
            new("detain", "de-（扣留下来）+ tain → 拘留、耽搁", "de"),
            new("maintain", "main-（用手托住）+ tain → 维持、维修、主张", "main"),
            new("obtain", "ob-（拿到手里）+ tain → 获得、得到", "ob"),
            new("retain", "re-（留下来不放）+ tain → 保留、保持、记住", "re"),
            new("sustain", "sus-（从下面撑住）+ tain → 支撑、维持、经受", "sus")
        ]),
        new("共同词根 ceive（拿、抓）· 记前缀一眼分清", [
            new("conceive", "con-（脑中抓到想法）→ 构想、设想、怀孕", "con"),
            new("deceive", "de-（往下拐骗）→ 欺骗、蒙蔽", "de"),
            new("perceive", "per-（彻底看穿抓住）→ 察觉、感知、理解", "per"),
            new("receive", "re-（收回到手里）→ 收到、接待", "re")
        ]),
        new("共同词根 mit（送、放）· 记前缀方向一目了然", [
            new("admit", "ad-（放进来）→ 承认、准许进入", "ad"),
            new("commit", "com-（全心交付）→ 承诺、投入、犯（错）", "com"),
            new("emit", "e-（送出去）→ 排放、发出（光/热）", "e"),
            new("omit", "o-（放掉省去）→ 省略、遗漏", "o"),
            new("permit", "per-（一路放行）→ 允许、许可证", "per"),
            new("submit", "sub-（放低交上）→ 提交、顺从", "sub"),
            new("transmit", "trans-（跨过去送）→ 传输、传播", "trans")
        ]),
        new("共同词根 tract（拉）· 记前缀方向一目了然", [
            new("attract", "at-（拉过来）→ 吸引", "at"),
            new("contract", "con-（拉到一起）→ 收缩；双方拉手签合同", "con"),
            new("distract", "dis-（把注意力拉散）→ 使分心", "dis"),
            new("extract", "ex-（拉出来）→ 提取、摘录", "ex"),
            new("subtract", "sub-（往下拉走一部分）→ 减去、扣除", "sub")
        ]),
        new("共同词根 press（压）· 记前缀方向一目了然", [
            new("compress", "com-（往一起压）→ 压缩", "com"),
            new("depress", "de-（往下压）→ 使沮丧、使萧条", "de"),
            new("express", "ex-（从心里压出来）→ 表达；特快", "ex"),
            new("impress", "im-（压进心里）→ 给…留下深刻印象", "im"),
            new("oppress", "op-（迎面重压）→ 压迫、压制", "op"),
            new("suppress", "sup-（压在下面不让冒头）→ 镇压、抑制", "sup")
        ]),
        new("共同词根 duce（引导）· 记前缀方向一目了然", [
            new("deduce", "de-（向下推出结论）→ 演绎、推断", "de"),
            new("induce", "in-（往里引导）→ 诱导、引起", "in"),
            new("introduce", "intro-（带进来）→ 介绍、引入", "intro"),
            new("produce", "pro-（往前引出成果）→ 生产、产生", "pro"),
            new("reduce", "re-（往回拉少）→ 减少、降低", "re"),
            new("seduce", "se-（拉偏走歪）→ 诱惑、勾引", "se")
        ]),
        new("共同词根 ject（投掷）· 记前缀方向一目了然", [
            new("reject", "re-（扔回去）→ 拒绝、驳回", "re"),
            new("inject", "in-（射进去）→ 注射、注入", "in"),
            new("object", "ob-（迎面顶回去）→ 反对；摆在眼前的物体", "ob"),
            new("project", "pro-（往前投出去）→ 投射、计划项目", "pro"),
            new("subject", "sub-（扔在下面管束）→ 主题、学科；使服从", "sub"),
            new("eject", "e-（弹出去）→ 弹出、驱逐", "e")
        ]),
        new("共同词根 vert（转）· 记前缀方向一目了然", [
            new("convert", "con-（彻底转变）→ 转换、改变信仰", "con"),
            new("divert", "di-（转开岔路）→ 转移、使转向、娱乐", "di"),
            new("invert", "in-（翻转过来）→ 倒置、使颠倒", "in"),
            new("revert", "re-（转回原样）→ 恢复、重提", "re"),
            new("avert", "a-（转向避开）→ 避免、转移（目光）", "a")
        ]),
        new("共同词根 sume（拿、取）· 记前缀一目了然", [
            new("consume", "con-（全部拿光）→ 消耗、消费", "con"),
            new("assume", "as-（先拿来当真）→ 假设、承担", "as"),
            new("presume", "pre-（提前拿定）→ 假定、推定", "pre"),
            new("resume", "re-（重新拿起来）→ 重新开始、恢复；简历", "re")
        ]),
        new("共同词根 scribe（写）· 记前缀一目了然", [
            new("describe", "de-（写下来）→ 描写、形容", "de"),
            new("inscribe", "in-（刻写进去）→ 铭刻、题写", "in"),
            new("prescribe", "pre-（提前写好）→ 开处方、规定", "pre"),
            new("subscribe", "sub-（在下面签名）→ 订阅、赞同", "sub"),
            new("ascribe", "a-（写到某人名下）→ 归因于", "a")
        ]),
        new("共同词根 serve（守、留）· 记前缀一目了然", [
            new("preserve", "pre-（提前守好）→ 保存、保护（免遭破坏）", "pre"),
            new("reserve", "re-（留着备用）→ 预订、保留、储备", "re"),
            new("deserve", "de-（凭付出应得）→ 值得、应受", "de"),
            new("observe", "ob-（盯着守望）→ 观察、遵守、庆祝", "ob"),
            new("conserve", "con-（共同守住不浪费）→ 节约、保护（资源）", "con")
        ]),
        new("都以 sava 开头：袭击的残暴程度与非洲稀树草原", [
            new("savagery", "把 savage（野蛮的）圈出来。the savagery of the attack 指袭击的残暴程度。", "gery"),
            new("savannah", "看到双写 nn，想起草原上并排的两棵树。the African savannah 指非洲稀树草原，也拼作 savanna。", "nnah")
        ]),
        new("都是 -dote 结尾：一个用来讲，一个用来解毒", [
            new("anecdote", "中间是 ec。tell an anecdote 是讲一件亲历或听来的趣事。", "ec"),
            new("antidote", "开头是 anti-（对抗）。an antidote to the poison 是针对这种毒物的解毒剂。", "ti")
        ]),
        new("都以 -titude 结尾：海拔、态度与天赋", [
            new("altitude", "al 后面接 t。at high altitude 说的是在高海拔地区。", "al"),
            new("attitude", "开头有两个 t。an attitude towards work 指对工作的态度。", "att"),
            new("aptitude", "开头能读出 apt（有天资的）。an aptitude for languages 指学语言的天赋。", "apt")
        ]),
        new("amnes- 后面是 ia 还是 ty？记忆与赦免", [
            new("amnesia", "以 ia 收尾。suffer from amnesia 指患上失忆症。", "ia"),
            new("amnesty", "以 ty 收尾。grant an amnesty 指宣布大赦。", "ty")
        ]),
        new("amiable 形容人友善，amicable 常形容双方相处融洽", [
            new("amiable", "ami 后面直接接 able。an amiable host 是待人和善的主人。", "iable"),
            new("amicable", "ami 后面多一个 c。an amicable settlement 是双方友好达成的和解。", "icable")
        ]),
        new("ambi- 后面看 gu 还是 ti：含义模糊与志向远大", [
            new("ambiguous", "an ambiguous answer 有几种可能的解释。记 ambiguity（歧义）里的 gu。", "gu"),
            new("ambitious", "an ambitious plan 是雄心勃勃的计划。记 ambition（抱负）里的 ti。", "ti")
        ]),
        new("长词先认词干：姓名、自主权和一致意见", [
            new("anonymous", "记在一起的是 anonymity（匿名）和 anonymous。an anonymous donor 是没有透露姓名的捐赠者。", "anon"),
            new("autonomous", "开头的 auto- 表示自己。an autonomous region 是自治区。", "auto"),
            new("unanimous", "留意开头的 unan。a unanimous verdict 是全体陪审员一致作出的裁决。", "unan")
        ]),
        new("coll- 后换一个元音：相撞与串通", [
            new("collision", "记动词 collide（碰撞）里的 i。a head-on collision 是迎头相撞。", "lli"),
            new("collusion", "记动词 collude（串通）里的 u。in collusion with 指与人合谋。", "llu")
        ]),
        new("contag- 可以传播，contig- 在空间上相接", [
            new("contagious", "和 contagion（传染）一样用 a。a contagious disease 是传染病。", "tag"),
            new("contiguous", "这里用 i。two contiguous plots 是边界挨在一起的两块地。", "tig")
        ]),
        new("casu- 和 caus- 字母换位：伤亡人数与因果关系", [
            new("casualty", "先 s 后 u。report casualties 指报告伤亡人数；a casualty 可指一名伤亡者。", "su"),
            new("causality", "先 u 后 s，保留 cause（原因）的 caus。establish causality 指确定因果关系。", "us")
        ]),
        new("看 u 在 s 的哪一边：随意的穿着与因果联系", [
            new("casual", "u 在 s 后面。casual clothes 是日常穿的便装。", "su"),
            new("causal", "u 在 s 前面，和 cause 的顺序一样。a causal link 是因果联系。", "us")
        ]),
        new("末尾的 -ent 表示自信，-ant 在这里指知心人", [
            new("confident", "feel confident about the exam 指对考试有信心，留意 dent 里的 e。", "dent"),
            new("confidant", "a trusted confidant 是可以倾诉心事的人，留意 dant 里的 a。", "dant")
        ]),
        new("indi- 开头的三个词：看清后半截再判断词义", [
            new("indignant", "留意 gn 连在一起。indignant at the accusation 指对指控感到气愤。", "gnant"),
            new("indigent", "结尾是 gent。indigent families 是需要生活救助的贫困家庭。", "gent"),
            new("indigenous", "结尾是 genous。plants indigenous to the island 指原产于这座岛的植物。", "genous")
        ]),
        new("prem- 和 prom-：推理从前提出发，许诺要兑现", [
            new("premise", "premise 里的 e 对应前提。on the premise that 表示以……为前提。", "prem"),
            new("promise", "promise 里是 o。keep a promise 是信守诺言。", "prom")
        ]),
        new("同以 -pture 收尾：雕塑用手塑，经文用笔写", [
            new("sculpture", "能圈出 sculpt（雕刻）。a bronze sculpture 是一件青铜雕塑。", "scul"),
            new("scripture", "能圈出 script（文字）。a passage of scripture 是一段经文。", "scri")
        ]),
        new("只换首字母：严谨的检验与剧烈的运动", [
            new("rigorous", "r 开头，联想 rigor（严谨）。rigorous testing 指严格的测试。", "r"),
            new("vigorous", "v 开头，联想 vigor（活力）。vigorous exercise 指剧烈运动。", "v")
        ]),
        new("tortu- 后面多一个 r，意思从曲折变成折磨人", [
            new("tortuous", "tortu 后直接接 ous。a tortuous path 是弯弯绕绕的小路。", "tuous"),
            new("torturous", "能圈出 tortur，联想 torture（折磨）。a torturous wait 是让人备受煎熬的等待。", "turous")
        ]),
        new("popul- 后面看词尾：形容人口稠密，还是指当地民众", [
            new("populous", "以形容词尾 -ous 收尾。a populous city 是人口众多的城市。", "ous"),
            new("populace", "以 -ace 收尾。the local populace 指当地民众。", "ace")
        ]),
        new("同有 -quisite：开头 ex- 与 re- 分别对应精美和必需", [
            new("exquisite", "先认出开头的 ex。an exquisite carving 是一件精美的雕刻品。", "ex"),
            new("requisite", "requisite 和 require（需要）都以 re 开头。the requisite skills 是所需的技能。", "re")
        ]),
        new("census 数人口，consensus 看意见能否一致", [
            new("census", "较短的 census 只有两个音节。conduct a census 是开展人口普查。", "cen"),
            new("consensus", "较长的 consensus 以 con 开头。reach a consensus 是达成共识。", "con")
        ]),
        new("都是 -demic：疾病在一段时期流行，或在一地长期存在", [
            new("epidemic", "开头是 epi。a flu epidemic 指一次流感的流行。", "epi"),
            new("endemic", "开头是 en。endemic to the region 指某病在当地长期存在，也可形容某物种为当地特有。", "en")
        ]),
        new("相似的 -pir- 拼写：经验证据与帝国统治", [
            new("empirical", "empirical evidence 指来自观察或实验的证据。留意中间的 ric。", "ric"),
            new("imperial", "联想 empire（帝国）。imperial rule 指帝国统治，结尾是 rial。", "rial")
        ]),
        new("per- 开头、-ual 收尾：永久与感知", [
            new("perpetual", "中间的 p 对应 perpetuity（永久）。perpetual motion 指永动。", "pet"),
            new("perceptual", "中间能认出 percept，联想 perception（感知）。perceptual skills 指感知能力。", "cept")
        ]),
        new("s 后面多一个 t：模拟过程与刺激变化", [
            new("simulate", "sim 开头，联想 simulator（模拟器）。simulate a flight 是模拟飞行。", "sim"),
            new("stimulate", "stim 开头，联想 stimulus（刺激）。stimulate growth 是促进增长。", "stim")
        ]),
        new("costume 与 consume · 中间是 st 还是 ns", [
            new("costume", "cos（联想 cosplay 穿戏服）+ tume → 服装、戏装｜中间 st，cosplay 要穿 costume", "st"),
            new("consume", "con-（全部）+ sume（拿取）→ 消耗、消费、吃喝光｜中间 ns，全都拿走用掉", "ns")
        ]),
        new("accept / except / expect · 只看开头两三个字母", [
            new("accept", "ac-（朝向）+ cept（拿）→ 接受、认可｜ac 伸手接过来", "ac"),
            new("except", "ex-（出去）+ cept（拿）→ 除……之外｜ex 把它拿出去排除", "exc"),
            new("expect", "ex-（向外）+ spect（看）→ 期待、预料｜p 联想 peek 向外张望等着", "exp")
        ]),
        new("advice 与 advise · c 是名词，s 是动词", [
            new("advice", "-ce 名词 → 建议、忠告（不可数：a piece of advice）｜c 联想 counsel 一条建议", "ce"),
            new("advise", "-se 动词 → 建议、劝告（advise sb. to do）｜s 联想 say 开口去劝", "se")
        ]),
        new("breath / breathe / breadth · 多 e 是动词，多 d 是宽度", [
            new("breath", "名词 → 呼吸、气息（读 /breθ/）｜没有 e，只是一口气", "th"),
            new("breathe", "动词 → 呼吸（读 /briːð/）｜多一个 e 让嘴动起来", "the"),
            new("breadth", "broad（宽）的名词 → 宽度、广度｜中间 d 来自 broad", "dth")
        ]),
        new("cloth / clothe / clothes · 布、穿衣与衣服", [
            new("cloth", "不可数名词 → 布、布料｜最短，只是一块布", "th"),
            new("clothe", "动词 → 给……穿衣（读 /kləʊð/）｜多 e 变动作", "the"),
            new("clothes", "复数名词 → 衣服（没有单数）｜结尾 es，一堆衣服", "thes")
        ]),
        new("dose 与 doze · s 是剂量，z 是打盹", [
            new("dose", "名词 → 一剂、剂量｜s 联想 syrup 糖浆，一次喝一剂", "s"),
            new("doze", "动词 → 打盹、打瞌睡｜z 就像漫画里的 zzz", "z")
        ]),
        new("farther 与 further · 距离与程度", [
            new("farther", "含 far（远）→ 更远的（实际距离）｜看得见 far 就是路程", "farther"),
            new("further", "含 fur → 更进一步的、更多的（程度/抽象）；还可作动词「促进」｜further study 进一步研究", "fur")
        ]),
        new("cooperate 与 corporate · 合作 vs 公司", [
            new("cooperate", "co-（共同）+ operate（操作）→ 合作、协作｜两个 o 中间断开：co + operate", "coop"),
            new("corporate", "corpor（身体、团体）→ 公司的、法人的、团体的｜rpor 联想 corporation 公司", "corp"),
            new("corporation", "corpor（团体）+ -ation → 公司、法人团体｜和 cooperation（合作）只差 rp 与 op", "rp"),
            new("cooperation", "co-（共同）+ operation → 合作｜co-op 合作社", "op")
        ]),
        new("command / commend / comment · 命令、称赞与评论", [
            new("command", "com- + mand（命令）→ 命令、指挥；掌握｜a 联想 army 军令", "and"),
            new("commend", "com- + mend（托付）→ 称赞、推荐、托付｜e 联想 excellent 夸你优秀", "end"),
            new("comment", "com- + ment（心思）→ 评论、意见｜ment 联想 mind，说出想法", "ent")
        ]),
        new("envelop 与 envelope · 动词包住 vs 名词信封", [
            new("envelop", "动词 → 包住、笼罩（重音在 vel）｜没 e，动作还在进行", "p"),
            new("envelope", "名词 → 信封（重音在 en）｜结尾 e 像封好的信封口", "pe")
        ]),
        new("flash / flush / flesh · a 闪，u 红，e 肉", [
            new("flash", "闪光、闪现｜a 联想 a light 一道光", "a"),
            new("flush", "脸红、冲洗（马桶）｜u 联想 up，血往上涌", "u"),
            new("flesh", "肉、果肉｜e 联想 eat 吃的肉", "e")
        ]),
        new("hostel / hostile / hotel · 旅舍、敌意与酒店", [
            new("hostel", "青年旅舍、招待所｜比 hotel 多 s：简易版 hotel", "st"),
            new("hostile", "host（敌人词源 hostis）+ -ile → 敌对的、怀有敌意的｜-ile 形容词尾", "ile"),
            new("hotel", "旅馆、酒店｜最短的一个", "ot")
        ]),
        new("human 与 humane · 多 e 多一份仁慈", [
            new("human", "人的、人类｜human being 人类", "an"),
            new("humane", "多一个 e（联想 empathy 同理心）→ 仁慈的、人道的", "ane")
        ]),
        new("idle / idol / ideal · 闲着、偶像与理想", [
            new("idle", "闲置的、懒散的｜le 联想 lazy 懒洋洋", "le"),
            new("idol", "偶像、崇拜对象｜ol 像 o 形舞台上的偶像", "ol"),
            new("ideal", "idea（想法）+ l → 理想的、完美的｜里面藏着 idea", "ea")
        ]),
        new("lightning 与 lightening · 闪电没有 e", [
            new("lightning", "闪电｜一闪而过，来不及写 e", "tni"),
            new("lightening", "lighten（变亮/减轻）+ -ing → 变亮、减轻｜保留了 lighten 的 e", "teni")
        ]),
        new("loyal 与 royal · 忠诚与皇家", [
            new("loyal", "忠诚的、忠实的｜l 联想 love，因爱而忠诚", "l"),
            new("royal", "皇家的、王室的｜r 联想 ruler 统治者", "r")
        ]),
        new("pray 与 prey · a 祈祷，e 猎物", [
            new("pray", "祈祷、祷告｜a 联想 amen 阿门", "a"),
            new("prey", "猎物、捕食｜e 联想 eat 被吃掉", "e")
        ]),
        new("quality 与 quantity · 质量 vs 数量", [
            new("quality", "qual（性质）→ 质量、品质、特性｜l 联想 level 水平高低", "l"),
            new("quantity", "quant（多少）→ 数量、量｜n 联想 number 数目", "nt")
        ]),
        new("recent / resent / descent · c 是最近，s 是怨恨", [
            new("recent", "最近的、近来的｜c 联想 current 当前", "c"),
            new("resent", "re-（反）+ sent（感觉）→ 怨恨、不满｜s 联想 sentiment 情绪", "s")
        ]),
        new("sweat 与 sweet · 汗是 ea，甜是 ee", [
            new("sweat", "汗、出汗（读 /swet/）｜ea 联想 heat 热出汗", "ea"),
            new("sweet", "甜的、可爱的｜ee 两颗糖", "ee")
        ]),
        new("version 与 vision · 版本 vs 视力", [
            new("version", "vers（转）→ 版本、译本、说法｜er 联想 revise 改写出的版本", "er"),
            new("vision", "vis（看）→ 视力、视野、远见｜vis 联想 visible 看得见", "i")
        ]),
        new("evolve / involve / revolve · volve（卷、转）配前缀", [
            new("evolve", "e-（向外）+ volve → 逐渐展开 → 进化、演变", "e"),
            new("involve", "in-（向内）+ volve → 卷进来 → 涉及、牵涉", "in"),
            new("revolve", "re-（回）+ volve → 一圈圈转回 → 旋转、围绕", "re")
        ]),
        new("spire（呼吸）家族 · 灵感、抱负与汗水", [
            new("inspiration", "in-（吸进）+ spir → 吸入灵气 → 灵感、鼓舞", "in"),
            new("aspiration", "a-（朝向）+ spir → 向着目标喘气 → 抱负、渴望", "as"),
            new("perspiration", "per-（透过）+ spir → 透过皮肤呼气 → 汗、出汗", "per")
        ]),
        new("ceed / cede（走）· 超过、成功与让步", [
            new("exceed", "ex-（出）+ ceed → 走出界限 → 超过、超出", "ex"),
            new("succeed", "suc-（在下面）+ ceed → 接着走下去 → 成功；接替", "suc"),
            new("concede", "con- + cede（让）→ 让步、承认", "con")
        ]),
        new("assent / ascent / accent · 同意、上升与口音", [
            new("assent", "as- + sent（感觉）→ 感觉一致 → 同意、赞成", "ss"),
            new("ascent", "a- + scend（爬）→ 上升、攀登（descent 的反义）｜sc 来自 ascend", "sc"),
            new("accent", "ac- + cent（唱）→ 口音、重音｜cc 联想 country 不同地区口音", "cc")
        ]),
        new("bald 与 bold · 秃头 vs 大胆", [
            new("bald", "秃头的、光秃的｜a 联想 hair all gone", "a"),
            new("bold", "大胆的；粗体的｜o 像张大嘴喊，胆子大", "o")
        ]),
        new("beside 与 besides · 多 s 就是「另外」", [
            new("beside", "在……旁边｜sit beside me 坐我旁边", "de"),
            new("besides", "除……之外（还有）、而且｜多一个 s 多加一项", "des")
        ]),
        new("coarse 与 course · 粗糙 vs 课程", [
            new("coarse", "粗糙的、粗俗的｜oa 联想 oak 橡树皮粗糙", "oa"),
            new("course", "课程、过程、路线｜ou 联想 route 路线", "ou")
        ]),
        new("college / collage / colleague · 学院、拼贴画与同事", [
            new("college", "学院、大学｜ege 读 /ɪdʒ/", "ege"),
            new("collage", "拼贴画（法语借词）｜age 读 /ɑːʒ/，像 art 拼贴", "age"),
            new("colleague", "col-（共同）+ league（联盟）→ 同事｜藏着 league", "eague")
        ]),
        new("allude 与 elude · 暗指 vs 躲避", [
            new("allude", "al-（朝向）+ lude（玩）→ 拐弯提到 → 暗指、影射（allude to）", "al"),
            new("elude", "e-（出）+ lude → 玩着溜走 → 躲避、使困惑", "e")
        ]),
        new("expensive / extensive / expansive · pen 花钱，ten 范围，pan 展开", [
            new("expensive", "昂贵的｜pen 联想 spend 花钱", "pen"),
            new("extensive", "广泛的、大量的｜ten 联想 extend 延伸", "ten"),
            new("expansive", "广阔的、开朗的｜pan 联想 expand 扩张", "pan")
        ]),
        new("fiction 与 friction · 多一个 r 就摩擦", [
            new("fiction", "fict（编造）→ 小说、虚构｜science fiction 科幻", "fic"),
            new("friction", "fric（摩擦）→ 摩擦、冲突｜r 联想 rub 摩擦", "fric")
        ]),
        new("heroin 与 heroine · 多 e 是女英雄", [
            new("heroin", "海洛因（毒品）｜远离它", "in"),
            new("heroine", "女英雄、女主角｜e 联想 she", "ine")
        ]),
        new("incredible 与 incredulous · 难以置信的事 vs 不肯相信的人", [
            new("incredible", "形容事物 → 难以置信的、惊人的｜-ible 能被……", "ible"),
            new("incredulous", "形容人 → 不相信的、怀疑的｜-ulous 形容人的神情", "ulous")
        ]),
        new("inflict / afflict / conflict · flict（打击）配前缀", [
            new("inflict", "in-（加到上面）+ flict → 施加（打击/痛苦）inflict A on B", "in"),
            new("afflict", "af-（朝向）+ flict → 折磨、使痛苦（be afflicted with）", "af"),
            new("conflict", "con-（相互）+ flict → 相互打 → 冲突、矛盾", "con")
        ]),
        new("morning 与 mourning · 多 u 是哀悼", [
            new("morning", "早晨、上午", "or"),
            new("mourning", "mourn（哀悼）+ -ing → 哀悼、服丧｜u 联想 unhappy", "our")
        ]),
        new("naval 与 navel · a 海军，e 肚脐", [
            new("naval", "nav（船）→ 海军的｜a 联想 army 军队", "al"),
            new("navel", "肚脐｜e 联想 egg 圆圆的", "el")
        ]),
        new("plain 与 plane · ai 平原，ne 飞机", [
            new("plain", "平原；朴素的、明白的｜ai 联想 rain 落在平原", "ain"),
            new("plane", "飞机；平面｜ne 联想 airplane 的结尾", "ane")
        ]),
        new("than 与 then · a 比较，e 时间", [
            new("than", "比（用于比较级）｜a 联想 compare", "a"),
            new("then", "然后、那时｜e 联想 time 的 e", "e")
        ]),
        new("through / thorough / though / thought / tough · 一字母之差", [
            new("through", "thr + ough → 穿过、通过｜r 紧跟 th", "thr"),
            new("thorough", "tho + rough → 彻底的、全面的｜多一个 o，彻彻底底", "thor"),
            new("though", "虽然、尽管｜最基础形", "tho"),
            new("thought", "think 的过去式；想法｜结尾多 t", "ght"),
            new("tough", "艰难的、坚韧的｜没有 h，强硬不拐弯", "to")
        ]),
        new("vain 与 vein · ai 徒劳，ei 静脉", [
            new("vain", "徒劳的、自负的（in vain）｜ai 联想 air 一场空", "ai"),
            new("vein", "静脉、纹理｜ei 联想 eight 条蓝色血管", "ei")
        ]),
        new("waist 与 waste · 腰 vs 浪费", [
            new("waist", "腰、腰部｜i 像站直的腰", "ai"),
            new("waste", "浪费、废物｜e 联想 empty 空耗", "ste")
        ]),
        new("bear 与 bare · 熊/忍受 vs 赤裸", [
            new("bear", "熊；忍受、承担｜ea 联想 eat 熊爱吃", "ea"),
            new("bare", "赤裸的、光秃的｜re 联想 reveal 露出来", "re")
        ]),
        new("conservation 与 conversation · 保护 vs 对话", [
            new("conservation", "conserve（保存）→ 保护、保存｜serv 联想 save", "serv"),
            new("conversation", "converse（交谈）→ 对话、交谈｜vers 联想 verbal 说话", "vers")
        ]),
        new("emergence 与 emergency · e 出现，y 紧急", [
            new("emergence", "emerge（出现）+ -ence → 出现、兴起", "ce"),
            new("emergency", "emerge + -ency → 突然冒出的事 → 紧急情况｜y 联想 yell 大叫救命", "cy")
        ]),
        new("forth 与 fourth · 向前 vs 第四", [
            new("forth", "向前、往外（back and forth 来回）｜联想 forward", "for"),
            new("fourth", "four（四）+ th → 第四；四分之一", "four")
        ]),
        new("physics / physical / physician / physicist · 物理还是医生", [
            new("physics", "-ics 学科 → 物理学", "ics"),
            new("physical", "-al 形容词 → 身体的；物理的", "al"),
            new("physician", "-ian 人 → （内科）医生｜联想 physic 旧义「药」", "ian"),
            new("physicist", "-ist 学者 → 物理学家", "ist")
        ]),
        new("receipt 与 recipe · 收据 vs 食谱", [
            new("receipt", "receive（收到）→ 收据、收到｜p 不发音", "eipt"),
            new("recipe", "食谱、秘诀｜读 /ˈresəpi/，e 结尾", "ipe")
        ]),
        new("strip 与 stripe · 多 e 是条纹", [
            new("strip", "剥去、脱去；狭长的一条", "p"),
            new("stripe", "条纹、斑纹｜e 像一道纹", "pe")
        ]),
        new("suit 与 suite · 多 e 是套房", [
            new("suit", "西装、诉讼；适合", "t"),
            new("suite", "套房、一套（读 /swiːt/）｜多 e 读音变成 sweet", "te")
        ]),
        new("tired 与 tried · ir 累，ri 试", [
            new("tired", "疲倦的｜i 在前：I am tired", "ir"),
            new("tried", "try 的过去式 → 试过、尝试", "ri")
        ]),
        new("commerce 与 commence · 商业 vs 开始", [
            new("commerce", "merc（买卖）→ 商业、贸易｜r 联想 retail 零售", "rce"),
            new("commence", "开始、着手（正式）｜n 联想 new 新开始", "nce")
        ]),
        new("marry 与 merry · a 结婚，e 快乐", [
            new("marry", "结婚、嫁娶｜a 联想 altar 婚礼圣坛", "a"),
            new("merry", "愉快的（Merry Christmas）｜e 联想 enjoy", "e")
        ]),
        new("widow 与 window · 寡妇 vs 窗户", [
            new("widow", "寡妇｜少一个 n，少了另一半", "wid"),
            new("window", "窗户｜n 像窗框", "win")
        ]),
        new("career 与 carrier · 职业 vs 搬运者", [
            new("career", "职业、生涯｜ee 联想 employee", "eer"),
            new("carrier", "carry（搬运）+ -er → 承运人、载体、航母", "rrier")
        ]),
        new("crash / crush / clash · 撞毁、压碎与冲突", [
            new("crash", "坠毁、撞车、崩溃｜a 联想 accident", "ra"),
            new("crush", "压碎、碾碎；迷恋｜u 联想 under 压在下面", "ru"),
            new("clash", "冲突、（颜色）不协调｜l 联想 loud 当啷撞击声", "la")
        ]),
        new("explore / exploit / explode · 探索、开发与爆炸", [
            new("explore", "探索、探究｜re 联想 research", "ore"),
            new("exploit", "开发、利用；剥削｜oit 联想 profit 获利", "oit"),
            new("explode", "爆炸｜de 联想 destroy", "ode")
        ]),
        new("nature 与 mature · n 自然，m 成熟", [
            new("nature", "自然、本性", "n"),
            new("mature", "成熟的｜m 联想 man 长大成人", "m")
        ]),
        new("sauce 与 source · 酱汁 vs 来源", [
            new("sauce", "调味汁、酱｜au 联想 sauté（炒）做菜加的酱", "au"),
            new("source", "来源、源头｜our 联想 our origin", "our")
        ]),
        new("instance 与 instant · 例子 vs 瞬间", [
            new("instance", "例子、实例（for instance）｜-ance 名词尾", "nce"),
            new("instant", "立即的；瞬间｜instant noodles 速食面", "nt")
        ]),
        new("intelligent / intellectual / intelligible · 聪明、知识分子与能听懂", [
            new("intelligent", "聪明的、智能的｜-ent 形容人", "gent"),
            new("intellectual", "智力的；知识分子｜ctual 联想 actual 学问", "ctual"),
            new("intelligible", "-ible（能被……）→ 可理解的、清楚的", "gible")
        ]),
        new("dominate 与 nominate · 支配 vs 提名", [
            new("dominate", "domin（主人）→ 支配、统治、占优势", "d"),
            new("nominate", "nomin（名字）→ 提名、任命", "n")
        ]),
        new("thrive 与 strive · 繁荣 vs 奋斗", [
            new("thrive", "茁壮成长、繁荣｜th 联想 thick 茂密", "th"),
            new("strive", "努力、奋斗（strive for）｜st 联想 struggle", "st")
        ]),
        new("route 与 root · 路线 vs 根", [
            new("route", "路线、路径｜ou 联想 out 出去的路", "out"),
            new("root", "根、根源｜oo 两个根须", "oo")
        ]),
        new("spit / split / spilt · 吐、劈开与洒出", [
            new("spit", "吐（口水）", "spi"),
            new("split", "劈开、分裂｜l 在 p 后", "pli"),
            new("spilt", "spill（洒）的过去式 → 洒出", "ilt")
        ]),
        new("eliminate 与 illuminate · 清除 vs 照亮", [
            new("eliminate", "e-（出）+ limin（门槛）→ 赶出门 → 消除、淘汰", "elim"),
            new("illuminate", "il-（向上）+ lumin（光）→ 照亮、阐明", "illum")
        ]),
        new("deliberate 与 liberate · 故意的 vs 解放", [
            new("deliberate", "de- + liber（称量）→ 仔细掂量 → 故意的、深思熟虑的", "de"),
            new("liberate", "liber（自由）→ 解放、释放", "lib")
        ]),
        new("complain 与 complaint · 动词 vs 名词", [
            new("complain", "动词 → 抱怨、投诉（complain about）", "n"),
            new("complaint", "名词 → 抱怨、投诉｜多 t 变名词", "nt")
        ]),
        new("stake 与 steak · 赌注/木桩 vs 牛排", [
            new("stake", "赌注、利害关系；木桩｜at stake 处于危险中", "ake"),
            new("steak", "牛排（读 /steɪk/）｜ea 联想 eat", "eak")
        ]),
        new("quiet 与 quilt · 安静 vs 被子", [
            new("quilt", "被子、棉被｜l 联想 lie 躺下盖", "l"),
            new("quiet", "安静的｜e 联想 ease", "e")
        ]),
        new("spare 与 spear · 词尾 are 还是 ear", [
            new("spare", "sp + are → 备用的、多余的；抽出（时间）、饶恕｜spare tire 备胎", "are"),
            new("spear", "sp + ear → 矛、长枪；用矛刺｜ear 耳朵：矛尖竖起像尖耳朵", "ear")
        ]),
        new("bread 与 beard · r 在前还是在后", [
            new("bread", "b + read（读）→ 边读书边啃面包 → 面包"),
            new("beard", "b + ear（耳朵）+ d → 从耳根一直长到下巴 → 胡须")
        ]),
        new("heart / hearth / earth · 多一个 h 还是少一个 h", [
            new("heart", "h + ear + t → 心、心脏；中心｜贴着耳朵听心跳"),
            new("hearth", "heart + h → 壁炉、炉床｜家（home）的中心，末尾多个 h"),
            new("earth", "ear + th → 地球、泥土｜开头没有 h")
        ]),
        new("calm / clam / claim · l 的位置和一个 i", [
            new("calm", "c + al + m（l 不发音）→ 平静的；使镇静"),
            new("clam", "cl + am → 蛤蜊；clam up 闭口不言｜像贝壳紧紧闭上"),
            new("claim", "cl + aim（目标）→ 声称、要求、索赔｜为了目标开口要")
        ]),
        new("carve 与 crave · ar 还是 ra", [
            new("carve", "car（车）+ ve → 在车身上雕花 → 雕刻、切（肉）"),
            new("crave", "cr（cry 哭着）+ ave → 哭着要 → 渴望、恳求")
        ]),
        new("united 与 untied · 字母 i 的位置", [
            new("united", "unite（联合）+ d → 联合的、统一的｜un-i-ted"),
            new("untied", "un-（解开）+ tied（系上）→ 解开的、松开的")
        ]),
        new("silver 与 sliver · il 还是 li", [
            new("silver", "si + lver → 银、银色的"),
            new("sliver", "sl + iver → 薄片、碎片｜sl 联想 slice 切片")
        ]),
        new("steal / steel / stale · ea、ee 还是 a…e", [
            new("steal", "st + eal → 偷窃｜ea 联想 eat：偷吃", "eal"),
            new("steel", "st + eel → 钢、钢铁｜双 ee 像两根钢筋", "eel"),
            new("stale", "st + ale → 不新鲜的、陈腐的｜ale 啤酒放久了走味", "ale")
        ]),
        new("peace 与 piece · ea 还是 ie", [
            new("peace", "p + eace → 和平、平静｜ea 联想 ease 安宁", "ea"),
            new("piece", "p + iece → 一块、一片｜a piece of pie 一块派", "ie")
        ]),
        new("aspire / inspire / expire / perspire · spire 呼吸，看前缀", [
            new("aspire", "a(d)-（向）+ spire（呼吸）→ 屏息向往 → 渴望、立志"),
            new("inspire", "in-（进）+ spire → 吸进灵气 → 激励、启发"),
            new("expire", "ex-（出）+ (s)pire → 呼出最后一口气 → 到期、失效"),
            new("perspire", "per-（穿过）+ spire → 透过皮肤呼气 → 出汗")
        ]),
        new("comprise 与 compromise · 多了一个 promise", [
            new("comprise", "com- + prise（拿住）→ 包含、由……组成"),
            new("compromise", "com-（共同）+ promise（承诺）→ 互相许诺各退一步 → 妥协；危及")
        ]),
        new("contact 与 contract · 多一个 r 意思全变", [
            new("contact", "con- + tact（触碰）→ 接触、联系"),
            new("contract", "con- + tract（拉）→ 拉到一起 → 合同；收缩；感染")
        ]),
        new("patient 与 patent · 中间有没有 i", [
            new("patient", "pat + i + ent → 病人；有耐心的｜i 记作 I'm ill"),
            new("patent", "pat + ent → 专利；专利的｜ent 联想 invent 发明")
        ]),
        new("virtue 与 virtual · 词尾 e 还是 al", [
            new("virtue", "vir（男子气概）+ tue → 美德、优点"),
            new("virtual", "virtu + -al（形容词）→ 虚拟的；实际上的")
        ]),
        new("deprive 与 derive · 多一个 p", [
            new("deprive", "de-（去掉）+ prive（private 私有）→ 剥夺、使丧失"),
            new("derive", "de-（从）+ rive（river 河流）→ 从源头流出 → 源于、获得")
        ]),
        new("deduct 与 deduce · 扣除 vs 推断", [
            new("deduct", "de- + duct（引导）→ 扣除、减去｜ct 联想 cut 切掉", "ct"),
            new("deduce", "de- + duce（引导）→ 推论、推断｜ce 联想 conclude 得出结论", "ce")
        ]),
        new("lesson 与 lessen · o 还是 e", [
            new("lesson", "less + on → 课、教训", "o"),
            new("lessen", "less（更少）+ -en（使）→ 减少、减轻", "e")
        ]),
        new("minor 与 miner · or 还是 er", [
            new("minor", "min（小）+ or → 较小的、次要的；未成年人", "o"),
            new("miner", "mine（矿）+ r → 矿工", "e")
        ]),
        new("throne 与 thrown · 王座 vs 被扔出", [
            new("throne", "thr + one → 王座、王位｜one 只坐一个人", "ne"),
            new("thrown", "throw + n → throw 的过去分词：被扔出", "wn")
        ]),
        new("stair 与 stare · air 还是 are", [
            new("stair", "st + air → 楼梯（的一级）｜一级级走到空中", "ir"),
            new("stare", "st + are → 盯着看、凝视", "re")
        ]),
        new("role 与 roll · 词尾 e 还是双 l", [
            new("role", "rol + e → 角色、作用", "e"),
            new("roll", "rol + l → 滚动、卷；名单｜双 l 像两个轮子", "l")
        ]),
        new("sole 与 soul · ole 还是 oul", [
            new("sole", "s + ole → 唯一的；鞋底｜o 像孤零零的一个圆", "le"),
            new("soul", "s + oul → 灵魂、心灵｜u 记作 you：你的灵魂", "ul")
        ]),
        new("tale 与 tail · ale 还是 ail", [
            new("tale", "t + ale → 故事、传说｜fairy tale 童话", "le"),
            new("tail", "t + ail → 尾巴；尾部｜i 像一根竖着的尾巴", "il")
        ]),
        new("rain / rein / reign · 雨、缰绳与统治", [
            new("rain", "r + ain → 雨；下雨"),
            new("rein", "r + ein → 缰绳；控制（rein in 勒住、约束）"),
            new("reign", "re + ign（g 不发音）→ 统治、君主在位期｜g 记作 government")
        ]),
        new("pore / pour / poor · ore、our 还是 oor", [
            new("pore", "p + ore → 毛孔；pore over 钻研、细读"),
            new("pour", "p + our → 倒、灌；倾盆而下"),
            new("poor", "p + oor → 贫穷的、可怜的｜双 oo 像两个空口袋")
        ]),
        new("vary 与 very · a 还是 e", [
            new("vary", "var + y → 变化、不同｜a 联想 variety 多样", "a"),
            new("very", "ver + y → 非常；正是", "e")
        ]),
        new("pedal 与 peddle · 脚踏板 vs 沿街叫卖", [
            new("pedal", "ped（脚）+ -al → 踏板；骑车"),
            new("peddle", "pedd + le → 沿街叫卖、兜售｜双 d 挨家挨户 door to door")
        ]),
        new("flour 与 flower · 面粉 vs 花", [
            new("flour", "fl + our → 面粉｜原本就是 flower of wheat（麦子的精华）"),
            new("flower", "flow + er → 花；开花")
        ]),
        new("brake 与 break · ake 还是 eak", [
            new("brake", "br + ake → 刹车、制动｜a 联想 auto 汽车"),
            new("break", "br + eak → 打破、折断；休息")
        ]),
        new("cereal 与 serial · 谷物 vs 连续", [
            new("cereal", "Ceres（罗马谷物女神）→ 谷物、麦片"),
            new("serial", "series（系列）+ -al → 连续的、连载的；连续剧")
        ]),
        new("coma 与 comma · 单 m 还是双 m", [
            new("coma", "单 m → 昏迷｜少一个 m，像失去了意识", "m"),
            new("comma", "双 mm → 逗号｜两个 m 像说话停顿两下", "mm")
        ]),
        new("corps 与 corpse · 多一个 e 就是尸体", [
            new("corps", "corps（p、s 都不发音）→ 军团、兵团；一群人"),
            new("corpse", "corps + e → 尸体｜e 记作 end 终结")
        ]),
        new("precedent 与 president · ced 还是 sid", [
            new("precedent", "precede（在前）+ -ent → 先例、前例", "ced"),
            new("president", "preside（主持）+ -ent → 总统、校长、会长", "sid")
        ]),
        new("rational 与 rationale · 形容词 vs 名词", [
            new("rational", "ration（理）+ -al → 理性的、合理的"),
            new("rationale", "rational + e → 基本原理、理由、依据")
        ]),
        new("canvas 与 canvass · 单 s 还是双 s", [
            new("canvas", "单 s → 帆布、油画布", "s"),
            new("canvass", "双 ss → 游说拉票、调查民意｜ss 像四处 search", "ss")
        ]),
        new("addition 与 edition · add 还是 ed", [
            new("addition", "add（加）+ -ition → 加法；增加的东西｜in addition 另外"),
            new("edition", "e-（出）+ dit（给）→ 出版发行 → 版本、版次")
        ]),
        new("biannual 与 biennial · 一年两次 vs 两年一次", [
            new("biannual", "bi-（两）+ annual（每年的）→ 一年两次的"),
            new("biennial", "bi-（两）+ enn（年）+ -ial → 两年一次的")
        ]),
        new("defuse 与 diffuse · de 还是 dif", [
            new("defuse", "de-（去掉）+ fuse（导火线）→ 拆除引信；缓和、平息"),
            new("diffuse", "dif-（分开）+ fuse（流）→ 扩散、传播；分散的")
        ]),
        new("flair 与 flare · air 还是 are", [
            new("flair", "fl + air → 天赋、才华；品味｜air 气质", "ir"),
            new("flare", "fl + are → 闪耀、燃烧；突然爆发", "re")
        ]),
        new("boast 与 boost · a 还是双 o", [
            new("boast", "bo + ast → 自夸、吹嘘｜a 记作 air：吹气", "a"),
            new("boost", "bo + ost → 提高、促进｜双 oo 一路往上推", "o")
        ]),
        new("sour 与 soar · 酸的 vs 高飞", [
            new("sour", "s + our → 酸的；变坏", "u"),
            new("soar", "s + oar（桨）→ 划着桨冲上云霄 → 翱翔、猛增", "a")
        ]),
        new("fair 与 fare · air 还是 are", [
            new("fair", "f + air → 公平的；集市、博览会", "ir"),
            new("fare", "f + are → 车费、票价｜welfare 福利里也有它", "re")
        ]),
        new("efficient / sufficient / deficient · fic 做，看前缀", [
            new("efficient", "ef-（出）+ fic（做）+ -ient → 做出成果 → 效率高的", "ef"),
            new("sufficient", "suf-（在下面）+ fic → 底下做足 → 足够的", "suf"),
            new("deficient", "de-（缺少）+ fic → 做得不够 → 缺乏的、不足的", "de")
        ]),
        new("precise 与 concise · cise 切，看前缀", [
            new("precise", "pre-（提前）+ cise（切）→ 提前切准 → 精确的", "pre"),
            new("concise", "con-（完全）+ cise → 切掉多余 → 简明的、简洁的", "con")
        ]),
        new("decline / incline / recline · cline 倾斜，看方向", [
            new("decline", "de-（向下）+ cline（倾斜）→ 下降、衰退；婉拒", "de"),
            new("incline", "in-（向内）+ cline → 倾向于；倾斜", "in"),
            new("recline", "re-（向后）+ cline → 斜靠、向后躺", "re")
        ]),
        new("include / exclude / conclude / preclude · clude 关闭，看前缀", [
            new("include", "in-（里面）+ clude → 关在里面 → 包括", "in"),
            new("exclude", "ex-（外面）+ clude → 关在外面 → 排除", "ex"),
            new("conclude", "con-（完全）+ clude → 全部关上 → 结束；得出结论", "con"),
            new("preclude", "pre-（提前）+ clude → 提前关上 → 排除、阻止", "pre")
        ]),
        new("inhabit / inhibit / exhibit · habit 住 vs hibit 拿", [
            new("inhabit", "in-（在里面）+ habit（居住）→ 居住、栖息"),
            new("inhibit", "in-（不）+ hibit（拿住）→ 抑制、阻止"),
            new("exhibit", "ex-（出）+ hibit（拿）→ 拿出来给人看 → 展出、展现")
        ]),
        new("va- 形近家族 · 拱顶金库、阀门、价值、有效与模糊", [
            new("vault", "vaul + t → 拱顶、金库、地下室；撑杆跳、跃过｜t 像撑杆，一跃跳过金库高墙", "ult"),
            new("valve", "valv + e → 阀门、气门、瓣膜｜两个 v 像相对开合的阀口", "lve"),
            new("value", "valu + e → 价值、重要性；重视、估价｜u 记作 useful 有用就有价值", "lue"),
            new("valid", "val（强壮有效）+ -id → 有效的、有根据的、站得住脚的", "lid"),
            new("vague", "vag（漫游游移）+ ue → 模糊的、含糊的、不明确的", "gue")
        ]),
        new("pillar 与 pillow · ar 柱子，ow 枕头", [
            new("pillar", "pill + ar → 柱子、支柱、核心人物｜ar 像直立的铁架柱子", "ar"),
            new("pillow", "pill + ow → 枕头；垫起｜ow 像软绵绵枕着发出的「喔」", "ow")
        ]),
        new("pistol / piston / portal / postal · 手枪、活塞、入口与邮政", [
            new("pistol", "pist + ol → 手枪｜结尾 ol 像圆圆的枪口", "ol"),
            new("piston", "pist + on → 活塞｜on 记作推上推下做功", "on"),
            new("portal", "port（门/口）+ -al → 大门、入口、门户网站", "rt"),
            new("postal", "post（邮政）+ -al → 邮政的、邮局的", "st")
        ]),
        new("tor- 家族 · 折磨、痛苦与激流", [
            new("torture", "tort（扭曲）+ -ure → 折磨、酷刑；拷打", "ture"),
            new("torment", "tor + ment（精神）→ 精神或肉体的极大痛苦、折磨", "ment"),
            new("torrent", "torr（滚烫奔涌）+ -ent → 激流、洪流；迸发", "rrent")
        ]),
        new("ven- 词首三兄弟 · 商贩、冒险与场馆", [
            new("vendor", "vend（售卖）+ -or → 小贩、摊贩、供应商", "dor"),
            new("venture", "vent（冒险走来）+ -ure → 冒险、风险投资；敢于", "ture"),
            new("venue", "ven（来聚会）+ ue → 场地、会场、举办地点", "ue")
        ]),
        new("textile / texture / tactile · 纺织品、质地与触觉", [
            new("textile", "text（编织）+ -ile → 纺织品、织物", "ile"),
            new("texture", "text（织物纹理）+ -ure → 质地、质感、纹理", "ure"),
            new("tactile", "tact（触碰）+ -ile → 触觉的、有触感的", "tact")
        ]),
        new("ver- / vir- / vol- · 多才多艺、垂直、虚拟与易变", [
            new("versatile", "vers（转）+ -atile → 能灵活转向多领域 → 多才多艺的、多用途的", "versa"),
            new("vertical", "vert（顶点垂直）+ -ical → 垂直的、纵向的", "verti"),
            new("virtual", "virtu + -al → 虚拟的；实质上的", "virtu"),
            new("volatile", "vol（飞散）+ -atile → 易挥发的；动荡易变的、情绪反复无常的", "vola")
        ]),
        new("v- 开头 -ous 三兄弟 · 恶毒、黏稠与品德高尚", [
            new("vicious", "vic（邪恶 vice）+ -ious → 恶毒的、凶残的、恶性的（vicious circle 恶性循环）", "ici"),
            new("viscous", "visc（胶黏）+ -ous → 黏稠的、黏滞的｜多一个 s 黏糊糊", "isc"),
            new("virtuous", "virtue（美德）+ -ous → 有美德的、品行端正的", "irtu")
        ]),
        new("-nish 五兄弟 · 消失、放逐、清漆、失去光泽与布置", [
            new("vanish", "van（空）+ -ish → 突然消失、绝迹", "va"),
            new("banish", "ban（禁止）+ -ish → 放逐、驱逐、消除（念头）", "ba"),
            new("varnish", "varn + -ish → 清漆、光泽；涂清漆、粉饰", "var"),
            new("tarnish", "tarn + -ish → （金属）失去光泽、生锈；玷污（名声）", "tar"),
            new("furnish", "furn（装备）+ -ish → 布置家具；提供、供应", "fur")
        ]),
        new("sco- 四兄弟 · 轻蔑、怒视、冲刷与责骂", [
            new("scorn", "sc + orn → 轻蔑、鄙视；嗤之以鼻", "rn"),
            new("scowl", "sc + owl（猫头鹰皱眉瞪眼）→ 皱眉怒视、阴沉着脸", "wl"),
            new("scour", "sc + our → 擦洗、冲刷；四处搜寻", "ur"),
            new("scold", "sc + old（老人爱唠叨）→ 责骂、训斥", "ld")
        ]),
        new("cru- 四兄弟 · 粗糙未加工、残忍、硬壳与压碎", [
            new("crude", "cru + de → 粗糙的、未加工的（crude oil 原油）；粗鲁的", "de"),
            new("cruel", "cru + el → 残忍的、残酷的", "el"),
            new("crust", "cru + st → 面包皮、硬壳、地壳", "st"),
            new("crush", "cru + sh → 压碎、碾碎；迷恋", "sh")
        ]),
        new("fragr- / flagr- / fragm- · 芬芳、公然与碎片", [
            new("fragrant", "fragr（香气）+ -ant → 芬芳的、芳香的", "rgr"),
            new("flagrant", "flagr（燃烧显眼）+ -ant → 公然的、明目张胆的、骇人听闻的", "lgr"),
            new("fragment", "frag（打碎）+ -ment → 碎片、片段；使碎裂", "gm")
        ]),
        new("-ight 五兄弟 · 货运、惊吓、飞行、困境与轻微", [
            new("freight", "fr + eight → 货运、货物｜多一个 e 装满货", "rei"),
            new("fright", "fr + ight → 惊吓、恐惧｜frighten 吓唬", "ri"),
            new("flight", "fl + ight → 飞行、航班；逃跑｜fly 的名词", "li"),
            new("plight", "pl + ight → 困境、苦境｜p 记作 poor 处境窘迫", "pl"),
            new("slight", "sl + ight → 轻微的、纤细的；轻视", "sl")
        ]),
        new("re- / a- + venge / venue / verse · 复仇、收入与逆转", [
            new("revenge", "re- + venge → 报复、复仇（常指为自己雪恨）", "rev"),
            new("avenge", "a- + venge → 替（他人或冤屈）报仇、伸张正义", "av"),
            new("revenue", "re-（回）+ ven（来）→ 回流进来的钱 → 税收、营业收入", "nue"),
            new("reverse", "re-（反）+ verse（转）→ 颠倒、反转；相反的、背面", "rse")
        ]),
        new("-tail / -tain 五兄弟 · 零售、细节、保留、牵涉与削减", [
            new("retail", "re- + tail（切开零卖）→ 零售、零售业", "re"),
            new("detail", "de- + tail（切细）→ 细节、详情；详述", "de"),
            new("retain", "re- + tain（拿住）→ 保留、保持、聘请", "tain"),
            new("entail", "en- + tail → 使必然伴随、牵涉、需要", "en"),
            new("curtail", "curt（短）+ tail（尾巴）→ 截短尾巴 → 削减、缩短", "cur")
        ]),
        new("-age 四兄弟 · 污水、野蛮、打捞与蹂躏", [
            new("sewage", "sew（排水沟）+ -age → 污水、污物", "sew"),
            new("savage", "sav + -age → 野蛮的、凶猛的；野人；猛烈抨击", "sav"),
            new("salvage", "salv（救，同 save）+ -age → 打捞、抢救、废品回收", "salv"),
            new("ravage", "rav（掠夺）+ -age → 毁坏、蹂躏、洗劫", "rav")
        ]),
        new("slender / slander / splendid · 苗条、诽谤与辉煌", [
            new("slender", "sl + ender → 苗条的、纤细的；微薄的｜e 像纤细身形", "end"),
            new("slander", "sl + ander → 口头诽谤、中伤｜a 联想 accuse 诬告", "and"),
            new("splendid", "splend（发光）+ -id → 壮丽的、极好的、辉煌的", "spl")
        ]),
        new("smuggle / snuggle / struggle · 走私、依偎与挣扎", [
            new("smuggle", "sm + uggle → 走私、偷运｜m 记作 money 牟利偷运", "sm"),
            new("snuggle", "sn + uggle → 依偎、蜷缩取暖｜n 记作 nest 窝在一起", "sn"),
            new("struggle", "str + uggle → 挣扎、奋斗、搏斗", "str")
        ]),
        new("solitary / solidarity / sanitary · 孤独、团结与卫生", [
            new("solitary", "sol（单独）+ -itary → 独自的、孤寂的、偏僻的", "soli"),
            new("solidarity", "solid（坚固一体）+ -arity → 团结、齐心协力", "solid"),
            new("sanitary", "san（健康）+ -itary → 卫生的、清洁的", "sani")
        ]),
        new("-cious 四兄弟 · 宽敞、似是而非、珍贵与和蔼", [
            new("spacious", "space（空间）+ -ious → 宽敞的、广阔的", "spa"),
            new("specious", "spec（外表看）+ -ious → 表面好看实则站不住脚 → 似是而非的、华而不实的", "spe"),
            new("precious", "prec（价格）+ -ious → 珍贵的、宝贵的", "pre"),
            new("gracious", "grace（优雅恩典）+ -ious → 亲切的、优雅的、仁慈的", "gra")
        ]),
        new("staple / stable / sample / steeple · 主食订书钉、稳定、样品与尖塔", [
            new("staple", "sta + ple → 主食、主要产品；订书钉；主要的", "p"),
            new("stable", "sta + ble → 稳定的、稳固的；马厩", "b"),
            new("sample", "sam + ple → 样品、样本；抽样", "sam"),
            new("steeple", "steep（陡峭）+ le → 教堂尖塔、尖顶", "ee")
        ]),
        new("stri- 五兄弟 · 大步、奋斗、打击、条纹与冲突", [
            new("stride", "stri + de → 大步走；跨步、进展", "de"),
            new("strive", "stri + ve → 努力、奋斗、力争", "ve"),
            new("strike", "stri + ke → 打击、敲击；罢工；突然想到", "ke"),
            new("stripe", "stri + pe → 条纹、斑纹", "pe"),
            new("strife", "stri + fe → 冲突、争斗、纷争", "fe")
        ]),
        new("-mper 四兄弟 · 脾气、篡改、妨碍与纵容", [
            new("temper", "temp + er → 脾气、性情；使缓和", "te"),
            new("tamper", "tamp + er → 篡改、擅自改动、干预（tamper with）", "ta"),
            new("hamper", "hamp + er → 妨碍、阻挠、牵制；带盖大篮子", "ha"),
            new("pamper", "pamp + er → 纵容、溺爱、娇惯", "pa")
        ]),
        new("t-n-t 四兄弟 · 信条、租户、天赋与暴君", [
            new("tenet", "ten（坚持）+ et → 信条、原则、教义", "ene"),
            new("tenant", "ten（占有房屋）+ -ant → 房客、租户、佃户", "ena"),
            new("talent", "tal + ent → 天赋、才能、人才", "ale"),
            new("tyrant", "tyr + ant → 暴君、专制者", "yra")
        ]),
        new("-mber 三兄弟 · 木材、笨重挪动与沉睡", [
            new("timber", "timb + er → 木材、原木、林木", "ti"),
            new("lumber", "lumb + er → 锯好的木料；废旧杂物；笨重地移动", "lu"),
            new("slumber", "slumb + er → 睡眠、安睡、沉睡", "slu")
        ]),
        new("-ival / -ial 四兄弟 · 琐碎、部落、试验与对手", [
            new("trivial", "tri（三条路交叉口闲聊）+ vial → 琐碎的、微不足道的", "vi"),
            new("tribal", "tribe（部落）+ -al → 部落的、部族的", "ba"),
            new("trial", "try + -al → 试验、试用；审判", "tri"),
            new("rival", "riv（共用一条河争水）+ -al → 竞争对手；匹敌", "ri")
        ]),
        new("turmoil / tumor / tremor · 动荡、肿瘤与震颤", [
            new("turmoil", "turm + oil → 混乱、骚动、动荡不安", "moil"),
            new("tumor", "tum（肿胀）+ -or → 肿瘤、肿块", "mor"),
            new("tremor", "trem（发抖）+ -or → 震颤、颤抖；轻微地震", "rem")
        ]),
        new("va- / vi- + -ant 四兄弟 · 空缺、流浪、英勇与充满活力", [
            new("vacant", "vac（空）+ -ant → 空着的、空缺的、茫然的", "vac"),
            new("vagrant", "vagr（漫游）+ -ant → 流浪者；漂泊不定的", "vagr"),
            new("valiant", "val（强壮勇敢）+ -iant → 英勇的、勇敢的", "vali"),
            new("vibrant", "vibr（震动）+ -ant → 充满活力的、鲜艳的、振动的", "vibr")
        ]),
        new("veil / vile / vial · 面纱、卑劣与小药瓶", [
            new("veil", "v + eil → 面纱、遮蔽物；掩饰", "ei"),
            new("vile", "v + ile → 卑鄙的、恶劣的、令人作呕的", "ile"),
            new("vial", "v + ial → 小玻璃瓶、药瓶", "ial")
        ]),
        new("-ield 四兄弟 · 挥舞掌握、产出屈服、田野与盾牌", [
            new("wield", "w + ield → 挥舞（武器）；行使、掌握（权力）", "w"),
            new("yield", "y + ield → 出产、产生；屈服、让步；产量", "y"),
            new("field", "f + ield → 田野、场地、领域", "f"),
            new("shield", "sh + ield → 盾牌、防护物；保护、遮挡", "sh")
        ]),
        new("wrap / warp / reap / trap · 包裹、扭曲、收割与陷阱", [
            new("wrap", "wr + ap → 包、裹、缠绕；围巾", "ra"),
            new("warp", "wa + rp → （木头/思想）弯曲变形、扭曲", "ar"),
            new("reap", "r + eap → 收割、收获、获得（回报）", "ea"),
            new("trap", "tr + ap → 陷阱、圈套；困住", "tr")
        ]),
        new("wr- 五兄弟 · 花环、暴怒、残骸、可怜虫与扳手", [
            new("wreath", "wr + eath → 花环、花圈、烟圈", "ea"),
            new("wrath", "wr + ath → 盛怒、暴怒、愤慨", "a"),
            new("wreck", "wr + eck → 失事船只、残骸；破坏、毁坏", "eck"),
            new("wretch", "wr + etch → 不幸的人、可怜虫、卑鄙小人", "etch"),
            new("wrench", "wr + ench → 扳手；猛扭、扭伤；痛苦离别", "ench")
        ]),
        new("plague / plaque / pledge · 瘟疫、牌匾牙菌斑与誓言", [
            new("plague", "plag + ue → 瘟疫、灾祸；折磨、纠缠", "gue"),
            new("plaque", "plaq + ue → 纪念牌匾；牙菌斑、动脉斑块", "que"),
            new("pledge", "pled + ge → 誓言、保证、抵押；发誓", "edge")
        ]),
        new("pro- 五兄弟 · 探查、易于、散文、证明与骄傲", [
            new("probe", "pro + be → 探查、调查；探针、太空探测器", "be"),
            new("prone", "pro + ne → 易于……的、有……倾向的；俯卧的", "ne"),
            new("prose", "pro + se → 散文、平实文体", "se"),
            new("prove", "pro + ve → 证明、证实；结果是", "ve"),
            new("proud", "pro + ud → 骄傲的、自豪的", "ud")
        ]),
        new("pulse / pause / purse · 脉搏、暂停与钱包", [
            new("pulse", "pu + lse → 脉搏、脉冲、节奏", "ul"),
            new("pause", "pa + use → 暂停、停顿；犹豫", "au"),
            new("purse", "pu + rse → 钱包、手提包；撅起（嘴唇）", "ur")
        ]),
        new("br- 六兄弟 · 繁殖、流血、沉思一窝、编辫、新娘与贿赂", [
            new("breed", "br + eed → 繁殖、饲养；品种", "ee"),
            new("bleed", "bl + eed → 流血、出血；榨取", "bl"),
            new("brood", "br + ood → 一窝雏鸟；忧郁沉思、孵蛋", "oo"),
            new("braid", "br + aid → 辫子；编成辫子", "ai"),
            new("bride", "br + ide → 新娘", "ide"),
            new("bribe", "br + ibe → 贿赂、行贿", "ibe")
        ]),
        new("swamp / swarm / stamp / clamp / cramp · 沼泽、蜂群、邮票、夹具与抽筋", [
            new("swamp", "sw + amp → 沼泽、湿地；淹没、压倒", "wamp"),
            new("swarm", "sw + arm → 一大群（蜜蜂/人群）；蜂拥、挤满", "warm"),
            new("stamp", "st + amp → 邮票、印章；跺脚、盖章", "st"),
            new("clamp", "cl + amp → 夹钳、夹具；夹紧、严厉取缔", "cl"),
            new("cramp", "cr + amp → 抽筋、痉挛；束缚、限制空间", "cr")
        ]),
        new("thr- / th- 四兄弟 · 荆棘、王座、人群与喉咙", [
            new("thorn", "th + orn → 刺、荆棘；烦心事", "orn"),
            new("throne", "thr + one → 王座、王位", "one"),
            new("throng", "thr + ong → 熙熙攘攘的人群；蜂拥聚集", "ong"),
            new("throat", "thr + oat → 喉咙、咽喉", "oat")
        ]),
        new("tra- 四兄弟 · 特质、踪迹、轨道与大片土地", [
            new("trait", "tra + it → 特征、特质、品质", "it"),
            new("trace", "tra + ce → 痕迹、微量；追踪、追溯", "ce"),
            new("track", "tra + ck → 轨道、跑道、小径；跟踪", "ck"),
            new("tract", "tra + ct → 大片土地；消化道；小册子", "ct")
        ]),
        new("shr- 五兄弟 · 精明、裹尸布、撕碎、尖叫与收缩", [
            new("shrewd", "shr + ewd → 精明的、敏锐的、老练的", "ewd"),
            new("shroud", "shr + oud → 裹尸布、覆盖物；笼罩、掩盖", "oud"),
            new("shred", "shr + ed → 碎片、细条；撕碎、切碎", "ed"),
            new("shriek", "shr + iek → 尖叫、厉声喊叫", "iek"),
            new("shrink", "shr + ink → 收缩、缩小；退缩", "ink")
        ]),
        new("-atter 五兄弟 · 分散、粉碎、喋喋不休、奉承与哐当作响", [
            new("scatter", "sc + atter → 撒播、驱散、四散", "sc"),
            new("shatter", "sh + atter → 打碎、粉碎、破灭", "sh"),
            new("chatter", "ch + atter → 喋喋不休、闲聊；（牙齿）打颤", "ch"),
            new("flatter", "fl + atter → 奉承、讨好、使显得更漂亮", "fl"),
            new("clatter", "cl + atter → 发出连续的咔嗒撞击声", "cl")
        ]),
        new("-umble 六兄弟 · 谦逊、摸索、摔倒、绊倒、咕哝与崩塌", [
            new("humble", "h + umble → 谦逊的、卑微的；使谦卑", "h"),
            new("fumble", "f + umble → 笨手笨脚地摸索、失手接漏", "f"),
            new("tumble", "t + umble → 跌倒、翻滚、暴跌", "t"),
            new("stumble", "st + umble → 绊倒、磕磕绊绊、偶然发现", "st"),
            new("mumble", "m + umble → 含糊地嘟囔、咕哝", "m"),
            new("crumble", "cr + umble → 碎成细屑、崩塌、瓦解", "cr")
        ]),
        new("-utter 六兄弟 · 说出彻底、嘟囔、口吃、扑动、杂乱与百叶窗", [
            new("utter", "utt + er → 完全的、彻底的；说出、发出声音", "u"),
            new("mutter", "m + utter → 小声抱怨、低语咕哝", "m"),
            new("stutter", "st + utter → 口吃、结巴地说", "st"),
            new("flutter", "fl + utter → 拍翅扑动、飘动、心怦怦跳", "fl"),
            new("clutter", "cl + utter → 凌乱、杂物；堆满塞乱", "cl"),
            new("shutter", "sh + utter → 百叶窗、相机快门", "sh")
        ]),
        new("-rish / -lish 四兄弟 · 灭亡、教区、抛光与珍爱", [
            new("perish", "per（彻底走掉）+ -ish → 死亡、灭亡、腐烂", "per"),
            new("parish", "par + -ish → 教区、行政区", "par"),
            new("polish", "pol + -ish → 擦亮、抛光、润色；波兰语", "pol"),
            new("cherish", "cher（亲爱）+ -ish → 珍爱、珍惜、怀抱（希望）", "cher")
        ]),
        new("-nder 四兄弟 · 沉思、粉末、掠夺与大错", [
            new("ponder", "pond（称重量）+ er → 仔细思索、斟酌", "po"),
            new("powder", "powd + er → 粉末、火药、散粉", "pow"),
            new("plunder", "pl + under → 掠夺、洗劫；战利品", "pl"),
            new("blunder", "bl + under → 愚蠢的错误、失策；跌跌撞撞", "bl")
        ]),
        new("-each 三兄弟 · 布道说教、违背缺口与漂白", [
            new("preach", "pr + each → 布道、传教、说教", "pr"),
            new("breach", "br + each → 违反（合同/信任）、缺口、决裂", "br"),
            new("bleach", "bl + each → 漂白、漂白剂、晒白", "bl")
        ]),
        new("seize / siege / squeeze / breeze · 抓住、围困、挤压与微风", [
            new("seize", "sei + ze → 抓住、夺取、查封", "ei"),
            new("siege", "sie + ge → 围攻、围困、包围", "ie"),
            new("squeeze", "squ + eeze → 挤压、榨取、硬塞", "squ"),
            new("breeze", "br + eeze → 微风、轻而易举的事", "br")
        ]),
        new("soothe 与 smooth · 安慰缓和 vs 光滑顺利", [
            new("soothe", "soo + the → 安慰、抚慰、缓解（疼痛）｜结尾 e 温柔收尾", "oo"),
            new("smooth", "s + moo + th → 光滑的、平稳的、顺利的；抚平", "sm")
        ]),
        new("-ain 三兄弟 · 污渍、拉伤压力与扭伤", [
            new("stain", "st + ain → 污渍、污点；染色、玷污", "st"),
            new("strain", "str + ain → 拉紧、扭伤、压力、负担；品种", "str"),
            new("sprain", "spr + ain → 扭伤（脚踝/手腕）", "spr")
        ]),
        new("sta- 四兄弟 · 茎秆跟踪、堆叠、摊位停滞与荒凉赤裸", [
            new("stalk", "sta + lk → 茎、秆；悄悄跟踪、高视阔步", "lk"),
            new("stack", "sta + ck → 一叠、一摞；堆起、堆栈", "ck"),
            new("stall", "sta + ll → 货摊、畜栏；熄火、拖延、停滞", "ll"),
            new("stark", "sta + rk → 荒凉的、鲜明的、完全的、赤裸的", "rk")
        ]),
        new("stee- / s-eep 五兄弟 · 陡峭、掌舵、钢铁、清扫与渗出", [
            new("steep", "st + eep → 陡峭的、过高的；浸泡", "stee"),
            new("steer", "st + eer → 驾驶、掌舵、引导", "eer"),
            new("sweep", "sw + eep → 打扫、席卷、一扫而过", "sw"),
            new("seep", "s + eep → 渗出、渗透、漏出", "s"),
            new("creep", "cr + eep → 悄悄爬行、蔓延、令人毛骨悚然", "cr")
        ]),
        new("summit 与 submit · 山顶峰会 vs 提交顺从", [
            new("summit", "sum（最高处）+ mit → 山顶、顶峰、峰会", "mm"),
            new("submit", "sub（在下面）+ mit（送）→ 提交、呈递；屈服、顺从", "bm")
        ]),
        new("caution / auction / cushion · 谨慎、拍卖与靠垫", [
            new("caution", "caut（小心）+ -ion → 谨慎、警告、告诫", "ca"),
            new("auction", "auct（加价增加）+ -ion → 拍卖、竞拍", "au"),
            new("cushion", "cush + -ion → 靠垫、坐垫；缓冲、减轻冲击", "cu")
        ]),
        new("famine / female / feminine · 饥荒、女性与阴柔的", [
            new("famine", "fam（饥饿）+ -ine → 饥荒、极度缺乏", "fa"),
            new("female", "fe + male → 女性的、雌性的；女子", "male"),
            new("feminine", "femin（女性）+ -ine → 女性的、温柔娇美的", "mini")
        ]),
        new("gl- 六兄弟 · 一瞥、闪耀、微光、扫视、怒目与闪烁", [
            new("glimpse", "gl + impse → 瞥见、短暂的一看", "impse"),
            new("glance", "gl + ance → 匆匆一瞥、扫视", "ance"),
            new("glare", "gl + are → 怒视；刺眼的强光", "are"),
            new("gleam", "gl + eam → 微弱闪光、流露（希望）", "eam"),
            new("glitter", "gl + itter → 闪闪发光、灿烂夺目", "itter"),
            new("glimmer", "gl + immer → 闪烁微光；一丝（希望）", "immer")
        ]),
        new("naive 与 native · 天真幼稚 vs 本土原生", [
            new("naive", "naiv + e → 天真的、幼稚的、涉世未深的｜少了 t，少了世故", "ai"),
            new("native", "nat（出生）+ -ive → 本土的、天生的；本地人", "ati")
        ]),
        new("naughty / haughty / nasty · 淘气、傲慢与恶劣", [
            new("naughty", "naught（不守规矩）+ y → 淘气的、顽皮的、不听话的", "naugh"),
            new("haughty", "haught（高傲）+ y → 傲慢的、目中无人的", "haugh"),
            new("nasty", "nast + y → 令人厌恶的、恶劣的、恶毒的", "nast")
        ]),
        new("obs- 三兄弟 · 晦涩偏僻、障碍物与猥亵下流", [
            new("obscure", "ob- + scure（遮暗）→ 晦涩难懂的、无名的；使模糊", "cure"),
            new("obstacle", "ob-（迎面挡住）+ sta（站）→ 障碍、阻碍、绊脚石", "tacle"),
            new("obscene", "ob- + scene（不宜登台面）→ 淫秽的、猥亵的、骇人听闻的", "cene")
        ]),
        new("petty / pretty / pity · 琐碎小气、漂亮与怜悯", [
            new("petty", "pett + y → 琐碎的、微小的、心胸狭窄的", "pe"),
            new("pretty", "pr + etty → 漂亮的；相当、颇为", "pr"),
            new("pity", "pit + y → 同情、怜悯、可惜的事", "pi")
        ]),
        new("resemble 与 assemble · 相似 vs 集合组装", [
            new("resemble", "re- + semble（相同）→ 像、与……相似", "re"),
            new("assemble", "as-（到一起）+ semble → 集合、聚集、组装", "as")
        ]),
        new("scarce / scare / scar · 稀缺、惊吓与伤疤", [
            new("scarce", "scar + ce → 稀缺的、罕见的、不足的", "ce"),
            new("scare", "scar + e → 惊吓、使害怕；恐慌", "e"),
            new("scar", "最短 → 伤疤、疤痕；留下创伤", "ar")
        ]),
        new("scent / scene / cent · 气味、场景与美分", [
            new("scent", "sc + ent → 气味、香味、线索；嗅出", "nt"),
            new("scene", "sc + ene → 场景、现场、景色、一幕", "ne"),
            new("cent", "cent（百）→ 一分钱、百分之一", "c")
        ]),
        new("tense / dense / sense · 紧张、稠密与感官意义", [
            new("tense", "tens（拉紧）+ e → 紧张的、绷紧的；时态", "t"),
            new("dense", "dens（密实）+ e → 密集的、稠密的、浓厚的", "d"),
            new("sense", "sens（感觉）+ e → 感官、感觉、意义、理智", "s")
        ]),
        new("wa- 四兄弟 · 涉水、衰落、哀号与挥手波浪", [
            new("wade", "wa + de → 涉水、趟水；费力通读", "de"),
            new("wane", "wa + ne → （月亮）亏缺、减弱、衰落", "ne"),
            new("wail", "wa + il → 痛哭、哀号、呼啸", "il"),
            new("wave", "wa + ve → 波浪、挥手、热潮", "ve")
        ]),
        new("-irl 三兄弟 · 急速旋转、捻转与打旋", [
            new("whirl", "wh + irl → 急速旋转、回旋；一连串活动", "wh"),
            new("twirl", "tw + irl → 轻快旋转、把玩转动", "tw"),
            new("swirl", "sw + irl → 打旋、旋涡、盘绕", "sw")
        ]),
        new("wither / whither / whisper · 枯萎、去往何处与耳语", [
            new("wither", "with + er → 枯萎、凋谢、萎缩", "wit"),
            new("whither", "wh + ither → （古/书面）到何处、去向何方", "whit"),
            new("whisper", "wh + isper → 耳语、低语、沙沙作响", "isp")
        ]),
        new("absorb 与 absurd · 吸收专注 vs 荒谬可笑", [
            new("absorb", "ab- + sorb（吸）→ 吸收、吞并；使全神贯注", "orb"),
            new("absurd", "ab- + surd（刺耳走调）→ 荒谬的、荒唐可笑的", "urd")
        ]),
        new("abundant 与 redundant · 丰富充裕 vs 多余冗长", [
            new("abundant", "ab- + und（波浪涌动）→ 丰富的、充裕的", "ab"),
            new("redundant", "red-（反复）+ und（溢出）→ 多余的、冗长的、被裁员的", "red")
        ]),
        new("claim 家族 · 欢呼赞扬、惊呼、宣告与收回", [
            new("acclaim", "ac-（朝向）+ claim（喊）→ 欢呼、称赞、高度评价", "ac"),
            new("exclaim", "ex-（向外）+ claim → 惊呼、大声呼喊", "ex"),
            new("proclaim", "pro-（向前公开）+ claim → 宣布、宣告、表明", "pro"),
            new("reclaim", "re-（回）+ claim → 收回、开垦（荒地）、回收利用", "re")
        ]),
        new("accuse 与 excuse · 指控谴责 vs 原谅借口", [
            new("accuse", "ac- + cuse（原因）→ 指控、控告、谴责", "ac"),
            new("excuse", "ex-（摆脱）+ cuse → 原谅、宽恕；借口、理由", "ex")
        ]),
        new("flu-（流动）三兄弟 · 富裕、流利与有影响力", [
            new("affluent", "af- + flu（财富涌流）→ 富裕的、富足的", "af"),
            new("fluent", "flu（流畅流动）+ -ent → 流利的、流畅的", "flu"),
            new("influential", "in- + flu（流入影响）→ 有影响力的、有势力的", "in")
        ]),
        new("aggravate 与 aggregate · 加重激怒 vs 聚集总计", [
            new("aggravate", "ag- + grav（重）→ 使恶化、加重；激怒", "grav"),
            new("aggregate", "ag- + greg（群体）→ 聚集、合计；总计的、总数", "greg")
        ]),
        new("aisle 与 isle · 过道走廊 vs 小岛", [
            new("aisle", "多一个 a → 过道、通道（飞机/教堂/超市走道）", "ai"),
            new("isle", "island 的简称 → 小岛、岛屿", "is")
        ]),
        new("amend 与 emend · 修订法案 vs 校勘文字", [
            new("amend", "a- + mend（修补）→ 修正、修订（法律/文件）、改进", "a"),
            new("emend", "e- + mend → 校订、修订（书稿/文本错误）", "e")
        ]),
        new("-mple 四兄弟 · 充足、样品、寺庙与践踏", [
            new("ample", "amp + le → 充足的、宽敞的、丰富的", "a"),
            new("sample", "s + ample → 样品、样本、试吃", "s"),
            new("temple", "t + emple → 寺庙、神殿；太阳穴", "te"),
            new("trample", "tr + ample → 践踏、踩坏、无视（权利）", "tr")
        ]),
        new("annual 与 manual · 每年的 vs 手工手册", [
            new("annual", "ann（年）+ -ual → 每年的、年度的；年刊", "an"),
            new("manual", "man（手）+ -ual → 手工的、体力的；手册、指南", "ma")
        ]),
        new("apology / anthology / analogy · 道歉、选集与类比", [
            new("apology", "apo- + logy（说）→ 道歉、赔礼", "apo"),
            new("anthology", "anth（花）+ logy（收集）→ 采撷文苑之花 → 诗集、文选", "anth"),
            new("analogy", "ana-（对比）+ logy → 类比、比拟、相似处", "ana")
        ]),
        new("app- 三兄弟 · 惊骇、呼吁吸引与鼓掌", [
            new("appal", "ap- + pal（苍白）→ 使惊骇、使大吃一惊（亦作 appall）", "pal"),
            new("appeal", "ap- + peal（呼喊）→ 呼吁、上诉、吸引；吸引力", "peal"),
            new("applaud", "ap- + plaud（拍手）→ 鼓掌、称赞、赞赏", "plaud")
        ]),
        new("appraise / apprise / praise · 评估、通知与赞美", [
            new("appraise", "ap- + prais（价格 price）→ 评估、评价、估价", "ai"),
            new("apprise", "ap- + pris（抓住理解）→ 通知、告知（apprise sb. of）", "i"),
            new("praise", "最短 → 赞扬、表扬、歌颂", "pr")
        ]),
        new("appropriate 与 approximate · 恰当拨款 vs 大约近似", [
            new("appropriate", "ap- + propri（自己的）→ 恰当的、合适的；拨款、挪用", "pri"),
            new("approximate", "ap- + proxim（接近）→ 近似的、大约的；接近、估算", "xim")
        ]),
        new("-ary 三兄弟 · 武断任意、炮兵与辅助", [
            new("arbitrary", "arbitr（裁判主观决断）→ 任意的、武断的、专断的", "arb"),
            new("artillery", "artill + -ery → 大炮、火炮、炮兵部队", "art"),
            new("auxiliary", "auxil（帮助）+ -iary → 辅助的、备用的；助动词", "aux")
        ]),
        new("arctic 与 attic · 北极 vs 阁楼", [
            new("arctic", "arct（大熊星座北方）→ 北极的、极寒的", "rc"),
            new("attic", "双 tt → 阁楼、顶楼小房间", "tt")
        ]),
        new("arrogant 与 ignorant · 傲慢自大 vs 无知愚昧", [
            new("arrogant", "ar- + rog（索要居功）→ 傲慢的、自大的", "arro"),
            new("ignorant", "ig-（不）+ gnor（知道）→ 无知的、不知道的", "igno")
        ]),
        new("scend（攀爬）三兄弟 · 上升、下降与超越", [
            new("ascend", "a-（向上）+ scend → 上升、攀登、登基", "a"),
            new("descend", "de-（向下）+ scend → 下降、下来、遗传自", "de"),
            new("transcend", "trans-（跨越）+ scend → 超越、超出（范围/极限）", "trans")
        ]),
        new("sert（放置连接）三兄弟 · 断言、插入与竭力", [
            new("assert", "as- + sert → 断言、声称、维护（权利）", "as"),
            new("insert", "in-（向里）+ sert → 插入、嵌入、写入", "in"),
            new("exert", "ex-（向外使出）+ ert → 施加（影响/压力）、竭力", "ex")
        ]),
        new("-sign / -lign 四兄弟 · 分配、对齐、设计与辞职", [
            new("assign", "as- + sign（标出）→ 分配、指派、布置（作业）", "as"),
            new("align", "a- + line（线）→ 排成一行、对齐、结盟", "al"),
            new("design", "de- + sign（画图）→ 设计、构思、图案", "de"),
            new("resign", "re-（交回）+ sign（签字）→ 辞职、放弃、顺从", "re")
        ]),
        new("attorney 与 journey · 律师代理人 vs 旅程", [
            new("attorney", "at- + torn（代表转手）→ 律师、代理人", "att"),
            new("journey", "journ（一天行程）+ ey → 旅行、长途旅程", "jou")
        ]),
        new("audible 与 edible · 听得见的 vs 可食用的", [
            new("audible", "aud（听，同 audio）+ -ible → 听得见的、可听到的", "au"),
            new("edible", "ed（吃，同 eat）+ -ible → 可食用的、适合吃的", "ed")
        ]),
        new("augment 与 argument · 增加扩大 vs 争论论点", [
            new("augment", "aug（增大）+ -ment → 增加、扩大、提高", "aug"),
            new("argument", "argu（辩论）+ -ment → 争吵、争论、论据、参数", "arg")
        ]),
        new("authentic 与 aesthetic · 真实正宗 vs 审美的", [
            new("authentic", "auth（权威作者）+ -entic → 真正的、正宗的、可信的", "au"),
            new("aesthetic", "aesth（感觉美感）+ -etic → 美学的、审美的、有美感的", "ae")
        ]),
        new("avalanche 与 advantage · 雪崩骤增 vs 优势好处", [
            new("avalanche", "ava + lanche → 雪崩；突然大量涌来", "lan"),
            new("advantage", "advant（在前）+ -age → 优势、有利条件、好处", "van")
        ]),
        new("avenue 与 revenue · 林荫大道途径 vs 收入税收", [
            new("avenue", "a- + venue（来到）→ 林荫大道、大街；途径、方法", "a"),
            new("revenue", "re-（回来）+ venue → 回流资金 → 财政收入、营收", "re")
        ]),
        new("badge / budge / bulge · 徽章、挪动与鼓起", [
            new("badge", "b + adge → 徽章、证章、标志", "a"),
            new("budge", "b + udge → 稍微挪动、改变主意", "u"),
            new("bulge", "b + ulge → 膨胀、鼓起、塞满", "ul")
        ]),
        new("ballot / ballet / bullet · 选票、芭蕾与子弹", [
            new("ballot", "ball + ot → 投票、无记名选票｜古时投小球表决", "ot"),
            new("ballet", "ball + et → 芭蕾舞、芭蕾舞剧｜法语后缀 -et", "et"),
            new("bullet", "bull + et → 子弹、弹丸、项目符号", "ul")
        ]),
        new("b-ket 四兄弟 · 宴会、毛毯、括号与篮子", [
            new("banquet", "banq + uet → 宴会、盛宴", "nq"),
            new("blanket", "blank + et → 毛毯、毯子；全面覆盖的", "lank"),
            new("bracket", "brack + et → 括号、支架；档次区间", "rack"),
            new("basket", "bask + et → 篮子、筐、一篮", "sk")
        ]),
        new("barr- 四兄弟 · 贫瘠、木桶、障碍与男爵", [
            new("barren", "barr + en → 贫瘠的、不毛的、不育的", "en"),
            new("barrel", "barr + el → 木桶、枪管；一桶（石油）", "el"),
            new("barrier", "barr + ier → 障碍、栅栏、壁垒", "ier"),
            new("baron", "bar + on → 男爵、大亨、巨头", "on")
        ]),
        new("beckon 与 reckon · 招手示意 vs 估算认为", [
            new("beckon", "beck（点头招手）+ on → 招手示意、召唤、吸引", "b"),
            new("reckon", "reck（计算）+ on → 估计、计算、认为", "r")
        ]),
        new("-hold 四兄弟 · 看见、维护、扣留与门槛", [
            new("behold", "be- + hold → 看、看见、目睹（书面语）", "be"),
            new("uphold", "up-（举起撑住）+ hold → 支持、维护、维持（原判）", "up"),
            new("withhold", "with-（向后拉住）+ hold → 扣留、拒给、隐瞒", "with"),
            new("threshold", "thresh + hold → 门槛、开端、阈值、临界点", "thresh")
        ]),
        new("beneficial 与 benevolent · 有益的 vs 仁慈的", [
            new("beneficial", "bene（好）+ fic（做）→ 有益的、有利的", "fic"),
            new("benevolent", "bene（好）+ vol（意愿）→ 仁慈的、乐善好施的", "vol")
        ]),
        new("-tray 三兄弟 · 背叛、描绘与迷路偏离", [
            new("betray", "be- + tray（交出）→ 背叛、出卖、无意流露", "be"),
            new("portray", "por- + tray（画出）→ 描绘、刻画、饰演", "por"),
            new("stray", "str + ay → 走失、偏离、迷途的、零星的", "s")
        ]),
        new("-erage 四兄弟 · 饮料、杠杆影响力、平均与覆盖报道", [
            new("beverage", "bev（喝）+ -erage → 饮料、饮品（正式词）", "bev"),
            new("leverage", "lever（杠杆）+ -age → 杠杆作用、影响力；充分利用", "lev"),
            new("average", "av + erage → 平均的、普通的；平均数", "av"),
            new("coverage", "cover（覆盖报道）+ -age → 新闻报道、覆盖范围、保险范围", "cov")
        ]),
        new("bias 与 basis · 偏见倾向 vs 基础根据", [
            new("bias", "短词无 s 尾的 i → 偏见、偏心、偏差", "ia"),
            new("basis", "base（基础）的名词 → 基础、根据、基准", "asi")
        ]),
        new("bizarre 与 bazaar · 古怪离奇 vs 集市义卖", [
            new("bizarre", "单 a 双 rr + e → 古怪的、奇异的、离奇的", "i"),
            new("bazaar", "双 aa → （中东/东方）集市、市场、义卖场", "aa")
        ]),
        new("bla- 五兄弟 · 刀刃、烈火、责备、空白与爆炸", [
            new("blade", "bla + de → 刀片、刀刃、叶片、浆叶", "de"),
            new("blaze", "bla + ze → 烈火、火焰；熊熊燃烧、闪耀", "ze"),
            new("blame", "bla + me → 责备、归咎于；责任", "me"),
            new("blank", "bla + nk → 空白的、茫然的；空白处", "nk"),
            new("blast", "bla + st → 爆炸、疾风；爆破、严厉抨击", "st")
        ]),
        new("bleak / blink / block · 荒凉黯淡、眨眼与街区阻挡", [
            new("bleak", "bl + eak → 荒凉的、阴冷的、（前景）黯淡的", "eak"),
            new("blink", "bl + ink → 眨眼、闪烁；刹那间", "ink"),
            new("block", "bl + ock → 块、街区；阻塞、封锁", "ock")
        ]),
        new("bloat / float / gloat · 膨胀、漂浮与幸灾乐祸", [
            new("bloat", "bl + oat → 膨胀、发胀、臃肿", "b"),
            new("float", "fl + oat → 漂浮、浮动、提出（想法）", "f"),
            new("gloat", "gl + oat → 幸灾乐祸、得意洋洋地看", "g")
        ]),
        new("-oom 五兄弟 · 开花、阴郁、扫帚、新郎梳理与隐现织机", [
            new("bloom", "bl + oom → 开花、兴旺；花朵", "bl"),
            new("gloom", "gl + oom → 阴暗、忧郁、沮丧", "gl"),
            new("broom", "br + oom → 扫帚、扫把", "br"),
            new("groom", "gr + oom → 新郎；梳洗、照料、培养", "gr"),
            new("loom", "l + oom → 织布机；赫然耸现、迫近", "l")
        ]),
        new("-unt / -urt 四兄弟 · 钝直率、脱口而出、特技阻碍与咕噜", [
            new("blunt", "bl + unt → 钝的、直率的、生硬的；使变钝", "bl"),
            new("blurt", "bl + urt → 脱口而出、冲口说出（blurt out）", "urt"),
            new("stunt", "st + unt → 特技、噱头；阻碍生长", "st"),
            new("grunt", "gr + unt → （猪/人）呼噜声、咕哝声", "gr")
        ]),
        new("bondage 与 bandage · 奴役束缚 vs 绷带", [
            new("bondage", "bond（捆绑纽带）+ -age → 奴役、束缚", "o"),
            new("bandage", "band（带子）+ -age → 绷带；用绷带包扎", "a")
        ]),
        new("border / bother / brother · 边界、打扰烦恼与兄弟", [
            new("border", "bord + er → 边界、国界、边缘；毗邻", "ord"),
            new("bother", "both + er → 打扰、麻烦、费心", "oth"),
            new("brother", "br + other → 兄弟、同胞", "br")
        ]),
        new("-ough 五兄弟 · 大树枝、咳嗽、面团、粗糙与坚韧", [
            new("bough", "b + ough（读 /baʊ/）→ 大树枝、主枝", "b"),
            new("cough", "c + ough（读 /kɒf/）→ 咳嗽", "c"),
            new("dough", "d + ough（读 /dəʊ/）→ 生面团；钱（俚语）", "d"),
            new("rough", "r + ough（读 /rʌf/）→ 粗糙的、粗略的、艰难的", "r"),
            new("tough", "t + ough（读 /tʌf/）→ 坚韧的、棘手的、强硬的", "t")
        ]),
        new("bounce / pounce / ounce · 弹跳、猛扑与盎司", [
            new("bounce", "b + ounce → 弹起、反弹、恢复活力", "b"),
            new("pounce", "p + ounce → 猛扑、突然袭击、抓住机会挑刺", "p"),
            new("ounce", "最短 → 盎司（重量单位）；极少量", "o")
        ]),
        new("bounty 与 county · 赏金慷慨 vs 郡县", [
            new("bounty", "bount（丰富）+ y → 赏金、奖金、慷慨赠予", "b"),
            new("county", "count（伯爵管地）+ y → 郡、县", "c")
        ]),
        new("-rawl 五兄弟 · 争吵打斗、爬行、慢吞吞说话、涂鸦与蔓延", [
            new("brawl", "br + awl → 吵架、打斗、斗殴", "br"),
            new("crawl", "cr + awl → 爬行、匍匐、缓慢行进", "cr"),
            new("drawl", "dr + awl → 懒洋洋地拉长声调说话", "dr"),
            new("scrawl", "scr + awl → 潦草地写、乱涂乱画", "scr"),
            new("sprawl", "spr + awl → 摊开四肢坐卧、无序蔓延", "spr")
        ]),
        new("-ink 四兄弟 · 边缘、眨眼、收缩与眨眼示意", [
            new("brink", "br + ink → （悬崖/危机）边缘、关头", "br"),
            new("blink", "bl + ink → 眨眼、闪烁", "bl"),
            new("shrink", "shr + ink → 收缩、退缩", "shr"),
            new("wink", "w + ink → 眨一只眼（使眼色）", "w")
        ]),
        new("-isk / -isp 四兄弟 · 轻快、酥脆、搜身欢跃与搅拌疾驰", [
            new("brisk", "br + isk → 轻快的、敏捷的、清新的、兴隆的", "br"),
            new("crisp", "cr + isp → 酥脆的、爽快的、干脆利落的", "cr"),
            new("frisk", "fr + isk → 欢跃蹦跳；搜身检查", "fr"),
            new("whisk", "wh + isk → 搅拌器；急速带走、掸去", "wh")
        ]),
        new("-ttle 五兄弟 · 易碎、格格响、水壶、解决定居与穿梭班车", [
            new("brittle", "bri + ttle → 易碎的、脆弱的、冷淡的", "bri"),
            new("rattle", "ra + ttle → 发出咔嗒声、使惊慌；拨浪鼓", "ra"),
            new("kettle", "ke + ttle → 水壶、烧水壶", "ke"),
            new("settle", "se + ttle → 解决、定居、安顿、沉淀", "se"),
            new("shuttle", "shu + ttle → 航天飞机、班车、梭子；往返穿梭", "shu")
        ]),
        new("-oach 五兄弟 · 提出话题、教练客车、偷猎水煮、接近与责备", [
            new("broach", "br + oach → 提出（敏感话题）讨论；开启", "br"),
            new("coach", "c + oach → 教练、长途客车；辅导训练", "c"),
            new("poach", "p + oach → 偷猎、挖角；水煮（荷包蛋）", "p"),
            new("approach", "ap-（朝向）+ proach → 接近、着手处理；方法途径", "ap"),
            new("reproach", "re-（反）+ proach → 责备、指责、批评", "re")
        ]),
        new("bruise 与 cruise · 淤青擦伤 vs 巡航游轮", [
            new("bruise", "br + uise → 瘀伤、碰伤、擦伤；使受挫", "b"),
            new("cruise", "cr + uise → 乘船游览、巡航、匀速行驶", "c")
        ]),
        new("-utal / -ural 四兄弟 · 残暴、相互、中立与乡村", [
            new("brutal", "brut（野兽）+ -al → 残忍的、野蛮的、严酷的", "bru"),
            new("mutual", "mut（交换）+ -ual → 相互的、共同的", "mut"),
            new("neutral", "neutr（两边都不是）+ -al → 中立的、中性的、无倾向的", "neu"),
            new("rural", "rur（乡村）+ -al → 农村的、乡村的", "rur")
        ]),
        new("budget / gadget / midget · 预算、小器具与矮小者", [
            new("budget", "budg + et → 预算、经费；安排预算；经济实惠的", "bu"),
            new("gadget", "gadg + et → 小巧机械装置、小玩意、电子小工具", "ga"),
            new("midget", "midg + et → 极小的、微型的；侏儒", "mi")
        ]),
        new("buoy / bury / busy · 浮标鼓舞、埋葬与忙碌", [
            new("buoy", "bu + oy → 浮标、救生圈；使浮起、鼓舞", "oy"),
            new("bury", "bu + ry → 埋葬、掩埋、专心致志于", "ry"),
            new("busy", "bu + sy → 忙碌的、热闹的、占线的", "sy")
        ]),
        new("burglar 与 vulgar · 入室窃贼 vs 粗俗庸俗", [
            new("burglar", "burg（屋宅）+ lar → 入室盗窃犯、夜贼", "b"),
            new("vulgar", "vulg（大众粗鄙）+ ar → 粗俗的、庸俗的、下流的", "v")
        ]),
        new("-rrow 四兄弟 · 地洞挖掘、借入、悲伤与犁沟皱纹", [
            new("burrow", "bu + rrow → 洞穴、地洞；挖洞、钻进", "bu"),
            new("borrow", "bo + rrow → 借入、借用、借鉴", "bo"),
            new("sorrow", "so + rrow → 悲伤、悲痛、伤心事", "so"),
            new("furrow", "fu + rrow → 犁沟、车辙、深皱纹", "fu")
        ]),
        new("-stle / -scle 五兄弟 · 喧闹忙碌、催促奔忙、肌肉、沙沙声与扭打", [
            new("bustle", "bu + stle → 喧闹、熙熙攘攘、忙乱", "bu"),
            new("hustle", "hu + stle → 催促、奔波拼搏、推搡", "hu"),
            new("muscle", "mu + scle → 肌肉、体力、实力", "mu"),
            new("rustle", "ru + stle → （树叶/纸张）沙沙作响", "ru"),
            new("tussle", "tu + stle → 扭打、搏斗、激烈争斗", "tu")
        ]),
        new("caliber / calendar / cylinder · 口径才干、日历与圆柱体", [
            new("caliber", "cal + iber → 口径、才干、水准（英式 calibre）", "lib"),
            new("calendar", "cal + endar → 日历、日程表", "len"),
            new("cylinder", "cyl + inder → 圆柱体、气缸、圆筒", "cyl")
        ]),
        new("campaign / champagne / champion · 战役活动、香槟与冠军", [
            new("campaign", "camp（田野战场）+ aign → 战役、政治或宣传活动", "ca"),
            new("champagne", "法语香槟产区 → 香槟酒、香槟色", "ch"),
            new("champion", "champ + ion → 冠军、捍卫者；大力拥护", "ion")
        ]),
        new("canal / channel / panel / tunnel · 运河、频道海峡、面板小组与隧道", [
            new("canal", "can + al → 运河、水道、管道", "ca"),
            new("channel", "chann + el → 海峡、渠道、电视频道；引导", "ch"),
            new("panel", "pan + el → 面板、仪表盘、专家评议小组", "pa"),
            new("tunnel", "tunn + el → 隧道、地道；挖隧道", "tu")
        ]),
        new("candid / candle / candy · 坦率直白、蜡烛与糖果", [
            new("candid", "cand（白净亮堂）+ -id → 坦率的、直言不讳的、抓拍的", "id"),
            new("candle", "cand（发光）+ le → 蜡烛", "le"),
            new("candy", "cand + y → 糖果、蜜饯", "y")
        ]),
        new("canopy 与 colony · 天篷树冠 vs 殖民地群体", [
            new("canopy", "can + opy → 天篷、华盖、森林树冠层", "ca"),
            new("colony", "col + ony → 殖民地、（动植物）群落、侨民聚居区", "co")
        ]),
        new("caption / capture / caution · 图片说明、捕获与谨慎", [
            new("caption", "capt（标题头）+ ion → （图片/漫画）说明文字、字幕、标题", "ti"),
            new("capture", "capt（抓）+ ure → 捕获、俘获、拍摄、准确捕捉", "tu"),
            new("caution", "caut（小心）+ ion → 谨慎、警告", "au")
        ]),
        new("caravan / carnival / cardinal · 商队房车、狂欢节与红衣主教核心", [
            new("caravan", "cara + van → 沙漠商队、大篷车、旅行房车", "van"),
            new("carnival", "carn + ival → 狂欢节、嘉年华", "val"),
            new("cardinal", "card（枢纽）+ -inal → 基本的、首要的；红衣主教；基数", "nal")
        ]),
        new("carpet / carpenter / culprit · 地毯、木匠与罪魁祸首", [
            new("carpet", "carp + et → 地毯；铺地毯、覆盖", "pe"),
            new("carpenter", "carpent + er → 木匠、木工", "enter"),
            new("culprit", "culp（罪）+ rit → 罪犯、肇事者、罪魁祸首", "cu")
        ]),
        new("cat- 三兄弟 · 目录、类别与大灾难", [
            new("catalogue", "cata- + logue（清单）→ 目录、产品目录；编目", "log"),
            new("category", "cate + gory → 种类、类别、范畴", "gor"),
            new("catastrophe", "cata-（向下）+ strophe（转折）→ 突如其来的大灾难、惨败", "stroph")
        ]),
        new("-vity 四兄弟 · 空腔蛀牙、重力严肃、简短与轻率", [
            new("cavity", "cav（洞）+ -ity → 腔、洞、蛀牙龋洞", "ca"),
            new("gravity", "grav（重）+ -ity → 重力、地心引力；严重性、庄重", "gra"),
            new("brevity", "brev（短，同 brief）+ -ity → 简短、简洁、短暂", "bre"),
            new("levity", "lev（轻）+ -ity → 轻浮、轻率、不严肃", "le")
        ]),
        new("-ease 五兄弟 · 停止、折痕、油脂、租约与戏弄", [
            new("cease", "c + ease → 停止、终止、结束", "c"),
            new("crease", "cr + ease → 折痕、皱褶；弄皱", "cr"),
            new("grease", "gr + ease → 油脂、润滑脂；涂油", "gr"),
            new("lease", "l + ease → 租约、租期；出租、租用", "l"),
            new("tease", "t + ease → 戏弄、取笑、逗弄", "t")
        ]),
        new("celebrate / calibrate / collaborate · 庆祝、校准与合作", [
            new("celebrate", "celebr（著名庆典）+ -ate → 庆祝、庆贺、歌颂", "cel"),
            new("calibrate", "calibr（口径刻度）+ -ate → 校准、标定、精确调整", "cal"),
            new("collaborate", "col-（共同）+ labor（劳动）→ 合作、协作", "col")
        ]),
        new("ch-f 四兄弟 · 擦伤恼怒、谷壳无用物、主厨与首领主要", [
            new("chafe", "cha + fe → 擦痛、磨损；焦躁恼火", "afe"),
            new("chaff", "cha + ff → 谷壳、糠、无用之物；开玩笑", "aff"),
            new("chef", "法语 → 厨师长、主厨", "ef"),
            new("chief", "chi + ef → 首领、主管；主要的、首要的", "ief")
        ]),
        new("cha- 四兄弟 · 吟唱口号、图表、魅力与深渊鸿沟", [
            new("chant", "cha + nt → 圣歌、反复吟唱、齐声呼喊", "nt"),
            new("chart", "cha + rt → 图表、海图；绘制、记录追踪", "rt"),
            new("charm", "cha + rm → 魅力、护身符；迷住、吸引", "rm"),
            new("chasm", "cha + sm → 深渊、峡谷、巨大分歧鸿沟", "sm")
        ]),
        new("charter 与 chapter · 宪章包机 vs 章节时期", [
            new("charter", "chart（纸张契约）+ er → 宪章、特许状；包租（飞机/船）", "r"),
            new("chapter", "chapt + er → （书的）章、回；重要时期、分会", "p")
        ]),
        new("chronic 与 chronological · 慢性的长期的 vs 按时间顺序的", [
            new("chronic", "chron（时间）+ -ic → 慢性的、长期的、根深蒂固的", "ic"),
            new("chronological", "chron（时间）+ log（排列）→ 按时间先后顺序排列的", "logical")
        ]),
        new("civic / civil / civilian · 市政公民、民用礼貌与平民", [
            new("civic", "civ（城市公民）+ -ic → 城市的、市政的、公民的", "ic"),
            new("civil", "civ + -il → 公民的、民用的、国内的；有礼貌的", "il"),
            new("civilian", "civil + -ian → 平民、老百姓（相对军人/警察）", "ian")
        ]),
        new("-asp 四兄弟 · 紧握扣环、抓紧理解、倒吸气与锉刀刺耳声", [
            new("clasp", "cl + asp → 紧握、紧抱；扣环、搭扣", "cl"),
            new("grasp", "gr + asp → 紧抓、抓住；彻底理解、掌握", "gr"),
            new("gasp", "g + asp → 喘气、倒抽一口气", "g"),
            new("rasp", "r + asp → 粗锉刀；发出刺耳摩擦声", "r")
        ]),
        new("clause / cause / pause / applause · 从句条款、原因、暂停与掌声", [
            new("clause", "cl + ause → 条款、从句", "cl"),
            new("cause", "c + ause → 原因、事业；导致、引起", "c"),
            new("pause", "p + ause → 暂停、停顿", "p"),
            new("applause", "ap- + plause（拍手）→ 鼓掌、喝彩、赞许", "app")
        ]),
        new("-eave 四兄弟 · 劈开粘附、袖子、编织与猛力举起", [
            new("cleave", "cl + eave → 劈开、裂开；紧紧黏附、忠于", "cl"),
            new("sleeve", "sl + eeve → 袖子、唱片封套", "sl"),
            new("weave", "w + eave → 编织、织布、穿行", "w"),
            new("heave", "h + eave → 用力举起或拖拉、剧烈起伏、长叹", "h")
        ]),
        new("-ench 五兄弟 · 紧握咬紧、解渴熄灭、战壕、扳手与湿透", [
            new("clench", "cl + ench → 紧握（拳头）、咬紧（牙关）", "cl"),
            new("quench", "qu + ench → 解渴、扑灭（火）、抑制", "qu"),
            new("trench", "tr + ench → 战壕、沟渠、海沟", "tr"),
            new("wrench", "wr + ench → 扳手；猛扭、扭伤", "wr"),
            new("drench", "dr + ench → 使湿透、淋透", "dr")
        ]),
        new("climax 与 climate · 高潮顶点 vs 气候风气", [
            new("climax", "clim（梯子最高级）+ ax → 高潮、顶点、最精彩处", "ax"),
            new("climate", "clim + ate → 气候、风气、大环境", "ate")
        ]),
        new("cloak / croak / soak · 斗篷掩盖、蛙鸣沙哑与浸泡", [
            new("cloak", "cl + oak → 斗篷、披风；遮盖、掩饰", "cl"),
            new("croak", "cr + oak → （青蛙/乌鸦）呱呱叫、沙哑地说", "cr"),
            new("soak", "s + oak → 浸泡、湿透、吸收", "s")
        ]),
        new("-own 四兄弟 · 小丑、王冠、淹死与皱眉", [
            new("clown", "cl + own → 小丑、滑稽演员", "cl"),
            new("crown", "cr + own → 王冠、加冕、顶部", "cr"),
            new("drown", "dr + own → 溺死、淹没、盖过声音", "dr"),
            new("frown", "fr + own → 皱眉、蹙额表示不满", "fr")
        ]),
        new("coax 与 hoax · 哄劝 vs 骗局恶作剧", [
            new("coax", "c + oax → 耐心哄劝、巧言劝诱", "c"),
            new("hoax", "h + oax → 恶作剧、骗局、假消息", "h")
        ]),
        new("coerce 与 coarse · 强迫胁迫 vs 粗糙粗俗", [
            new("coerce", "co- + erce（关住逼迫）→ 强迫、胁迫、威逼", "er"),
            new("coarse", "co + arse → 粗糙的、粗俗的", "ar")
        ]),
        new("-herent 三兄弟 · 连贯一致、固有的与粘附拥护者", [
            new("coherent", "co-（一起）+ here（粘）→ 连贯的、条理清楚的、一致的", "co"),
            new("inherent", "in-（在里面）+ here → 固有的、内在的、与生俱来的", "in"),
            new("adherent", "ad-（粘附）+ here → 拥护者、追随者、信徒；黏附的", "ad")
        ]),
        new("collar / scholar / cellar · 衣领、学者与地窖", [
            new("collar", "coll（脖子）+ ar → 衣领、项圈；抓住衣领", "co"),
            new("scholar", "schol（学校）+ ar → 学者、奖学金获得者", "sch"),
            new("cellar", "cell（小室）+ ar → 地窖、酒窖、地下室", "ce")
        ]),
        new("combat / compact / impact / intact · 战斗、紧凑协议、冲击与完好无损", [
            new("combat", "com- + bat（打）→ 战斗、搏斗、对抗", "bat"),
            new("compact", "com- + pact（压紧/协议）→ 紧凑的、小巧的；契约", "com"),
            new("impact", "im- + pact（压撞）→ 撞击、冲击力、重大影响", "im"),
            new("intact", "in-（未）+ tact（触碰）→ 完好无损的、未受损伤的", "in")
        ]),
        new("comedy / remedy / tragedy · 喜剧、疗法补救与悲剧", [
            new("comedy", "com + edy → 喜剧、滑稽场面", "co"),
            new("remedy", "re- + med（医治）→ 药物、疗法、补救措施；纠正", "re"),
            new("tragedy", "trag + edy → 悲剧、惨案、不幸", "tra")
        ]),
        new("commodity / community / immunity · 商品、社区与免疫力", [
            new("commodity", "commod（便利货物）+ -ity → 商品、日用品、大宗商品", "od"),
            new("community", "commun（共同）+ -ity → 社区、共同体、界", "un"),
            new("immunity", "im-（免除）+ mun（负担）→ 免疫力、豁免权", "im")
        ]),
        new("-ute 四兄弟 · 通勤减刑、计算、争论与反驳", [
            new("commute", "com- + mute（交换改变）→ 每日通勤；减轻（刑罚）", "com"),
            new("compute", "com- + pute（算）→ 计算、估算（computer 的动词）", "p"),
            new("dispute", "dis-（分歧）+ pute → 争论、纠纷、质疑", "dis"),
            new("refute", "re-（反）+ fute（打）→ 驳斥、反驳、推翻", "ref")
        ]),
        new("companion / comparison / compassion · 同伴、比较与同情", [
            new("companion", "com-（同）+ pan（面包）→ 一起分面包的人 → 同伴、伴侣", "pan"),
            new("comparison", "compare（比较）+ -ison → 比较、对比、比喻", "par"),
            new("compassion", "com-（共同）+ pass（受苦）→ 感同身受 → 同情、怜悯", "pas")
        ]),
        new("compatible / comparable / capable / culpable · 兼容、可比、有能力与有罪责", [
            new("compatible", "com- + pat（相处）→ 兼容的、合得来的、并存不悖的", "pat"),
            new("comparable", "compare（比较）+ -able → 可比较的、类似的、比得上的", "par"),
            new("capable", "cap（抓拿能力）+ -able → 有能力的、能干的", "cap"),
            new("culpable", "culp（罪过）+ -able → 应受谴责的、有过失的", "culp")
        ]),
        new("pel（推）六兄弟 · 强迫、驱散、开除、推动、推进与击退", [
            new("compel", "com- + pel → 强迫、迫使", "com"),
            new("dispel", "dis-（散开）+ pel → 驱散、消除（疑虑/恐惧）", "dis"),
            new("expel", "ex-（向外）+ pel → 开除、驱逐、排出", "ex"),
            new("impel", "im-（向里推）+ pel → 推动、促使、逼迫", "im"),
            new("propel", "pro-（向前）+ pel → 推进、驱动、推动向前", "pro"),
            new("repel", "re-（推回）+ pel → 击退、排斥、使厌恶", "re")
        ]),
        new("competent / competitive / component / opponent · 胜任、竞争、组件与对手", [
            new("competent", "com- + pet（追求达到）→ 胜任的、有能力的、合格的", "t"),
            new("competitive", "compete（竞争）+ -itive → 竞争的、有竞争力的、好胜的", "itive"),
            new("component", "com- + pon（放）→ 组成部分、零件、成分", "pon"),
            new("opponent", "op-（对面）+ pon（站）→ 对手、反对者", "op")
        ]),
        new("compile / comply / imply / reply / supply · 汇编、遵守、暗示、回复与供应", [
            new("compile", "com- + pile（堆）→ 汇编、编纂、编译（代码）", "pile"),
            new("comply", "com- + ply（折服）→ 遵守、服从（comply with）", "comp"),
            new("imply", "im-（折在里面）+ ply → 暗示、暗指、意味着", "im"),
            new("reply", "re-（回）+ ply → 回答、答复", "re"),
            new("supply", "sup-（补足）+ ply → 供应、供给；补给品", "sup")
        ]),
        new("complacent / compliant / complaint · 自满、顺从与抱怨", [
            new("complacent", "com- + plac（取悦）→ 自满的、沾沾自喜的、掉以轻心的", "ace"),
            new("compliant", "comply（服从）+ -ant → 顺从的、合规的、符合标准的", "ian"),
            new("complaint", "complain（抱怨）+ t → 抱怨、投诉、不满", "ain")
        ]),
        new("complex / perplex / reflex · 复杂、困惑与反射反应", [
            new("complex", "com-（一起）+ plex（折叠）→ 复杂的；综合体、情结", "com"),
            new("perplex", "per-（彻底）+ plex（缠绕）→ 使困惑、使费解", "per"),
            new("reflex", "re-（折回）+ flex（弯曲）→ 反射动作、本能反应", "re")
        ]),
        new("plicate（折叠）四兄弟 · 使复杂、牵连、复制与精准复现", [
            new("complicate", "com- + plicate → 使复杂化、使难懂", "com"),
            new("implicate", "im-（卷进去）+ plicate → 牵连、涉及（罪案）、暗示", "im"),
            new("duplicate", "du-（二）+ plicate → 复制、重复；副本、完全相同的", "du"),
            new("replicate", "re-（再）+ plicate → 复制、重做、复现（实验结果）", "re")
        ]),
        new("port（搬运）六兄弟 · 驱逐出境、出口、进口、声称、报告与运输", [
            new("deport", "de-（离开）+ port → 驱逐出境、遣返", "de"),
            new("export", "ex-（向外）+ port → 出口、输出", "ex"),
            new("import", "im-（向内）+ port → 进口、输入、重要意义", "im"),
            new("purport", "pur- + port → 声称、标榜；主旨、要旨", "pur"),
            new("report", "re-（带回）+ port → 报告、报道、举报", "re"),
            new("transport", "trans-（跨越）+ port → 运输、运送、交通工具", "trans")
        ]),
        new("concave 与 convex · 凹的 vs 凸的", [
            new("concave", "con- + cave（洞穴向里凹）→ 凹的、凹面的", "cave"),
            new("convex", "con- + vex（拱起突出）→ 凸的、凸面的", "vex")
        ]),
        new("conceal / congeal / reveal · 隐藏、凝结与揭示", [
            new("conceal", "con- + ceal（盖住）→ 隐藏、隐瞒、掩盖", "ce"),
            new("congeal", "con- + geal（凝胶 gel）→ 凝结、凝固、冻结", "ge"),
            new("reveal", "re-（揭开）+ veal（面纱）→ 揭示、揭露、展现", "re")
        ]),
        new("conceit / concept / deceit / receipt · 自负、概念、欺骗与收据", [
            new("conceit", "con- + ceit → 自负、自大、奇想", "con"),
            new("concept", "con- + cept（脑中抓住）→ 概念、观念、想法", "cept"),
            new("deceit", "deceive 的名词 → 欺骗、诡计、谎言", "de"),
            new("receipt", "receive 的名词 → 收据、发票、收到", "re")
        ]),
        new("cord（心弦）四兄弟 · 和谐、不和、一致协议与记录", [
            new("concord", "con-（同心）+ cord → 和谐、一致、和睦", "con"),
            new("discord", "dis-（离心）+ cord → 不和、纷争、刺耳不协和音", "dis"),
            new("accord", "ac-（心贴心）+ cord → 一致、符合、协议；给予", "ac"),
            new("record", "re-（重新记在心里）+ cord → 记录、唱片、最高纪录", "re")
        ]),
        new("condense / dispense / immense / incense · 浓缩、分发免除、巨大与熏香激怒", [
            new("condense", "con- + dense（密）→ 浓缩、凝结、精简", "con"),
            new("dispense", "dis-（分开）+ pense（称量）→ 分发、配药；免除（dispense with）", "dis"),
            new("immense", "im-（不）+ mense（测量）→ 极大到无法衡量 → 巨大的、广大的", "im"),
            new("incense", "in- + cense（燃烧）→ 香、熏香；使勃然大怒", "in")
        ]),
        new("condole / console / control · 吊唁、安慰与控制", [
            new("condole", "con- + dole（悲痛）→ 吊唁、慰问（condolence 的动词）", "dol"),
            new("console", "con- + sole（安抚）→ 安慰、抚慰；控制台、游戏机", "sol"),
            new("control", "contr + ol → 控制、掌管、抑制", "tr")
        ]),
        new("fer（带来）七兄弟 · 商议授予、推迟、推断、提供、偏爱、提及与转移", [
            new("confer", "con-（一起）+ fer → 商议、磋商；授予（学位/荣誉）", "con"),
            new("defer", "de-（放后）+ fer → 推迟、延期；遵从（defer to）", "de"),
            new("infer", "in-（往里推出）+ fer → 推断、推论、暗示", "in"),
            new("offer", "of-（送到面前）+ fer → 提供、主动提出；报价", "of"),
            new("prefer", "pre-（摆在前面）+ fer → 更喜欢、宁愿", "pre"),
            new("refer", "re-（指向回溯）+ fer → 提及、参考、转交", "re"),
            new("transfer", "trans-（跨过去）+ fer → 转移、调动、转账、换乘", "trans")
        ]),
        new("confine / define / refine · 限制、定义与提炼改进", [
            new("confine", "con- + fine（界限）→ 限制、局限于、禁闭", "con"),
            new("define", "de- + fine（划清边界）→ 下定义、界定、阐明", "de"),
            new("refine", "re-（再）+ fine（精致）→ 精炼、提纯、改进完善", "re")
        ]),
        new("confront 与 comfort · 迎面直面 vs 安慰舒适", [
            new("confront", "con- + front（正面）→ 面对、直面、与……对峙", "fr"),
            new("comfort", "com- + fort（力量支撑）→ 安慰、慰藉、舒适", "fo")
        ]),
        new("congenial 与 congenital · 志趣相投的 vs 先天的", [
            new("congenial", "con- + gen（性情相合）+ -ial → 意气相投的、宜人的", "ial"),
            new("congenital", "con- + genit（出生）+ -al → 先天的、天生的（常指疾病/特质）", "ital")
        ]),
        new("connote 与 denote · 隐含言外之意 vs 字面明确指代", [
            new("connote", "con-（附带）+ note → 含蓄表达、隐含、带有……联想意义", "con"),
            new("denote", "de-（明确标出）+ note → 表示、指代、意为", "de")
        ]),
        new("conquer 与 concur · 征服攻克 vs 同意一致", [
            new("conquer", "con- + quer（求取攻占）→ 征服、攻克、战胜", "qu"),
            new("concur", "con-（共同）+ cur（跑）→ 跑到一起 → 意见一致、同时发生", "cu")
        ]),
        new("consecutive 与 executive · 连续不断的 vs 行政高管", [
            new("consecutive", "con-（连着）+ secut（跟随）→ 连续的、连贯的（three consecutive days）", "con"),
            new("executive", "ex- + secut（执行到底）→ 行政的、执行的；企业高管", "ex")
        ]),
        new("sist（站立）七兄弟 · 组成、协助、停止、存在、坚持、执着与抵抗", [
            new("consist", "con-（站一起）+ sist → 由……组成、在于", "con"),
            new("assist", "as-（站在身旁）+ sist → 协助、帮助", "as"),
            new("desist", "de-（站开停手）+ sist → 停止、中止（正式）", "de"),
            new("exist", "ex-（站出来）+ sist → 存在、生存", "ex"),
            new("insist", "in-（坚定站住）+ sist → 坚持要求、坚决认为", "in"),
            new("persist", "per-（一直站下去）+ sist → 坚持不懈、持续存在", "per"),
            new("resist", "re-（反着站顶住）+ sist → 抵抗、抵制、忍住", "re")
        ]),
        new("consonant / resonant / dissonant · 辅音一致、洪亮共鸣与刺耳不和谐", [
            new("consonant", "con-（同）+ son（声音）→ 辅音；一致的、协调的", "con"),
            new("resonant", "re-（回响）+ son → 洪亮的、有共鸣的、引人共情的", "re"),
            new("dissonant", "dis-（分歧）+ son → 不和谐的、刺耳的、不一致的", "dis")
        ]),
        new("conspicuous / suspicious / perspicuous · 显眼突出、怀疑可疑与清晰明了", [
            new("conspicuous", "con- + spic（看）→ 一眼看见 → 显著的、引人注目的", "con"),
            new("suspicious", "sus-（暗中偷看）+ pic → 怀疑的、可疑的", "sus"),
            new("perspicuous", "per-（看透）+ spic → 清晰易懂的、明晰的", "per")
        ]),
        new("stitute（设立站立）四兄弟 · 构成、赤贫、学院设立与替代", [
            new("constitute", "con-（共同建立）+ stitute → 构成、组成、设立", "con"),
            new("destitute", "de-（脱离支撑）+ stitute → 贫困潦倒的、一无所有的", "de"),
            new("institute", "in-（立起来）+ stitute → 研究所、学院；建立、实行", "in"),
            new("substitute", "sub-（顶在下面替补）+ stitute → 代替、替代品", "sub")
        ]),
        new("constrain / restrain / abstain · 强迫限制、抑制克制与戒除弃权", [
            new("constrain", "con- + strain（拉紧）→ 限制、约束、迫使", "con"),
            new("restrain", "re-（向后拉住）+ strain → 抑制、制止、克制", "re"),
            new("abstain", "ab-（远离）+ stain（拿住）→ 戒除、节制、投弃权票", "ab")
        ]),
        new("strict（拉紧）四兄弟 · 收缩、限制、地区与严格", [
            new("constrict", "con-（向内勒紧）+ strict → 压缩、收缩、束缚", "con"),
            new("restrict", "re-（拉回）+ strict → 限制、限定、约束", "re"),
            new("district", "dis- + strict（划界管辖）→ 地区、行政区、区域", "di"),
            new("strict", "最短 → 严格的、严厉的、精确的", "s")
        ]),
        new("struct（建造）四兄弟 · 建造、破坏、指导与阻塞", [
            new("construct", "con-（合建）+ struct → 建造、构建；构想", "con"),
            new("destruct", "de-（向下拆）+ struct → 破坏、自毁", "de"),
            new("instruct", "in-（在心里建知识）+ struct → 指导、教授、命令", "in"),
            new("obstruct", "ob-（迎面垒堵）+ struct → 阻塞、妨碍、阻挠", "ob")
        ]),
        new("contemporary 与 temporary · 当代同时代 vs 暂时的", [
            new("contemporary", "con-（共同）+ tempor（时间）→ 当代的、同时代的；同代人", "con"),
            new("temporary", "tempor（时间）+ -ary → 暂时的、临时的", "temp")
        ]),
        new("contour / detour / tour · 轮廓等高线、绕行与游览", [
            new("contour", "con- + tour（绕圈转）→ 轮廓、外形、等高线", "con"),
            new("detour", "de-（偏离）+ tour → 绕道、迂回路线", "de"),
            new("tour", "tour（转一圈）→ 旅游、巡回演出、参观", "t")
        ]),
        new("dict（说）六兄弟 · 反驳、口述命令、法令、起诉、预测与裁决", [
            new("contradict", "contra-（反）+ dict → 反驳、与……矛盾", "contra"),
            new("dictate", "dict + -ate → 口述、听写；发号施令、支配", "dic"),
            new("edict", "e-（发出）+ dict → 法令、布告、敕令", "e"),
            new("indict", "in- + dict（读出罪状）→ 正式起诉、控告", "in"),
            new("predict", "pre-（提前）+ dict → 预测、预言、预报", "pre"),
            new("verdict", "ver（真实）+ dict → （陪审团）裁决、定论", "ver")
        ]),
        new("contrive / revive / survive · 设法谋划、复苏与幸存", [
            new("contrive", "con- + trive → 设法做到、图谋、精巧设计", "con"),
            new("revive", "re-（重新）+ vive（活）→ 苏醒、复兴、恢复生机", "re"),
            new("survive", "sur-（越过劫难）+ vive（活）→ 幸存、熬过、比……活得长", "sur")
        ]),
        new("vene / vent（来）五兄弟 · 召集、介入、阻止、发明与到来", [
            new("convene", "con-（聚来）+ vene → 召集、召开（会议）", "con"),
            new("intervene", "inter-（在中间进来）+ vene → 干预、介入、调停", "inter"),
            new("prevent", "pre-（抢先到前面挡住）+ vent → 阻止、预防、妨碍", "pre"),
            new("invent", "in-（走进发现）+ vent → 发明、创造、编造", "in"),
            new("advent", "ad-（来到）+ vent → 出现、到来（尤指重要事物）", "ad")
        ]),
        new("-verge / -merge 六兄弟 · 汇合、分歧、浮现、合并、淹没与边缘", [
            new("converge", "con-（合到一起）+ verge → 汇集、趋同、收敛", "con"),
            new("diverge", "di-（分开）+ verge → 分岔、产生分歧、偏离", "di"),
            new("emerge", "e-（出来）+ merge → 浮现、出现、暴露", "e"),
            new("merge", "merge（融入）→ 合并、融合、并入", "m"),
            new("submerge", "sub-（到下面）+ merge → 浸没、淹没、潜入水下", "sub"),
            new("verge", "verge → 边缘、边沿（on the verge of 濒临）", "v")
        ]),
        new("covert 与 overt · 秘密隐蔽的 vs 公开明显的", [
            new("covert", "cover（盖住）+ t → 秘密的、隐蔽的、暗中的", "c"),
            new("overt", "open 的同源词 → 公开的、明显的、公然的", "o")
        ]),
        new("convict / evict / depict · 定罪囚犯、驱逐赶出与描绘", [
            new("convict", "con- + vict（征服）→ 宣判有罪；罪犯", "con"),
            new("evict", "e-（出）+ vict → （依法）驱逐、赶出（房客）", "e"),
            new("depict", "de- + pict（画，同 picture）→ 描绘、刻画、描写", "de")
        ]),
        new("-oy 四兄弟 · 护航车队、特使、合金与诱饵", [
            new("convoy", "con- + voy（路）→ 护航舰队、车队；护送", "con"),
            new("envoy", "en- + voy（派上路）→ 使节、特使、全权代表", "en"),
            new("alloy", "al- + loy（混合）→ 合金；使成合金", "al"),
            new("decoy", "de- + coy → 诱饵、圈套；诱骗", "de")
        ]),
        new("-ious 四兄弟 · 丰富的、好奇的、狂怒的与伪造的", [
            new("copious", "cop（丰富）+ -ious → 大量的、丰富的、详尽的", "co"),
            new("curious", "cur（关心）+ -ious → 好奇的、求知欲强的、奇特的", "cu"),
            new("furious", "fury（狂怒）+ -ious → 狂怒的、激烈的", "fu"),
            new("spurious", "spur + -ious → 虚假的、伪造的、站不住脚的", "sp")
        ]),
        new("cordial / cardinal / crucial · 热忱友好、核心首要与至关重要", [
            new("cordial", "cord（心）+ -ial → 热忱的、衷心的、友好的", "cor"),
            new("cardinal", "card（枢纽）+ -inal → 最重要的、基本的；红衣主教", "car"),
            new("crucial", "cruc（十字路口）+ -ial → 至关重要的、决定性的", "cru")
        ]),
        new("correlate / collaborate / corroborate · 关联、协作与确证", [
            new("correlate", "cor- + relate（联系）→ 相互关联、相关", "rel"),
            new("collaborate", "col- + labor（劳动）→ 合作、协作", "lab"),
            new("corroborate", "cor- + robor（强固）→ 确证、证实（证据/说法）", "rob")
        ]),
        new("-ode 四兄弟 · 腐蚀、侵蚀、爆炸与内爆塌陷", [
            new("corrode", "cor- + rode（啃咬）→ （化学）腐蚀、锈蚀、侵蚀", "cor"),
            new("erode", "e-（向外）+ rode（啃）→ （风雨/海水）侵蚀、削弱", "e"),
            new("explode", "ex-（向外）+ plode（炸裂）→ 爆炸、爆发、激增", "ex"),
            new("implode", "im-（向内）+ plode → 内爆、向内坍塌、突然崩溃", "im")
        ]),
        new("rupt（破裂）六兄弟 · 腐败、突然、破产、扰乱、喷发与打断", [
            new("corrupt", "cor- + rupt → 腐败的、贪污的；腐蚀、使损坏", "cor"),
            new("abrupt", "ab-（断然）+ rupt → 突然的、唐突的、陡峭的", "ab"),
            new("bankrupt", "bank（柜台）+ rupt（砸断）→ 破产的、彻底枯竭的", "bank"),
            new("disrupt", "dis-（散乱）+ rupt → 扰乱、中断、颠覆", "dis"),
            new("erupt", "e-（向外）+ rupt → （火山）喷发、（情绪/危机）爆发", "e"),
            new("interrupt", "inter-（中间插断）+ rupt → 打断、中断", "inter")
        ]),
        new("cosmic / comic / cosmetic · 宇宙的、喜剧的与化妆品表面", [
            new("cosmic", "cosm（宇宙）+ -ic → 宇宙的、无比宏大的", "sm"),
            new("comic", "com（喜剧）+ -ic → 喜剧的、滑稽的；连环漫画", "m"),
            new("cosmetic", "cosmet（修饰）+ -ic → 化妆品的；表面修饰的、治标不治本的", "met")
        ]),
        new("covenant / convenient / convent · 契约盟约、方便与修道院", [
            new("covenant", "co- + ven（聚到一起立约）→ 契约、盟约、公约", "cov"),
            new("convenient", "con- + ven（凑手到来）→ 方便的、便利的、近便的", "conv"),
            new("convent", "con- + vent（修女聚居）→ 女修道院", "nt")
        ]),
        new("covet / cover / hover · 垂涎贪图、覆盖与盘旋徘徊", [
            new("covet", "cov + et → 垂涎、贪图、觊觎（他人之物）", "et"),
            new("cover", "cov + er → 覆盖、掩护、报道、涵盖", "er"),
            new("hover", "hov + er → 盘旋、悬停、徘徊", "h")
        ]),
        new("-aft 五兄弟 · 工艺船只、草稿、嫁接贪污、木筏与竖井箭杆", [
            new("craft", "cr + aft → 工艺、手艺、船只/飞行器；精心制作", "cr"),
            new("draft", "dr + aft → 草稿、汇票、征兵；起草", "dr"),
            new("graft", "gr + aft → 嫁接、移植；受贿贪污", "gr"),
            new("raft", "r + aft → 木筏、橡皮艇、大量", "r"),
            new("shaft", "sh + aft → 竖井、轴杆、箭杆、一束光", "sh")
        ]),
        new("crane / crate / craze · 鹤起重机、板条箱与狂热", [
            new("crane", "cra + ne → 鹤、起重机、吊车；伸长脖子看", "ne"),
            new("crate", "cra + te → 板条箱、大木箱", "te"),
            new("craze", "cra + ze → 狂热、风靡一时的时尚", "ze")
        ]),
        new("-eak 六兄弟 · 吱嘎声、怪人、泄漏、山峰、潜行与造成破坏", [
            new("creak", "cr + eak → 发出吱嘎声、咯吱响", "cr"),
            new("freak", "fr + eak → 怪人、反常现象、狂热迷", "fr"),
            new("leak", "l + eak → 漏水、泄漏、泄密", "l"),
            new("peak", "p + eak → 山峰、顶峰、高峰期", "p"),
            new("sneak", "sn + eak → 偷偷溜走、潜行、鬼鬼祟祟", "sn"),
            new("wreak", "wr + eak → 造成（巨大破坏）、发泄（报复）", "wr")
        ]),
        new("-eed 五兄弟 · 信条、贪婪、留心、芦苇与杂草", [
            new("creed", "cr + eed → 信条、教义、信念", "cr"),
            new("greed", "gr + eed → 贪婪、贪心", "gr"),
            new("heed", "h + eed → 注意、留心、听从（pay heed to）", "h"),
            new("reed", "r + eed → 芦苇、簧片", "r"),
            new("weed", "w + eed → 杂草、野草；除草、清除", "w")
        ]),
        new("-inge 五兄弟 · 畏缩尴尬、边缘流苏、铰链关键、烧焦与微染刺痛", [
            new("cringe", "cr + inge → 畏缩、局促不安、尴尬脚趾抠地", "cr"),
            new("fringe", "fr + inge → 边缘、刘海、流苏；非主流的", "fr"),
            new("hinge", "h + inge → 铰链、合页；取决于（hinge on）", "h"),
            new("singe", "s + inge → 轻微烧焦、烤焦", "s"),
            new("tinge", "t + inge → 淡色调、些许气息；微染", "t")
        ]),
        new("-inkle 四兄弟 · 褶皱沙沙、洒水撒、闪烁与皱纹", [
            new("crinkle", "cr + inkle → 起皱、褶皱、沙沙作响", "cr"),
            new("sprinkle", "spr + inkle → 洒、撒、下毛毛雨", "spr"),
            new("twinkle", "tw + inkle → 眨眼、闪烁发光", "tw"),
            new("wrinkle", "wr + inkle → 皱纹、褶皱；起皱", "wr")
        ]),
        new("cripple / ripple / triple · 严重削弱残废、涟漪与三倍", [
            new("cripple", "cr + ipple → 使残废、严重削弱、使瘫痪", "cr"),
            new("ripple", "r + ipple → 涟漪、波纹、连锁反应", "r"),
            new("triple", "tri（三）+ ple → 三倍的、三方的；增至三倍", "tr")
        ]),
        new("-ouch 五兄弟 · 蹲伏、沙发、小袋、懒散坐姿与担保", [
            new("crouch", "cr + ouch → 蹲伏、蜷缩、弯腰", "cr"),
            new("couch", "c + ouch → 长沙发；以某种措辞表达", "c"),
            new("pouch", "p + ouch → 小袋、育儿袋、囊", "p"),
            new("slouch", "sl + ouch → 弯腰驼背、无精打采地坐卧", "sl"),
            new("vouch", "v + ouch → 担保、证明属实（vouch for）", "v")
        ]),
        new("-urb / -erb 五兄弟 · 抑制路缘、草药、郊区、使不安与打扰", [
            new("curb", "c + urb → 控制、抑制；路缘石", "c"),
            new("herb", "h + erb → 香草、草本植物、草药", "h"),
            new("suburb", "sub-（城下周边）+ urb（城市）→ 郊区、城郊", "sub"),
            new("perturb", "per- + turb（搅乱）→ 使不安、使心烦意乱、扰动", "per"),
            new("disturb", "dis- + turb → 打扰、干扰、使焦虑", "dis")
        ]),
        new("-tain 五兄弟 · 窗帘、确信、喷泉、山脉与船长队长", [
            new("curtain", "cur + tain → 窗帘、幕布、帷幕", "cur"),
            new("certain", "cer + tain → 确定的、肯定的、某个", "cer"),
            new("fountain", "foun + tain → 喷泉、泉水、源泉", "foun"),
            new("mountain", "moun + tain → 山、山脉、大量", "moun"),
            new("captain", "cap（头）+ tain → 船长、机长、队长、上尉", "cap")
        ]),
        new("-nic / -mic 五兄弟 · 愤世嫉俗、诊所、模仿、恐慌与风景优美", [
            new("cynic", "cyn + ic → 愤世嫉俗者、犬儒主义者", "cy"),
            new("clinic", "clin（病床）+ ic → 诊所、门诊部、临床讲习班", "cl"),
            new("mimic", "mim（模仿）+ ic → 模仿、学样；善于模仿的人", "mi"),
            new("panic", "pan（牧神制造惊恐）+ ic → 恐慌、惊慌失措", "pa"),
            new("scenic", "scene（风景）+ ic → 风景优美的、舞台布景的", "sc")
        ]),
        new("同根 pos / posit（放置）· 前缀换一个，意思全变", [
            new("deposit", "de（向下）+ posit（放）→ 放下去 → 存款、押金、沉积", "de"),
            new("disposition", "dis（分开）+ posit（放）+ ion → 分开安放各种性子 → 性情、倾向；处置安排", "dis"),
            new("deposition", "de（向下）+ posit（放）+ ion → 放下来的东西 → 沉积物；（法庭）书面证词；罢免", "ion"),
            new("disposal", "dis（分开）+ pos（放）+ al → 分开放掉 → 处理、清除；（可）支配", "al"),
            new("dispose", "dis（分开）+ pose（放）→ 分开放好 → 处理、处置（dispose of 丢掉）", "pose"),
            new("depose", "de（向下）+ pose（放）→ 从位子上放下来 → 罢免、废黜", "de")
        ]),
        new("同根 pos / posit（放置）· com- / ex- / im- 三兄弟", [
            new("compose", "com（一起）+ pose（放）→ 放到一起 → 组成；创作（乐曲）；使镇静", "com"),
            new("composition", "com（一起）+ posit + ion → 放在一起的成品 → 作文、作曲；构成、成分", "com"),
            new("composure", "compose（使镇静）+ ure → 镇定、沉着", "ure"),
            new("expose", "ex（向外）+ pose（放）→ 放到外面 → 暴露、揭露、使接触", "ex"),
            new("exposure", "expose + ure → 暴露、揭露；曝光", "ex"),
            new("exposition", "ex（向外）+ posit + ion → 把道理摆出来 → 阐述、说明；博览会", "ex"),
            new("impose", "im（向里）+ pose（放）→ 硬放进去 → 强加、征（税）", "im"),
            new("imposition", "impose + ition → 强加、征税；（不合理的）负担", "im")
        ]),
        new("同根 pos（放置）· op- / pro- / sup- 分清立场", [
            new("oppose", "op（相反）+ pose（放）→ 放到对面 → 反对", "op"),
            new("opposite", "op（相反）+ posite（放）→ 放在对面的 → 相反的、对面的", "op"),
            new("opposition", "oppose + ition → 反对；反对派、对手", "op"),
            new("propose", "pro（向前）+ pose（放）→ 放到前面供讨论 → 提议、求婚", "pro"),
            new("proposition", "pro + posit + ion → 提出的主张 → 命题、提议、主张", "pro"),
            new("purpose", "pur（= pro 向前）+ pose → 放在前方的目标 → 目的、意图", "pur"),
            new("suppose", "sup（在下）+ pose（放）→ 放在下面作前提 → 假设、认为", "sup")
        ]),
        new("con- / im- / ex- + plic / plicit（折叠）· 含蓄还是明确", [
            new("explicit", "ex（向外）+ plicit（折）→ 折痕展开摆在外面 → 明确的、清楚的", "ex"),
            new("implicit", "im（向里）+ plicit（折）→ 折在里面不说破 → 含蓄的、暗示的", "im"),
            new("elicit", "e（出）+ licit → 引出、诱出（回答、反应）", "e"),
            new("illicit", "il（不）+ licit（合法的）→ 不合法的、违禁的", "il"),
            new("complicit", "com（一起）+ plicit → 卷在一起 → 同谋的、有牵连的", "com")
        ]),
        new("-cede / -ceed（走）· 前缀定方向", [
            new("precede", "pre（在前）+ cede（走）→ 走在前面 → 在…之前、先于", "pre"),
            new("proceed", "pro（向前）+ ceed（走）→ 继续往前走 → 继续进行、前进", "pro"),
            new("recede", "re（向后）+ cede（走）→ 往后退 → 后退、减弱", "re"),
            new("exceed", "ex（超出）+ ceed（走）→ 走出界限 → 超过、超出", "ex"),
            new("succeed", "suc（在下 → 接着）+ ceed（走）→ 接着走下去 → 成功；继承", "suc"),
            new("concede", "con（共同）+ cede（让步走）→ 让步、承认", "con")
        ]),
        new("-voke（叫喊）· 唤起、援引、激怒与撤销", [
            new("evoke", "e（出）+ voke（叫）→ 叫出来 → 唤起（回忆、感情）", "e"),
            new("invoke", "in（向里）+ voke（叫）→ 向神灵呼求 → 援引（法律）、调用", "in"),
            new("provoke", "pro（向前）+ voke（叫）→ 冲着人叫喊 → 激怒、引起", "pro"),
            new("revoke", "re（回）+ voke（叫）→ 叫回来 → 撤销、废除", "re")
        ]),
        new("-tend（伸展）· 打算、争论、假装与出席", [
            new("intend", "in（向里）+ tend（伸）→ 心思伸向 → 打算、意图", "in"),
            new("contend", "con（共同）+ tend（伸）→ 一起伸手抢 → 竞争；主张、争辩", "con"),
            new("pretend", "pre（在前）+ tend（伸）→ 伸在前面挡着 → 假装", "pre"),
            new("attend", "at（向）+ tend（伸）→ 把注意伸过去 → 出席；照料", "at"),
            new("extend", "ex（向外）+ tend（伸）→ 往外伸 → 延长、扩展", "ex")
        ]),
        new("-lude（玩、演）· 暗指、逃避、欺骗与串通", [
            new("allude", "al（向）+ lude（玩）→ 绕着说 → 暗指、影射", "al"),
            new("elude", "e（出）+ lude（玩）→ 玩着溜出去 → 躲避、使困惑", "e"),
            new("delude", "de（坏）+ lude（玩）→ 耍弄人 → 欺骗、哄骗", "de"),
            new("collude", "col（一起）+ lude（玩）→ 一起玩把戏 → 串通、勾结", "col"),
            new("prelude", "pre（在前）+ lude（演奏）→ 前奏、序幕", "pre")
        ]),
        new("-vade（走）· 侵入、逃避与弥漫", [
            new("invade", "in（向里）+ vade（走）→ 闯进去 → 侵略、侵入", "in"),
            new("evade", "e（出）+ vade（走）→ 走开 → 逃避、规避", "e"),
            new("pervade", "per（遍及）+ vade（走）→ 走遍各处 → 弥漫、遍及", "per")
        ]),
        new("-vise（看）· 设计、修改、建议与监督", [
            new("devise", "de（加强）+ vise（看）→ 仔细看着构想 → 设计、发明（动词，以 s 结尾）", "de"),
            new("revise", "re（再）+ vise（看）→ 再看一遍 → 修改、复习", "re"),
            new("advise", "ad（向）+ vise（看）→ 帮人看路 → 建议、劝告（动词用 s）", "ad"),
            new("supervise", "super（在上）+ vise（看）→ 在上面看着 → 监督、管理", "super")
        ]),
        new("-sist（站）· 坚持、一致、强调与抵抗", [
            new("persistent", "per（始终）+ sist（站）→ 一直站着不走 → 坚持不懈的；持续的", "per"),
            new("consistent", "con（一起）+ sist（站）→ 站在一起 → 一致的、始终如一的", "con"),
            new("insistent", "in（在上）+ sist（站）→ 站定不让 → 坚持的、执意的", "in"),
            new("resistant", "re（反）+ sist（站）→ 反着站 → 抵抗的、有抵抗力的", "re")
        ]),
        new("-stinct（刺、标记）· 明显、灭绝与本能", [
            new("distinct", "di（分开）+ stinct（标记）→ 标记分开 → 明显的、截然不同的", "di"),
            new("distinctive", "distinct + ive → 有特色的、与众不同的", "ive"),
            new("extinct", "ex（出）+ (s)tinct（熄灭）→ 灭绝的；（火山）熄灭的", "ex"),
            new("instinct", "in（在里）+ stinct（刺激）→ 内在的冲动 → 本能、直觉", "in")
        ]),
        new("-spect（看）· 前景、视角、回顾与尊重", [
            new("prospect", "pro（向前）+ spect（看）→ 往前看 → 前景、可能性", "pro"),
            new("prospective", "prospect + ive → 预期的、未来的、潜在的", "pro"),
            new("perspective", "per（透过）+ spect（看）→ 透过去看 → 视角、观点；透视", "per"),
            new("retrospect", "retro（向后）+ spect（看）→ 回顾、回想", "retro"),
            new("inspect", "in（向里）+ spect（看）→ 往里看 → 检查、视察", "in")
        ]),
        new("-pend / -pense（悬挂、称量）· 分配、暂停与花费", [
            new("dispense", "dis（分开）+ pense（称量）→ 分称出去 → 分配、发放（药）；dispense with 免除", "dis"),
            new("suspense", "sus（在下）+ pense（悬挂）→ 悬着 → 悬念、紧张感", "sus"),
            new("expense", "ex（出）+ pense（称量付钱）→ 花费、费用", "ex"),
            new("suspend", "sus（在下）+ pend（悬挂）→ 挂起来 → 暂停、悬挂；停职", "pend"),
            new("expend", "ex（出）+ pend（称量付钱）→ 花费、消耗（时间、精力）", "pend")
        ]),
        new("-gress（行走）· 进步、侵略、离题与退化", [
            new("progress", "pro（向前）+ gress（走）→ 往前走 → 进步、进展", "pro"),
            new("aggression", "ag（向）+ gress（走）→ 冲着别人走 → 侵略、攻击性", "ag"),
            new("digress", "di（离开）+ gress（走）→ 走开去 → 离题", "di"),
            new("regress", "re（向后）+ gress（走）→ 往回走 → 退化、倒退", "re")
        ]),
        new("-scribe → -script（写）· 手稿、处方与订阅", [
            new("manuscript", "manu（手）+ script（写）→ 手写的 → 手稿、原稿", "manu"),
            new("prescription", "prescribe 的名词 → 处方、药方；规定", "pre"),
            new("subscription", "subscribe 的名词 → 订阅、订购费；认购", "sub"),
            new("description", "describe 的名词 → 描述、说明", "de"),
            new("transcript", "trans（转）+ script（写）→ 转写下来 → 文字记录；成绩单", "trans")
        ]),
        new("-ply / -plete（填满、折叠）· 补充、完成与耗尽", [
            new("complement", "com + ple（填满）+ ment → 填补完整 → 补充、补足（中间是 e）", "ple"),
            new("compliment", "com + pli + ment → 说好话 → 恭维、称赞（中间是 i，i 想到 I like）", "pli"),
            new("implement", "im（向里）+ ple（填满）+ ment → 填进去落实 → 实施、执行；工具", "im"),
            new("supplement", "sup（在下）+ ple（填满）+ ment → 从下面补上 → 补充、增补", "sup"),
            new("deplete", "de（去掉）+ plete（满）→ 把满的弄空 → 耗尽、使枯竭", "de")
        ]),
        new("consci- 一家 · 有意识、良心还是尽责", [
            new("conscious", "con + sci（知道）+ ous → 知道的 → 有意识的、意识到的", "ous"),
            new("conscience", "con + sci + ence → 心里知道对错 → 良心、良知", "ence"),
            new("conscientious", "conscience + tious → 凭良心做事的 → 认真的、尽责的", "tious"),
            new("consciousness", "conscious + ness → 意识、知觉", "ness")
        ]),
        new("contin- / conti- · 频繁、连续还是相邻", [
            new("continual", "continu + al → 反复发生（有间断）的 → 频繁的、不断的", "al"),
            new("continuous", "continu + ous → 一直不断（无间断）的 → 连续的、持续的", "ous"),
            new("contiguous", "con + tig（接触）+ uous → 碰在一起的 → 相邻的、接壤的（中间是 g）", "g"),
            new("continuum", "continu + um → 连续体、统一体", "um")
        ]),
        new("-secute（跟随）· 迫害、起诉与执行", [
            new("persecute", "per（始终）+ secute（跟随）→ 一直追着 → 迫害", "per"),
            new("prosecute", "pro（向前）+ secute（跟随）→ 追到法庭前 → 起诉、检举", "pro"),
            new("execute", "ex（出）+ (s)ecute（跟随）→ 跟着做完 → 执行；处决", "ex"),
            new("consecutive", "con（一起）+ secut（跟随）+ ive → 一个跟一个 → 连续的", "con")
        ]),
        new("ingen- / indigen- · 机灵、天真还是本土", [
            new("ingenious", "ingen（天赋）+ ious（i 多一点聪明）→ 机灵的、巧妙的", "ious"),
            new("ingenuous", "ingen + uous（u 像张着嘴的天真孩子）→ 天真的、坦率的", "uous"),
            new("indigenous", "indi（内部）+ gen（生）+ ous → 本地生的 → 本土的、土著的", "indi"),
            new("ingenuity", "ingenious 的名词 → 独创性、心灵手巧", "uity")
        ]),
        new("-preciate（价值）· 贬低、贬值与欣赏", [
            new("deprecate", "de（去掉）+ prec（祈求）+ ate → 求着别做 → 不赞成、反对；贬低（没有 i）", "prec"),
            new("depreciate", "de（向下）+ preci（价值）+ ate → 价值往下走 → 贬值、折旧", "de"),
            new("appreciate", "ap（加强）+ preci（价值）+ ate → 看重价值 → 欣赏、感激；增值", "ap")
        ]),
        new("-ic / -ical · 词尾多两个字母，意思变了", [
            new("economic", "economic → 经济的、经济学的（与经济相关）", "ic"),
            new("economical", "economic + al → 节约的、省钱的", "ical"),
            new("historic", "historic → 有历史意义的、历史性的", "ic"),
            new("historical", "historic + al → 历史的、史学的（与历史相关）", "ical"),
            new("hysterical", "hyster（歇斯底里）+ ical → 歇斯底里的；极其可笑的", "hyster")
        ]),
        new("sens-（感觉）· 明智、敏感还是感官", [
            new("sensible", "sens + ible（能…的）→ 能感知道理的 → 明智的、合理的", "ible"),
            new("sensitive", "sens + itive → 感觉灵敏的 → 敏感的、易受影响的", "itive"),
            new("sensual", "sens + ual → 肉体感官的 → 肉欲的、感官享受的", "ual"),
            new("sensuous", "sens + uous → 给感官愉悦的 → 美感的、赏心悦目的", "uous"),
            new("sensory", "sens + ory → 感觉的、感官的", "ory")
        ]),
        new("confid-（信任）· 自信、密友与机密", [
            new("confident", "con + fid（信任）+ ent → 有信心的、自信的", "ent"),
            new("confidant", "confid + ant（人）→ 可以说心里话的人 → 知己、密友", "ant"),
            new("confidential", "confid + ential → 只说给信任的人 → 机密的", "ential"),
            new("confide", "con + fide（信任）→ 吐露（秘密）、倾诉", "fide")
        ]),
        new("success- · 成功的还是接连的", [
            new("successful", "success（成功）+ ful → 成功的", "ful"),
            new("successive", "succeed（接着）的形容词 → 接连的、相继的", "ive"),
            new("succession", "succeed（接替）的名词 → 连续、一系列；继承", "ion")
        ]),
        new("alter- · 交替、替代还是改动", [
            new("alternate", "alter（另一个）+ nate → 轮流的、交替的；交替", "nate"),
            new("alternative", "alternat + ive → 可供选择的；替代方案", "ive"),
            new("alteration", "alter（改变）+ ation → 改变、改动", "ation"),
            new("altercation", "alterc（争吵）+ ation → 争吵、口角（多一个 c）", "c")
        ]),
        new("-parate / -perate · 绝望、迥异还是分开", [
            new("desperate", "de（去掉）+ sper（希望）+ ate → 没有希望 → 绝望的；极需要的", "sper"),
            new("disparate", "dis（不）+ par（相等）+ ate → 不对等的 → 迥然不同的", "dis"),
            new("separate", "se（分开）+ par（准备）+ ate → 分开的；分离（注意中间是 a）", "se")
        ]),
        new("-verse / -version（转）· 不利、反感与对手", [
            new("adverse", "ad（相对）+ verse（转）→ 转过来对着你 → 不利的、有害的", "ad"),
            new("averse", "a（离开）+ verse（转）→ 转身离开 → 反感的、不愿意的", "a"),
            new("adversary", "advers + ary（人）→ 对手、敌手", "ary"),
            new("adversity", "advers + ity → 逆境、不幸", "ity"),
            new("aversion", "a（离开）+ version（转）→ 厌恶、反感", "ion")
        ]),
        new("mor- / mur- · 道德、士气、凡人与壁画", [
            new("moral", "mor（风俗）+ al → 道德的；寓意", "al"),
            new("morale", "moral + e → 士气（多个 e，重音在后）", "e"),
            new("mortal", "mort（死）+ al → 会死的、致命的；凡人", "t"),
            new("mural", "mur（墙）+ al → 壁画", "u")
        ]),
        new("-cation（喊、空）· 职业、假期与唤起", [
            new("vocation", "voc（喊）+ ation → 内心召唤的事业 → 职业、使命感", "o"),
            new("vacation", "vac（空）+ ation → 空闲 → 假期", "a"),
            new("evocation", "evoke 的名词 → 唤起、引起（回忆）", "e"),
            new("invocation", "invoke 的名词 → 祈求、援引；调用", "in")
        ]),
        new("coun- / con- · 议会、劝告、领事与安慰", [
            new("council", "coun + cil（c 像会议室的圆桌）→ 委员会、议会", "cil"),
            new("counsel", "coun + sel（s 像一句句劝说）→ 劝告、建议；律师", "sel"),
            new("consul", "con + sul → 领事", "con"),
            new("console", "con（共同）+ sole（安慰）→ 安慰；控制台", "sole")
        ]),
        new("-ligible / -legible · 有资格还是看得清", [
            new("eligible", "e（出）+ lig（选）+ ible → 能被选出的 → 有资格的、合格的", "e"),
            new("illegible", "il（不）+ leg（读）+ ible → 读不出来的 → 难以辨认的", "il"),
            new("legible", "leg（读）+ ible → 能读的 → 字迹清楚的", "leg"),
            new("ineligible", "in（不）+ eligible → 没有资格的", "in")
        ]),
        new("-sease / -cease · 疾病还是去世", [
            new("disease", "dis（不）+ ease（舒适）→ 不舒服 → 疾病", "dis"),
            new("decease", "de（离开）+ cease（停止）→ 生命停止 → 死亡、亡故", "de"),
            new("deceased", "decease + d → 已故的；死者", "ed"),
            new("diseased", "disease + d → 有病的、患病的", "ed")
        ]),
        new("-acity（性质）· 诚实、贪吃、速度与凶猛", [
            new("veracity", "ver（真实）+ acity → 诚实、真实性", "ver"),
            new("voracity", "vor（吞吃）+ acity → 贪吃、贪婪", "vor"),
            new("velocity", "veloc（快）+ ity → 速度", "veloc"),
            new("ferocity", "feroc（凶猛）+ ity → 凶猛、残暴", "feroc")
        ]),
        new("solut-（松开）· 过时、绝对、坚决与放荡", [
            new("obsolete", "ob + solete → 被松开不用了 → 过时的、废弃的", "ob"),
            new("absolute", "ab（离开）+ solute（松开）→ 不受约束的 → 绝对的、完全的", "ab"),
            new("resolute", "re（加强）+ solute → 下定决心的 → 坚决的、果断的", "re"),
            new("dissolute", "dis（分散）+ solute（松开）→ 松散放纵的 → 放荡的", "dis")
        ]),
        new("-ective · 有缺陷、有效还是情感的", [
            new("defective", "defect（缺点）+ ive → 有缺陷的", "def"),
            new("effective", "effect（效果）+ ive → 有效的", "eff"),
            new("affective", "affect（影响情感）+ ive → 情感的、情绪的", "aff")
        ]),
        new("vac-（空）· 空缺、空出、真空与疏散", [
            new("vacant", "vac（空）+ ant → 空着的、空缺的；茫然的", "ant"),
            new("vacate", "vac（空）+ ate → 腾出、空出（房间、职位）", "ate"),
            new("vacuum", "vacu（空）+ um → 真空；吸尘器", "uum"),
            new("evacuate", "e（出）+ vacu（空）+ ate → 清空出去 → 疏散、撤离", "e")
        ])
    ];

    private static readonly Dictionary<string, ConfusionGroup[]> ByWord = BuildIndex();

    private static Dictionary<string, ConfusionGroup[]> BuildIndex()
    {
        var map = new Dictionary<string, List<ConfusionGroup>>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in Groups)
        {
            foreach (var m in g.Members)
            {
                if (!map.TryGetValue(m.Word, out var list)) map[m.Word] = list = [];
                if (!list.Contains(g)) list.Add(g);
            }
        }
        return map.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray(), StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<ConfusionGroup> AllGroups => Groups;

    /// <summary>All curated groups that contain the word (a word may sit in several groups).</summary>
    public static IReadOnlyList<ConfusionGroup> FindGroups(string word) =>
        string.IsNullOrWhiteSpace(word) ? [] : ByWord.GetValueOrDefault(word.Trim()) ?? [];

    /// <summary>The word's primary (first-listed) curated group.</summary>
    public static ConfusionGroup? FindGroup(string word) => FindGroups(word).FirstOrDefault();

    /// <summary>The first curated group that contains both words, if any.</summary>
    public static ConfusionGroup? FindSharedGroup(string a, string b) =>
        FindGroups(a).FirstOrDefault(g => g.Members.Any(m => m.Word.Equals(b.Trim(), StringComparison.OrdinalIgnoreCase)));

    public static ConfusionWordHook? FindHook(string word)
    {
        var g = FindGroup(word);
        return g?.Members.FirstOrDefault(m => m.Word.Equals(word.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    // 「我的形近词」 pairs from UserConfusionStore, replaced as a whole on every change.
    private static Dictionary<string, string[]> UserPartners = new(StringComparer.OrdinalIgnoreCase);

    public static void SetUserPairs(IEnumerable<(string A, string B)> pairs)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (a, b) in pairs)
        {
            (map.TryGetValue(a, out var la) ? la : map[a] = []).Add(b);
            (map.TryGetValue(b, out var lb) ? lb : map[b] = []).Add(a);
        }
        UserPartners = map.ToDictionary(kv => kv.Key, kv => kv.Value.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Words the user paired with this one in 「我的形近词」, newest last.</summary>
    public static IReadOnlyList<string> UserPartnersOf(string word) =>
        string.IsNullOrWhiteSpace(word) ? [] : UserPartners.GetValueOrDefault(word.Trim()) ?? [];

    /// <summary>"builtin" when a curated group holds both words, "mine" when the user paired them, otherwise "".</summary>
    public static string PairSource(string a, string b) =>
        FindSharedGroup(a, b) != null ? "builtin"
        : UserPartnersOf(a).Contains(b.Trim(), StringComparer.OrdinalIgnoreCase) ? "mine" : "";

    /// <summary>The user's own pairs first, then every curated group the word is in.</summary>
    public static IReadOnlyList<string> GetSiblings(string word)
    {
        var w = word?.Trim() ?? "";
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { w };
        var result = new List<string>();
        foreach (var partner in UserPartnersOf(w))
            if (seen.Add(partner)) result.Add(partner);
        foreach (var g in FindGroups(w))
            foreach (var m in g.Members)
                if (seen.Add(m.Word)) result.Add(m.Word);
        return result;
    }
}
