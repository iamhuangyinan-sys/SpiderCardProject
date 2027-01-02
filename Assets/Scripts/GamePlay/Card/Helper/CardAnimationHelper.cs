using DG.Tweening;
using UnityEngine;

/// <summary>
/// 卡牌动画工具 —— 封装卡牌业务动画（发牌飞行等）。
/// 纯静态、无状态：from / to 等参数全部由调用方（CardViewManager）传入，
/// 不反向依赖布局，编排方式（Insert 重叠 / Append 串行）由调用方决定。
/// </summary>
public static class CardAnimationHelper
{
    /// <summary>卡牌飞行时的渲染排序偏移（临时抬高，避免被场上牌盖住）</summary>
    public const int FlySortingOffset = 10000;

    /// <summary>卡牌飞行时长（秒）</summary>
    public const float FlyDuration = 0.25f;

    /// <summary>逐张飞行间隔（秒，发牌/回收逐张的时间差）</summary>
    public const float FlyInterval = 0.1f;

    /// <summary>洗回时相邻两张牌背的起飞间隔，由调用方错峰播放。</summary>
    public const float ShuffleInterval = 0.045f;

    /// <summary>洗回只展示少量牌背，避免大牌堆延长等待。</summary>
    public static int ShuffleCardCount(int count) => Mathf.Clamp(count, 0, 5);

    /// <summary>洗入发牌堆的牌在生成点的停留展示时长（秒）</summary>
    public const float WashInShowDuration = 0.7f;

    /// <summary>
    /// 洗入发牌堆时逐张的错开间隔（秒）：必须 ≥ 停留展示时长，
    /// 否则下一张会在生成点与前一张重叠，反而看不清
    /// </summary>
    public const float WashInInterval = WashInShowDuration + FlyInterval;

    /// <summary>翻牌单段旋转时长（秒）</summary>
    public const float FlipDuration = 0.1f;

    /// <summary>翻牌时的渲染排序偏移（临时抬高，避免侧立时被相邻牌盖住）</summary>
    public const int FlipSortingOffset = 10000;

    /// <summary>发光目标透明度</summary>
    public const float GlowAlpha = 1.0f;

    /// <summary>投影目标透明度</summary>
    public const float ShadowAlpha = 0.6f;

    /// <summary>抓起时牌串整体的左上偏移</summary>
    public static readonly Vector3 LiftOffset = new Vector3(-0.1f, 0.125f, 0f);

    /// <summary>抓起时影子的右下偏移（本地，相对牌）</summary>
    public static readonly Vector3 ShadowLiftOffset = new Vector3(0.2f, -0.25f, 0f);

    /// <summary>临时抬高排序，按位移进度从当前尺寸过渡到落点尺寸。落地后由调用方恢复层级。</summary>
    public static Tween FlyTo(CardView view, Vector3 from, Vector3 to, float targetScale)
    {
        view.SetSortingOrder(view.CurrentSortingOrder + FlySortingOffset);
        var root = view.transform;
        const Ease ease = Ease.OutQuad;
        return DOTween.Sequence().SetTarget(root)
            .Append(AnimationHelper.FlyTo(root, from, to, FlyDuration, ease))
            .Join(root.DOScale(targetScale, FlyDuration).SetEase(ease));
    }

    /// <summary>
    /// 生成牌入堆：一张牌在 from 生成、原地停留展示 showDuration 秒后飞到 to。
    /// 返回整段动画（含停留段），期间临时抬高排序（落地由调用方回收）
    /// </summary>
    public static Tween WashInTo(CardView view, Vector3 from, Vector3 to, float targetScale,
        float showDuration = WashInShowDuration)
    {
        return DOTween.Sequence().SetTarget(view.transform)
            .AppendInterval(showDuration)
            .AppendCallback(CardSoundHelper.PlayFly)
            .Append(FlyTo(view, from, to, targetScale));
    }

    /// <summary>从左侧弃牌堆逐张抽起，交错飞向发牌堆。层级、起飞时间和回收由调用方管理。</summary>
    public static Tween ShuffleTo(CardView view, Vector3 from, Vector3 to, int index, int count)
    {
        var root = view.transform;
        if (count <= 1) return AnimationHelper.FlyTo(root, from, to, FlyDuration);

        root.position = from;
        // 左侧留白比右侧宽，向牌列一侧少偏一点。抽起时先分开，落地前收拢归正。
        float width = CardTableLayout.Width * root.lossyScale.x;
        float side = index % 2 == 0 ? -1f : 1f;
        float spread = Mathf.Lerp(1f, 0.8f, index / (count - 1f));
        float offset = (side < 0f ? -0.21f : 0.14f) * width * spread;
        return DOVirtual.Float(0f, 1f, 0.36f, t =>
        {
            float travel = Mathf.SmoothStep(0f, 1f, t);
            float arc = 4f * t * (1f - t);
            float lift = 0.15f * width * arc * (1f - t);
            root.position = Vector3.Lerp(from, to, travel) + new Vector3(offset * arc, lift, 0f);
            root.localRotation = Quaternion.Euler(0f, 0f, -side * 6f * spread * arc);
        }).SetEase(Ease.Linear).SetTarget(root);
    }

    /// <summary>
    /// 翻牌动画：Y 轴 0°→90°（中途切图）→0°，期间临时抬高排序，翻完恢复 finalOrder。
    /// 调用前提：该牌 View 当前显示背面（数据层已置 isFaceUp=true，View 尚未刷新）。
    /// </summary>
    public static void FlipUp(CardView view, int finalOrder)
    {
        if (view == null) return;

        CardSoundHelper.PlayFlip();
        view.SetSortingOrder(finalOrder + FlipSortingOffset);

        var seq = DOTween.Sequence();
        seq.Append(view.transform.DORotate(new Vector3(0f, 90f, 0f), FlipDuration).SetEase(Ease.Linear)
            .OnComplete(() => view.Refresh()));
        seq.Append(view.transform.DORotate(Vector3.zero, FlipDuration).SetEase(Ease.Linear));
        seq.OnComplete(() => view.SetSortingOrder(finalOrder));
    }

    /// <summary>显示发光（淡入）</summary>
    public static void ShowGlow(CardView view)
    {
        if (view.GlowRenderer == null) return;
        view.GlowGo.SetActive(true);
        view.GlowRenderer.DOFade(GlowAlpha, 0.15f);
    }

    /// <summary>显示投影（淡入）</summary>
    public static void ShowShadow(CardView view)
    {
        if (view.ShadowRenderer == null) return;
        view.ShadowGo.SetActive(true);
        view.ShadowRenderer.DOFade(ShadowAlpha, 0.15f);
    }

    /// <summary>显示发光与投影（淡入），投影按牌串实际跨度拉伸</summary>
    public static void ShowGlowShadow(CardView view, int cardCount)
    {
        ShowGlow(view);
        ShowShadow(view);

        // 投影要盖住整串牌：跨度取「实际布局」的跨度，不能用常量间距
        // （列太长时正面间距会被压缩，用常量算出来的投影会偏长）
        float span = CardViewManager.Instance.GetStackSpan(view, cardCount);

        // 用 size 拉伸（Sliced 九宫格）：只有中间被拉长，四角保持原尺寸。
        // 千万不要用 localScale —— 那会把整张投影（含四角）一起缩放，角会变形
        if (view.ShadowRenderer != null)
        {
            Vector2 baseSize = view.ShadowBaseSize;
            view.ShadowRenderer.size = new Vector2(baseSize.x, baseSize.y + span / view.transform.lossyScale.y);
        }
    }

    /// <summary>隐藏发光与投影（淡出），淡出完成后恢复投影尺寸</summary>
    public static void HideGlowShadow(CardView view)
    {
        if (view.GlowRenderer != null)
        {
            view.GlowRenderer.DOFade(0f, 0.1f).OnComplete(() => view.GlowGo.SetActive(false));
        }
        if (view.ShadowRenderer != null)
        {
            view.ShadowRenderer.DOFade(0f, 0.1f).OnComplete(() =>
            {
                view.ShadowGo.SetActive(false);
                view.ShadowRenderer.size = view.ShadowBaseSize;   // 尺寸还原（不是 localScale）
            });
        }
    }

    /// <summary>设置影子本地偏移（在初始位置基础上，动画过渡）</summary>
    public static void SetShadowLocalOffset(CardView view, Vector3 offset, float duration = 0.15f)
    {
        if (view.ShadowGo != null)
        {
            view.ShadowGo.transform.DOLocalMove(view.ShadowInitLocalPos + offset, duration);
        }
    }

    /// <summary>不可拖提示：牌底短暂变灰后恢复（用 Bg 的初始颜色还原，不要硬编码白色）</summary>
    public static void FlashBlocked(CardView view)
    {
        if (view == null || view.BgRenderer == null) return;

        view.BgRenderer.DOKill();
        view.BgRenderer.DOColor(Color.gray, 0.1f).OnComplete(() =>
        {
            view.BgRenderer.DOColor(view.BgBaseColor, 0.25f);
        });
    }

    /// <summary>复位：清理残留动画 + 恢复发光投影状态（Bind 时调用）</summary>
    public static void Reset(CardView view)
    {
        if (view.GlowRenderer != null) view.GlowRenderer.DOKill();
        if (view.ShadowRenderer != null) view.ShadowRenderer.DOKill();
        if (view.BgRenderer != null)
        {
            view.BgRenderer.DOKill();
            view.BgRenderer.color = view.BgBaseColor;   // 变灰动画被打断时别把颜色留在灰上
        }
        if (view.GlowGo != null) view.GlowGo.SetActive(false);
        if (view.ShadowGo != null)
        {
            if (view.ShadowRenderer != null) view.ShadowRenderer.size = view.ShadowBaseSize;
            view.ShadowGo.transform.localPosition = view.ShadowInitLocalPos;
            view.ShadowGo.SetActive(false);
        }
    }

    /// <summary>抓起锚点牌：发光+投影（按张数拉伸）+ 影子右下偏移动画</summary>
    public static void LiftAnchor(CardView view, int cardCount)
    {
        ShowGlowShadow(view, cardCount);
        SetShadowLocalOffset(view, ShadowLiftOffset);
    }

    /// <summary>抓起普通牌：只显示发光</summary>
    public static void LiftCard(CardView view)
    {
        ShowGlow(view);
    }

    /// <summary>放下：隐藏发光投影 + 影子恢复动画</summary>
    public static void DropCard(CardView view)
    {
        view.IsHeld = false;
        view.Tilt = 0;
        HideGlowShadow(view);
        SetShadowLocalOffset(view, Vector3.zero);
    }
}
