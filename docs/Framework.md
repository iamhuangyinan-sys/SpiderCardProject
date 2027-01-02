# SpiderCard 框架使用指南

Unity 项目 `SpiderCardProject` 的业务开发框架。所有框架代码在 `Assets/Scripts/Framework/`，业务代码在 `Assets/Scripts/` 下对应文件夹。

## 核心分层原则

| 层 | 职责 | 基类 | 命名 |
|----|------|------|------|
| **Store** | 纯数据存储，不写逻辑 | `StoreBase<T>` | `XxxStore` |
| **Manager** | 业务逻辑，操作 Store | `ManagerBase<T>` | `XxxManager` |
| **Helper** | 纯静态工具函数 | 无（static class） | `XxxHelper` |
| **UI** | 界面层，调 Manager | `NormalPanel`/`PopupPanel` | `XxxPanel` |

常规数据流为 `UI → Manager → Store`。Manager 负责业务状态的读写，UI 通过业务入口读取状态并响应事件刷新。

## 命名规范（重要）

- 枚举统一 `E_xxx` 前缀，如 `E_EventEnum`、`E_UILayerEnum`、`E_SaveBasicEnum`
- 字段名 `camelCase`（首字母小写），类名 `PascalCase`
- 面板 `XxxPanel`，UI 模组 `XxxModule`，列表项 `XxxItem`

## 使用 Unity CLI 修改预制体

预制体资产的创建、层级调整、组件增删、字段赋值、资源绑定和实例覆盖统一走 Unity CLI。Unity 编辑器负责保存这些变更。

从目标项目根目录检查连接并查询该编辑器实际提供的命令。

```powershell
$projectPath = (Get-Location).Path
unity status --project-path $projectPath
unity command --project-path $projectPath --query prefab
```

- 编辑器已连接时，通过 `unity command` 调用可用的编辑命令。需要组合变更时，可用编辑器提供的 `script eval` 执行 Unity Editor API。修改共享源资产可用 `PrefabUtility.LoadPrefabContents` 和 `SaveAsPrefabAsset`，并卸载已加载的内容。用 `SerializedObject` 设置序列化字段和资源引用。嵌套或场景实例的差异记录为实例覆盖，并保存实例所在的预制体或场景。
- 确认目标项目没有被编辑器打开时，可以通过 `unity run $projectPath -- -executeMethod Namespace.Type.Method` 运行实际的静态编辑器入口，由该入口调用 Unity Editor API 并保存。在线连接和批处理都不可用时，说明实际阻塞并保留资产。
- 保存后通过 Unity 读取结果，核对组件、引用和实例覆盖，再检查 `git diff` 的改动范围。预制体 YAML 和 `.meta` 可作为只读核对材料。

## 启动入口 FrameworkEntry

框架服务在 `Assets/Scripts/Framework/FrameworkEntry.cs` 的 `InitFramework()` 中初始化。纸牌业务的 Store 和 Manager 在 `Assets/Scripts/GamePlay/Card/CardGameModule.cs` 中登记，由 `CardGameEntry` 随场景管理。各入口按依赖先初始化 Store，再初始化 Manager。

```csharp
// Store（无依赖）→ Manager（依赖 Store）顺序
XxxStore.Instance.Init();
XxxManager.Instance.Init();
```

销毁按反序 `Dispose()`。

---

## 模块速查

### 1. 单例（Framework/Singleton/）

- `Singleton<T>`：普通 C# 类单例，Manager/Store 基类使用。`Init()`/`Dispose()` 生命周期。
- `MonoSingleton<T>`：MonoBehaviour 单例，只在需要挂 GameObject 时用（如 MonoManager）。

```csharp
public class CardManager : ManagerBase<CardManager> { }
public class CardStore : StoreBase<CardStore> { }
```

### 2. MonoManager（协程/Update 服务）

框架的常驻 Mono 单例为纯 C# Manager 提供协程和 Update。

```csharp
MonoManager.Instance.StartCoroutine(MyCoroutine());
MonoManager.Instance.OnUpdate += MyUpdate;   // 记得在 Dispose 里 -= 注销
```

### 3. 事件中心（Framework/Event/）

- 枚举在 `EventEnum.cs` 的 `E_EventEnum` 中定义（参数类型写注释）。
- `EventManager` 提供 `AddListener` / `RemoveListener` / `Dispatch`。

```csharp
// 注册（OnOpen 或 Start）
EventManager.Instance.AddListener<int>(E_EventEnum.OnScoreChanged, OnScoreChanged);
// 取消（OnClose 或 OnDestroy，必须配对）
EventManager.Instance.RemoveListener<int>(E_EventEnum.OnScoreChanged, OnScoreChanged);
// 派发（任何地方）
EventManager.Instance.Dispatch(E_EventEnum.OnScoreChanged, 999);
```

### 4. 资源管理（Framework/Res/）

新增、替换、移动或接入资源时，先按[渲染资源合批指南](Batching.md)分类。涉及渲染时，一并确认加载路径、图集或共享绘制方式，并复测实际批次。

- `ResManager` 纯逻辑，`ResStore` 存缓存。引用计数 + 字典缓存。

```csharp
var prefab = ResManager.Instance.Load<GameObject>("UI/CardPanel");
ResManager.Instance.LoadAsync<Sprite>("Card/SpadeA", sprite => { ... });
ResManager.Instance.UnloadAsset<GameObject>("UI/CardPanel", isDel: true);
```

### 5. 本地存档（Framework/Save/）

- 枚举在 `SaveEnum.cs`：`E_SaveBasicEnum`（基础类型，共用一个 basic.json）、`E_SaveCustomEnum`（自定义类型，每个 key 一个 JSON）。
- 注册集中在 `SaveRegistry.RegisterAll()`（由 FrameworkEntry 调用）。

```csharp
// 注册
SaveManager.Instance.RegisterBasic(E_SaveBasicEnum.HighScore, 0);
SaveManager.Instance.RegisterCustom(E_SaveCustomEnum.PlayerData, "player_data");

// 读写
SaveManager.Instance.Save(E_SaveBasicEnum.HighScore, 8888);
int score = SaveManager.Instance.Load<int>(E_SaveBasicEnum.HighScore);
SaveManager.Instance.Save(E_SaveCustomEnum.PlayerData, data);
var data = SaveManager.Instance.Load<PlayerData>(E_SaveCustomEnum.PlayerData);
```

**开发阶段的存档规则**

- 开发阶段不做旧存档兼容。修改存档结构、字段含义或文件名时，先直接删除受影响的本地旧存档，再改代码并用新存档验证。
- 读写逻辑只针对当前格式。不要为旧存档增加版本识别、兼容读取、迁移或运行时自动删档逻辑。

### 6. 对象池（Framework/Pool/）

```csharp
PoolManager.Instance.SpawnAsync("Card/CardPrefab", card => { ... });
PoolManager.Instance.Despawn(gameObject);
PoolManager.Instance.ClearOnSceneChange();  // 切场景清池
```

- 通过 Unity CLI 在预制体上挂载 `PoolConfig`，配置 `destroyOnSceneLoad`（切场景是否清空）、`preloadCount` 和 `maxSize`。

### 7. 音频（Framework/Audio/）

```csharp
BgmManager.Instance.Play("RubyClasp");     // 自动拼 Audio/BGM/ 前缀
BgmManager.Instance.Pause();
BgmManager.Instance.SetVolume(0.5f);

SoundManager.Instance.Play("Card/cardFlip");     // 自动拼 Audio/Sound/ 前缀
SoundManager.Instance.Play("UI/ButtonPressSoft", 0.5f);
SoundManager.Instance.SetVolume(0.8f);
```

- BGM 放 `Resources/Audio/BGM/`，音效放 `Resources/Audio/Sound/`。
- 按路径播放的音效由 `SoundManager` 在异步加载回调结束时归还本次引用。预制体直接传入的 `AudioClip` 用 `PlayClip` 播放，播放器回池时清空 `AudioSource.clip`。
- 背景音乐由 `GameEntry` 和 `CardGameEntry` 按玩法切换。曲目循环播放，切换时用 1 秒交叉淡化。重复请求同一首会保留进度，临时打开只读地图也沿用当前音乐。
- 音效预制体 `Resources/FrameworkPrefab/Sound/Sound` 由 `SoundPlayer`、`AudioSource` 和 `PoolConfig` 组成。调整组件或参数时通过 Unity CLI 保存。

| 试听版本 | 界面或玩法 | BGM 资源名 |
| --- | --- | --- |
| 1A | 主菜单 | `RubyClasp` |
| 2B | 开局构筑、选关地图、章节间选花色 | `CartographersDrawer` |
| 3B | 普通关、教学关、未知节点的打牌关 | `GreenBaize` |
| 4B | 精英关 | `NarrowMargins` |
| 5A | Boss 关 | `AThreadDrawnTight` |
| 6A | 地图商店 | `WalnutCounter` |
| 7B | 小商店、过关奖励托盘 | `ThreeOnTheTray` |
| 8B | 加牌界面 | `OneMoreCard` |
| 9A | 最终通关地图、胜利界面 | `AfterTheLastAce` |

### 8. 场景切换（Framework/SceneController.cs）

应用从 `Main` 启动框架并进入 `BeginPanelScene`，由主菜单进出 `CardGameScene`。场景入口在内容就绪时调用 `NotifySceneReady()`，让 `SceneController` 揭开切场遮罩。等待上限为 3 秒。

切场遮罩盖住整屏后，`SceneController` 同步隐藏常驻 Canvas 上的旧面板，再加载新场景。`OnBeforeLoad` 在完全遮挡时触发，供独立背景等对象收起。`OnAfterLoad` 和 `LoadScene` 的完成回调在遮罩撤下后触发。

`BeginPanel` 在新游戏和继续游戏时向 `LoadScene` 传入 `curtain`。`UIManager` 在跨场景的遮罩下实例化 [SceneCurtain](../Assets/Resources/FrameworkPrefab/SceneCurtain.prefab)，合幕、换场、开幕期间持续拦截指针、菜单导航和牌桌输入。开幕完成后销毁实例和运行时材质。未指定幕布或设备不支持着色器时沿用黑色遮罩。启动时 `fadeIn: false` 仍直接压黑。

```csharp
SceneController.Instance.LoadScene("GameScene");
```

### 9. 玩家设置（PlayerSetting/）

- `PlayerSettingData` 定义默认值（中文、全屏开启、音乐和音效各 100%）。`PlayerSettingStore` 保存数据，业务通过 `PlayerSettingManager` 访问。
- `FrameworkEntry` 在存档注册后、首个业务界面打开前初始化设置，读取并应用 `Saves/PlayerSetting.json`。新游戏仅删除 `RunData`，保留设置。
- `SetLanguage()` / `SetFullScreen()` 修改后立即应用并保存。设置页按 `LanguageOrder` 从未启用的 `btn_Language` 模板创建并排选项，名称取自 `LanguageNames`。当前项禁用重复点击，`img_Mark` 随选中项移动。
- `SetMusicVolume()` 和 `SetSoundVolume()` 接受 0～1 的音量，分别控制 `BgmManager` 和 `SoundManager`。滑杆按 1% 步进，拖动时即时生效，停止调整 0.25 秒后合并保存。退出时会写入尚未保存的值。池里的音效保留各自的相对音量，播放期间也会响应调整。
- `LanguageHelper.Current` 只读；`SetLanguage()` 派发 `E_EventEnum.OnLanguageChanged`，`LocalizedText` 自动响应刷新，动态文案由对应 UI 订阅刷新。
- `SaveManager.LoadWithDefaults<T>()` 在默认对象上覆盖读档，缺失字段保留字段初始值，损坏文件回退到默认对象。
- `SettingsPanel` 从主菜单及游戏内菜单打开，使用 `NormalPanel + ISceneInputBlockPanel`；全屏模式仅在独立播放器应用，编辑器仍可修改并保存设置。
- 独立播放器以全屏启动或从设置切回全屏时，`PlayerSettingManager` 用主窗口所在显示器的像素尺寸设置无边框全屏，避免放大上次运行缓存的小窗口画面。以窗口模式启动时保留已有窗口尺寸。从全屏退出时，窗口采用桌面能容纳的最大 16∶9 画幅的 5/6，给标题栏和任务栏留出空间。
- 使用 `SettingsPanel.OpenFrom(this)` 打开设置并隐藏来源面板，完成回调在同一帧打开下一面板；关闭设置先淡出再恢复来源实例。切场景等统一隐藏或销毁操作不会触发返回。
- 三个面板通过 `NormalPanel.fadeTarget` 指定预制体的 `FadeRoot`，内容淡入 / 淡出均为 0.2 秒。开始背景由 `PanelBackdrop` 在运行时独立到面板同级，不随内容动画或设置切换隐藏；切场景统一收起。
- 菜单通过 `PanelBackdrop` 保留自己的黑底。菜单进入设置时关闭设置自己的黑底，返回菜单仍使用同一黑底；最终关闭菜单时黑底与内容一起淡出。开始界面进入设置则启用设置自己的黑底，黑底在设置的 `FadeRoot` 内跟随动画。

---

## UI 架构（Framework/UI/）

### 面板基类

| 类 | 用途 |
|----|------|
| `BasePanel` | 所有面板基类，生命周期 OnOpen/OnShow/OnHide/OnClose（抽象，必须实现） |
| `NormalPanel` | 普通面板，可声明式开关动画 |
| `ISceneInputBlockPanel` | 需要阻断场景输入的面板接口，菜单和展示牌使用 `NormalPanel` 搭配该接口 |
| `PopupPanel` | 弹窗（栈管理，`CloseTopPopup()`/`CloseAllPopups()`） |

### 声明式开关动画（NormalPanel）

面板不写动画代码，只 override 开关：

- Inspector 的 `Fade Target` 可指定子节点的 `CanvasGroup`，留空时使用根节点。淡入、淡出和弹入作用于这个目标。整屏飞入和飞出仍移动根节点。打开时只选一种入场方式。
- `HideSelf(Action)` / `CloseSelf(Action)` 在退场完成后调用回调；普通 `Close` 也等待退场动画，之后执行 `OnClose`、移出缓存并销毁。框架销毁时 `CloseAll` 立即清理。
- `NormalPanel.HideWithFade(duration, onHidden)` 只调整当次隐藏的淡出时长，保留原有的背景与回调逻辑。二次确认从主界面或局内菜单进入时使用此方法。
- 淡出期间重新 `Show` 会取消旧关闭回调并打断淡出。场景输入锁保持到退场及切换交接完成。
- `UIManager.Show<T>(configure)` 可在 `OnOpen` / `OnShow` 及入场动画前配置面板。

```csharp
protected override bool  FlyInOnOpen    => true;   // 从下方飞入（LevelPanel / ShopPanel 用）
protected override bool  FlyOutOnClose  => true;
protected override bool  PopInOnOpen    => true;   // Fade Target 从下方弹起并回落，结束时开放点击
protected override bool  FadeInOnOpen   => true;   // 原地淡入（提示条用）
protected override bool  FadeOutOnClose => true;
protected override float FlyOffsetY     => 400f;
protected override float FadeDuration   => 0.2f;
```

### 右上角关闭键

菜单、设置、牌组、单牌详情、遗物详情和控制台共用 [PanelClose](../Assets/ArtRes/Prefab/UI/PanelClose.prefab)。通过 Unity CLI 把它作为嵌套实例放在面板或淡入层下，命名为 `btn_Close`，绑定给 `UIBinder`。[PanelCloseAnchor](../Assets/Scripts/Framework/UI/PanelCloseAnchor.cs) 以根画布右上角为基准，中心向左 80、向下 144 个画布单位，点击区为 80 × 80。避开布局组和滚动裁切区。

地图保留纸面专用的朱红笔绘叉号。它放在 `ChartPaper/PrintWindow` 内，随纸面一起裁切，只有查看模式显示。卷轴展开后才能点击。

### 点击空白关闭

需要此行为的面板可以复用 [CloseOnBlankClick](../Assets/Scripts/Framework/UI/CloseOnBlankClick.cs)。通过 Unity CLI 在面板根节点下创建与遮罩等大的透明 `Image`，命名为 `BlankArea`，打开 `Raycast Target`，放在内容之前。挂上 `CloseOnBlankClick`，将 `Close Button` 绑定到本面板的关闭按钮。让它与内容同进同退，独立保存的 `bg` 继续由 `PanelBackdrop` 管理。

左键在同一片空白处按下、松开时调用关闭按钮的 `onClick`。拖动、右键、过渡期间的点击和禁用的关闭按钮都不会触发关闭。列表、设置项和交互控件保留射线命中，装饰关闭射线。已接入 `MenuPanel`、`SettingsPanel`、`ShowCardsPanel`、`ShowOneCardPanel` 和 `ShowOneRelicPanel`，需要玩家明确选择的二次确认框不接入。

### 场景输入

面板通过 `ISceneInputBlockPanel` 接入 `SceneInputLock`。走 `Physics.Raycast` 的场景交互也需要检查该锁。纸牌输入统一查 `CardGameModule.CanCardInput`，锁定时由 `CardController` 取消进行中的拖拽。面板退场、交接和背景的约定见 [面板淡入淡出与背景](UIPanelTransitions.md)。

### 通用提示（TipHelper / TipPanel）

```csharp
TipHelper.Show(LanguageHelper.Get("tip_deal_empty_column"));   // 淡入 → 停留 1s → 淡出 → 自动隐藏
```

- `TipPanel` 挂在 `E_UILayerEnum.Top`，注册路径 `Main/TipPanel`。
- 居中提示按文字尺寸排版，正文超过 840 个画布单位时折行。半透明底图 `TipVeil` 从文字四周向外延伸，两端渐隐。文字和底图均不接收点击。
- 业务层将已本地化的文案传给 `TipHelper.Show`。`TipPanel` 在测量排版前自动提亮深色背景上的术语金色。
- 提示显示期间再次调用会刷新文案 + 重置停留时间，不重播淡入。

### 通用悬停提示（HoverTipHelper / HoverTipPanel）

控件悬停时显示的名称、描述和关联牌预览统一走 HoverTip。固定文案、动态文案和悬停生命周期见 [通用悬停提示](HoverTip.md)。

### 生命周期

```
首次 Show<T>() → OnOpen
Hide(panel)    → OnHide
再次 Show<T>() → OnShow
Close(panel)   → OnClose（销毁）
```

### 面板注册与显示

1. 面板注册在 `UIConfig.RegisterAll()`：`Register<MainPanel>("MainPanel", E_UILayerEnum.Normal);`
   - 路径自动拼 `Prefab/UI/` 前缀。通过 Unity CLI 将面板预制体保存到 `Resources/Prefab/UI/`。
2. 显示：

```csharp
UIManager.Instance.ShowAsync<MainPanel>(panel => { ... });
UIManager.Instance.Hide(panel);   // 隐藏（保留缓存）
UIManager.Instance.Close(panel);  // 关闭（销毁）
```

### UIBinder 控件绑定

通过 Unity CLI 在面板、模组或列表项预制体的根节点挂载 `UIBinder`，按前缀命名子物体，调用 `UIBinder.Refresh()` 并保存绑定。用 **Export Code** 生成 `.gen.cs`。

| GameObject 前缀 | 绑定类型 | 示例 |
|-----------------|---------|------|
| `btn_` | `Button` | `btn_Start` → `btnStart` |
| `txt_` | `TMP_Text` | `txt_Title` → `txtTitle` |
| `img_` | `Image` | `img_Icon` → `imgIcon` |
| `mod_` | `BaseModule` 子类 | `mod_Button` → `modButton` |
| `tog_` | `Toggle` | `tog_Mute` → `togMute` |
| `sld_` | `Slider` | `sld_Volume` → `sldVolume` |
| `list_` | `ScrollList` | `list_Shop` → `listShop` |
| `ipt_` | `TMP_InputField` | `ipt_Name` → `iptName` |
| `drp_` | `TMP_Dropdown` | `drp_Language` → `drpLanguage` |

- 导出后生成 `XxxPanel.gen.cs`，内含 `comps` 字段和 `CompsData` 类（继承 `CompsDataBase`）。
- 控件名保持唯一。通过 Unity CLI 修改子物体名称后，重新刷新绑定并导出代码。
- 业务代码用 `comps.xxx` 访问控件。

### UI 模组（复用 UI 组合）

1. 写类 `public class ButtonModule : BaseModule { }`，重写 `OnBind()`/`OnUnBind()`（抽象，必须实现）。
2. 通过 Unity CLI 在模组预制体根节点挂载 `ButtonModule` 和 `UIBinder`，子控件按前缀命名。
3. 通过 Unity CLI 在面板预制体中将该物体命名为 `mod_Button`。导出后面板 `comps.modButton` 类型是 `ButtonModule`。

```csharp
// 访问模组内控件
comps.modButton.comps.txtLabel.text = "开始";
```

### 滚动列表（Framework/UI/ScrollList/）

- `ScrollList` 挂 Scroll View 上，`BaseListItem` 是 Cell 基类（OnActivate/OnRecycle 抽象）。
- 通过 Unity CLI 在 Cell 预制体上挂载子类（`XxxItem : BaseListItem`）和 `UIBinder`。

```csharp
comps.listShop.OnItemRender = (index, item) =>
{
    var cell = item as ShopItem;
    cell.comps.txtName.text = dataList[index].Name;
};
comps.listShop.ItemCount = dataList.Count;   // 设值触发刷新
comps.listShop.ScrollTo(10);
```

- ScrollRect 配置：Horizontal 取消勾选、Vertical 勾选；Content 锚点 Top-Stretch、Pivot(0.5,1)；Item 锚点 Top-Left(0,1)、Pivot(0,1)（多列）。

---

## 配表系统

新增或修改界面、提示和玩法描述时，先按[多语言文案与术语](LanguageConfig.md)核对 ID、中英文、占位符和金色标记。

### Excel → JSON + C# 类

- Excel 放项目根 `Config/Excel/`，`.xlsx` 格式。
- 格式约定（行）：
  - 第1行：字段名（空字段名的列为注释列，跳过）
  - 第2行：类型（`int` / `string` / `float` / `bool`）
  - 第3行：注释
  - 第4行起：数据
- 主键字段名固定为 `Id`，类型用 `string`（支持带前导零的 id）。
- **列表字段**：第2行写 `list<int>` / `list<string>`，单元格值写成 `[值1;值2;值3]`；
  支持嵌套 `list<list<int>>` → `[[1;2];[3;4]]`（只按最外层的 `;` 切分）。
  外层方括号必填，元素用英文分号 `;` 分隔。空项会被跳过，空的嵌套列表写 `[]`。
  前提约定：字符串元素里不含 `[` `]`，所以方括号直接当结构符号用，不需要转义。
  导出后字段类型是 `List<T>`，JSON 是数组，JsonUtility 直接能读。
- **整数向量字段**在第2行写 `vector2Int` 或 `vector3Int`，大小写均可。单元格分别填写 `[1;2]` 和 `[1;2;3]`，按 `x`、`y`、`z` 的顺序填写。方括号必填，分量用英文分号 `;` 分隔。
  导出后字段类型为 Unity 的 `Vector2Int` 或 `Vector3Int`，也可以使用 `list<vector2Int>`（如 `[[1;2];[3;4]]`）。向量单元格留空时使用零向量。列表或向量格式错误时，导出器会报告单元格位置。向量必须填写相应数量的 32 位整数分量。
- Unity 菜单 `Tools/Export All Configs` 生成：
  - `Assets/Resources/Config/Xxx.json`
  - `Assets/Scripts/Config/Xxx.cs`（数据类，自动生成，勿手动改）
- ⚠️ Excel 里的**空单元格会被整个省略**，导出的 JSON 就会缺这个字段（JsonUtility 读出来是 `null`，`List` 字段直接 NRE）。
  导出器已统一补齐缺失列（`FillMissingValues`），所以列表字段永远是空列表而不是 null。

### 运行时读取（ConfigHelper）

```csharp
ConfigHelper.LoadAll(); // 可选：启动时调用一次

var card = ConfigHelper.Get<CardConfig>("0100001"); // 按 string 主键查
var all = ConfigHelper.GetAll<CardConfig>(); // 拿全部

// 首次 Get/GetAll 会按类型名自动懒加载 Resources/Config/{TypeName}.json
```

---

## 开发新业务模块的步骤

1. **数据**放在对应业务目录，继承 `StoreBase<XxxStore>`。
2. **逻辑**放在对应业务目录，继承 `ManagerBase<XxxManager>`。
3. **工具**：按需加 `Assets/Scripts/Helper/XxxHelper.cs`（static）。
4. **登记**：纸牌业务在 `CardGameModule` 编排 Init/Dispose，通用框架服务走 `FrameworkEntry`。
5. **UI**用 `NormalPanel` 或 `PopupPanel`，在 `UIConfig` 注册。通过 Unity CLI 设置面板预制体上的 `UIBinder` 绑定。
6. **玩法随机**按[整局种子接入指南](RunSeed.md)选择独立用途、传递随机源并验证复现。涉及策略或奖励的随机结果都要接入。

---

## 新增框架模块（计时器、动画等）

在 `Assets/Scripts/Framework/` 下新建文件夹（如 `Timer/`），沿用约定：
- 数据层 `XxxStore : StoreBase`，逻辑层 `XxxManager : ManagerBase`。
- 新增后**更新本指南**，在「模块速查」加一节。
