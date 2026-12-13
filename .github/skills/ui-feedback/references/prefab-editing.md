# UIFeedback 预制体修改规范

通过 Unity CLI 创建、编辑和保存预制体。客户端连接、批处理和核对结果的步骤见 [Unity CLI 修改预制体](../../../../docs/Framework.md#使用-unity-cli-修改预制体)。

## 修改前定位

- 阅读目标预制体及当前 diff，确认输入节点、视觉节点、效果 Target、UIBinder、嵌套实例和外层布局。fileID 从当前文件读取，不复用记忆中的编号。
- 查明共享源和使用方：需要全部实例改变时修改源；单个实例的差异保留在实例覆盖，不顺手清除其它覆盖。

## 层级与渲染

- 根节点通常负责布局和点击区域，内部视觉节点负责动画。布局定位或业务动画已经写入的属性，不再直接交给反馈效果。
- 缩放和呼吸分别使用嵌套节点。增加容器时保留 anchors、pivot、尺寸、位置与原有显示结果；零尺寸地图容器、列表左上角布局不能一律改成居中满铺。
- 阴影应排在牌面/背景之前绘制。父物体自身有可见 Image 时，普通子 Image 不能绘制到父 Image 后面；需要将可见背景移入视觉层，让 Shadow 与 Background 成为按顺序排列的兄弟节点。
- 装饰 Image 关闭 Raycast Target。LayoutGroup 下的装饰使用合适的 Ignore Layout 或独立视觉容器，避免阴影参与列表排版。
- 可见背景迁入子节点时保留 Sprite、颜色、Image 类型等设置；若根节点改为透明命中区域，检查 Button.targetGraphic 是否仍指向正确的可见图。
- 阴影参考对象选实际图案范围；例如商店牌面不包含下方价格。检查 Mask、CanvasGroup、排序和缩放是否影响阴影可见性。

## 组件、绑定和资源引用

- 替换 Button 为其子类时尽量保留组件 fileID。继承兼容不等于删除旧组件后留下的序列化引用会自动修复。
- 移动或删除组件后检查 UIBinder、业务字段和 `.gen.cs`。优先使用项目生成流程；工具不可用而必须手动同步时，遵循现有生成格式并说明，避免修改无关生成器。
- 脚本和 Sprite GUID 从实际 `.meta` 获取，保留已有资源 GUID。装饰 Sprite 按需求留空时，效果需已有空图隐藏逻辑。

## 音效绑定

1. 找到实际接收输入或触发事件的对象，并确认噪声对应悬停、按下、展开、选中、勾选或其它业务事件。已有音效槽时直接配置它。
2. 普通按钮在 `UIFeedbackButton` 的「可选效果」中勾选「音效」，然后在 `UISoundEffect` 设置 `Hover Clip` 和 `Press Clip`。关闭某一项时，可取消对应的 `Play Hover` 或 `Play Press` 来保留已有音频引用。
3. 下拉框和 Toggle 在各自组件上配置 `Press Clip` 与 `Soft Press Clip`。前者分别对应选中选项和勾选，后者分别对应展开菜单和取消勾选。下拉选项模板保留 `UIFeedbackDropDownOption`。
4. 面板打开、获得牌飞行等专用事件使用宿主的序列化 `AudioClip` 槽，在现有事件里通过 `UISoundEffect.PlaySound(clip)` 播放。场景控件在对应场景实例上绑定。空槽静音，新增槽位保持空白直到明确指定音频，播放代码只使用绑定的 `AudioClip`。
5. 根据目标范围，通过 Unity CLI 修改共享源预制体或单个实例覆盖。让 Unity 加载实际的 `AudioClip` 并写入对应槽位。音频删除后清空失效引用，替换音频时保留其它状态、视觉反馈和业务绑定。
6. 检查目标动作只触发一次，空槽或关闭的项目静音，并核对哪些实例继承或覆盖该音频。各类槽位和创建菜单见 [UI 交互效果](../../../../docs/UIFeedback.md#交互音效)。

## 通过 Unity CLI 修改与保存

通过 `unity command` 或 `unity run` 调用 Unity 编辑器完成资产写入。YAML 用于只读定位和核对，资产标识由 Unity 管理。

- 核对组件归属与引用时，应能识别带负号的已有 fileID。
- 普通组件归属和 GameObject 的组件列表一致；Transform 父子关系两端一致。stripped 对象可能出现 `m_GameObject: {fileID: 0}`，不要套用普通组件的规则误修。
- 嵌套预制体的父节点可能记录在 `PrefabInstance.m_Modification.m_TransformParent`，实例组件通过源预制体与 stripped 对象关联。
- 通过 Unity CLI 修改实例覆盖后，核对源对象 fileID、对应 GUID 和 propertyPath。字段改名时也检查原覆盖是否有效。
- 删除节点/组件时同步清理父子列表、组件列表、Target、UIBinder 和相关实例覆盖。不要用整文件还原来撤销局部变更。
- 校验内部引用能解析或合法为零；外部引用核对 GUID 和源对象。发现原有无关缺陷时区分报告，避免扩大修改范围。

## 修改后检查

- 无重复 fileID、悬空引用或失效绑定；所有需要的效果、Controller 和 Target 配对正确。
- 每个目标属性的写入者清晰；阴影在背景后方，装饰不拦截指针或占据布局。
- 检查普通、悬停、按住、禁用及复用的预期外观；静态检查只确认结构，动画观感交由 Unity 预览或用户运行确认。
- 纯预制体参数改动无需强行编译；同时修改脚本/API 时做相应编译检查。
