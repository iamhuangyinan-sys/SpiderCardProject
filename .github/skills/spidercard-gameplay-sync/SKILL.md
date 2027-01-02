---
name: spidercard-gameplay-sync
description: SpiderCard 正式玩法新增、调整、修复或下线后，同步 SC 看板「玩法设计 → 已接入」，核对游戏规则、导出配置和原站条目。仅讨论、改草稿或临时预览不发布。
---

# 同步正式玩法

游戏改动完成并自测后，在同一轮交付前同步[已接入](http://127.0.0.1:4178/?project=SC#ideas)。先读[游戏指令](../../../AGENTS.md)和[网站指令](F:/Workspace/SpiderCardBoard/AGENTS.md)。仅要求核对时只读并报告差异。

## 对照实际效果

1. 按「分类 + 游戏 ID」列出新增、变化、移除的条目。用枚举名、效果名和关联 ID 搜游戏调用点与网站引用。不同分类会复用 ID，网页想法编号、同名原稿和完成状态都不能证明已接入。
2. 对照游戏实际判定、结算代码、导出表和测试结果，核实触发时机、目标、次数与重置、失败是否扣除、数值和获取途径。代码和文案冲突时查清差异，按本次授权修正，未确认的效果不要写成事实。已实现但只能通过控制台获得时写清限制。
3. 检查联动。例如改开局遗物要同时检查对应 Buff、中途获得和读档。调优惠券要分别看商店单牌、加牌关牌包，以及随机事件中的商店和加牌说明。

## 更新原站

网站根目录为 `F:\Workspace\SpiderCardBoard`。先查看当前文件及其差异，保留无关修改。

| 变化 | 同步位置 |
| --- | --- |
| 名称、游戏描述、预设、权重、图标 | 核对游戏 `Config/Excel` 与 `Assets/Resources/Config`。遵循游戏打表规则，不手改生成文件。网站按请求读取导出表，已正确读取的值无需另抄一份 |
| 点数与花色、纸牌技能、纸牌属性 | 查 `CardRuleManager`、`CardsManager` 和对应配置，更新 `gameplay.js` 的 `cards`、特殊值、触发说明和预设匹配 |
| 遗物、Buff | 查 `RelicManager`、`BuffManager`、实际使用点与获取入口，更新 `gameplay.js` 的 `bonuses`、使用限制、关联来源和标签 |
| 精英、BOSS、随机事件 | 查 `LevelEventRegistry`、`RandomEventLevelRules`、地图生成和实际结算，更新 `encounters.js` 的注册编号、数量、规则和奖励。区分节点出现概率与未知节点内的抽取概率 |
| 新分类、切片、图标路径 | 查 `public/catalog.js` 分类、印章与地图格位，核对 `gameplay.js` 的图标路径限制、`server.js` 路由及 `test/gameplay.test.js` 覆盖 |

新增要确认代码已注册、网站映射可见。移除要清理旧映射、预设关联和其他条目中的旧说法。只改配置也要搜索手写详情里的旧值。保留[想法与笔记](http://127.0.0.1:4178/?project=SC#ideas/drafts)及其稀有度。只有另有要求才按[项目管理](../project-management/SKILL.md)更新原稿或任务，勿直接改看板存储。

## 检查与交付

按网站指令让原站生效。仅导出表变化时重新读取即可。改了 Node 模块要在原端口重启对应服务。不要另起预览站。从游戏根目录运行，示例参数换成受影响条目，删除的条目前加 `!`。

```powershell
node --test F:/Workspace/SpiderCardBoard/test/gameplay.test.js
node .github/skills/spidercard-gameplay-sync/scripts/check-gameplay.cjs '遗物/10002' '随机事件/10002'
```

检查导出表覆盖测试没有跳过。[只读检查脚本](scripts/check-gameplay.cjs)核对原站身份、当前游戏生成的目录与在线接口、指定条目存在或移除，并打印详情。它无法判断手写说明是否符合 C#，需对照上面的实际结算结果逐条检查。涉及展示变化时再按网站要求核对实际页面。交付时列明同步了哪些规则、原站验证结果及未解决差异。
