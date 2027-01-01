using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 发牌堆信息 —— 点击展示发牌堆中的全部牌，持有窄缝镜时保留前三张的发牌顺序
/// 挂在场景中的物体上（需要 Collider 接收点击），一般放在发牌堆附近
/// </summary>
public class DrawPileInfoController : MonoBehaviour
{
    [SerializeField, Tooltip("点击查看发牌堆时播放，留空静音")]
    private AudioClip pressClip = null;

    private Camera _camera;
    private Collider _collider;

    private void Awake()
    {
        _camera = Camera.main;
        _collider = GetComponent<Collider>();
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null || !(mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            || _camera == null || _collider == null || CardController.Dragging || !CardGameModule.Instance.CanPileInput) return;

        var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
        if (!Physics.Raycast(ray, out var hit)) return;
        // 左键只有眼睛可查看，其余牌背留给发牌。右键沿用场上牌的查看习惯。
        if (hit.collider != _collider && !(mouse.rightButton.wasPressedThisFrame && hit.collider.transform == transform.parent)) return;

        UISoundEffect.PlaySound(pressClip);

        var cards = CardsManager.Instance.GetDrawPileCards(out int count);
        if (cards.Count == 0)
        {
            TipHelper.Show(LanguageHelper.Get("tip_draw_empty"));
            return;
        }

        string title = count == 0 ? LanguageHelper.Get("title_draw_list") :
            LanguageHelper.Get(count == cards.Count ? "title_draw_ordered" : "title_draw_prefix", count);
        ShowCardsPanel.ShowCards(cards, title, count);
    }
}
