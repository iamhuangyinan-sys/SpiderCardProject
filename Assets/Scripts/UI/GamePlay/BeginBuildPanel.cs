using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Framework.Res;
using Framework.UI;
using Framework.Event;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

public partial class BeginBuildPanel : NormalPanel, ISceneInputBlockPanel
{
    protected override bool FadeInOnOpen => true;
    protected override bool FadeOutOnClose => true;

    private const string ItemPath = "Prefab/UI/GamePlay/Module/BeginBuildItemModule";
    [SerializeField, Tooltip("确认构筑成功、第一次展开地图时播放")]
    private AudioClip deckReadyClip = null;

    internal Func<string, string, IReadOnlyList<CardDef>, PreparedMap, string, double, bool> OnConfirm;
    internal sealed class PreparedMap
    {
        public RunMapData Map;
        public Exception Error;
        public double GenerationMs;
        public readonly int[] ChapterAttempts = new int[LevelGenerationSettings.ChapterCount];
    }
    private List<DifficultyConfig> difficulties;
    private int difficultyIndex;
    private List<BeginBuildConfig> builds;
    private readonly List<BeginBuildItemModule> items = new();
    private readonly Dictionary<string, List<CardDef>> baseDecks = new();
    private GameObject itemPrefab;
    private List<CardDef> preview;
    private int selectedIndex;
    private bool confirming;
    private int confirmationVersion;
    private int randomSeed;
    private LevelConfig[] generationConfigs;
    private LevelEventConfig[] generationEventConfigs;
    private CancellationTokenSource generationSession;
    private CancellationTokenSource seededRequest;
    private readonly Dictionary<int, Task<PreparedMap>> prefetchedMaps = new();

    protected override void OnOpen()
    {
        comps.btnRelic.onClick.AddListener(ShowRelic);
        comps.btnLeft.onClick.AddListener(OnLeft);
        comps.btnRight.onClick.AddListener(OnRight);
        comps.btnDifLeft.onClick.AddListener(OnDifficultyLeft);
        comps.btnDifRight.onClick.AddListener(OnDifficultyRight);
        comps.btnCheck.onClick.AddListener(OnCheck);
        comps.btnContinue.onClick.AddListener(OnContinue);
        comps.iptSeed.onValueChanged.AddListener(OnSeedChanged);
        EventManager.Instance.AddListener(E_EventEnum.OnLanguageChanged, RefreshLanguage);
        itemPrefab = ResManager.Instance.Load<GameObject>(ItemPath);
        builds = ConfigHelper.GetAll<BeginBuildConfig>();
        difficulties = DifficultyHelper.GetAll();
        StartGenerationSession();
        RefreshBuild();
    }

    protected override void OnShow()
    {
        baseDecks.Clear();
        comps.iptSeed.SetTextWithoutNotify(string.Empty);
        StartGenerationSession();
        RefreshBuild();
    }
    protected override void OnHide() { }

    protected override bool OnPanelClosing()
    {
        StopGenerationSession();
        return base.OnPanelClosing();
    }

    protected override void OnDisable()
    {
        StopGenerationSession();
        base.OnDisable();
    }

    protected override void OnClose()
    {
        comps.btnRelic.onClick.RemoveListener(ShowRelic);
        comps.btnLeft.onClick.RemoveListener(OnLeft);
        comps.btnRight.onClick.RemoveListener(OnRight);
        comps.btnDifLeft.onClick.RemoveListener(OnDifficultyLeft);
        comps.btnDifRight.onClick.RemoveListener(OnDifficultyRight);
        comps.btnCheck.onClick.RemoveListener(OnCheck);
        comps.btnContinue.onClick.RemoveListener(OnContinue);
        comps.iptSeed.onValueChanged.RemoveListener(OnSeedChanged);
        EventManager.Instance.RemoveListener(E_EventEnum.OnLanguageChanged, RefreshLanguage);
        OnConfirm = null;
        foreach (var item in items)
            if (item != null) Destroy(item.gameObject);
        items.Clear();
        baseDecks.Clear();
        if (itemPrefab != null) ResManager.Instance.UnloadAsset<GameObject>(ItemPath);
        itemPrefab = null;
        preview = null;
    }

    private void OnLeft() => SwitchBuild(-1);
    private void OnRight() => SwitchBuild(1);
    private void OnDifficultyLeft() => SwitchDifficulty(-1);
    private void OnDifficultyRight() => SwitchDifficulty(1);

    private void SwitchDifficulty(int direction)
    {
        if (difficulties.Count == 0) return;
        int next = Mathf.Clamp(difficultyIndex + direction, 0, difficulties.Count - 1);
        if (next == difficultyIndex) return;
        CancelConfirmation();
        difficultyIndex = next;
        RefreshDeckPreview();
        RefreshDifficulty();
    }

    private void RefreshLanguage()
    {
        RefreshBuildName();
        RefreshRelicPreview();
        RefreshDifficulty();
    }

    private void RefreshDifficulty()
    {
        var config = difficulties.Count > 0 ? difficulties[difficultyIndex] : null;
        comps.txtDif.text = config != null ? DifficultyHelper.GetName(config.Id) : string.Empty;
        string description = config != null ? DifficultyHelper.GetDescription(config) : string.Empty;
        comps.txtDifDesc.text = LanguageHelper.ForDarkBackground(description);
        comps.txtDifDesc.gameObject.SetActive(!string.IsNullOrWhiteSpace(description));
        SetArrow(comps.btnDifLeft, difficultyIndex > 0);
        SetArrow(comps.btnDifRight, difficultyIndex < difficulties.Count - 1);
        SetArrow(comps.btnLeft, selectedIndex > 0);
        SetArrow(comps.btnRight, selectedIndex < builds.Count - 1);
        comps.btnContinue.interactable = preview != null && config != null;
    }

    private void SetArrow(UnityEngine.UI.Button button, bool visible)
    {
        button.interactable = visible;
        button.gameObject.SetActive(visible);
    }

    private void SwitchBuild(int direction)
    {
        if (builds.Count == 0) return;
        int next = Mathf.Clamp(selectedIndex + direction, 0, builds.Count - 1);
        if (next == selectedIndex) return;
        CancelConfirmation();
        selectedIndex = next;
        RefreshBuild();
    }

    private void RefreshBuild()
    {
        var cfg = builds.Count > 0 ? builds[selectedIndex] : null;
        RefreshBuildName();
        RefreshRelicPreview();
        RefreshDeckPreview();
        int count = cfg?.Image?.Count ?? 0;
        while (items.Count < count && itemPrefab != null)
        {
            var go = Instantiate(itemPrefab, comps.imgLayout.transform, false);
            items.Add(go.GetComponent<BeginBuildItemModule>());
        }
        for (int i = 0; i < items.Count; i++)
        {
            bool visible = i < count;
            items[i].gameObject.SetActive(visible);
            items[i].SetImage(visible ? cfg.Image[i] : null);
        }
        RefreshDifficulty();
    }

    private void RefreshDeckPreview()
    {
        preview = null;
        if (builds.Count > 0 && difficulties.Count > 0 && TryGetBaseDeck(builds[selectedIndex], out var baseDeck))
            BeginBuildHelper.TryBuildForDifficulty(baseDeck, difficulties[difficultyIndex].Id, out preview);
        comps.btnCheck.interactable = preview != null;
        PrefetchCurrentDifficulty();
    }

    private bool TryGetBaseDeck(BeginBuildConfig config, out List<CardDef> deck)
    {
        if (baseDecks.TryGetValue(config.Id, out deck)) return true;
        if (!BeginBuildHelper.TryBuildBaseDeck(config, out deck)) return false;
        baseDecks.Add(config.Id, deck);
        return true;
    }

    private void RefreshBuildName()
    {
        var cfg = builds.Count > 0 ? builds[selectedIndex] : null;
        comps.txtName.text = cfg != null ? LanguageHelper.Get(cfg.Name) : LanguageHelper.Get("ui_beginbuild_no_deck");
    }

    private void ShowRelic()
    {
        if (confirming || IsTransitioning || builds.Count == 0) return;
        if (RelicHelper.TryGetId(builds[selectedIndex].Relic, out var id))
            ShowOneRelicPanel.ShowOne(id);
    }

    private void RefreshRelicPreview()
    {
        var build = builds.Count > 0 ? builds[selectedIndex] : null;
        bool hasRelic = RelicHelper.TryGetId(build?.Relic, out var id);
        var config = hasRelic ? RelicHelper.GetConfig(id) : null;
        var sprite = hasRelic ? RelicResManager.Instance.GetIcon(id) : null;

        comps.imgRelic.sprite = sprite;
        comps.btnRelic.gameObject.SetActive(sprite != null);
        comps.txtRelicName.text = LanguageHelper.Get(config?.Name);
        comps.txtRelicDesc.text = LanguageHelper.GetOnDark(config?.Description);
        comps.txtRelicName.gameObject.SetActive(config != null);
        comps.txtRelicDesc.gameObject.SetActive(config != null);
    }

    private void OnCheck()
    {
        if (preview == null) return;
        CancelConfirmation();
        ShowCardsPanel.ShowCards(preview, LanguageHelper.Get("title_beginbuild_deck_cards"));
    }

    private void StartGenerationSession()
    {
        StopGenerationSession();
        generationSession = new CancellationTokenSource();
        randomSeed = Guid.NewGuid().GetHashCode();
        // 配表在主线程读取并复制，后台只持有本次选组会话的纯数据。
        generationConfigs = ConfigHelper.GetAll<LevelConfig>().Select(cfg => new LevelConfig
        {
            Id = cfg.Id,
            Level1 = cfg.Level1?.ToList(),
            Level2 = cfg.Level2?.ToList(),
            Level3 = cfg.Level3?.ToList(),
            Level4 = cfg.Level4?.ToList(),
            Level5 = cfg.Level5?.ToList(),
            Level6 = cfg.Level6?.ToList(),
            Level7 = cfg.Level7?.ToList()
        }).ToArray();
        generationEventConfigs = ConfigHelper.GetAll<LevelEventConfig>().Select(cfg => new LevelEventConfig
        {
            Id = cfg.Id,
            LevelType = cfg.LevelType,
            World = cfg.World?.ToList(),
            Weight = cfg.Weight
        }).ToArray();
    }

    private void StopGenerationSession()
    {
        CancelConfirmation();
        generationSession?.Cancel();
        generationSession?.Dispose();
        generationSession = null;
        generationConfigs = null;
        generationEventConfigs = null;
        prefetchedMaps.Clear();
    }

    private void CancelConfirmation()
    {
        confirmationVersion++;
        confirming = false;
        seededRequest?.Cancel();
        seededRequest?.Dispose();
        seededRequest = null;
    }

    private void OnSeedChanged(string value)
    {
        CancelConfirmation();
        PrefetchCurrentDifficulty();
    }

    private void PrefetchCurrentDifficulty()
    {
        if (generationSession == null || preview == null || !string.IsNullOrWhiteSpace(comps.iptSeed.text)) return;
        if (int.TryParse(difficulties[difficultyIndex].Id, NumberStyles.None, CultureInfo.InvariantCulture, out int difficulty)
            && difficulty > 0)
            GetPrefetchedMap(GetGenerationDifficulty(difficulty));
    }

    private static int GetGenerationDifficulty(int difficulty) => difficulty >= 3 ? 3 : 1;

    private Task<PreparedMap> GetPrefetchedMap(int difficulty)
    {
        if (prefetchedMaps.TryGetValue(difficulty, out var task)) return task;
        task = GenerateMapAsync(randomSeed, difficulty, generationSession.Token);
        prefetchedMaps.Add(difficulty, task);
        return task;
    }

    private Task<PreparedMap> GenerateMapAsync(int seed, int difficulty, CancellationToken cancellation)
    {
        var configs = generationConfigs;
        var eventConfigs = generationEventConfigs;
        return Task.Run(() =>
        {
            var stopwatch = Stopwatch.StartNew();
            var result = new PreparedMap();
            try
            {
                result.Map = LevelGenerationHelper.Generate(seed, difficulty, configs, eventConfigs,
                    result.ChapterAttempts, cancellation);
            }
            catch (Exception error)
            {
                result.Error = error;
            }
            result.GenerationMs = stopwatch.Elapsed.TotalMilliseconds;
            return result;
        });
    }

    private async void OnContinue()
    {
        if (!IsOpen || generationSession == null || confirming || preview == null || OnConfirm == null) return;
        var wait = Stopwatch.StartNew();
        string seedText = comps.iptSeed.text.Trim();
        int? seed = null;
        if (seedText.Length > 0)
        {
            if (!int.TryParse(seedText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int parsedSeed))
            {
                comps.iptSeed.text = string.Empty;
                TipHelper.Show(LanguageHelper.Get("tip_beginbuild_seed_invalid"));
                return;
            }
            seed = parsedSeed;
        }
        string buildId = builds[selectedIndex].Id;
        string difficultyId = difficulties[difficultyIndex].Id;
        if (!int.TryParse(difficultyId, NumberStyles.None, CultureInfo.InvariantCulture, out int difficulty) || difficulty < 1)
        {
            TipHelper.Show(LanguageHelper.Get("tip_beginbuild_deck_invalid"));
            return;
        }
        int generationDifficulty = GetGenerationDifficulty(difficulty);
        var deck = preview;
        int version = ++confirmationVersion;
        confirming = true;
        try
        {
            string source;
            Task<PreparedMap> task;
            if (seed.HasValue)
            {
                seededRequest = CancellationTokenSource.CreateLinkedTokenSource(generationSession.Token);
                task = GenerateMapAsync(seed.Value, generationDifficulty, seededRequest.Token);
                source = "手输种子";
            }
            else
            {
                task = GetPrefetchedMap(generationDifficulty);
                source = task.IsCompleted ? "预生成已完成" : "等待预生成";
            }

            var result = await task;
            if (this == null || !IsOpen || version != confirmationVersion) return;
            // 提交后地图归本局持有。004 的金币调整不会写回预生成缓存。
            if (!seed.HasValue) prefetchedMaps.Remove(generationDifficulty);
            if (result.Error != null)
            {
                Debug.LogError($"[Level] 地图生成失败 seed={seed ?? randomSeed}, difficulty={difficultyId}, version={LevelGenerationSettings.Version}, "
                    + $"map={result.GenerationMs:F1}ms, attempts={string.Join("/", result.ChapterAttempts)}");
                Debug.LogException(result.Error);
                TipHelper.Show(LanguageHelper.Get("tip_level_generate_failed"));
                return;
            }
            if (OnConfirm(buildId, difficultyId, deck, result, source, wait.Elapsed.TotalMilliseconds))
            {
                UISoundEffect.PlaySound(deckReadyClip);
            }
            else
            {
                TipHelper.Show(LanguageHelper.Get("tip_beginbuild_deck_invalid"));
                PrefetchCurrentDifficulty();
            }
        }
        catch (Exception error)
        {
            if (this == null || !IsOpen || version != confirmationVersion) return;
            Debug.LogError($"[Level] 地图生成或开局失败 seed={seed ?? randomSeed}, difficulty={difficultyId}");
            Debug.LogException(error);
            TipHelper.Show(LanguageHelper.Get("tip_level_generate_failed"));
        }
        finally
        {
            if (this != null && version == confirmationVersion) CancelConfirmation();
        }
    }
}
