using SpiderCard.Table;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>主菜单「蜘」字的单牌暂存格。使用牌局的画法，只操作这张展示牌。</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RawImage), typeof(UIFeedbackHoverInput))]
public sealed class MenuCardPocket : MonoBehaviour, IPointerMoveHandler, IPointerDownHandler, IPointerUpHandler,
    IInitializePotentialDragHandler, IDragHandler, IEndDragHandler, ICancelHandler
{
    [SerializeField] private RectTransform card;
    [SerializeField] private Image shadow;
    [SerializeField] private Image dragShield;
    [SerializeField] private AudioClip pickClip;
    [SerializeField] private AudioClip placeClip;

    private CardModule module;
    private RawImage printedCard;
    private Material surface;
    private Vector2 anchorMin, anchorMax;
    private Rect crop;
    private bool useShadow;
    private CardSurfaceMotion motion;
    private Vector2 lightPoint, previousCursor, printedPosition;
    private float tilt, releaseTime, printedLift;
    private bool returning;
    private RawImage slot;
    private RenderTexture ink;
    private UIFeedbackController feedback;
    private RectTransform plane;
    private Vector2 home, shadowHome, cursor, grip, released;
    private Vector3 size;
    private Color shade;
    private int? pointer;
    private Quaternion rotation;

    private void Awake()
    {
        slot = GetComponent<RawImage>();
        feedback = GetComponent<UIFeedbackController>();
        module = card.GetComponentInChildren<CardModule>(true);
        plane = (RectTransform)card.parent;
        rotation = card.localRotation;
        useShadow = shadow.enabled;
        home = card.anchoredPosition;
        size = card.localScale;
        shadowHome = shadow.rectTransform.anchoredPosition;
        shade = shadow.color;
    }

    private void OnEnable()
    {
        ink = RenderTexture.GetTemporary(Mathf.RoundToInt(280 * TablePainter.Extent),
            Mathf.RoundToInt(380 * TablePainter.Extent), 0, RenderTextureFormat.ARGB32);
        ink.filterMode = FilterMode.Bilinear;
        ink.wrapMode = TextureWrapMode.Clamp;
        using (var painter = new TablePainter()) painter.DrawSlot(ink, true);
        float pad = .5f * (1f - 1f / TablePainter.Extent);
        slot.uvRect = new Rect(pad, pad, 1f - 2 * pad, 1f - 2 * pad);
        slot.texture = ink;
        var shader = Resources.Load<Shader>("GamePlay/Card/Table/StudySurface");
        if (!shader || !shader.isSupported) return;
        surface = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        surface.SetTexture("_Grain", Resources.Load<Texture2D>("GamePlay/Card/Table/Grain"));
        surface.SetFloat("_Extent", TablePainter.Extent);
        surface.SetFloat("_CanvasCard", 1);
        surface.SetFloat("_DepthTest", (float)UnityEngine.Rendering.CompareFunction.Always);
    }

    private void OnDisable()
    {
        ResetPose();
        UnmountPrint();
        if (surface) Destroy(surface);
        surface = null;
        if (slot) slot.texture = null;
        if (ink) RenderTexture.ReleaseTemporary(ink);
        ink = null;
    }

    // The standard list image crops the shadow gutter. Expand around its centre so the
    // exposed paper keeps its original size and the permanent hit area never moves.
    private void MountPrint(RawImage face)
    {
        UnmountPrint();
        if (!face || !surface) return;
        printedCard = face;
        var rect = face.rectTransform;
        anchorMin = rect.anchorMin;
        anchorMax = rect.anchorMax;
        crop = face.uvRect;
        var center = (anchorMin + anchorMax) * .5f;
        var half = (anchorMax - anchorMin) * (.5f * TablePainter.Extent);
        rect.anchorMin = center - half;
        rect.anchorMax = center + half;
        face.uvRect = new Rect(0, 0, 1, 1);
        face.material = surface;
        surface.SetTexture("_Surface", face.texture);
        shadow.enabled = false;
        printedLift = -1;
    }

    private void UnmountPrint()
    {
        if (printedCard)
        {
            printedCard.rectTransform.anchorMin = anchorMin;
            printedCard.rectTransform.anchorMax = anchorMax;
            printedCard.uvRect = crop;
            printedCard.material = null;
        }
        if (shadow) shadow.enabled = useShadow;
        printedCard = null;
    }

    private void Relight()
    {
        if (!printedCard || !printedCard.texture) return;
        var canvas = slot.canvas;
        var camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, card.position);
        var viewport = new Vector2(screen.x / Screen.width, screen.y / Screen.height);
        float light = motion.Illumination;
        if (Mathf.Abs(light - printedLift) < .025f && (viewport - printedPosition).sqrMagnitude < .000002f) return;
        module.RelightPrint(viewport, light);
        printedPosition = viewport;
        printedLift = light;
    }

    public void OnPointerMove(PointerEventData e)
    {
        if (pointer.HasValue) return;
        var hit = slot.rectTransform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hit, e.position, e.enterEventCamera, out var point))
            lightPoint = (point - hit.rect.center) / hit.rect.size;
    }

    public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

    public void OnPointerDown(PointerEventData e)
    {
        if (pointer.HasValue || e.button != PointerEventData.InputButton.Left) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(plane, e.position,
                e.pressEventCamera, out cursor)) return;
        grip = card.InverseTransformPoint(plane.TransformPoint(cursor));
        previousCursor = cursor;
        pointer = e.pointerId;
        returning = false;
        releaseTime = 0;
        e.eligibleForClick = false;
        dragShield.enabled = true;
        UISoundEffect.PlaySound(pickClip);
    }

    public void OnDrag(PointerEventData e)
    {
        if (pointer == e.pointerId && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                plane, e.position, e.pressEventCamera, out var point)) cursor = point;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (pointer != e.pointerId || e.button != PointerEventData.InputButton.Left) return;
        pointer = null;
        dragShield.enabled = false;
        released = card.anchoredPosition;
        releaseTime = Time.unscaledTime;
        returning = true;
    }

    public void OnEndDrag(PointerEventData e) => OnPointerUp(e);

    private void LateUpdate()
    {
        var face = module.PrintedFace;
        if (face != printedCard || (printedCard && surface.GetTexture("_Surface") != printedCard.texture))
            MountPrint(face);

        bool held = pointer.HasValue;
        bool over = feedback.IsHovered && !held && !returning;
        bool changing = motion.Step(over, held, false, lightPoint, 0, releaseTime);
        if (!changing && !returning && (!printedCard || printedLift >= 0)) return;
        float dt = Mathf.Max(.001f, Time.unscaledDeltaTime);
        float units = Mathf.Max(1, slot.rectTransform.rect.height / CardTableLayout.Height);
        float speed = held ? (cursor.x - previousCursor.x) / (units * dt) : 0;
        previousCursor = cursor;
        tilt = held || returning ? CardSurfaceMotion.Tilt(tilt, speed, dt) : 0;
        card.localRotation = rotation * Quaternion.AngleAxis(tilt * Mathf.Rad2Deg, Vector3.forward);
        card.localScale = size * (1 + motion.Zoom());

        if (held)
        {
            // Scaling and turning must leave the grabbed point directly under the pointer.
            Vector2 heldPoint = plane.InverseTransformPoint(card.TransformPoint(grip));
            card.anchoredPosition += cursor - heldPoint;
        }
        else if (returning)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - releaseTime) / CardSurfaceMotion.ReturnTime);
            card.anchoredPosition = Vector2.Lerp(home, released, Mathf.Pow(1 - t, 3))
                + Vector2.up * (units * CardSurfaceMotion.Flex(t));
            if (t >= 1)
            {
                card.anchoredPosition = home;
                card.localRotation = rotation;
                tilt = 0;
                returning = false;
                UISoundEffect.PlaySound(placeClip);
            }
        }
        else card.anchoredPosition = home + Vector2.up * (units * motion.Rise());

        if (printedCard)
        {
            motion.Apply(surface, new Vector4(0, 0, tilt, 0));
            Relight();
        }
        else
        {
            shadow.rectTransform.anchoredPosition = shadowHome + new Vector2(10, -14) * motion.Illumination;
            shadow.color = new Color(shade.r, shade.g, shade.b, shade.a * (1 - motion.Illumination * .44f));
        }
    }

    public void OnCancel(BaseEventData e) => ResetPose();
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ResetPose();
    }

    private void ResetPose()
    {
        pointer = null;
        motion = default;
        releaseTime = tilt = 0;
        returning = false;
        lightPoint = Vector2.zero;
        if (surface) motion.Apply(surface, Vector4.zero);
        printedLift = -1;
        if (dragShield) dragShield.enabled = false;
        if (card)
        {
            card.anchoredPosition = home;
            card.localScale = size;
            card.localRotation = rotation;
        }
        if (shadow)
        {
            shadow.rectTransform.anchoredPosition = shadowHome;
            shadow.color = shade;
        }
    }
}
