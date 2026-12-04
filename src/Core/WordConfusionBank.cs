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
