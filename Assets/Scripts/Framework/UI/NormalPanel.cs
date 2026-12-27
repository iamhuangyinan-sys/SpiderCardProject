using DG.Tweening;
using UnityEngine;

namespace Framework.UI
{
    /// <summary>
    /// 普通面板 —— 无特殊行为，纯展示
    /// 继承此类：MainPanel、ShopPanel、HudPanel 等
    ///
    /// 打开 / 关闭动画默认不开，需要动画的面板自行 override 开关（不用写动画代码）：
    ///   protected override bool FlyInOnOpen    => true;   // 打开（含 Hide 后重新 Show）时从下方飞入
    ///   protected override bool FlyOutOnClose  => true;   // 隐藏时向下方飞出，播完才真正隐藏
    ///   protected override bool PopInOnOpen    => true;   // 打开时内容从下方弹起，停稳后接受点击
    ///   protected override bool FadeInOnOpen   => true;   // 打开时原地淡入（提示条 / Toast）
    ///   protected override bool FadeOutOnClose => true;   // 隐藏时原地淡出，播完才真正隐藏
    ///   protected override float FlyOffsetY    => 400f;   // 改位移距离
    ///   protected override float FadeDuration  => 0.2f;   // 改淡入淡出时长
    /// 入场只选一种，依次优先使用飞入、弹入、淡入。
    /// </summary>
    public abstract class NormalPanel : BasePanel
    {
        [SerializeField, Tooltip("淡入淡出目标；留空使用面板根节点。背景可放在目标外。")]
        private CanvasGroup fadeTarget;
        protected CanvasGroup FadeTarget => fadeTarget != null ? fadeTarget : CanvasGroup;
        /// <summary>面板原位（Awake 时记录），飞入 / 飞出动画的基准点，避免反复开关累积偏移</summary>
        private Vector2 _baseAnchoredPos;
        private Tween _transition;
        private float? _hideFadeDuration;

        protected bool IsPlayingOpenAnimation =>
            IsOpen && _transition != null && _transition.IsActive() && !_transition.IsComplete();

        /// <summary>打开时是否播放「从下方飞入」动画（默认关，子类开启）</summary>
        protected virtual bool FlyInOnOpen => false;

        /// <summary>隐藏时是否播放「向下方飞出」动画（默认关，子类开启）</summary>
        protected virtual bool FlyOutOnClose => false;

        /// <summary>仅让 FadeTarget 从下方弹入，独立背景留在原位。</summary>
        protected virtual bool PopInOnOpen => false;

        /// <summary>打开时是否播放「原地淡入」动画（默认关，子类开启）</summary>
        protected virtual bool FadeInOnOpen => false;

        /// <summary>隐藏时是否播放「原地淡出」动画（默认关，子类开启）</summary>
        protected virtual bool FadeOutOnClose => false;

        /// <summary>飞入 / 飞出的位移距离（像素，默认 1920×1080 参考分辨率下的一个屏幕高度）</summary>
        protected virtual float FlyOffsetY => 1080f;

        /// <summary>淡入 / 淡出时长（秒）</summary>
        protected virtual float FadeDuration => AnimationHelper.PanelFadeDuration;

        protected override void Awake()
        {
            base.Awake();
            _baseAnchoredPos = RectTransform.anchoredPosition;
        }

        protected override void OnPanelOpened()
        {
            StopTransition();
            IsTransitioning = false;
            if (FlyInOnOpen)
            {
                _transition = AnimationHelper.FlyInFromBottom(RectTransform, CanvasGroup, _baseAnchoredPos, FlyOffsetY);
                return;
            }

            if (PopInOnOpen)
            {
                IsTransitioning = true;
                _transition = AnimationHelper.PopInFromBelow(FadeTarget, () => IsTransitioning = false);
                return;
            }

            if (FadeInOnOpen)
            {
                IsTransitioning = true;
                _transition = AnimationHelper.FadeIn(FadeTarget, FadeDuration,
                    onComplete: () => IsTransitioning = false);
            }
        }

        /// <summary>只覆盖这次隐藏的淡出时长。仍由原面板处理背景、输入锁与交接回调。</summary>
        internal void HideWithFade(float duration, System.Action onHidden)
        {
            _hideFadeDuration = duration;
            try { HideSelf(onHidden); }
            finally { _hideFadeDuration = null; }
        }

        protected override bool OnPanelClosing()
        {
            StopTransition();
            IsTransitioning = true;
            if (FlyOutOnClose)
            {
                _transition = AnimationHelper.FlyOutToBottom(RectTransform, CanvasGroup, _baseAnchoredPos, FlyOffsetY,
                    onComplete: CompleteHide);

                return true;   // 接管隐藏：等飞完再 SetActive(false)
            }

            if (FadeOutOnClose)
            {
                _transition = AnimationHelper.FadeOut(FadeTarget, _hideFadeDuration ?? FadeDuration, onComplete: CompleteHide);

                return true;   // 接管隐藏：等淡完再 SetActive(false)
            }

            IsTransitioning = false;
            return false;
        }

        protected virtual void OnDisable()
        {
            StopTransition();
            IsTransitioning = false;
        }

        private void StopTransition()
        {
            _transition?.Kill();
            _transition = null;
        }
    }
}
