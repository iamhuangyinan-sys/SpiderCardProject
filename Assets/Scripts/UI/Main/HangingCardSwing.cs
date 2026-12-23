using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class HangingCardSwing : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private float restAngle = -19f;
    [SerializeField] private float initialOffset = 5f;
    [SerializeField, Min(1f)] private float restoringStrength = 28f;
    [SerializeField, Min(0f)] private float damping = 1.8f;
    [SerializeField] private Vector2 kickInterval = new Vector2(4f, 8f);
    [SerializeField] private Vector2 kickStrength = new Vector2(75f, 110f);
    [SerializeField, Min(0f)] private float clickStrength = 120f;
    [SerializeField] private AudioClip pushClip;
    [SerializeField] private RectTransform shadow;
    [SerializeField] private RectTransform shadowFace;
    [SerializeField] private Vector2 shadowOffset = new Vector2(8f, -8f);

    private const float MaxFrameTime = 0.1f;
    private const float MaxStep = 1f / 120f;
    private const float MaxPushVelocity = 180f;

    private readonly System.Random random = new System.Random();
    private float angle;
    private float angularVelocity;
    private float timeToKick;

    private void OnEnable()
    {
        angle = initialOffset;
        angularVelocity = 0f;
        ScheduleKick();
        ApplyRotation();
    }

    private void Update() => Advance(Time.unscaledDeltaTime);

    private void LateUpdate()
    {
        if (shadow == null || shadowFace == null) return;

        // Follow the face in card space but keep the light direction fixed in the parent UI.
        Transform card = transform;
        Rect faceRect = shadowFace.rect;
        Vector3 faceCenter = card.InverseTransformPoint(shadowFace.TransformPoint(faceRect.center));
        Vector3 offset = card.InverseTransformVector(card.parent.TransformVector(shadowOffset));
        shadow.localPosition = faceCenter + offset;

        Vector2 size = card.InverseTransformVector(shadowFace.TransformVector(faceRect.size));
        if (shadow.sizeDelta != size) shadow.sizeDelta = size;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Push(clickStrength);
    }

    private void Advance(float deltaTime)
    {
        float frameTime = Mathf.Min(deltaTime, MaxFrameTime);
        int steps = Mathf.Max(1, Mathf.CeilToInt(frameTime / MaxStep));
        float step = frameTime / steps;

        for (int i = 0; i < steps; i++)
        {
            timeToKick -= step;
            if (timeToKick <= 0f) Push(Sample(kickStrength));

            float acceleration = -restoringStrength * angle - damping * angularVelocity;
            angularVelocity += acceleration * step;
            angle += angularVelocity * step;
        }

        ApplyRotation();
    }

    private void Push(float strength)
    {
        ScheduleKick();

        // Add velocity along the swing and limit how much repeated clicks can accumulate.
        float remainingSpeed = Mathf.Max(0f, MaxPushVelocity - Mathf.Abs(angularVelocity));
        float impulse = Mathf.Clamp(strength, 0f, remainingSpeed);
        if (impulse <= 0f) return;

        angularVelocity += Mathf.Sign(angularVelocity) * impulse;
        UISoundEffect.PlaySound(pushClip);
    }

    private void ScheduleKick() => timeToKick = Mathf.Max(MaxStep, Sample(kickInterval));

    private float Sample(Vector2 range) => Mathf.Lerp(range.x, range.y, (float)random.NextDouble());

    private void ApplyRotation() => transform.localRotation = Quaternion.Euler(0f, 0f, restAngle + angle);
}
