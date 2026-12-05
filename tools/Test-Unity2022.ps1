# 開発用プロジェクトは Unity 6 なので、Unity 2022.3 は一時プロジェクトを作って確かめる
param(
    [string]$EditorVersion = "2022.3.62f3",
    [string]$InputSystemVersion = "1.14.0",
    # Project Settings の Create EventSystem
    [bool]$IsCreatingEventSystem = $true
)

$ErrorActionPreference = "Stop"
$repositoryPath = Split-Path $PSScriptRoot -Parent
# 中身を消して作り直すので、場所は引数にしない
$projectPath = Join-Path $env:TEMP "UitkImgui-Unity2022"

# Library は残して、2 回目からの import を省く
foreach ($directory in "Assets", "Packages", "ProjectSettings") {
    $path = Join-Path $projectPath $directory
    if (Test-Path $path) {
        Remove-Item $path -Recurse -Force
    }
    New-Item -ItemType Directory -Force $path | Out-Null
}

Copy-Item (Join-Path $repositoryPath "Packages\tech.cifer.uitkimgui") (Join-Path $projectPath "Packages") -Recurse
# batch mode では、テストの前に自動割り当てが走る保証がないので、project-wide actions はコピーする
Copy-Item (Join-Path $repositoryPath "Assets\InputSystem_Actions.inputactions*") (Join-Path $projectPath "Assets")
Copy-Item (Join-Path $repositoryPath "ProjectSettings\EditorBuildSettings.asset") (Join-Path $projectPath "ProjectSettings")

# リポジトリの manifest.json には Unity 6 にしかない module があるので、テストに要るものだけを並べる
$repositoryManifest = Get-Content (Join-Path $repositoryPath "Packages\manifest.json") -Raw | ConvertFrom-Json
$manifest = [ordered]@{
    dependencies = [ordered]@{
        "com.cysharp.r3" = "1.3.1"
        "org.nuget.r3" = "1.3.1"
        "com.unity.inputsystem" = $InputSystemVersion
        "com.unity.test-framework" = "1.1.33"
        "com.unity.ugui" = "1.0.0"
        "com.unity.modules.animation" = "1.0.0"
        "com.unity.modules.imageconversion" = "1.0.0"
        "com.unity.modules.imgui" = "1.0.0"
        "com.unity.modules.jsonserialize" = "1.0.0"
        "com.unity.modules.screencapture" = "1.0.0"
        "com.unity.modules.ui" = "1.0.0"
        "com.unity.modules.uielements" = "1.0.0"
    }
    scopedRegistries = $repositoryManifest.scopedRegistries
}
$projectSettings = @"
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  activeInputHandler: 1
"@
if (-not $IsCreatingEventSystem) {
    # serializedVersion がないと、古い形式とみなされて、scriptingDefineSymbols が読まれない
    $projectSettings += "`n  serializedVersion: 26`n  scriptingDefineSymbols:`n    Standalone: UITKIMGUI_DISABLE_AUTO_EVENT_SYSTEM"
}
# Unity は BOM 付きの manifest.json を読めないので、WriteAllText (BOM なし) で書く
[IO.File]::WriteAllText((Join-Path $projectPath "Packages\manifest.json"), (ConvertTo-Json $manifest -Depth 5))
[IO.File]::WriteAllText((Join-Path $projectPath "ProjectSettings\ProjectSettings.asset"), $projectSettings)
[IO.File]::WriteAllText((Join-Path $projectPath "ProjectSettings\ProjectVersion.txt"), "m_EditorVersion: $EditorVersion`n")

$hasFailure = $false
foreach ($mode in "EditMode", "PlayMode") {
    $reportPath = Join-Path $projectPath "$mode.xml"
    if (Test-Path $reportPath) {
        Remove-Item $reportPath
    }
    unity test $projectPath --editor-version $EditorVersion --mode $mode --output $reportPath --non-interactive --timeout 900
    if ($LASTEXITCODE -ne 0) {
        $hasFailure = $true
    }
    if (Test-Path $reportPath) {
        [xml]$report = Get-Content $reportPath -Raw -Encoding UTF8
        $run = $report.'test-run'
        Write-Output "$mode : passed $($run.passed) / total $($run.total), failed $($run.failed)"
        foreach ($case in $report.SelectNodes("//test-case[@result='Failed']")) {
            Write-Output "  $($case.fullname)"
            Write-Output "    $($case.failure.message.InnerText)"
        }
    }
}

Write-Output "project: $projectPath"
if ($hasFailure) {
    exit 1
}
