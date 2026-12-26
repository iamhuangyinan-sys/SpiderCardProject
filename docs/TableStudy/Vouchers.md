# 方形遗物图标

三枚券以同一套金边、象牙色底和两侧票口形成轮廓。顶栏和初始牌组共用 64 × 64 的图标，详情使用 354 × 354 的图像。图案和边框颜色同时区分类别，名称和效果取自已有的遗物配置和语言表。

| 遗物 | 图案 | Unity 精灵 |
| --- | --- | --- |
| 蜘蛛券 | 绿边黑蜘蛛 | [spider.png](../../Assets/Resources/GamePlay/Relic/spider.png) |
| 多重点数券 | 红边黑 6、红 7 | [multipleRank.png](../../Assets/Resources/GamePlay/Relic/multipleRank.png) |
| 多重花色券 | 蓝边四种花色 | [multipleSuit.png](../../Assets/Resources/GamePlay/Relic/multipleSuit.png) |

用内置 imagegen 生成一张 2172 × 724 的透明横排图，在 Unity 中按 724 × 724 等分切片并清除外围浅色残影。多重点数券单独编辑为「67」后按同尺寸导入。三张图沿用原精灵的 GUID，使用三线性过滤和 mipmap。

## 生成提示词

```text
Use case: game-asset, photorealistic original physical collectible inventory icons for an opulent antique solitaire table game. Produce a wide landscape transparent PNG sprite sheet. IMPORTANT: THREE distinct perfectly SQUARE TICKETS arranged side by side in one single horizontal row, all 3 exactly the same size and shape, isolated with generous transparent gaps, no background. Perfectly frontal straight-on orthographic camera, each upright, horizontal and vertical edges, no rotation, no perspective. Aim 3:1 aspect ratio, center the row in the canvas. All three complete and uncropped, no border around the sprite sheet.

These are three little ornate pressed SQUARE casino voucher tokens from a 19th-century gentleman's club. Each is a real physical thick ticket artifact, satin aged gold and ivory with beautifully inlaid colored enamel. Recognizable compact SQUARE ticket silhouette, width EQUAL to height, delicately clipped corners, a small inward circular half-moon notch in the exact center of the left and right edges like a ticket. Heavy tactile dimensional gold rim hugging the edges and notches, warm soft highlights at upper left, darker patina on bottom edge, beveled antique gilt metal, modest fine guilloche etching in the broad colored enamel border, a small gold diamond stud in each corner. On the bright warm ivory parchment center of each (about 78% of width, generous negative space behind motifs) one unmistakable OVERSIZED bold iconic emblem with strong dark ink blacks and deep reds, mounted with subtle cast self-shadows, crisp realistic enamel and engraved gold. Each should read immediately at 55x55 pixels. Finely detailed material at macro scale but powerful clear central graphic. Like a prestige tabletop board game heirloom. No glows. NO text, banners, ribbons, currency values, words, extra symbols or letters. Apart from the specified rank numbers below, no digits.

LEFT SQUARE artifact: deep emerald bottle GREEN inlay. A bold, large, elegant BLACK ONYX SPIDER emblem fills the ivory face, a small gold diamond on the abdomen, exactly eight jointed legs, the only spider.
CENTER SQUARE artifact: rich oxblood RED garnet inlay. Two huge, extremely readable, heavy serif antique playing card rank numerals "5" and "7", slightly staggered diagonally (black 5 upper left, red 7 lower right) each subtly edged in antique gold on the same light ivory field, very legible. Exactly two numerals, no other markings on ivory.
RIGHT SQUARE artifact: deep midnight sapphire BLUE inlay. Four bold standard playing card suit symbols in a balanced TWO BY TWO grid. Top row black spade, red heart. Bottom row black club, red diamond. Each pip is large and clearly defined solid enamel, fine gold rim.
Precisely THREE compact square objects, not elongated rectangular tickets, not circles, no other items, transparent background.
```

## 多重点数券定稿

```text
Edit this single transparent inventory icon precisely. Make ONE change only: replace the raised black numeral 5 with a legible raised black numeral 6 in the identical upper left position, keeping the identical old-style heavy serif numeral style, same cap height, same thin gold bevel and black enamel material. Final icon reads 67, a BLACK SIX high on the left and a RED SEVEN low on the right, diagonally staggered with a little space between, no overlap. A 6 has a single oval counter at the bottom and curved open hook above. Keep the red 7 EXACTLY as it is. Preserve the entire existing square ticket artifact exactly, down to the two side cutouts, ivory paper texture, garnet red frame, bright worn gold edges, four diamond studs, lighting, scale, centered placement and proportions. Straight front-on, all corners fully visible. No new marks, no extra characters. Exactly the same margins of transparency outside, truly transparent background with no halo. Square canvas.
```
