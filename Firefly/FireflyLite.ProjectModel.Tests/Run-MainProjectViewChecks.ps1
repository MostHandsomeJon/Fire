# J10.4：正式主界面库中的普通工程区域验收。
# 只构建界面库及其 Model/UI 项目引用，不启动 Shell 或执行设备测试。
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$VsTest,
    [string]$ResultsDirectory = 'main-project-view-results'
)

$ErrorActionPreference = 'Stop'
$firefly = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$testDir = Join-Path $firefly 'FireflyLite.Tests'
$original = Join-Path $testDir 'FireflyLite.Tests.csproj'
$mainProject = Join-Path $firefly 'FireflyLite.Application.Main\FireflyLite.Application.Main.csproj'
$runner = (Get-Item -LiteralPath $VsTest).FullName
$root = (New-Item -ItemType Directory -Force -Path $ResultsDirectory).FullName
$run = (New-Item -ItemType Directory -Path (Join-Path $root ([Guid]::NewGuid().ToString('N')))).FullName
$trx = Join-Path $run 'main-project-view.trx'
$temporary = Join-Path $testDir ('MainProjectView.' + [Guid]::NewGuid().ToString('N') + '.csproj')

# 1、仅选择已审核的普通工程主界面测试，核对每一个测试身份。
$classes = @('MainProjectViewTests')
$includes = @($classes | ForEach-Object { "ObjectProperties\$_.cs" })
$expected = @()
foreach ($class in $classes) {
    $source = Get-Content -LiteralPath (Join-Path $testDir "ObjectProperties\$class.cs") -Raw
    $methods = [regex]::Matches($source, '\[TestMethod\]\s*public\s+void\s+(\w+)\s*\(')
    if ($methods.Count -eq 0 -or $methods.Count -ne [regex]::Matches($source, '\[TestMethod\]').Count) {
        throw "Test declarations differ from supported baseline: $class"
    }
    foreach ($method in $methods) {
        $expected += "FireflyLite.Tests.ObjectProperties.$class.$($method.Groups[1].Value)"
    }
    Write-Host "Main project view expected class: $class / $($methods.Count)"
}
if (@($expected | Sort-Object -Unique).Count -ne $expected.Count) { throw 'Duplicate test identity.' }
# 固定审核范围，新增方法须先确认仍是普通离线文档及界面测试。
$reviewed = @(
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_InitialEmptySummary',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_ChoicesPreservePathIdentityAndSilentRefresh',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_ChoicePlaceholderAndExpandedDropDown',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_SummaryDoesNotClearChoices',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_SummaryPresentationRetainsFullTextAndPath',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_SharedPageThemeAndSectionTitle',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_SideSplitLogicalWidthAndDpiBounds',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_ActualSideLayoutResizePreservesThemeAndState',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_ShortViewportRetainsScrollableCameraArea',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_OfflineCameraPreviewSurvivesResize',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_DisposedPreviewRejectsLateFrames',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_EqualActionLayoutAndCompactText',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_FormalSummaryNamePathAndMissingValues',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_StatusFeedbackAndActionAvailability',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_RealEditorSaveRefreshesMainView',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_RealEditorCancelAndDiscardSelection',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_OfflineOwnerCloseCancelPreservesFormalDraft',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_OfflineOwnerCloseCancelPreservesNewCandidate',
    'FireflyLite.Tests.ObjectProperties.MainProjectViewTests.MainProject_ArchiveFailureSaveAsAndIndexRestart'
)
if ($expected.Count -ne $reviewed.Count -or (Compare-Object $reviewed $expected)) { throw 'Main project view test allowlist changed; review required.' }
Write-Host "Main project view expected tests: $($expected.Count)"

# 2、从正式测试项目派生一次性构建清单，避免与工程、设备等无关测试的依赖混用。
#    保留真实项目引用、编译器选项、测试适配器和引用版本，不复制或替换生产源码。
[xml]$project = Get-Content -LiteralPath $original -Raw
$compile = @($project.SelectNodes("//*[local-name()='Compile']"))
foreach ($item in $compile) {
    if ($item.GetAttribute('Include') -notin $includes) { [void]$item.ParentNode.RemoveChild($item) }
}
$kept = @($project.SelectNodes("//*[local-name()='Compile']") | ForEach-Object { $_.GetAttribute('Include') })
if ($kept.Count -ne $includes.Count -or (Compare-Object $includes $kept)) {
    throw 'Selected test files are not registered exactly once in the formal test project.'
}
$allowedProjects = @('..\FireflyLite.Application.UI\FireflyLite.Application.UI.csproj', '..\FireflyLite.Model\FireflyLite.Model.csproj', '..\FireflyLite.Application.Main\FireflyLite.Application.Main.csproj', '..\FireflyLite.Application.ProjectEditor\FireflyLite.Application.ProjectEditor.csproj')
foreach ($item in @($project.SelectNodes("//*[local-name()='ProjectReference']"))) {
    if ($item.GetAttribute('Include') -notin $allowedProjects) { [void]$item.ParentNode.RemoveChild($item) }
}
$refs = @($project.SelectNodes("//*[local-name()='ProjectReference']") | ForEach-Object { $_.GetAttribute('Include') })
if ($refs.Count -ne 4 -or (Compare-Object $allowedProjects $refs)) { throw 'Required production project references missing.' }
foreach ($item in $project.SelectNodes("//*[local-name()='OutputPath']")) { $item.InnerText = 'bin\main-project-view\x64\Release\' }
foreach ($item in $project.SelectNodes("//*[local-name()='ProjectGuid']")) { $item.InnerText = '{' + [Guid]::NewGuid().ToString().ToUpperInvariant() + '}' }
# 仅派生项目使用独立中间目录，避免污染正式项目原有 obj。
$group = $project.CreateElement('PropertyGroup', $project.DocumentElement.NamespaceURI)
$intermediate = $project.CreateElement('BaseIntermediateOutputPath', $project.DocumentElement.NamespaceURI)
$intermediate.InnerText = 'obj\main-project-view\'
[void]$group.AppendChild($intermediate)
[void]$project.DocumentElement.InsertBefore($group, $project.DocumentElement.FirstChild)

try {
    # 3、分别构建正式主界面库的 Debug 和 Release，不修改正式项目源码。
    foreach ($configuration in @('Debug', 'Release')) {
        & msbuild $mainProject /t:Rebuild "/p:Configuration=$configuration" /p:Platform=x64 /nologo
        if ($LASTEXITCODE -ne 0) { throw "Formal main view $configuration build failed." }
        $built = Join-Path $firefly "FireflyLite.Application.Main\bin\x64\$configuration\FireflyLite.Application.Main.dll"
        if (-not (Test-Path -LiteralPath $built -PathType Leaf)) { throw "Formal main view $configuration DLL missing." }
        Write-Host "Formal main view $configuration SHA256: $((Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash)"
    }
    $project.Save($temporary)
    & msbuild $temporary /t:Build /p:Configuration=Release /p:Platform=x64 /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Selected main view test build failed.' }
    $assembly = (Get-Item -LiteralPath (Join-Path $testDir 'bin\main-project-view\x64\Release\FireflyLite.Tests.dll')).FullName
    # 核对真实主界面库、公共控件及模型程序集，避免派生测试项目使用旧 DLL。
    foreach ($name in @('FireflyLite.Application.Main','FireflyLite.Application.ProjectEditor','FireflyLite.Application.UI','FireflyLite.Model')) {
        $formal = Join-Path $firefly "$name\bin\x64\Release\$name.dll"
        $copied = Join-Path ([IO.Path]::GetDirectoryName($assembly)) "$name.dll"
        $hash = (Get-FileHash -LiteralPath $formal -Algorithm SHA256).Hash
        if ((Get-FileHash -LiteralPath $copied -Algorithm SHA256).Hash -ne $hash) { throw "Formal assembly mismatch: $name" }
        Write-Host "Verified assembly $name SHA256: $hash"
    }

    # 4、执行一次性测试程序集并保留 TRX；逐个核对测试标识与通过状态。
    & $runner $assembly '/Platform:x64' "/ResultsDirectory:$run" '/Logger:trx;LogFileName=main-project-view.trx'
    $exitCode = $LASTEXITCODE
    if (-not (Test-Path -LiteralPath $trx -PathType Leaf)) { throw "TRX missing; VSTest exit code: $exitCode" }
    [xml]$report = Get-Content -LiteralPath $trx -Raw
    $definitions = @{}
    foreach ($definition in $report.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']")) {
        $method = $definition.SelectSingleNode("*[local-name()='TestMethod']")
        $key = $definition.GetAttribute('id')
        if ($null -eq $method -or $definitions.ContainsKey($key)) { throw 'Invalid test definition.' }
        $definitions[$key] = ($method.GetAttribute('className') -split ',')[0].Trim() + '.' + $method.GetAttribute('name')
    }
    $actual = @()
    $failed = @()
    foreach ($result in $report.SelectNodes("//*[local-name()='Results']/*[local-name()='UnitTestResult']")) {
        $id = $result.GetAttribute('testId')
        if (-not $definitions.ContainsKey($id)) { throw 'Unknown test result identity.' }
        $name = $definitions[$id]
        $actual += $name
        if ($result.GetAttribute('outcome') -ne 'Passed') { $failed += "$name : $($result.GetAttribute('outcome'))" }
    }
    $diff = @(Compare-Object -ReferenceObject $expected -DifferenceObject $actual)
    if ($actual.Count -ne $expected.Count -or @($actual | Sort-Object -Unique).Count -ne $actual.Count -or $diff.Count -ne 0) {
        $diff | Format-Table | Out-String | Write-Host
        throw "Main project view execution mismatch. Expected $($expected.Count), actual $($actual.Count)."
    }
    if ($exitCode -ne 0 -or $failed.Count -ne 0) {
        $failed | ForEach-Object { Write-Host $_ }
        throw "Main project view regression failed; VSTest exit code: $exitCode"
    }
    Write-Host "Main project view regression passed: $($actual.Count) / $($expected.Count)"
}
finally {
    # 仅清理本次生成的临时项目；不修改原测试项目或生产项目。
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
}
