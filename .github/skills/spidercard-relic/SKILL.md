---
name: spidercard-relic
description: SpiderCard 遗物设计与开发。用于从网页想法新建或修改遗物、做 Unity 预览、接入规则和图标、控制台实测并留场验收。仅讨论方案或仅预览时停在相应阶段。
---

# SpiderCard 遗物

先看[遗物设计与验收](../../../docs/Relics.md)的流程表。根据用户这次要的结果进入对应步骤，已有设计、预览和测试结果可以沿用。对话里最新修改优先，别让旧摘要盖掉改过的次数、表现和交互。

1. **设计和改稿**。按[项目管理](../project-management/SKILL.md)查 SC 的「玩法设计 → 想法与笔记 → 遗物」，对照「已接入」，确认想法编号、现有规则和用户的稀有度。新想法写一句玩家描述，在详情写触发、目标、次数范围、失败、重置和可操作的例子。只讨论时不写看板。要求修改时更新原条目，保留用户笔记和未改字段。
2. **Unity 预览**。有新交互或布局时，用真实 Game 视图和可复现牌桌试做，给出操作及实拍。按反馈修改原方案，重看同一场景。只要求预览时不要写进正式获取逻辑。已明确要求接入时，验证后继续，不额外等一次确认。
3. **正式接入**。按[关内](../spidercard-in-level/SKILL.md)或[关外](../spidercard-out-of-level/SKILL.md)定位生效点。核对 Excel、枚举、导出结果、持有及存档、图标、短描述和真实触发。根据改动使用[多语言](../language-config/SKILL.md)、[字体](../font-generation/SKILL.md)、[合批](../render-batching/SKILL.md)、[美术](../spidercard-art/SKILL.md)、[UI 制作](../ui-creation/SKILL.md)和[悬停提示](../hover-tip/SKILL.md)。
4. **测试与交接**。按[控制台自测](../console-test/SKILL.md)跑正反例，实测一次玩家操作和次数边界。正式玩法变化后，按[玩法同步](../spidercard-gameplay-sync/SKILL.md)更新「已接入」中的遗物、关联 Buff 和其他受影响条目。默认最后用 `-LeaveForReview` 留一局能上手的隔离验收局，用户指定自动退出时从其要求。核对当前画面和剩余次数，说明试法、预期和未测项。只跑回归时默认退出。网页想法完成、任务待验收和用户验收通过分开记录。
