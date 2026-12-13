---
name: hover-tip
description: 处理 SpiderCard 的描述 Tip、悬停 Tip、HoverTip、悬停标题或正文，以及关卡、纸牌、遗物等控件的悬停说明。使用通用 HoverTip 组件和接口。
---

# 通用悬停提示

1. 先读 [通用悬停提示文档](../../../docs/HoverTip.md)，再检查目标控件现有的悬停入口。
2. 复用已有入口传递文案。固定文案使用 `LocalizedHoverTip`，动态文案使用现有宿主接口或 `HoverTipHelper.Show/Hide`。悬停标题写入 `title`，正文写入 `content`，文案走项目多语言配表。
3. 悬停描述需求禁止擅自在业务预制体里添加常驻文字、标题节点、独立提示面板或重复的悬停逻辑。只有需求明确涉及固定提示挂接或通用提示样式时，才通过 [Unity CLI](../../../docs/Framework.md#使用-unity-cli-修改预制体) 修改对应的组件绑定或共享预制体。关卡按钮保持纯图标，名称在通用悬停提示中显示。
