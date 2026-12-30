# SpiderCard 项目指令

## 新增资源必须走合批流程

- 新增、替换、移动或接入资源时，先用 [render-batching 技能](.agents/skills/render-batching/SKILL.md)，按 [渲染资源合批指南](docs/Batching.md) 判断用途。纯音频、数据等不参与渲染的资源在分类后结束检查。修改 UI、预制体、材质、Shader、特效或运行时绘制方式影响批次时也适用。
- 渲染资源在本次改动中完成合批接入和验证。复用适用的静态图集、动态牌面图集、共享材质或 GPU Instancing。需要独立绘制时说明原因和开销，不能因追求合批破坏采样、遮罩或透明排序。
- 交付时说明资源归属、实际画面和批次检查结果。无法验证的项目说明阻塞原因和待测项。预制体与特效仍须遵守下方 Unity CLI 规则。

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

- 涉及界面、提示等玩家可见的具体文案时，按 [language-config 技能](.agents/skills/language-config/SKILL.md) 处理。保留用户给出的中文原文，将中文和对应译文写入 `Config/Excel/LanguageConfig.xlsx`，在游戏中使用多语言 ID，并用项目配表工具导出和校验。
- 固定多语言文案通过 Unity CLI 在预制体文字节点挂载 `LocalizedText`。随状态变化或需要运行时参数的文案由代码调用 `LanguageHelper.Get(...)` 并更新文字，在数据、状态或语言变化时刷新。

## 通用悬停提示

- 涉及描述 Tip、悬停 Tip、HoverTip 的标题或正文时，使用 [hover-tip 技能](.agents/skills/hover-tip/SKILL.md)，先读 [通用悬停提示](docs/HoverTip.md)。通过通用 HoverTip 接入，禁止擅自在业务预制体中添加常驻文字或独立提示。
