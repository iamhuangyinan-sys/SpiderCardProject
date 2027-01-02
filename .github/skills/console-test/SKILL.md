---
name: console-test
description: 在 SpiderCard 当前 Unity 项目用游戏控制台命令自测、复现错误、验证遗物、Buff、金币或跳关。支持隔离开局、逐条断言、截图和留场验收。
---

# 用游戏控制台自测 SpiderCard

根据[命令表](../../../docs/Console.md)和[实际注册入口](../../../Assets/Scripts/Console/ConsoleCommandRegistry.cs)选择命令。开发、改名或删除命令另看 [console-command](../console-command/SKILL.md)。

## 直接运行

在项目根目录用 PowerShell 7 调用[脚本](scripts/Invoke-ConsoleTest.ps1)。使用已打开本项目的 Unity 编辑器，初始状态为已保存的单一 `Main` 场景且未播放。先检查 Unity CLI 连接和编译结果。若已在用户对局中，保留当前会话。执行过程中避免操作牌桌或重编译。

```powershell
$test = './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1'
& $test -Command 'add relic 10005' -Capture
& $test -Command 'add relic 10004','add relic 10005','add relic 10005','add relic','add relic 99999' -Expect '已添加','已添加','执行失败：已持有','执行失败：用法','执行失败：遗物 ID 无效' -Capture
& $test -Command 'coin 30','coin 0' -Expect '已增加金币','执行失败：金币'
& $test -Command 'skip','goto 2-4'
```

- 每次运行新建一局，同一组命令按顺序执行。默认开局用牌组配置 101、难度 001、地图种子 8291 和固定的 92 张测试牌，初始持有蜘蛛券。选中首个已解锁打牌关，等牌桌可操作再发命令。跳关后停在选关页，后续命令需适用于该页面。
- `-Expect` 逐条匹配输出前缀，省略时默认为「已」。未注册命令、状态异常、结果不符和超时均报错。默认超时 90 秒，可以通过 `-TimeoutSeconds` 调整。
- [编辑器脚本](scripts/SpiderConsoleTest.cs)通过 Unity CLI 临时编译，走 `ConsoleCommandManager.Instance.Execute`。返回 true 只说明命中命令。核对金币、遗物持有与落盘、打牌时的自由抓取、自由放下与窥视次数、发牌堆顺序、跳关后所在层与资源。重复、缺参和无效 ID 还应保持状态不变。增加新命令时补对应业务断言。
- 结果在本次 `Temp/ConsoleTest-<GUID>/result.json`。加 `-Capture` 会另存 `game.png`。查看实图和错误日志，交付前将需要保留的截图复制到稳定位置。控制台调用只覆盖命令入口，面板点击、悬停、排版等另做真实交互实测。

## 整局种子

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -CheckRunSeed -TimeoutSeconds 140
```

此项用初始牌组 102，通过输入框和「查看牌组」检查留空、输入、切换牌组及恢复种子，再点击「继续」核对整副牌。进入教学关和重新加载场景时均关闭跳过洗牌，比较每列的牌面、朝向及发牌堆顺序。另用编辑器测试核对商店加位、遗物上架、加牌开包、精英洗入、沉底和洗回。

## 额外牌包

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -CheckPocket -Capture
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -PocketDemo -LeaveForReview
```

`-CheckPocket` 通过虚拟鼠标模拟拖放，先用 3 张容量验证超量整串退回、存入黑桃 7、6、5 和抽走中间的 6，接着用 4 张容量检查满包排版，再用 5 张容量验证整串入包、竖直上浮、无效落点回弹、包内换位、抽出补位和重新入包。检查 `result.json` 中的悬停位移、Draw Calls 和 SetPass，配合 `pocket-*.png` 核对牌头、计数和运动过程。

牌桌重建后和单张入包后，脚本从纹理数组读取每张暗牌上沿的底色，检查局部发青。设备不支持回读时，加 `-Capture` 对照 `pocket-3-empty.png` 与 `pocket-5-single.png` 的各列暗牌。

`-PocketDemo` 只在本次隔离局把容量设为 5，并预先放入黑桃 9、8、7、6、5。悬停黑桃 7 应只向上浮。先拖到第五列梅花 9 上试回弹，再拖到第二列红心 8 上，确认只拿出 7、其余牌补位且计数变成 `4/5`。把 7 拖回牌包后应追加到末尾。要重试整串存入，可将黑桃 9 到 5 逐张接到第一列黑桃 10 下，再从 9 拖起五张牌一起入包。自动检查和留场分两次运行，不与跳关命令一起使用。

## 蜡布手套验收牌面

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10009' -WaxedGlovesDemo -LeaveForReview
```

仅在隔离局首关开局事件和发牌结束后，`-WaxedGlovesDemo` 将前三列末牌设为带毒黑桃 7、红心 8、第三章 Boss 毒空白牌（710002），不改整局牌组。将 7 拖入牌包，手套变灰。再从包内把 7 放到红心 8 上，即使牌包还有余位，再次存入 7 或毒空白牌都应被拒绝。包内换位不耗次数，收牌后手套回亮。另开一局先试毒空白。若同时添加染线梭，带毒黑桃 7 会消耗两件，毒空白只消耗手套。

## 过桥扣验收牌面

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10010','add relic 10006' -BridgeClaspDemo -LeaveForReview
```

从第一列的黑桃 10 拖起五张明牌，放到第二列的黑桃 J 上。接着把第三列的梅花 5 放到红心 6 上，再从黑桃 10 抓取时有两处异花接缝，应被拦住。激活自由抓取后可将六张牌移到第四列的方块 J 上，成功后扣 1 层。只跨一处时即使已激活也不扣层。

## 回线轮与窥牌烛验收牌面

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10011','add relic 10012' -CheckSequenceRewards
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10011','add relic 10012' -SequenceRewardsDemo -LeaveForReview
```

第一条命令自动完成 6 组接龙，逐次核对角标底图、进度、两种奖励和通关存档。第六组正好通关，经过小商店和加牌关保留 3 点，下一打牌关开局发放自由抓取并归零。加上 `-Capture` 可在测试目录查看回线轮悬停截图 `reel-hover.png`。

第二条命令在隔离牌桌把目标改成 4 组，前八列按黑桃、红心、梅花、方块各放一组 K 到 2 和一张 A。依次把右侧 A 拖到左侧同花 2 上。前三组各给 1 次窥视，回线轮角标依次变 1、2、0，第三组同时给 1 次自由抓取。第四组过关后角标 1 保留，已获得的 Buff 清空。

## 双生印与衔尾环验收牌面

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10013','add relic 10014' -CheckRankRelics -Capture
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10013','add relic 10014' -RankRelicsDemo -LeaveForReview
```

自测先检查未持有时的落牌限制，再实际移牌。加 `-Capture` 时用同一牌面记录授予前后的 Draw Calls 和 SetPass，保存 `before.png`、`after.png`、两件遗物的悬停与详情截图，以及移牌后的 `game.png`。

留场从第一列把黑桃 7 拖到第二列的红心 7 上，再单独移到第八列的黑桃 7 上。两种叠法都不能一起拖，末牌仍可单独移回黑桃 8。第三列从红心 K 抓起 K、Q，放到第四列红心 A 上，再从 A 整拖三张到第五列红心 2 上。第六列黑桃 K 可放到第七列方块 A 上，异花不能一起拖。

## 长庚星与自由放下验收牌面

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10004','add relic 10006','add relic 10015' -CheckFreePlace -Capture
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10004','add relic 10006','add relic 10015' -FreePlaceDemo -LeaveForReview
```

第一条命令检查激活、取消、翻牌叠加、抓取与放下独立扣次、窥视选列，再重开牌桌核对开局发放和激活状态。使用 `-Capture` 时可查看以下文件。

- `before.png` 为初始牌桌，`before-star.png` 和 `after.png` 对照添加长庚星前后，`flips.png` 和 `spent.png` 记录翻牌后及用完抓取和放下后的画面。`result.json` 记录对应的 Draw Calls、SetPass 和翻牌期间峰值。
- `10006-hover.png`、`10006-detail.png` 和对应的 `10015` 截图对照红色启明星与蓝色长庚星。`free-place.png` 记录自由放下激活后的提示，`add-place.png`、`add-peek.png` 记录两张牌的放大详情与关联提示，`game.png` 是重开后的牌桌。

自测会用掉次数，留场请单独运行第二条命令。初始有 1 次自由抓取、2 次窥视、1 次自由放下。按以下顺序操作。

1. 从第一列黑桃 9 抓起 9、8、7，尝试放到第二列红心 3 上，应被拒绝。激活自由放下，再点图标取消，次数不变。重新激活。
2. 将第五列红心 7 放到第六列红心 8 上，翻出「获得放下」。再将第七列黑桃 7 放到第八列黑桃 8 上，翻出「获得窥视」。两次都是正常落牌，自由放下增至 2 次并保持激活，窥视增至 3 次。
3. 把第一列黑桃 9、8、7 整串放到第二列红心 3 上，只扣 1 次自由放下。
4. 第三列的黑桃 9、红心 5、黑桃 7 仍不能一起抓起。再激活自由抓取，将这三张一起拖到第四列红心 4 上。自由抓取和自由放下各扣 1 次，用尽后图标消失，窥视仍有 3 次。

## 地图商店遗物

```powershell
$test = './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1'
& $test -Command 'goto 2-1' -CheckRelicShop -Capture -TimeoutSeconds 180
& $test -Command 'add relic 10004','goto 2-1' -CheckRelicShop -Capture -TimeoutSeconds 180
& $test -Command 'coin 1000','goto 2-1' -RelicShopDemo -LeaveForReview
```

- `-CheckRelicShop` 以零金币进入地图商店。先看中间一件遗物的悬停和右键详情，验证金币不足时购买失败。脚本加 1000 金币，点击购买，检查扣款、持有、售出及重复购买拦截。随后重载卡牌场景，核对价格、空位、持有和余额。首店有三件时再买第二件，留下一件不买。
- 通过「继续」离开，确认存档清空货架而保留上架历史，再在 3-1 和 2-1 之间跳关，最多访问五家。已买和没买的遗物都不能再次上架。第二条命令先取得猫眼石，验证持有排除和余量不足。若当前有 12 件可出售遗物，第一条命令依次上架 3、3、3、3、0 件，第二条依次上架 3、3、3、2、0 件。
- `-Capture` 会保存各次进店的 `shop-1.png` 等截图，首店另有 `shop-hover.png`、`shop-detail.png`、`shop-ready.png`（补金币后）、`shop-fly.png`、`shop-sold.png` 和 `shop-resumed.png`。静态画面和购买动画峰值的 Draw Calls 与 SetPass 记录在 `result.json`。
- 首店检查成交即存档，飞行期间顶栏只占位，落位后图标、角标和点击区域一起出现。第二家店有余量和足够金币时，同帧连购两件检查各自的显隐。
- 最后一条命令仅打开商店，不自动购买。截图 `game.png` 对应留场。可右键查看遗物，左键买下，核对图标飞向顶栏、价签消失、原位留空，其他商品不应移动或补货。

## 牌堆飞行和洗回

```powershell
$test = './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1'
& $test -CheckPileFlights -Capture -TimeoutSeconds 180
& $test -PileFlightDemo -LeaveForReview
```

这两种模式可以省略 `-Command`。第一条检查空堆入牌、销毁牌、无动画加牌和飞行中重建。再用普通发牌、沉底发牌和接龙流程检查 1、3、13 张弃牌洗回，以及通关时发牌堆有余牌的整堆收回。脚本逐帧核对牌堆数据、数字、查看按钮、飞牌数量与尺寸和输入锁。仅自测采样时固定每帧游戏时间为 20 毫秒，结束时恢复。

加 `-Capture` 后，`pile-ready.png` 是留场牌面，`pile-both-<张数>.png` 对照发牌堆和弃牌堆各有 0、1、13、26、63 张时的牌桌。脚本核对上叠方向、牌包上下间距、底部纸边和眼睛按钮的点击范围。`pile-to-draw.png`、`pile-to-discard.png` 是飞向空堆的画面，`pile-third.png` 记录第三张接龙牌落地，`pile-shuffle-1.png`、`pile-shuffle-3.png`、`pile-shuffle-13.png` 和 `pile-collect.png` 分别记录普通洗回和过关收牌。

第二条只摆好牌桌。点击左上发牌堆的牌背，最后一张黑桃 A 会补全第一列。观察弃牌堆数字随落地增加到 13，随后分五批洗回。等发牌堆显示 13 后，把第四列的红心 A 拖到第三列红心 2 上。通关时只飞回一张牌背，落地时发牌堆从 13 变为 26，随后逐张收回余牌。

## 留给用户验收

默认跑完退出。用户需要上手，或按[遗物流程](../../../docs/Relics.md)完成正式接入时，先跑完会消耗次数、改变牌桌或需要重新编译的测试。最后用 `-LeaveForReview` 新开干净的隔离局。示例让猫眼石和窄缝镜同时在场。

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10004','add relic 10005' -LeaveForReview
```

- 留场自动截图。仅当断言通过、仍是脚本自己启动的播放会话、场景可用、隔离档存在且本机整局存档未变时才保留播放。失败走原清理流程。查看同一测试目录的 `result.json`、`game.png` 和成功交接才写出的 `review.json`。后者记录页面及交接前的本机档指纹，`absent` 表示原本无档。
- 对照截图和当前状态确认是目标界面，遗物、层数、触发条件就绪。需要手动选关或进一步操作才能看到的效果，要说明具体步骤。不要把脚本通过写成用户验收通过。交接后不再发命令、切场或自动退出。用户停止 Unity 播放即结束，退出时清除测试会话标记。
- 留场只校验到交接时。若需确认验收结束后的存档，等该局退出，再按 `Get-RunFingerprint` 的规则比较本机档和 `review.json` 的 `originalRunFingerprint`。不要覆盖本机档。

## 隔离与收尾

脚本只在本次自建的播放会话内将 `SaveManager` 的 `RunData` 注册到独立的绝对临时路径。普通模式退出后核对本机 `run_data.json` 存在性和哈希。玩家设置仍由游戏按正常启动流程读写，不在隔离范围。若项目改变存档拼接方式，先复核 [SaveManager](../../../Assets/Scripts/Framework/Save/SaveManager.cs)，禁止回退到本机档跑命令。涉及存档格式变更时另按[项目指令](../../../AGENTS.md)处理。

脚本遇错进入清理流程。若编辑器意外断开，重新查询 `unity status --project-path` 与播放状态，核对本次会话和临时存档后再处理。只重试状态读取，避免把已经执行过的命令重复发送。
