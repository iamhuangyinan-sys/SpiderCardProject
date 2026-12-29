---
name: render-batching
description: SpiderCard 资源合批流程。新增、替换、移动或接入资源时使用，覆盖 UI 图标、纸牌、材质、Shader、特效、Sprite Atlas、GPU Instancing 和 DrawCall 优化验收。
---

# 渲染资源合批

先读 [项目合批技能](../../../.github/skills/render-batching/SKILL.md) 和 [渲染资源合批指南](../../../docs/Batching.md)。逐项确认新资源用途和同屏渲染路径，完成适用的合批接入与实测。纯非渲染资源分类后结束。需要独立绘制的资源说明原因与开销，未验证的项目明确标出。
