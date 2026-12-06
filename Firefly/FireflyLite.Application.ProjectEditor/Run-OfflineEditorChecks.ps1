# Offline editor regression only. Requires an already built x64 test assembly.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$TestAssembly,
    [Parameter(Mandatory=$true)][string]$VsTest,
    [string]$TestAdapterPath,
    [string]$ResultsDirectory = (Join-Path $PSScriptRoot 'offline-results')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Resolve-ExistingFile([string]$Path, [string]$ExpectedName) {
    $item = Get-Item -LiteralPath $Path
    if ($item.PSIsContainer -or $item.Name -ine $ExpectedName) {
        throw "Expected file: $ExpectedName"
    }
    return $item.FullName
}

$assembly = Resolve-ExistingFile $TestAssembly 'FireflyLite.Tests.dll'
$runner = Resolve-ExistingFile $VsTest 'vstest.console.exe'
$runDir = Join-Path $ResultsDirectory ([Guid]::NewGuid().ToString('N'))
$runDir = (New-Item -ItemType Directory -Path $runDir -Force).FullName

# Explicit allowlist: ordinary offline model, canvas and resource regression classes.
# Never run unfiltered test assemblies or launch the application.
$classes = @(
    'CanvasFoundationTests'
    'CanvasRenderingTests'
    'CanvasEditGestureTests'
    'ObjectCollectionTests'
    'ObjectHistoryTests'
    'ObjectVersionTests'
    'ObjectPlacementTests'
    'ImagePreviewServiceTests'
    'ImageAssetImporterTests'
    'OfflineImageResourceSetTests'
    'OfflineImagePackageTests'
    'OfflineImagePackageFileTests'
    'OfflineImageDocumentSessionTests'
    'OfflineImageLibraryTests'
    'OfflineImageThumbnailTests'
    'ProjectEditorIntegrationTests'
)
$filter = ($classes | ForEach-Object {
    'FullyQualifiedName~FireflyLite.Tests.ObjectProperties.' + $_ + '.'
}) -join '|'
$arguments = @(
    $assembly
    '/Platform:x64'
    "/TestCaseFilter:$filter"
    "/ResultsDirectory:$runDir"
    '/Logger:trx;LogFileName=offline.trx'
)
if ($TestAdapterPath) {
    $adapter = Get-Item -LiteralPath $TestAdapterPath
    if (-not $adapter.PSIsContainer) { throw 'TestAdapterPath must be a directory.' }
    $arguments += "/TestAdapterPath:$($adapter.FullName)"
}
& $runner @arguments
$exitCode = $LASTEXITCODE
$trx = Join-Path $runDir 'offline.trx'
if (-not (Test-Path -LiteralPath $trx -PathType Leaf)) {
    throw "No TRX generated; runner exit code: $exitCode"
}

[xml]$report = Get-Content -LiteralPath $trx -Raw
$counters = $report.SelectSingleNode("//*[local-name()='ResultSummary']/*[local-name()='Counters']")
if ($null -eq $counters) { throw 'TRX result counters missing.' }
$total = [int]$counters.GetAttribute('total')
$executed = [int]$counters.GetAttribute('executed')
$passed = [int]$counters.GetAttribute('passed')
$failed = [int]$counters.GetAttribute('failed')
Write-Host "TRX: $trx"
Write-Host "Total=$total Executed=$executed Passed=$passed Failed=$failed ExitCode=$exitCode"
# Check class discovery as well as aggregate success. An empty or incomplete
# discovery must never be accepted as a successful regression.
$methods = $report.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']/*[local-name()='TestMethod']")
foreach ($class in $classes) {
    $expected = 'FireflyLite.Tests.ObjectProperties.' + $class
    $found = @($methods | Where-Object { $_.GetAttribute('className').Split(',')[0].Trim() -eq $expected })
    if ($found.Count -eq 0) { throw "No test discovered for $expected" }
}
if ($exitCode -ne 0 -or $total -le 0 -or $executed -ne $total -or $passed -ne $total -or $failed -ne 0) {
    throw 'Offline regression incomplete or failed; inspect TRX.'
}
Write-Host 'Selected offline regression passed.'
