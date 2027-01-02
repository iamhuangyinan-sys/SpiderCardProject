#requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateNotNullOrEmpty()][string[]]$Command = @(),
    [string[]]$Expect,
    [switch]$Capture,
    [switch]$LeaveForReview,
    [switch]$WaxedGlovesDemo,
    [switch]$BridgeClaspDemo,
    [switch]$SequenceRewardsDemo,
    [switch]$CheckSequenceRewards,
    [switch]$RankRelicsDemo,
    [switch]$CheckRankRelics,
    [switch]$FreePlaceDemo,
    [switch]$CheckFreePlace,
    [switch]$RelicShopDemo,
    [switch]$CheckRelicShop,
    [switch]$PileFlightDemo,
    [switch]$CheckPileFlights,
    [switch]$PocketDemo,
    [switch]$CheckPocket,
    [switch]$CheckRunSeed,
    [ValidateRange(15,300)][int]$TimeoutSeconds = 90
)
$ErrorActionPreference = 'Stop'
if ($CheckPileFlights) {
    if ($LeaveForReview) { throw '牌堆动画自测会过关，留场请单独用 -PileFlightDemo。' }
    $PileFlightDemo = $true
}
if ($CheckPocket) {
    if ($LeaveForReview) { throw '牌包自测会移动多张牌，留场请单独用 -PocketDemo。' }
    $PocketDemo = $true
}
if (!$CheckRunSeed -and !$PileFlightDemo -and !$PocketDemo -and !$Command) { throw '请指定 -Command 或使用内置测试场景。' }
if ($CheckRunSeed -and ($Command -or $LeaveForReview)) { throw '种子回归使用独立牌局，不能同时执行命令或留场。' }
if ($PileFlightDemo -and ($Command -match '^\s*(skip|goto)\b')) { throw '牌堆动画必须在打牌关中测试。' }
if ($PocketDemo -and ($Command -match '^\s*(skip|goto)\b')) { throw '牌包演示必须在打牌关中测试。' }
if ($CheckRelicShop) {
    if ($LeaveForReview) { throw '商店自测会购买并离店，留场请单独用 -RelicShopDemo。' }
    $RelicShopDemo = $true
}
if ($CheckFreePlace) {
    if ($LeaveForReview) { throw '自测会使用层数，留场请单独用 -FreePlaceDemo。' }
    $FreePlaceDemo = $true
}
if ($CheckSequenceRewards) {
    if ($LeaveForReview) { throw '接龙自测会通关，留场请单独使用 -SequenceRewardsDemo。' }
    $SequenceRewardsDemo = $true
}
if ($CheckRankRelics) {
    if ($LeaveForReview) { throw '点数遗物自测会移动牌，留场请单独使用 -RankRelicsDemo。' }
    $RankRelicsDemo = $true
}
if (([int]$WaxedGlovesDemo.IsPresent + [int]$BridgeClaspDemo.IsPresent +
     [int]$SequenceRewardsDemo.IsPresent + [int]$RankRelicsDemo.IsPresent + [int]$FreePlaceDemo.IsPresent +
     [int]$RelicShopDemo.IsPresent + [int]$PileFlightDemo.IsPresent + [int]$CheckRunSeed.IsPresent +
     [int]$PocketDemo.IsPresent) -gt 1) {
    throw '一次只能使用一种验收场景。'
}
if ($Expect -and $Expect.Count -ne $Command.Count) { throw '每条命令各给一个 -Expect 前缀，或整个省略。' }
if (!$Expect) { $Expect = @('已') * $Command.Count }
$project = (Resolve-Path "$PSScriptRoot/../../../..").Path
$token = [guid]::NewGuid().ToString('N')
$dir = Join-Path $project "Temp/ConsoleTest-$token"
$session = 'SpiderCard.ConsoleTest'
$deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)

function Invoke-UnityProbe([string]$Code) {
    $reply = & unity command --project-path $project --result-only script eval --code $Code
    if ($LASTEXITCODE -ne 0) { throw "Unity CLI 调用失败 $reply" }
    $reply | Out-String | ConvertFrom-Json
}

function Wait-UnityState([string]$Condition) {
    # 进入或退出播放模式时 Unity 会重载脚本域，仅读取状态可以重试。
    $last = ''
    do {
        Start-Sleep -Milliseconds 400
        try {
            $probe = Invoke-UnityProbe "return new { ready = ($Condition) };"
            if ($probe.ready) { return }
        } catch { $last = $_.Exception.Message }
    } while ([DateTime]::UtcNow -lt $deadline)
    throw "等待 Unity 超时 $Condition $last"
}

function Get-RunFingerprint {
    if (Test-Path -LiteralPath $savePath) { return (Get-FileHash -LiteralPath $savePath -Algorithm SHA256).Hash }
    return 'absent'
}

function Stop-ConsoleTestSession {
    $stop = Invoke-UnityProbe @"
bool owned = $owns;
if (owned) {
    UnityEditor.SessionState.EraseString("$session");
    if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) UnityEditor.EditorApplication.ExitPlaymode();
}
return new { stopped = owned };
"@
    if ($stop.stopped) {
        $deadline = [DateTime]::UtcNow.AddSeconds(45)
        Wait-UnityState '!UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode && !UnityEngine.Application.isPlaying'
    }
    if ($start.started -or $stop.stopped) {
        if ((Get-RunFingerprint) -ne $before) { throw '本机 run_data.json 发生变化，需检查存档隔离。' }
        if (!$stop.stopped) { throw '测试播放会话被中断，本机整局存档未变。已保留当前编辑器状态。' }
        Write-Output '已返回编辑模式，本机整局存档未变。'
    }
}

& unity status --project-path $project | Out-Host
if ($LASTEXITCODE -ne 0) { throw '无法连接当前项目。' }
$info = Invoke-UnityProbe 'return new { root = UnityEngine.Application.persistentDataPath, scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name };'
if ($info.scene -ne 'Main') { throw "当前场景为 $($info.scene)，请在项目 Main 场景的编辑模式运行。" }
$savePath = Join-Path $info.root 'Saves/run_data.json'
$before = Get-RunFingerprint
New-Item -ItemType Directory -Path $dir | Out-Null
@{ commands = $Command; expect = $Expect; capture = ($Capture -or $LeaveForReview)
   checkRunSeed = $CheckRunSeed.IsPresent
   waxedGlovesDemo = $WaxedGlovesDemo.IsPresent; bridgeClaspDemo = $BridgeClaspDemo.IsPresent
   rankRelicsDemo = $RankRelicsDemo.IsPresent; checkRankRelics = $CheckRankRelics.IsPresent
   freePlaceDemo = $FreePlaceDemo.IsPresent; checkFreePlace = $CheckFreePlace.IsPresent
   relicShopDemo = $RelicShopDemo.IsPresent; checkRelicShop = $CheckRelicShop.IsPresent
   pileFlightDemo = $PileFlightDemo.IsPresent; checkPileFlights = $CheckPileFlights.IsPresent
   pocketDemo = $PocketDemo.IsPresent; checkPocket = $CheckPocket.IsPresent
   sequenceRewardsDemo = $SequenceRewardsDemo.IsPresent; checkSequenceRewards = $CheckSequenceRewards.IsPresent } |
    ConvertTo-Json | Set-Content -LiteralPath "$dir/request.json" -Encoding utf8NoBOM

$owns = "UnityEditor.SessionState.GetString(`"$session`", `"`") == `"$token`""
$start = $null
$handedOff = $false
try {
    $start = Invoke-UnityProbe @"
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
bool ok = scene.name == "Main" && !scene.isDirty && UnityEngine.SceneManagement.SceneManager.sceneCount == 1 &&
    !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode && !UnityEditor.EditorApplication.isCompiling &&
    !UnityEditor.EditorApplication.isUpdating && !UnityEditor.EditorUtility.scriptCompilationFailed;
if (ok) {
    UnityEditor.SessionState.SetString("$session", "$token");
    UnityEditor.EditorApplication.EnterPlaymode();
}
return new { started = ok };
"@
    if (!$start.started) { throw '编辑器忙、场景有未保存内容或编译失败，未启动测试。' }
    Wait-UnityState "$owns && UnityEngine.Application.isPlaying && !UnityEditor.EditorApplication.isCompiling"
    $run = & unity command --project-path $project --result-only script run --file "$PSScriptRoot/SpiderConsoleTest.cs" --entry SpiderConsoleTest.Run
    if ($LASTEXITCODE -ne 0) { throw "自测脚本未运行 $run" }
    $report = Join-Path $dir 'result.json'
    while (!(Test-Path -LiteralPath $report)) {
        if ([DateTime]::UtcNow -gt $deadline) { throw "自测超时 $dir $run" }
        Start-Sleep -Milliseconds 250
    }
    $result = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
    $result | ConvertTo-Json -Depth 6 | Out-Host
    if (!$result.passed) { throw "命令自测失败 $($result.error)" }
    Write-Output "自测目录 $dir"
    if ($LeaveForReview) {
        # 结果写出后可能已经切场、暂停或被手动结束。只交付仍属于本次测试的可操作场景。
        $review = Invoke-UnityProbe @"
string page = null;
if ($owns && UnityEngine.Application.isPlaying && !UnityEditor.EditorApplication.isPaused &&
    !UnityEditor.EditorApplication.isCompiling && CardGameEntry.IsInCardScene &&
    RunManager.Instance.HasStarted && !Framework.SceneController.Instance.IsLoading) {
    var ui = Framework.UI.UIManager.Instance;
    if (CardGameModule.Instance.CanCardInput) page = "牌桌";
    else if (ui.IsOpen<ShopPanel>()) page = "商店";
    else if (ui.IsOpen<LittleShopPanel>()) page = "小商店";
    else if (ui.IsOpen<AddSuitPanel>()) page = "添加花色";
    else if (ui.IsOpen<LevelPanel>()) page = "选关";
}
return new { page };
"@
        if (!$review.page) { throw '当前测试局未就绪，无法留场验收。' }
        if (!(Test-Path -LiteralPath "$dir/run_data.json") -or (Get-RunFingerprint) -ne $before) {
            throw '存档隔离检查失败，无法留场验收。'
        }
        @{ page = $review.page; originalRunFingerprint = $before } |
            ConvertTo-Json | Set-Content -LiteralPath "$dir/review.json" -Encoding utf8NoBOM
        $handedOff = $true
        Write-Output "已保留隔离测试局，当前在$($review.page)。交接时本机整局存档未变，验收完停止 Unity 播放即可。"
    }
} finally {
    if (!$handedOff) { Stop-ConsoleTestSession }
}
