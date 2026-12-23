using Framework;
using Framework.Audio;
using Framework.UI;
using UnityEngine;

/// <summary>
/// 主菜单场景入口 —— 挂载在 BeginPanelScene 的 GameObject 上
///
/// 框架（FrameworkEntry）在启动场景 Main 初始化完毕后常驻，
/// 本场景每次进入只需要打开开始界面；返回主菜单时也会重新执行这里。
/// </summary>
public class GameEntry : MonoBehaviour
{
    private SceneController _sceneController;

    private void Start()
    {
        _sceneController = SceneController.Instance;
        _sceneController.OnBeforeLoad += StopBeginBgm;
        InitGame();
    }

    private void OnDestroy()
    {
        if (_sceneController != null)
            _sceneController.OnBeforeLoad -= StopBeginBgm;
    }

    private void StopBeginBgm() => BgmManager.Instance.Stop();

    private void InitGame()
    {
        Debug.Log("[GameEntry] 游戏业务初始化开始...");

        // ===== 1. 打开开始界面 =====
        UIManager.Instance.ShowAsync<BeginPanel>(panel =>
        {
            if (panel != null)
                //BgmManager.Instance.Play("BeginBGM");

            // 内容就绪：告知场景控制器可以淡出黑屏遮罩
            _sceneController.NotifySceneReady();
        });

        // ===== 2. 编辑器和测试包：控制台入口 =====
#if UNITY_EDITOR || SPIDERCARD_TEST_BUILD
        ConsoleEntryPanel.ShowEntry();
#endif

        Debug.Log("[GameEntry] 游戏业务初始化完成");
    }
}
