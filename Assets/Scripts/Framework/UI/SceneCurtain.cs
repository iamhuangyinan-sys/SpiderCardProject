using System.Collections;
using Framework.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Framework.UI
{
    /// <summary>场景遮罩上的双开幕布。合拢后保持最后一帧，直到新场景准备好。</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Image))]
    public sealed class SceneCurtain : MonoBehaviour
    {
        [SerializeField] private AudioClip closeClip;
        [SerializeField] private AudioClip openClip;

        private static readonly int Motion = Shader.PropertyToID("_Motion");
        private Material _material;
        private EventSystem _navigation;

        internal bool CanPlay
        {
            get
            {
                var source = GetComponent<Image>().material;
                return source != null && source.shader.isSupported && source.HasProperty(Motion);
            }
        }

        private void Awake()
        {
            var image = GetComponent<Image>();
            _material = new Material(image.material) { hideFlags = HideFlags.DontSave };
            _material.SetVector(Motion, Vector4.zero);
            image.material = _material;
        }

        // 全屏 Image 只拦截指针，合幕期间也要阻止手柄提交旧菜单的选中项。
        private void OnEnable()
        {
            var events = EventSystem.current;
            if (events == null || !events.sendNavigationEvents) return;
            _navigation = events;
            _navigation.sendNavigationEvents = false;
            _navigation.SetSelectedGameObject(null);
        }

        private void OnDisable()
        {
            if (_navigation != null) _navigation.sendNavigationEvents = true;
            _navigation = null;
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        internal IEnumerator Play(bool closing)
        {
            SoundManager.Instance.PlayClip(closing ? closeClip : openClip);
            float duration = closing ? 0.96f : 0.98f;
            float elapsed = 0f;
            while (true)
            {
                // 开幕先解开搭扣。布边先行，底部按速度滞后，停稳后缝隙完全消失。
                float t = closing ? Mathf.Clamp01(elapsed / 0.74f)
                                  : 1f - Mathf.InverseLerp(0.12f, duration, elapsed);
                float coverage = Mathf.SmoothStep(0f, 1f, t);
                float speed = (closing ? 1f : -1f) * 4f * t * (1f - t);
                float clasp = closing ? Mathf.InverseLerp(0.60f, 0.81f, elapsed)
                                      : 1f - Mathf.InverseLerp(0f, 0.16f, elapsed);
                float gleam = closing ? Mathf.InverseLerp(0.70f, duration, elapsed) : 1f;
                _material.SetVector(Motion, new Vector4(coverage, speed, Mathf.SmoothStep(0f, 1f, clasp), gleam));

                if (elapsed >= duration) yield break;
                yield return null;
                // 场景激活后的首帧可能耗时较长，避免一次跳过整段开幕。
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            }
        }
    }
}
