# B-03：正式公共 UI 程序集与原有公共控件测试的限定离线回归。
# 使用真实 UI 项目和原测试源码，不编译或启动主程序，不引入设备测试。
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$VsTest,
    [string]$ResultsDirectory = 'common-ui-results'
)

$ErrorActionPreference = 'Stop'
$firefly = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$testDir = Join-Path $firefly 'FireflyLite.Tests'
$original = Join-Path $testDir 'FireflyLite.Tests.csproj'
$uiProject = Join-Path $firefly 'FireflyLite.Application.UI\FireflyLite.Application.UI.csproj'
$runner = (Get-Item -LiteralPath $VsTest).FullName
$root = (New-Item -ItemType Directory -Force -Path $ResultsDirectory).FullName
$run = (New-Item -ItemType Directory -Path (Join-Path $root ([Guid]::NewGuid().ToString('N')))).FullName
$trx = Join-Path $run 'common-ui.trx'
$temporary = Join-Path $testDir ('CommonUi.' + [Guid]::NewGuid().ToString('N') + '.csproj')

# 1、白名单仅包含普通属性、列表及二维参考显示测试；保留原测试方法及类名。
$classes = @(
    'BarcodePropertyBinderTests', 'ImagePropertyBinderTests', 'ObjectListCoordinatorTests',
    'ObjectPropertiesPanelTests', 'PrimitiveDetailTests',
    'CanvasFoundationTests', 'CanvasRenderingTests', 'CanvasEditGestureTests', 'ActionButtonAppearanceTests', 'IconButtonAppearanceTests', 'InputControlContractTests', 'PageTabAppearanceTests', 'TableAppearanceTests', 'ResponsiveToolbarTests', 'UiGalleryTests'
)
$includes = @($classes | ForEach-Object { "ObjectProperties\$_.cs" })
# 真实公共滚动条的既有专项也加入联合回归，不复制测试源码。
$includes += 'ControlStyle\ScrollBarTests.cs'
# 普通语言包及无业务行为的控件文字测试复用正式 UI 程序集。
$includes += 'ControlStyle\LanguageServiceTests.cs'
# 普通长文案展示与只读选择，保留真实公共提示窗构造与控件。
$includes += 'ControlStyle\MessagePresentationTests.cs'
# 复用正式文字标签的搜索及空状态控件检查。
$includes += 'ControlStyle\CommonTextPresentationTests.cs'
$expected = @()
foreach ($include in $includes) {
    $class = [IO.Path]::GetFileNameWithoutExtension($include)
    $groupName = [IO.Path]::GetDirectoryName($include)
    $source = Get-Content -LiteralPath (Join-Path $testDir $include) -Raw
    $methods = [regex]::Matches($source, '\[TestMethod\]\s*public\s+void\s+(\w+)\s*\(')
    if ($methods.Count -eq 0 -or $methods.Count -ne [regex]::Matches($source, '\[TestMethod\]').Count) {
        throw "Test declarations differ from supported baseline: $class"
    }
    foreach ($method in $methods) {
        $expected += "FireflyLite.Tests.$groupName.$class.$($method.Groups[1].Value)"
    }
    Write-Host "Common UI expected class: $class / $($methods.Count)"
}
if (@($expected | Sort-Object -Unique).Count -ne $expected.Count) { throw 'Duplicate test identity.' }
Write-Host "Common UI expected tests: $($expected.Count)"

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
$allowedProjects = @('..\FireflyLite.Application.UI\FireflyLite.Application.UI.csproj', '..\FireflyLite.Model\FireflyLite.Model.csproj')
foreach ($item in @($project.SelectNodes("//*[local-name()='ProjectReference']"))) {
    if ($item.GetAttribute('Include') -notin $allowedProjects) { [void]$item.ParentNode.RemoveChild($item) }
}
$refs = @($project.SelectNodes("//*[local-name()='ProjectReference']") | ForEach-Object { $_.GetAttribute('Include') })
if ($refs.Count -ne 2 -or (Compare-Object $allowedProjects $refs)) { throw 'Required production project references missing.' }
foreach ($item in $project.SelectNodes("//*[local-name()='OutputPath']")) { $item.InnerText = 'bin\common-ui\x64\Release\' }
foreach ($item in $project.SelectNodes("//*[local-name()='ProjectGuid']")) { $item.InnerText = '{' + [Guid]::NewGuid().ToString().ToUpperInvariant() + '}' }
# 仅派生项目使用独立中间目录，避免污染正式项目原有 obj。
$group = $project.CreateElement('PropertyGroup', $project.DocumentElement.NamespaceURI)
$intermediate = $project.CreateElement('BaseIntermediateOutputPath', $project.DocumentElement.NamespaceURI)
$intermediate.InnerText = 'obj\common-ui\'
[void]$group.AppendChild($intermediate)
[void]$project.DocumentElement.InsertBefore($group, $project.DocumentElement.FirstChild)

try {
    # 3、先构建未裁剪的正式 UI，再构建只含白名单测试的派生项目。
    & msbuild $uiProject /t:Rebuild /p:Configuration=Release /p:Platform=x64 /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Formal public UI build failed.' }
    $uiDll = (Get-Item -LiteralPath (Join-Path $firefly 'FireflyLite.Application.UI\bin\x64\Release\FireflyLite.Application.UI.dll')).FullName
    Write-Host "Formal UI DLL built: $uiDll"
    # 独立离线展示入口也必须通过构建；不启动应用、不访问外部设备。
    $galleryProject = Join-Path $firefly 'FireflyLite.UiGallery\FireflyLite.UiGallery.csproj'
    & msbuild $galleryProject /t:Build /p:Configuration=Release /p:Platform=x64 /p:BuildProjectReferences=false /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Offline UI gallery launcher build failed.' }
    Write-Host "Offline UI gallery launcher built."
    $project.Save($temporary)
    & msbuild $temporary /t:Build /p:Configuration=Release /p:Platform=x64 /nologo
    if ($LASTEXITCODE -ne 0) { throw 'Selected common UI test build failed.' }
    $assembly = (Get-Item -LiteralPath (Join-Path $testDir 'bin\common-ui\x64\Release\FireflyLite.Tests.dll')).FullName
    $copiedUi = Join-Path ([IO.Path]::GetDirectoryName($assembly)) 'FireflyLite.Application.UI.dll'
    $hash = (Get-FileHash -LiteralPath $uiDll -Algorithm SHA256).Hash
    if ((Get-FileHash -LiteralPath $copiedUi -Algorithm SHA256).Hash -ne $hash) {
        throw 'Test output UI DLL differs from the formal build.'
    }
    Write-Host "Common UI assembly SHA256: $hash"

    # 4、执行一次性测试程序集并保留 TRX；逐个核对测试标识与通过状态。
    & $runner $assembly '/Platform:x64' "/ResultsDirectory:$run" '/Logger:trx;LogFileName=common-ui.trx'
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
        throw "Common UI execution mismatch. Expected $($expected.Count), actual $($actual.Count)."
    }
    if ($exitCode -ne 0 -or $failed.Count -ne 0) {
        $failed | ForEach-Object { Write-Host $_ }
        throw "Common UI regression failed; VSTest exit code: $exitCode"
    }
    Write-Host "Common UI regression passed: $($actual.Count) / $($expected.Count)"
}
finally {
    # 仅清理本次生成的临时项目；不修改原测试项目或生产项目。
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
}
