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
- [编辑器脚本](scripts/SpiderConsoleTest.cs)通过 Unity CLI 临时编译，走 `ConsoleCommandManager.Instance.Execute`。返回 true 只说明命中命令。核对金币、遗物持有与落盘、打牌时的窥视次数和发牌堆顺序、跳关后所在层与资源。重复、缺参和无效 ID 还应保持状态不变。增加新命令时补对应业务断言。
- 结果在本次 `Temp/ConsoleTest-<GUID>/result.json`。加 `-Capture` 会另存 `game.png`。查看实图和错误日志，交付前将需要保留的截图复制到稳定位置。控制台调用只覆盖命令入口，面板点击、悬停、排版等另做真实交互实测。

## 蜡布手套验收牌面

```powershell
& './.github/skills/console-test/scripts/Invoke-ConsoleTest.ps1' -Command 'add relic 10009' -WaxedGlovesDemo -LeaveForReview
```

仅在隔离局首关开局事件和发牌结束后，`-WaxedGlovesDemo` 将前三列末牌设为带毒黑桃 7、红桃 8、第三章 Boss 毒空白牌（710002），不改整局牌组。先将 7 拖入空牌包，手套变灰。再放回红桃 8 上，尝试把 7 或空白牌放入另一个空牌包，都应被拒绝。换包不耗次数，收牌后手套回亮。另开一局先试毒空白。若同时添加染线梭，带毒黑桃 7 会消耗两件，毒空白只消耗手套。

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
