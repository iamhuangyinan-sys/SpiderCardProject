using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 弃牌堆信息 —— 点击按入堆顺序展示弃牌堆中的全部牌
/// 挂在场景中的物体上（需要 Collider 接收点击），一般放在弃牌堆附近
/// </summary>
public class DiscardPileInfoController : MonoBehaviour
{
    [SerializeField, Tooltip("点击查看弃牌堆时播放，留空静音")]
    private AudioClip pressClip = null;

    private Camera _camera;
    private Collider _collider;

    private void Awake()
    {
        _camera = Camera.main;
        _collider = GetComponent<Collider>();
    }

    // 弃牌堆没有发牌操作，整叠牌都可以打开列表。
    public bool Contains(Vector2 screenPoint)
    {
        if (!_camera || !_collider || !transform.parent) return false;
        var ray = _camera.ScreenPointToRay(screenPoint);
        if (Physics.Raycast(ray, out var hit)) return hit.collider == _collider;
        var pile = transform.parent.GetComponent<SpriteRenderer>();
        return pile && pile.bounds.IntersectRay(ray);
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame || _camera == null || _collider == null
            || !CardGameModule.Instance.CanCardInput) return;

        if (!Contains(mouse.position.ReadValue())) return;

        UISoundEffect.PlaySound(pressClip);

        var cards = CardsManager.Instance.GetDiscardPileCards();
        if (cards.Count == 0)
        {
            TipHelper.Show(LanguageHelper.Get("tip_discard_empty"));
            return;
        }

        ShowCardsPanel.ShowCards(cards, LanguageHelper.Get("title_discard_list"));
    }
}
