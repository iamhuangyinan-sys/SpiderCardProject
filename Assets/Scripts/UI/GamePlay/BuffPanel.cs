using System.Collections.Generic;
using Framework.Event;
using Framework.UI;
using UnityEngine;

public partial class BuffPanel : BasePanel
{
    private IReadOnlyList<KeyValuePair<E_BuffEnum, BuffState>> _buffs;
    private RectTransform _canvas;
    private Vector2 _canvasSize;

    protected override void OnOpen()
    {
        _canvas = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        comps.listBuff.OnItemRender = RenderItem;
        OnShow();
    }

    // UI 层是普通 Transform，不能直接用右上锚点贴根画布。窄屏下牌列更靠上，避开地图按钮。
    private void LateUpdate()
    {
        if (!_canvas || _canvasSize == _canvas.rect.size) return;
        _canvasSize = _canvas.rect.size;
        var strip = (RectTransform)comps.listBuff.transform;
        float halfHeight = strip.rect.height * .5f;
        float topOfCards = _canvasSize.y * (.5f - 177f / 1080f);
        float shiftUp = Mathf.Max(0, topOfCards + halfHeight - strip.anchoredPosition.y);
        float right = Mathf.Min(strip.anchoredPosition.x, _canvasSize.x * .5f - 25f);
        if (shiftUp > 0) right = Mathf.Min(right, 600f);
        RectTransform.anchoredPosition = new Vector2(right - strip.anchoredPosition.x, shiftUp);
    }

    protected override void OnShow()
    {
        EventManager.Instance.AddListener(E_EventEnum.OnBuffChanged, RefreshBuffs);
        RefreshBuffs();
    }

    protected override void OnHide()
    {
        EventManager.Instance.RemoveListener(E_EventEnum.OnBuffChanged, RefreshBuffs);
    }

    protected override void OnClose()
    {
        OnHide();
        comps.listBuff.OnItemRender = null;
        _buffs = null;
    }

    private void RefreshBuffs()
    {
        var previous = _buffs;
        _buffs = BuffManager.Instance.GetActiveBuffs();
        if (previous == null || previous.Count != _buffs.Count)
        {
            comps.listBuff.ItemCount = _buffs.Count;
            return;
        }

        for (int i = 0; i < _buffs.Count; i++)
        {
            if (previous[i].Key != _buffs[i].Key)
            {
                comps.listBuff.ItemCount = _buffs.Count;
                return;
            }
        }

        for (int i = 0; i < _buffs.Count; i++)
        {
            var before = previous[i].Value;
            var after = _buffs[i].Value;
            if (before.Count != after.Count || before.IsActivated != after.IsActivated)
                comps.listBuff.RefreshItem(i);
        }
    }

    private void RenderItem(int index, BaseListItem item)
    {
        if (item is BuffItem buffItem)
        {
            // 格子以右上角为锚点。局部刷新会沿用上次的位置，确保同一个格子不会来回翻转。
            var position = item.RectTransform.anchoredPosition;
            position.x = -Mathf.Abs(position.x);
            item.RectTransform.anchoredPosition = position;
            var buff = _buffs[index];
            buffItem.Bind(buff.Key, buff.Value);
        }
    }
}
