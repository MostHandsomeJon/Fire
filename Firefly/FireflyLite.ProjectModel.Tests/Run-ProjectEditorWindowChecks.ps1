# J10.1：正式普通工程编辑窗程序集与限定离线窗体测试。
# 只编译编辑窗口及声明的离线依赖，不启动主程序，不执行设备、采集或加工测试。
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$VsTest,
    [string]$ResultsDirectory = 'project-editor-window-results'
)

$ErrorActionPreference = 'Stop'
$firefly = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$testDir = Join-Path $firefly 'FireflyLite.Tests'
$original = Join-Path $testDir 'FireflyLite.Tests.csproj'
$editorProject = Join-Path $firefly 'FireflyLite.Application.ProjectEditor\FireflyLite.Application.ProjectEditor.csproj'
$runner = (Get-Item -LiteralPath $VsTest).FullName
$root = (New-Item -ItemType Directory -Force -Path $ResultsDirectory).FullName
$run = (New-Item -ItemType Directory -Path (Join-Path $root ([Guid]::NewGuid().ToString('N')))).FullName
$trx = Join-Path $run 'project-editor-window.trx'
$temporary = Join-Path $testDir ('ProjectEditorWindow.' + [Guid]::NewGuid().ToString('N') + '.csproj')

# 1、仅选择已审核的普通工程编辑窗测试，核对每一个测试身份。
$classes = @('ProjectEditorIntegrationTests')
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
    Write-Host "Project editor window expected class: $class / $($methods.Count)"
}
if (@($expected | Sort-Object -Unique).Count -ne $expected.Count) { throw 'Duplicate test identity.' }
# 固定审核范围，新增方法须先确认仍是普通离线文档及界面测试。
$reviewed = @(
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_SessionWindowLoadsAndAppliesFormalObjects',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_SessionWindowDisposalKeepsFormalDocument',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_WorkspaceDisplaySettingsSaveAndReopen',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_WorkspaceDisplaySettingsDiscardKeepsDocument',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ProjectInfoInputsAndSaveRoundTrip',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_WorkpieceDescriptionInputsRoundTrip',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_SaveAndContinuePreservesViewAndNewBaseline',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_InitialLayoutAndSession',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_UsesSharedWindowAndDesignerControls',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_SessionLayoutResizeKeepsThreeColumns',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_RenderOfflineReviewEvidence',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_InfoTabsUseThemeAndKeepInputsReachable',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CompactInformationUsesSharedSectionsAndScroll',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ResponsiveColumnsPrioritizeCanvasAndRetainDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ResizeGripsPreserveIndependentWidthsAndDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_InformationFeedbackPreservesNullableDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_SpecificPageUsesSharedScrollAndSeparateFooter',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_BasicFooterCancelsDraftWhileCardCollapsed',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_StackedPropertiesPreserveOriginalEditorsAndDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CompactBasicAndPositionPreserveInputs',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CompactPrimitiveEditorsPreserveControlsAndMeasure',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CompactContentEditorsPreserveInputsAndTabs',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_StackedGroupsCollapseWithoutCommittingDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_StackedResponsiveWidthAndTheme',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_NativeScrollPageKeepsWheelUntilBoundary',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasViewToolbarSeparatesCommandsAndWraps',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasPanModePreservesSelectionAndDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasViewportNarrowFitAndZoomLimits',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasGridLevelsAndLabelBounds',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasPointerCoordinatesClearOutsideView',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasEditStatusAndKeyboardGuard',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasListAndPropertiesMutualDraftGuard',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasListSelectionVisibilityAndHistory',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasAndPreviewShareTheme',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ResponsiveMatrixKeepsCanvasAndDraft',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CanvasDisposeClearsLocalStateAndGuard',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ReferenceTransformPreviewNeverCommits',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_GeometricOriginalModeSubmitsFrozenParameters',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_GeometricCopyDialogCancelAndCommit',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_GeometricEntryCapabilitiesAndCandidateRender',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_StatusFeedbackRetainsValidationAndFullText',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_BasicDraftFeedbackAndWindowIsolation',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_AddAndApplyUpdatesViews',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_AbandonedImportReleasedAndCommittedVersionRetained',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_StagedAssetReferencedOnlyByRedoIsNotRemoved',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_HistoryRestoresImageAndPrunesAbandonedRedoBranch',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ViewAndToolChangesPreservePendingGesture',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ZeroDragRestoresCanvasControlsAndDraftStatus',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_HistoryRequestDoesNotDiscardCanvasGesture',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_DiscardRequiresConfirmation',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_DeleteConfirmation',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CloseGuard',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_CloseGuardRejectsNestedRequest',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_OwnerCloseSubscriberFailureKeepsDraftAndAllowsRetry',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ConservativeUnsavedState',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_DisposeReleasesCoordinator',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ClipboardSnapshotPasteAndHistory',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ClipboardDraftAndWindowIsolation',
    'FireflyLite.Tests.ObjectProperties.ProjectEditorIntegrationTests.Editor_ClipboardImageRetainsAbandonedRedoAsset'
)
if ($expected.Count -ne $reviewed.Count -or (Compare-Object $reviewed $expected)) { throw 'Editor test allowlist changed; review required.' }
Write-Host "Project editor window expected tests: $($expected.Count)"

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
$allowedProjects = @('..\FireflyLite.Application.UI\FireflyLite.Application.UI.csproj', '..\FireflyLite.Model\FireflyLite.Model.csproj', '..\FireflyLite.Application.ProjectEditor\FireflyLite.Application.ProjectEditor.csproj')
foreach ($item in @($project.SelectNodes("//*[local-name()='ProjectReference']"))) {
    if ($item.GetAttribute('Include') -notin $allowedProjects) { [void]$item.ParentNode.RemoveChild($item) }
}
$refs = @($project.SelectNodes("//*[local-name()='ProjectReference']") | ForEach-Object { $_.GetAttribute('Include') })
if ($refs.Count -ne 3 -or (Compare-Object $allowedProjects $refs)) { throw 'Required production project references missing.' }
foreach ($item in $project.SelectNodes("//*[local-name()='OutputPath']")) { $item.InnerText = 'bin\project-editor-window\x64\Release\' }
foreach ($item in $project.SelectNodes("//*[local-name()='ProjectGuid']")) { $item.InnerText = '{' + [Guid]::NewGuid().ToString().ToUpperInvariant() + '}' }
# 仅派生项目使用独立中间目录，避免污染正式项目原有 obj。
$group = $project.CreateElement('PropertyGroup', $project.DocumentElement.NamespaceURI)
$intermediate = $project.CreateElement('BaseIntermediateOutputPath', $project.DocumentElement.NamespaceURI)
$intermediate.InnerText = 'obj\project-editor-window\'
[void]$group.AppendChild($intermediate)
[void]$project.DocumentElement.InsertBefore($group, $project.DocumentElement.FirstChild)

try {
    # 3、分别构建正式编辑窗口的 Debug 和 Release，不修改正式项目源码。
    foreach ($configuration in @('Debug', 'Release')) {
        & msbuild $editorProject /t:Rebuild "/p:Configuration=$configuration" /p:Platform=x64 /nologo
        if ($LASTEXITCODE -ne 0) { throw "Formal project editor $configuration build failed." }
        $built = Join-Path $firefly "FireflyLite.Application.ProjectEditor\bin\x64\$configuration\FireflyLite.Application.ProjectEditor.dll"
        if (-not (Test-Path -LiteralPath $built -PathType Leaf)) { throw "Formal editor $configuration DLL missing." }
        Write-Host "Formal editor $configuration SHA256: $((Get-FileHash -LiteralPath $built -Algorithm SHA256).Hash)"
    }
    $project.Save($temporary)
    & msbuild $temporary /t:Build /p:Configuration=Release /p:Platform=x64 /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Selected project editor test build failed.' }
    $assembly = (Get-Item -LiteralPath (Join-Path $testDir 'bin\project-editor-window\x64\Release\FireflyLite.Tests.dll')).FullName
    # 核对真实编辑窗口、公共控件及模型程序集，避免派生测试项目使用旧 DLL。
    foreach ($name in @('FireflyLite.Application.ProjectEditor','FireflyLite.Application.UI','FireflyLite.Model')) {
        $formal = Join-Path $firefly "$name\bin\x64\Release\$name.dll"
        $copied = Join-Path ([IO.Path]::GetDirectoryName($assembly)) "$name.dll"
        $hash = (Get-FileHash -LiteralPath $formal -Algorithm SHA256).Hash
        if ((Get-FileHash -LiteralPath $copied -Algorithm SHA256).Hash -ne $hash) { throw "Formal assembly mismatch: $name" }
        Write-Host "Verified assembly $name SHA256: $hash"
    }

    # 4、执行一次性测试程序集并保留 TRX；逐个核对测试标识与通过状态。
    # 仅本次真实离线窗体回归提供独立证据目录；不截取桌面或其他应用。
    $evidence = Join-Path $run 'ui-review'
    $previousEvidence = $env:FIREFLY_OFFLINE_UI_EVIDENCE_DIR
    try {
        $env:FIREFLY_OFFLINE_UI_EVIDENCE_DIR = $evidence
        & $runner $assembly '/Platform:x64' "/ResultsDirectory:$run" '/Logger:trx;LogFileName=project-editor-window.trx'
        $exitCode = $LASTEXITCODE
    }
    finally { $env:FIREFLY_OFFLINE_UI_EVIDENCE_DIR = $previousEvidence }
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
        throw "Project editor window execution mismatch. Expected $($expected.Count), actual $($actual.Count)."
    }
    if ($exitCode -ne 0 -or $failed.Count -ne 0) {
        $failed | ForEach-Object { Write-Host $_ }
        throw "Project editor window regression failed; VSTest exit code: $exitCode"
    }
    # 5、十二个固定场景必须各有且仅有一份 PNG 和对应尺寸记录，不能以其他文件替代。
    $frames = @('01-empty','02-rectangle-basic','03-rectangle-transform','04-rectangle-specific',
        '05-text-specific','06-compact-workpiece','07-barcode-specific','08-image-specific',
        '09-ellipse-specific','10-collapsed-properties','11-valid-draft','12-invalid-draft')
    $actualFrames = @(Get-ChildItem -LiteralPath $evidence -Filter '*.png' -File | ForEach-Object { $_.BaseName })
    if ($actualFrames.Count -ne $frames.Count -or (Compare-Object $frames $actualFrames)) {
        throw 'Offline UI review frame identities differ from the reviewed set.'
    }
    foreach ($frame in $frames) {
        $png = Join-Path $evidence ($frame + '.png')
        # 检查 PNG 签名与首个 IHDR 块；拒绝空文件或以其他文本冒充的证据。
        $bytes = [System.IO.File]::ReadAllBytes($png)
        if ($bytes.Length -lt 33 -or [BitConverter]::ToString($bytes,0,8) -ne '89-50-4E-47-0D-0A-1A-0A' -or
            [System.Text.Encoding]::ASCII.GetString($bytes,12,4) -ne 'IHDR') {
            throw "Invalid offline UI review PNG: $frame"
        }
    }
    $metadata = Join-Path $evidence 'render-metadata.txt'
    if (-not (Test-Path -LiteralPath $metadata -PathType Leaf)) {
        throw 'Offline UI review metadata missing.'
    }
    $records = @(Get-Content -LiteralPath $metadata)
    $recordFrames = @($records | ForEach-Object { ($_ -split ' \| ',2)[0] })
    if ($records.Count -ne $frames.Count -or (Compare-Object $frames $recordFrames)) {
        throw 'Offline UI review metadata frame identities differ.'
    }
    foreach ($record in $records) {
        # 每条记录必须具有完整字段及固定渲染方式；不依赖字符串尾部替换。
        if ($record -notmatch ' \| window=.+' -or $record -notmatch ' \| client=.+' -or
            $record -notmatch ' \| dpi=[1-9][0-9]* \|' -or $record -notmatch ' \| left=.+' -or
            $record -notmatch ' \| center=.+' -or $record -notmatch ' \| right=.+' -or
            $record -notmatch ' \| surface=.+' -or -not $record.EndsWith(' | DrawToBitmap')) {
            throw "Incomplete offline UI review layout metadata: $record"
        }
    }
    Write-Host "Offline UI review PNG evidence: $($frames.Count) / $($frames.Count)"
    Write-Host "Project editor window regression passed: $($actual.Count) / $($expected.Count)"
}
finally {
    # 仅清理本次生成的临时项目；不修改原测试项目或生产项目。
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
}
