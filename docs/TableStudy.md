# 皮革与绒面牌桌

![十二列实际牌局](TableStudy/Gameplay.png)

[长列与技能牌](TableStudy/GameplayMarks.png) · [悬停](TableStudy/GameplayHover.png) · [抓起带毒的红桃 Q、J、10](TableStudy/GameplayDrag.png) · [黑桃 A 落入暂存槽](TableStudy/GameplayDrop.png) · [四花色插画](TableStudy/Courts.png) · [生成用提示词](TableStudy/Prompts.md)

## 实战牌桌

新版纸牌、左侧牌堆和暂存槽默认用于实际牌局。编辑器中的 **Tools → SpiderCard → 实战牌面试用** 可以切换牌桌材质作对照。切换保留布局、顶部信息和游戏数据。截图来自隔离进度，长列和交互图使用临时测试牌组。正常游戏仍按项目原有存档规则运行。

桌面四角只留深色皮边。顶部左侧的目标花色和进度排在一起，花色数量变化时进度跟着移动。中间依次是难度、关卡和金币，右侧是地图、牌组和菜单。六件实物保留接触阴影，目标花色和分隔线用绒面纹理控制箔色的深浅和缺口。浮尘主要在斜射光里可见，暗部保留干净的桌布纹理。

下一行左侧放遗物，右侧从右往左排 Buff。[自由抓取](TableStudy/Prompts.md#09--自由抓取)用两张错开的版画牌和红金箭头表示。右下角用深绿底、细金边的数字标注剩余次数，底标随位数向左加宽。点击激活后出现柔光和左上角勾记，再次点击取消。空白区域不拦截牌桌操作。

[布局参数](../Assets/Scripts/GamePlay/Card/View/Table/CardTableLayout.cs) 依相机可见宽度及实际列数计算。在 1920 × 1080 下，遗物和 Buff 共用距顶 147 像素的中心线，首排纸牌上缘距顶 201 像素，给遗物图标下方留出 22 像素。发牌堆叠到最大厚度时，顶牌与首排齐平。窄屏时按顶栏画布的缩放限制首排高度。

左栏宽度取参考高度下的 130 像素和屏宽的 8% 中较小的值。1920 × 1080 下，发牌槽和弃牌槽各约 130 × 176 像素，中间的牌包约 130 × 426 像素。两堆都固定下沿，单张牌与空槽等高，纸层向上最多叠约 10 像素。发牌槽上缘距顶约 211 像素，下沿与牌包固定相隔 24 像素。弃牌槽下移约半叠厚度，和牌包的间距从空堆时的 29 像素变到满堆时的 19 像素。牌包大小和位置保持不变。

竖金线两端的菱形外尖分别对齐首排上缘和弃牌槽下缘。分隔线随桌布一起绘制，隐藏牌堆时一并收起。12 列时，左侧占用 199 像素，右边留 36 像素，列间距约 9 像素。

| 列数 | 桌面牌宽 × 高，像素 |
| --- | --- |
| 10 | 154 × 209 |
| 11 | 144 × 196 |
| 12 | 132 × 179 |
| 13，已有地图 | 122 × 165 |

上方截图记录的是合并牌包和调整叠牌间距前的美术效果。当前版本按每张牌的内容计算露出高度。在 1920 × 1080 的十二列牌桌上，空间充足时，普通明牌和带单枚印章的牌约露出 60 像素，带翻牌书签和一枚印章的牌约露出 64 像素，无花色的复制牌约露出 50 像素。列变长时先收回角标下方额外的留白，再按原有规则压缩。列尾和牌包末张始终显示完整牌面。

普通牌和特殊牌在被盖住和重新露出时沿用同一张印版。左上角始终上排放点数，下排放花色。多重点数和多重花色各自在对应行向右排列。长列只收紧叠放间距，允许下一张牌遮住部分标记。

特殊牌右侧放技能书签和局内可见的属性印章。取左右两边较低的下缘，再留少量空隙，作为正常叠放时的露出高度。

同一叠的明牌共用轻抬幅度，第一张明牌上方即使是牌背也一样。普通间距下，1920 × 1080 的十二列牌桌上牌顶约抬起 1.8 像素，包含居中放大带来的位移。牌包和牌列都沿竖直方向上浮，单张牌的上浮幅度更大。

悬停在被压缩的明牌上时，同列其余间距按比例收紧，让这张牌露出正常叠放的高度。悬停让位时固定列首和列尾。点击或右键查看按实际露出的牌头判断。抓起一串牌时保留当时的间距，松手后接回落牌或回弹动画。

轻抬和柔光在指向时立即响应。牌面展开、收回和列内重排共用 `SmoothDamp` 过渡，平滑时间为 75 毫秒，约 180 毫秒完成 95% 的位移。中途换牌会从当前速度和位置转向新目标。移走或放入一串牌时，原列和目标列中留下的牌也会滑到新位置。

- **鼠标指针**在菜单和牌桌共用 [32 × 32 的旧金箭头](../Assets/ArtRes/cursor.png)，点击点位于左上角尖端。[材质预览](TableStudy/PointerOnTable.png) 左侧为放大示意，中间和右侧使用 Unity 导入后的原尺寸纹理。用 Unity CLI 运行 [BakeCursor.cs](TableStudy/BakeCursor.cs) 可重新生成。
- **拿牌**时以实际抓点带动整组，横向速度控制轻微倾斜，牌面的柔光随倾角和高度变化。能接的目标亮起暖色细边，禁放的牌包显示红边。
- **落牌**。普通落列和[无效位置回弹](TableStudy/ReturnFlight.png)约 170 毫秒收回视觉偏移。整串牌按抓取顺序从其他牌上方飞过，落定后恢复目标层级。期间新抓的牌在最上层。只有移牌成功才会扬起薄尘和金箔。落定前约 60 毫秒，接触阴影收紧，薄尘和金箔沿纸边散开，约 480 毫秒内消退。[StudySurface](../Assets/Resources/GamePlay/Card/Table/StudySurface.shader) 在牌面留白区绘制粒子，和中毒、灼烧等属性特效独立。[叠牌实机图](TableStudy/CardContact.png)
- **牌堆**。两叠牌右上角的眼睛圆钮复用 UI 的墨绿底和细金边，与牌背共用同一张印刷纹理。悬停时整叠牌同步抬起、放大，指向查看区域时圆钮外沿亮起暖金柔光。两堆的计数和查看热区跟随可见顶牌升降，悬停动画不改变命中范围。左键点眼睛查看余牌，点发牌堆其余位置和底部纸边发牌，弃牌堆整叠可点。右键可查看任一牌堆。洗回时每批牌从当时的弃牌堆顶起飞，落在该批入堆后的发牌堆顶。
- **牌包**。整块凹槽都可以接牌。双牌压印始终保留在槽底中央，放入的牌自然遮住图案。底部标注已放张数和容量，装满时计数底牌变为金色。按槽宽 140 计算，包中牌宽 128，顶部留 8，底部给计数留 60，计数牌中心距底边 33。牌少时尽量完整展示，牌多时按各张牌头需要的高度叠放。
- **存取**。同列可抓起的牌串按原顺序加入包尾，每张牌用 220 毫秒滑入并缩小，相邻牌错开 20 毫秒。抓住露出的任意牌头只取一张，放到包内其他牌上可以换位。取出成功后其余牌沿用列内的补位动画。

[运行时绘制](../Assets/Scripts/GamePlay/Card/View/Table/TablePresentation.cs) 和 [印刷图层](../Assets/Scripts/GamePlay/Card/View/Table/CardPrints.cs) 使用 [Table 资源](../Assets/Resources/GamePlay/Card/Table)。[空白牌](TableStudy/BlankCard.png)、带花色的任意放下牌、变换牌和混合点数牌共用印刷图层。箭头与蜘蛛可以出现在副点数位置。任意放下的箭头和变换的魔帽只显示在角标上，原本没有插画的牌心保留纸纹和浅色水印。

### 牌桌和 UI 合批

新增资源先走[渲染资源合批流程](Batching.md)，其中列出了各图集的收录范围、独立采样限制与验收命令。下文记录现有牌桌实现和复测样本。

- 牌桌和 UI 小牌都在绑定显示花色、点数时按需准备 2 至 10 的点阵纹理。进入 [TablePainter](../Assets/Scripts/GamePlay/Card/View/Table/TablePainter.cs) 的绘制阶段后只读缓存，避免在共享印刷纹理上绘制到一半时加载资源。编辑器牌桌样板直接按牌号画牌，初始化时准备全部 36 张点阵图。
- [CardSurfaceBatch](../Assets/Scripts/GamePlay/Card/View/Table/CardSurfaceBatch.cs) 在有变化时把牌面印到共用的临时纹理，再将整条 mip 链复制到纹理数组。每层 364 × 494，约 0.91 MiB。列槽和牌包各占一层，牌按对象池中的视图分配层号，容量按 16 层扩充。牌包的角花、压印和计数底牌按长槽的实际比例一起印刷，仅在宽高比变化或满包状态切换时重印。计数文字沿用牌堆的 TMP 字体。毒泡和火星按原来的叠画顺序在每张牌重印时一次提交。
- 普通牌与槽位按实时排序值排列，用 [CardBatch 材质](../Assets/Resources/GamePlay/Card/Table/CardBatch.mat) 一次绘制最多 250 个实例。请保留材质的 GPU Instancing 开关。牌堆、计数和原生精灵需要插入排序时，从该层起的牌改用 SpriteRenderer 采样同一数组，保证飞牌和拖动牌能盖住牌堆。设备不支持实例化、纹理数组或跨类型复制时使用独立纹理。
- [CardPrintTile](../Assets/Scripts/UI/GamePlay/Module/CardPrintTile.cs) 给列表和商店的小牌分配 5 × 3 的动态图集。RawImage 只显示自己的格子。滚动期间可能临时多用一页，页面内所有格子归还后释放。菜单交互牌和高清单牌独立分配。
- [静态图集](../Assets/ArtRes/Atlases) 使用 Sprite Atlas V2。CommonUI 收录通用控件和部分图标，CardSymbols 收录花色、点数，BuildCards 收录类别牌。按原资源路径加载，避免用同名切片查找。自定义着色器依赖完整 0～1 UV 的牌底、槽位和按钮纹理应留在图集外。Windows 构建报告中三张图集共约 11.3 MiB，Resources 下的原图也会进包。

### 复测 DrawCall

Unity 6000.5.4f1，Windows 编辑器、Direct3D 12、1920 × 1080。下表是 Game 视图稳定帧的 UnityStats 整帧读数。测试牌桌为 12 列，每列 2 张暗牌和 4 张明牌，另有 2 个暂存槽。牌组界面展示 52 张不同牌，首屏含滚动预留行共创建 28 张小牌。

| 场景 | 优化前 DrawCall | 优化后 DrawCall | 优化前后 SetPass |
| --- | ---: | ---: | ---: |
| 静止牌桌 | 106 | 21 | 106 → 21 |
| 同一牌桌打开牌组 | 153 | 55 | 147 → 62 |

静止时，72 张牌和 14 个槽位共用一次实例化提交。牌组面板新增的绘制从 47 次降为 34 次，小牌使用的纹理由 28 张降为 2 张。发牌、移动和属性动画会触发离屏重印，应另外采样。不同显卡、独立包和帧耗需单独测量。

在编辑器打开 Main 场景，Play 后停在主菜单。用 [DrawCallProbe](TableStudy/DrawCallProbe.cs) 顺序执行以下命令。等切场景和面板淡入淡出完成，鼠标移出牌面，再读数据。该脚本跳过读档和开局确认，只改 Play Mode 内存里的牌桌。读完停止 Play。

```powershell
function Invoke-DrawCallProbe($entry) {
    unity command --project-path (Get-Location).Path --result-only script run --file docs/TableStudy/DrawCallProbe.cs --entry "DrawCallProbe.$entry"
}
Invoke-DrawCallProbe Enter
Invoke-DrawCallProbe Table
Invoke-DrawCallProbe Read
Invoke-DrawCallProbe Deck
Invoke-DrawCallProbe Read
```

### 按配表替换插画和印章

技能的 `Image` 和 `Icon`、属性的 `Icon` 都取自 [Excel 源表](../Config/Excel)。名称不带扩展名。改表后在 Unity 运行 **Tools → Export All Configs**。

| 配置字段 | 资源位置和用途 |
| --- | --- |
| `PlaceSkillConfig.Image`、`FlipSkillConfig.Image` | [Emblems](../Assets/Resources/GamePlay/Card/Table/Emblems.png) 的同名切片。无普通牌心和蜘蛛牌心时，先取落牌技能，再取翻牌技能。原生精灵模式使用 `GamePlay/Card/Image/` 下的同名图片。 |
| 两张技能表的 `Icon`、`CardAttributeConfig.Icon` | [Stamps](../Assets/Resources/GamePlay/Card/Table/Stamps.png) 提供印刷遮罩，[TipSeals](../Assets/Resources/GamePlay/Card/Table/TipSeals.png) 提供提示标题和原生精灵使用的彩色图。局外专用的不可删除角标只用彩色图。 |
| `CardTipConfig.Id` | 点数和花色的可选提示图仍按 ID 读取 `TipSeals`，多重点数和多重花色只显示文字。 |

[CardPrintCatalog](../Assets/Scripts/GamePlay/Card/View/Table/CardPrintCatalog.cs) 从切片矩形计算着色器的格号。更新图片时保留原有切片和导入设置。牌心网格为 2 × 2，印模网格为 4 × 4，彩色提示图为 5 × 4。两张印章图的第四行前两格依次为获得放下和获得窥视。改完可运行 [ConfiguredArtTests](../Assets/Scripts/Editor/ConfiguredArtTests.cs) 检查配置与资源名是否一致。

## 游戏开场

[合幕](TableStudy/CurtainClosing.png)时，深酒红绒幕从两侧向中间收拢。上沿牵引，下摆跟随，金线取自牌背的叶纹和蛛网。两侧接缝闭合，[红宝石蜘蛛搭扣](TableStudy/Curtain.png)接住一道短促的暖光。等选牌界面或存档牌局就绪，再[拉开幕布](TableStudy/CurtainOpening.png)。

[SceneCurtain](../Assets/Scripts/Framework/UI/SceneCurtain.cs) 用不受游戏倍速影响的时间控制开合。[StageCurtain](../Assets/ArtRes/Img/SceneCurtain/StageCurtain.shader) 根据移动方向和速度计算褶皱与下摆偏移。合幕用时约 0.96 秒，开幕约 0.98 秒。两段音效独立触发，跟随全局音效音量。[音效试听](TableStudy/VelvetCurtain.wav) 中间留了 0.25 秒，游戏里的停顿随加载时间变化。

## 开始界面和局外菜单

[开始界面](TableStudy/Menu.png) 沿用上方居中标志和主按钮竖排的构图。左下角保留关于、统计和指南三个细边图标，打开设置时随主按钮一起淡出，返回后恢复。保留桌边摆件，弱化版本号。背景关闭滚动图案。主按钮沿用第一版的墨绿、胡桃木色和酒红色贴图。

[字标](../Assets/ArtRes/Img/BeginPanel/Wordmark.png) 的中文由曲线绘制，英文使用 Garamond 粗体。英文 i 的圆点与「牌」字内的红方块呼应。印刷材质由 [MenuFinish](../Assets/ArtRes/Img/BeginPanel/MenuFinish.shader) 根据笔画和方块的有符号距离绘制。

「蜘」字中「知」的口由预设 `100005` 生成的[随机展示牌](TableStudy/MenuCardSize.png)补足。[暂存格](../Assets/Scripts/UI/Main/MenuCardPocket.cs) 调用牌局的 `TablePainter.DrawSlot(ink, true)` 绘制。[悬停](TableStudy/MenuCardHover.png) 时纸面抬起，柔光跟随指针。按下即可拾牌，向任意方向[拖出](TableStudy/MenuDrag.png)时轻微倾斜，停手回正。原处留下双牌图标和细金边，松手后展示牌滑回原位并触发[落牌效果](TableStudy/MenuCardContact.png)。展示牌独立于牌局暂存区。

[MenuTable](../Assets/ArtRes/Img/BeginPanel/MenuTable.shader) 的 `MenuPocket` 材质显示牌局绘制的暂存格，`MenuWindow` 在摆件上方绘制斜射的窗光和随光线显隐的两层微尘。可分别调节 Window Light 和 Dust。

右上角的[黑胶唱机](../Assets/ArtRes/Img/BeginPanel/Turntable.png) 位于 `BeginPanel` 的背景节点 `bg/Turntable`。[MenuTurntable](../Assets/Scripts/UI/Main/MenuTurntable.cs) 随背景音乐启停，正常转速为每分钟 33⅓ 转，打开设置时继续显示。唱标绕轴顺时针转动，唱臂、机身和窗光保持固定。替换图像时按新图设置 `MenuTurntable.mat` 的 `_Disc`，前两项是从左下角量起的轴心 UV，后两项是唱片横、纵半径的 UV 长度。

字标保留流光，主按钮保留角花，悬停时保持稳定的暖金柔光。[圆形按钮样例](TableStudy/TokenHover.png) 使用贴合外缘的光晕。交互参数见[按钮的暖金柔光](UIFeedback.md#按钮的暖金柔光)。

「牌」字左上格的金底与四周笔画连为一体。两颗红方块以原字标上的菱形为定位标记，由 MenuFinish 的 Jewel 分支绘制包边，从桌面火焰宝石的原贴图取上层切面和底部透光纹理。移动描稿中的菱形时，需要通过 Unity CLI 同步调整 `JewelPai` 和 `JewelDot` 的位置。

右下角的[金币](TableStudy/MenuCoin.png)分为单枚和叠放两处。点击叠放区只弹起最上面一枚。[音效试听](TableStudy/GoldOnFelt.wav) 按两段音效在动画里的间隔混合。交互参数和复位方式见[金币反馈](UIFeedback.md#开始界面的金币)。[宝石反光](TableStudy/MenuRuby.png) 展示三颗宝石同时触发的效果，实际点击时各自独立响应。

字标修改时，在 Windows 上使用 .NET Framework 的 `csc.exe /codepage:65001 /r:System.Drawing.dll /out:Library/Atmosphere/Foundry.exe docs/TableStudy/DrawWordmark.cs` 编译[笔形源文件](TableStudy/DrawWordmark.cs)。运行 `Library/Atmosphere/Foundry.exe Library/Atmosphere/Artwork/Wordmark.png`，再通过 Unity CLI 执行 [BakeMenuRelief.cs](TableStudy/BakeMenuRelief.cs) 导入并生成距离图。原始标志文件不参与写入。

[初始牌组](TableStudy/BeginCategories.png)、跨大关选花色和加牌报价共用[九种类别牌](TableStudy/Categories.png)。上方的小扇牌标识一类牌，四角不印单牌点数、花色或技能。四个花色各取对应 A 的牌心，蜘蛛取自特殊牌版画，多花色并列四枚花色，多点数用扇形 J、Q、K，功能和随机分别用齿轮和问号。

初始牌组读取 `BeginBuildConfig.Image`，选花色和加牌报价读取 `AddCardTypeConfig.Image`。三个界面通过 [CardBuildImageHelper](../Assets/Scripts/UI/GamePlay/Module/CardBuildImageHelper.cs) 在 `GamePlay/CardBuild/Illustrated` 中按名称加载类别牌。

在项目根目录用安装了 sharp 的 Node 运行 [`node docs/TableStudy/Categories.cjs`](TableStudy/Categories.cjs)，再通过 Unity CLI 的 `command script eval` 执行 [BakeCategories.cs](TableStudy/BakeCategories.cs)。脚本用牌桌材质生成纸纹和压边，更新九张精灵。保留配置使用的 `MutipleRank` 和 `MutipleSuit` 拼写。

[牌组](TableStudy/Collection.png)、单牌详情、[商店](TableStudy/TrayShop.png)、[小商店](TableStudy/TrayLittle.png)、奖励选牌和带牌的悬停提示用 [CardModule](../Assets/Scripts/UI/GamePlay/Module/CardModule.cs) 调用牌桌印刷器。以 1920 × 1080 为参考，常规展示牌为 154 × 209，沿用牌桌的最大尺寸。单牌详情保留放大阅读尺寸和更高分辨率。面板隐藏和列表回收时释放临时纹理。没有印刷图的组合继续使用原有精灵。折扣印记放在左下角，给点数、技能和属性留出顶部空间。

展示牌界面沿用打开时的桌面，虚化后压暗。每行最多 7 组，最多同时展示 3 整行，末行居中。相邻且花色、点数、技能、自带属性和局内属性一致的牌叠放在一起，露出下层纸边，底部标张数。详情每次翻一叠，商店每次选一张。上方可直接按获得时间、花色、[点数](TableStudy/CollectionRank.png)或特殊性排序。鼠标在牌上和两侧都能连续滚动，在牌区外单击空白或按右上角关闭按钮返回。

[三种遗物券](TableStudy/Vouchers.md)使用方形金边图标。初始选牌时，点击券只放大当前券。点开遗物栏中的券可以左右翻看已持有的遗物。两处都能点击空白或右上角关闭。

[局内菜单](TableStudy/GameMenu.png) 在虚化的当前画面上直接排列按钮。菜单、设置、牌组和单牌详情共用右上角关闭键，也可[点击空白关闭](Framework.md#点击空白关闭)并返回上一层。

从开始界面打开[设置](TableStudy/Settings.png)时，字标和主按钮淡出，桌边摆件随桌布一起压暗。从[局内进入设置](TableStudy/GameSettings.png)时沿用菜单的虚化画面。语言可直接切换，金色细线标出当前选择。全屏模式使用细边方框和独立对勾。下方的音乐和音效滑杆可以点击或拖动，右侧百分比随金色菱形滑块同步变化，调到 0% 即可单独静音。

[二次确认框](TableStudy/Confirmation.png) 以 1920 × 1080 为参考，皮革底板为 820 × 418。标题、正文和两个按钮随底板从下方弹入，底板后方的柔影单独绘制。原始中文文案保留在语言表中，排版时在最后一个逗号后换行。入场和点击时机见[面板过渡](UIPanelTransitions.md)。

## 牌桌上的托盘

初始选牌直接在关卡的绿绒桌布上淡入。商店、小商店、[加牌](TableStudy/TrayOffers.png)和跨大关选花色共用[胡桃木托盘](TableStudy/Prompts.md#08--胡桃木托盘)。原场景保留桌边、光照、顶栏和遗物。收牌完成就隐藏桌上的牌堆和空槽。

以 1920 × 1080 为参考，大商店的托盘为 1328 × 830，放两排纸牌，每排最多六张。下方用细金线隔出最多三个[遗物货位](ShopRefresh.md)，整组沿第六列纸牌右缘对齐。每件遗物图标为 80 × 80，右边缘到金币间隔 7 个画布单位。价签左端固定，数字向右延伸。少于三件时仍靠右，售出后保留空位，进店时无遗物可卖则隐藏底栏并将两排牌移回中间。

小商店、加牌和选花色分别用 884 × 584、1060 × 614 和 666 × 510。检查边距时将最外侧的牌悬停放大，价签和角标也要留在绒衬内。加牌从三组报价切换到四张候选时缩短牌间距。领取后保留空位，避免其他候选随之移动。

[大商店](TableStudy/TrayShop.png)的托盘中心相对画布中心向左 84、向下 96 个单位。牌列和遗物货位随托盘移动，右侧独立排列删牌、次数、费用和继续按钮。牌桌、地图和商店共用顶栏。已持有的遗物栏固定在同一位置，进出商店和查看地图时都不移动。

用四位数金币和 12 件遗物检查上下留白。商店的天平徽章为 76 × 76，滑入时按旋转后的最高点计算净空，包括停稳前的 4 个画布单位。遗物图标用左上角作轴心，检查悬停时取图标矩形的实际中心。

## 纸质地图

[查看地图](TableStudy/MapView.png) 时保留底下的牌局。[MapScroll](../Assets/Scripts/UI/GamePlay/MapScroll.cs) 驱动两侧卷边和印刷内容的裁切窗口。纸先落在桌上，再向左右[展开](TableStudy/MapTurning.png)，用时约 0.72 秒。关闭时用约 0.56 秒将纸卷回中央。中途再次切换会从当前位置反向播放。选关进入商店或加牌面板时，地图保持在它们前方直到收卷结束。

[选关地图](TableStudy/MapFork.png) 沿用七列、每列至多三个关卡的布局。节点点击区域为 138 × 138，图案来自[六枚版画](../Assets/Resources/GamePlay/Level/Engravings.png)，按 `LevelTypeConfig.IconImage` 匹配。普通关与教程共用纸牌图案。[MapInk](../Assets/ArtRes/Img/Atlas/MapInk.shader) 让纸张底纹透过墨迹。褐色虚线表示待走路线，走过的路径和节点印成朱红，带菱形的红圈标记当前位置，墨绿圈标记可选关卡。[进入关卡](TableStudy/MapIntoNode.png) 时先把朱圈移至目标，再向中间收卷。

地图的 [展开](TableStudy/MapUnroll.mp3)、[落笔](TableStudy/MapCircle.mp3) 和 [收卷](TableStudy/MapRollUp.mp3) 分别制作。展开时先轻触桌面，纸边向两侧滑开。收起时摩擦声向中央聚拢，最后两卷轻碰。选关时笔尖沿朱圈滑过，松开笔尖后衔接收卷。游戏内使用 48 kHz 双声道 PCM，绑定和反向播放见[交互音效](UIFeedback.md#交互音效)。

## 在独立样板中试手感

通过 **Tools → SpiderCard → 牌桌美术预览** 打开，直接在编辑器中试，不需要进入 Play。预览入口放在 [TableStudy](../Assets/Scripts/Editor/TableStudy) 中，不写存档，不改变场景或正式牌局。可拉宽窗口，按住右键查看两倍局部细节。工具栏可以重置、调光泽、切换金墨、属性效果、微尘与音效。

1. 抓第四列的黑桃 7，先慢慢移向右下，再转向左上。留意手指抓住的位置、整串的外影和光带。松在第五列的黑桃 8 上，观察接触、发声和底牌翻开是否有先后。
2. 把黑桃 A 放进左侧牌包。再把第六列的红桃 Q 拖到另一个空牌包上，[红叉会出现在牌包旁边](TableStudy/Denied.png)，松开后回弹。把同一张 Q 放到第三列黑桃 K 上可以接牌。按 Esc 可撤回拖动。
3. 把光泽调到 0，重复相同动作，再调回 1.0。若第一眼总是看见一条白光，把强度减到 0.7。纸牌静止时应能连续阅读，停住鼠标后高光也应停住。
4. 在[「金边」](TableStudy/Gilding.png)页开关「金墨」，比较原色与断续的细金边。在[「毒属性」](TableStudy/Poison.png)页比较普通、中毒和拿起后的红桃 Q。关闭「属性效果」时仍保留属性印章与落点限制。
5. 在「四花色」中选择「全部」看四组 A、J、Q、K，也可以单看[四张 A](TableStudy/Aces.png)、[四张 J](TableStudy/Jacks.png)、[四张 Q](TableStudy/Queens.png)、[四张 K](TableStudy/Kings.png)或某一花色。人物和花色图案单独印刷，点数与花色角标沿用牌值数据。
6. 在[「工艺」](TableStudy/Finish.png)里左右移动鼠标试光。「做旧」决定纸边颜色、皮革纹理和油墨磨损，「光泽」决定窗光反射的强度。两项设置对其他页面同样生效。「还原」恢复两个默认值。关闭「属性效果」可查看[没有毒雾与焦痕遮挡的材质](TableStudy/FinishClean.png)。

「特殊牌」与「看叠放」提供独立样张，可查看主值切换。「试手感」模拟七列牌、两格单牌暂存、翻底牌、同花连续牌串和一张带毒的红桃 Q。上方层数、金币、进度、功能图标与左下牌堆是构图示意。完整的技能结算、发牌、牌包交换、关卡和菜单仍由正式项目负责。样板的右键放大只用于看材质，正式游戏保留右键详情。

## 画面怎么定

| 部位 | 处理 | 最需要避免的问题 |
| --- | --- | --- |
| 牌面 | 暖象牙色纸，黑色偏墨蓝，红色偏胭脂。主角标保持高对比，普通牌加倒置角标。四种花色各有独立的 A 和双头 J、Q、K 插画，2 至 10 的花色点阵保留断续金边 | 白底过曝、所有图层等量反光、两端角标与特殊牌信息打架 |
| 牌背 | 墨绿底、香槟金细线，中央沿用六边形蛛网。留一圈未印刷纸边 | 缩小时细线闪烁。需在牌宽 70、105、140 像素逐级检查 |
| 桌面 | 细绒台呢，大面积松绿，木边与皮革只占最外圈。主光从左上斜入，右下留冷色暗部 | 浓烈暗角、大面积桌面标志和高亮边框会争夺注意 |
| 顶栏 | 主花色与接龙进度靠左，难度、层数和金币整体居中于两条装饰线之间，地图、牌组、菜单靠右 | 按首个图标的可见左缘和金币数字的实际右缘居中。用 0 和 1000 金币检查两侧留白 |
| 空槽与落点 | 空槽像压在绒布上的凹痕。按下后只标出当前合法插入位置，用一圈窄暖金线和短横刻度 | 避免让所有可用目标同时亮起，也不要仅靠红绿区分 |

建议色板以成像效果为准。纸张约 `#F6F0DF`，深墨 `#191E22`，胭脂红 `#B82233`，绒布中间调 `#16483C`，暗部 `#082822`，黄铜 `#D4B275`。明暗变化来自同一个光源方向。

## 拿牌与落牌

下表是[样板交互](../Assets/Scripts/Editor/TableStudy/StudyDeal.cs)和[绘制代码](../Assets/Scripts/Editor/TableStudy/StudyPainter.cs)使用的基准。像素按 1440 × 810 画板、140 × 190 的牌换算。进入正式场景后按牌宽折算，不锁定屏幕分辨率。

| 时机 | 画面与声音 | 参数 |
| --- | --- | --- |
| 指向 | 露出的牌面轻抬，鼠标命中范围保持稳定 | 85 ms，上移 4 px |
| 按下 | 围绕抓点离桌，播放已有 cardPick | 高度按 1−exp(−34t) 收敛，约 88 ms 到 95%，放大 3.7% |
| 拖动 | 位置直接跟鼠标，滤波只用于倾斜。抓点偏心和移动速度共同改变反光 | 角度响应约 43 ms，平面摆角上限 3.9°，整串共用轴心 |
| 松开 | 先靠近目标，再压实阴影。接触时才播放 cardPlace | 位移用三次缓出，合法移动 105–165 ms，退回最久 215 ms |
| 落稳 | 轻微回正，薄尘沿两侧散开。不连续弹跳 | 回正幅度上限 1.65 px，6 个低亮颗粒在 320 ms 内消失 |
| 翻面 | 背面先变窄，在侧立时换图，翻面声错开落牌声 | 215 ms，在 44% 附近播放 cardFlip，50% 换面 |

**最关键的是按住牌角时，牌角始终在鼠标下面。** 原本的 `LiftOffset` 是按下后立刻整体向左上平移。正式接入时把这个偏移改为连续的视觉高度，中心点按「指针位置 − 旋转缩放后的本地抓点」反算。抬起感主要来自投影离开、细微放大和反光变化。长串保持刚性，优先保证牌序和目标列清晰。

## 材质、光和尘

![微距下的皮革压纹、烫金技能签和属性封蜡](TableStudy/FinishClean.png)

- [StudyFinish.cginc](../Assets/Resources/GamePlay/Card/Table/StudyFinish.cginc) 用纸牌本地坐标固定细纹。用印痕的明暗边表现数字和花色凹凸，放大时能看到斜向刻线。做旧主要集中在四角和边缘，中央保持插图反差。
- [工艺贴图的生成与导入](TableStudy/Prompts.md#06--皮纹与印模) 可重做皮纹与金色印模。皮纹用连续的高度和坡度扰动反光，牌面、书签和圆章分别控制光带宽度、缝线和蜡边。

- [TableStudy.shader](../Assets/Resources/GamePlay/Card/Table/TableStudy.shader) 对桌面低分辨率 mip 采样，估算牌所在位置的光照，再加入一层柔和的斜光。拖动时牌和绒布共享空间坐标。新牌背上的金色来自印刷图，尚未制作独立的烫金遮罩。
- 纸面用细颗粒调制漫反射。牌面位置与抓起高度决定一片柔光的位置，皮纹只轻微扰动亮度。做旧金墨保留断续轮廓，牌边与封蜡减少白色反光。黑红油墨和角标单独压低亮度。柔光不按时间自动循环。
- 圆角距离场生成纸边和投影，静止时保留一层窄接触影。外影从约 (3, 6) px 过渡到 (21, 32) px，半影参数由 7.5 增至 22.5 px。牌串只画一层大外影，各张保留贴合处的细暗线。
- 样板在光区绘制 26 个低亮微尘，落地短暂绘制 6 个细点。使用编辑器即时绘制，没有给每张牌挂粒子系统。正式版建议只在亮区、重落和整组回收时开放，提供关闭选项。常规移动绝不震屏，整组完成时可在牌堆边缘给一次 180 ms 的金墨闪光。
- 如果还需要更强的纸张弯曲感，下一版只给手里那一组增加细分网格，抓点附近固定，远端根据速度轻微滞后。所有牌面图层共享同一变形，避免只有底纸在弯。当前样板模拟抬起、倾斜和反射，未做真实纸张形变或光线追踪。

## 后续验证

- 在独立构建中用 Frame Debugger、Profiler 检查不同分辨率下的图形内存、批次和拖动帧耗。
- 复测极端长列、多重技能与属性，并核对右键详情、复制和回收后的数据。
