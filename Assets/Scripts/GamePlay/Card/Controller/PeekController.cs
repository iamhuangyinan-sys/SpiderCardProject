using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>选列占用牌桌输入，复查只占用眼睛和浮牌。普通牌在 Update 中处理完毕后才释放选列。</summary>
internal sealed class PeekController
{
    private readonly Camera _camera;
    private readonly List<Mark> _marks = new();
    private CardData _justRevealed;
    private int _pointerFrame = -1;
    private bool _ownsPointer;
    private bool _waitForRelease;

    internal PeekController(Camera camera) => _camera = camera;

    private static CardView View(CardData data) => CardViewManager.Instance.GetView(data);

    // 所有纸牌共享本帧命中，防止在点击浮牌详情时同时抓起背后的明牌。
    internal bool OwnsPointer
    {
        get
        {
            if (_waitForRelease) return true;
            if (_marks.Count == 0 || !_camera || Mouse.current == null || CardController.Dragging) return false;
            if (_pointerFrame == Time.frameCount) return _ownsPointer;
            _pointerFrame = Time.frameCount;
            var world = _camera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            foreach (var mark in _marks)
                if (mark.Contains(world, Vector2.zero, out _)) return _ownsPointer = true;
            return _ownsPointer = false;
        }
    }

    internal void Clear()
    {
        foreach (var mark in _marks) Remove(mark);
        _marks.Clear();
        _justRevealed = null;
        _pointerFrame = -1;
        _waitForRelease = false;
    }

    private static void Remove(Mark mark)
    {
        mark.Hide();
        var view = View(mark.Data);
        if (view) view.SetPeekEye(0, false);
    }

    internal void Tick()
    {
        if (!_camera || !CardGameEntry.IsInCardScene) return;
        var cards = CardsManager.Instance;
        var mouse = Mouse.current;
        bool selecting = BuffManager.Instance.IsActivated(E_BuffEnum.Peek);
        if (_waitForRelease && (mouse == null || !mouse.leftButton.isPressed && !mouse.rightButton.isPressed))
            _waitForRelease = false;
        if (mouse == null || !CardGameModule.Instance.CanPeek || CardController.Dragging)
        {
            if (selecting) cards.TogglePeek();
            // 牌桌被遮挡或拖牌时只收起浮牌，已知的眼睛仍印在原牌上。
            _justRevealed = null;
            foreach (var mark in _marks)
            {
                mark.Hide();
                var source = View(mark.Data);
                if (source) source.SetPeekEye(mark.Data.isPeeked ? mark.Band : 0, false);
            }
            return;
        }

        bool left = !_waitForRelease && mouse.leftButton.wasPressedThisFrame;
        bool right = !_waitForRelease && mouse.rightButton.wasPressedThisFrame;
        bool overUI = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        var hit = overUI ? null : CardController.Topmost(_camera);
        int column = hit ? hit.columnIndex : -1;
        bool clicked = left || right;
        if (selecting)
        {
            _justRevealed = null;
            if (right || Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                cards.TogglePeek();
            else if (left && column >= 0)
                _justRevealed = cards.TryPeekColumn(column);
            // 一次选列或右键取消的完整按压只供窥视使用，避免透传给身后的明牌、牌堆。
            if (clicked) _waitForRelease = true;
            selecting = BuffManager.Instance.IsActivated(E_BuffEnum.Peek);
            clicked = false;
        }
        else if (_justRevealed != null && (clicked || column < 0 || !CardsStore.Instance.columns[column].Contains(_justRevealed)))
            _justRevealed = null;

        SyncMarks(selecting);
        if (_marks.Count == 0) return;
        var world = _camera.ScreenToWorldPoint(mouse.position.ReadValue());
        var movement = mouse.delta.ReadValue();
        float bottom = _camera.ViewportToWorldPoint(Vector3.zero).y + .42f;
        foreach (var mark in _marks)
        {
            var view = View(mark.Data);
            bool hover = false;
            if (!selecting && !overUI && mark.Data.isPeeked)
            {
                hover = mark.Contains(world, movement, out bool clickable) || mark.Data == _justRevealed;
                if (clicked && clickable)
                {
                    var data = mark.Data;
                    Clear();
                    ShowOneCardPanel.ShowOne(data.PreviewDef, data.attributes, true);
                    return;
                }
            }
            mark.Step(hover, bottom);
            bool aimed = selecting && !mark.Data.isPeeked && column == view.columnIndex;
            view.SetPeekEye(mark.Band, aimed || hover);
        }
    }

    // 只同步各列紧邻明牌的背面，按牌实例追踪。沉底插入和列高重排均不依赖固定行号。
    private void SyncMarks(bool selecting)
    {
        var columns = CardsStore.Instance.columns;
        int count = 0;
        foreach (var column in columns)
        {
            int row = CardRuleManager.NextHiddenRow(column);
            if (row < 0 || row + 1 >= column.Count) continue;
            var data = column[row];
            if (!selecting && !data.isPeeked) continue;
            var source = View(data);
            var next = View(column[row + 1]);
            if (!source || !next) continue;
            int found = count;
            while (found < _marks.Count && _marks[found].Data != data) found++;
            if (found == _marks.Count) _marks.Add(new Mark(data));
            if (found != count) (_marks[count], _marks[found]) = (_marks[found], _marks[count]);
            float gap = source.transform.InverseTransformPoint(next.transform.position).y;
            _marks[count++].Band = Mathf.Clamp(-gap * 100, 16, 30);
        }
        for (int i = _marks.Count - 1; i >= count; i--)
        {
            Remove(_marks[i]);
            _marks.RemoveAt(i);
        }
    }

    // 每张已知牌独立过渡。快速扫到另一列时，新牌抬起与旧牌落下可以同时发生。
    private sealed class Mark
    {
        public readonly CardData Data;
        public float Band;
        private bool Hot { get; set; }

        private CardView _face;
        private float _openedAt;
        private float _amount;
        private float _velocity;
        private Vector4 _pose;

        public Mark(CardData data) => Data = data;

        public bool Contains(Vector3 world, Vector2 movement, out bool clickable)
        {
            clickable = false;
            var source = View(Data);
            if (!source || Data.isFaceUp || !Data.isPeeked) return false;
            var p = source.transform.InverseTransformPoint(world);
            p.y += source.StackShift;
            if (Mathf.Abs(p.x) < .28f && p.y <= .95f && p.y >= .95f - Band * .01f)
                return clickable = true;
            if (!_face || _amount < .12f) return false;

            // 对显示中的牌反向应用位移、旋转、缩放，透明的旧位置不接收点击。
            var q = _face.transform.InverseTransformPoint(world);
            float x = q.x - _pose.x, y = q.y - _pose.y;
            float c = Mathf.Cos(_pose.z), s = Mathf.Sin(_pose.z);
            if (Mathf.Abs(x * c + y * s) < .7f * (1 + _pose.w) &&
                Mathf.Abs(y * c - x * s) < .95f * (1 + _pose.w))
                return clickable = true;

            // 只在从眼睛往牌面移动时跨过中间的空隙。横向离开不等待。
            return Hot && Mathf.Abs(p.x) < .65f && p.y < .95f - Band * .01f &&
                   y > 0 && movement.y < 0;
        }

        public void Step(bool over, float bottom)
        {
            if (!over && !_face) return;
            Hot = over;
            if (!_face)
            {
                _face = CardPoolManager.Instance.GetCard();
                _face.SetSortingOrder(4800);
                _face.PeekPose = Vector4.zero;
                _face.ShowFace(Data);
                _openedAt = Time.unscaledTime;
            }

            // 反向时沿用当前进度和速度，位移、倾斜、牌面和投影同步过渡。
            _amount = Mathf.SmoothDamp(_amount, over ? 1 : 0, ref _velocity,
                over ? .044f : .034f, Mathf.Infinity, Time.unscaledDeltaTime);
            if (!over && _amount < .008f)
            {
                Hide();
                return;
            }
            if (over && _amount > .999f) { _amount = 1; _velocity = 0; }

            var view = View(Data);
            var source = view.transform;
            float scale = source.lossyScale.x;
            var pos = source.TransformPoint(new Vector3(0, -Band * .01f - .64f - view.StackShift, 0));
            if (pos.y - scale < bottom) pos.y = source.position.y + 2.06f * scale;
            _face.transform.localScale = Vector3.one * scale;
            _face.SetPosition(pos);

            float age = Time.unscaledTime - _openedAt;
            float lift = Mathf.Lerp(-.18f, .034f * Mathf.Sin(age * 2.9f), _amount);
            float angle = (-.073f + .008f * Mathf.Sin(age * 2.1f)) * _amount;
            _pose = new Vector4(0, lift, angle, Mathf.Lerp(-.27f, -.065f, _amount));
            _face.PeekPose = _pose;
            var tint = _face.BgBaseColor;
            tint.a *= _amount;
            _face.BgRenderer.color = tint;
        }

        public void Hide()
        {
            Hot = false;
            _amount = _velocity = 0;
            if (!_face) return;
            _face.BgRenderer.color = _face.BgBaseColor;
            if (CardGameEntry.IsInCardScene) CardPoolManager.Instance.Recycle(_face);
            _face = null;
        }
    }
}
