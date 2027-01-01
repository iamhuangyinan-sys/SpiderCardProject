---
name: ui-creation
description: 在 SpiderCard 中新建或扩展 Unity UI 面板、模组、列表项和交互控件，按项目模板制作预制体、生成 UIBinder 绑定并接入业务。仅调整已有交互效果时用 ui-feedback。
---

# SpiderCard UI 制作

先读 [项目指令](../../../AGENTS.md) 和 [框架技能](../framework/SKILL.md) 中适用的 [UI 架构](../../../docs/Framework.md#ui-架构frameworkui)。从调用处找出实际加载的预制体、生成文件和同类界面，核对当前差异。仅请求方案时保持只读。

## 确认宿主和改动范围

- 给已有界面加控件，沿用原宿主、布局和输入层。先区分共享模板、嵌套实例和场景覆盖，单处需求只改对应实例，保留无关覆盖。
- 新面板通常继承 `NormalPanel`，栈式弹窗用 `PopupPanel`。面板资产放在 `Assets/Resources/Prefab/UI/` 下，按相对路径在 [UIConfig.RegisterAll](../../../Assets/Scripts/Framework/UI/UIConfig.cs) 注册，省略前缀和扩展名。通过 `UIManager` 打开。需要挡住场景操作时实现 `ISceneInputBlockPanel`，按 [面板切换](../../../docs/UIPanelTransitions.md) 处理返回和输入锁。
- 可复用组合用 `BaseModule`，滚动项用 `BaseListItem` 配合 `ScrollList`。需生成绑定时，先准备与文件同名、可编译的 `public partial class` 并实现基类回调。等 Unity 编译成功再挂脚本，生成后再引用新增的 `comps` 字段。
- 新增或调整渲染资源、预制体或绘制方式时，先按 [render-batching](../render-batching/SKILL.md) 确认同屏资源、图集、材质和对照样本。

## 用 Unity CLI 制作

在项目根目录按 [Unity CLI 修改预制体](../../../docs/Framework.md#使用-unity-cli-修改预制体) 检查连接。

```powershell
$projectPath = (Get-Location).Path
unity status --project-path $projectPath
unity command --project-path $projectPath --query prefab
```

- 已连接时用 `unity command` 在目标编辑器执行 Editor API。多步操作可用 `script run --file` 和 `--entry` 指定实际的编辑脚本与静态入口。仅在确认该项目未打开时用 `unity run $projectPath -- -executeMethod` 加实际入口。预制体和场景实例覆盖由 Unity 写入，YAML 只读定位和核对。
- 修改已有资产用 `PrefabUtility.LoadPrefabContents`，在 `finally` 中 `UnloadPrefabContents`。新建 UI 根节点使用 `RectTransform`，保存后清理临时对象。通过组件或 `SerializedObject` 赋值，按下节刷新绑定后调用 `SaveAsPrefabAsset` 并检查成功状态。嵌套实例差异记录为覆盖，保存其所属资产或场景。
- 按 [ui-feedback](../ui-feedback/SKILL.md) 和 [预制体约定](../ui-feedback/references/prefab-editing.md) 复用 [UI 模板](../../../Assets/ArtRes/Prefab/UI)。下拉与勾选参考 [创建菜单](../../../Assets/Scripts/Editor/UIFeedback/UIFeedbackButtonMenu.cs) 复制 `DropDown.prefab`、`Toggle.prefab`，保留选项模板、音效和反馈组件。通用关闭键用嵌套的 `PanelClose.prefab`，命名为 `btn_Close`。已有按钮子类可直接按 `Button` 绑定。
- 核对父布局、锚点、缩放、遮罩和命中范围。点击区与动效视觉层分开，装饰关闭射线，避免透明区域吞掉牌桌输入。固定控件在预制体配置，运行时只负责数据和实际需要的动态项。

## 生成并核对绑定

1. 在业务宿主根节点挂对应脚本和 [UIBinder](../../../Assets/Scripts/Framework/UI/UIBinder.cs)。按 [前缀表](../../../docs/Framework.md#uibinder-控件绑定) 命名需要访问的节点，组件须挂在同一节点。例如 `drp_Relic` 配 `TMP_Dropdown`，导出为 `comps.drpRelic`。模组根节点名为 `mod_名称` 且带 `BaseModule` 子类时，父级扫描在这里停止，模组独立绑定。
2. 增删、移动、改名或更换组件后，对受影响的宿主调用 `binder.Refresh()`。它会重建 `uiComps`。逐项检查原有绑定是否保留、新字段是否出现、字段名是否唯一、引用和组件类型是否正确。缺少匹配组件的节点会被跳过。保存并重新加载核对。
3. 字段变化后用 [UIBinderEditor](../../../Assets/Scripts/Editor/UIBinderEditor.cs) 的 Export Code 生成同目录 `类名.gen.cs`。当前 `ExportCode` 会弹成功对话框。无人值守 CLI 可在前述校验后，用 `Editor.CreateEditor(binder)` 获取自定义编辑器，反射调用其非公开实例方法 `GenerateCompsCode(宿主类型名, binder.uiComps)`，按宿主的 `MonoScript` 路径写回生成结果，销毁临时 Editor，再导入生成文件。先核对当前签名，不手写字段或修改生成器来适配单个控件。
4. 确认 Unity 编译通过。业务代码通过 `comps` 访问控件，调用 Manager 执行业务。面板首次显示在 `OnOpen` 注册监听并刷新，缓存再显示由 `OnShow` 刷新。隐藏和销毁分别处理 `OnHide`、`OnClose`，直接关闭不会先调用 `OnHide`。模组在 `OnBind/OnUnBind` 配对，列表项在 `OnActivate/OnRecycle` 配对。
5. 下拉选项保留独立的数据 ID 映射。初始化、语言切换和重建选项时用 `SetValueWithoutNotify` 回填，按需刷新显示，避免回填触发业务。只在用户操作时提交，处理空列表与选中项失效。

## 文案与交付

- [多语言](../language-config/SKILL.md) 文案从 Excel 导出。固定文字在预制体绑定 `LocalizedText`，动态文字用 `LanguageHelper.Get(...)`，按数据与语言刷新。新字符按 [字体生成](../font-generation/SKILL.md) 核对实际 TMP 字体，正文缺字先补 `2500.txt` 再原地生成并复查。
- 悬停说明走 [hover-tip](../hover-tip/SKILL.md)，短时操作结果走 `TipHelper`。对象池换绑前清理旧提示、监听和反馈。
- 用 Unity 读回预制体和覆盖，比较 `uiComps`、生成字段和运行时引用。可运行 [ConfiguredArtTests.PrefabsHaveNoMissingBindings](../../../Assets/Scripts/Editor/ConfiguredArtTests.cs) 查失效引用，另查漏绑。检查编译日志和改动范围。
- 在实际入口验证首次打开、操作、关闭重开、禁用态及中英文排版。按改动检查下拉展开裁切、列表回收、重复触发、点击穿透和返回后的输入恢复。按 [合批指南](../../../docs/Batching.md) 对比实际画面和批次，报告验证结果及受阻项。
