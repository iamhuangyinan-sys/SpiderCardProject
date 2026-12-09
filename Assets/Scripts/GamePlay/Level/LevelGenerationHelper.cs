using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

/// <summary>纯数据生成器：不读取 Store，相同输入生成相同地图。</summary>
public static class LevelGenerationHelper
{
    private const int MaxCombatStep = 1;

    public static RunMapData Generate(int seed, int difficulty, IReadOnlyList<LevelConfig> configs,
        IReadOnlyList<LevelEventConfig> eventConfigs, int[] chapterAttempts = null,
        CancellationToken cancellation = default)
    {
        var eventPools = BuildEventPools(eventConfigs);
        var map = new RunMapData { seed = seed, generatorVersion = LevelGenerationSettings.Version };
        for (int chapter = 1; chapter <= LevelGenerationSettings.ChapterCount; chapter++)
        {
            int chapterSeed = chapter == 1 ? seed : DeriveSeed(seed, chapter, 4);
            var config = configs.FirstOrDefault(c => c.Id == chapter.ToString());
            var levelTypes = GetWeightedLevelTypes(chapter, config);
            foreach (int type in levelTypes.SelectMany(row => row.Types.Where((_, i) => row.Weights[i] > 0))
                         .Where(LevelTypeRules.UsesOpeningEvent).Distinct())
            {
                if (!eventPools.ContainsKey((type, chapter)))
                    throw new InvalidOperationException($"LevelEventConfig 第 {chapter} 大关的关卡类型 {type} 没有正权重事件");
            }
            map.chapters.Add(GenerateChapter(chapter, chapterSeed, difficulty, levelTypes, eventPools,
                chapterAttempts, cancellation));
        }
        return map;
    }

    private static Dictionary<(int Type, int World), List<(int Id, int Weight)>> BuildEventPools(
        IReadOnlyList<LevelEventConfig> configs)
    {
        var pools = new Dictionary<(int Type, int World), List<(int Id, int Weight)>>();
        foreach (var config in configs.OrderBy(config => config.Id, StringComparer.Ordinal))
        {
            if (config.Weight < 0)
                throw new InvalidOperationException($"LevelEventConfig 事件 {config.Id} 的权重不能为负数");
            if (config.Weight == 0 || !LevelTypeRules.UsesOpeningEvent(config.LevelType)) continue;

            if (!int.TryParse(config.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id)
                || id.ToString(CultureInfo.InvariantCulture) != config.Id || !LevelEventRegistry.HasHandler(id))
                throw new InvalidOperationException($"LevelEventConfig 事件 {config.Id} 的 ID 无效或未注册");
            if (config.World == null || config.World.Count == 0
                || config.World.Any(world => world < 1 || world > LevelGenerationSettings.ChapterCount))
                throw new InvalidOperationException($"LevelEventConfig 事件 {config.Id} 的大关列表无效");

            foreach (int world in config.World.Distinct())
            {
                var key = (config.LevelType, world);
                if (!pools.TryGetValue(key, out var pool))
                    pools.Add(key, pool = new List<(int Id, int Weight)>());
                pool.Add((id, config.Weight));
            }
        }
        return pools;
    }

    private static T PickEvent<T>(Random random, List<(T Id, int Weight)> pool)
    {
        double ticket = random.NextDouble() * pool.Sum(entry => (long)entry.Weight);
        foreach (var (id, weight) in pool)
        {
            ticket -= weight;
            if (ticket < 0) return id;
        }
        return pool[^1].Id;
    }

    internal static void ResolveRandomEvent(RunLevelData node, int mapSeed, int difficulty,
        IReadOnlyList<RandomEventLevelConfig> configs)
    {
        int nodeNumber = int.Parse(node.Id, CultureInfo.InvariantCulture);
        var pool = RandomEventLevelRules.BuildPool(configs);
        string eventId = PickEvent(new Random(DeriveSeed(mapSeed, nodeNumber, 9)), pool);
        if (eventId == RandomEventLevelRules.Combat)
        {
            int chapterIndex = RunLevelData.GetChapter(node.Id) - 1;
            float progress = GetCombatProgress(Layer(node));
            var combatRandom = new Random(DeriveSeed(mapSeed, nodeNumber, 10));
            int target = GetNormalTarget(chapterIndex, difficulty, progress, combatRandom);
            var extraDealCards = difficulty >= 3 ? LevelGenerationSettings.Difficulty3ExtraDealCards : 0;
            var noNeighbors = Array.Empty<RunLevelData>();
            FillCombat(noNeighbors, noNeighbors, node, combatRandom, target, first: false, boss: false,
                maxNormal: 0, progress, firstScoreLimit: 0, extraDealCards,
                LevelGenerationSettings.ChapterStraightGoals[chapterIndex]);
            SetCombatReward(node, chapterIndex, difficulty, new Random(DeriveSeed(mapSeed, nodeNumber, 11)));
        }
        node.RandomEventId = eventId;
    }

    private static (int[] Types, int[] Weights)[] GetWeightedLevelTypes(int chapter, LevelConfig config)
    {
        if (config == null) throw new InvalidOperationException($"LevelConfig 缺少第 {chapter} 大关");
        var rows = new[] { config.Level1, config.Level2, config.Level3, config.Level4,
            config.Level5, config.Level6, config.Level7 };
        var result = new (int[] Types, int[] Weights)[rows.Length];
        for (int i = 0; i < rows.Length; i++)
        {
            int layer = i + 1;
            string location = $"LevelConfig 第 {chapter} 大关 Level{layer}";
            var row = rows[i];
            if (row == null || row.Count == 0 || row.Count % 2 != 0)
                throw new InvalidOperationException($"{location} 必须按关卡类型、百分比成对配置");

            var types = new int[row.Count / 2];
            var weights = new int[types.Length];
            var seenTypes = new HashSet<int>();
            for (int j = 0; j < types.Length; j++)
            {
                int type = row[2 * j];
                int weight = row[2 * j + 1];
                if (!IsValidTypeForLayer(type, chapter, layer) || !seenTypes.Add(type))
                    throw new InvalidOperationException($"{location} 的关卡类型 {type} 在该层无效或重复");
                if (weight < 0 || weight > 100)
                    throw new InvalidOperationException($"{location} 的关卡类型 {type} 百分比必须在 0 到 100 之间");
                types[j] = type;
                weights[j] = weight;
            }
            if (weights.Sum() != 100)
                throw new InvalidOperationException($"{location} 的关卡类型百分比合计必须为 100");
            result[i] = (types, weights);
        }
        return result;
    }

    private static RunChapterData GenerateChapter(int chapter, int seed, int difficulty,
        (int[] Types, int[] Weights)[] levelTypes,
        Dictionary<(int Type, int World), List<(int Id, int Weight)>> eventPools,
        int[] chapterAttempts, CancellationToken cancellation)
    {
        // 先抽取每层各位置的类型，地图结构重试时沿用结果。
        var typeRandom = new Random(DeriveSeed(seed, 0, 5));
        var sampledTypes = new int[levelTypes.Length][];
        for (int i = 0; i < levelTypes.Length; i++)
        {
            var (candidates, weights) = levelTypes[i];
            var types = new int[LevelGenerationSettings.MaximumNodesPerLayer];
            for (int index = 0; index < types.Length; index++)
                types[index] = candidates[Pick(typeRandom, weights)];
            sampledTypes[i] = types;
        }

        // Boss 可能无法同时满足前置战斗的参数和评分差，有限重试连线与战斗候选。
        // 重试种子只由原种子和次数决定，输入相同仍会生成完全相同的地图。
        InvalidOperationException lastError = null;
        for (int attempt = 0; attempt < 16; attempt++)
        {
            cancellation.ThrowIfCancellationRequested();
            if (chapterAttempts != null) chapterAttempts[chapter - 1] = attempt + 1;
            try { return GenerateAttempt(chapter, seed, attempt, difficulty, sampledTypes, eventPools); }
            catch (InvalidOperationException error) { lastError = error; }
        }
        throw new InvalidOperationException($"第 {chapter} 大关生成重试后仍无合法组合，请检查生成参数", lastError);
    }

    private static RunChapterData GenerateAttempt(int chapter, int seed, int attempt, int difficulty,
        int[][] sampledTypes, Dictionary<(int Type, int World), List<(int Id, int Weight)>> eventPools)
    {
        var random = new Random(attempt == 0 ? seed : DeriveSeed(seed, attempt, 3));
        var chapterData = new RunChapterData();
        var levels = chapterData.levels;
        int convergenceLayer = 1 + Pick(random, LevelGenerationSettings.ConvergenceLayerWeights);
        var layers = new List<List<RunLevelData>>();
        for (int layer = 1; layer <= LevelGenerationSettings.LayerCount; layer++)
        {
            // 保留地图原有的汇合与随机分叉。
            int count = layer == 1 || layer == LevelGenerationSettings.LayerCount || layer == convergenceLayer
                ? 1 : random.Next(2, LevelGenerationSettings.MaximumNodesPerLayer + 1);
            var nodes = new List<RunLevelData>();
            for (int index = 1; index <= count; index++)
            {
                var node = new RunLevelData
                {
                    Id = $"{chapter:00}{layer:00}{index:00}01",
                    NextLevelId = "",
                    LevelType = sampledTypes[layer - 1][index - 1]
                };
                nodes.Add(node);
                levels.Add(node);
            }
            layers.Add(nodes);
        }
        for (int layer = 0; layer < layers.Count - 1; layer++)
            Connect(layers[layer], layers[layer + 1], random);
        PruneDiagonalLinks(layers, new Random(DeriveSeed(seed, attempt, 7)));

        var combatPredecessors = levels.Where(node => LevelTypeRules.UsesCombat(node.LevelType))
            .ToDictionary(node => node, node => PreviousCombats(levels, node).Distinct().ToList());
        int maxNormal = 0;
        int chapterIndex = chapter - 1;
        int difficultyTargetBonus = difficulty >= 3 ? LevelGenerationSettings.Difficulty3TargetBonuses[chapterIndex] : 0;
        var chapterGoals = LevelGenerationSettings.ChapterStraightGoals[chapterIndex];
        // 随目标上限提高 Boss 的评分目标，让高次数的组合实际有机会被抽中。
        int bossTarget = LevelGenerationSettings.BossTarget + difficultyTargetBonus
            + LevelGenerationSettings.BossChapterTargetBonuses[chapterIndex]
            + LevelGenerationSettings.GoalPressure[chapterGoals.Maximum]
            - LevelGenerationSettings.GoalPressure[LevelGenerationSettings.ChapterStraightGoals[0].Maximum];
        int extraDealCards = difficulty >= 3 ? LevelGenerationSettings.Difficulty3ExtraDealCards : 0;
        int combatRetrySeed = DeriveSeed(seed, attempt, 6);
        foreach (var node in levels)
        {
            int layer = Layer(node);
            if (!LevelTypeRules.UsesCombat(node.LevelType)) continue;
            bool isFirst = node.LevelType == (int)E_LevelTypeEnum.Tutorial;
            bool isBoss = node.LevelType == (int)E_LevelTypeEnum.Boss;
            int nodeIndex = layer * 100 + Index(node);
            if (LevelTypeRules.UsesOpeningEvent(node.LevelType))
            {
                // 节点的事件种子独立于地图和战斗随机流，生成重试时使用同一个种子。
                var eventRandom = new Random(DeriveSeed(seed, nodeIndex, 8));
                node.LevelEvent = PickEvent(eventRandom, eventPools[(node.LevelType, chapter)]);
            }
            var nodeRandom = new Random(DeriveSeed(seed, nodeIndex, 1));
            float progress = GetCombatProgress(layer);
            int target = isFirst ? LevelGenerationSettings.FirstTarget + difficultyTargetBonus : isBoss
                ? Math.Max(bossTarget, maxNormal + LevelGenerationSettings.BossMinimumGap)
                : GetNormalTarget(chapterIndex, difficulty, progress, nodeRandom);
            // 目标评分沿用原种子，重试时换一组候选，避免相同连线反复抽出相同参数。
            var combatRandom = attempt == 0 ? nodeRandom : new Random(DeriveSeed(combatRetrySeed, nodeIndex, 1));
            // 汇合到同一场战斗的前置节点需要为后继保留共同候选。
            var otherPredecessors = combatPredecessors.Values
                .Where(nodes => nodes.Contains(node))
                .SelectMany(nodes => nodes)
                .Where(other => other.ColumnNum > 0);
            FillCombat(combatPredecessors[node], otherPredecessors, node, combatRandom, target, isFirst, isBoss, maxNormal,
                progress, LevelGenerationSettings.FirstScoreLimit + difficultyTargetBonus, extraDealCards, chapterGoals);
            if (!isFirst && !isBoss) maxNormal = Math.Max(maxNormal, (int)node.difficulty);
            SetCombatReward(node, chapterIndex, difficulty, new Random(DeriveSeed(seed, nodeIndex, 2)));
        }
        if (!ValidateChapter(chapterData, chapter)) throw new InvalidOperationException($"第 {chapter} 大关地图无效");
        return chapterData;
    }

    private static float GetCombatProgress(int layer) =>
        (float)(layer - 2) / Math.Max(1, LevelGenerationSettings.LayerCount - 3);

    private static int GetNormalTarget(int chapterIndex, int difficulty, float progress, Random random)
    {
        var (start, end) = LevelGenerationSettings.NormalTargets[chapterIndex];
        int bonus = difficulty >= 3 ? LevelGenerationSettings.Difficulty3TargetBonuses[chapterIndex] : 0;
        int tier = Pick(random, LevelGenerationSettings.TierWeights);
        return RoundScore(start + progress * (end - start)) + bonus + LevelGenerationSettings.TierOffsets[chapterIndex][tier];
    }

    private static void SetCombatReward(RunLevelData node, int chapterIndex, int difficulty, Random random)
    {
        double reward = Math.Clamp(100 + LevelGenerationSettings.RewardDifficultySlope * (node.difficulty - 90),
                80, LevelGenerationSettings.MaxBaseReward)
            + LevelGenerationSettings.ChapterRewardBonuses[chapterIndex];
        if (node.LevelType == (int)E_LevelTypeEnum.Boss) reward += LevelGenerationSettings.BossBonus;
        if (node.LevelType == (int)E_LevelTypeEnum.Elite) reward += LevelGenerationSettings.EliteBonus;
        reward *= 1 + (random.NextDouble() * 2 - 1) * LevelGenerationSettings.RewardJitter;
        node.FinishReward = (int)Math.Round(reward / 5) * 5;
        if (node.LevelType == (int)E_LevelTypeEnum.Tutorial)
            node.FinishReward = Math.Max(LevelGenerationSettings.FirstMinimumReward, node.FinishReward);
        if (difficulty >= 4)
            node.FinishReward = ApplyDifficulty4Reward(node.FinishReward);
    }

    // 有序的阶梯连线：覆盖双方所有节点且不交叉，按居中后的实际行位置限制跨度。
    private static void Connect(List<RunLevelData> from, List<RunLevelData> to, Random random)
    {
        int a = 0, b = 0;
        while (true)
        {
            from[a].NextLevelId += (from[a].NextLevelId.Length == 0 ? "" : ";") + to[b].Id;
            if (a == from.Count - 1 && b == to.Count - 1) break;
            bool canAdvanceFrom = a + 1 < from.Count && CanConnect(a + 1, from.Count, b, to.Count);
            bool canAdvanceTo = b + 1 < to.Count && CanConnect(a, from.Count, b + 1, to.Count);
            if (canAdvanceFrom && canAdvanceTo)
            {
                if (random.Next(2) == 0) a++;
                else b++;
            }
            else if (canAdvanceFrom) a++;
            else if (canAdvanceTo) b++;
            else throw new InvalidOperationException("相邻层节点数量无法在一个节点间距内连接");
        }
    }

    private static void PruneDiagonalLinks(List<List<RunLevelData>> layers, Random random)
    {
        var candidates = new List<(int Layer, RunLevelData From, string To)>();
        int totalLinks = 0;
        for (int layer = 0; layer < layers.Count - 1; layer++)
        {
            var from = layers[layer];
            var to = layers[layer + 1];
            var outgoing = from.Select(Next).ToArray();
            int linkCount = outgoing.Sum(ids => ids.Length);
            totalLinks += linkCount;
            // 每个起点留一个出口后，仍须至少有一个起点可以分叉。
            if (linkCount <= from.Count + 1) continue;
            var incoming = outgoing.SelectMany(ids => ids).ToLookup(id => id);
            for (int a = 0; a < from.Count; a++)
            {
                if (outgoing[a].Length < 2) continue;
                for (int b = 0; b < to.Count; b++)
                {
                    string target = to[b].Id;
                    if (GetRowOffset(a, from.Count) == GetRowOffset(b, to.Count)
                        || incoming[target].Count() < 2 || !outgoing[a].Contains(target)) continue;
                    candidates.Add((layer, from[a], target));
                }
            }
        }

        int removalBudget = RoundScore(totalLinks * LevelGenerationSettings.DiagonalLinkPruneRatio);
        for (int removed = 0; removed < removalBudget && candidates.Count > 0; removed++)
        {
            var candidate = candidates[random.Next(candidates.Count)];
            candidate.From.NextLevelId = string.Join(";", Next(candidate.From).Where(id => id != candidate.To));
            // 每对相邻层最多删一条，其余候选的入口和出口计数保持有效。
            candidates.RemoveAll(link => link.Layer == candidate.Layer);
        }
    }

    /// <summary>与地图 UI 共用居中行坐标，单位为一个节点间距。</summary>
    public static float GetRowOffset(int index, int count) => (count - 1) / 2f - index;

    private static bool CanConnect(int fromIndex, int fromCount, int toIndex, int toCount) =>
        Math.Abs(GetRowOffset(fromIndex, fromCount) - GetRowOffset(toIndex, toCount)) <= 1f;

    private static void FillCombat(IReadOnlyList<RunLevelData> previous, IEnumerable<RunLevelData> otherPredecessors,
        RunLevelData node, Random random,
        int target, bool first, bool boss, int maxNormal, float progress, int firstScoreLimit, int extraDealCards,
        (int Minimum, int Maximum) chapterGoals)
    {
        int minColumns = first ? LevelGenerationSettings.MaximumColumns : LevelGenerationSettings.MinimumColumns;
        int maxColumns = LevelGenerationSettings.MaximumColumns;
        int minPockets = first ? LevelGenerationSettings.MaximumPockets : LevelGenerationSettings.MinimumPockets;
        int maxPockets = LevelGenerationSettings.MaximumPockets;
        foreach (var other in otherPredecessors)
        {
            minColumns = Math.Max(minColumns, other.ColumnNum - 2 * MaxCombatStep);
            maxColumns = Math.Min(maxColumns, other.ColumnNum + 2 * MaxCombatStep);
            minPockets = Math.Max(minPockets, other.PocketNum - 2 * MaxCombatStep);
            maxPockets = Math.Min(maxPockets, other.PocketNum + 2 * MaxCombatStep);
        }
        var candidates = new List<RunLevelData>();
        var weights = new List<double>();
        bool early = progress <= 0.25f;
        bool late = progress > 0.5f;
        // 枚举目标/列/槽，避免随机重试碰不到合法组合；发牌轮廓做有限采样。
        for (int c = minColumns; c <= maxColumns; c++)
        for (int p = minPockets; p <= maxPockets; p++)
        for (int goal = first ? 1 : chapterGoals.Minimum; goal <= (first ? 2 : chapterGoals.Maximum); goal++)
        {
            if (previous.Any(n => Math.Abs(n.ColumnNum - c) > MaxCombatStep
                || Math.Abs(n.PocketNum - p) > MaxCombatStep)) continue;
            int goalWeight = first ? (goal == 1 ? 30 : 70) : boss ? (goal == chapterGoals.Maximum - 1 ? 70 : 30)
                : (early ? LevelGenerationSettings.EarlyGoalWeights : late
                    ? LevelGenerationSettings.LateGoalWeights : LevelGenerationSettings.MiddleGoalWeights)[goal - chapterGoals.Minimum];
            if (goalWeight == 0) continue;
            for (int sample = 0; sample < LevelGenerationSettings.CandidateCount / 10; sample++)
            {
                int shorts = first ? random.Next(5, 8) : random.Next(3, 7);
                var candidate = new RunLevelData { ColumnNum = c, PocketNum = p, NeedStraightNum = goal };
                for (int col = 0; col < c; col++)
                    candidate.initialCards.Add(col < shorts ? 2 : random.Next(first ? 3 : 4, first ? 5 : 6));
                if (extraDealCards > 0)
                {
                    int extra = random.Next(extraDealCards + 1);
                    for (int card = 0; card < extra; card++)
                        candidate.initialCards[random.Next(shorts, c)]++;
                }
                // 地图统一按参考牌数评分，实际可发张数在进关后结算。
                candidate.initialCards = FitDeal(candidate.initialCards, c, LevelGenerationSettings.ReferenceDeckCount);
                candidate.difficulty = Score(candidate);
                if (first && candidate.difficulty > firstScoreLimit) continue;
                if (boss && candidate.difficulty < maxNormal + LevelGenerationSettings.BossMinimumGap) continue;
                double distance = (candidate.difficulty - target) / LevelGenerationSettings.DifficultyTolerance;
                int baseColumn = !first && !early && (boss || late)
                    ? LevelGenerationSettings.MinimumColumns : LevelGenerationSettings.MaximumColumns;
                int basePocket = !first && (boss || late)
                    ? LevelGenerationSettings.MinimumPockets : LevelGenerationSettings.MaximumPockets;
                double weight = goalWeight * (c == baseColumn ? 0.7 : 0.15) * (p == basePocket ? 0.7 : 0.15)
                    * Math.Exp(-0.5 * distance * distance);
                candidates.Add(candidate);
                weights.Add(weight);
            }
        }
        if (candidates.Count == 0) throw new InvalidOperationException($"关卡 {node.Id} 无合法组合，请检查生成参数");
        double ticket = random.NextDouble() * weights.Sum();
        int selected = weights.Count - 1;
        for (int i = 0; i < weights.Count; i++)
        {
            ticket -= weights[i];
            if (ticket <= 0) { selected = i; break; }
        }
        var chosen = candidates[selected];
        node.ColumnNum = chosen.ColumnNum;
        node.PocketNum = chosen.PocketNum;
        node.NeedStraightNum = chosen.NeedStraightNum;
        node.initialCards = chosen.initialCards;
        node.difficulty = chosen.difficulty;
        node.initialCards.Sort();
    }

    private static int RoundScore(double score) => (int)Math.Floor(score + 0.5);

    internal static int ApplyDifficulty4Reward(int reward) =>
        (int)Math.Round(reward * LevelGenerationSettings.Difficulty4RewardMultiplier / 5) * 5;

    public static int Score(RunLevelData node)
    {
        int shorts = node.initialCards.Count(n => n <= 2);
        // 平均盖牌数减去基准 2.5，合并分母后再计算评分，避免半分提前舍入。
        double hiddenPressure = LevelGenerationSettings.HiddenPressure
            * (2 * node.initialCards.Sum() - 7 * node.ColumnNum) / (2d * node.ColumnNum);
        return RoundScore(100 + LevelGenerationSettings.ColumnPressure * (12 - node.ColumnNum)
            + LevelGenerationSettings.PocketPressure * (3 - node.PocketNum)
            + hiddenPressure
            + LevelGenerationSettings.ShortColumnPressure * (5 - shorts)
            + LevelGenerationSettings.GoalPressure[node.NeedStraightNum]
            + (node.NeedStraightNum >= 4 && node.PocketNum == 2 ? 6 : 0));
    }

    /// <summary>删牌后牌数不足时确定性削减深列；极端小牌组也不会发出未翻开的半列。</summary>
    public static List<int> FitDeal(IReadOnlyList<int> plan, int columns, int available)
    {
        var result = new List<int>();
        for (int i = 0; i < columns; i++)
            result.Add(plan != null && plan.Count == columns ? Math.Max(1, plan[i]) : i < 5 ? 2 : 5);
        int total = result.Sum();
        while (total > Math.Max(0, available))
        {
            int deepest = 0;
            for (int i = 1; i < result.Count; i++) if (result[i] > result[deepest]) deepest = i;
            result[deepest]--;
            total--;
        }
        result.Sort();
        return result;
    }

    private static IEnumerable<RunLevelData> PreviousCombats(List<RunLevelData> levels, RunLevelData node)
    {
        foreach (var parent in levels.Where(n => Next(n).Contains(node.Id)))
        {
            if (LevelTypeRules.UsesCombat(parent.LevelType)) yield return parent;
            else foreach (var ancestor in PreviousCombats(levels, parent)) yield return ancestor;
        }
    }

    public static bool Validate(RunMapData map, out string error)
    {
        error = "无效的本局地图";
        if (map?.chapters?.Count != LevelGenerationSettings.ChapterCount) return false;
        for (int i = 0; i < map.chapters.Count; i++)
        {
            if (ValidateChapter(map.chapters[i], i + 1)) continue;
            error = $"第 {i + 1} 大关地图无效";
            return false;
        }
        error = null;
        return true;
    }

    private static bool ValidateChapter(RunChapterData chapterData, int chapter)
    {
        var levels = chapterData?.levels;
        if (levels == null || levels.Count < LevelGenerationSettings.LayerCount) return false;
        var ids = new HashSet<string>();
        foreach (var n in levels)
        {
            if (n?.Id == null || n.Id.Length != 8 || n.Id.Any(c => c < '0' || c > '9') || !ids.Add(n.Id)) return false;
            if (RunLevelData.GetChapter(n.Id) != chapter || Layer(n) < 1 || Layer(n) > LevelGenerationSettings.LayerCount) return false;
        }
        var sorted = levels.OrderBy(Layer).ToList();
        int lastLayer = LevelGenerationSettings.LayerCount;
        if (sorted.Count(n => Layer(n) == 1) != 1 || sorted.Count(n => Layer(n) == lastLayer) != 1) return false;
        var entry = sorted[0];
        var reached = new HashSet<string> { entry.Id };
        foreach (var n in sorted)
        {
            if (!reached.Contains(n.Id)) return false;
            if (!IsValidTypeForLayer(n.LevelType, chapter, Layer(n))) return false;
            bool isBoss = n.LevelType == (int)E_LevelTypeEnum.Boss;
            if (LevelTypeRules.UsesOpeningEvent(n.LevelType)
                ? !LevelEventRegistry.HasHandler(n.LevelEvent) : n.LevelEvent != 0)
                return false;
            if (!string.IsNullOrEmpty(n.RandomEventId)
                && (!LevelTypeRules.IsRandomEvent(n.LevelType) || !RandomEventLevelRules.IsSupported(n.RandomEventId)))
                return false;
            var next = Next(n);
            if (isBoss != (next.Length == 0)) return false;
            foreach (string id in next)
            {
                var child = sorted.Find(x => x.Id == id);
                if (child == null || Layer(child) != Layer(n) + 1) return false;
                reached.Add(id);
            }
            if ((LevelTypeRules.UsesCombat(n.LevelType) || n.RandomEventId == RandomEventLevelRules.Combat)
                && (n.ColumnNum < 1 || n.PocketNum < 0 || n.NeedStraightNum < 1 || n.FinishReward < 0
                    || n.initialCards == null || n.initialCards.Count != n.ColumnNum || n.initialCards.Any(x => x < 1)))
                return false;
        }
        foreach (var node in sorted.Where(n => LevelTypeRules.UsesCombat(n.LevelType)))
        {
            if (PreviousCombats(levels, node).Any(p => Math.Abs(p.ColumnNum - node.ColumnNum) > MaxCombatStep
                || Math.Abs(p.PocketNum - node.PocketNum) > MaxCombatStep)) return false;
        }
        return true;
    }

    private static bool IsValidTypeForLayer(int type, int chapter, int layer)
    {
        if (layer == 1) return type == (int)(chapter == 1 ? E_LevelTypeEnum.Tutorial : E_LevelTypeEnum.Shop);
        if (layer == LevelGenerationSettings.LayerCount) return type == (int)E_LevelTypeEnum.Boss;
        return LevelTypeRules.UsesShop(type) || LevelTypeRules.UsesAddCard(type) || LevelTypeRules.IsRandomEvent(type)
            || (E_LevelTypeEnum)type is E_LevelTypeEnum.Normal or E_LevelTypeEnum.Elite;
    }

    private static int Pick(Random random, int[] weights)
    {
        int ticket = random.Next(weights.Sum());
        for (int i = 0; i < weights.Length; i++) if ((ticket -= weights[i]) < 0) return i;
        return weights.Length - 1;
    }

    private static int DeriveSeed(int seed, int node, int stream)
    {
        unchecked { return (seed * 397) ^ (node * 7919) ^ (stream * 104729); }
    }
    private static int Layer(RunLevelData n) => RunLevelData.GetLayer(n.Id);
    private static int Index(RunLevelData n) => RunLevelData.GetLayerIndex(n.Id);
    private static string[] Next(RunLevelData n) => (n.NextLevelId ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
}
