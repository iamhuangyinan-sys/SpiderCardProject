---
name: font-generation
description: SpiderCard 的 TextMesh Pro 字库检查与静态字体生成。出现方框、缺字警告，或新增中文、英文、标点及特殊空格后，核对 2500.txt 与方正黑体 SDF，必要时原地重建并验证图集和引用。
---

# SpiderCard 字库维护

先识别出问题的 TMP 字体与码位。项目正文用 `Assets/ArtRes/Font/FangZhengHeiTiJianTi-1 SDF.asset`，源字表为同目录的 `2500.txt`，源字体为 `FangZhengHeiTiJianTi-1.ttf`。其他字体先按警告中的实际资产追查。字体图集由 TMP 管理，按[合批指南](../../../docs/Batching.md)检查材质和分页，不加进 Sprite Atlas。

## 检查

- 在当前工程根目录执行下方 PowerShell 命令。等待 Unity 编译完毕，脚本在 Edit Mode 运行。新文案先按[多语言流程](../language-config/SKILL.md)导出。脚本检查运行时的中英文文案和真实字符表，不依赖回退字体。
- 记录 Console 这次报告的 Unicode 和控件名。动态拼接、玩家输入、调试文字等可能不在配表中，仍要用实际字符串核查。方框可能来自缺字、控件绑错字体、材质或图集异常，只有确认字库缺字才补字。

```powershell
$project = (Get-Location).Path
$script = '.github/skills/font-generation/scripts/SpiderFont.cs'
unity status --project-path $project
unity command --project-path $project --result-only script run --file $script --entry SpiderFont.Check
```

## 补字与生成

1. 对照 `Check` 结果和实际警告。保留原文与现有字表，按 Unicode 去重，将确实缺少的字符追加到 UTF-8 的 `Assets/ArtRes/Font/2500.txt`，保留换行格式。不要改 `CharNum.txt`。不可见字符要写入实际码位，例如全角空格 U+3000。不要把转义文本写进字表，也别用 Trim 或 IsWhiteSpace 批量丢掉排版空格。用户指定可以替换的字符按其要求处理。
2. 运行 `Probe` 在内存生成一张临时图集，检查源字体、单页容量、字符表、字距和图集拷贝。只想试验某个字符时，可在改字表前附加参数，例如 `--args '["\u3000\u7AA5"]'`。此参数只供试生成。
3. 仅在缺字确认、字表已补全且试生成通过后执行 `Rebuild`。先检查字体没有其他未保存改动。脚本沿用现有静态单页资产设置和原始 TTF，在原资产与原图集上更新，检查重导入后的字符及引用。没有新增字符时跳过保存。不要手改字体 YAML、换 GUID 或新建同名字体。

```powershell
unity command --project-path $project --result-only script run --file $script --entry SpiderFont.Probe
# 仅在需要写回时运行下一行
unity command --project-path $project --result-only script run --file $script --entry SpiderFont.Rebuild
unity command --project-path $project --result-only script run --file $script --entry SpiderFont.Check
git diff --stat -- Assets/ArtRes/Font
```

源 TTF 无字形、单页装不下或生成设置变化时，停止写回并报告码位及原因。可在 Unity 的 Font Asset Creator 中对原资产核对 Characters from File、源 TTF、字表和图集设置。勿静默降采样、启用动态字体或扩充回退页。全角空格可以没有轮廓，验收其字形索引与正的水平字距。

## 验收

核对新增码位出现在字表与静态 SDF 中，原字符无丢失。确认材质仍指向原图集，没有意外的材质实例或分页。在 Game 视图复现原控件，检查中英文、间距、截断、方框和本次新增的警告，比较同画面的批次。交付时说明检查结果、实际生成范围、尚未验证的部分。
