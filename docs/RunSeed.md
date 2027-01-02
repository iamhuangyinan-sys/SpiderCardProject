# 玩法随机与整局种子

**凡是会改变玩家选择或游戏结果的随机，都必须由整局种子决定。** 包括只触发一次的效果、随机选中的一张牌、低概率附加属性、抽取失败后的重抽和保底分支。音效变体、主菜单吊牌、装饰动画可以自行随机，不能消耗玩法的随机数。

同一游戏版本和配表下，使用相同种子、难度、初始牌组、路线和操作，应得到相同结果。相同节点不会因前面多看了一次牌组、多播了一次动画或多洗了一次牌而改变商店。买牌、删牌、持有遗物及上架历史会改变实际输入，允许结果随之变化。

## 接入方法

先确定一次随机结果归谁、何时生成、哪些抽取应互相独立。整局种子保存在 `RunMapData.seed`，输入范围是有符号 32 位整数，`0` 和负数都是合法种子。仅在开新局且留空时生成种子。正式玩法缺少种子或节点时应查明调用时机，禁止回退到当前时间、GUID、无参 `Random` 或 `UnityEngine.Random`。

| 场景 | 使用方式 | 现有入口 |
| --- | --- | --- |
| 初始牌组、难度补牌 | 地图尚未装载。用 `Create(seed, contextId, purpose)`，分别传组号和难度号 | [BeginBuildHelper](../Assets/Scripts/Helper/BeginBuildHelper.cs) |
| 地图、事件 ID、未知节点、战斗参数与金币 | 保持现有 `DeriveSeed` 编号和生成重试规则。后台生成只使用传入的种子和纯数据 | [LevelGenerationHelper](../Assets/Scripts/GamePlay/Level/LevelGenerationHelper.cs) |
| 进关后按节点生成 | 用 `ForLevel(levelId, purpose, slot)`。传完整的八位节点 ID，如 `03040201`，保留大关、层和分支 | [RunRandomHelper](../Assets/Scripts/GamePlay/Run/RunRandomHelper.cs) |
| 关内多次触发 | 每次开桌创建独立序列，在本关内随有效触发依次抽取。开局洗牌、沉底、洗回、事件牌面、洗入位置、技能造牌分别处理 | [CardTableRandom](../Assets/Scripts/GamePlay/Card/Helper/CardTableRandom.cs) |
| 商店与小商店 | 每个基础货位用固定槽号，蜘蛛券判定及加位独立，四叶牌托只增加第四格。地图商店遗物按剩余候选整批无放回抽取 | [商店规则](ShopRefresh.md#种子与货位) |
| 加牌报价与开包 | 三组报价共用一次抽取过程，购买时按原报价下标重新派生开包序列 | [AddCardLevelManager](../Assets/Scripts/GamePlay/AddCard/AddCardLevelManager.cs) |

### 选择用途与抽取次数

在 [E_RunRandomEnum](../Assets/Scripts/GamePlay/Run/RunRandomHelper.cs) 查找已有用途。新增独立效果时分配未使用的固定数值，保留原编号，停用的编号不挪给其他玩法。若只是给现有池增加条目或调整概率，沿用它的抽取入口。避免把不同用途塞进一个全局随机序列。

**每次调用 `Create` 或 `ForLevel` 都从该序列的起点开始。** 同一次抽取需要多次随机时，把同一个 `System.Random` 传到底。下面是[加牌开包](../Assets/Scripts/GamePlay/AddCard/AddCardRewardGenerator.cs)的调用方式。

```csharp
var random = RunRandomHelper.ForLevel(store.levelId, E_RunRandomEnum.AddCardPack, index);
if (!AddCardRewardGenerator.TryGenerate(offer.typeId, offer.count + 1, random, out var candidates))
    return false;
```

包内选类型、抽预设、解析点数和花色、抽属性及去重重抽都继续使用这个 `random`。如果在重抽循环里按相同参数反复创建，就会反复得到第一次的结果。

若新增遗物每次翻牌有概率生效，给它独立用途，开桌时建立序列，满足触发条件才取下一次随机数。若新增一个可选商品，按独立用途或固定槽号派生，避免开启加位后改变其他商品。不能拿界面排序后的下标、帧号、进程哈希或对象实例 ID 作为稳定编号。

### 候选、预览与续玩

- 候选池采用稳定顺序。配置 ID 用序号比较，枚举用固定数值，牌桌目标按规则确定列和行的遍历顺序。不要依赖字典或集合的枚举顺序。按权重抽取时将随机源传入 [WeightedPool.Draw](../Assets/Scripts/Helper/WeightedPool.cs)。
- [CardHelper](../Assets/Scripts/GamePlay/Card/Helper/CardHelper.cs) 建池校验用 `TryValidatePreset`，关联牌预览用 `TryGetPreview`。实际造牌才给 `TryGetDef` 或 `TryToDef` 传入随机源，连同预设中的 `-9` 点数与花色一起解析。
- [初始牌组预览](../Assets/Scripts/UI/GamePlay/BeginBuildPanel.cs)展示本局实际牌面。输入有效种子后重建，清空输入回到本次会话的种子，确认时沿用预览。打开列表、悬停、试拖、取消或购买条件未满足都不应推进玩法序列。
- [续玩](CardRun.md#存档与牌桌的边界)重开未完成的打牌关，使用存下的有序牌组和节点重建开局。已经确定的商品、报价、开包候选、售出和领取状态直接恢复。后续抽取应能独立定位，不能依赖读档时跳过的随机调用。若确需改存档格式，先执行[存档规则](Framework.md#5-本地存档frameworksave)。

## 验收方法

按改动选择测试，覆盖真正新增的效果。优先比较完整结果，例如牌面、顺序、属性、价格、折扣和实际选中的目标。

1. 固定输入跑两次，对比同节点结果。再换几个种子检查有变化的可能，单次抽中相同结果是正常的。涉及输入时覆盖留空、零、负数和切换后恢复。
2. 插入无关操作或切换额外选项，比较未受影响的结果。连续触发时检查序列会推进，重开后从头复现。
3. 存在续玩入口时，比较直接操作和在关键步骤前后读档的结果。例如先看报价再续玩购买同一个包，或购买后续玩检查已选状态。

| 现有编辑器测试 | 覆盖范围 |
| --- | --- |
| [BeginBuildSeedTests](../Assets/Scripts/Editor/BeginBuildSeedTests.cs) | 初始牌组、切换难度和种子边界 |
| [CardTableRandomTests](../Assets/Scripts/Editor/CardTableRandomTests.cs) | 洗牌、精英牌面和位置、沉底与多轮洗回 |
| [ShopRelicTests](../Assets/Scripts/Editor/ShopRelicTests.cs)、[LittleShopTests](../Assets/Scripts/Editor/LittleShopTests.cs) | 商店加位、遗物、价格和读档快照 |
| [AddCardSeedTests](../Assets/Scripts/Editor/AddCardSeedTests.cs) | 报价后读档、随机包与开包候选 |

实机测试按[控制台自测](../.github/skills/console-test/SKILL.md#整局种子)使用原项目的隔离局。以下命令检查 102 牌组从输入到确认，再重载教学关比较牌列、朝向与发牌堆。编辑器默认测试模式跳过开局洗牌，脚本会在两次开桌时关闭该选项。其他玩法需另测相应入口。

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -CheckRunSeed -TimeoutSeconds 140
```
