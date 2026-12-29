// Unity CLI script run 用的 Play Mode 样本。只在未确认初始牌组时摆牌，不启动或保存整局。
using System;
using System.Linq;
using Framework;
using Framework.Event;
using Framework.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class DrawCallProbe
{
    public static void Enter()
    {
        if (!Application.isPlaying || !UIManager.Instance.IsOpen<BeginPanel>() || SceneController.Instance.IsLoading)
            throw new InvalidOperationException("请在主菜单稳定后执行。");
        CardGameEntry.RequestNewRun = true;
        SceneController.Instance.LoadScene("CardGameScene");
    }

    public static void Table()
    {
        if (!Application.isPlaying || !CardGameEntry.IsInCardScene || RunManager.Instance.HasStarted ||
            !UIManager.Instance.IsOpen<BeginBuildPanel>() || SceneController.Instance.IsLoading)
            throw new InvalidOperationException("请先用 Enter 进入初始牌组界面。");
        var ui = UIManager.Instance;
        ui.Hide(ui.GetPanel<BeginBuildPanel>());
        var store = CardsStore.Instance;
        store.columnCount = 12;
        store.pocketCount = 2;
        store.Clear();
        for (int col = 0; col < 12; col++)
        for (int row = 0; row < 6; row++)
        {
            var card = CardFactory.Create((col + row) % 4, (col + row) % 13 + 1);
            card.isFaceUp = row > 1;
            store.columns[col].Add(card);
        }
        for (int i = 0; i < 25; i++) store.drawPile.Push(CardFactory.Create(i % 4, i % 13 + 1));
        CardViewManager.Instance.SetTableVisible(true);
        EventManager.Instance.Dispatch(E_EventEnum.OnTableChanged);
    }

    public static void Deck()
    {
        if (!Application.isPlaying || !CardGameEntry.IsInCardScene || RunManager.Instance.HasStarted ||
            CardsStore.Instance.columns.Sum(c => c.Count) != 72)
            throw new InvalidOperationException("请先执行 Table。");
        var deck = Enumerable.Range(0, 52).Select(i => CardDef.Create(i / 13, i % 13 + 1)).ToList();
        ShowCardsPanel.ShowDeck(deck, string.Empty);
    }

    public static string Read()
    {
        var prints = UnityEngine.Object.FindObjectsByType<RawImage>()
            .Where(x => x.name == "CardPrint" && x.enabled).ToArray();
        return $"{UnityStats.screenRes}, draws={UnityStats.drawCalls}, passes={UnityStats.setPassCalls}, " +
               $"instanced draws={UnityStats.standardInstancedDrawCalls}, instances={UnityStats.standardInstancedInstances}, " +
               $"UI prints={prints.Length}, textures={prints.Select(x => x.texture).Distinct().Count()}";
    }
}
