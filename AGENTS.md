# SpiderCard 项目指令

## 玩法随机必须接入整局种子

- 新增、调整或修复任何会影响玩家选择或游戏结果的随机时，先用[整局种子技能](.agents/skills/spidercard-seed/SKILL.md)，按[玩法随机与整局种子](docs/RunSeed.md)接入并验收。随机目标、概率触发、额外奖励、单张事件牌、重抽和保底都适用。只改权重、候选池或配表随机槽也要检查。
- 使用按用途隔离的种子随机源，保持候选顺序和逻辑货位稳定。纯音效、装饰及动画可以独立随机，不得消耗玩法随机数。交付前验证同种子复现、无关操作隔离和适用的续玩路径，说明结果及未验证项。

## 正式玩法改动必须同步网站

- 新增、调整、修复或下线正式玩法后，交付前必须用 [玩法同步技能](.agents/skills/spidercard-gameplay-sync/SKILL.md) 更新 SC 的[玩法设计 → 已接入](http://127.0.0.1:4178/?project=SC#ideas)。包括点数与花色、纸牌技能、纸牌属性、遗物、Buff、精英、BOSS、随机事件，以及影响它们的商店、加牌、难度和奖励规则。只改代码常量、获取途径或触发条件也要检查。
- 以实际生效的游戏逻辑和最新导出配置为准，逐项核对关联玩法。自动读取的字段验证即可，手写规则、编号映射和图标引用有变化必须同次更新。按[网站项目指令](F:/Workspace/SpiderCardBoard/AGENTS.md)在原站验证，说明同步条目和结果。未能同步时明确告知阻塞与差异。
- 讨论、草稿和临时预览不进入「已接入」。同步正式玩法不自动修改「想法与笔记」、稀有度标注或任务状态。

## 新增资源必须走合批流程

- 新增、替换、移动或接入资源时，先用 [render-batching 技能](.agents/skills/render-batching/SKILL.md)，按 [渲染资源合批指南](docs/Batching.md) 判断用途。纯音频、数据等不参与渲染的资源在分类后结束检查。修改 UI、预制体、材质、Shader、特效或运行时绘制方式影响批次时也适用。
- 渲染资源在本次改动中完成合批接入和验证。复用适用的静态图集、动态牌面图集、共享材质或 GPU Instancing。需要独立绘制时说明原因和开销，不能因追求合批破坏采样、遮罩或透明排序。
- 交付时说明资源归属、实际画面和批次检查结果。无法验证的项目说明阻塞原因和待测项。预制体与特效仍须遵守下方 Unity CLI 规则。

## AI 美术出图

- 生成、修改或验收游戏图片时，按 [SpiderCard 美术出图](.agents/skills/spidercard-art/SKILL.md) 查看同类定稿，分别遵循遗物、Buff、纸牌、UI 规范。整体偏写实的着色版画。简化造型时保留材质、光影和排线，接入后按实际显示尺寸检查。

## 遗物设计与验收

- 设计、修改、预览或接入遗物时，先用 [遗物技能](.agents/skills/spidercard-relic/SKILL.md)，按[遗物设计与验收](docs/Relics.md)衔接网页想法、Unity 实机预览和正式接入。只要方案或预览时停在相应阶段。正式接入后先完成自测，再默认留一局可操作的隔离牌局给用户验收。

## 控制台自测

- 需要通过游戏控制台复现或验证玩法时，用 [控制台自测](.agents/skills/console-test/SKILL.md) 的隔离测试局，检查命令输出与游戏状态。改命令本身仍按 [控制台命令](.agents/skills/console-command/SKILL.md) 处理。

## 制作 UI

- 新建或扩展面板、模组、列表项和控件时，按 [UI 制作技能](.agents/skills/ui-creation/SKILL.md) 复用项目模板，通过 Unity CLI 保存预制体，刷新 UIBinder 并生成绑定代码。检查多语言、交互、布局和合批效果。

## 修改预制体必须使用 Unity CLI

- 新建或修改任何 `.prefab` 资产，以及修改场景中的预制体实例覆盖，都必须通过 Unity CLI 让 Unity 编辑器写入。适用范围包括层级、组件、参数和资源绑定。YAML 仅用于只读定位和差异检查。
- 修改前用 `unity status --project-path` 检查目标项目。可连接时走 `unity command`，确认项目未在编辑器中打开时可走 `unity run`，用 Unity Editor API 保存并核对结果。具体步骤见 [Unity CLI 修改预制体](docs/Framework.md#使用-unity-cli-修改预制体)。

## 制作特效必须使用 Unity CLI

- 新建或修改粒子、VFX 及其他 Unity 特效资产时，通过 Unity CLI 让 Unity 编辑器创建、配置、绑定和保存，包含发射器、外观、参数及预制体引用。沿用上面的连接检查和执行方式，保存后用 Unity 核对特效播放及显示结果。YAML 仅用于只读定位和差异检查。

## 修改存档前必须清理旧档

- 开发阶段只支持当前存档格式。修改存档结构、字段含义或文件名时，**先删除受影响的本地开发存档，再改代码，最后用新存档验证**。
- 整局存档是 `Application.persistentDataPath/Saves/run_data.json`。修改 `RunSaveData` 或其序列化字段时，先确认这个文件的实际路径及清理结果。隔离环境中新建测试存档不能代替清理本机旧档。
- 读写代码只处理当前格式。禁止加入旧档兼容读取、版本迁移或运行时自动删档。若删除操作需要授权，应在修改存档代码前申请。

详细规则见 [框架指南](docs/Framework.md#5-本地存档frameworksave) 和 [整局流程](docs/CardRun.md#存档与牌桌的边界)。

## 配表从 Excel 导出

- `Config/Excel/` 下的 `.xlsx` 是配表源文件。先改 Excel，再用 Unity 菜单 `Tools/Export All Configs` 或批处理入口 `-executeMethod ConfigExporter.ExportAll` 生成运行时 JSON 和 C# 配置类。
- 打表和验证直接使用当前项目，禁止创建临时项目副本。Unity 正在播放时直接退出播放模式，无需另行确认。编辑器已打开时通过 Unity CLI 在原项目执行导出菜单，未打开时直接对原项目执行批处理入口。
- 用户自行改表或打表时，保留其打开的工作簿，不代为保存、关闭或导出。由助手打表时，执行后检查导出日志和文件差异。

## 具体文案必须接入多语言

- 新增或修改前先读[多语言文案与术语](docs/LanguageConfig.md)。先查重，中英文同步维护，短描述写清触发和效果。正文引用的玩法术语只给词本身加金色 `<color=#966309>…</color>`，不加粗。深色底板用 `LanguageHelper.GetOnDark` 或 `ForDarkBackground` 提亮。
- 涉及界面、提示等玩家可见的具体文案时，按 [language-config 技能](.agents/skills/language-config/SKILL.md) 处理。保留用户给出的中文原文，将中文和对应译文写入 `Config/Excel/LanguageConfig.xlsx`，在游戏中使用多语言 ID，并用项目配表工具导出和校验。
- 固定多语言文案通过 Unity CLI 在预制体文字节点挂载 `LocalizedText`。随状态变化或需要运行时参数的文案由代码调用 `LanguageHelper.Get(...)` 并更新文字，在数据、状态或语言变化时刷新。
- 导出后运行 `python tools/language_config.py check`，检查同步结果和 `text_warnings`。按术语回查同类文案，并在实际入口切换中英文复核字色、占位符和排版。

## 字体缺字与生成

- 玩家文案新增字符、界面出现方框或 TMP 报缺字时，使用 [font-generation 技能](.agents/skills/font-generation/SKILL.md) 核对实际字体和码位。正文缺字先补 `Assets/ArtRes/Font/2500.txt`，再从原 TTF 生成并验证原静态 SDF，保留既有引用。不要擅自改写文案来掩盖缺字。

## 通用悬停提示

- 涉及描述 Tip、悬停 Tip、HoverTip 的标题或正文时，使用 [hover-tip 技能](.agents/skills/hover-tip/SKILL.md)，先读 [通用悬停提示](docs/HoverTip.md)。通过通用 HoverTip 接入，禁止擅自在业务预制体中添加常驻文字或独立提示。
