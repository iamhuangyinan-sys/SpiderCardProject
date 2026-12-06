# SpiderCard 项目指令

## 修改存档前必须清理旧档

- 开发阶段只支持当前存档格式。修改存档结构、字段含义或文件名时，**先删除受影响的本地开发存档，再改代码，最后用新存档验证**。
- 整局存档是 `Application.persistentDataPath/Saves/run_data.json`。修改 `RunSaveData` 或其序列化字段时，先确认这个文件的实际路径及清理结果。隔离环境中新建测试存档不能代替清理本机旧档。
- 读写代码只处理当前格式。禁止加入旧档兼容读取、版本迁移或运行时自动删档。若删除操作需要授权，应在修改存档代码前申请。

详细规则见 [框架指南](docs/Framework.md#5-本地存档frameworksave) 和 [整局流程](docs/CardRun.md#存档与牌桌的边界)。

## 配表从 Excel 导出

- `Config/Excel/` 下的 `.xlsx` 是配表源文件。先改 Excel，再用 Unity 菜单 `Tools/Export All Configs` 或批处理入口 `-executeMethod ConfigExporter.ExportAll` 生成运行时 JSON 和 C# 配置类。
- 执行后检查导出日志和文件差异。项目已在编辑器中打开时，可以在临时项目副本中导出，再同步本次修改的表对应的产物。

## 具体文案必须接入多语言

- 涉及界面、提示等玩家可见的具体文案时，按 [language-config 技能](.agents/skills/language-config/SKILL.md) 处理。保留用户给出的中文原文，将中文和对应译文写入 `Config/Excel/LanguageConfig.xlsx`，在游戏中使用多语言 ID，并用项目配表工具导出和校验。
- 固定多语言文案直接在预制体文字节点挂载 `LocalizedText`。随状态变化或需要运行时参数的文案由代码调用 `LanguageHelper.Get(...)` 并更新文字，在数据、状态或语言变化时刷新。

## 通用悬停提示

- 涉及描述 Tip、悬停 Tip、HoverTip 的标题或正文时，使用 [hover-tip 技能](.agents/skills/hover-tip/SKILL.md)，先读 [通用悬停提示](docs/HoverTip.md)。通过通用 HoverTip 接入，禁止擅自在业务预制体中添加常驻文字或独立提示。
