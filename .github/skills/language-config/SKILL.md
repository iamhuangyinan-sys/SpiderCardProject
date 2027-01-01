---
name: language-config
description: 查询和修改 SpiderCard 的 LanguageConfig.xlsx。用于按 ID 或关键词查询、新增、删除和修改中英文文案。
---

# LanguageConfig

从项目根目录运行 `python tools/language_config.py --help`。工具只需 Python 3 标准库。

补填或重译英文时，条目已有中文就直接按中文原文翻译。保留中文的措辞、标点和换行，更新补丁只填写 `English` 字段。用户明确要求修改中文时，再更新 `Chinese` 字段。

遗物、Buff、纸牌技能等游戏内描述用短句，保留触发条件和直接效果。删去重复说明和可以从规则中读出的补充语，必要的次数、上限和例外要写清楚。中英文短描述的句中和句末都不加句号，按语义使用逗号、换行或改写成一句。保留小数点等有实际含义的点号。

## 游戏内接入

- 固定使用同一个多语言 ID、无需运行时参数的文案，通过 [Unity CLI](../../../docs/Framework.md#使用-unity-cli-修改预制体) 在预制体的文字节点挂载 `LocalizedText`，配置该 ID。
- 随状态切换内容、依赖运行时参数或需要格式化的文案，由界面代码调用 `LanguageHelper.Get(...)` 后直接赋值给文字控件，在数据、状态或语言变化时刷新。这类文字节点不挂 `LocalizedText`。

新增字符后，按 [font-generation](../font-generation/SKILL.md) 检查导出文案、字表和 TMP 字体覆盖。出现缺字警告时保留原始码位并查明原因。

## 配表工具

1. 用 `show --id <Id>` 查单条，或用 `show --contains <关键词>` 在 ID 和中英文中查找上下文。无参数的 `show` 输出全表 JSON。
2. 将变更写成 UTF-8 JSON 数组。每项含 `Id` 和 `op`。`update` 只改补丁提供的字段。`add` 追加新 ID，需同时提供 `Chinese` 和 `English`。`delete` 只提供现有 `Id`，会删除整行。参考附近文案统一术语，保留格式占位符、富文本标签和有意义的换行。
3. 用 `edit <patch.json>` 预览，核对 ID、语言和前后文本，确认英文文案符合句号约定，再用 `edit <patch.json> --write` 写回。补丁文件可放在临时目录。
4. 用 `check` 校验表结构和 ID，并检查 Unity 运行时 JSON 是否与 Excel 一致。需要同步时可在 Unity 选择 **Tools > Export All Configs**，随后再次检查。该菜单会导出所有配表，执行前检查是否有其他未完成的配表改动。若本次只修改 Excel，报告运行时 JSON 的同步状态。

```json
[
  {"op": "update", "Id": "tip_discard_empty", "English": "The discard pile is empty"},
  {"op": "add", "Id": "ui_example_title", "Chinese": "示例", "English": "Example"},
  {"op": "delete", "Id": "ui_obsolete_title"}
]
```
