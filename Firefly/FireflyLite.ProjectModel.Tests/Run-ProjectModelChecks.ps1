param(
    [Parameter(Mandatory = $true)]
    [string]$TestAssembly,
    [Parameter(Mandatory = $true)]
    [string]$VsTest,
    [string]$ResultsDirectory = 'project-model-results'
)
$ErrorActionPreference = 'Stop'

# 1、明确检查测试程序集及测试运行器，禁止使用缺失或旧路径冒充成功。
$assembly = (Get-Item -LiteralPath $TestAssembly -ErrorAction Stop).FullName
$runner = (Get-Item -LiteralPath $VsTest -ErrorAction Stop).FullName
if ([IO.Path]::GetFileName($assembly) -ne 'FireflyLite.ProjectModel.Tests.dll') {
    throw 'Unexpected test assembly.'
}
$root = (New-Item -ItemType Directory -Force -Path $ResultsDirectory).FullName
# 每次使用独立结果目录，避免读取上次执行留下的 TRX。
$run = (New-Item -ItemType Directory -Path (Join-Path $root ([Guid]::NewGuid().ToString('N')))).FullName
$trx = Join-Path $run 'project-model.trx'

# 2、以本次源码的测试方法为白名单，拒绝未发现测试、少执行或重复执行。
# 当前三份测试文件使用普通 TestMethod，不含 DataRow 或动态数据测试。
$sourceDir = Join-Path $PSScriptRoot '..\FireflyLite.Tests\Project'
$expected = @()
foreach ($file in @('FireflyProjectTests.cs', 'ProjectObjectRecordTests.cs', 'ProjectImageAssetAdapterTests.cs')) {
    $source = Get-Content -LiteralPath (Join-Path $sourceDir $file) -Raw
    $matches = [regex]::Matches($source, '\[TestMethod\]\s*public\s+void\s+(\w+)\s*\(')
    $attributeCount = [regex]::Matches($source, '\[TestMethod\]').Count
    if ($matches.Count -ne $attributeCount -or $matches.Count -eq 0) {
        throw "Test declaration baseline differs: $file"
    }
    $class = [IO.Path]::GetFileNameWithoutExtension($file)
    foreach ($match in $matches) {
        $expected += ('FireflyLite.Tests.Project.' + $class + '.' + $match.Groups[1].Value)
    }
}
# 集成分支使用明确的测试文件清单，逐项读取普通 TestMethod 声明。
# 与原有模型基线一样，禁止遗漏、重复或无结果测试；不自动扫描其他测试项目。
foreach ($file in @('IntegrationListPresentationTests.cs', 'IntegrationPropertyInputTests.cs', 'IntegrationMainProjectSwitchTests.cs', 'IntegrationShellLifecycleTests.cs')) {
    $source = Get-Content -LiteralPath (Join-Path $PSScriptRoot $file) -Raw
    $matches = [regex]::Matches($source, '\[TestMethod\]\s*public\s+void\s+(\w+)\s*\(')
    $attributeCount = [regex]::Matches($source, '\[TestMethod\]').Count
    if ($matches.Count -ne $attributeCount -or $matches.Count -eq 0) {
        throw "Integration test declaration baseline differs: $file"
    }
    $class = [IO.Path]::GetFileNameWithoutExtension($file)
    foreach ($match in $matches) {
        $expected += ('FireflyLite.Tests.Integration.' + $class + '.' + $match.Groups[1].Value)
    }
}
if (@($expected | Sort-Object -Unique).Count -ne $expected.Count) {
    throw 'Duplicate expected test name.'
}
Write-Host "Expected project model tests: $($expected.Count)"

# 3、仅执行独立模型测试程序集，保存真实 TRX。
& $runner $assembly '/Platform:x64' "/ResultsDirectory:$run" '/Logger:trx;LogFileName=project-model.trx'
$exitCode = $LASTEXITCODE
if (-not (Test-Path -LiteralPath $trx -PathType Leaf)) {
    throw "TRX missing; VSTest exit code: $exitCode"
}

# 4、依据 TRX 中的真实测试标识与执行结果逐项校验，而不是只看进程退出码。
[xml]$report = Get-Content -LiteralPath $trx -Raw
$definitions = @{}
foreach ($definition in $report.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']")) {
    $method = $definition.SelectSingleNode("*[local-name()='TestMethod']")
    if ($null -eq $method) { throw 'Missing test method definition.' }
    $key = $definition.GetAttribute('id')
    if ($definitions.ContainsKey($key)) { throw 'Duplicate test definition.' }
    $definitions[$key] = ($method.GetAttribute('className') -split ',')[0].Trim() + '.' + $method.GetAttribute('name')
}
$actual = @()
$failed = @()
foreach ($result in $report.SelectNodes("//*[local-name()='Results']/*[local-name()='UnitTestResult']")) {
    $id = $result.GetAttribute('testId')
    if (-not $definitions.ContainsKey($id)) { throw 'Unknown test result identity.' }
    $name = $definitions[$id]
    $actual += $name
    if ($result.GetAttribute('outcome') -ne 'Passed') {
        $failed += "$name : $($result.GetAttribute('outcome'))"
    }
}
$diff = @(Compare-Object -ReferenceObject $expected -DifferenceObject $actual)
if ($actual.Count -ne $expected.Count -or @($actual | Sort-Object -Unique).Count -ne $actual.Count -or $diff.Count -ne 0) {
    $diff | Format-Table | Out-String | Write-Host
    throw "Test execution baseline mismatch. Expected $($expected.Count), actual $($actual.Count)."
}
if ($exitCode -ne 0 -or $failed.Count -ne 0) {
    $failed | ForEach-Object { Write-Host $_ }
    throw "Project model regression failed; VSTest exit code: $exitCode."
}
Write-Host "Project model regression passed: $($actual.Count) / $($expected.Count)"
