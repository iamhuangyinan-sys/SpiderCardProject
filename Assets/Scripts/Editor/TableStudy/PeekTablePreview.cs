using System;
using System.Collections;
using Framework;
using Framework.Event;
using Framework.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>仅供 Game 视图试用。停在选初始牌组的阶段，不确认开局，不进入存档流程。</summary>
[InitializeOnLoad]
public static class PeekTablePreview
{
    private const string Menu = "Tools/SpiderCard/暗牌与发牌预览";
    private const string Pending = "SpiderCard.PeekTablePending";

    static PeekTablePreview()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.EraseBool(Pending);
                Application.runInBackground = true;
                EditorApplication.ExecuteMenuItem("Window/General/Game");
                EditorApplication.update += WaitForMenu;
            }
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                EditorApplication.update -= WaitForMenu;
                SessionState.EraseBool(Pending);
            }
        };
    }

    [MenuItem(Menu, true)]
    private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode &&
                                     SceneManager.GetActiveScene().name == "Main";

    [MenuItem(Menu)]
    public static void Open()
    {
        if (!CanOpen()) return;
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    private static void WaitForMenu()
    {
        if (!Application.isPlaying || !UIManager.Instance.IsOpen<BeginPanel>() ||
            SceneController.Instance.IsLoading) return;
        EditorApplication.update -= WaitForMenu;
        MonoManager.Instance.StartCoroutine(Run());
    }

    private static IEnumerator Run()
    {
        CardGameEntry.RequestNewRun = true;
        SceneController.Instance.LoadScene("CardGameScene");
        while (!CardGameEntry.IsInCardScene || SceneController.Instance.IsLoading ||
               !UIManager.Instance.IsOpen<BeginBuildPanel>()) yield return null;
        if (RunManager.Instance.HasStarted) yield break;
        var ui = UIManager.Instance;
        ui.Hide(ui.GetPanel<BeginBuildPanel>());
        foreach (E_RelicEnum relic in Enum.GetValues(typeof(E_RelicEnum)))
            RelicManager.Instance.Add(relic);
        BuffManager.Instance.Add(E_BuffEnum.FreeDrag, 2);
        ui.Show<RelicPanel>();
        ui.Show<BuffPanel>();
        CardViewManager.Instance.SetTableVisible(true);
        CardGameModule.Instance.IsTablePreview = true;
        bool packed = false;
        FillTable(false);
        while (CardGameEntry.IsInCardScene && !RunManager.Instance.HasStarted)
        {
            if (Keyboard.current?.fKey.wasPressedThisFrame == true) FillTable(packed = !packed);
            if (Keyboard.current?.rKey.wasPressedThisFrame == true) FillTable(packed);
            yield return null;
        }
        if (CardGameEntry.IsInCardScene) CardGameModule.Instance.IsTablePreview = false;
    }

    private static void FillTable(bool packed)
    {
        BuffManager.Instance.Remove(E_BuffEnum.Peek);
        BuffManager.Instance.Add(E_BuffEnum.Peek, 2);
        var store = CardsStore.Instance;
        store.columnCount = 12;
        store.pocketCount = 2;
        store.Clear();
        store.needStraightNum = 4;
        int[] dark = { 2, 3, 1, 2, 3, 1, 2, 4, 2, 3, 1, 2 };
        int[] runs = { 1, 2, 1, 1, 2, 3, 1, 2, 3, 1, 4, 2 };
        int[] ranks = { 9, 7, 5, 10, 12, 9, 2, 11, 13, 3, 8, 10 };
        int[] suits = { 0, 3, 3, 2, 1, 0, 3, 2, 0, 1, 3, 1 };
        for (int col = 0; col < store.columnCount; col++)
        {
            var cards = store.columns[col];
            if (packed || col == 8)
            {
                dark[col] = 4;
                runs[col] = 14;
            }
            for (int i = 0; i < dark[col]; i++)
            {
                var def = CardDef.Create((col + i) % 4, (col * 3 + i) % 13 + 1);
                if (col == 3 && i == dark[col] - 1)
                {
                    def = CardDef.Create(1, 9);
                    def.flipSkill = E_FlipSkillEnum.AddDrag;
                }
                if (col == 8 && i == dark[col] - 1)
                {
                    def = CardDef.Create(2, 12);
                    def.flipSkill = E_FlipSkillEnum.ForceDeal;
                }
                cards.Add(CardFactory.Create(def));
            }
            if (col == 3 || col == 8) cards[^1].isPeeked = true;
            for (int i = 0; i < runs[col]; i++)
            {
                var card = runs[col] == 14
                    ? i < 2 ? CardFactory.Create((suits[col] + 1) % 4, 5 - i) : CardFactory.Create(suits[col], 14 - i)
                    : CardFactory.Create(suits[col], ranks[col] - i);
                card.isFaceUp = true;
                cards.Add(card);
            }
        }
        for (int i = 23; i >= 0; i--) store.drawPile.Push(CardFactory.Create(i % 4, i % 13 + 1));
        // 第四张沉底会把第 4 列原有暗牌往下挪，用来检查眼睛是否跟牌。
        store.drawPile.Peek().SetAttribute(E_CardAttributeEnum.Sunk, true);
        store.drawPile.Push(CardFactory.Create(3, 4));
        var sunk = CardFactory.Create(2, 13);
        sunk.SetAttribute(E_CardAttributeEnum.Sunk, true);
        store.drawPile.Push(sunk);
        store.drawPile.Push(CardFactory.Create(0, 8));
        EventManager.Instance.Dispatch(E_EventEnum.OnTableChanged);
        EventManager.Instance.Dispatch<int>(E_EventEnum.OnDrawPileChanged, store.drawPile.Count);
    }
}
