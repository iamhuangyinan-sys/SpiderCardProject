using UnityEngine;
using Framework.Res;
using Framework.Mgr;

namespace Framework.Audio
{
    /// <summary>
    /// 背景音乐管理器 —— 常驻两路循环播放器，换曲时交叉淡化。
    ///
    /// 使用方式：
    ///   BgmManager.Instance.Play("RubyClasp");
    ///   BgmManager.Instance.Pause();
    ///   BgmManager.Instance.Resume();
    ///   BgmManager.Instance.Stop();
    ///   BgmManager.Instance.SetVolume(0.5f);
    /// </summary>
    public class BgmManager : ManagerBase<BgmManager>
    {
        private const string BGM_ROOT = "Audio/BGM/";
        private const float FadeSeconds = 1f;
        private const float InterruptedFadeSeconds = .15f;

        private sealed class Channel
        {
            public readonly AudioSource Source;
            public string Path;
            public float Fade;

            public Channel(GameObject root)
            {
                Source = root.AddComponent<AudioSource>();
                Source.loop = true;
                Source.playOnAwake = false;
                Source.volume = 0f;
            }

            public void Release()
            {
                if (Path == null) return;
                if (Source != null)
                {
                    Source.Stop();
                    Source.clip = null;
                }
                ResManager.Instance.UnloadAsset<AudioClip>(Path, isDel: true);
                Path = null;
                Fade = 0f;
            }
        }

        private GameObject _bgmGo;
        private Channel _current;
        private Channel _outgoing;
        private string _pendingPath;
        private AudioClip _pendingClip;
        private bool _paused;
        private float _volume = 1f;

        protected override void OnInit()
        {
            _bgmGo = new GameObject("[BGM]");
            Object.DontDestroyOnLoad(_bgmGo);
            _current = new Channel(_bgmGo);
            _outgoing = new Channel(_bgmGo);
            MonoManager.Instance.OnUpdate += UpdateFade;
        }

        protected override void OnDispose()
        {
            var mono = MonoManager.InstanceOrNull;
            if (mono != null) mono.OnUpdate -= UpdateFade;
            Stop();
            if (_bgmGo != null)
                Object.Destroy(_bgmGo);
        }

        // ==================== 播放控制 ====================

        /// <summary>新曲加载完成前继续播放原曲。重复请求同曲时保留播放进度。</summary>
        /// <param name="name">BGM 文件名（不含路径和扩展名），如 "RubyClasp"</param>
        public void Play(string name)
        {
            string fullPath = BGM_ROOT + name;

            if (fullPath != _pendingPath) CancelPending();
            if (_paused) Resume();
            if (fullPath == CurrentPath) return;

            if (fullPath == _outgoing.Path)
            {
                // 淡出途中切回，直接从两路当前音量反向过渡。
                (_current, _outgoing) = (_outgoing, _current);
                return;
            }

            _pendingPath = fullPath;
            ResManager.Instance.LoadAsync<AudioClip>(fullPath, OnLoaded);
        }

        private void CancelPending()
        {
            if (_pendingPath == null) return;
            // 同时撤销排队中的回调，快速切回同名曲目时也只响应最后一次请求。
            ResManager.Instance.UnloadAsset<AudioClip>(_pendingPath, isDel: true, callBack: OnLoaded);
            _pendingPath = null;
            _pendingClip = null;
        }

        private void OnLoaded(AudioClip clip)
        {
            if (clip == null)
            {
                Debug.LogError($"[BgmManager] 音频不存在: Resources/{_pendingPath}");
                CancelPending();
                return;
            }

            _pendingClip = clip;
            TryStartPending();
        }

        private void TryStartPending()
        {
            if (_paused || _pendingClip == null || _outgoing.Path != null) return;
            if (_current.Path != null) (_current, _outgoing) = (_outgoing, _current);
            _current.Path = _pendingPath;
            _current.Source.clip = _pendingClip;
            _current.Source.volume = 0f;
            _current.Source.Play();
            _pendingPath = null;
            _pendingClip = null;
            Debug.Log($"[BgmManager] 播放: {_current.Path}");
        }

        private void UpdateFade()
        {
            if (_paused || _current.Path == null || (_current.Fade >= 1f && _outgoing.Path == null)) return;

            // 第三首已就绪时加快当前过渡，等一路静音后再复用它。
            float duration = _pendingClip != null ? InterruptedFadeSeconds : FadeSeconds;
            _current.Fade = Mathf.Min(1f, _current.Fade + Time.unscaledDeltaTime / duration);
            _outgoing.Fade = Mathf.Min(_outgoing.Fade, 1f - _current.Fade);
            ApplyVolume();
            if (_current.Fade < 1f) return;
            _outgoing.Release();
            TryStartPending();
        }

        private void ApplyVolume()
        {
            // 等功率交叉淡化，滑杆调整只改变两路的总增益。
            _current.Source.volume = _volume * Mathf.Sin(_current.Fade * Mathf.PI * .5f);
            _outgoing.Source.volume = _volume * Mathf.Sin(_outgoing.Fade * Mathf.PI * .5f);
        }

        /// <summary>
        /// 暂停
        /// </summary>
        public void Pause()
        {
            _paused = true;
            _current.Source.Pause();
            _outgoing.Source.Pause();
        }

        /// <summary>
        /// 继续播放
        /// </summary>
        public void Resume()
        {
            _paused = false;
            _current.Source.UnPause();
            _outgoing.Source.UnPause();
            TryStartPending();
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            _paused = false;
            CancelPending();
            _current?.Release();
            _outgoing?.Release();
        }

        // ==================== 音量 ====================

        /// <summary>
        /// 设置音量（0 ~ 1）
        /// </summary>
        public void SetVolume(float volume)
        {
            _volume = Mathf.Clamp01(volume);
            ApplyVolume();
        }

        /// <summary>
        /// 获取当前音量
        /// </summary>
        public float GetVolume() => _volume;

        // ==================== 状态 ====================

        /// <summary> 是否正在播放 </summary>
        public bool IsPlaying => _bgmGo != null && (_current.Source.isPlaying || _outgoing.Source.isPlaying);

        /// <summary> 当前播放的音频路径 </summary>
        public string CurrentPath => _pendingPath ?? _current?.Path;
    }
}
