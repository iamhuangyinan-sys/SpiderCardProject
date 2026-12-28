using Framework;
using Framework.Audio;
using UnityEngine;
using UnityEngine.UI;

/// <summary>机身留在桌上，唱盘随菜单音乐转动。设置面板打开时仍由背景自身驱动。</summary>
[DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class MenuTurntable : MonoBehaviour
{
    private static readonly int SpinId = Shader.PropertyToID("_Spin");
    private static readonly int ControlsId = Shader.PropertyToID("_Controls");
    private const float TurnsPerSecond = 5f / 9f; // 33⅓ rpm
    [SerializeField] private Image deck;
    [SerializeField] private UIFeedbackController input;
    [SerializeField] private AudioClip switchClip;
    private RectTransform mount;
    private Vector2 edgeInset;
    private Material original;
    private Material playback;
    private float turns;
    private float speed;
    private float lift;
    private float hover;
    private float press;

    private void Awake()
    {
        mount = (RectTransform)transform;
        edgeInset = new Vector2(960f, 540f) - mount.anchoredPosition;
        if (!deck) return;
        original = deck.material;
        if (!original || !original.HasProperty(SpinId)) return;
        playback = new Material(original) { hideFlags = HideFlags.HideAndDontSave };
        deck.material = playback;
    }

    private void OnEnable()
    {
        FitToTable();
        if (input) input.Clicked += TogglePlayback;
    }

    private void OnDisable()
    {
        if (input) input.Clicked -= TogglePlayback;
        hover = press = 0f;
    }

    private void TogglePlayback()
    {
        if (SceneController.Instance.IsLoading) return;
        var bgm = BgmManager.Instance;
        if (bgm.CurrentPath == null || bgm.GetVolume() <= 0f) return;
        if (bgm.IsPlaying) bgm.Pause();
        else bgm.Resume();
        UISoundEffect.PlaySound(switchClip);
    }

    private void OnRectTransformDimensionsChange() => FitToTable();
    private void OnCanvasHierarchyChanged() => FitToTable();

    private void FitToTable()
    {
        if (!mount || !deck || !deck.canvas) return;
        // 宽屏贴近桌角，窄屏按字标右侧剩余空间等比收小，投影和机身一起移动。
        Vector2 corner = ((RectTransform)deck.canvas.rootCanvas.transform).rect.size * .5f;
        if (corner.x <= 0 || corner.y <= 0) return;
        float scale = Mathf.Clamp01((corner.x - 556f) / (960f - 556f));
        mount.anchoredPosition = corner - edgeInset * scale;
        mount.localScale = Vector3.one * scale;

        // 命中区留在 FadeRoot，设置和确认框打开时只有桌布继续显示。
        if (!input) return;
        var hit = (RectTransform)input.transform;
        hit.anchoredPosition = mount.anchoredPosition;
        hit.localRotation = deck.rectTransform.localRotation;
        hit.localScale = mount.localScale;
        hit.sizeDelta = deck.rectTransform.rect.size * .97f;
    }

    private void LateUpdate()
    {
        if (!playback) return;
        var bgm = BgmManager.Instance;
        bool audible = bgm.GetVolume() > 0f;
        bool playing = audible && bgm.IsPlaying;
        float dt = Time.unscaledDeltaTime;
        bool over = audible && input && input.IsHovered;
        bool down = over && input.State == E_UIFeedbackState.Pressed;
        hover = Mathf.MoveTowards(hover, over ? 1f : 0f, dt / .14f);
        press = Mathf.MoveTowards(press, down ? 1f : 0f, dt / .07f);

        // 抬针快于唱盘停转，回落前先让唱盘提速。连续点击从当前位姿反向。
        speed = Mathf.MoveTowards(speed, playing ? 1f : 0f, dt / (playing ? .65f : .9f));
        lift = Mathf.MoveTowards(lift, playing ? 0f : 1f, dt / (playing ? .52f : .36f));
        turns = Mathf.Repeat(turns + speed * TurnsPerSecond * dt, 1f);
        float phase = turns * (2f * Mathf.PI);
        playback.SetVector(SpinId, new Vector4(Mathf.Cos(phase), Mathf.Sin(phase), speed, 0f));
        playback.SetVector(ControlsId, new Vector4(Mathf.SmoothStep(0f, 1f, lift), hover, press, playing ? 1f : 0f));
    }

    private void OnDestroy()
    {
        if (!playback) return;
        if (deck) deck.material = original;
        Destroy(playback);
    }
}
