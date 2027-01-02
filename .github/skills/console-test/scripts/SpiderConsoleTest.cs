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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Events = Framework.Event.EventManager;
using GameEvent = Framework.Event.E_EventEnum;

public static class SpiderConsoleTest
{
    [Serializable] class Request
    {
        public string[] commands, expect;
        public bool capture, waxedGlovesDemo, bridgeClaspDemo, sequenceRewardsDemo, checkSequenceRewards;
        public bool rankRelicsDemo, checkRankRelics;
        public bool freePlaceDemo, checkFreePlace;
        public bool relicShopDemo, checkRelicShop;
        public bool pileFlightDemo, checkPileFlights;
        public bool pocketDemo, checkPocket;
        public bool checkRunSeed;
    }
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

        if (request.checkRunSeed)
        {
            var check = CheckRunSeed(report);
            while (check.MoveNext()) yield return check.Current;
            if (request.capture)
            {
                yield return new WaitForEndOfFrame();
                Capture(Path.Combine(dir, "game.png"));
            }
            yield break;
        }

        var deck = Enumerable.Range(0, 92).Select(i => CardDef.Create(i % 4, i % 13 + 1)).ToList();
        Check(!RunManager.Instance.HasStarted && RunManager.Instance.StartNewRun("101", "001", deck, 8291), "开局失败");
        ui.Hide(ui.GetPanel<BeginBuildPanel>());
        var levels = LevelStore.Instance;
        LevelManager.Instance.SelectLevel(levels.allLevels.First(p => levels.IsUnlocked(p.Key) && p.Value.ColumnNum > 0).Key);
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Check(File.Exists(file + ".json"), "没有找到隔离存档");
        if (request.waxedGlovesDemo) PrepareGlovePreview();
        if (request.bridgeClaspDemo) PrepareBridgePreview();
        if (request.sequenceRewardsDemo) PrepareSequenceRewardsPreview(request.checkSequenceRewards ? 6 : 4);
        if (request.rankRelicsDemo) PrepareRankPreview();
        if (request.freePlaceDemo) PrepareFreePlace();
        if (request.checkFreePlace && request.capture)
        {
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            CaptureRankTable(dir, "before", report);
        }
        if (request.checkRankRelics)
        {
            var columns = CardsStore.Instance.columns;
            var rules = CardRuleManager.Instance;
            Check(!rules.CanMove(rules.GetDraggableCards(columns[0][^1], out _, out _), 1, out _) &&
                  !rules.CanMove(rules.GetDraggableCards(columns[2][^2], out _, out _), 3, out _),
                  "获得遗物前不应允许同点落牌或 K 接 A");
            if (request.capture)
            {
                yield return new WaitForSecondsRealtime(.5f);
                yield return new WaitForEndOfFrame();
                CaptureRankTable(dir, "before", report);
            }
        }
        request.commands ??= Array.Empty<string>();
        for (int i = 0; i < request.commands.Length; i++)
        {
            var command = request.commands[i];
            if (request.checkFreePlace && request.capture && command == "add relic 10015" &&
                !RelicManager.Instance.Has(E_RelicEnum.EveningStar))
            {
                yield return new WaitForSecondsRealtime(.5f);
                yield return new WaitForEndOfFrame();
                CaptureRankTable(dir, "before-star", report);
            }
            var expected = request.expect[i];
            var playing = CardsManager.Instance.IsPlaying;
            var selected = LevelStore.Instance.selectedLevelId;
            var coins = RunManager.Instance.Coin;
            var peek = BuffManager.Instance.GetCount(E_BuffEnum.Peek);
            var grabs = BuffManager.Instance.GetCount(E_BuffEnum.FreeDrag);
            var places = BuffManager.Instance.GetCount(E_BuffEnum.FreePlace);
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
                      places == BuffManager.Instance.GetCount(E_BuffEnum.FreePlace) &&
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
                int addedPlaces = playing && id == E_RelicEnum.EveningStar ? 1 : 0;
                Check(BuffManager.Instance.GetCount(E_BuffEnum.FreePlace) == places + addedPlaces, "自由放下次数不符");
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

        if (request.checkPocket)
        {
            var check = CheckPocket(report, request.capture ? dir : null);
            while (check.MoveNext()) yield return check.Current;
        }
        else if (request.pocketDemo)
        {
            var run = PreparePocket(5);
            Check(CardsManager.Instance.MoveToPocket(run) && CardsStore.Instance.pockets.SequenceEqual(run),
                "演示牌串未按顺序存入牌包");
            report.steps.Add("牌包 5/5，黑桃 9 到 5。可将中间的 7 拖到第二列红心 8 上，再拖回牌包。");
        }
        if (request.pileFlightDemo)
        {
            PreparePileFlights();
            if (request.checkPileFlights)
            {
                // 让相邻 45 ms 的两次落地之间始终至少有一帧可采样，避免截图阻塞使测试跳帧。
                float previous = Time.captureDeltaTime;
                try
                {
                    Time.captureDeltaTime = .02f;
                    var check = CheckPileFlights(report, request.capture ? dir : null);
                    while (check.MoveNext()) yield return check.Current;
                }
                finally { Time.captureDeltaTime = previous; }
            }
        }
        if (request.relicShopDemo)
        {
            var shop = TestRelicShop(request, dir, report);
            while (shop.MoveNext()) yield return shop.Current;
        }
        if (request.checkRankRelics)
        {
            if (request.capture)
            {
                yield return new WaitForSecondsRealtime(.5f);
                yield return new WaitForEndOfFrame();
                CaptureRankTable(dir, "after", report);
                var preview = CaptureRelics(dir, E_RelicEnum.TwinSeals, E_RelicEnum.OuroborosRing);
                while (preview.MoveNext()) yield return preview.Current;
            }
            var check = CheckRankRelics(report);
            while (check.MoveNext()) yield return check.Current;
        }
        if (request.checkFreePlace)
        {
            var check = CheckFreePlace(report, request.capture ? dir : null);
            while (check.MoveNext()) yield return check.Current;
        }
        if (request.checkSequenceRewards)
        {
            var reel = CheckSequenceBadges(0);
            if (request.capture)
            {
                reel.OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.5f);
                yield return new WaitForEndOfFrame();
                Capture(Path.Combine(dir, "reel-hover.png"));
                reel.OnPointerExit(null);
            }
            var check = CheckSequenceRewards(report);
            while (check.MoveNext()) yield return check.Current;
        }
        yield return new WaitForSecondsRealtime(.5f);
        yield return new WaitForEndOfFrame();
        report.width = Screen.width;
        report.height = Screen.height;
        report.drawCalls = UnityStats.drawCalls;
        report.setPassCalls = UnityStats.setPassCalls;
        if (request.capture) Capture(Path.Combine(dir, "game.png"));
    }

    static IEnumerator CheckRunSeed(Report report)
    {
        var ui = UIManager.Instance;
        var build = ui.GetPanel<BeginBuildPanel>();
        while (build.IsTransitioning) yield return null;
        var controls = build.comps;
        controls.btnRight.onClick.Invoke(); // 102
        var previews = new List<CardDef[]>();
        foreach (var input in new[] { "", "123456", "-731", "", "123456" })
        {
            controls.iptSeed.text = input;
            if (previews.Count == 4)
            {
                controls.btnRight.onClick.Invoke();
                controls.btnLeft.onClick.Invoke();
            }
            Check(controls.btnCheck.interactable, "合法种子无法查看");
            controls.btnCheck.onClick.Invoke();
            while (!ui.IsOpen<ShowCardsPanel>() || ui.GetPanel<ShowCardsPanel>().IsTransitioning) yield return null;
            var view = ui.GetPanel<ShowCardsPanel>();
            var cards = new CardDef[view.CardCount];
            for (int i = 0; i < cards.Length; i++)
                Check(view.TryGetCard(i, out cards[i], out _), "无法读取预览牌");
            previews.Add(cards);
            report.steps.Add($"102 预览 {input} → {string.Join("/", cards.Last().ranks)}");
            view.comps.btnClose.onClick.Invoke();
            while (ui.IsOpen<ShowCardsPanel>() || view.IsTransitioning) yield return null;
        }
        Check(previews[0].SequenceEqual(previews[3]), "清空种子未恢复会话牌组");
        Check(!previews[1].SequenceEqual(previews[2]), "切换样本种子后预览未变化");
        Check(previews[1].SequenceEqual(previews[4]), "输入相同种子后牌组不一致");
        controls.btnContinue.onClick.Invoke();
        while (!ui.IsOpen<LevelPanel>() || ui.GetPanel<LevelPanel>().IsTransitioning) yield return null;
        Check(LevelManager.Instance.GetMapSeed() == 123456 && RunManager.Instance.Deck.SequenceEqual(previews[4]),
              "开局种子或实际牌组与预览不符");

        CardsManager.Instance.isTestMode = false;
        string levelId = LevelStore.Instance.unlockedIds.Single();
        LevelManager.Instance.SelectLevel(levelId);
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        string Snapshot()
        {
            var store = CardsStore.Instance;
            string Pile(IEnumerable<CardData> pile) => string.Join("|", pile.Select(c => JsonUtility.ToJson(c.def) + c.isFaceUp));
            return string.Join(";", store.columns.Select(c => Pile(c))) + "#" + Pile(store.drawPile);
        }
        string first = Snapshot();
        var saved = SaveManager.Instance.Load<RunSaveData>(Key);
        Check(saved.selectedLevelId == levelId && saved.deck.SequenceEqual(previews[4]), "隔离档中进关信息不符");
        void EnableShuffle(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (scene.name == "CardGameScene") CardsManager.Instance.isTestMode = false;
        }
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += EnableShuffle;
        try
        {
            SceneController.Instance.LoadScene(SceneController.Instance.CurrentScene);
            while (SceneController.Instance.IsLoading || !CardGameModule.Instance.CanCardInput) yield return null;
        }
        finally { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= EnableShuffle; }
        Check(!CardsManager.Instance.isTestMode && LevelStore.Instance.selectedLevelId == levelId &&
              first == Snapshot(), "续玩重开时，牌列、朝向或发牌堆顺序改变");
        report.steps.Add($"种子 123456 · {levelId} 预览、开局、存档和续玩牌序一致，已启用真实洗牌");
    }

    static void Capture(string path)
    {
        var screen = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(path, screen.EncodeToPNG()); }
        finally { UnityEngine.Object.Destroy(screen); }
    }

    // 用地图上的商店按钮开店。续玩重新载入卡牌场景，不能只在内存里回填商品。
    static IEnumerator TestRelicShop(Request request, string dir, Report report)
    {
        var ui = UIManager.Instance;
        bool Ready<T>() where T : BasePanel => !SceneController.Instance.IsLoading &&
            ui.IsOpen<T>() && !ui.GetPanel<T>().IsTransitioning;
        RunSaveData Saved() => SaveManager.Instance.Load<RunSaveData>(Key);
        ShopRelicModule[] Visible() => ui.GetPanel<ShopPanel>().GetComponentsInChildren<ShopRelicModule>()
            .Where(item => item.comps.imgIcon.isActiveAndEnabled).ToArray();
        void CheckArrival(E_RelicEnum id, bool arrived)
        {
            var icon = RelicResManager.Instance.GetIcon(id);
            var slot = ui.GetPanel<RelicPanel>().GetComponentsInChildren<RelicItemModule>()
                .Single(m => m.comps.imgIcon.sprite == icon).comps;
            Check(slot.imgIcon.isActiveAndEnabled == arrived && slot.imgShadow.isActiveAndEnabled == arrived &&
                slot.btnRelic.isActiveAndEnabled == arrived &&
                slot.imgNum.isActiveAndEnabled == (arrived && RelicHelper.GetConfig(id).IsCount),
                $"{id} 顶栏图标、角标或按钮显隐异常，已落位={arrived}");
        }
        void Command(string command)
        {
            Check(ConsoleCommandManager.Instance.Execute(command, out string output) && output.StartsWith("已"),
                  command + " → " + output);
            report.steps.Add(command + " → " + output);
        }
        void Shot(string name)
        {
            if (!request.capture) return;
            report.steps.Add($"{name} Draw Calls {UnityStats.drawCalls}，SetPass {UnityStats.setPassCalls}");
            Capture(Path.Combine(dir, name + ".png"));
        }
        var eligible = new HashSet<E_RelicEnum>();
        foreach (var cfg in ConfigHelper.GetAll<RelicConfig>())
            if (cfg.Price > 0 && cfg.Weight > 0 && RelicHelper.TryGetId(cfg.Id, out var id) && !RelicManager.Instance.Has(id))
                eligible.Add(id);
        var seen = new HashSet<E_RelicEnum>();
        Check(ui.IsOpen<LevelPanel>(), "请在命令末尾使用 goto 2-1 进入商店所在层");

        // 小表走到首家无货商店。表扩充后限制在五次进店，避免随遗物数量增加反复切场。
        int visits = request.checkRelicShop ? Math.Min(5, (eligible.Count + 2) / 3 + 1) : 1;
        for (int visit = 0; visit < visits; visit++)
        {
            if (visit > 0)
            {
                ui.GetPanel<ShopPanel>().comps.btnContinue.onClick.Invoke();
                while (!Ready<LevelPanel>()) yield return null;
                var left = Saved();
                Check(left.shopRelicGoods.Count == 0 && seen.SetEquals(left.offeredRelics), "离店应清空货架并保留上架历史");
                Command(LevelStore.Instance.currentChapter == 2 ? "goto 3-1" : "goto 2-1");
            }
            while (!Ready<LevelPanel>()) yield return null;
            var levels = LevelStore.Instance;
            var node = levels.allLevels.First(p => levels.IsUnlocked(p.Key) && LevelTypeRules.UsesShop(p.Value.LevelType));
            ui.GetPanel<LevelPanel>().GetComponentsInChildren<LevelBtnModule>()
                .Single(b => b.LevelId == node.Key).comps.btnLevel.onClick.Invoke();
            while (!Ready<ShopPanel>()) yield return null;
            yield return new WaitForEndOfFrame();

            var goods = ShopStore.Instance.relicGoods;
            var visible = Visible();
            Check(goods.Count == Math.Min(3, eligible.Count) && goods.Count == visible.Length, "上架数量或显示数量异常");
            var row = ui.GetPanel<ShopPanel>().comps.imgRelicRow.rectTransform;
            Check(row.gameObject.activeInHierarchy == (goods.Count > 0), "无遗物时应收起底栏");
            if (visible.Length > 0)
            {
                var last = (RectTransform)visible.Last().transform;
                float right = row.InverseTransformPoint(last.TransformPoint(new Vector3(last.rect.xMax, 0f))).x;
                Check(Mathf.Abs(row.rect.xMax - right) < 1f, "遗物货位没有靠右对齐");
            }
            foreach (var g in goods)
            {
                Check(!g.sold && eligible.Remove(g.id) && seen.Add(g.id), "上架无效、已持有或重复的遗物 " + g.id);
                int basePrice = RelicHelper.GetConfig(g.id).Price;
                Check(g.price * 10L >= basePrice * 9L && g.price * 10L <= basePrice * 11L, "售价超过表价浮动范围");
                var icon = RelicResManager.Instance.GetIcon(g.id);
                Check(icon && visible.Count(m => m.comps.imgIcon.sprite == icon &&
                      m.comps.txtPrice.text == g.price.ToString()) == 1, "遗物图标或价签错误 " + g.id);
            }
            var saved = Saved();
            Check(saved.offeredRelics.Count == seen.Count && seen.SetEquals(saved.offeredRelics) &&
                  saved.shopRelicGoods.Select(g => (g.id,g.price,g.sold)).SequenceEqual(goods.Select(g => (g.id,g.price,g.sold))),
                  "进店时未保存完整上架历史或商品");
            report.steps.Add($"第 {visit+1} 家商店 {ShopStore.Instance.goods.Count} 张牌，遗物 " +
                string.Join("、", goods.Select(g => $"{g.id} {g.price}")) + $"，累计 {seen.Count} 件");
            if (!request.checkRelicShop) yield break;
            Shot("shop-" + (visit+1));
            if (visit == 1 && goods.Count >= 2 && RunManager.Instance.IsEnough(goods[0].price + goods[1].price))
            {
                // 第二次购买会立即刷新整个顶栏，不能提前显示第一件。
                visible[0].comps.btnBuy.onClick.Invoke();
                visible[1].comps.btnBuy.onClick.Invoke();
                CheckArrival(goods[0].id, false);
                CheckArrival(goods[1].id, false);
                yield return new WaitForSecondsRealtime(.65f);
                CheckArrival(goods[0].id, true);
                CheckArrival(goods[1].id, true);
                report.steps.Add("同帧连购两件，顶栏分别等到落位后显示");
            }
            if (visit > 0 || goods.Count == 0) continue;

            int index = goods.Count / 2;
            var selected = goods[index];
            var sprite = RelicResManager.Instance.GetIcon(selected.id);
            var item = visible.Single(m => m.comps.imgIcon.sprite == sprite);
            var otherPositions = visible.Where(m => m != item)
                .ToDictionary(m => m.comps.imgIcon.sprite.name, m => m.transform.position);
            bool Unmoved() => Visible().All(m => otherPositions.TryGetValue(m.comps.imgIcon.sprite.name, out var pos) &&
                Vector3.Distance(pos, m.transform.position) < 1f);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Right };
            ExecuteEvents.Execute(item.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(.45f);
            yield return new WaitForEndOfFrame();
            Check(ui.IsOpen<HoverTipPanel>(), "遗物悬停提示未出现");
            Shot("shop-hover");
            var language = LanguageHelper.Current;
            LanguageHelper.SetLanguage(language == E_LanguageEnum.Chinese ? E_LanguageEnum.English : E_LanguageEnum.Chinese);
            yield return new WaitForSecondsRealtime(.3f);
            yield return new WaitForEndOfFrame();
            string title = LanguageHelper.Get(RelicHelper.GetConfig(selected.id).Name);
            Check(ui.GetPanel<HoverTipPanel>().GetComponentsInChildren<TMPro.TMP_Text>()
                .Any(t => t.text == title), "切换语言后遗物提示未刷新");
            Shot("shop-hover-alt");
            LanguageHelper.SetLanguage(language);
            ExecuteEvents.Execute(item.gameObject, pointer, ExecuteEvents.pointerExitHandler);
            ExecuteEvents.Execute(item.comps.btnBuy.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            yield return new WaitForSecondsRealtime(.6f);
            yield return new WaitForEndOfFrame();
            var detail = ui.GetPanel<ShowOneRelicPanel>();
            Check(detail && detail.IsOpen && detail.comps.imgRelic.sprite == sprite && !selected.sold, "右键详情异常");
            Shot("shop-detail");
            detail.comps.btnClose.onClick.Invoke();
            while (detail && (detail.IsOpen || detail.IsTransitioning)) yield return null;

            Check(RunManager.Instance.Coin == 0, "购买自测请从零金币开始，命令中无需 coin");
            pointer.button = PointerEventData.InputButton.Left;
            ExecuteEvents.Execute(item.comps.btnBuy.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            Check(!selected.sold && !RelicManager.Instance.Has(selected.id) && RunManager.Instance.Coin == 0 &&
                  !Saved().shopRelicGoods[index].sold, "金币不足时误成交");
            Command("coin 1000");
            yield return new WaitForSecondsRealtime(1.8f);
            yield return new WaitForEndOfFrame();
            Shot("shop-ready");
            ExecuteEvents.Execute(item.comps.btnBuy.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            int balance = 1000 - selected.price;
            Check(selected.sold && !ShopManager.Instance.TryBuyRelic(index) &&
                  RunManager.Instance.Coin == balance && RelicManager.Instance.Has(selected.id), "扣款、获得遗物或防重复购买异常");
            var purchased = Saved();
            Check(purchased.coin == balance && purchased.shopRelicGoods[index].sold &&
                  purchased.relics.Count(r => r.Id == selected.id) == 1, "购买未立即落盘");
            CheckArrival(selected.id, false);
            float start = Time.realtimeSinceStartup;
            int peakDraw = 0, peakPass = 0;
            bool captured = false;
            do
            {
                yield return new WaitForEndOfFrame();
                peakDraw = Math.Max(peakDraw, UnityStats.drawCalls);
                peakPass = Math.Max(peakPass, UnityStats.setPassCalls);
                if (!captured && Time.realtimeSinceStartup - start >= .15f)
                {
                    CheckArrival(selected.id, false);
                    Shot("shop-fly");
                    captured = true;
                }
            } while (Time.realtimeSinceStartup - start < .8f);
            report.steps.Add($"购买动画峰值 Draw Calls {peakDraw}，SetPass {peakPass}");
            CheckArrival(selected.id, true);
            Check(Visible().Length == visible.Length - 1 && Unmoved(), "售出后应留空，不应补货或挪位");
            Shot("shop-sold");
            SceneController.Instance.LoadScene(SceneController.Instance.CurrentScene);
            while (!Ready<ShopPanel>()) yield return null;
            yield return new WaitForEndOfFrame();
            Check(ShopStore.Instance.relicGoods.Select(g => (g.id,g.price,g.sold))
                      .SequenceEqual(purchased.shopRelicGoods.Select(g => (g.id,g.price,g.sold))) &&
                  seen.SetEquals(Saved().offeredRelics) && Visible().Length == visible.Length - 1 && Unmoved() &&
                  RunManager.Instance.Coin == balance && RelicManager.Instance.Has(selected.id), "续玩时遗物、价格、库存或金币改变");
            Shot("shop-resumed");
            CheckArrival(selected.id, true);
            report.steps.Add("悬停、右键详情、缺金拒绝、点击购买、重复购买拦截、存档与续玩通过");
            if (visible.Length == 3)
            {
                var next = ShopStore.Instance.relicGoods[0];
                var second = Visible().Single(m => m.comps.imgIcon.sprite == RelicResManager.Instance.GetIcon(next.id));
                second.comps.btnBuy.onClick.Invoke();
                Check(next.sold && Saved().coin == balance - next.price && RelicManager.Instance.Has(next.id),
                      "同店再次购买失败");
                report.steps.Add("续玩后在原店购买第二件，保留一件未买");
                yield return new WaitForSecondsRealtime(.8f);
            }
        }
    }

    // 只替换隔离牌桌前五列的明牌，保留原有暗牌、两堆和其余列。
    static List<CardData> PreparePocket(int capacity)
    {
        var table = CardsStore.Instance;
        Check(table.columns.Count >= 5 && CardGameModule.Instance.CanCardInput, "牌桌未就绪");
        table.pocketCount = capacity;
        table.pockets.Clear();
        for (int i = 0; i < capacity; i++) table.pockets.Add(null);
        void Tail(int index, E_CardSuitEnum suit, int rank)
        {
            var column = table.columns[index];
            while (column.Count > 0 && column[^1].isFaceUp) column.RemoveAt(column.Count - 1);
            var card = Card(suit, rank);
            card.isFaceUp = true;
            column.Add(card);
        }
        Tail(0, E_CardSuitEnum.Spades, 10);
        Tail(1, E_CardSuitEnum.Hearts, 8);
        Tail(2, E_CardSuitEnum.Diamonds, 7);
        Tail(3, E_CardSuitEnum.Hearts, 6);
        Tail(4, E_CardSuitEnum.Clubs, 9);
        var run = new List<CardData>();
        for (int rank = 9; rank >= 5; rank--)
        {
            var card = Card(E_CardSuitEnum.Spades, rank);
            card.isFaceUp = true;
            run.Add(card);
        }
        table.columns[0].AddRange(run);
        Events.Instance.Dispatch(GameEvent.OnTableChanged);
        return run;
    }

    // 测试局换牌后，一次重印会交替画新点阵和暗牌。检查每一层，避免漏掉局部发青。
    static void CheckPrintedBacks(Report report, object presentation, IDictionary surfaces)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        object Read(object obj, string field) => obj.GetType().GetField(field, flags).GetValue(obj);
        var batch = Read(presentation, "_batch");
        if (batch == null || !SystemInfo.supportsAsyncGPUReadback)
        {
            report.steps.Add("未启用纹理数组或 GPU 回读，请用截图核对暗牌底色");
            return;
        }
        var ink = (RenderTexture)Read(batch, "_array");
        // 牌背上缘靠左的纯底色，避开金线和眼睛。正常 G 约 34～44，异常时超过 95。
        int x = Mathf.RoundToInt(ink.width * .423f), y = Mathf.RoundToInt(ink.height * .848f);
        var sample = UnityEngine.Rendering.AsyncGPUReadback.Request(ink, 0, x, 1, y, 1, 0, ink.volumeDepth);
        sample.WaitForCompletion();
        Check(!sample.hasError, "读取暗牌印刷层失败");
        int checkedCount = 0;
        foreach (var card in CardsStore.Instance.columns.SelectMany(column => column))
        {
            if (card.isFaceUp) continue;
            var view = CardViewManager.Instance.GetView(card);
            int slice = (int)Read(surfaces[view], "_slice");
            var color = sample.GetData<Color32>(slice)[0];
            Check(color.a == 255 && color.g < 75, $"第 {view.columnIndex + 1} 列暗牌底色异常 {color}");
            checkedCount++;
        }
        Check(checkedCount > 0, "没有可供核对的暗牌");
        report.steps.Add($"已核对 {checkedCount} 张暗牌的印刷底色");
    }

    static IEnumerator CheckPocket(Report report, string dir)
    {
        var table = CardsStore.Instance;
        var views = CardViewManager.Instance;
        var camera = Camera.main;
        var slot = GameObject.Find("PocketEmpty").transform.GetChild(0);
        var label = GameObject.Find("PocketCountText").GetComponent<TMPro.TMP_Text>();
        var frame = new WaitForEndOfFrame();
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        var presentation = typeof(CardViewManager).GetField("_presentation", flags).GetValue(views);
        var surfaces = (IDictionary)presentation.GetType().GetField("_cards", flags).GetValue(presentation);
        var held = typeof(CardView).GetField("IsHeld", flags);
        var accepts = typeof(CardController).GetProperty("Accepts", flags | System.Reflection.BindingFlags.Static);
        var run = PreparePocket(3);
        CardView View(int rank) => views.GetView(run[9 - rank]);
        Vector2 ScreenPoint(Vector3 p) => camera.WorldToScreenPoint(p);
        Vector2 Head(int rank) => ScreenPoint(View(rank).transform.TransformPoint(Vector3.up * .73f));
        Vector2 Column(int i) => ScreenPoint(views.GetView(table.columns[i][^1]).transform.position);
        Vector4 Pose(CardView view)
        {
            var surface = surfaces[view];
            return (Vector4)surface.GetType().GetField("_pose", flags).GetValue(surface);
        }
        void Shot(string name)
        {
            report.steps.Add($"{name} Draw Calls {UnityStats.drawCalls}，SetPass {UnityStats.setPassCalls}");
            if (dir != null) Capture(Path.Combine(dir, name + ".png"));
        }
        void Verify(string name, params int[] order)
        {
            string count = $"{order.Length}/{table.pockets.Count}";
            Check(CardGameModule.Instance.CanCardInput && slot.gameObject.activeInHierarchy &&
                  table.PocketUsed == order.Length && label.text == count &&
                  table.pockets.Take(order.Length).SequenceEqual(order.Select(r => run[9 - r])) &&
                  table.pockets.Skip(order.Length).All(c => c == null),
                  $"{name} 预期 {count}，实际 {label.text}，请检查包内顺序、留空或输入锁");
            float y = slot.TransformPoint(Vector3.up * .95f).y;
            foreach (int rank in order)
            {
                var view = View(rank);
                var p = view.transform;
                Check(view.isActiveAndEnabled && view.columnIndex < 0 &&
                      Mathf.Abs(p.position.x - slot.position.x) < .002f &&
                      p.TransformPoint(Vector3.up * .95f).y < y &&
                      p.TransformPoint(Vector3.down * .95f).y > label.transform.position.y &&
                      Mathf.Abs(Pose(view).x) < .002f, $"{name} 黑桃 {rank} 位置越界或动画未落定");
                y = p.TransformPoint(Vector3.up * .95f).y;
            }
            Shot(name);
        }

        // 临时虚拟鼠标走正常 Update、拾取和放下路径。仅写入游戏的动态输入帧，不移动系统指针。
        var original = Mouse.current;
        var mouse = InputSystem.AddDevice<Mouse>();
        var away = new Vector2(Screen.width * .65f, Screen.height * .12f);
        var point = away;
        bool down = false;
        void Feed()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            mouse.MakeCurrent();
            InputState.Change(mouse, new MouseState { position = point }.WithButton(MouseButton.Left, down));
        }
        IEnumerable Drag(int rank, Vector2 target, bool allowed, string stage, bool hover = false)
        {
            var view = View(rank);
            var start = point = Head(rank);
            for (int i = 0; i < 9; i++) yield return frame;
            if (hover)
            {
                var pose = Pose(view);
                float rise = pose.y + .95f * pose.w;
                Check(Mathf.Abs(pose.x) < .001f && rise > .001f, $"悬停牌头未垂直上浮，姿态 {pose:F4}");
                report.steps.Add($"黑桃 {rank} 悬停横移 {pose.x:F4}，上缘抬升 {rise:F4}");
                Shot(stage + "-hover");
            }
            down = true;
            yield return frame;
            Check((bool)held.GetValue(view), $"{stage} 未抓起黑桃 {rank}，目标 {start}，鼠标 {Mouse.current?.position.ReadValue()}");
            int peakDraw = 0, peakPass = 0;
            void Peak()
            {
                peakDraw = Math.Max(peakDraw, UnityStats.drawCalls);
                peakPass = Math.Max(peakPass, UnityStats.setPassCalls);
            }
            for (int i = 1; i <= 9; i++)
            {
                point = Vector2.Lerp(start, target, i / 9f);
                yield return frame;
                Peak();
            }
            // 在目标上停稳再取预判，避免截图或录屏当帧还在使用前一处指针位置。
            for (int i = 0; i < 4; i++) yield return frame;
            Check((bool)held.GetValue(view) && (bool)accepts.GetValue(null) == allowed,
                $"{stage} 拖动预判不符，落点 {target}，实际 {Mouse.current?.position.ReadValue()}，抓取 {held.GetValue(view)}，焦点 {Application.isFocused}，可操作 {CardGameModule.Instance.CanCardInput}");
            Shot(stage + "-drag");
            down = false;
            yield return frame;
            Check(!(bool)held.GetValue(view), $"{stage} 松手未释放");
            point = away;
            for (int i = 0; i < 25; i++)
            {
                yield return frame;
                Peak();
                if (i == 2 && dir != null) Capture(Path.Combine(dir, stage + "-motion.png"));
            }
            report.steps.Add($"{stage} 动画峰值 Draw Calls {peakDraw}，SetPass {peakPass}");
        }
        float previous = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = .02f;
            InputSystem.onAfterUpdate += Feed;
            for (int i = 0; i < 15; i++) yield return frame;
            var center = ScreenPoint(slot.position);
            Verify("pocket-3-empty");
            CheckPrintedBacks(report, presentation, surfaces);
            foreach (var step in Drag(8, center, false, "pocket-3-overflow")) yield return step;
            Check(table.columns[0].Skip(table.columns[0].Count - 5).SequenceEqual(run), "容量不足未整串退回");
            Verify("pocket-3-return");
            foreach (var step in Drag(7, center, true, "pocket-3-in")) yield return step;
            Verify("pocket-3-full", 7, 6, 5);
            foreach (var step in Drag(6, Column(2), true, "pocket-3-out")) yield return step;
            Check(table.columns[2][^1] == run[3], "黑桃 6 未落到第三列");
            Verify("pocket-3-reflow", 7, 5);

            run = PreparePocket(4);
            for (int i = 0; i < 10; i++) yield return frame;
            foreach (var step in Drag(8, center, true, "pocket-4-in")) yield return step;
            Verify("pocket-4-full", 8, 7, 6, 5);

            run = PreparePocket(5);
            for (int i = 0; i < 10; i++) yield return frame;
            Verify("pocket-5-empty");
            // 存一张时槽底中央仍露在外面，可对照空包截图检查双牌压印。
            foreach (var step in Drag(5, center, true, "pocket-5-single-in")) yield return step;
            Verify("pocket-5-single", 5);
            CheckPrintedBacks(report, presentation, surfaces);
            foreach (var step in Drag(5, Column(0), true, "pocket-5-single-out")) yield return step;
            Verify("pocket-5-cleared");
            Check(table.columns[0].Skip(table.columns[0].Count - 5).SequenceEqual(run) && CardRuleManager.Instance.CanMoveToPocket(run),
                  "取回黑桃 5 后原列应可再次整串存入");
            foreach (var step in Drag(9, center, true, "pocket-5-in")) yield return step;
            Verify("pocket-5-full", 9, 8, 7, 6, 5);
            foreach (var step in Drag(7, Column(4), false, "pocket-5-return", true)) yield return step;
            Verify("pocket-5-restored", 9, 8, 7, 6, 5);
            foreach (var step in Drag(9, Head(8), true, "pocket-5-swap")) yield return step;
            Verify("pocket-5-swapped", 8, 9, 7, 6, 5);
            foreach (var step in Drag(7, Column(1), true, "pocket-5-out")) yield return step;
            Check(table.columns[1][^1] == run[2], "黑桃 7 未落到第二列");
            Verify("pocket-5-reflow", 8, 9, 6, 5);
            foreach (var step in Drag(7, center, true, "pocket-5-append")) yield return step;
            Verify("pocket-5-appended", 8, 9, 6, 5, 7);
        }
        finally
        {
            InputSystem.onAfterUpdate -= Feed;
            Time.captureDeltaTime = previous;
            InputSystem.RemoveDevice(mouse);
            if (original != null && original.added) original.MakeCurrent();
        }
    }

    // 发出最后一张黑桃 A 补全第一列，自动洗回。再把第四列的红心 A 拖到第三列完成通关。
    static void PreparePileFlights()
    {
        var table = CardsStore.Instance;
        PrepareSequenceRewardsPreview(2);
        table.drawPile.Clear();
        table.discardPile.Clear();
        table.columns[1].Clear();
        table.drawPile.Push(Card(E_CardSuitEnum.Spades, 1));
        foreach (var column in table.columns.Where(c => c.Count == 0))
        {
            var filler = Card(E_CardSuitEnum.Diamonds, 8);
            filler.isFaceUp = true;
            column.Add(filler);
        }
        Events.Instance.Dispatch(GameEvent.OnTableChanged);
        Check(CardRuleManager.Instance.CanDeal(), "牌堆验收局无法发牌");
    }

    static IEnumerator CheckPileFlights(Report report, string dir)
    {
        var table = CardsStore.Instance;
        var manager = CardsManager.Instance;
        var views = CardViewManager.Instance;
        var game = CardGameModule.Instance;
        var draw = UnityEngine.Object.FindFirstObjectByType<DrawPileController>().transform;
        var discard = GameObject.Find("DiscardPile").transform;
        var drawEye = draw.GetComponentInChildren<DrawPileInfoController>(true);
        var discardEye = discard.GetComponentInChildren<DiscardPileInfoController>(true);
        var drawText = GameObject.Find("DrawPileCountText").GetComponent<TMPro.TMP_Text>();
        var discardText = GameObject.Find("DiscardPileCountText").GetComponent<TMPro.TMP_Text>();
        var frame = new WaitForEndOfFrame();
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var visibleDraw = typeof(CardViewManager).GetProperty("VisibleDrawCount", flags);
        var visibleDiscard = typeof(CardViewManager).GetProperty("VisibleDiscardCount", flags);
        Check(visibleDraw != null && visibleDiscard != null, "缺少牌堆可见数量");
        int Draw() => (int)visibleDraw.GetValue(views);
        int Discard() => (int)visibleDiscard.GetValue(views);
        void Counts(int d, int w)
        {
            Check(Draw() == d && Discard() == w && drawText.text == d.ToString() && discardText.text == w.ToString(),
                $"发牌/弃牌应显示 {d}/{w}，实际 {Draw()}/{Discard()}，角标 {drawText.text}/{discardText.text}");
            Check(drawEye.gameObject.activeSelf == (d > 0) && discardEye.gameObject.activeSelf == (w > 0),
                $"查看按钮显隐与堆内可见张数不符 {d}/{w}");
        }
        CardView[] Flying() => UnityEngine.Object.FindObjectsByType<CardView>()
            .Where(v => v.CurrentSortingOrder >= CardAnimationHelper.FlySortingOffset).ToArray();
        void Shot(string name)
        {
            if (dir != null) CaptureRankTable(dir, name, report);
        }
        yield return frame;
        Shot("pile-ready");
        // 两堆均从固定槽底向上叠。最后一张与空槽同高，整叠纸边和眼睛都应能点到。
        var camera = Camera.main;
        var pocket = GameObject.Find("PocketEmpty").transform.GetChild(0);
        var body = draw.GetComponent<BoxCollider>();
        var eye = drawEye.GetComponent<Collider>();
        var inspect = discardEye.GetComponent<HoverColliderBehaviour>();
        float ScreenY(Vector3 p) => camera.WorldToViewportPoint(p).y * 1080;
        bool Hits(Vector3 point, Collider expected) =>
            Physics.Raycast(camera.ScreenPointToRay(camera.WorldToScreenPoint(point)), out var hit) && hit.collider == expected;
        float single = 0, previous = 0;
        Vector3 collectSource = default, collectTarget = default, wasteBottom = default;
        foreach (int count in new[] { 1, 13, 26, 63, 0 })
        {
            if (count == 0)
            {
                table.drawPile.Clear();
                table.discardPile.Clear();
            }
            while (table.drawPile.Count < count) table.drawPile.Push(Card(E_CardSuitEnum.Clubs, 8));
            while (table.discardPile.Count < count) table.discardPile.Add(Card(E_CardSuitEnum.Hearts, 7));
            Events.Instance.Dispatch(GameEvent.OnTableChanged);
            yield return new WaitForSecondsRealtime(.55f);
            yield return frame;
            Counts(count, count);
            var bottom = new Vector3(draw.position.x, body.bounds.min.y, draw.position.z);
            float gap = ScreenY(bottom) - ScreenY(pocket.TransformPoint(Vector3.up * .95f));
            float top = ScreenY(draw.TransformPoint(Vector3.up * .95f));
            var wasteTop = discard.TransformPoint(Vector3.up * .95f);
            float lowerGap = ScreenY(pocket.TransformPoint(Vector3.down * .95f)) - ScreenY(wasteTop);
            if (count == 1)
            {
                single = top;
                wasteBottom = discard.TransformPoint(Vector3.down * .95f);
            }
            // 通关时弃牌堆的 13 张飞向已有 13 张的发牌堆，记录实际起点和终点。
            if (count == 13) collectSource = discard.position;
            if (count == 26) collectTarget = draw.position;
            Check(Mathf.Abs(gap - 24) < .1f && (count == 0 ? Mathf.Abs(top-single) < .1f : top > previous),
                $"发牌堆 {count} 张时边界不符，间距 {gap:F2}，顶边 {top:F2}");
            Check(Hits(bottom + Vector3.up * .01f, body) && (count == 0 || Hits(draw.TransformPoint(new Vector3(.44f,.68f)),eye)),
                $"发牌堆 {count} 张时底边或查看区域未命中");
            float wasteRise = ScreenY(discard.TransformPoint(Vector3.down * .95f)) - ScreenY(wasteBottom);
            Check(Mathf.Abs(wasteRise - (top-single)) < .1f && lowerGap >= 19 && lowerGap <= 29,
                $"弃牌堆 {count} 张时上叠高度 {wasteRise:F2}，间距 {lowerGap:F2}");
            if (count > 0)
                Check(inspect.Contains(camera.WorldToScreenPoint(wasteBottom + Vector3.up * .01f)) &&
                      !inspect.Contains(camera.WorldToScreenPoint(wasteBottom - Vector3.up * .01f)) &&
                      inspect.Contains(camera.WorldToScreenPoint(discard.TransformPoint(new Vector3(.44f,.68f)))),
                      $"弃牌堆 {count} 张的底部纸边或查看区域异常");
            previous = top;
            report.steps.Add($"两堆各 {count} 张，按 1080 高度计，上叠 {top-single:F1}，牌包上下间距 {gap:F1}/{lowerGap:F1}");
            Shot($"pile-both-{count}");
        }

        var destroyed = Card(E_CardSuitEnum.Hearts, 9);
        destroyed.SetAttribute(E_CardAttributeEnum.Destroy, true);
        manager.TakeToDiscard(destroyed);
        while (views.IsAnimating)
        {
            Counts(0, 0);
            yield return frame;
        }
        Check(table.discardPile.Count == 0, "销毁牌进入了弃牌堆");
        Counts(0, 0);
        manager.TakeToDiscard(Card(E_CardSuitEnum.Clubs, 8), playAnimation: false);
        manager.TakeToDiscard(Card(E_CardSuitEnum.Clubs, 9));
        Counts(0, 1);
        yield return frame;
        Events.Instance.Dispatch(GameEvent.OnTableChanged);
        Counts(0, 2);
        Check(!views.IsAnimating && Flying().Length == 0, "牌桌重建未清理飞牌");
        table.discardPile.Clear();
        Events.Instance.Dispatch(GameEvent.OnTableChanged);
        report.steps.Add("销毁牌未点亮弃牌堆，直接加牌、飞行中重建和解锁正常");

        // 中央生成牌先入逻辑堆，落地才允许空槽亮起。记录回池前最后一个可见帧的尺寸。
        foreach (bool toDraw in new[] { true, false })
        {
            if (toDraw) Check(manager.WashInCard(CardDef.Create(1, 4)), "洗入失败");
            else MonoManager.Instance.StartCoroutine(manager.ShowAndAddToDiscard(CardDef.Create(2, 7)));
            var target = toDraw ? draw : discard;
            Check((toDraw ? table.drawPile.Count : table.discardPile.Count) == 1, "生成牌未入逻辑堆");
            Counts(toDraw ? 0 : 1, 0);
            yield return frame;
            var card = Flying().Single();
            float start = card.transform.lossyScale.x, last = start;
            bool shot = false;
            while (card && card.gameObject.activeInHierarchy)
            {
                Check(!game.CanCardInput, "空堆飞入时提前解锁");
                Counts(toDraw ? 0 : 1, 0);
                last = card.transform.lossyScale.x;
                if (!shot && Mathf.Abs(last - start) > Mathf.Abs(start - target.lossyScale.x) * .45f)
                {
                    Shot(toDraw ? "pile-to-draw" : "pile-to-discard");
                    shot = true;
                }
                yield return frame;
            }
            Check(shot && Mathf.Abs(last - target.lossyScale.x) < .055f, $"入堆尺寸不匹配 {start} → {last}，目标 {target.lossyScale.x}");
            Counts(1, toDraw ? 0 : 1);
            report.steps.Add($"{(toDraw ? "发牌" : "弃牌")}空堆落地后显示 1，缩放 {start:F3} → {last:F3}");
            yield return new WaitForSeconds(.07f);
        }

        bool returning = false, settling = false;
        void Shuffle() => returning = true;
        void Collect() => settling = returning = true;
        Events.Instance.AddListener(GameEvent.OnShuffleBack, Shuffle);
        Events.Instance.AddListener(GameEvent.OnDiscardToDrawPile, Collect);
        try
        {
            foreach (var (total, finish) in new[] { (1, false), (3, false), (13, false), (13, true) })
            {
                int initial = finish ? 13 : 0;
                int groups = finish ? 1 : Math.Min(5, total);
                if (total == 3)
                {
                    table.drawPile.Clear();
                    var sunk = Card(E_CardSuitEnum.Diamonds, 6);
                    sunk.SetAttribute(E_CardAttributeEnum.Sunk, true);
                    table.drawPile.Push(sunk);
                    table.discardPile.Clear();
                    for (int i = 0; i < total; i++)
                        table.discardPile.Add(Card(E_CardSuitEnum.Clubs, 3 + i));
                    Events.Instance.Dispatch(GameEvent.OnTableChanged);
                }
                if (total == 13 && !finish) PreparePileFlights();
                Check(game.CanCardInput, "回堆前牌桌仍被锁定");
                returning = false;
                if (finish)
                {
                    var ace = table.columns[3].Last();
                    var drag = CardRuleManager.Instance.GetDraggableCards(ace, out _, out var used);
                    Check(manager.MoveCards(drag, 2, used), "第二组接龙落牌失败");
                }
                else
                {
                    var dealt = table.drawPile.Peek();
                    float start = draw.lossyScale.x;
                    float end = views.GetView(table.columns[0][0]).transform.lossyScale.x;
                    manager.DealFromDrawPile();
                    while (!views.GetView(dealt)) yield return frame;
                    var view = views.GetView(dealt);
                    if (total == 3) Check(table.columns[0][0] == dealt && !dealt.isFaceUp, "沉底发牌位置错误");
                    bool scaled = false;
                    while (views.IsAnimating)
                    {
                        float size = view.transform.lossyScale.x;
                        if (Mathf.Abs(size - start) > .001f && Mathf.Abs(size - end) > .001f) scaled = true;
                        Check(!game.CanCardInput, "发牌中提前解锁");
                        yield return frame;
                    }
                    Check(scaled && Mathf.Abs(view.transform.lossyScale.x - end) < .001f, "发牌未从牌堆尺寸过渡到列牌尺寸");
                }

                int landed = 0;
                while (!returning)
                {
                    Check(!game.CanCardInput, "发牌或回收过程中提前解锁");
                    if (total == 13)
                    {
                        int w = Discard();
                        Check(w >= landed && w <= landed + 1 && w <= table.discardPile.Count, "接龙入堆数量未逐张更新");
                        if (table.discardPile.Count > 0)
                        {
                            int inFlight = Flying().Length;
                            Check(w + inFlight == table.discardPile.Count,
                                $"接龙第 {table.discardPile.Count} 张起飞后，已落 {w} 张、在途 {inFlight} 张");
                        }
                        Counts(table.drawPile.Count, w);
                        if (!finish && w == 3 && landed != w) Shot("pile-third");
                        landed = w;
                    }
                    yield return frame;
                }
                Check(settling == finish && (total < 13 || landed == 13), $"回堆入口或最后一张落地异常，已落 {landed}");
                var cards = table.discardPile.ToArray();
                Check(cards.Length == total && table.drawPile.Count == initial,
                    $"洗回前弃牌/发牌应为 {total}/{initial}，实际 {cards.Length}/{table.drawPile.Count}");
                int sent = 0, arrived = 0, peak = 0;
                float started = Time.time;
                float lastProgress = 0;
                bool captured = false;
                while (table.discardPile.Count > 0)
                {
                    Check(!game.CanCardInput && (finish ? manager.IsSettling : manager.IsResolvingBoard), "回堆时输入未锁定");
                    Check(table.discardPile.Count == total && table.drawPile.Count == initial, "动画未结束提前修改真实牌堆");
                    if (sent < groups && total - Discard() == (sent + 1) * total / groups) sent++;
                    if (arrived < groups && Draw() - initial == (arrived + 1) * total / groups) arrived++;
                    Counts(initial + arrived * total / groups, total - sent * total / groups);
                    var backs = Flying();
                    Check(backs.Length == sent - arrived && backs.All(b =>
                        Mathf.Abs(b.transform.lossyScale.x - draw.lossyScale.x) < .001f),
                        $"洗回时牌背数量或尺寸异常，起飞 {sent} 批、落地 {arrived} 批、可见牌背 {backs.Length} 张");
                    if (finish && backs.Length == 1)
                    {
                        var back = backs[0];
                        var pose = back.transform;
                        var path = collectTarget - collectSource;
                        float progress = Vector3.Dot(pose.position - collectSource, path) / path.sqrMagnitude;
                        Check(back.BgRenderer.sprite == CardResManager.Instance.GetBgSprite(true) &&
                            Mathf.Abs(pose.lossyScale.y - draw.lossyScale.y) < .001f &&
                            Quaternion.Angle(pose.rotation, Quaternion.identity) < .01f &&
                            Vector3.Distance(pose.position, collectSource + progress * path) < .001f &&
                            progress >= lastProgress - .001f && progress <= 1.001f,
                            "通关收牌应保持侧栏尺寸，单张牌背不旋转、不横移，沿直线飞向发牌堆");
                        lastProgress = progress;
                    }
                    peak = Math.Max(peak, backs.Length);
                    if (sent == groups && arrived == 0 && backs.Length == groups && !captured &&
                        Time.time - started >= (groups == 1 ? .10f : .22f))
                    {
                        Shot(finish ? "pile-collect" : $"pile-shuffle-{total}");
                        captured = true;
                    }
                    yield return frame;
                }
                Counts(initial + total, 0);
                Check(sent == groups && arrived >= groups - 1 && peak == groups && cards.All(table.drawPile.Contains),
                    $"洗回 {total} 张异常，起飞 {sent} 批、提交前落地 {arrived} 批、峰值 {peak}");
                if (finish)
                {
                    float elapsed = Time.time - started;
                    Check(Vector3.Distance(draw.position,collectTarget) < .001f, "收牌后顶牌未对齐 26 张时的落点");
                    Check(lastProgress > .9f && Mathf.Abs(elapsed - .25f) <= 2 * Time.captureDeltaTime,
                        $"通关回堆应在 0.25 秒内直飞落地，实测 {elapsed:F3} 秒，末帧进度 {lastProgress:P1}");
                }
                report.steps.Add($"{(finish ? "通关收牌" : "普通洗回")} {total} 张，分 {groups} 批，发牌堆显示 {initial + total}");
                if (!finish)
                {
                    while (views.IsAnimating || manager.IsResolvingBoard) yield return frame;
                    Check(game.CanCardInput && Flying().Length == 0, "洗回后未解锁或有临时牌残留");
                }
            }
            while (manager.IsPlaying)
            {
                Check(!game.CanCardInput, "通关收牌中提前解锁");
                yield return frame;
            }
            Check(!manager.IsSettling && !views.IsAnimating && table.columns.All(c => c.Count == 0)
                && table.discardPile.Count == 0 && table.drawPile.Count > 26, "通关未完成收牌");
            report.steps.Add("收牌结束，列已清空，临时动画结束");
        }
        finally
        {
            Events.Instance.RemoveListener(GameEvent.OnShuffleBack, Shuffle);
            Events.Instance.RemoveListener(GameEvent.OnDiscardToDrawPile, Collect);
        }
    }

    // 避免开局事件洗入牌后改变演示位置。只替换隔离局当前牌桌的三张明牌。
    static void PrepareGlovePreview()
    {
        var table = CardsStore.Instance;
        Check(table.columns.Count >= 3 && table.columns.Take(3).All(c => c.Count > 0 && c.Last().isFaceUp)
              && table.pockets.Any(p => p == null), "缺少演示所需的明牌或空牌包");
        Check(CardHelper.TryGetDef("710002", new System.Random(8291), out var blank, out _), "未找到第三章毒空白牌");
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

    static CardData Card(E_CardSuitEnum suit, int rank) => CardFactory.Create((int)suit, rank);

    static void SetTail(int index, params CardData[] cards)
    {
        var column = CardsStore.Instance.columns[index];
        int replace = Math.Min(column.Count, cards.Length);
        column.RemoveRange(column.Count - replace, replace);
        foreach (var card in cards) card.isFaceUp = true;
        column.AddRange(cards);
        Framework.Event.EventManager.Instance.Dispatch<int>(Framework.Event.E_EventEnum.OnColumnChanged, index);
    }

    // 五张明牌先跨一处花色，再接上第三列的梅花 5 就有两处。只调整隔离牌桌。
    static void PrepareBridgePreview()
    {
        var columns = CardsStore.Instance.columns;
        Check(columns.Count >= 4 && columns.Take(4).All(c => c.Count > 0), "过桥扣演示需要四列牌");
        SetTail(0, Card(E_CardSuitEnum.Spades, 10), Card(E_CardSuitEnum.Spades, 9),
            Card(E_CardSuitEnum.Hearts, 8), Card(E_CardSuitEnum.Hearts, 7), Card(E_CardSuitEnum.Hearts, 6));
        SetTail(1, Card(E_CardSuitEnum.Spades, 11));
        SetTail(2, Card(E_CardSuitEnum.Clubs, 5));
        SetTail(3, Card(E_CardSuitEnum.Diamonds, 11));
    }

    // 右侧两张 7 各压一张真实翻牌预设，移动到相邻 8 后即可观察获得的层数。
    static void PrepareFreePlace()
    {
        const E_CardSuitEnum s = E_CardSuitEnum.Spades, h = E_CardSuitEnum.Hearts;
        SetTail(0, Card(s, 9), Card(s, 8), Card(s, 7));
        SetTail(1, Card(h, 3));
        SetTail(2, Card(s, 9), Card(h, 5), Card(s, 7));
        SetTail(3, Card(h, 4));
        void Hide(int index, string preset, E_CardSuitEnum suit)
        {
            Check(CardHelper.TryGetDef(preset, new System.Random(8291), out var def, out _), "未找到翻牌预设 " + preset);
            var column = CardsStore.Instance.columns[index];
            column.Clear();
            column.Add(CardFactory.Create(def));
            var seven = Card(suit, 7);
            seven.isFaceUp = true;
            column.Add(seven);
            Framework.Event.EventManager.Instance.Dispatch<int>(Framework.Event.E_EventEnum.OnColumnChanged, index);
            SetTail(index + 1, Card(suit, 8));
        }
        Hide(4, "120011", h);
        Hide(6, "120023", s);
    }

    static IEnumerator CheckFreePlace(Report report, string dir)
    {
        const E_BuffEnum place = E_BuffEnum.FreePlace, grab = E_BuffEnum.FreeDrag, peek = E_BuffEnum.Peek;
        var buffs = BuffManager.Instance;
        var rules = CardRuleManager.Instance;
        var cards = CardsManager.Instance;
        var cols = CardsStore.Instance.columns;
        BuffItem Item(E_BuffEnum id) => UnityEngine.Object.FindObjectsByType<BuffItem>()
            .Single(x => x.comps.imgIcon.sprite == BuffResManager.Instance.GetIcon(id));
        void Move(int from, int n, int to, bool useGrab, bool usePlace)
        {
            var drag = rules.GetDraggableCards(cols[from][^n], out _, out var lifted);
            Check(drag.Count == n && lifted == useGrab &&
                  rules.CanMove(drag, to, out _, out _, out bool dropped) && dropped == usePlace &&
                  cards.MoveCards(drag, to, lifted), $"移动失败 {from+1} → {to+1}");
        }
        yield return new WaitForSecondsRealtime(.6f);
        var star = RelicResManager.Instance.GetIcon(E_RelicEnum.EveningStar);
        var placement = BuffResManager.Instance.GetIcon(place);
        Check(star && placement && Item(place).comps.imgIcon.isActiveAndEnabled, "长庚星或自由放下图标异常");
        Check(buffs.GetCount(place)==1 && buffs.GetCount(grab)==1 && buffs.GetCount(peek)==2, "开局补发异常");
        if (dir != null)
        {
            yield return new WaitForEndOfFrame();
            CaptureRankTable(dir, "after", report);
            var preview = CaptureRelics(dir, E_RelicEnum.MorningStar, E_RelicEnum.EveningStar);
            while (preview.MoveNext()) yield return preview.Current;
        }
        var straight = rules.GetDraggableCards(cols[0][^3], out _, out _);
        Check(!rules.CanMove(straight, 1, out _), "未激活时错误放行");
        var table = CardViewManager.Instance;
        var targetPosition = table.GetView(cols[1][^1]).transform.position;
        var header = Camera.main.ViewportToWorldPoint(new Vector3(.5f, .95f, 0));
        header.x = targetPosition.x;
        Check(table.GetColumnIndexAt(targetPosition)==1 && table.GetColumnIndexAt(header)==-1, "顶栏不应命中下方牌列");
        Item(place).comps.btnBuff.onClick.Invoke();
        Check(rules.CanMove(straight, 1, out _) && buffs.GetCount(place)==1, "预览消耗次数");
        Check(rules.GetDraggableCards(cols[2][^3], out _, out _).Count==0, "放下绕过了抓取规则");
        if (dir != null)
        {
            Item(place).OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(.4f);
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(dir,"free-place.png"));
            Item(place).OnPointerExit(null);
        }
        Item(place).comps.btnBuff.onClick.Invoke();
        Check(!buffs.IsActivated(place) && buffs.GetCount(place)==1, "取消消耗次数");
        Item(place).comps.btnBuff.onClick.Invoke();
        int peakDraw = 0, peakPass = 0;
        IEnumerator WaitForFlip()
        {
            do
            {
                yield return new WaitForEndOfFrame();
                peakDraw = Math.Max(peakDraw, UnityStats.drawCalls);
                peakPass = Math.Max(peakPass, UnityStats.setPassCalls);
            } while (!CardGameModule.Instance.CanCardInput);
        }
        Move(4,1,5,false,false);
        var flip = WaitForFlip();
        while (flip.MoveNext()) yield return flip.Current;
        Check(buffs.GetCount(place)==2 && buffs.IsActivated(place), "翻开放下未叠加或正常移动被扣次");
        Move(6,1,7,false,false);
        flip = WaitForFlip();
        while (flip.MoveNext()) yield return flip.Current;
        Check(buffs.GetCount(peek)==3 && buffs.GetCount(place)==2, "窥视未叠加");
        report.steps.Add($"翻牌期间峰值 Draw Calls {peakDraw}，SetPass {peakPass}");
        report.steps.Add("原落点被拒，激活、取消、正常落列不扣次，翻开两张技能牌后放下 2、窥视 3");
        if (dir != null)
        {
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            CaptureRankTable(dir, "flips", report);
            foreach (int index in new[] { 4, 6 })
            {
                ShowOneCardPanel.ShowOne(cols[index][^1]);
                yield return new WaitForSecondsRealtime(.6f);
                var panel = UIManager.Instance.GetPanel<ShowOneCardPanel>();
                Check(panel && panel.IsOpen, "翻牌详情未打开");
                var module = panel.GetComponentInChildren<ShowCardItem>().comps.modCard;
                module.OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.5f);
                yield return new WaitForEndOfFrame();
                Capture(Path.Combine(dir, index == 4 ? "add-place.png" : "add-peek.png"));
                module.OnPointerExit(null);
                panel.comps.btnClose.onClick.Invoke();
                while (panel && (panel.IsOpen || panel.IsTransitioning)) yield return null;
            }
        }
        Move(0,3,1,false,true);
        yield return null;
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Check(buffs.GetCount(place)==1 && buffs.GetCount(grab)==1, "正常整串只应消耗放下");
        Item(grab).comps.btnBuff.onClick.Invoke();
        Move(2,3,3,true,true);
        yield return null;
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Check(!buffs.Has(grab) && !buffs.Has(place) && buffs.GetCount(peek)==3, "双开未独立扣次");
        report.steps.Add("黑桃 9、8、7 到红心 3 只扣放下，断串到红心 4 各扣一层");
        Item(peek).comps.btnBuff.onClick.Invoke();
        Check(cards.TryPeekColumn(4) == null && buffs.GetCount(peek)==3, "无暗牌时误扣窥视");
        int target = Enumerable.Range(0,cols.Count).First(i => rules.PeekTarget(i) != null);
        Check(cards.TryPeekColumn(target)?.isPeeked == true && buffs.GetCount(peek)==2 &&
              !buffs.IsActivated(peek), "窥视使用异常");
        report.steps.Add("窥视空目标不消耗，选中有暗牌的列后由 3 变为 2 并退出选列");
        if (dir != null)
        {
            yield return new WaitForSecondsRealtime(.6f);
            yield return new WaitForEndOfFrame();
            CaptureRankTable(dir, "spent", report);
        }
        CardGameModule.Instance.StartNewGame(cols.Count, CardsStore.Instance.pocketCount);
        yield return null;
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Check(buffs.GetCount(place)==1 && buffs.GetCount(grab)==1 && buffs.GetCount(peek)==2 &&
            !buffs.IsActivated(place), "新开牌桌效果重置或开局发放错误");
        report.steps.Add("重开打牌关只发遗物开局层数，未继承激活状态");
    }

    static void PrepareRankPreview()
    {
        Check(CardsStore.Instance.columns.Count >= 8, "点数遗物演示需要八列牌");
        SetTail(0, Card(E_CardSuitEnum.Spades, 8), Card(E_CardSuitEnum.Spades, 7));
        SetTail(1, Card(E_CardSuitEnum.Hearts, 7));
        SetTail(2, Card(E_CardSuitEnum.Hearts, 13), Card(E_CardSuitEnum.Hearts, 12));
        SetTail(3, Card(E_CardSuitEnum.Hearts, 1));
        SetTail(4, Card(E_CardSuitEnum.Hearts, 2));
        SetTail(5, Card(E_CardSuitEnum.Spades, 13));
        SetTail(6, Card(E_CardSuitEnum.Diamonds, 1));
        SetTail(7, Card(E_CardSuitEnum.Spades, 7));
    }

    static IEnumerator CheckRankRelics(Report report)
    {
        var columns = CardsStore.Instance.columns;
        var rules = CardRuleManager.Instance;
        void Move(int from, int count, int to)
        {
            var drag = rules.GetDraggableCards(columns[from][^count], out _, out var used);
            Check(!used && drag.Count == count && CardsManager.Instance.MoveCards(drag, to, used) &&
                  columns[to].GetRange(columns[to].Count - count, count).SequenceEqual(drag),
                  $"第 {from + 1} 列的 {count} 张牌应可直接移到第 {to + 1} 列");
        }
        void CheckBlocked(int index)
        {
            var column = columns[index];
            Check(rules.GetDraggableCards(column[^2], out var blocked, out _).Count == 0 &&
                  blocked == column[^1], $"第 {index + 1} 列末两张不应能一起拖");
        }
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Move(0, 1, 1);
        CheckBlocked(1);
        Move(1, 1, 7);
        CheckBlocked(7);
        Move(7, 1, 0);
        report.steps.Add("黑桃 7 可叠到红心 7 或黑桃 7，均不能一起拖，末牌可单独移回 8");
        Check(!rules.CanMove(rules.GetDraggableCards(columns[2][^2], out _, out _), 5, out _),
              "双生印不应允许 K、Q 整串叠到 K");
        Move(2, 2, 3);
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Move(3, 3, 4);
        report.steps.Add("红心 K、Q 接到红心 A，三张一起移到红心 2");
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Move(5, 1, 6);
        CheckBlocked(6);
        report.steps.Add("黑桃 K 可接方块 A，不能一起拖");
    }

    static void CaptureRankTable(string dir, string stage, Report report)
    {
        report.steps.Add($"{stage} 顶栏 {RelicManager.Instance.Relics.Count} 件，Draw Calls {UnityStats.drawCalls}，SetPass {UnityStats.setPassCalls}");
        Capture(Path.Combine(dir, stage + ".png"));
    }

    static IEnumerator CaptureRelics(string dir, params E_RelicEnum[] ids)
    {
        var ui = UIManager.Instance;
        var items = UnityEngine.Object.FindObjectsByType<RelicItemModule>();
        foreach (var id in ids)
        {
            var icon = RelicResManager.Instance.GetIcon(id);
            var item = items.Single(i => i.comps.imgIcon.sprite == icon);
            Check(icon && item.comps.imgIcon.isActiveAndEnabled && !item.comps.imgNum.gameObject.activeSelf,
                  $"{id} 图标或计数异常");
            item.OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            Capture(Path.Combine(dir, $"{(int)id}-hover.png"));
            item.OnPointerExit(null);
            item.comps.btnRelic.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.6f);
            yield return new WaitForEndOfFrame();
            var panel = ui.GetPanel<ShowOneRelicPanel>();
            Check(panel && panel.IsOpen && panel.comps.imgRelic.sprite == icon, $"{id} 详情未显示对应遗物");
            Capture(Path.Combine(dir, $"{(int)id}-detail.png"));
            panel.comps.btnClose.onClick.Invoke();
            while (panel && (panel.IsOpen || panel.IsTransitioning)) yield return null;
        }
    }

    // 留场四组，第三组发奖后还能使用。自测六组，同时覆盖中途凑满与通关凑满。
    static void PrepareSequenceRewardsPreview(int goal)
    {
        var table = CardsStore.Instance;
        var suits = new[] { E_CardSuitEnum.Spades, E_CardSuitEnum.Hearts, E_CardSuitEnum.Clubs, E_CardSuitEnum.Diamonds };
        Check(table.columns.Count >= 2 * goal && table.straightCount == 0, "接龙演示需要足够的牌列和空白进度");
        table.needStraightNum = goal;
        var events = Framework.Event.EventManager.Instance;
        for (int i = 0; i < goal; i++)
        {
            var stack = table.columns[i * 2];
            var ace = table.columns[i * 2 + 1];
            stack.Clear();
            ace.Clear();
            for (int rank = 13; rank >= 1; rank--)
            {
                var card = CardFactory.Create((int)suits[i % suits.Length], rank);
                card.isFaceUp = true;
                (rank == 1 ? ace : stack).Add(card);
            }
            events.Dispatch<int>(Framework.Event.E_EventEnum.OnColumnChanged, i * 2);
            events.Dispatch<int>(Framework.Event.E_EventEnum.OnColumnChanged, i * 2 + 1);
        }
        events.Dispatch(Framework.Event.E_EventEnum.OnStraightCountChanged);
    }

    static RelicItemModule CheckSequenceBadges(int progress)
    {
        var items = UnityEngine.Object.FindObjectsByType<RelicItemModule>();
        RelicItemModule Item(E_RelicEnum id) =>
            items.Single(i => i.comps.imgIcon.sprite == RelicResManager.Instance.GetIcon(id));
        var reel = Item(E_RelicEnum.ReturnReel);
        var badge = reel.comps.imgNum;
        Check(badge.isActiveAndEnabled && badge.sprite?.name == "BuffCount" && badge.color == Color.white &&
              reel.comps.txtNum.isActiveAndEnabled && reel.comps.txtNum.text == progress.ToString(),
              $"回线轮角标底图或进度异常，应显示 {progress}");
        Check(!Item(E_RelicEnum.PeekCandle).comps.imgNum.gameObject.activeSelf, "窥牌烛不应显示计数");
        return reel;
    }

    static IEnumerator CheckSequenceRewards(Report report)
    {
        var table = CardsStore.Instance;
        var relics = RelicManager.Instance;
        var buffs = BuffManager.Instance;
        const E_RelicEnum reel = E_RelicEnum.ReturnReel;
        Check(relics.Has(reel) && relics.Has(E_RelicEnum.PeekCandle) && relics.GetCount(reel) == 0,
            "接龙自测需要新获得的回线轮和窥牌烛");
        int peek = buffs.GetCount(E_BuffEnum.Peek);
        int free = buffs.GetCount(E_BuffEnum.FreeDrag);
        for (int n = 1; n <= 6; n++)
        {
            while (!CardGameModule.Instance.CanCardInput) yield return null;
            int target = (n - 1) * 2;
            var ace = table.columns[target + 1].Last();
            var drag = CardRuleManager.Instance.GetDraggableCards(ace, out _, out var used);
            Check(CardsManager.Instance.MoveCards(drag, target, used), $"第 {n} 组落牌失败");
            Check(table.straightCount == n - 1, "回收动画之前不应提前计数");
            while (table.straightCount < n) yield return null;
            int progress = n == 6 ? 3 : n % 3;
            CheckSequenceBadges(progress);
            Check(relics.GetCount(reel) == progress && buffs.GetCount(E_BuffEnum.Peek) == peek + n
                && buffs.GetCount(E_BuffEnum.FreeDrag) == free + (n >= 3 ? 1 : 0), $"第 {n} 组进度或奖励错误");
            report.steps.Add($"第 {n} 组回收，回线轮 {progress}，窥视 +{n}，自由抓取 +{(n >= 3 ? 1 : 0)}");
        }
        while (CardsManager.Instance.IsPlaying) yield return null;
        var saved = SaveManager.Instance.Load<RunSaveData>(Key);
        Check(!buffs.Has(E_BuffEnum.Peek) && !buffs.Has(E_BuffEnum.FreeDrag) &&
            saved.relics.Single(r => r.Id == reel).Count == 3, "通关后应清空 Buff 并保存回线轮的 3 点进度");

        // 固定种子首战后经过小商店和加牌关，只有再次进入打牌关才能兑现角标。
        var ui = UIManager.Instance;
        var levels = LevelStore.Instance;
        while (!ui.IsOpen<LittleShopPanel>()) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        ui.GetPanel<LittleShopPanel>().comps.btnSkip.onClick.Invoke();
        while (!ui.IsOpen<LevelPanel>()) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        LevelManager.Instance.SelectLevel(levels.allLevels.First(p =>
            levels.IsUnlocked(p.Key) && LevelTypeRules.UsesAddCard(p.Value)).Key);
        while (!ui.IsOpen<AddCardPanel>()) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        Check(relics.GetCount(reel) == 3 && !buffs.Has(E_BuffEnum.FreeDrag), "加牌关不应领取回线轮奖励");
        ui.GetPanel<AddCardPanel>().comps.btnSkip.onClick.Invoke();
        while (!ui.IsOpen<LevelPanel>()) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        LevelManager.Instance.SelectLevel(levels.allLevels.First(p =>
            levels.IsUnlocked(p.Key) && p.Value.ColumnNum > 0).Key);
        while (!CardGameModule.Instance.CanCardInput) yield return null;
        Check(relics.GetCount(reel) == 0 && buffs.GetCount(E_BuffEnum.FreeDrag) == free + 1 &&
              buffs.GetCount(E_BuffEnum.Peek) == peek, "下一打牌关奖励或角标重置错误");
        CheckSequenceBadges(0);
        report.steps.Add("小商店和加牌关保留 3，下一打牌关领取 1 次自由抓取并归零");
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
