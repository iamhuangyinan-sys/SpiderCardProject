using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using TMPro;
using Attr = E_CardAttributeEnum;
using Object = UnityEngine.Object;

namespace SpiderCard.Table
{
    /// <summary>One camera, one visual state per pooled view. The renderer never moves a hit target.</summary>
    public sealed class TablePresentation : IDisposable
    {
        private enum Kind { Card, Felt, Column, Pocket, Stock, Waste }
        public static bool Enabled { get; set; } = true;
        internal bool UsesPrintedCards => Enabled && _camera && _shader && _shader.isSupported;
        private readonly Dictionary<CardView,Surface> _cards = new();
        private readonly List<Surface> _table = new();
        private readonly Camera _camera;
        private readonly Transform _stock, _waste;
        private (float X, float Top, float Bottom) _divider;
        private readonly List<GameObject> _columns;
        private readonly GameObject _pocketSlot;
        private readonly Shader _shader;
        private readonly Texture2D _grain;
        private TablePainter _painter;
        private CardSurfaceBatch _batch;

        internal TablePresentation(Camera camera, Transform stock, Transform waste,
            List<GameObject> columns, GameObject pocketSlot)
        {
            _camera = camera;
            _stock = stock;
            _waste = waste;
            _columns = columns;
            _pocketSlot = pocketSlot;
            _shader = Resources.Load<Shader>("GamePlay/Card/Table/StudySurface");
            if (!_camera || !_shader || !_shader.isSupported) return;
            _grain = Resources.Load<Texture2D>("GamePlay/Card/Table/Grain");
            // 位移只作用在印刷层，查看区和发牌区的碰撞体始终留在原处。
            foreach (var pile in new[]{stock,waste})
            {
                if (!pile) continue;
                if (pile.TryGetComponent<HoverColliderBehaviour>(out var hover)) hover.VisualOnly = true;
                var label = pile.GetComponentInChildren<TMP_Text>(true);
                if (label)
                {
                    label.fontSize = 3.5f;
                    label.color = new Color(1,.9f,.69f);
                    label.alignment = TextAlignmentOptions.Center;
                    label.transform.localPosition = new Vector3(0,-.58f,-.02f);
                }
            }
            RenderPipelineManager.beginContextRendering += Paint;
            if (Enabled) Start();
        }

        // 金线对齐首排和弃牌槽底边，不随两堆的厚度和悬停变化。
        private (float X, float Top, float Bottom) GetDivider()
        {
            if (!_stock || !_waste || !_stock.gameObject.activeInHierarchy || !_waste.gameObject.activeInHierarchy)
                return default;

            var layout = CardViewManager.Instance.Layout;
            float x = layout.Stock.x + CardTableLayout.Width * layout.SideScale * .5f + .17f;
            float y = layout.First.y + CardTableLayout.Height * layout.Scale * .5f;
            var top = _camera.WorldToViewportPoint(new Vector3(x,y,0));
            var bottom = _camera.WorldToViewportPoint(layout.Waste - Vector3.up * (CardTableLayout.Height * layout.SideScale * .5f));
            return (top.x, top.y, bottom.y);
        }

        private void Start()
        {
            _painter = new TablePainter { Sheet = 1 };
            _batch = CardSurfaceBatch.TryCreate();
            CardView.FaceChanged += Bind;
            Add(GameObject.Find("bg"),Kind.Felt);
            foreach (var slot in _columns) Add(slot,Kind.Column);
            Add(_pocketSlot,Kind.Pocket);
            if (_stock) Add(_stock.gameObject,Kind.Stock);
            if (_waste) Add(_waste.gameObject,Kind.Waste);
            foreach (var view in Object.FindObjectsByType<CardView>())
                if (view.data != null) view.Refresh();
        }

        private void Add(GameObject go, Kind kind)
        {
            if (go && go.TryGetComponent<SpriteRenderer>(out var sprite))
                _table.Add(new Surface(sprite,kind,kind switch
                {
                    Kind.Column => CardSurfaceBatch.Column,
                    Kind.Pocket => CardSurfaceBatch.Pocket,
                    _ => -1
                }));
        }

        private void Stop()
        {
            CardView.FaceChanged -= Bind;
            foreach (var pair in _cards)
            {
                if (pair.Key) pair.Key.ResetStackShift();
                pair.Value.Dispose();
            }
            foreach (var surface in _table) surface.Dispose();
            _cards.Clear();
            _table.Clear();
            _batch?.Dispose();
            _batch = null;
            _painter?.Dispose();
            _painter = null;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginContextRendering -= Paint;
            Stop();
        }

        private void Bind(CardView view, CardDef def, IReadOnlyList<Attr> attributes)
        {
            if (!view.BgRenderer) return;
            if (!_cards.TryGetValue(view,out var surface))
            {
                surface = new Surface(view.BgRenderer,Kind.Card,CardSurfaceBatch.FirstCard + _cards.Count);
                _cards.Add(view,surface);
            }
            surface.Bind(view,def,attributes,_painter);
        }

        private void Paint(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (!_camera || !cameras.Contains(_camera) || !CardGameEntry.IsInCardScene) return;
            if (!Enabled)
            {
                if (_painter != null) Stop();
                return;
            }
            if (_painter == null) Start();
            if (_batch != null && !_batch.Begin(_cards.Count))
            {
                // 设备或数组容量不满足时，已绑定的牌也可直接切回独立材质。
                _batch.Dispose();
                _batch = null;
            }
            bool idle = Mouse.current != null && !CardController.Dragging && CardGameModule.Instance.CanCardInput;
            var hot = idle ? CardController.Topmost(_camera) : null;
            if (hot && hot.data?.isFaceUp != true) hot = null;
            foreach (var surface in _table)
                surface.Update(this,null,null);
            foreach (var pair in _cards)
                if (pair.Key && pair.Key.isActiveAndEnabled)
                    pair.Value.Update(this,pair.Key,hot);
            _batch?.Draw(_camera);
        }

        private sealed class Surface : IDisposable
        {
            private readonly SpriteRenderer _sprite;
            private readonly Material _original;
            private Material _material;
            private RenderTexture _texture;
            private readonly Kind _kind;
            private readonly int _slice;
            private Vector4 _pose;
            private bool _batched;
            private readonly Color _color;
            private readonly HoverColliderBehaviour _hover;
            private readonly HoverColliderBehaviour _eye;
            private float _eyeLight;
            private readonly List<SpriteRenderer> _hidden = new();
            private readonly List<Attr> _attributes = new();
            private CardDef _def;
            private IReadOnlyList<int> _suits, _ranks;
            private bool _dirty = true, _fallback;
            private Vector2 _last;
            private readonly Transform _counter;
            private CardSurfaceMotion _motion;
            private CardData _owner;
            private float _printedLift, _nextTime;
            private int _count = -1;
            private float _pocketStretch;
            private bool _pocketFull;

            internal Surface(SpriteRenderer sprite, Kind kind, int slice)
            {
                _kind = kind;
                _slice = slice;
                _sprite = sprite;
                _color = sprite.color;
                _hover = sprite.GetComponent<HoverColliderBehaviour>();
                _original = sprite.sharedMaterial;
                if (kind == Kind.Stock || kind == Kind.Waste)
                {
                    var label = sprite.GetComponentInChildren<TMP_Text>(true);
                    if (label) _counter = label.transform;
                    // 眼睛和牌背合印，跟随同一个材质变换。原生图标留给关闭印刷的模式。
                    foreach (var area in sprite.GetComponentsInChildren<HoverColliderBehaviour>(true))
                    {
                        if (area == _hover) continue;
                        _eye = area;
                        _eye.VisualOnly = true;
                        var icon = area.GetComponentInChildren<SpriteRenderer>(true);
                        if (icon && !icon.forceRenderingOff)
                        {
                            _hidden.Add(icon);
                            icon.forceRenderingOff = true;
                        }
                        break;
                    }
                }
                if (kind == Kind.Pocket || kind == Kind.Column) sprite.color = Color.white;
            }

            private void CreateStandalone(Shader shader, Texture2D grain)
            {
                bool felt = _kind == Kind.Felt;
                float scale = felt ? 1 : TablePainter.Extent;
                _texture = new RenderTexture(felt ? 1920 : Mathf.RoundToInt(280*scale),
                    felt ? 1080 : Mathf.RoundToInt(380*scale),0,RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
                    useMipMap = !felt, autoGenerateMips = !felt, filterMode = FilterMode.Trilinear
                };
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _material.SetTexture("_Surface",_texture);
                _material.SetTexture("_Grain",grain);
                _material.SetFloat("_Extent",scale);
                _material.SetFloat("_Screen",felt ? 1 : 0);
                _motion.Apply(_material,_pose);
                _dirty = true;
            }

            internal void Bind(CardView view, CardDef def, IReadOnlyList<Attr> attributes, TablePainter painter)
            {
                if (_owner != view.data)
                {
                    _owner = view.data;
                    _motion = default;
                    _pose = Vector4.zero;
                    if (_material) _motion.Apply(_material,_pose);
                }
                _def = def;
                _suits = view.data?.FaceSuits ?? def.suits;
                _ranks = view.data?.displayRanks ?? def.ranks;
                _attributes.Clear();
                if (attributes != null)
                    for (int i=0; i<attributes.Count; i++)
                        if (CardFaceHelper.IsAttributeVisibleInGame(attributes[i])) _attributes.Add(attributes[i]);

                // 仅在印刷器不支持该牌面时保留原生精灵。
                _fallback = def.IsValid && !TablePainter.CanPrint(def,_suits,_ranks);
                if (_fallback)
                {
                    Restore();
                    return;
                }
                if (def.IsValid) painter.PreparePips(_suits,_ranks);
                _dirty = true;
                if (_hidden.Count != 0) return;
                foreach (var part in view.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (part == _sprite || part.forceRenderingOff) continue;
                    _hidden.Add(part);
                    part.forceRenderingOff = true;
                }
            }

            internal void Update(TablePresentation table,CardView view,CardView hot)
            {
                if (!_sprite || !_sprite.gameObject.activeInHierarchy) return;
                if (_fallback)
                {
                    view.ResetStackShift();
                    table._batch?.BreakAt(_sprite);
                    return;
                }
                var painter = table._painter;
                var camera = table._camera;
                var node = _sprite.transform;
                bool felt = _kind == Kind.Felt;
                bool pile = _kind == Kind.Stock || _kind == Kind.Waste;
                if (pile) table._batch?.BreakAt(_sprite);
                var batch = _slice >= 0 ? table._batch : null;
                if (_batched && batch == null) RestoreRenderer();
                _batched = batch != null;
                if (batch == null && !_material) CreateStandalone(table._shader,table._grain);
                bool held = view && view.IsHeld;
                bool over = view && view == hot;
                // 抓起时整串保留当前间距，松手后接着缓动。只改实例姿态，不触发整列重印。
                if (view) view.StepStack(hot);
                Vector2 pos = camera.WorldToViewportPoint(node.position);
                float now = Time.unscaledTime;
                // 只抬高印刷层，命中仍按落点计算。错峰入包时每张牌独立恢复目标层级。
                if (view && view.LandingOrder is int order)
                {
                    if (now - view.LandingTime >= view.LandingDuration)
                    {
                        view.LandingOrder = null;
                        order = view.CurrentSortingOrder;
                    }
                    if (_sprite.sortingOrder != order) _sprite.sortingOrder = order;
                }
                int count = _kind == Kind.Stock ? CardViewManager.Instance.VisibleDrawCount :
                    _kind == Kind.Waste ? CardViewManager.Instance.VisibleDiscardCount : 0;
                if (felt)
                {
                    var divider = table.GetDivider();
                    if (divider != table._divider) _dirty = true;
                    table._divider = divider;
                }
                bool down = pile && count != _count && _count >= 0;
                if (pile)
                {
                    bool hasCards = count > 0;
                    if (hasCards != (_count > 0))
                    {
                        // 仅有查看按钮时才遮住其下方的牌边反光。
                        var eye = TablePainter.PileEyeCenter;
                        _material.SetVector("_PileEye", hasCards
                            ? new Vector4(eye.x,-eye.y,TablePainter.PileEyeRadius,0) : Vector4.zero);
                    }
                    bool inspect = hasCards && _eye && _eye.IsHovering;
                    over = hasCards && (inspect || (_hover && _hover.IsHovering));
                    float light = hasCards ? Mathf.MoveTowards(_eyeLight, inspect ? 1f : 0f, Time.unscaledDeltaTime * 9f) : 0f;
                    if (_eyeLight != light) _dirty = true;
                    _eyeLight = light;
                }
                down |= over && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                float target = CardController.Target == node ? (CardController.Accepts ? 1 : -1) : 0;
                Vector2 point = Vector2.zero;
                if (over && Mouse.current != null)
                {
                    Vector3 local = node.InverseTransformPoint(camera.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
                    if (view) local.y += view.StackShift;
                    point = new Vector2(local.x/CardTableLayout.Width,local.y/CardTableLayout.Height);
                }
                // 触桌光效跟随实际落地时刻。尚未起飞的牌保持松手姿态。
                float effectStart = view && view.ShowLandingEffect
                    ? view.LandingTime + (view.LandingDuration - CardSurfaceMotion.ReturnTime) : 0;
                bool landing = view && (view.LandingOffset != Vector3.zero || view.LandingScale != 0);
                if (_motion.Step(over,held,down,point,target,effectStart) ||
                    _dirty || landing || (view && _pose.y != -view.StackShift))
                {
                    float hoverZoom = pile ? .043f : .027f;
                    float hoverRise = pile ? .06f : .055f;
                    // Centred zoom also moves the top edge. Keep it inside the preceding card's margin.
                    if (view) hoverRise = Mathf.Min(hoverRise,view.HoverRoom-hoverZoom*CardTableLayout.Height*.5f);
                    float rise = _motion.Rise(hoverRise) - (view ? view.StackShift : 0);
                    float zoom = _motion.Zoom(hoverZoom);
                    var offset = Vector3.zero;
                    if (landing)
                    {
                        float t = Mathf.Clamp01((now-view.LandingTime)/view.LandingDuration);
                        float remaining = Mathf.Pow(1-t,3);
                        offset = node.InverseTransformVector(view.LandingOffset)*remaining;
                        zoom += (1+zoom)*view.LandingScale*remaining;
                        rise += CardSurfaceMotion.Flex(t);
                        if (t>=1)
                        {
                            view.LandingOffset = Vector3.zero;
                            view.LandingScale = 0;
                        }
                    }
                    if (_counter) _counter.localPosition = new Vector3(0,rise-.58f*(1+zoom),-.02f);
                    _pose = new Vector4(offset.x,offset.y+rise,held ? view.Tilt : 0,zoom);
                    if (_material) _motion.Apply(_material,_pose);
                }
                // 悬浮只更新实例姿态，牌面和投影无需逐帧重新印刷。
                if (view && view.PeekPose is Vector4 pose)
                {
                    _pose = pose;
                    if (_material) _motion.Apply(_material, _pose);
                }
                batch?.Add(_sprite,_slice,_pose,_motion);
                bool cached = batch != null ? batch.IsPrinted(_slice) : _texture.IsCreated();
                // 双牌压印一直留在槽底，由牌面自然遮挡。只有比例或满包状态变化才需要重印。
                if (_kind == Kind.Pocket)
                {
                    var scale = node.lossyScale;
                    float stretch = scale.y / scale.x;
                    count = CardViewManager.Instance.VisiblePocketCount;
                    bool full = count > 0 && count == CardsStore.Instance.pockets.Count;
                    if (cached && !_dirty && full == _pocketFull &&
                        Mathf.Approximately(stretch,_pocketStretch)) return;
                    _pocketStretch = stretch;
                    _pocketFull = full;
                    _dirty = true;
                }
                else if (batch != null && !view && cached) return;
                float illumination = _motion.Illumination;
                if (!_dirty && cached && (pos-_last).sqrMagnitude < .000002f &&
                    Mathf.Abs(illumination-_printedLift) < .025f && count == _count &&
                    (_attributes.Count == 0 || now < _nextTime)) return;
                var targetTexture = batch?.Scratch ?? _texture;
                switch (_kind)
                {
                    case Kind.Felt:
                        painter.DrawFelt(_texture, table._divider);
                        break;
                    case Kind.Pocket: painter.DrawPocket(targetTexture,_pocketStretch,_pocketFull); break;
                    case Kind.Column: painter.DrawSlot(targetTexture,false); break;
                    case Kind.Stock:
                    case Kind.Waste: painter.DrawStock(_texture,pos,count,illumination,_eyeLight); break;
                    default: painter.DrawLive(targetTexture,pos,_def,_suits,_ranks,_attributes,illumination,view); break;
                }
                if (batch != null) batch.Store(_slice);
                else if (_dirty) _sprite.sharedMaterial = _material;
                _last = pos;
                _count = count;
                _printedLift = illumination;
                _dirty = false;
                _nextTime = now + 1f/30;
            }

            private void RestoreRenderer()
            {
                _sprite.forceRenderingOff = false;
                if (_sprite.sharedMaterial != _original)
                {
                    _sprite.SetPropertyBlock(null);
                    _sprite.sharedMaterial = _original;
                }
                _batched = false;
            }

            private void Restore()
            {
                if (_eye) _eye.VisualOnly = false;
                if (_kind == Kind.Card && _sprite && _sprite.TryGetComponent<CardView>(out var view))
                    _sprite.sortingOrder = view.CurrentSortingOrder;
                if (_counter) _counter.localPosition = new Vector3(0,-.58f,-.02f);
                if (_sprite && _batched) RestoreRenderer();
                if (_sprite && _material && _sprite.sharedMaterial == _material) _sprite.sharedMaterial = _original;
                if (_sprite && (_kind == Kind.Pocket || _kind == Kind.Column)) _sprite.color = _color;
                foreach (var part in _hidden)
                    if (part) part.forceRenderingOff = false;
                _hidden.Clear();
            }

            public void Dispose()
            {
                Restore();
                if (_texture) _texture.Release();
                Object.Destroy(_texture);
                Object.Destroy(_material);
            }
        }
    }
}
