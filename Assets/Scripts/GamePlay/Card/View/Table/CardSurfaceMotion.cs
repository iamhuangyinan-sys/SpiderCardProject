using UnityEngine;

namespace SpiderCard.Table
{
    /// <summary>牌桌与菜单共用的纸面响应。各自的宿主负责命中测试和坐标系。</summary>
    internal struct CardSurfaceMotion
    {
        internal const float ReturnTime = .17f;
        internal const float ContactTime = .11f;
        private const float WakeTime = .48f;
        internal static readonly int LightResponse = Shader.PropertyToID("_Light");
        internal static readonly int Pose = Shader.PropertyToID("_Pose");
        internal static readonly int Feedback = Shader.PropertyToID("_Feedback");
        private Vector2 pointer;
        private float hot, lift, press, target, landing, sweep;
        private bool wasOver;

        internal float Illumination => Mathf.Max(lift, hot * .53f);
        internal Vector4 Light => new(pointer.x, pointer.y, landing, sweep);
        internal Vector4 Response => new(target, lift, hot, press);
        internal float Zoom(float hover = .027f) => hover * hot + .059f * lift - .034f * press;
        internal float Rise(float hover = .055f) => hover * hot + .119f * lift - .054f * press;

        internal static float Tilt(float current, float speed, float dt) =>
            Mathf.Lerp(current, Mathf.Clamp(-speed * .0028f, -.057f, .057f), 1 - Mathf.Exp(-16 * dt));

        internal static float Flex(float t) => .038f * Mathf.Sin(2 * Mathf.PI * t) * (1 - t);

        private static float Ease(float current, float to, float rate)
        {
            float value = Mathf.Lerp(current, to, 1 - Mathf.Exp(-rate * Time.unscaledDeltaTime));
            return Mathf.Abs(value - to) < .002f ? to : value;
        }

        // 只在状态变化时提交材质。归位后仍需画完这一次触桌的余尘。
        internal bool Step(bool over, bool held, bool down, Vector2 point, float aim, float releasedAt)
        {
            float age = Time.unscaledTime - releasedAt;
            bool settling = releasedAt > 0 && !held && age < ContactTime + WakeTime;
            if (!over && !held && !down && !settling && aim == 0 && hot == 0 && lift == 0 &&
                press == 0 && target == 0 && sweep == 0 && landing == 0 && !wasOver) return false;

            if (over && !wasOver) sweep = 1;
            wasOver = over;
            hot = Ease(hot, over ? 1 : 0, 22);
            lift = Ease(lift, held ? 1 : 0, held ? 24 : 19);
            target = Ease(target, aim, 26);
            press = Ease(down ? 1 : press, 0, 13);
            sweep = Mathf.MoveTowards(sweep, 0, Time.unscaledDeltaTime * 3.6f);
            if (over)
            {
                point.x = Mathf.Clamp(point.x, -.5f, .5f);
                point.y = Mathf.Clamp(point.y, -.5f, .5f);
                pointer = Vector2.Lerp(pointer, point, 1 - Mathf.Exp(-22 * Time.unscaledDeltaTime));
            }
            landing = settling && age >= ContactTime ? Mathf.Clamp01(1 - (age - ContactTime) / WakeTime) : 0;
            return true;
        }

        internal void Apply(Material material, Vector4 pose)
        {
            material.SetVector(LightResponse, Light);
            material.SetVector(Pose, pose);
            material.SetVector(Feedback, Response);
        }
    }
}
