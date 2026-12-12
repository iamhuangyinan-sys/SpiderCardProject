using Framework.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 发牌堆信息 —— 点击展示发牌堆中的全部牌（按花色分组，组内按点数排列）
/// 挂在场景中的物体上（需要 Collider 接收点击），一般放在发牌堆附近
/// </summary>
public class DrawPileInfoController : MonoBehaviour
{
    private Camera _camera;
    private Collider _collider;
    private bool _hovered;

    private void Awake()
    {
        _camera = Camera.main;
        _collider = GetComponent<Collider>();
    }

    private void OnDisable() => _hovered = false;

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || _camera == null || _collider == null || !CardGameModule.Instance.CanCardInput)
        {
            _hovered = false;
            return;
        }

        var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out var hit) || hit.collider != _collider)
        {
            _hovered = false;
            return;
        }

        if (!_hovered)
        {
            _hovered = true;
            SoundManager.Instance.Play(UISoundEffect.DefaultHover);
        }

        if (!mouse.leftButton.wasPressedThisFrame) return;

        SoundManager.Instance.Play("UI/ButtonPressSoft");

        var cards = CardsManager.Instance.GetDrawPileCards();
        if (cards.Count == 0)
        {
            TipHelper.Show(LanguageHelper.Get("tip_draw_empty"));
            return;
        }

        ShowCardsPanel.ShowCards(cards, LanguageHelper.Get("title_draw_list"));
    }
}
