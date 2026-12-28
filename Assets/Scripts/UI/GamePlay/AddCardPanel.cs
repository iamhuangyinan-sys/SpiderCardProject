using System.Collections.Generic;
using DG.Tweening;
using Framework.Event;
using Framework.Res;
using Framework.UI;
using UnityEngine;
using UnityEngine.UI;

public partial class AddCardPanel : CardTrayPanel
{
    [SerializeField, Tooltip("购买加牌选项后，候选牌开始出现时播放，留空静音")]
    private AudioClip offerRevealClip = null;

    private const string ItemPath = "Prefab/UI/GamePlay/Module/AddCardItemModule";
    private const string RewardItemPath = "Prefab/UI/GamePlay/Item/ShopCardItem";
    private const float CardTransitionOffset = 24f;
    private const float OfferExitDuration = 0.12f;
    private const float RewardEnterDuration = 0.16f;
    private readonly List<AddCardItemModule> _items = new();
    private readonly List<CanvasGroup> _rewardSlots = new();
    private readonly List<ShopCardItem> _rewardItems = new();
    private GameObject _itemPrefab;
    private GameObject _rewardPrefab;
    private CanvasGroup _cardListGroup;
    private Vector2 _cardListPosition;
    private Tween _cardTransition;
    private bool _claimAnimating;

    protected override void OnOpen()
    {
        _itemPrefab = ResManager.Instance.Load<GameObject>(ItemPath);
        _rewardPrefab = ResManager.Instance.Load<GameObject>(RewardItemPath);
        _cardListGroup = comps.imgLayout.GetComponent<CanvasGroup>();
        if (_cardListGroup == null) _cardListGroup = comps.imgLayout.gameObject.AddComponent<CanvasGroup>();
        _cardListPosition = comps.imgLayout.rectTransform.anchoredPosition;
        comps.btnSkip.onClick.AddListener(Skip);
        EventManager.Instance.AddListener(E_EventEnum.OnCoinChanged, RefreshPrices);
        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, RefreshTip);
        ShowState();
    }

    protected override void OnShow()
    {
        RestoreCardList();
        ShowState();
    }

    protected override void OnHide() { }

    protected override void OnDisable()
    {
        StopCardTransition();
        ClearRewardItems();
        base.OnDisable();
    }

    protected override bool OnPanelClosing()
    {
        StopCardTransition();
        return base.OnPanelClosing();
    }

    protected override void OnClose()
    {
        comps.btnSkip.onClick.RemoveListener(Skip);
        EventManager.Instance.RemoveListener(E_EventEnum.OnCoinChanged, RefreshPrices);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, RefreshTip);
        StopCardTransition();
        ClearRewardItems();
        foreach (var item in _items) Destroy(item.gameObject);
        _items.Clear();
        if (_itemPrefab != null) ResManager.Instance.UnloadAsset<GameObject>(ItemPath);
        if (_rewardPrefab != null) ResManager.Instance.UnloadAsset<GameObject>(RewardItemPath);
        _itemPrefab = null;
        _rewardPrefab = null;
    }

    private void ShowState()
    {
        ClearRewardItems();
        var selection = AddCardLevelManager.Instance.Selection;
        // 购买前固定三类，购买后最多四张候选。保留空槽，领取时不改变其它牌的间距。
        int count = selection?.candidates.Count ?? AddCardLevelManager.Instance.Offers.Count;
        comps.imgLayout.GetComponent<HorizontalLayoutGroup>().spacing = count >= 4 ? 58f : 102f;
        RefreshTip();
        if (selection == null)
        {
            ShowOffers();
            return;
        }

        foreach (var item in _items) item.gameObject.SetActive(false);
        ShowRewards(selection);
    }

    private void RefreshTip()
    {
        var selection = AddCardLevelManager.Instance.Selection;
        if (_claimAnimating && selection == null) return;

        comps.txtTip.text = selection == null
            ? LanguageHelper.Get("ui_addcard_tip")
            : LanguageHelper.Get("ui_addcard_claim_tip", selection.Remaining);
    }

    private void ShowOffers()
    {
        if (_itemPrefab == null) return;

        var offers = AddCardLevelManager.Instance.Offers;
        while (_items.Count < offers.Count)
        {
            var item = Instantiate(_itemPrefab, comps.imgLayout.transform, false);
            _items.Add(item.GetComponent<AddCardItemModule>());
        }

        for (int i = 0; i < _items.Count; i++)
        {
            int index = i;
            var item = _items[i];
            bool visible = i < offers.Count;
            item.gameObject.SetActive(visible);
            if (visible) item.SetOffer(offers[i], () => BuyOffer(index));
        }
    }

    private void BuyOffer(int index)
    {
        var manager = AddCardLevelManager.Instance;
        if (!IsOpen || manager.Selection != null || _rewardPrefab == null) return;
        if (!RunManager.Instance.IsEnough(manager.Offers[index].price))
        {
            TipHelper.Show(LanguageHelper.Get("tip_shop_coin_not_enough"));
            return;
        }
        if (!manager.TryBuyOffer(index))
        {
            TipHelper.Show(LanguageHelper.Get("tip_addcard_candidates_unavailable"));
            return;
        }
        PlayCardTransition();
    }

    private void PlayCardTransition()
    {
        var layout = comps.imgLayout.rectTransform;
        var lowered = _cardListPosition - Vector2.up * CardTransitionOffset;
        _cardListGroup.blocksRaycasts = false;
        foreach (var item in _items) item.ResetFeedback();

        // 移动列表容器，牌格仍由内部布局保持原位。
        _cardTransition = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .Append(layout.DOAnchorPos(lowered, OfferExitDuration).SetEase(Ease.InCubic))
            .Join(_cardListGroup.DOFade(0f, OfferExitDuration))
            .AppendCallback(() =>
            {
                ShowState();
                UISoundEffect.PlaySound(offerRevealClip);
            })
            .Append(layout.DOAnchorPos(_cardListPosition, RewardEnterDuration).From(lowered, false).SetEase(Ease.OutCubic))
            .Join(_cardListGroup.DOFade(1f, RewardEnterDuration).From(0f, false))
            .OnComplete(RestoreCardList);
    }

    private void StopCardTransition()
    {
        _cardTransition?.Kill();
        _cardTransition = null;
    }

    private void RestoreCardList()
    {
        _cardTransition = null;
        comps.imgLayout.rectTransform.anchoredPosition = _cardListPosition;
        _cardListGroup.alpha = 1f;
        _cardListGroup.blocksRaycasts = true;
    }

    private void ShowRewards(AddCardRewardSelection selection)
    {
        if (_rewardPrefab == null) return;
        var slotSize = ((RectTransform)_rewardPrefab.transform).sizeDelta;
        for (int i = 0; i < selection.candidates.Count; i++)
        {
            int index = i;
            var slot = new GameObject("RewardSlot", typeof(RectTransform), typeof(CanvasGroup));
            var slotRect = (RectTransform)slot.transform;
            slotRect.SetParent(comps.imgLayout.rectTransform, false);
            slotRect.sizeDelta = slotSize;
            _rewardSlots.Add(slot.GetComponent<CanvasGroup>());
            // 已领牌保留空槽，飞牌和续玩都不会挤动其它候选。
            if (selection.claimedIndices.Contains(index)) continue;

            var item = Instantiate(_rewardPrefab, slotRect, false).GetComponent<ShopCardItem>();
            var rect = item.RectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            item.OnActivate();
            item.BindReward(selection.candidates[i], () => Claim(index), FinishRewardFlight);
            _rewardItems.Add(item);
        }
    }

    private bool Claim(int index)
    {
        if (!IsOpen || _cardTransition != null || _claimAnimating || !AddCardLevelManager.Instance.TryClaim(index)) return false;

        _claimAnimating = true;
        foreach (var slot in _rewardSlots) slot.blocksRaycasts = false;
        RefreshTip();
        return true;
    }

    private void FinishRewardFlight()
    {
        if (!IsOpen || !_claimAnimating) return;

        _claimAnimating = false;
        if (AddCardLevelManager.Instance.Selection == null)
        {
            EventManager.Instance.Dispatch(E_EventEnum.OnAddCardClosed);
            return;
        }
        foreach (var slot in _rewardSlots) slot.blocksRaycasts = true;
    }

    private void ClearRewardItems()
    {
        _claimAnimating = false;
        foreach (var item in _rewardItems)
        {
            if (item == null) continue;
            item.gameObject.SetActive(false);
            item.OnRecycle();
            Destroy(item.gameObject);
        }
        _rewardItems.Clear();
        foreach (var slot in _rewardSlots)
        {
            slot.gameObject.SetActive(false);
            Destroy(slot.gameObject);
        }
        _rewardSlots.Clear();
    }

    private void Skip()
    {
        if (!_claimAnimating && _cardTransition == null) AddCardLevelManager.Instance.Skip();
    }

    private void RefreshPrices()
    {
        foreach (var item in _items) item.RefreshPrice();
    }
}
