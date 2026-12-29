# 绒面牌桌的图像生成记录

本样板使用内置图像生成工具。下方记录了原始样张与四花色图集的提示词。原始 PNG 放在 [牌桌美术目录](../../Assets/Resources/GamePlay/Card/Table)。桌面与人物图直接生成，牌背以项目现有美术为参考。图像承担纸上印刷与桌面底图，动态反射、纸边、阴影、点数、花色和状态提示由 Unity 处理。

## 01 · 牌背

输入 [项目原牌背](../../Assets/Resources/GamePlay/Card/Bg/cardBack.png)，输出 [Back.png](../../Assets/Resources/GamePlay/Card/Table/Back.png)。

```text
Use case: style-transfer. Asset type: one original print-ready playing card BACK artwork, the flat rectangular texture itself. Edit the supplied simple green back into a finely engraved premium edition. Keep the reference's unmistakable six-sided angular spiderweb mark at the exact center, in warm antique brass ink inside a dark clear hexagonal medallion about 47% of the card width, no spider. Change green to very deep inky petrol teal. Frame the emblem with meticulously engraved curved engine-turned guilloche rosettes, fine symmetrical silk web arcs, restrained Art Nouveau foliage in the corners, four small diamond studs. Two-way rotational symmetry, hierarchy, large quiet areas of deep petrol ink, champagne-gold and muted sage fine engraved lines. Precious, refined, studio-quality original illustrated banknote linework. The design needs a bold central icon visible at thumbnail size. EXACT top down, flat even ambient print, rectangular vertical aspect 14:19. The artwork fills the whole image edge to edge with a slim uniform warm ivory unprinted border just 3% of width at all four edges. Crisp square outer canvas corners. Zero surface reflection, no gradients of light, shadows, table, surrounding scenery, mockup, 3D, perspective, lettering, numbers, text or watermark.
```

## 02 · 桌面

输出 [Felt.png](../../Assets/Resources/GamePlay/Card/Table/Felt.png)。本版把暖光和木边保留在图中，渲染时读取低频亮度，让牌跟随光区。要做多时段换光时，再拆出无光照台呢、桌沿九宫格、阴影和窗光遮罩。

```text
Use case: photorealistic-natural. Asset type: background plate for a high-end digital solitaire game. A WIDE panoramic 16:9 perfectly straight-down close-up photograph of an EMPTY rectangular bespoke card table, the playfield filling the entire image. Large continuous fine deep forest bottle-green wool baize with realistic dense short brushed nap visible, rich natural texture. Elegant old-world craftsmanship. A very narrow recessed dark hand-stitched umber brown leather rail and a sliver of burnished figured dark walnut along the very perimeter on ALL FOUR sides, together no more than 3 percent of frame width, with a thin aged brass inlay catching light. Small tasteful gold-tooled Art Nouveau curving filigree ornament only at extreme corners. Keep the central 90% of frame completely plain unmarked felt. Quiet warm late afternoon sunlight from an unseen tall window upper left makes broad, extremely soft diagonal pools of honeyed green light on the baize, a little leafy soft shadow at one outer corner, velvety dark petrol green penumbra near right and lower edges. Keep rich dark green throughout. Expensive, moody, tactile, premium analog cinematic product photography with physically believable shadows, perfectly square to the camera, zero tilt or foreshortening, edge-to-edge, photoreal. No illustration, NO objects, cards, logos, web, letters, numerals, chips, props, lights, hands, inscriptions, UI, slots, patterns in the playing area, spotlights, hard window bars, scratches, black voids or room outside the frame.
```

## 03 · 人物和黑桃 A

输出 [Court.png](Court.png)。这是初版风格参考。当前预览使用第 05 节的四张独立图集。普通数字牌使用现有点阵。

```text
Use case: illustration-story. Square flat print sheet of FOUR separate original fine engraved emblems for the center illustrations on luxury playing cards. Precise 2x2 grid with no lines. Pure white background. Each emblem exactly centered in its own equal square quadrant leaving seamless white padding all around. Each emblem is tall and narrow, fills 62% width and 85% height of its quadrant. Top left: a majestic crowned bearded King in profile holding a sword, black and muted gold. Top right: elegant crowned Queen in profile holding a rose, oxblood red and gold. Bottom left: youthful male Jack with feathered cap and lance, petrol teal and gold. Each of these three is a richly detailed traditional European double-ended court card with its portrait rotated 180 degrees and elegantly joined at the waist to itself, rotational symmetry on each individual figure. Bottom right: ONE beautiful large charcoal black spade symbol with a finely filigreed golden geometric spiderweb inside it, small symmetric acanthus sprigs at its base. Intaglio linework with bold high contrast simple silhouettes. Fine, sophisticated, rich jewel colors and old gold. No text, numbers, letters, corner suits, surrounding frame, paper edges, lines between emblems, shadows or watermark. Isolated ink assets.
```

## 04 · 蜘蛛、复制、回收、超级回收

[Emblems.png](../../Assets/Resources/GamePlay/Card/Table/Emblems.png) 由 [Prints.cjs](Prints.cjs) 中的原创矢量路径绘制。按左上、右上、左下、右下的顺序排列蜘蛛、复制、回收、超级回收。图集为 2048 × 2048，角色外留白，牌值与能力另行绘制。

在项目根目录使用带有 `sharp` 的 Node.js 环境运行 `node docs/TableStudy/Prints.cjs Library --proof`。输出到 `Library/Emblems.png` 和较小的 `Library/Proof.png`。需要重新导入时，按项目要求通过 Unity CLI 调用编辑器 API 更新预览目录的图集并检查材质的 `_Emblems` 绑定。

## 05 · 两色油墨与四组人物

![四套花色总览](Courts.png)

在「四花色」中按点数检查剪影和方向，按花色检查纹样和道具。每组都以第 03 节的 Court.png 作为风格和排版参考，图集依次为左上 K、右上 Q、左下 J、右下 A。它们共用相同的角标绘制和桌面光照。

| 图集 | A | J | Q | K |
| --- | --- | --- | --- | --- |
| [黑桃](../../Assets/Resources/GamePlay/Card/Table/CourtSpades.png) | 蛛网 | 披甲长戟 | 银发与月杖 | 蛛纹披风与剑 |
| [红桃](../../Assets/Resources/GamePlay/Card/Table/CourtHearts.png) | 蔷薇 | 鲁特琴 | 编发与玫瑰 | 金杯 |
| [方块](../../Assets/Resources/GamePlay/Card/Table/CourtDiamonds.png) | 红宝石星芒 | 珠宝盒 | 折扇 | 宝石权杖 |
| [梅花](../../Assets/Resources/GamePlay/Card/Table/CourtClubs.png) | 橡叶与橡果 | 弓与箭袋 | 猎鹰 | 鹿角冠与猎号 |

[TablePainter.cs](../../Assets/Scripts/GamePlay/Card/View/Table/TablePainter.cs) 记录每张图的墨迹中心和等比缩放。原始红桃 K 朝左，预览在 [TableStudy.shader](../../Assets/Resources/GamePlay/Card/Table/TableStudy.shader) 的牌心采样阶段将它水平翻转。导出或移植时保留一次翻转即可。点数与花色角标始终独立采样。[对照四张 K](Kings.png)

### 共用提示词和各组追加内容

```text
Use case: illustration-story. Image 1 is the style AND placement reference for a square texture atlas in an original luxury playing card set. Produce a NEW companion atlas of exactly FOUR separate illustrations at the same scale, same precise 2x2 grid, same white seamless background (white all the way to edges), same antique copperplate banknote intaglio black crosshatching and antique gold ink. Keep each centered exactly in its own quadrant. NO letters, text, corner indices, frames, borders, shadows or dividing lines. Each person must be an entire double-ended French court portrait, head at top and the SAME head turned upside down at the bottom, joined in the middle with true 180-degree rotational symmetry within that quadrant. Like the reference, make the portrait silhouette narrow, approximately 54% of its cell's width and 91% of cell height. Change ALL artwork to make fresh unique faces, silhouettes, props, and costumes for this suit. The bottom right emblem is only one very recognizable large playing card suit shape, about 68% of cell width, ornate but flat facing the viewer.

SPADES. Single consistent color family: midnight ink BLACK, blue-black velvet, burnished antique GOLD, etched silver hair, ivory highlights. Enigmatic court of night, spiderweb thread embroidery. NO reds, NO green and NO roses. TOP LEFT: a powerful king with magnificent graying beard wearing tall golden crown of spade points, black ermine cloak with fine gold web embroidery, holding a straight knight's sword. TOP RIGHT: a striking silver-haired queen with hair flowing in long waves, facing LEFT, slender spired gold and black tiara, black velvet gown with gold web lace holding a striking gold crescent moon on a short black wand. BOTTOM LEFT: young armored knight jack, exposed clean-shaven face beneath a crested black helmet with sweeping blue-black feather, black and gold plate armor holding an upright HALBERD with gold blade. BOTTOM RIGHT: one single big unmistakable spade symbol like the reference with clear sharp point and flared base, black enamel with intricate elegant concentric GOLD SPIDERWEB inside, a tiny gold bead in its center. Retain the original iconic black spade and ornamental acanthus at the base. Ensure each crown, head and weapon is completely visible within its quadrant with a small white margin.

HEARTS. Rich garnet red, ivory, antique gold. Court of romance and music with embroidered gold rose vines. Top left a crowned mature dark curly haired king with a trimmed dark beard facing LEFT holding a golden chalice. Top right a queen in profile crowned in roses with an elegant braid holding a red rose to her lips. Bottom left a young romantic minstrel in red puffed sleeves and a large red beret holding a small lute. Bottom right a single symmetrical large crimson red classic HEART with golden rose blossoms and fine embossed golden briars elegantly filling the heart interior, thin gold outline, acanthus flourish at bottom.

DIAMONDS. Vermilion, copper red enamel, warm ivory and gold, sun court, diamond-cut geometric embroidery. Top left an aged wise king with forked long silver beard, high closed crown with sun rays, holding a tall golden scepter topped with a large faceted red diamond. Top right a regal dark-skinned queen with a tall angular gold crown, braided hair, ivory ruff and an open golden folding fan in front of her shoulder facing LEFT. Bottom left young merchant page in fitted cap, short sharp beard, ivory and vermilion striped doublet holding a small open gold jewel box. Bottom right ONE large solid RED DIAMOND pip with straight external edges and four sharp points in the silhouette of a playing card diamond, a gold compass star and tiny ruby facets inside and gold scrolls at base.

CLUBS. Deep forest green, nearly black, verdigris and antique gold. Woodland court with gold oak leaves and acorn embroidery. Top left a broad old hunter king with a huge russet beard, a crown of golden antlers and a deep green ermine cloak holding a golden hunting horn. Top right an auburn queen in a leafy tiara, dark emerald dress holding a small falcon perched on her gloved hand. Bottom left a clean shaven young ranger in a green hood and buckskin holding a tall curved wooden bow, facing LEFT. Bottom right a very clear large almost BLACK CLUB ♣ playing card pip, THREE round lobes with a flared triangular STALK, elegant golden oak branches and small gold acorns inside it, gold outline, green highlights.
```

## 06 · 皮纹与印模

[工艺近景](FinishClean.png) 的皮纹由 Unity 程序烘焙。[Grain.png](../../Assets/Resources/GamePlay/Card/Table/Grain.png) 的 R 通道是细胞状皮纹高度，G、B 是两个方向的坡度，A 是缓慢变化的明暗斑驳。纹理按线性数据导入，使用 Repeat 和三线性过滤。印模图集 [Stamps.png](../../Assets/Resources/GamePlay/Card/Table/Stamps.png) 用独立的透明度遮罩保存 12 个图形。材质根据轮廓生成压印、柔光和接触影。

用带有 `sharp` 的 Node.js 运行 `node docs/TableStudy/Stamps.cjs Library` 在项目的 Library 中绘制临时印模。按项目要求用 `unity status --project-path` 确认当前项目，在已连接的编辑器通过 `unity command script eval` 运行 [BakeFinish.cs](BakeFinish.cs) 更新两张纹理。请保留资产标识，并核对 TableStudy.mat 的 `_Grain` 和 `_Stamps` 绑定。示例保留原图集和原有玩法数据。

## 07 · 顶部实物

[Objects.png](../../Assets/Resources/GamePlay/Card/Table/Objects.png) 为三列两行的透明图集。生成时采用俯视视角和左上方暖光，分别刻画红宝石火焰、阶梯、黑桃金币、折叠地图、扑克牌组和圆形菜单扣。每件物品在格内留出透明边距，数量和进度由游戏单独排版。桌布上的花色、遗物和细线使用 [LeatherRail](../../Assets/Resources/GamePlay/Card/Table/LeatherRail.shader) 采样绒面纹理，保留烫印的磨损感。

## 08 · 胡桃木托盘

用内置 imagegen 生成[透明托盘原图](../../Assets/ArtRes/Img/GameBg/WalnutTray.png)。Unity 将原图导入为单张精灵，四边各保留 154 像素，按每单位 226 像素做九宫格缩放。接触阴影由 Unity 单独生成[阴影图](../../Assets/ArtRes/Img/GameBg/TrayShadow.png)，以便按托盘的外轮廓调整。徽章、牌、文字和价签各自排版。

```text
Use case: photorealistic game asset, one single cut-out prop for a high end solitaire game. True overhead product photograph of one empty, wide rectangular antique card dealer's presentation tray, isolated on fully TRANSPARENT background, a long horizontal 2.1:1 tray. Entire outer silhouette visible with minimal even transparent margin. Strict orthographic plan view exactly 90 degrees DOWN, edges perfectly parallel to image borders, symmetrical, no perspective. Made by a 19th century Parisian master cabinetmaker. A slim, shallow, polished dark honey-brown French walnut frame with rich naturally figured wood grain, smooth softly rounded bevels, precisely mitred softened corners. Delicate worn satin brass corner protectors with small real screw heads, very small subtle chased leaf details near corners only. A single hairline inlay of pale antique brass along the inner wood. Inside is ONE completely uninterrupted flat panel of tightly brushed deep dark oxblood / burgundy wine velour with a restrained very fine pile, lightly mottled textile sheen, gently recessed with subtle inner shadow along rim. This velvet field should be at least 90 percent of the tray width, 83 percent of its height. Soft raking warm daylight from upper left picking up the upper edges of the wood, slight patina, honest tactile wear, understated, truly photographic and in focus including corners. No contents, no cards, no dividers, no coins, no lettering, no handles, no logos, no motif anywhere on the velvet, no decorations at edge centers, no table, no backdrop, no large drop shadow outside the tray. Designed for nine-slicing in a game. Landscape image, as high resolution as possible.
```

## 09 · 自由抓取

用内置 imagegen 生成[无框版画图标](../../Assets/Resources/GamePlay/Buff/freeDrag.png)。保留原精灵引用，Unity 以 512 像素导入并开启三线性采样。次数、投影、激活勾记和柔光由 `BuffItem` 单独显示。

```text
Use case: game-asset, ONE original frameless inventory icon for the skill "lift a card" in a refined historical solitaire game on a dark green felt table. A premium small still life of two actual old printed playing cards and a sculpted gilt upward arrow. Square transparent PNG. Realistic straight overhead macro view, no perspective. EXACTLY ONE compact isolated group filling 90% of square, with narrow transparent padding all around. Distinctive silhouette formed purely by the two cards and the arrow. NO circle, NO medal, NO outer border, NO tile, NO surrounding frame, NO backing shape, no signs, no shadows outside, no hands.

On the left a classic antique playing card tilted about 18 degrees counterclockwise with a cream paper edge and a rich deep emerald green engraved card back, restrained light-gold banknote guilloche scrollwork. In front of it overlapping and almost upright, a second warm ivory old poker card tilted about 5 degrees clockwise, worn soft corners, subtly mottled aged laid paper grain, detailed light ochre and sepia copperplate engraving of fine traditional flourishes IN THE FOUR CORNERS only, fine inset double rule. Keep this front card very bright light ivory. No numbers anywhere, no letters, no suits.
The unmistakable focal motif is a SINGLE HUGE rich DARK CRIMSON raised and gilded UPWARD POINTING ARROW on the front card, projecting out past its top edge into the transparent space above by approximately 16% of total height. Bold and unmistakable shape of an UP ARROW: a very wide solid triangular arrowhead on top, a thick straight vertical shaft ending flat near the bottom of the front card. The upward arrow is perfectly vertical. Arrowhead width about 55% of entire icon width, THICK SHAFT. Deep oxblood lacquer with visible traditional black woodcut hatch marks along one side, brighter ruby-red highlights on the other side, a substantial worn antique gold beveled border all around catching warm light, like an exquisite 19th-century inlaid brass gaming piece. Broad red field, no outlines inside it, no ornate decoration on the arrow. It is a simple bold shape. The arrow casts a subtle real shadow on the ivory paper. Very high readability and contrast when viewed at just 48px. Balanced beautiful physical craft of a deluxe Victorian casino set, old European playing card woodblock printing on real paper. Tactile and realistic, not a modern vector icon. Only a little fine detail, concentrated on paper edges, and very clear large shapes. Absolutely no numerals, NO text, NO pip, NO detached marks, NO gemstones, NO particles, no lighting effects, no external background, no table, no unrelated objects. True transparent alpha around the whole object.
```

## 10 · 应用图标

用内置 imagegen 生成透明底 [appIcon.png](../../Assets/ArtRes/appIcon.png)。三张参考图依次为[蜘蛛类别牌](../../Assets/Resources/GamePlay/CardBuild/Illustrated/cardBuildSpider.png)、[自由抓取](../../Assets/Resources/GamePlay/Buff/freeDrag.png)和[牌背](../../Assets/Resources/GamePlay/Card/Table/Back.png)。

```text
为《蜘蛛牌》重绘一个正方形透明底的桌面应用图标。把图一的黑金蜘蛛牌放到图二两张错开的纸牌构图中，去掉箭头，后牌沿用图三的墨绿金线牌背。真实古董纸牌，暖象牙白纸纹、旧金细边，铜版雕刻的墨线与细排线。前牌占绝大部分画面，微向右倾，放大图一的蜘蛛至几乎横跨整张牌，八条粗壮清楚分开的黑金节足、鲜红菱形腹宝石、淡金细网，左上和右下仅各印一枚朱红方片。柔和侧光，牌间有接触阴影。两张牌完整入画，紧凑饱满，缩至 32px 仍能看清蜘蛛。无文字、无数字、无桌面、无底板、无外框、无其他物件。
```

## 下一批的制作与筛选

1. 每轮固定光源、相机、裁切和配色，只改一个变量。先横向比较黑桃 A、红桃 10、人物牌、特殊牌与牌背各一张，再批量扩展。
2. 对多花色、变换、复制或中毒牌，生成不含文字和角标的中央插画。复用规则数据和图标行。精确蛛网如需完全一致，另以现有标志的矢量母版压印。
3. 导入使用 sRGB、Clamp、保留原始宽高比，启用 mipmap 与三线性采样。法线和粗糙度等后续数据贴图关闭 sRGB。样板源图暂用未压缩导入，正式包需对目标平台实测压缩格式与显存。
4. 在游戏最小显示尺寸、长列压缩、详情放大三个场景验图。淘汰会闪烁的高频细线、错误牌值、残余字母、裁边和不能跟随牌移动的硬编码高光。
