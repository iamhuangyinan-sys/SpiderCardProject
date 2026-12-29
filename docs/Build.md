# 项目打包

Unity 菜单选择 **Tools → 项目打包**，填写版本号并选择包类型后点击 **开始打包**。
窗口默认读取当前打包信息，构建平台固定为 Windows 64 位。

项目默认图标和 Standalone 的 16 至 1024 像素图标共用 [appIcon.png](../Assets/ArtRes/appIcon.png)。更换图片时保留原有 `.meta`，重新导入后在 Player Settings 检查各尺寸。已生成的可执行文件需重新构建才会更新图标。

**正式包**是默认选项，控制台入口、命令和调试方法不编入 Player。**测试包**启用控制台，两种包均使用普通 Windows 构建选项和正常的发牌流程。控制台预制体仍在 `Resources`，测试包继续用现有的 UI 加载流程。

`SPIDERCARD_TEST_BUILD` 由工具在测试包构建时注入。请勿在 Player Settings 或 Build Profile 中全局添加。每次构建的包类型会记录在 `Build.log`。

## 输出目录

输出根目录固定为 `F:\Workspace\Build`，可执行文件为 `SpiderCard.exe`。
例如填写 `0.3.0`，正式包输出到 `F:\Workspace\Build\0.3.0`，测试包输出到 `F:\Workspace\Build\0.3.0-test`。
如果同名文件或目录已存在，在目录名后追加 `.1`、`.2` 等，使用第一个空闲名称。
后缀只用于目录去重，JSON、游戏界面和 Unity 项目版本仍为填写的 `0.3.0`。

## 打包信息

`Assets/Resources/BuildInfo.json` 是游戏显示版本的来源：

```json
{
  "version": "0.3.0"
}
```

`BuildInfoHelper` 统一读取该资源；开始界面打开、重新显示时刷新版本文字。
打包成功后，JSON 和 `PlayerSettings.bundleVersion` 保留本次填写的版本，需随项目一起提交。

## 执行顺序

1. 校验版本号、Editor 状态、Windows 构建模块、当前平台、场景和版本文件。
2. 提示保存修改过的场景；取消保存则终止，不修改版本。
3. 检查输出目录可写，并通过根目录的 `.spidercard-build.lock` 阻止工具并发构建；构建结束后自动删除锁文件，失败或取消时也会清理。
4. 确定空闲的版本目录，备份旧版本信息。
5. 写入并同步导入 JSON，更新并保存 Unity 项目版本。
6. 创建本次输出目录，按 Build Settings 中启用的场景及其顺序执行构建。
7. 检查 BuildReport 和可执行文件，成功后显示输出目录。

构建过程中禁止重复点击。运行模式、脚本编译和资源导入期间不能开始构建。
当前平台需在 **File → Build Profiles** 中切换到 Windows 64 位。

## 失败处理

修改版本后的可捕获失败或取消会恢复原 JSON 内容及 Unity 项目版本。
已创建的产物目录保留 `BUILD_FAILED.txt` 和 `Build.log`，以后构建会避开该目录。
成功构建也会保存 `Build.log`。若磁盘本身不可写，错误会显示在 Console 中。
Editor 被强制终止或操作系统崩溃时无法执行回滚，应检查项目版本和残留输出目录。

当前工具直接调用 Unity Editor 构建 API，不依赖 Unity CLI 或 Pipeline 包。

## 全屏画面模糊排查

Windows 上，同一公司名和产品名的 Unity 包共用显示设置。只改输出目录或 exe 名称无法隔离分辨率。需要以低分辨率启动做自动化测试时，建议在独立项目副本中为测试包使用单独的公司名和产品名。

如果整个画面连同文字一起模糊，可检查 `Player.log` 中的 `[Display]` 记录。以全屏启动或在设置里切回全屏时，游戏会将不匹配的渲染尺寸校正为当前显示器的桌面尺寸。
