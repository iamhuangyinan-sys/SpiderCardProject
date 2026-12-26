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
        private enum Kind { Card, Felt, Column, Pocket, Stock, Waste, Info }
        public static bool Enabled { get; set; } = true;
        internal bool UsesPrintedCards => Enabled && _camera && _shader && _shader.isSupported;
        private readonly Dictionary<CardView,Surface> _cards = new();
        private readonly List<Surface> _table = new();
        private readonly Camera _camera;
        private readonly Transform _stock, _waste;
        private readonly List<GameObject> _columns, _pockets;
        private readonly Shader _shader;
        private readonly Texture2D _grain;
        private TablePainter _painter;
        private readonly DiscardPileInfoController _discard;

        internal TablePresentation(Camera camera, Transform stock, Transform waste,
            List<GameObject> columns, List<GameObject> pockets)
        {
            _camera = camera;
            _stock = stock;
            _waste = waste;
            _columns = columns;
            _pockets = pockets;
            _discard = waste ? waste.GetComponentInChildren<DiscardPileInfoController>(true) : null;
            _shader = Resources.Load<Shader>("GamePlay/Card/Table/StudySurface");
            if (!_camera || !_shader || !_shader.isSupported) return;
            _grain = Resources.Load<Texture2D>("GamePlay/Card/Table/Grain");
            // Place the information buttons clear of the count plate. Keep the raycast in front.
            foreach (var pile in new[]{stock,waste})
            {
                if (!pile) continue;
                foreach (var hover in pile.GetComponentsInChildren<HoverColliderBehaviour>(true))
                {
                    hover.VisualOnly = true;
                    if (hover.transform == pile) continue;
                    hover.transform.localPosition = new Vector3(.548f,.792f,-.3f);
                    hover.transform.localScale = Vector3.one*.426f;
                }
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

        private void Start()
        {
            _painter = new TablePainter { Sheet = 1 };
            CardView.FaceChanged += Bind;
            Add(GameObject.Find("bg"),Kind.Felt);
            foreach (var slot in _columns) Add(slot,Kind.Column);
            foreach (var slot in _pockets) Add(slot,Kind.Pocket);
            foreach (var pile in new[]{_stock,_waste})
            {
                if (!pile) continue;
                Add(pile.gameObject,pile == _stock ? Kind.Stock : Kind.Waste);
                foreach (var hover in pile.GetComponentsInChildren<HoverColliderBehaviour>(true))
                    if (hover.transform != pile) Add(hover.gameObject,Kind.Info);
            }
            foreach (var view in Object.FindObjectsByType<CardView>())
                if (view.data != null) view.Refresh();
        }

        private void Add(GameObject go, Kind kind)
        {
            if (go && go.TryGetComponent<SpriteRenderer>(out var sprite))
                _table.Add(new Surface(sprite,kind,_shader,_grain));
        }

        private void Stop()
        {
            CardView.FaceChanged -= Bind;
            foreach (var surface in _cards.Values) surface.Dispose();
            foreach (var surface in _table) surface.Dispose();
            _cards.Clear();
            _table.Clear();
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
                surface = new Surface(view.BgRenderer,Kind.Card,_shader,_grain);
                _cards.Add(view,surface);
            }
            surface.Bind(view,def,attributes);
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
            bool idle = Mouse.current != null && !CardController.Dragging && CardGameModule.Instance.CanCardInput;
            var hot = idle ? CardController.Topmost(_camera) : null;
            bool waste = idle && _discard && _discard.isActiveAndEnabled && _discard.Contains(Mouse.current.position.ReadValue());
            foreach (var surface in _table)
                surface.Update(this,null,false,waste);
            foreach (var pair in _cards)
                if (pair.Key && pair.Key.isActiveAndEnabled)
                    pair.Value.Update(this,pair.Key,hot == pair.Key && pair.Key.data?.isFaceUp == true,false);
        }

        private sealed class Surface : IDisposable
        {
            private readonly SpriteRenderer _sprite;
            private readonly Material _original, _material;
            private readonly RenderTexture _texture;
            private readonly Kind _kind;
            private readonly Color _color;
            private readonly HoverColliderBehaviour _hover;
            private readonly List<SpriteRenderer> _hidden = new();
            private readonly List<Attr> _attributes = new();
            private CardDef _def;
            private IReadOnlyList<int> _suits, _ranks;
            private bool _dirty = true, _fallback;
            private Vector2 _last;
            private readonly Transform _counter;
            private float _exposed;
            private CardSurfaceMotion _motion;
            private CardData _owner;
            private float _printedLift, _nextTime;
            private int _count = -1;

            internal Surface(SpriteRenderer sprite, Kind kind, Shader shader, Texture2D grain)
            {
                _kind = kind;
                _sprite = sprite;
                _color = sprite.color;
                _hover = sprite.GetComponent<HoverColliderBehaviour>();
                _original = sprite.sharedMaterial;
                if (kind == Kind.Stock || kind == Kind.Waste)
                {
                    var label = sprite.GetComponentInChildren<TMP_Text>(true);
                    if (label) _counter = label.transform;
                }
                bool felt = kind == Kind.Felt;
                bool info = kind == Kind.Info;
                if (kind == Kind.Pocket || kind == Kind.Column) sprite.color = Color.white;
                float scale = felt || info ? 1 : TablePainter.Extent;
                _texture = new RenderTexture(felt ? 1920 : info ? 96 : Mathf.RoundToInt(280*scale),
                    felt ? 1080 : info ? 96 : Mathf.RoundToInt(380*scale),0,RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
                    useMipMap = !felt, autoGenerateMips = !felt, filterMode = FilterMode.Trilinear
                };
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _material.SetTexture("_Surface",_texture);
                _material.SetTexture("_Grain",grain);
                _material.SetFloat("_Extent",scale);
                _material.SetFloat("_Screen",felt ? 1 : 0);
            }

            internal void Bind(CardView view, CardDef def, IReadOnlyList<Attr> attributes)
            {
                if (_owner != view.data)
                {
                    _owner = view.data;
                    _motion = default;
                    _motion.Apply(_material,Vector4.zero);
                }
                _def = def;
                _suits = view.data?.displaySuits ?? def.suits;
                _ranks = view.data?.displayRanks ?? def.ranks;
                _attributes.Clear();
                if (attributes != null)
                    for (int i=0; i<attributes.Count; i++)
                        if (CardFaceHelper.IsAttributeVisibleInGame(attributes[i])) _attributes.Add(attributes[i]);

                // Leave unillustrated combinations (e.g. transform cards) in the native renderer.
                _fallback = def.IsValid && !TablePainter.CanPrint(def,_suits,_ranks);
                if (_fallback)
                {
                    Restore();
                    return;
                }
                _dirty = true;
                if (_hidden.Count != 0) return;
                foreach (var part in view.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (part == _sprite || part.forceRenderingOff) continue;
                    _hidden.Add(part);
                    part.forceRenderingOff = true;
                }
            }

            internal void Update(TablePresentation table,CardView view,bool over,bool waste)
            {
                if (_fallback || !_sprite || !_sprite.gameObject.activeInHierarchy) return;
                var painter = table._painter;
                var camera = table._camera;
                var node = _sprite.transform;
                bool felt = _kind == Kind.Felt;
                bool pile = _kind == Kind.Stock || _kind == Kind.Waste;
                bool info = _kind == Kind.Info;
                bool held = view && view.IsHeld;
                Vector2 pos = camera.WorldToViewportPoint(node.position);
                float now = Time.unscaledTime;
                int count = _kind == Kind.Stock ? CardsStore.Instance.drawPile.Count :
                    _kind == Kind.Waste ? CardsStore.Instance.discardPile.Count : 0;
                if (felt && table._stock && table._stock.gameObject.activeInHierarchy)
                    pos = camera.WorldToViewportPoint(table._stock.position);
                bool down = pile && count != _count && _count >= 0;
                if (info || pile) over = _hover && _hover.IsHovering;
                if (_kind == Kind.Waste) over = waste && !(table._discard && table._discard.TryGetComponent<HoverColliderBehaviour>(out var child) && child.IsHovering);
                down |= over && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
                float target = CardController.Target == node ? (CardController.Accepts ? 1 : -1) : 0;
                Vector2 point = Vector2.zero;
                if (over && Mouse.current != null)
                {
                    Vector3 local = node.InverseTransformPoint(camera.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
                    point = new Vector2(local.x/CardTableLayout.Width,local.y/CardTableLayout.Height);
                }
                if (_motion.Step(over,held,down,point,target,view && view.ShowLandingEffect ? view.LandingTime : 0) ||
                    (view && view.LandingOffset != Vector3.zero))
                {
                    float hoverZoom = info ? .157f : pile ? .043f : .027f;
                    float hoverRise = pile ? .092f : info ? 0 : .055f;
                    // Centred zoom also moves the top edge. Keep it inside the preceding card's margin.
                    if (view) hoverRise = Mathf.Min(hoverRise,view.HoverRoom-hoverZoom*CardTableLayout.Height*.5f);
                    float rise = _motion.Rise(hoverRise);
                    float zoom = _motion.Zoom(hoverZoom);
                    var offset = Vector3.zero;
                    if (view && view.LandingOffset != Vector3.zero)
                    {
                        float t = Mathf.Clamp01((now-view.LandingTime)/CardSurfaceMotion.ReturnTime);
                        offset = node.InverseTransformVector(view.LandingOffset)*Mathf.Pow(1-t,3);
                        rise += CardSurfaceMotion.Flex(t);
                        // 碰撞体已归位，印刷牌面仍在飞。只抬高正在回弹的合成图，保留整串的先后顺序。
                        if (!view.ShowLandingEffect)
                        {
                            int order = view.CurrentSortingOrder + (t < 1 ? CardAnimationHelper.FlySortingOffset : 0);
                            if (_sprite.sortingOrder != order) _sprite.sortingOrder = order;
                        }
                        if (t>=1) view.LandingOffset=Vector3.zero;
                    }
                    if (_counter) _counter.localPosition = new Vector3(0,rise-.58f*(1+zoom),-.02f);
                    _motion.Apply(_material,new Vector4(offset.x,offset.y+rise,held ? view.Tilt : 0,zoom),info);
                }
                float illumination = _motion.Illumination;
                float exposed = view && _def.IsValid ? view.ExposedHeight : CardHeaderLayout.Full;
                if (!_dirty && _texture.IsCreated() && Mathf.Approximately(exposed,_exposed) && (pos-_last).sqrMagnitude < .000002f &&
                    Mathf.Abs(illumination-_printedLift) < .025f && count == _count &&
                    (_attributes.Count == 0 || now < _nextTime)) return;
                switch (_kind)
                {
                    case Kind.Felt:
                        painter.DrawFelt(_texture,table._stock && table._stock.gameObject.activeInHierarchy
                            ? pos.x+(.70f*table._stock.lossyScale.x+.17f)/(2*camera.orthographicSize*camera.aspect) : 0);
                        break;
                    case Kind.Pocket:
                    case Kind.Column: painter.DrawSlot(_texture,_kind == Kind.Pocket); break;
                    case Kind.Info: painter.DrawInfo(_texture); break;
                    case Kind.Stock:
                    case Kind.Waste: painter.DrawStock(_texture,pos,count,illumination); break;
                    default: painter.DrawLive(_texture,pos,_def,_suits,_ranks,_attributes,illumination,exposed); break;
                }
                if (_dirty) _sprite.sharedMaterial = _material;
                _exposed = exposed;
                _last = pos;
                _count = count;
                _printedLift = illumination;
                _dirty = false;
                _nextTime = now + 1f/30;
            }

            private void Restore()
            {
                if (_kind == Kind.Card && _sprite && _sprite.TryGetComponent<CardView>(out var view))
                    _sprite.sortingOrder = view.CurrentSortingOrder;
                if (_counter) _counter.localPosition = new Vector3(0,-.58f,-.02f);
                if (_sprite && _sprite.sharedMaterial == _material) _sprite.sharedMaterial = _original;
                if (_sprite && (_kind == Kind.Pocket || _kind == Kind.Column)) _sprite.color = _color;
                foreach (var part in _hidden)
                    if (part) part.forceRenderingOff = false;
                _hidden.Clear();
            }

            public void Dispose()
            {
                Restore();
                _texture.Release();
                Object.Destroy(_texture);
                Object.Destroy(_material);
            }
        }
    }
}
