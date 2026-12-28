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

    private const string LevelStart = Root + "levelStart";
    private const string BossStart = Root + "bossStart";
    private const string StraightComplete = Root + "straightComplete";
    private const string LevelClear = Root + "levelClear";

    private static readonly string[] FlySounds =
    {
        Root + "cardFly1",
        Root + "cardFly2",
        Root + "cardFly3",
    };

    private static readonly System.Random _flyRandom = new();

    /// <summary>单张牌发出、回收或生成后入堆的飞行音效</summary>
    public static void PlayFly() => PlayFly(1f);

    public static void PlayFly(float volume)
    {
        var sound = FlySounds[_flyRandom.Next(FlySounds.Length)];
        SoundManager.Instance.Play(sound, volume);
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

    /// <summary>入局时的短拨弦，Boss 关使用更低的重音。</summary>
    public static void PlayLevelStart(bool boss) => SoundManager.Instance.Play(boss ? BossStart : LevelStart);

    /// <summary>识别出完整接龙，第一张牌即将飞出。</summary>
    public static void PlayStraightComplete() => SoundManager.Instance.Play(StraightComplete);

    /// <summary>达标并完成收牌。</summary>
    public static void PlayLevelClear() => SoundManager.Instance.Play(LevelClear);
}
