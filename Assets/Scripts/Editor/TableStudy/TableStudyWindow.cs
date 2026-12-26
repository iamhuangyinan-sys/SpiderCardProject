using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using static SpiderCard.Editor.Study.StudyDeal;

namespace SpiderCard.Editor.Study
{
    public sealed class TableStudyWindow : EditorWindow
    {
        private StudyPainter _painter;
        private StudyDeal _deal;
        private RenderTexture _target;
        private double _lastTime, _lastRepaint;
        private float _clock;
        private static readonly string[] Views = { "试手感", "特殊牌", "看叠放", "毒属性", "金边", "四花色", "工艺" };
        private static readonly string[] CourtViews = { "全部", "A", "J", "Q", "K", "黑桃", "红桃", "方块", "梅花" };
        private bool _audio = true, _zoom;
        private int _capture;
        private Vector2 _focus;
        private static readonly MethodInfo PlayClip = typeof(EditorWindow).Assembly
            .GetType("UnityEditor.AudioUtil")?.GetMethod("PlayPreviewClip",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null,
                new[] { typeof(AudioClip),typeof(int),typeof(bool) }, null);

        [MenuItem("Tools/SpiderCard/牌桌美术预览")]
        public static void Open()
        {
            var window = GetWindow<TableStudyWindow>("牌桌美术预览");
            window.minSize = new Vector2(760,475);
            window.Show();
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            wantsMouseEnterLeaveWindow = true;
            _lastTime = EditorApplication.timeSinceStartup;
            ResetDeal();
        }
        private void ResetDeal()
        {
            _deal = new StudyDeal { Sound = Sound };
            _zoom = false;
            Repaint();
        }
        private void Sound(string name)
        {
            if (!_audio || PlayClip == null) return;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Audio/Sound/Card/"+name+".wav");
            if (clip != null) PlayClip.Invoke(null,new object[]{clip,0,false});
        }
        private void OnDisable()
        {
            _painter?.Dispose();
            _painter = null;
            if (_target != null) DestroyImmediate(_target);
        }
        private void OnLostFocus()
        {
            Cancel();
            _deal?.Point(-Vector2.one);
            Repaint();
        }
        private void Cancel()
        {
            _deal?.Release(Vector2.zero,true);
            _zoom = false;
            if (_capture != 0 && GUIUtility.hotControl == _capture) GUIUtility.hotControl = 0;
            _capture = 0;
        }
        private void Update()
        {
            if (_deal == null) return;
            var now = EditorApplication.timeSinceStartup;
            float dt = Mathf.Clamp((float)(now-_lastTime),0,.05f);
            _lastTime = now;
            bool active = _deal.Moving;
            _deal.Step(dt);
            _clock += dt;
            bool animated = _painter != null && (((_painter.Sheet < 4 || _painter.Sheet == 6) && _painter.Effects) || (_painter.Sheet == 0 && _painter.Dust));
            if (active || (animated && focusedWindow == this && now-_lastRepaint > .033))
            {
                _lastRepaint = now;
                Repaint();
            }
        }

        private void Toolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                int mode = GUILayout.Toolbar(_painter.Sheet, Views, EditorStyles.toolbarButton, GUILayout.Width(365));
                if (mode != _painter.Sheet)
                {
                    Cancel();
                    _painter.Sheet = mode;
                }
                GUILayout.Space(7);
                if (mode == 5)
                {
                    _painter.CourtFilter = GUILayout.Toolbar(_painter.CourtFilter,CourtViews,
                        EditorStyles.toolbarButton,GUILayout.Width(360));
                    GUILayout.FlexibleSpace();
                    if (position.width > 890)
                        GUILayout.Label("按点数或花色对照　按住右键放大",EditorStyles.miniLabel);
                    return;
                }
                if (mode == 6)
                {
                    GUILayout.Label("做旧",EditorStyles.miniLabel,GUILayout.Width(30));
                    _painter.Patina = GUILayout.HorizontalSlider(_painter.Patina,0,1.55f,GUILayout.Width(77));
                    GUILayout.Label("光泽",EditorStyles.miniLabel,GUILayout.Width(30));
                    _painter.Gloss = GUILayout.HorizontalSlider(_painter.Gloss,0,1.8f,GUILayout.Width(77));
                    _painter.Effects = GUILayout.Toggle(_painter.Effects,"属性效果",EditorStyles.toolbarButton);
                    if (GUILayout.Button("还原",EditorStyles.toolbarButton))
                    {
                        _painter.Patina = _painter.Gloss = 1;
                        _painter.Rake = -.43f;
                    }
                    GUILayout.FlexibleSpace();
                    if (position.width > 940) GUILayout.Label("左右移动鼠标试光　右键放大",EditorStyles.miniLabel);
                    return;
                }
                if (mode != 3) _painter.Gilding = GUILayout.Toggle(_painter.Gilding,"金墨",EditorStyles.toolbarButton);
                if (mode == 4)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.Label("切换金墨对比原色　按住右键放大",EditorStyles.miniLabel);
                    return;
                }
                _painter.Effects = GUILayout.Toggle(_painter.Effects,"属性效果",EditorStyles.toolbarButton);
                if (mode == 3)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.Label("普通　／　中毒　／　抓起中毒牌　　　按住右键放大",EditorStyles.miniLabel);
                    return;
                }
                if (mode != 0)
                {
                    _painter.Aligned = GUILayout.Toggle(_painter.Aligned,"匹配上方牌",EditorStyles.toolbarButton);
                    GUILayout.FlexibleSpace();
                    if (position.width > 851)
                        GUILayout.Label("尖尾落牌　燕尾翻牌　圆印属性　右键放大",EditorStyles.miniLabel);
                    return;
                }
                if (GUILayout.Button("重置牌桌",EditorStyles.toolbarButton)) ResetDeal();
                GUILayout.Space(12);
                GUILayout.Label("纸面光泽",EditorStyles.miniLabel,GUILayout.Width(55));
                _painter.Gloss = GUILayout.HorizontalSlider(_painter.Gloss,0,1.8f,GUILayout.Width(77));
                GUILayout.Label(_painter.Gloss.ToString("0.00"),EditorStyles.miniLabel,GUILayout.Width(42));
                _painter.Dust = GUILayout.Toggle(_painter.Dust,"微尘",EditorStyles.toolbarButton);
                using (new EditorGUI.DisabledScope(PlayClip == null))
                    _audio = GUILayout.Toggle(_audio && PlayClip != null,"音效",EditorStyles.toolbarButton);
                GUILayout.FlexibleSpace();
                if (position.width > 1090)
                    GUILayout.Label("拖红桃 Q 到左侧牌包试禁放　右键放大　Esc 取消",EditorStyles.miniLabel);
                GUILayout.Space(10);
            }
        }
        private void Pointer(Rect table)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Vector2 p = (e.mousePosition-table.position)*(Width/table.width);
            switch (e.GetTypeForControl(id))
            {
                case EventType.MouseDown when table.Contains(e.mousePosition) && _capture == 0:
                    if (e.button == 0 && _painter.Sheet == 0) _deal.Press(p);
                    else if (e.button == 1) { _zoom = true; _focus = p; }
                    if (!_deal.IsHeld && !_zoom) break;
                    GUIUtility.hotControl = _capture = id;
                    e.Use();
                    break;
                case EventType.MouseDrag when _capture == id:
                    if (_zoom) _focus = p;
                    else _deal.Point(p);
                    e.Use();
                    break;
                case EventType.MouseUp when _capture == id && e.button == (_zoom ? 1 : 0):
                    _deal.Release(p);
                    GUIUtility.hotControl = _capture = 0;
                    _zoom = false;
                    e.Use();
                    break;
                case EventType.MouseMove:
                    if (_painter.Sheet == 0) _deal.Point(p);
                    if (_painter.Sheet == 6) _painter.Rake = -.55f + .58f*Mathf.Clamp(1-2*p.x/Width,-1,1);
                    break;
                case EventType.MouseLeaveWindow:
                    if (_capture == 0) _deal.Point(-Vector2.one);
                    break;
                case EventType.KeyDown when e.keyCode == KeyCode.Escape:
                    Cancel();
                    e.Use();
                    break;
                case EventType.Ignore when _capture != 0:
                    Cancel();
                    break;
                default: return;
            }
            Repaint();
        }

        private void OnGUI()
        {
            _painter ??= new StudyPainter();
            Toolbar();
            float ratio = Mathf.Min(position.width/Width, (position.height-24)/Height);
            if (ratio <= 0) return;
            var table = new Rect((position.width-Width*ratio)*.5f, 23+(position.height-24-Height*ratio)*.5f,
                Width*ratio,Height*ratio);
            Pointer(table);
            if (Event.current.type != EventType.Repaint) return;
            int size = _zoom ? 2880 : Mathf.Clamp(Mathf.RoundToInt(table.width*EditorGUIUtility.pixelsPerPoint/16)*16,1440,2560);
            if (_target == null || _target.width != size)
            {
                if (_target != null) DestroyImmediate(_target);
                _target = new RenderTexture(size,size/16*9,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB)
                    {hideFlags = HideFlags.HideAndDontSave};
            }
            _painter.Render(_target,_deal,_clock);
            var crop = _zoom ? new Rect(Mathf.Clamp(_focus.x/Width-.25f,0,.5f),
                Mathf.Clamp(.75f-_focus.y/Height,0,.5f),.5f,.5f) : new Rect(0,0,1,1);
            GUI.DrawTextureWithTexCoords(table,_target,crop,false);
        }
    }
}
