using Framework.Audio;

/// <summary>
/// 卡牌音效工具 —— 集中卡牌音效名与播放入口，业务层不写裸字符串。
/// 音效文件位于 Resources/Audio/Sound/Card/（SoundManager 自动拼 Audio/Sound/ 前缀）。
/// </summary>
public static class CardSoundHelper
{
    /// <summary>卡牌音效子目录</summary>
    private const string Root = "Card/";

    private const string Shuffle = Root + "cardShuffle";

    /// <summary>拿起牌</summary>
    private const string Pick = Root + "cardPick";

    private const string CantMove = Root + "cardCantMove";

    /// <summary>放下拖拽中的牌</summary>
    private const string Place = Root + "cardPlace";

    /// <summary>翻牌</summary>
    private const string Flip = Root + "cardFlip";

    private const string Show = Root + "cardShow";
    private const string Get = Root + "cardGet";

    private static readonly string[] FlySounds =
    {
        Root + "cardFly1",
        Root + "cardFly2",
        Root + "cardFly3",
    };

    private static readonly System.Random _flyRandom = new();

    /// <summary>单张牌发出、回收或生成后入堆的飞行音效</summary>
    public static void PlayFly()
    {
        var sound = FlySounds[_flyRandom.Next(FlySounds.Length)];
        SoundManager.Instance.Play(sound);
    }

    /// <summary>将弃牌堆洗回发牌堆</summary>
    public static void PlayShuffle() => SoundManager.Instance.Play(Shuffle);

    /// <summary>拿起牌音效</summary>
    public static void PlayPick() => SoundManager.Instance.Play(Pick);

    /// <summary>无法拖起牌时的提示音</summary>
    public static void PlayCantMove() => SoundManager.Instance.Play(CantMove);

    /// <summary>放下牌音效</summary>
    public static void PlayPlace() => SoundManager.Instance.Play(Place);

    /// <summary>翻牌音效</summary>
    public static void PlayFlip() => SoundManager.Instance.Play(Flip);

    /// <summary>打开牌列表</summary>
    public static void PlayShow() => SoundManager.Instance.Play(Show);

    /// <summary>获得的牌或花色开始飞向顶栏牌组按钮</summary>
    public static void PlayGet() => SoundManager.Instance.Play(Get);
}
