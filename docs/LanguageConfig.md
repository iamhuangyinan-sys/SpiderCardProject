# 多语言文案与术语

新增或改动玩家能看到的文字，先在 [LanguageConfig.xlsx](../Config/Excel/LanguageConfig.xlsx) 按 ID 和关键词查重。表里维护中文和英文，游戏按 ID 读取。用户给定的原文、次数、换行和占位符要保留。

## 怎么写

- 同一含义复用现有 ID。名称、描述和操作反馈按用途分开，沿用同类前缀，如 `buff_name_10001`、`buff_desc_10001`、`tip_peek_select`。新增 ID 同时填写 `Chinese` 和 `English`。
- 描述尽量一句说清触发条件和直接效果。关联提示只补充新信息。保留会影响玩家决策的次数、限制与例外。中英文短描述不用句号。
- 译文沿用表中已有名称。用完整句子承载可变内容，参数用 `{0}`、`{1}` 等。译文可以调换参数顺序，保持编号、次数和格式一致，避免拼接半句。

## 术语用金色，保持常规字重

正文引用 Buff、技能、特殊牌、点数与花色类型、牌面属性或遗物时，中英文分别用 `<color=#966309>术语</color>` 包住对应词。沿用原文大小写和词形。次数、连接词和周围的动作保留正文色。

| 场景 | 中文示例 | 英文示例 |
| --- | --- | --- |
| 引用 Buff | `获得 1 次<color=#966309>自由抓取</color>` | `Gain 1 use of <color=#966309>Free Grab</color>` |
| 引用技能 | `会<color=#966309>强制发牌</color>的随机牌` | `random card with <color=#966309>Forced Deal</color>` |
| 同句有两个术语 | `<color=#966309>不可删除</color>的<color=#966309>空白牌</color>` | `<color=#966309>blank card</color> that <color=#966309>cannot be removed</color>` |

名称、标题、按钮和选项沿用控件样式。普通动作、牌桌区域和一般数字不标色。例如「种子已复制」里的「复制」是操作反馈。金币不足等警示、激活状态和发牌顺序说明保留专用样式。术语不用红色或 `<b>`。

## 接入与验收

1. 按[多语言技能](../.github/skills/language-config/SKILL.md)预览补丁，核对后写回 Excel。在当前 Unity 工程执行 `Tools/Export All Configs`，检查导出日志和差异。不要手改生成文件。
2. 固定文字通过 [Unity CLI](Framework.md#使用-unity-cli-修改预制体) 在预制体文字节点配置 `LocalizedText`。动态文案用 [LanguageHelper](../Assets/Scripts/Language/LanguageHelper.cs) 读取，在数据、状态和语言变化时刷新。悬停走[通用悬停提示](HoverTip.md)。
3. 浅色纸面用 `LanguageHelper.Get`。深色底板用 `GetOnDark`，已有译文或格式化结果用 `ForDarkBackground`，把术语提亮为 `#F7BD58`。短时提示走 `TipHelper.Show`，由 `TipPanel` 自动提亮。共用同一条表内文案。
4. 执行 `python tools/language_config.py check`，确认 `runtime_in_sync` 为真，复核 `text_warnings`。工具提示空译文、占位符差异、颜色标记和疑似漏标的已知名称。它不判断译文含义或术语边界，也不自动修改文案。
5. 按关键词回查同类条目和所有显示入口。切换中英文，检查实际字色、字重、换行、截断、标签外露与占位符替换。新增字符或出现方框时按[字体技能](../.github/skills/font-generation/SKILL.md)检查。正式玩法变动另按[项目指令](../AGENTS.md)核对网站。
