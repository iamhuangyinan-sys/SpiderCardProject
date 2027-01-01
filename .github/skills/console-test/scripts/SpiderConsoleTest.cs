// 由 Unity CLI 的 script run 编译，仅供编辑器测试，不进入 Assets。
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Framework;
using Framework.Save;
using Framework.UI;
using UnityEditor;
using UnityEngine;

public static class SpiderConsoleTest
{
    [Serializable] class Request { public string[] commands, expect; public bool capture, waxedGlovesDemo; }
    [Serializable] class Report
    {
        public bool passed;
        public string error;
        public List<string> steps = new List<string>();
        public int width, height, drawCalls, setPassCalls;
    }

    const E_SaveCustomEnum Key = E_SaveCustomEnum.RunData;
    static string Token => SessionState.GetString("SpiderCard.ConsoleTest", "");

    public static string Run()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (!Application.isPlaying || !Guid.TryParseExact(Token, "N", out _) ||
            (scene != "Main" && scene != "BeginPanelScene"))
            throw new InvalidOperationException("仅供 Invoke-ConsoleTest 的新测试局调用");
        var dir = Path.GetFullPath("Temp/ConsoleTest-" + Token);
        var request = JsonUtility.FromJson<Request>(File.ReadAllText(Path.Combine(dir, "request.json")));
        EditorApplication.playModeStateChanged += ClearSessionOnExit;
        Application.runInBackground = true;
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        MonoManager.Instance.StartCoroutine(RunGuarded(Token, dir, request));
        return dir;
    }

    static void ClearSessionOnExit(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode) return;
        EditorApplication.playModeStateChanged -= ClearSessionOnExit;
        SessionState.EraseString("SpiderCard.ConsoleTest");
    }

    static IEnumerator RunGuarded(string token, string dir, Request request)
    {
        var report = new Report();
        var test = Test(request, dir, report);
        while (Token == token)
        {
            try
            {
                if (!test.MoveNext()) { report.passed = true; break; }
            }
            catch (Exception e) { report.error = e.ToString(); break; }
            yield return test.Current;
        }
        var path = Path.Combine(dir, "result.json");
        File.WriteAllText(path + ".tmp", JsonUtility.ToJson(report, true));
        File.Move(path + ".tmp", path);
    }

    static void Check(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }

    static IEnumerator Test(Request request, string dir, Report report)
    {
        var ui = UIManager.Instance;
        while (!ui.IsOpen<BeginPanel>() || SceneController.Instance.IsLoading) yield return null;
        var save = SaveManager.Instance;
        var file = Path.Combine(dir, "run_data");
        // SaveManager.GetCustomFilePath 使用 Path.Combine，绝对路径会替换默认目录。
        save.RegisterCustom(Key, file);
        Check(!save.HasKey(Key), "测试档必须为空");
        CardGameEntry.RequestNewRun = true;
        SceneController.Instance.LoadScene("CardGameScene");
        while (!CardGameEntry.IsInCardScene || !ui.IsOpen<BeginBuildPanel>() || SceneController.Instance.IsLoading)
            yield return null;

        var deck = Enumerable.Range(0, 92).Select(i => CardDef.Create(i % 4, i % 13 + 1)).ToList();
        Check(!RunManager.Instance.HasStarted && RunManager.Instance.StartNewRun("101", "001", deck, 8291), "开局失败");
        ui.Hide(ui.GetPanel<BeginBuildPanel>());
        var levels = LevelStore.Instance;
        LevelManager.Instance.SelectLevel(levels.allLevels.First(p => levels.IsUnlocked(p.Key) && p.Value.ColumnNum > 0).Key);
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Check(File.Exists(file + ".json"), "没有找到隔离存档");
        if (request.waxedGlovesDemo) PrepareGlovePreview();
        for (int i = 0; i < request.commands.Length; i++)
        {
            var command = request.commands[i];
            var expected = request.expect[i];
            var playing = CardsManager.Instance.IsPlaying;
            var selected = LevelStore.Instance.selectedLevelId;
            var coins = RunManager.Instance.Coin;
            var peek = BuffManager.Instance.GetCount(E_BuffEnum.Peek);
            var grabs = BuffManager.Instance.GetCount(E_BuffEnum.FreeDrag);
            var relics = RelicManager.Instance.Relics.Select(r => r.Id).ToArray();
            var snapshot = File.ReadAllText(file + ".json");
            bool matched = ConsoleCommandManager.Instance.Execute(command, out var output);
            report.steps.Add(command + " → " + (matched ? output : "未匹配"));
            Check(matched && !string.IsNullOrEmpty(expected) && output.StartsWith(expected, StringComparison.Ordinal),
                command + " 预期输出以「" + expected + "」开头");
            var parts = command.ToLowerInvariant().Split(new []{' ', '\t'}, StringSplitOptions.RemoveEmptyEntries);
            if (output.StartsWith("执行失败"))
            {
                Check(coins == RunManager.Instance.Coin && peek == BuffManager.Instance.GetCount(E_BuffEnum.Peek) &&
                      grabs == BuffManager.Instance.GetCount(E_BuffEnum.FreeDrag) &&
                      relics.SequenceEqual(RelicManager.Instance.Relics.Select(r => r.Id)) &&
                      snapshot == File.ReadAllText(file + ".json"), "失败命令改变了游戏状态");
            }
            else if (parts[0] == "coin")
                Check(RunManager.Instance.Coin == coins + int.Parse(parts[1]), "金币增量不符");
            else if (parts.Length == 3 && parts[0] == "add" && parts[1] == "relic")
            {
                Check(RelicHelper.TryGetId(parts[2], out var id) && !relics.Contains(id), "参数或遗物初始状态不符");
                var expectedIds = relics.Append(id).ToArray();
                Check(expectedIds.SequenceEqual(RelicManager.Instance.Relics.Select(r => r.Id)) &&
                      expectedIds.SequenceEqual(save.Load<RunSaveData>(Key).relics.Select(r => r.Id)),
                      "遗物持有或存档不符");
                int addedPeek = playing && id == E_RelicEnum.CatEye ? 2 : 0;
                Check(BuffManager.Instance.GetCount(E_BuffEnum.Peek) == peek + addedPeek, "窥视层数不符");
                int addedGrabs = playing && id == E_RelicEnum.MorningStar ? 1 : 0;
                Check(BuffManager.Instance.GetCount(E_BuffEnum.FreeDrag) == grabs + addedGrabs, "自由抓取次数不符");
                if (id == E_RelicEnum.SlitLens && playing) CheckDrawPile();
            }
            else if (parts[0] == "skip" || parts[0] == "goto")
            {
                yield return null;
                while (SceneController.Instance.IsLoading || !(ui.IsOpen<LevelPanel>() ||
                       ui.IsOpen<LittleShopPanel>() || ui.IsOpen<AddSuitPanel>())) yield return null;
                var current = LevelStore.Instance;
                if (parts[0] == "skip")
                    Check(current.LastClearedLevelId == selected, "未完成当前关卡");
                else
                {
                    var target = parts[1].Split('-');
                    Check(ui.IsOpen<LevelPanel>() && current.currentChapter == int.Parse(target[0]) &&
                          current.currentLayer == int.Parse(target[1]) && RunManager.Instance.Coin == coins &&
                          relics.SequenceEqual(RelicManager.Instance.Relics.Select(r => r.Id)), "跳关后层数或整局资源不符");
                }
            }
            yield return null;
        }

        yield return new WaitForSecondsRealtime(.5f);
        yield return new WaitForEndOfFrame();
        report.width = Screen.width;
        report.height = Screen.height;
        report.drawCalls = UnityStats.drawCalls;
        report.setPassCalls = UnityStats.setPassCalls;
        if (request.capture)
        {
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(dir, "game.png"), screen.EncodeToPNG()); }
            finally { UnityEngine.Object.Destroy(screen); }
        }
    }

    // 避免开局事件洗入牌后改变演示位置。只替换隔离局当前牌桌的三张明牌。
    static void PrepareGlovePreview()
    {
        var table = CardsStore.Instance;
        Check(table.columns.Count >= 3 && table.columns.Take(3).All(c => c.Count > 0 && c.Last().isFaceUp)
              && table.pockets.Any(p => p == null), "缺少演示所需的明牌或空牌包");
        Check(CardHelper.TryGetDef("710002", out var blank, out _), "未找到第三章毒空白牌");
        var seven = CardFactory.Create((int)E_CardSuitEnum.Spades, 7);
        seven.SetAttribute(E_CardAttributeEnum.Poison, true);
        var cards = new[] { seven, CardFactory.Create((int)E_CardSuitEnum.Hearts, 8), CardFactory.Create(blank) };
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].isFaceUp = true;
            table.columns[i][^1] = cards[i];
            Framework.Event.EventManager.Instance.Dispatch<int>(Framework.Event.E_EventEnum.OnColumnChanged, i);
        }
    }

    static void CheckDrawPile()
    {
        var original = CardsStore.Instance.drawPile.ToArray();
        var shown = CardsManager.Instance.GetDrawPileCards(out int count);
        int prefix = Math.Min(3, original.Length);
        var expected = original.Take(prefix).Concat(original.Skip(prefix)
            .OrderBy(c => CardSuitConst.SortKey(c.suits))
            .ThenBy(c => c.ranks.Where(n => n >= 1 && n <= 13).DefaultIfEmpty(int.MaxValue).Min()));
        // 同点同花色允许互换顺序，前三张要和真实出堆对象完全一致。
        Check(count == prefix && shown.Take(prefix).SequenceEqual(original.Take(prefix)) &&
              expected.Select(c => c.def).SequenceEqual(shown.Select(c => c.def)) &&
              original.SequenceEqual(CardsStore.Instance.drawPile), "窄缝镜发牌顺序、余牌排序或原牌堆不符");
    }
}
