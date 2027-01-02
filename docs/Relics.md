# 遗物设计与验收

从[玩法设计 → 想法与笔记](http://127.0.0.1:4178/?project=SC#ideas/drafts)开始，对照[已接入的遗物](http://127.0.0.1:4178/?project=SC#ideas/relics)。仓库使用 [spidercard-relic](../.agents/skills/spidercard-relic/SKILL.md) 衔接设计和开发。实施时以用户最新确认的规则为准，逐项核对网页、游戏描述、实际触发和测试结果。

## 这次做到哪一步

| 用户要的结果 | 操作和交付 |
| --- | --- |
| 想几个遗物，或评估强度 | 读现有玩法和相近遗物，给出能改变玩家决策的例子、代价和失控风险。只讨论时不写看板 |
| 放入想法栏，或改一下设计 | 新建或更新原想法，重读核对，在同一条上继续改稿 |
| 先在 Unity 看效果 | 在 Game 视图做可交互预览，说明进入方式、操作、哪些效果仍为模拟。按反馈修改并复看，暂停在预览阶段 |
| 接入、调整已上线的效果 | 对齐最新设计，完成正式接入、必要的预览和回归。最后重开干净的隔离局，留给用户验收 |
| 只跑测试、只改文案或图标 | 验证被改的部分，按用户指定范围收尾。普通自测默认退出 |

先查网页、配置、枚举和触发代码。已有实现就复现并核对差异，沿用原编号。用户明确要求接入时，已有可复用的交互可以直接在真实牌局预览，不必为每件遗物造独立样桌或多等一轮批准。修改后的效果若涉及新交互，先试最容易被遮挡、误触或误读的状态。

## 1. 网页设计与改稿

按[项目管理技能](../.github/skills/project-management/SKILL.md)查项目 `SC` 的遗物想法，先看原卡片、设计笔记和相近效果。把外部参考拆成玩家的选择、触发时机和收益，再用[牌桌](CardGame.md)和[整局](CardRun.md)已有机制验证。例如沉底牌要防止刚回收的顺子立刻再接一次，调概率时检查能否绕过这层限制。

| 写在卡片里的内容 | 染线梭示例 |
| --- | --- |
| 标题、摘要 | 染线梭。每关首次将单花普通牌存入牌包时，为它加 1 个变换花色 |
| 触发、对象、消耗 | 每关 1 次。从列中整串存入时，按从上到下的顺序给第一张符合条件的牌加标记 |
| 不触发、重置 | 取消拖动、入包失败、包内换位或整串都不符合条件时不消耗。下个打牌关重置 |
| 玩家怎么验证 | 黑桃 7、6 一起入包，只有 7 获得标记。单独把 7 放到红心 8 上，得到黑桃与红心双花色 7。再次存入普通牌，不再增加标记 |

摘要只写玩家需要知道的短句。详情写边界、与其他遗物或 Buff 的关系、反馈和试法。明确次数按整局、关卡还是单次操作计算，以及扣次数的时机。设计迭代删改过时规则，保留用户补充的笔记和没要求改的字段。网页稀有度由用户调整，仅作设计标注，不参与配表、掉率、定价或效果强度计算。

网页想法编号、任务编号、游戏 ID 各自独立。例如染线梭是 `SC-I003`，游戏里是 `10008`。下面仅预览一项摘要修改，用实际目标和新文案替换示例。若详情仍写着旧规则，在同一条 `updateIdea` 里连同 `details` 一起改，保留无关的用户笔记。新建时用 `createIdea` 和 `category`、`title`、`summary`，不指定编号。

```powershell
$cli = 'F:/Workspace/SpiderCardBoard/tasks.js'
node $cli projects
$board = node $cli ideas 遗物 --project SC | ConvertFrom-Json
$idea = $board.ideas | Where-Object { $_.id -eq 'SC-I003' -and $_.title -eq '染线梭' }
if ($board.projectId -ne 'SC' -or !$idea) { throw '核对目标项目与想法' }
$proposal = @{
    projectId = $board.projectId
    revision = $board.revision
    operations = @(@{ action = 'updateIdea'; id = $idea.id; summary = '每关首次将单花普通牌存入牌包时，为它加 1 个变换花色' })
} | ConvertTo-Json -Depth 5
$proposal | node $cli preview - --project SC
```

已有写入授权且预览差异正确时，执行 `$proposal | node $cli apply - --project SC`，再读 `ideas` 确认。无差异就跳过提交。修订冲突时重读后重新预览。想法和任务分批提交，共享修订号。禁止直接改看板存储文件。

## 2. 在 Unity 复看

先用 `unity status --project-path (Get-Location).Path` 确认当前工程。保留用户正在操作的牌局及未保存场景，配表导出按[项目指令](../AGENTS.md)处理。仅在自己开的预览和测试局里安排测试条件。

- **暗牌和发牌**。从编辑模式的 `Main` 执行 `Tools/SpiderCard/暗牌与发牌预览`。[样桌](../Assets/Scripts/Editor/TableStudy/PeekTablePreview.cs)中按 F 切换拥挤局面，R 重置。看悬停、移出、点击详情、满列、顶栏遮挡和暗牌翻开后的反馈。样桌预置遗物和 Buff，未正式开局，不能验证拖牌、发放次数、控制台或存档。
- **其他遗物**。用下文的隔离局复现。例如预览染线梭，运行第 5 节的留场命令，把两条示例命令换成一条 `'add relic 10008'`，从列末拖单花普通牌入包，再将它接到异花、点数大 1 的明牌上。新表现尚未接入时，可在编辑器中准备临时牌面，复用真实输入、牌面和面板。预览数据与正式开局隔离，写明尚未生效的部分。
- **修改后**。用相同条件复看改动前后，至少确认正常触发和一个边界。沿用已有输入约定，例如窄缝镜只改变打开后的列表，保留发牌堆点击方式。保存实机截图并记录分辨率，涉及动画时检查进入、退出和快速切换。

## 3. 正式接入

| 环节 | 代码与检查点 |
| --- | --- |
| 身份和文案 | 先核对 [RelicConfig.xlsx](../Config/Excel/RelicConfig.xlsx) 和 [RelicEnum.cs](../Assets/Scripts/GamePlay/Relic/RelicEnum.cs)。新增选未占用 ID，修改沿用原 ID。表中 `Id` 是数字字符串，`Name` 和 `Description` 填 `relic_name_<ID>` 和 `relic_desc_<ID>`，`Icon` 填无扩展名的文件名 |
| 导出 | 中英文进 [LanguageConfig.xlsx](../Config/Excel/LanguageConfig.xlsx)，短句省句号和装饰分隔点，保留次数和限制。用原工程 `Tools/Export All Configs` 或批处理 `ConfigExporter.ExportAll`，核对日志、生成差异和字库，不手改生成文件。遵守[配表、多语言、字体规则](../AGENTS.md) |
| 获得和持有 | [RelicHelper](../Assets/Scripts/GamePlay/Relic/RelicHelper.cs) 校验配置与枚举。[RelicManager](../Assets/Scripts/GamePlay/Relic/RelicManager.cs) 的 `TryGrant` 用于控制台授予，打牌时补发适用的本关效果并保存。地图商店的 `TryBuyRelic` 调用 `Add` 添加遗物并通知，扣款和售出状态一并保存。读档走 `ImportFrom` |
| 上架条件 | 在遗物表中设置正数 `Price` 和 `Weight`。地图商店按权重抽取最多 3 件，排除已持有和整局曾上架的遗物。初始三张券不出售，小商店不售遗物。详见[遗物上架与定价](ShopRefresh.md#遗物上架与定价) |
| 开局和状态 | [CardGameModule.StartNewGame](../Assets/Scripts/GamePlay/Card/CardGameModule.cs) 先清 Buff，再调用 `ApplyLevelBonuses`。临时次数放 Buff 或 [CardsStore](../Assets/Scripts/GamePlay/Card/Model/CardsStore.cs)。只在需要跨关保存和展示计数时启用 `IsCount`。修改存档结构、字段含义或文件名时，先按项目指令清受影响的本机旧档，隔离测试不能替代 |
| 牌桌规则 | [CardRuleManager](../Assets/Scripts/GamePlay/Card/Manager/CardRuleManager.cs) 判断合法性，[CardsManager](../Assets/Scripts/GamePlay/Card/Manager/CardsManager.cs) 在成功操作时提交。预览和取消不能扣次数。查看牌堆时在副本排序，不改变真实发牌顺序 |
| 商店与关卡 | 沿 [ShopManager](../Assets/Scripts/GamePlay/Shop/ShopManager.cs)、[ShopGoodsGenerator](../Assets/Scripts/GamePlay/Shop/ShopGoodsGenerator.cs)、[AddCardLevelManager](../Assets/Scripts/GamePlay/AddCard/AddCardLevelManager.cs) 或[整局流程](CardRun.md)找到实际结算点。价格展示与扣款一致，区分刷新、购买、进关和通关，不重复结算 |
| 图标和交互 | 遵循[遗物美术规范](../.github/skills/spidercard-art/references/relics.md)，主体简洁、材质可信、着色版画。放在 [GamePlay/Relic](../Assets/Resources/GamePlay/Relic/)，由 `RelicResManager` 加载，核对 [RelicBuff 图集](Batching.md)和同屏批次。验证顶栏、向下的[悬停提示](HoverTip.md)、点击详情、控制台下拉菜单。涉及预制体或特效用 Unity CLI |

## 4. 控制台自测

从已保存、未播放的单一 `Main` 场景，按[控制台自测](../.github/skills/console-test/SKILL.md)执行。用实际遗物 ID 替换示例。普通回归自动退出，检查 `result.json`、截图和控制台日志。

```powershell
$test = './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1'
& $test -Command 'add relic 10004','add relic 10004','add relic 99999' -Expect '已添加','执行失败：已持有','执行失败：遗物 ID 无效' -Capture
```

先核对持有、隔离档落盘和重复添加无副作用。控制台授予只证明能调试获得。单独核对初始遗物、奖励或购买等设计指定的获取途径，交付时说清已开放哪些。对新增效果在[测试脚本](../.github/skills/console-test/scripts/SpiderConsoleTest.cs)、[牌桌规则测试](../Assets/Scripts/Editor/CardPlacementTests.cs)或对应业务测试补断言。[资源测试](../Assets/Scripts/Editor/ConfiguredArtTests.cs)可核对引用。

实操需要一局单独的测试局。按第 5 节命令保留播放，先自行验证下表的操作，按需覆盖未持有、取消、耗尽和跨关重置。在触发后另拍效果图，脚本自动截图只记录命令执行后的状态。测试结束时核对 `UnityEditor.SessionState.GetString("SpiderCard.ConsoleTest", "")` 与本次 `Temp/ConsoleTest-<GUID>` 的 GUID 一致，只停止自己尚未交给用户的测试局。再为用户开一局，留足操作次数。

| 遗物 | 玩家验收动作与预期 |
| --- | --- |
| 猫眼石 10004 | 初始 2 层窥视。激活后取消不扣，选有暗牌的列仅扣 1 层，眼睛随牌直到翻开 |
| 窄缝镜 10005 | 打开发牌堆，前 3 张按发牌顺序，其余按花色点数。对照实际发牌。余 1～2 张全按顺序，空堆无查看按钮 |
| 启明星 10006 | 开局有 1 次自由抓取。取消不扣，成功借用后扣除，下一关重新获得 |
| 缺齿梳 10007 | 手动发牌留 1 空列可发，2 空列拒绝。再次满足条件仍可用 |
| 染线梭 10008 | 从牌列实际拖入一串牌，只有第一张合格牌染色。再存一张普通牌，本关不再触发。[控制台直接加入牌包](Console.md)不会触发 |
| 蜡布手套 10009 | 先试含两张毒牌的合法牌串，应整串退回且手套仍可用。再拖带毒的 7 或第三章 Boss 的毒空白牌入包，保留毒，手套灰显。再次存入毒牌会被拒绝，过关收牌后回亮 |
| 过桥扣 10010 | 用 `-BridgeClaspDemo` 从黑桃 10 拖起五张明牌放到黑桃 J 上，不消耗自由抓取。再接梅花 5 后有两处异花接缝，需要激活自由抓取才能从 10 整拖 |
| 回线轮 10011、窥牌烛 10012 | 用 `-CheckSequenceRewards` 验证第 3 组发自由抓取、第 6 组正好通关时保留 3 点、每组发窥视。再用 `-SequenceRewardsDemo` 留场，依次将 A 放上相邻的同花 2 |
| 双生印 10013（罕见）、衔尾环 10014（稀有） | 用 `-CheckRankRelics -Capture` 自测，`-RankRelicsDemo` 留场。第一列黑桃 7 可叠第二列红心 7 或第八列黑桃 7，两张不能一起拖。第三列红心 K、Q 接第四列红心 A 后，从 A 整拖到第五列红心 2。第六列黑桃 K 接第七列方块 A 后不能一起拖 |
| [长庚星 10015](CardGame.md#长庚星与自由放下) | 地图商店购买后，每个打牌关开局给 1 次自由放下，打牌中首次通过控制台添加立即补发。用 `-CheckFreePlace -Capture` 自测，`-FreePlaceDemo` 留场。先翻出第 5 列的「获得放下」叠至 2 次，再试正常牌串和断开的牌串，按[验收步骤](../.github/skills/console-test/SKILL.md#长庚星与自由放下验收牌面)核对两种 Buff 分别扣次 |
| [地图商店遗物](../.github/skills/console-test/SKILL.md#地图商店遗物) | 用 `-CheckRelicShop -Capture` 验证购买、续玩和跨店去重，`-RelicShopDemo` 留场。检查未买遗物也不会重复上架，候选耗尽后不补货 |
| [四叶牌托 10016](ShopRefresh.md#通关小商店) | 用 `-Command 'add relic 10016','coin 300','skip' -LeaveForReview` 打开四张牌的通关小商店。第三、四张按相同规则独立随机，可以同类。续玩保留原牌和价格，买一张或跳过即结束。问号独立小商店仍为三张 |
| 商店或关卡效果 | 在目标节点比较持有前后，验证实际价格、金币、刷新或奖励次数。跳关只用于定位，需实走目标结算 |

## 5. 留场与验收

做完会消耗道具或次数的测试、编译和导出，再开一局。下面会自动截图，给用户留下初始 2 层窥视和可查看的发牌堆。

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10004','add relic 10005' -LeaveForReview
```

1. 确认脚本报告留场，读取同一目录下的 `review.json` 和 `game.png`，核对界面、图标、可用次数和目标操作。开局型遗物还要在前一轮测试中验证真实进关，不能只测中途授予。商店类应准备目标节点或明确从当前选关页如何进入。
2. 给出当前停留位置、遗物 ID、一步可试的动作和预期，附证据与未测项。交接后让用户操作，停止播放即可结束。仅整局存档隔离，玩家设置仍按正常流程读写。无法留场时说明原因与已验证部分，不宣称已就绪。
3. 正式玩法有变化时，自测后按[玩法同步](../.agents/skills/spidercard-gameplay-sync/SKILL.md)更新并核对网站「已接入」。只有用户要求更新原稿状态时，才将已正式接入且验证通过的想法设为 `completed: true`。仅原型、待调方案或测试失败不标完成。独立开发任务交付时可按授权转 `review`，用户确认后再改 `done`。单件完成不代表整组完成。收到反馈后回原条目更新，重测改动，再留新局。

交接示例可写成「Unity 停在打牌关，猫眼石 10004 还剩 2 层。点窥视，再点有暗牌的一列，应该只扣 1 层。鼠标移到金色眼睛上可看牌，移开收回。测试局独立，验收后停止播放即可」。
