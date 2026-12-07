# B-02：只读审查已跟踪源码对冻结旧文档模块的直接文本引用。
# 不编译、不启动旧工具，不移除项目项；异常引用交由集成负责人审核。
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

# 1、固定旧业务文件和公开/内部类型范围；不以 Offline 前缀判断归属。
$oldFiles = @(
    'OfflineDocument', 'OfflineDocumentEditor', 'OfflineDocumentEditorForm',
    'OfflineImageDocumentSession', 'OfflineImageLibrary', 'OfflineImageLibraryForm',
    'OfflineImagePackage', 'OfflineImagePackageFile', 'OfflineImageRaster',
    'OfflineImageResourceSet', 'OfflineImageThumbnail'
)
$oldTests = @(
    'OfflineDocumentTests', 'OfflineDocumentEditorTests', 'OfflineDocumentEditorFormTests',
    'OfflineImageDocumentSessionTests', 'OfflineImageLibraryTests',
    'OfflineImagePackageFileTests', 'OfflineImagePackageTests',
    'OfflineImageResourceSetTests', 'OfflineImageThumbnailTests'
)
# 两个嵌套私有类型 NativeNotesTextBox、ResourceItem 不作为跨文件依赖标识。
$types = $oldFiles + @(
    'OfflineDocumentCodec', 'OfflineDocumentConflictException', 'OfflineDocumentFile',
    'OfflineDocumentSession', 'OfflineImageDocumentResult', 'OfflineImageSort',
    'OfflineImageImportResult', 'OfflineImageImportBatch',
    'OfflineImageDocumentInfo', 'OfflineImageResource'
) + $oldTests
$pattern = ($types | Sort-Object -Unique) -join '|'

# 2、精确列出已知允许出现旧类型的文件。其他命中全部保留为待审核证据。
$known = @{}
foreach ($name in $oldFiles) {
    $known["Firefly/FireflyLite.Application.UI/Controls/Drawing/Canvas/$name.cs"] = 'FrozenSource'
}
foreach ($name in $oldTests) {
    $known["Firefly/FireflyLite.Tests/ObjectProperties/$name.cs"] = 'FrozenTest'
}
foreach ($name in @('Application.UI', 'Tests', 'OfflineDocument.Standalone', 'OfflineImage.Core.Tests', 'OfflineDataViewer.Standalone')) {
    $known["Firefly/FireflyLite.$name/FireflyLite.$name.csproj"] = 'BuildMetadata'
}
$known['Firefly/FireflyLite.OfflineDocument.Standalone/Program.cs'] = 'FrozenEntry'
$known['Firefly/FireflyLite.OfflineDataViewer.Standalone/Program.cs'] = 'FrozenEntry'
$known['Firefly/FireflyLite.OfflineDataViewer.Standalone/OfflineDataViewerForm.cs'] = 'FrozenEntry'
$known['Firefly/FireflyLite.OfflineDataViewer.Standalone/ViewerSelfCheck.cs'] = 'FrozenEntry'
$known['Firefly/FireflyLite.Application.ProjectEditor/Run-OfflineEditorChecks.ps1'] = 'FrozenTestRunner'
# 仅登记已逐行复核的历史独立工具 CI，不扩大到整个工作流目录。
$known['.github/workflows/offline-image-core.yml'] = 'FrozenWorkflow'
$known['Firefly/FireflyLite.ProjectModel.Tests/Inspect-FrozenModuleReferences.ps1'] = 'AuditSelf'

# 3、直接扫描当前提交中已跟踪的文本文件，避免默认分支索引、未跟踪文件和本地输出干扰。
#    同时覆盖设计器、资源、工程构建清单、脚本及配置中的字面类型名。
$revision = & git rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Cannot resolve the audit revision.' }
$hits = @(& git -c core.quotePath=false grep -n -I -w -E -e $pattern HEAD -- '*.cs' '*.csproj' '*.sln' '*.resx' '*.xaml' '*.config' '*.ps1' '*.yml' '*.yaml' '*.props' '*.targets' '*.json')
$exitCode = $LASTEXITCODE
if ($exitCode -gt 1) { throw "git grep failed: $exitCode" }
$records = @(
    foreach ($hit in $hits) {
        if ($hit -notmatch '^HEAD:(.+?):([0-9]+):(.*)$') { throw "Unrecognized grep output: $hit" }
        $path = $Matches[1]
        $line = $Matches[2]
        $source = $Matches[3]
        $kind = if ($known.ContainsKey($path)) { $known[$path] } else { 'ReviewRequired' }
        [PSCustomObject]@{ Path = $path; Line = $line; Kind = $kind; Source = $source }
    }
)
Write-Host "Frozen module audit revision: $revision"
Write-Host "Frozen module audit identifiers: $($types.Count)"
foreach ($group in ($records | Group-Object Path | Sort-Object Name)) {
    Write-Host "$($group.Group[0].Kind) | $($group.Name) | matches=$($group.Count)"
}
$unexpected = @($records | Where-Object { $_.Kind -eq 'ReviewRequired' })
Write-Host "Frozen module audit matched files: $(@($records | Group-Object Path).Count)"
Write-Host "Frozen module audit unexpected files: $(@($unexpected | Group-Object Path).Count)"
Write-Host "Frozen module audit unexpected lines: $($unexpected.Count)"
foreach ($entry in $unexpected) {
    Write-Host "REVIEW $($entry.Path):$($entry.Line): $($entry.Source)"
}
# 4、当前阶段只输出审查证据，不将未知文本命中自动认定为实际编译依赖或删除授权。
#    反射拼接名称、生成源码、第三方二进制和实际程序集构建仍需单独验收。
if ($unexpected.Count -gt 0) {
    Write-Warning 'Unexpected literal references require review before any compile-item isolation.'
}
