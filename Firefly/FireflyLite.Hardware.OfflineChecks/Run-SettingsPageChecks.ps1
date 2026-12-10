# HW-06e：只构建正式 Settings 及其项目依赖，使用人工元数据验证独立页面。
# 不启动 Shell、Presenter、设备实例、真实资源读写或加工流程。
[CmdletBinding()]
param([string]$ResultsDirectory = 'settings-page-results')

$ErrorActionPreference = 'Stop'
$firefly = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
$results = (New-Item -ItemType Directory -Force -Path $ResultsDirectory).FullName
$project = Join-Path $firefly 'FireflyLite.Application.Settings\FireflyLite.Application.Settings.csproj'

# 1、按实际依赖声明恢复既有 NuGet 包，不升级依赖版本。
foreach ($name in @('Model', 'Core', 'Communication', 'Hardware.Galvo.Base', 'Logger', 'Application.UI')) {
    $packages = Join-Path $firefly "FireflyLite.$name\packages.config"
    & nuget restore $packages -PackagesDirectory (Join-Path $firefly 'packages') -NonInteractive
    if ($LASTEXITCODE -ne 0) { throw "NuGet restore failed: $name" }
}

# 2、构建正式项目，不使用复制或删减后的项目清单，分别记录二进制与日志。
foreach ($configuration in @('Debug', 'Release')) {
    $log = Join-Path $results "$configuration-build.log"
    & msbuild $project /t:Rebuild "/p:Configuration=$configuration" /p:Platform=x64 /nologo "/flp:logfile=$log;verbosity=normal"
    if ($LASTEXITCODE -ne 0) { throw "Formal Settings $configuration build failed." }
    $dll = Join-Path $firefly "FireflyLite.Application.Settings\bin\x64\$configuration\FireflyLite.Application.Settings.dll"
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Formal Settings $configuration DLL missing." }
    Get-FileHash -LiteralPath $dll -Algorithm SHA256 | Format-List | Out-File (Join-Path $results "$configuration-sha256.txt")
}

# 3、只在 STA x64 进程加载正式页面依赖，不实例化业务协调器。
if ([Threading.Thread]::CurrentThread.GetApartmentState() -ne 'STA' -or -not [Environment]::Is64BitProcess) {
    throw 'Offline Settings checks require an x64 STA PowerShell process.'
}
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$bin = Join-Path $firefly 'FireflyLite.Application.Settings\bin\x64\Release'
foreach ($name in @('FireflyLite.Model', 'FireflyLite.Hardware.Camera.Base', 'FireflyLite.Application.UI', 'FireflyLite.Application.Settings')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))
}

# 4、使用真实页面的公共 API 绑定人工数据；只读取控件树以验证渲染状态。
function Assert-Check([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
}
function Get-Field($Object, [string]$Name) {
    $field = $Object.GetType().GetField($Name, [Reflection.BindingFlags]'Instance,NonPublic')
    if ($null -eq $field) { throw "Expected page field missing: $Name" }
    return $field.GetValue($Object)
}
function Save-Page($Page, [string]$Name) {
    $Page.PerformLayout()
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($Page.Width -gt 0 -and $Page.Height -gt 0) 'Page has no drawable area.'
    $bitmap = New-Object System.Drawing.Bitmap($Page.Width, $Page.Height)
    try {
        $Page.DrawToBitmap($bitmap, $Page.ClientRectangle)
        $bitmap.Save((Join-Path $results "$Name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally { $bitmap.Dispose() }
}

# 核对正式设置窗口的普通页面及只读文件预览，不提供装配服务。
$settings = New-Object FireflyLite.Application.Settings.SettingsForm
$fixtureDir = Join-Path $env:RUNNER_TEMP ('settings-text-' + [Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $fixtureDir)
try {
    $pages = Get-Field $settings '_pages'
    Assert-Check ($pages.TabPages.Count -eq 5) 'Settings tab count changed.'
    foreach ($tab in $pages.TabPages) {
        Assert-Check ($tab.Controls.Count -gt 0) "Empty Settings tab: $($tab.Text)"
    }
    $nested = $pages.TabPages[2].Controls['visionTextPages']
    Assert-Check ($nested.TabPages.Count -eq 2 -and $nested.TabPages[0].Text -ceq '3D' -and $nested.TabPages[1].Text -ceq '2D') 'Ordinary text tabs missing.'
    $operatorPage3d = $nested.TabPages[0].Controls['operatorPage3D']
    $operatorPage2d = $nested.TabPages[1].Controls['operatorPage2D']
    $operator3d = $operatorPage3d.Controls['operatorLayout']
    $operator2d = $operatorPage2d.Controls['operatorLayout']
    $ordinary3d = $operator3d.Controls['ordinary3d']
    $ordinary2d = $operator2d.Controls['ordinary2d']
    $detail3d = $ordinary3d.Panel1.Controls['operatorDetailTabs']
    $detail2d = $ordinary2d.Panel1.Controls['operatorDetailTabs']
    foreach ($layout in @($operator3d, $operator2d)) {
        $bar = $layout.Controls['operatorFileBar']
        Assert-Check ($null -ne $bar.Controls['importOperatorJson'] -and $bar.Controls['importOperatorJson'].Enabled) 'Operator JSON import unavailable.'
        Assert-Check ($null -ne $bar.Controls['saveOperator'] -and -not $bar.Controls['saveOperator'].Enabled) 'Save should be disabled before a file is loaded or changed.'
        Assert-Check ($null -ne $bar.Controls['saveOperatorAs'] -and $bar.Controls['saveOperatorAs'].Enabled) 'Save As should be available for a new local draft.'
        foreach ($name in @('executeOperators','stepOperator')) {
            Assert-Check ($null -ne $bar.Controls[$name] -and -not $bar.Controls[$name].Enabled) "Vision execution unexpectedly available: $name"
        }
    }
    foreach ($tabs in @($detail3d, $detail2d)) {
        $overview = $tabs.TabPages['operatorOverview'].Controls['operatorOverviewLayout']
        $list = $overview.Controls.Find('operatorList', $true)[0]
        $properties = $overview.Controls.Find('operatorProperties', $true)[0]
        $apply = $overview.Controls.Find('applyOperator', $true)[0]
        Assert-Check ($null -ne $list -and $list -is [System.Windows.Forms.ListView] -and $list.CheckBoxes -and $null -ne $properties -and -not $apply.Enabled) 'Operator editor layout or operator-level enable differs.'
        $tabs.SelectedTab = $tabs.TabPages['operatorDocuments']
    }

    # 先切回 3D 算子编辑页，并确保父级页面可见；WinForms PerformClick 对隐藏页按钮不会触发 Click。
    $pages.SelectedTab = $pages.TabPages[2]
    $nested.SelectedTab = $nested.TabPages[0]
    $detail3d.SelectedTab = $detail3d.TabPages['operatorOverview']
    [System.Windows.Forms.Application]::DoEvents()
    # 2D / 3D 算子 JSON 编辑：算子级使能、执行序号、DLL 函数名、动态参数、保存与维度隔离。
    $loadOperator3d = $operatorPage3d.GetType().GetMethod('TryLoadJsonFile', [Reflection.BindingFlags]'Instance,NonPublic')
    $saveOperator3d = $operatorPage3d.GetType().GetMethod('TrySaveJsonFile', [Reflection.BindingFlags]'Instance,NonPublic')
    $loadOperator2d = $operatorPage2d.GetType().GetMethod('TryLoadJsonFile', [Reflection.BindingFlags]'Instance,NonPublic')
    Assert-Check ($null -ne $loadOperator3d -and $null -ne $saveOperator3d -and $null -ne $loadOperator2d) 'Operator JSON persistence API missing.'
    $operator3dPath = Join-Path $fixtureDir 'operators-3d.json'
    $json3d = @'
{
  "schemaVersion": 1,
  "dimension": "3D",
  "operators": [
    {
      "sequence": 1,
      "dllFunctionName": "BuildSurface",
      "enabled": true,
      "parameters": [
        { "key": "threshold", "name": "阈值", "type": "number", "value": 0.75, "unit": "mm", "minimum": 0, "maximum": 1 },
        { "key": "useNormals", "name": "使用法线", "type": "boolean", "value": true },
        {
          "key": "mode", "name": "处理模式", "type": "choice", "value": "basic",
          "choices": [
            { "value": "basic", "name": "基础" },
            { "value": "extended", "name": "扩展" }
          ]
        }
      ]
    }
  ]
}
'@
    [IO.File]::WriteAllText($operator3dPath, $json3d, [Text.Encoding]::UTF8)
    Assert-Check ([bool]$loadOperator3d.Invoke($operatorPage3d, [object[]]@($operator3dPath.PSObject.BaseObject))) '3D operator JSON import failed.'
    $operatorList3d = $operatorPage3d.Controls.Find('operatorList', $true)[0]
    $operatorRows3d = $operatorPage3d.Controls.Find('operatorParameterRows', $true)[0]
    $functionName3d = $operatorPage3d.Controls.Find('operatorFunctionName', $true)[0]
    Assert-Check ($operatorList3d.Items.Count -eq 1 -and $operatorList3d.Items[0].Checked -and $operatorRows3d.Controls.Count -eq 3 -and $functionName3d.Text -ceq 'BuildSurface') '3D operator list or dynamic properties failed.'
    $numericValue = $operatorRows3d.Controls[0].Controls.Find('parameterNumericValue', $true)[0]
    $booleanValue = $operatorRows3d.Controls[1].Controls.Find('parameterBooleanValue', $true)[0]
    $numericType = if ($null -eq $numericValue) { 'null' } else { $numericValue.GetType().FullName }
    $booleanType = if ($null -eq $booleanValue) { 'null' } else { $booleanValue.GetType().FullName }
    $numericActual = if ($null -eq $numericValue) { 'null' } else { [string]$numericValue.Value }
    $booleanActual = if ($null -eq $booleanValue) { 'null' } else { [string]$booleanValue.Checked }
    $choiceValue = $operatorRows3d.Controls[2].Controls.Find('parameterChoiceValue', $true)[0]
    Assert-Check ($numericValue -is [System.Windows.Forms.NumericUpDown] -and [decimal]$numericValue.Value -eq [decimal]0.75 -and $booleanValue.Checked -and $choiceValue -is [System.Windows.Forms.ComboBox] -and $choiceValue.Items.Count -eq 2) "Dynamic parameter type editors differ: numeric=$numericType value=$numericActual boolean=$booleanType checked=$booleanActual."
    $choiceValue.SelectedIndex = 1
    $operatorList3d.Items[0].Checked = $false
    $functionName3d.Text = 'BuildSurfaceV2'
    $numericValue.Value = 0.8
    Assert-Check ($operatorPage3d.Controls.Find('saveOperator', $true)[0].Enabled) 'Editing an imported operator did not enable Save.'
    # 离线测试宿主未显示真实窗体，WinForms Button.PerformClick 会因父级不可见而不触发；
    # 这里直接调用按钮绑定的同一业务方法，验证操作结果而不依赖屏幕可见性。
    $addOperatorMethod = $operatorPage3d.GetType().GetMethod('AddOperator', [Reflection.BindingFlags]'Instance,NonPublic')
    $addParameterMethod = $operatorPage3d.GetType().GetMethod('AddParameter', [Reflection.BindingFlags]'Instance,NonPublic')
    $moveOperatorMethod = $operatorPage3d.GetType().GetMethod('MoveSelectedOperator', [Reflection.BindingFlags]'Instance,NonPublic')
    Assert-Check ($null -ne $addOperatorMethod -and $null -ne $addParameterMethod -and $null -ne $moveOperatorMethod) 'Operator edit actions are missing.'
    $addOperatorMethod.Invoke($operatorPage3d, $null)
    Assert-Check ($operatorList3d.Items.Count -eq 2 -and -not $operatorList3d.Items[1].Checked) 'New operator was not created disabled by default.'
    $addParameterButton = $operatorPage3d.Controls.Find('addParameter', $true)[0]
    Assert-Check ($addParameterButton.Enabled) 'Selected operator parameter add command unavailable.'
    $addParameterMethod.Invoke($operatorPage3d, $null)
    Assert-Check ($operatorRows3d.Controls.Count -eq 1) 'New operator parameter editor did not appear.'
    $moveOperatorMethod.Invoke($operatorPage3d, [object[]]@(-1))
    Assert-Check ($operatorList3d.Items[0].SubItems[0].Text -ceq '1' -and $operatorList3d.Items[0].SubItems[1].Text -ceq '（未填写函数名）') 'Operator order did not renumber after moving.'
    $saved3dPath = Join-Path $fixtureDir 'operators-3d-saved.json'
    Assert-Check ([bool]$saveOperator3d.Invoke($operatorPage3d, [object[]]@($saved3dPath.PSObject.BaseObject))) '3D operator JSON save failed.'
    $saved3d = [Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($saved3dPath))
    $savedOperators = $saved3d['operators']
    Assert-Check ($savedOperators.Count -eq 2 -and [int]$savedOperators[0]['sequence'] -eq 1 -and -not [bool]$savedOperators[0]['enabled']) 'Saved operator sequence or enable field differs.'
    Assert-Check ($null -eq $savedOperators[0]['parameters'][0].Property('enabled') -and [decimal]$savedOperators[1]['parameters'][0]['value'] -eq [decimal]0.8 -and [string]$savedOperators[1]['parameters'][2]['value'] -ceq 'extended') 'Parameter enable leaked into JSON or numeric / choice value was not saved.'
    $wrongDimensionPath = Join-Path $fixtureDir 'operators-wrong-dimension.json'
    [IO.File]::WriteAllText($wrongDimensionPath, '{"schemaVersion":1,"dimension":"2D","operators":[]}', [Text.Encoding]::UTF8)
    Assert-Check (-not [bool]$loadOperator3d.Invoke($operatorPage3d, [object[]]@($wrongDimensionPath.PSObject.BaseObject)) -and $operatorList3d.Items.Count -eq 2) 'Wrong-dimension JSON replaced the 3D document.'
    $badEnablePath = Join-Path $fixtureDir 'operators-bad-enable.json'
    [IO.File]::WriteAllText($badEnablePath, '{"schemaVersion":1,"dimension":"3D","operators":[{"sequence":1,"dllFunctionName":"Bad","enabled":false,"parameters":[{"key":"p","name":"P","type":"boolean","value":true,"enabled":true}]}]}', [Text.Encoding]::UTF8)
    Assert-Check (-not [bool]$loadOperator3d.Invoke($operatorPage3d, [object[]]@($badEnablePath.PSObject.BaseObject)) -and $operatorList3d.Items.Count -eq 2) 'Parameter-level enabled property was accepted.'

    $duplicatePropertyPath = Join-Path $fixtureDir 'operators-duplicate-property.json'
    [IO.File]::WriteAllText($duplicatePropertyPath, '{"schemaVersion":1,"schemaVersion":1,"dimension":"3D","operators":[]}', [Text.Encoding]::UTF8)
    Assert-Check (-not [bool]$loadOperator3d.Invoke($operatorPage3d, [object[]]@($duplicatePropertyPath.PSObject.BaseObject)) -and $operatorList3d.Items.Count -eq 2) 'Duplicate JSON properties were silently accepted.'
    $badChoicePath = Join-Path $fixtureDir 'operators-bad-choice.json'
    [IO.File]::WriteAllText($badChoicePath, '{"schemaVersion":1,"dimension":"3D","operators":[{"sequence":1,"dllFunctionName":"Bad","enabled":false,"parameters":[{"key":"mode","name":"模式","type":"choice","value":"missing","choices":[{"value":"basic","name":"基础"}]}]}]}', [Text.Encoding]::UTF8)
    Assert-Check (-not [bool]$loadOperator3d.Invoke($operatorPage3d, [object[]]@($badChoicePath.PSObject.BaseObject)) -and $operatorList3d.Items.Count -eq 2) 'Choice parameter accepted a value outside its declared options.'
    $operator2dPath = Join-Path $fixtureDir 'operators-2d.json'
    $json2d = @'
{
  "schemaVersion": 1,
  "dimension": "2D",
  "operators": [
    {
      "sequence": 1,
      "dllFunctionName": "GrayLevelNormalize",
      "enabled": true,
      "parameters": [
        { "key": "threshold", "name": "灰度阈值", "type": "integer", "value": 128, "unit": "灰度级", "minimum": 0, "maximum": 255 }
      ]
    }
  ]
}
'@
    [IO.File]::WriteAllText($operator2dPath, $json2d, [Text.Encoding]::UTF8)
    Assert-Check ([bool]$loadOperator2d.Invoke($operatorPage2d, [object[]]@($operator2dPath.PSObject.BaseObject))) '2D operator JSON import failed.'
    $operatorList2d = $operatorPage2d.Controls.Find('operatorList', $true)[0]
    Assert-Check ($operatorList2d.Items.Count -eq 1 -and $operatorList3d.Items.Count -eq 2 -and $operatorList2d.Items[0].SubItems[1].Text -ceq 'GrayLevelNormalize') '2D and 3D operator documents were not isolated.'
    $firstPreview = $detail3d.TabPages['operatorDocuments'].Controls['preview3d']
    $secondPreview = $detail2d.TabPages['operatorDocuments'].Controls['preview2d']
    Assert-Check ($null -ne $ordinary3d.Panel2.Controls['view3dUnavailable'] -and $null -eq $ordinary3d.Panel2.Controls['ordinaryVtk3d']) 'No-SDK 3D display state missing.'
    $method = $firstPreview.GetType().GetMethod('TryPreviewFile', [Reflection.BindingFlags]'Instance,NonPublic')
    Assert-Check ($null -ne $method) 'Text preview method missing.'
    $firstPath = Join-Path $fixtureDir 'first.json'
    $secondPath = Join-Path $fixtureDir 'second.json'
    [IO.File]::WriteAllText($firstPath, '{"title":"first"}')
    [IO.File]::WriteAllText($secondPath, '{"title":"second"}')
    Assert-Check ([bool]$method.Invoke($firstPreview, [object[]]@($firstPath.PSObject.BaseObject))) 'First ordinary text preview failed.'
    Assert-Check ([bool]$method.Invoke($secondPreview, [object[]]@($secondPath.PSObject.BaseObject))) 'Second ordinary text preview failed.'
    $firstText = Get-Field $firstPreview '_text'
    $secondText = Get-Field $secondPreview '_text'
    Assert-Check ($firstText.ReadOnly -and $secondText.ReadOnly -and $firstText.Text -ceq '{"title":"first"}' -and $secondText.Text -ceq '{"title":"second"}') 'Text preview isolation differs.'
    # 文件身份、查找输入及复制可用状态独立；不访问真实剪贴板或修改源文件。
    $firstFilePath = Get-Field $firstPreview '_filePath'
    $secondFilePath = Get-Field $secondPreview '_filePath'
    $firstSearch = Get-Field $firstPreview '_searchText'
    $secondSearch = Get-Field $secondPreview '_searchText'
    $find = $firstPreview.GetType().GetMethod('FindNext', [Reflection.BindingFlags]'Instance,NonPublic')
    Assert-Check ($firstFilePath.ReadOnly -and $firstFilePath.Text -ceq $firstPath -and $secondFilePath.Text -ceq $secondPath) 'File identity differs.'
    Assert-Check ((Get-Field $firstPreview '_copyRaw').Enabled -and (Get-Field $firstPreview '_copyNode').Enabled -and -not (Get-Field $firstPreview '_findNext').Enabled) 'Browse command initial state differs.'
    $firstSearch.Text = 'FIRST'
    Assert-Check ((Get-Field $firstPreview '_findNext').Enabled -and $secondSearch.Text.Length -eq 0) 'Search state crossed tabs.'
    Assert-Check ([bool]$find.Invoke($firstPreview, $null) -and $firstText.SelectedText -ceq 'first') 'Case-insensitive search failed.'
    Assert-Check ([bool]$find.Invoke($firstPreview, $null) -and $firstText.SelectedText -ceq 'first') 'Wraparound search failed.'
    $firstSearch.Text = 'missing'
    Assert-Check (-not [bool]$find.Invoke($firstPreview, $null) -and $firstText.SelectedText -ceq 'first' -and $secondText.Text -ceq '{"title":"second"}') 'Search miss changed display or another tab.'
    # 通用层级只读，两个页面的根节点独立；原始文本仍完整。
    $firstTree = Get-Field $firstPreview '_tree'
    $secondTree = Get-Field $secondPreview '_tree'
    Assert-Check (-not $firstTree.LabelEdit -and $firstTree.Nodes.Count -eq 1 -and $secondTree.Nodes.Count -eq 1) 'Ordinary JSON tree missing or editable.'
    Assert-Check ($firstTree.Nodes[0].Nodes[0].Text.Contains('first') -and $secondTree.Nodes[0].Nodes[0].Text.Contains('second')) 'Ordinary JSON tree isolation differs.'
    # 节点详细文字独立于树节点的单行简写，且保持只读。
    $firstDetail = Get-Field $firstPreview '_nodeDetail'
    $secondDetail = Get-Field $secondPreview '_nodeDetail'
    Assert-Check ($firstDetail.ReadOnly -and $firstDetail.Text.Contains('first') -and $secondDetail.Text.Contains('second')) 'Node detail initial state differs.'
    $detailMethod = $firstPreview.GetType().GetMethod('ShowNodeDetail', [Reflection.BindingFlags]'Instance,NonPublic')
    [void]$detailMethod.Invoke($firstPreview, [object[]]@($firstTree.Nodes[0].Nodes[0].PSObject.BaseObject))
    Assert-Check ($firstDetail.Text -ceq '"first"' -and $secondDetail.Text.Contains('second')) 'Selected node detail differs or crosses tabs.'
    $invalid = Join-Path $fixtureDir 'invalid.json'
    [IO.File]::WriteAllBytes($invalid, [byte[]](255,255))
    Assert-Check (-not [bool]$method.Invoke($firstPreview, [object[]]@($invalid.PSObject.BaseObject))) 'Invalid UTF-8 accepted.'
    Assert-Check ($firstText.Text -ceq '{"title":"first"}' -and [IO.File]::ReadAllText($firstPath) -ceq '{"title":"first"}') 'Failed preview changed prior text or source.'
    Assert-Check ($firstFilePath.Text -ceq $firstPath -and $secondFilePath.Text -ceq $secondPath) 'Failed read replaced displayed file identity.'
    # 空文件与不支持扩展名均是普通失败，保留上次成功文本。
    $emptyJson = Join-Path $fixtureDir 'empty.json'
    [IO.File]::WriteAllBytes($emptyJson, [byte[]]@())
    Assert-Check (-not [bool]$method.Invoke($firstPreview, [object[]]@($emptyJson.PSObject.BaseObject))) 'Empty text accepted.'
    Assert-Check ($firstText.Text -ceq '{"title":"first"}') 'Empty text replaced prior preview.'

    Assert-Check ($firstTree.Nodes.Count -eq 1) 'Read failure removed prior tree.'
    $malformed = Join-Path $fixtureDir 'malformed.json'
    [IO.File]::WriteAllText($malformed, '{"broken":')
    Assert-Check ([bool]$method.Invoke($firstPreview, [object[]]@($malformed.PSObject.BaseObject))) 'Malformed JSON raw text not readable.'
    Assert-Check ($firstText.Text -ceq '{"broken":' -and $firstTree.Nodes.Count -eq 0 -and $secondTree.Nodes.Count -eq 1) 'Malformed JSON kept stale tree.'
    $duplicate = Join-Path $fixtureDir 'duplicate.json'
    [IO.File]::WriteAllText($duplicate, '{"name":1,"name":2}')
    Assert-Check ([bool]$method.Invoke($firstPreview, [object[]]@($duplicate.PSObject.BaseObject))) 'Duplicate-key raw text not readable.'
    Assert-Check ($firstTree.Nodes.Count -eq 0 -and $firstDetail.Text.Length -eq 0) 'Duplicate-key tree or stale detail differs.'
    $large = Join-Path $fixtureDir 'large-tree.json'
    [IO.File]::WriteAllText($large, '[' + ((1..1001 | ForEach-Object { '0' }) -join ',') + ']')
    Assert-Check ([bool]$method.Invoke($firstPreview, [object[]]@($large.PSObject.BaseObject))) 'Large tree raw text not readable.'
    Assert-Check ($firstTree.Nodes.Count -eq 0) 'Tree node limit not enforced.'
    Assert-Check ((Get-Field $firstPreview '_copyRaw').Enabled -and -not (Get-Field $firstPreview '_copyNode').Enabled -and $firstFilePath.Text -ceq $large) 'Raw-only copy state or file identity differs.'

    # 普通合成图片独立浏览：验证成功显示、释放源文件、失败保留、清空释放。
    $comparison = $ordinary2d.Panel2.Controls['pictureComparison2d']
    Assert-Check ($null -ne $comparison -and -not $comparison.ShowComparison) 'Default comparison state differs.'
    $imagePreview = $comparison.PrimaryPreview
    $comparisonPreview = $comparison.SecondaryPreview
    Assert-Check ($null -ne $comparisonPreview -and -not [object]::ReferenceEquals($imagePreview, $comparisonPreview)) 'Comparison instances not independent.'
    Assert-Check ($imagePreview.GetType().FullName -eq 'FireflyLite.Application.UI.Controls.StaticImagePreviewControl' -and $imagePreview.GetType().IsPublic) 'Public static image preview not mounted.'
    # 通过控件树检查 Designer 声明的四行布局和命令区域，不依赖真实图片或设备。
    $imageLayout = $imagePreview.Controls['imagePreviewLayout']
    Assert-Check ($null -ne $imageLayout -and $imageLayout.RowCount -eq 4) 'Public preview designer layout missing.'
    $imageTools = $imageLayout.Controls['imagePreviewTools']
    foreach ($name in @('openImage','clearImage','fitImage','actualImage','zoomOut','zoomIn','imagePreviewScale')) {
        Assert-Check ($null -ne $imageTools.Controls[$name]) "Preview designer command missing: $name"
    }
    Assert-Check ($null -ne $imageLayout.Controls['imagePreviewHost'].Controls['ordinaryPicture'] -and $null -ne $imageLayout.Controls['imagePreviewStatus']) 'Preview designer display or status missing.'
    $imageMethod = $imagePreview.GetType().GetMethod('TryPreviewImage', [Reflection.BindingFlags]'Instance,Public')
    Assert-Check ($null -ne $imageMethod) 'Image preview method missing.'
    $png = Join-Path $fixtureDir 'ordinary.png'
    $bitmap = New-Object System.Drawing.Bitmap(24, 16)
    try { $bitmap.Save($png, [System.Drawing.Imaging.ImageFormat]::Png) }
    finally { $bitmap.Dispose() }
    Assert-Check ([bool]$imageMethod.Invoke($imagePreview, [object[]]@($png.PSObject.BaseObject))) 'Ordinary image preview failed.'
    $picture = Get-Field $imagePreview '_picture'
    $oldImage = $picture.Image
    $firstImageSummary = $imagePreview.ImageSummary
    Assert-Check ($firstImageSummary.Contains('ordinary.png') -and $firstImageSummary.Contains('24') -and $firstImageSummary.Contains('16')) 'Initial image identity missing.'
    Assert-Check ($null -ne $oldImage -and $oldImage.Width -eq 24 -and $oldImage.Height -eq 16) 'Displayed image size differs.'
    $fitMethod = $imagePreview.GetType().GetMethod('SetFit', [Reflection.BindingFlags]'Instance,Public')
    Assert-Check ($null -ne $fitMethod -and $picture.SizeMode -eq [System.Windows.Forms.PictureBoxSizeMode]::Zoom) 'Default fit mode differs.'
    [void]$fitMethod.Invoke($imagePreview, [object[]]@([bool]$false))
    Assert-Check ($picture.Dock -eq [System.Windows.Forms.DockStyle]::None -and $picture.SizeMode -eq [System.Windows.Forms.PictureBoxSizeMode]::Normal -and $picture.Width -eq 24 -and $picture.Height -eq 16 -and [object]::ReferenceEquals($oldImage, $picture.Image)) 'Thumbnail 1:1 mode changed source or size.'
    $scaleMethod = $imagePreview.GetType().GetMethod('SetThumbnailScale', [Reflection.BindingFlags]'Instance,Public')
    Assert-Check ($null -ne $scaleMethod) 'Public thumbnail scale method missing.'
    [void]$scaleMethod.Invoke($imagePreview, [object[]]@([int]200))
    Assert-Check ($picture.Width -eq 48 -and $picture.Height -eq 32 -and [object]::ReferenceEquals($oldImage, $picture.Image)) 'Display scaling changed bitmap identity or size.'
    [void]$scaleMethod.Invoke($imagePreview, [object[]]@([int]25))
    Assert-Check ($picture.Width -eq 6 -and $picture.Height -eq 4 -and -not (Get-Field $imagePreview '_zoomOut').Enabled) 'Minimum scale state differs.'
    [void]$scaleMethod.Invoke($imagePreview, [object[]]@([int]400))
    Assert-Check ($picture.Width -eq 96 -and $picture.Height -eq 64 -and -not (Get-Field $imagePreview '_zoomIn').Enabled) 'Maximum scale state differs.'
    [void]$fitMethod.Invoke($imagePreview, [object[]]@([bool]$true))
    Assert-Check ($picture.Dock -eq [System.Windows.Forms.DockStyle]::Fill -and $picture.SizeMode -eq [System.Windows.Forms.PictureBoxSizeMode]::Zoom) 'Fit mode not restored.'
    # 在真实 Settings 窗口内验证两栏宽度、可调整分隔条及缩小后的布局。
    $settings.Show()
    # 检查正式单 ROI 页面，仅检查布局与禁用状态，不执行设备操作。
    $pages.SelectedIndex = 1
    [System.Windows.Forms.Application]::DoEvents()
    $roiPage = $pages.TabPages[1].Controls['roiSettingsPage']
    Assert-Check ($null -ne $roiPage) 'Formal ROI page missing.'
    $roiLayout = $roiPage.Controls['roiLayout']
    $roiToolbar = $roiLayout.Controls['roiToolbar']
    Assert-Check ($roiToolbar.Controls.Count -eq 7) 'ROI toolbar item count differs.'
    foreach ($name in @('captureButton','importButton','viewResetButton')) {
        $button = $roiToolbar.Controls[$name]
        Assert-Check ($null -ne $button -and -not $button.Enabled) "Unconnected camera/model operation is available or missing: $name"
    }
    foreach ($name in @('roiResetButton','saveButton','importRoiConfigButton')) {
        $button = $roiToolbar.Controls[$name]
        Assert-Check ($null -ne $button -and $button.Enabled) "Local ROI draft command is missing or disabled: $name"
    }
    $roiViewport = $roiLayout.Controls['roiViewport']
    $viewportLayout = $roiViewport.Controls['viewportLayout']
    Assert-Check ($null -ne $viewportLayout.Controls['viewportNotice'] -and $null -eq $viewportLayout.Controls['ordinaryVtkRoi']) 'No-SDK ROI viewport state missing.'
    $roiProperties = $roiLayout.Controls['roiPropertyScroll']
    Assert-Check ($roiViewport.Width -gt 0 -and $roiViewport.Height -gt 0 -and $roiProperties.AutoScroll -and $roiProperties.Width -gt 0) 'ROI layout not reachable.'
    # 确认八个独立属性分组、三类步长和各自只读的显示状态。
    $propertyStack = $roiProperties.Controls['propertyStack']
    Assert-Check ($propertyStack.Controls.Count -eq 9) 'ROI property grouping differs.'
    foreach ($name in @('dimensionsGroup','positionGroup','orientationGroup','stepsGroup','translationGroup','rotationGroup','positiveStretchGroup','negativeStretchGroup')) {
        Assert-Check ($null -ne $propertyStack.Controls[$name]) "ROI group missing: $name"
    }
    $stepGroup = $propertyStack.Controls['stepsGroup']
    foreach ($name in @('translationStepValue','rotationStepValue','stretchStepValue')) {
        $value = $stepGroup.Controls[$name]
        Assert-Check ($value -is [System.Windows.Forms.NumericUpDown] -and $value.Value -eq 1) "ROI editable step input missing or incorrect: $name"
    }
    foreach ($name in @('translation','rotation','positiveStretch','negativeStretch')) {
        $group = $propertyStack.Controls[$name + 'Group']
        Assert-Check ($group.Controls.Count -eq 4) "ROI adjustment display differs: $name"
        foreach ($child in $group.Controls) {
            Assert-Check ($child -is [System.Windows.Forms.Label] -or $child -is [System.Windows.Forms.FlowLayoutPanel]) "Unexpected ROI operation control: $name"
        }
    }
    Save-Page $pages.TabPages[1] 'settings-roi-layout'
    # 本地 ROI 草稿交互：数值输入、轴向步进、重置、JSON 保存/导入及失败回滚。
    $lengthInput = $propertyStack.Controls['dimensionsGroup'].Controls['lengthValue']
    $centerXInput = $propertyStack.Controls['positionGroup'].Controls['centerXValue']
    $rotationZInput = $propertyStack.Controls['orientationGroup'].Controls['rotationZValue']
    $moveXCommands = $propertyStack.Controls['translationGroup'].Controls['moveXCommands']
    $rotateZCommands = $propertyStack.Controls['rotationGroup'].Controls['rotateRZCommands']
    $stretchXCommands = $propertyStack.Controls['positiveStretchGroup'].Controls['stretchXCommands']
    Assert-Check ($lengthInput -is [System.Windows.Forms.NumericUpDown] -and $centerXInput -is [System.Windows.Forms.NumericUpDown] -and $rotationZInput -is [System.Windows.Forms.NumericUpDown]) 'ROI editable geometry inputs missing.'
    $moveXCommands.Controls['moveXPlus'].PerformClick()
    $rotateZCommands.Controls['rotateRZPlus'].PerformClick()
    $stretchXCommands.Controls['stretchXPlus'].PerformClick()
    Assert-Check ($centerXInput.Value -eq 1 -and $rotationZInput.Value -eq 1 -and $lengthInput.Value -eq 1) 'ROI local axis stepping failed.'
    $roiPage.GetType().GetMethod('ResetRoiDraft', [Reflection.BindingFlags]'Instance,NonPublic').Invoke($roiPage, $null)
    Assert-Check ($centerXInput.Value -eq 0 -and $rotationZInput.Value -eq 0 -and $lengthInput.Value -eq 0) 'ROI local reset failed.'
    $centerXInput.Value = -12.5
    $lengthInput.Value = 42.75
    $roiStatus = Get-Field $roiPage 'roiStatus'
    $roiDraftPath = Join-Path $fixtureDir 'roi-draft.json'
    $saveDraft = $roiPage.GetType().GetMethod('SaveDraftToFile', [Reflection.BindingFlags]'Instance,NonPublic')
    $loadDraft = $roiPage.GetType().GetMethod('LoadDraftFromFile', [Reflection.BindingFlags]'Instance,NonPublic')
    Assert-Check ([bool]$saveDraft.Invoke($roiPage, [object[]]@($roiDraftPath.PSObject.BaseObject)) -and (Test-Path -LiteralPath $roiDraftPath)) 'ROI draft JSON save failed.'
    $centerXInput.Value = 99
    $lengthInput.Value = 88
    Assert-Check ([bool]$loadDraft.Invoke($roiPage, [object[]]@($roiDraftPath.PSObject.BaseObject))) 'ROI draft JSON import failed.'
    Assert-Check ($centerXInput.Value -eq -12.5 -and $lengthInput.Value -eq 42.75) 'ROI draft JSON values not restored.'
    $wrongUnitsPath = Join-Path $fixtureDir 'roi-draft-wrong-units.json'
    $wrongUnitsJson = [Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($roiDraftPath))
    $wrongUnitsJson['units']['length'] = 'inch'
    [IO.File]::WriteAllText($wrongUnitsPath, $wrongUnitsJson.ToString(), [Text.Encoding]::UTF8)
    Assert-Check (-not [bool]$loadDraft.Invoke($roiPage, [object[]]@($wrongUnitsPath.PSObject.BaseObject))) 'ROI draft with unsupported units was accepted.'
    Assert-Check ($centerXInput.Value -eq -12.5 -and $lengthInput.Value -eq 42.75) 'Wrong-unit ROI draft changed current values.'
    $badRoiDraft = Join-Path $fixtureDir 'roi-draft-invalid.json'
    '{"schemaVersion":1,"mode":"AABB","size":{"length":-1}}' | Set-Content -LiteralPath $badRoiDraft -Encoding UTF8
    Assert-Check (-not [bool]$loadDraft.Invoke($roiPage, [object[]]@($badRoiDraft.PSObject.BaseObject))) 'Invalid ROI draft accepted.'
    Assert-Check ($centerXInput.Value -eq -12.5 -and $lengthInput.Value -eq 42.75) 'Invalid ROI draft partially changed current values.'
    Assert-Check ($roiStatus.Text.Contains('未应用到三维模型') -or $roiStatus.Text.Contains('原草稿保持不变')) 'ROI draft status overclaimed model application.'
    $displayOptions = $propertyStack.Controls['roiDisplayOptions']
    $showProperties = $displayOptions.Controls['showProperties']
    $showAdjustments = $displayOptions.Controls['showAdjustments']
    Assert-Check ($showProperties.Checked -and $showAdjustments.Checked) 'Default ROI display options differ.'
    $showAdjustments.Checked = $false
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check (-not $propertyStack.Controls['translationGroup'].Visible -and $propertyStack.Controls['dimensionsGroup'].Visible) 'ROI adjustment display toggle not independent.'
    $showProperties.Checked = $false
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check (-not $propertyStack.Controls['dimensionsGroup'].Visible -and $roiViewport.Visible) 'ROI property display toggle hid viewport.'
    # 独占显示与分组展开是不同状态，恢复分栏不能重建或改变已有控件。
    $roiViewOnly = $roiToolbar.Controls['viewOnly']
    $previousWidth = $roiViewport.Width
    Assert-Check ($null -ne $roiViewOnly -and -not $roiViewOnly.Checked) 'ROI view-only default differs.'
    $roiViewOnly.Checked = $true
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check (-not $roiProperties.Visible -and $roiViewport.Width -gt $previousWidth -and $roiLayout.ColumnStyles[1].Width -eq 0) 'ROI exclusive display layout differs.'
    $roiViewOnly.Checked = $false
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($roiProperties.Visible -and $roiLayout.ColumnStyles[1].Width -eq 340 -and -not $showProperties.Checked -and -not $showAdjustments.Checked) 'ROI display restore lost group state.'
    $showProperties.Checked = $true
    $showAdjustments.Checked = $true
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($propertyStack.Controls['translationGroup'].Visible -and $propertyStack.Controls['dimensionsGroup'].Visible -and -not $roiToolbar.Controls['captureButton'].Enabled) 'Restoring display changed operation availability.'
    $priorSize = $settings.Size
    $settings.Size = New-Object System.Drawing.Size(860, 600)
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($roiViewport.Width -gt 0 -and $roiViewport.Height -gt 0 -and $roiProperties.AutoScroll -and $roiProperties.Width -gt 0) 'Compact ROI layout lost a panel.'
    Assert-Check ($propertyStack.Height -gt $roiProperties.ClientSize.Height) 'Compact ROI property scrolling unavailable.'
    Save-Page $pages.TabPages[1] 'settings-roi-layout-compact'
    $settings.Size = $priorSize
    [System.Windows.Forms.Application]::DoEvents()
    $pages.SelectedIndex = 2
    $nested.SelectedIndex = 0
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($ordinary3d.Panel1.Width -ge 200 -and $ordinary3d.Panel2.Width -ge 260 -and -not $ordinary3d.IsSplitterFixed) '3D shared layout differs.'
    $ordinary3d.SplitterDistance = 320
    [System.Windows.Forms.Application]::DoEvents()
    Save-Page $nested.TabPages[0] 'settings-ordinary-3d'
    $detail3d.SelectedTab = $detail3d.TabPages['operatorOverview']
    [System.Windows.Forms.Application]::DoEvents()
    $viewOnly3d = $operator3d.Controls['operatorFileBar'].Controls['viewOnly']
    $viewOnly2d = $operator2d.Controls['operatorFileBar'].Controls['viewOnly']
    $viewOnly3d.Checked = $true
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($ordinary3d.Panel1Collapsed -and -not $ordinary2d.Panel1Collapsed -and -not $viewOnly2d.Checked) '3D display-only state crossed tabs.'
    $operator3d.Controls['operatorFileBar'].Controls['browseDocuments'].PerformClick()
    Assert-Check (-not $ordinary3d.Panel1Collapsed -and -not $viewOnly3d.Checked -and $ordinary3d.SplitterDistance -eq 320) 'Document navigation did not restore 3D split.'
    Assert-Check ($detail3d.SelectedTab.Name -eq 'operatorDocuments' -and $detail2d.SelectedTab.Name -eq 'operatorDocuments') 'Browse document navigation differs.'
    $clearText = $firstPreview.GetType().GetMethod('ClearPreview', [Reflection.BindingFlags]'Instance,NonPublic')
    [void]$clearText.Invoke($firstPreview, $null)
    Assert-Check ($firstFilePath.Text.Length -eq 0 -and $firstSearch.Text.Length -eq 0 -and -not (Get-Field $firstPreview '_copyRaw').Enabled -and -not (Get-Field $firstPreview '_copyNode').Enabled -and -not (Get-Field $firstPreview '_findNext').Enabled -and $secondFilePath.Text -ceq $secondPath) 'Clear preview retained commands or affected another tab.'
    $nested.SelectedIndex = 1
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($ordinary3d.SplitterDistance -eq 320 -and $ordinary2d.SplitterDistance -ne 320) 'Independent display widths crossed tabs.'
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($ordinary2d.Panel1.Width -ge 200 -and $ordinary2d.Panel2.Width -gt $ordinary2d.Panel1.Width -and -not $ordinary2d.IsSplitterFixed) 'Default two-column layout differs.'
    $ordinary2d.SplitterDistance = 340
    [System.Windows.Forms.Application]::DoEvents()
    $viewOnly2d.Checked = $true
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($ordinary2d.Panel1Collapsed -and -not $ordinary3d.Panel1Collapsed -and [object]::ReferenceEquals($oldImage, $picture.Image)) '2D display-only state changed image or other tab.'
    $viewOnly2d.Checked = $false
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check (-not $ordinary2d.Panel1Collapsed -and $ordinary2d.SplitterDistance -eq 340 -and $detail2d.SelectedTab.Name -eq 'operatorDocuments') '2D split restore lost browsing state.'
    Assert-Check ($ordinary2d.Panel1.Width -eq 340 -and $picture.Image -ne $null) 'Split resize changed image or left width.'
    Save-Page $nested.TabPages[1] 'settings-ordinary-2d'
    # 第二份普通图片具有独立资源、显示倍率及清空行为；不生成或计算视觉结果。
    $otherPng = Join-Path $fixtureDir 'ordinary-second.png'
    $secondBitmap = New-Object System.Drawing.Bitmap(12, 8)
    try { $secondBitmap.Save($otherPng, [System.Drawing.Imaging.ImageFormat]::Png) }
    finally { $secondBitmap.Dispose() }
    $comparison.ShowComparison = $true
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($comparisonPreview.Visible -and $comparisonPreview.Width -gt 0 -and $comparisonPreview.Height -gt 0) 'Comparison second view not visible.'
    Assert-Check ([bool]$imageMethod.Invoke($comparisonPreview, [object[]]@($otherPng.PSObject.BaseObject))) 'Second ordinary image preview failed.'
    $otherPicture = Get-Field $comparisonPreview '_picture'
    $otherImage = $otherPicture.Image
    Assert-Check ($comparisonPreview.ImageSummary.Contains('ordinary-second.png') -and $imagePreview.ImageSummary -ceq $firstImageSummary) 'Comparison identity crossed views.'
    Assert-Check ($otherImage.Width -eq 12 -and $otherImage.Height -eq 8 -and [object]::ReferenceEquals($oldImage, $picture.Image)) 'Comparison load crossed views.'
    $comparisonPreview.SetThumbnailScale(200)
    Assert-Check ($otherPicture.Width -eq 24 -and $otherPicture.Height -eq 16 -and $picture.SizeMode -eq [System.Windows.Forms.PictureBoxSizeMode]::Zoom) 'Comparison zoom crossed views.'
    $comparison.ShowComparison = $false
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check (-not $comparisonPreview.Visible -and [object]::ReferenceEquals($otherImage, $otherPicture.Image)) 'Comparison hide discarded image.'
    $comparison.ShowComparison = $true
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($comparisonPreview.Visible -and [object]::ReferenceEquals($otherImage, $otherPicture.Image)) 'Comparison restore lost image.'
    $comparisonPreview.ClearPicture()
    Assert-Check ($imagePreview.ImageSummary -ceq $firstImageSummary -and -not $comparisonPreview.ImageSummary.Contains('ordinary-second.png')) 'Clearing second identity affected first image.'
    Assert-Check ($null -eq $otherPicture.Image -and [object]::ReferenceEquals($oldImage, $picture.Image)) 'Comparison clear affected first image.'
    $comparison.ShowComparison = $false
    [System.Windows.Forms.Application]::DoEvents()
    $settings.Size = New-Object System.Drawing.Size(860, 600)
    [System.Windows.Forms.Application]::DoEvents()
    Assert-Check ($ordinary2d.Panel1.Width -ge 200 -and $ordinary2d.Panel2.Width -ge 260 -and $picture.Width -gt 0) 'Compact layout lost a panel.'
    Save-Page $nested.TabPages[1] 'settings-ordinary-2d-compact'
    Remove-Item -LiteralPath $png -Force
    Assert-Check (-not (Test-Path -LiteralPath $png)) 'Image preview retained source file.'
    Assert-Check (-not [bool]$imageMethod.Invoke($imagePreview, [object[]]@($png.PSObject.BaseObject))) 'Missing image accepted.'
    Assert-Check ([object]::ReferenceEquals($oldImage, $picture.Image)) 'Failed preview replaced prior image.'
    Assert-Check ($imagePreview.ImageSummary -ceq $firstImageSummary -and $imagePreview.StatusText.Contains('失败')) 'Failed preview lost prior image identity or feedback.'
    $clear = $imagePreview.GetType().GetMethod('ClearPicture', [Reflection.BindingFlags]'Instance,Public')
    [void]$clear.Invoke($imagePreview, $null)
    Assert-Check ($null -eq $picture.Image -and $secondText.Text -ceq '{"title":"second"}') 'Clear image affected ordinary text.'
    Assert-Check (-not (Get-Field $imagePreview '_actualButton').Enabled -and -not (Get-Field $imagePreview '_fitButton').Enabled -and -not (Get-Field $imagePreview '_zoomOut').Enabled -and -not (Get-Field $imagePreview '_zoomIn').Enabled) 'Empty image view retained active display buttons.'
    'PASS SettingsOrdinaryTextPages' | Set-Content -LiteralPath (Join-Path $results 'ordinary-text-pages.log') -Encoding UTF8
}
finally {
    $settings.Dispose()
    Remove-Item -LiteralPath $fixtureDir -Recurse -Force
}

$form = New-Object System.Windows.Forms.Form
$page = $null
try {
    $form.ClientSize = New-Object System.Drawing.Size(1280, 800)
    $page = New-Object FireflyLite.Application.Settings.DeviceSettings.Views.DeviceSettingsPage
    $form.Controls.Add($page)
    $form.Show()
    [System.Windows.Forms.Application]::DoEvents()

    # 5、验证实际设备树文本及选中身份；不提供任何真实设备地址或配置参数。
    $item = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.DeviceListItem
    $item.Id = 'C0'
    $item.Key = 'fixture'
    $item.Name = 'Offline fixture'
    $item.Kind = [FireflyLite.Application.Settings.DeviceSettings.ViewModels.DeviceKind]::Camera
    $item.HasDeviceFile = $true
    $item.ConfiguredEnabled = $false
    $items = New-Object 'System.Collections.Generic.List[FireflyLite.Application.Settings.DeviceSettings.ViewModels.DeviceListItem]'
    $items.Add($item)
    $page.ShowDevices($items, 'C0')
    $tree = Get-Field $page '_tree'
    Assert-Check ($page.SelectedDeviceId -ceq 'C0') 'Tree selection differs.'
    Assert-Check ($tree.SelectedNode.Text.Contains('配置禁用')) 'Offline configuration caption missing.'

    # 6、验证未知布局的完整只读摘要、滚动设置以及正式主题颜色。
    $detail = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.DeviceDetail
    $detail.Key = 'fixture'
    $detail.Title = 'Offline fixture'
    $detail.StatusText = '人工离线资源'
    $row = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceRow
    $row.Id = 'Intrinsic'
    $row.TypeText = '内参'
    $detail.Resources.Add($row)
    $page.ShowDevice($detail, 'Intrinsic')

    $content = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceContent
    $content.OfflineSummary = "人工离线摘要" + [Environment]::NewLine + '未知成像类型'
    $page.ShowResourceContent($content)
    $summary = Get-Field $page '_offlineSummary'
    Assert-Check ($summary.Visible -and $summary.ReadOnly -and $summary.Multiline) 'Summary is not visible and read-only.'
    Assert-Check ($summary.Dock -eq [System.Windows.Forms.DockStyle]::Fill) 'Summary-only layout differs.'
    Assert-Check ($summary.ScrollBars -eq [System.Windows.Forms.ScrollBars]::Vertical) 'Summary scroll setting differs.'
    $theme = [FireflyLite.Application.UI.Theming.FireflyTheme]
    Assert-Check ($summary.BackColor.ToArgb() -eq $theme::ContentBack.ToArgb()) 'Summary background differs from shared theme.'
    Assert-Check ($summary.ForeColor.ToArgb() -eq $theme::Text.ToArgb()) 'Summary foreground differs from shared theme.'
    Save-Page $page 'offline-summary'

    # 7、只改变窗口尺寸并记录布局证据，不修改实际标定数据。
    $form.ClientSize = New-Object System.Drawing.Size(1000, 700)
    Save-Page $page 'offline-summary-compact'
    Assert-Check ($summary.Width -gt 0 -and $summary.Height -gt 0 -and $summary.Visible) 'Compact summary is not reachable.'

    # 8、验证切换为空资源时旧摘要隐藏，避免残留上一资源的信息。
    $empty = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceContent
    $empty.Message = '未配置资源'
    $page.ShowResourceContent($empty)
    Assert-Check (-not $summary.Visible) 'Previous summary still visible after resource switch.'
    Save-Page $page 'offline-empty-resource'
    'PASS SettingsPageOfflineDisplay' | Set-Content -LiteralPath (Join-Path $results 'page-checks.log') -Encoding UTF8

    # 9、以真正的人工内参 DTO 进入页面编辑态，而不只注入摘要文本。
    # 不设置矩阵、畸变或设备参数；不创建 Presenter 或编辑会话。
    $page.SetEditMode($true, $false)
    $save = Get-Field $page '_saveButton'
    $cancel = Get-Field $page '_cancelButton'
    Assert-Check ($save.Visible -and -not $save.Enabled -and $cancel.Enabled -and -not $tree.Enabled) 'Initial edit command state differs.'

    $intrinsic = New-Object FireflyLite.Model.Devices.CameraIntrinsicConfig
    $intrinsic.Brand = 'Fixture'
    $intrinsic.CameraType = 'Unknown'
    $intrinsic.Cameras = New-Object 'System.Collections.Generic.List[FireflyLite.Model.Devices.CameraIntrinsicUnit]'
    $first = New-Object FireflyLite.Model.Devices.CameraIntrinsicUnit
    $first.Name = 'Original name'
    $intrinsic.Cameras.Add($first)
    $draftContent = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceContent
    $draftContent.Data = $intrinsic
    $page.ShowResourceContentFromDraft($draftContent)
    Assert-Check ($summary.Visible -and $summary.ReadOnly -and $summary.Text.Contains('未知成像类型') -and $summary.Text.Contains('Original name')) 'Unknown layout did not remain read-only.'
    $slot = ''
    $model = $null
    Assert-Check (-not $page.TryCollectActiveResource([ref]$slot, [ref]$model)) 'Unknown layout produced a collected model.'
    Assert-Check ($slot -ceq 'Intrinsic' -and $null -eq $model) 'Unexpected collected slot or model.'
    Save-Page $page 'offline-editor-unknown'

    # 10、固定长度控件无法表达的额外条目必须保留；同时确认只读摘要不触发草稿事件。
    $intrinsic.CameraType = 'Stereo'
    foreach ($name in @('Second entry', 'Extra entry')) {
        $unit = New-Object FireflyLite.Model.Devices.CameraIntrinsicUnit
        $unit.Name = $name
        $intrinsic.Cameras.Add($unit)
    }
    $page.ShowResourceContentFromDraft($draftContent)
    Assert-Check ($summary.Visible -and $summary.ReadOnly -and $summary.Text.Contains('额外条目') -and $summary.Text.Contains('Extra entry')) 'Extra entry not displayed in restricted editor.'
    $slot = ''
    $model = $null
    Assert-Check (-not $page.TryCollectActiveResource([ref]$slot, [ref]$model)) 'Restricted editor produced a collected model.'
    Assert-Check ($intrinsic.Cameras.Count -eq 3 -and $intrinsic.Cameras[0].Name -ceq 'Original name' -and $intrinsic.Cameras[2].Name -ceq 'Extra entry') 'Source entry identity changed.'
    $script:offlineDraftEvents = 0
    $handler = [System.EventHandler]{ param($sender, $eventArgs) $script:offlineDraftEvents++ }
    $page.add_DraftChanged($handler)
    try {
        $previousText = $summary.Text
        $summary.Text = $previousText + [Environment]::NewLine + '人工展示变化'
        Assert-Check ($script:offlineDraftEvents -eq 0) 'Read-only summary generated a draft event.'
        $summary.Text = $previousText
    }
    finally { $page.remove_DraftChanged($handler) }
    Save-Page $page 'offline-editor-extra'

    # 11、退出编辑并切换空资源后，恢复浏览命令与树状态；不执行任何保存。
    $page.SetEditMode($false, $false)
    $page.ShowResourceContent($empty)
    Assert-Check ($tree.Enabled -and -not $save.Enabled -and -not $cancel.Enabled -and -not $summary.Visible) 'Browse state was not restored.'
    Save-Page $page 'offline-editor-exit'
    'PASS SettingsPageOfflineEditorRestriction' | Set-Content -LiteralPath (Join-Path $results 'editor-checks.log') -Encoding UTF8

    # 12、用两个纯文本展示页验证真实按钮导航事件时序，不创建编辑会话或保存数据。
    $otherRow = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceRow
    $otherRow.Id = 'Device'
    $otherRow.TypeText = '设备文件'
    $detail.Resources.Add($otherRow)
    $page.ShowDevice($detail, 'Intrinsic')
    $page.ShowResourceContent($content)
    $button = Get-Field $page '_navDevice'
    $script:resourceBefore = 0
    $script:resourceAfter = 0
    $script:cancelNavigation = $true
    $script:oldIdentity = $null
    $script:newIdentity = $null
    $script:oldText = $null
    $script:afterIdentity = $null
    $script:requestOld = $null
    $script:requestNew = $null
    $beforeHandler = [System.EventHandler[FireflyLite.Application.Settings.DeviceSettings.Views.ResourceChangingEventArgs]]{
        param($sender, $eventArgs)
        $script:resourceBefore++
        $script:oldIdentity = $sender.ActiveResourceSlot
        $script:requestOld = $eventArgs.PreviousId
        $script:requestNew = $eventArgs.NextId
        $script:oldText = (Get-Field $sender '_offlineSummary').Text
        $eventArgs.Cancel = $script:cancelNavigation
        # 同步回调再次触发目标按钮，必须被重入保护拦截。
        (Get-Field $sender '_navDevice').PerformClick()
    }
    $afterHandler = [System.EventHandler[FireflyLite.Application.Settings.DeviceSettings.Views.ItemEventArgs]]{
        param($sender, $eventArgs)
        $script:resourceAfter++
        $script:afterIdentity = $sender.ActiveResourceSlot
        $script:newIdentity = $eventArgs.Id
        $nextContent = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceContent
        $nextContent.OfflineSummary = '目标离线文本'
        $sender.ShowResourceContent($nextContent)
    }
    $page.add_ResourceChanging($beforeHandler)
    $page.add_ResourceSelected($afterHandler)
    try {
        # 13、取消切换保留旧选中标识和旧摘要，不发出切换完成通知。
        $button.PerformClick()
        Assert-Check ($script:resourceBefore -eq 1 -and $script:resourceAfter -eq 0) 'Canceled navigation emitted incorrect events.'
        Assert-Check ($page.ActiveResourceSlot -ceq 'Intrinsic' -and $summary.Text -ceq $content.OfflineSummary) 'Canceled navigation changed the old page.'
        Assert-Check ($script:oldIdentity -ceq 'Intrinsic' -and $script:requestOld -ceq 'Intrinsic' -and $script:requestNew -ceq 'Device' -and $script:oldText -ceq $content.OfflineSummary) 'Pre-change event did not observe the old page.'
        Save-Page $page 'offline-navigation-canceled'

        # 14、允许切换时先发生一次前置通知，再发生一次完成通知；重复点击不再通知。
        $script:cancelNavigation = $false
        $button.PerformClick()
        Assert-Check ($script:resourceBefore -eq 2 -and $script:resourceAfter -eq 1) 'Accepted navigation emitted incorrect events.'
        Assert-Check ($script:afterIdentity -ceq 'Device' -and $script:newIdentity -ceq 'Device' -and $page.ActiveResourceSlot -ceq 'Device' -and $summary.Text -ceq '目标离线文本') 'Post-change identity or content differs.'
        $button.PerformClick()
        Assert-Check ($script:resourceBefore -eq 2 -and $script:resourceAfter -eq 1) 'Repeated selected tab emitted navigation events.'
        Save-Page $page 'offline-navigation-accepted'
        'PASS SettingsPageOfflineNavigation' | Set-Content -LiteralPath (Join-Path $results 'navigation-checks.log') -Encoding UTF8
    }
    finally {
        $page.remove_ResourceChanging($beforeHandler)
        $page.remove_ResourceSelected($afterHandler)
    }

    # HW-C06：用真实列表构建器和页面验证多相机人工资料，不加载实际设备配置。
    $assembly = New-Object FireflyLite.Model.Devices.DeviceAssembly
    $fixtures = @(
        @{ Key = 'fixture-a'; Brand = 'KWM'; Layout = 'Mono' },
        @{ Key = 'fixture-b'; Brand = 'RVBUST'; Layout = 'Mono' },
        @{ Key = 'fixture-c'; Brand = 'RVBUST'; Layout = 'Stereo' },
        @{ Key = 'fixture-a'; Brand = 'Fixture'; Layout = 'Unknown' }
    )
    foreach ($fixture in $fixtures) {
        $camera = New-Object FireflyLite.Model.Devices.CameraAssembly
        $camera.Key = $fixture.Key
        $camera.Device = New-Object FireflyLite.Model.Devices.CameraDeviceFile
        $camera.Device.Key = $fixture.Key
        $camera.Device.Name = '同名资料'
        $camera.Device.Brand = $fixture.Brand
        $camera.Device.CameraType = $fixture.Layout
        $assembly.Cameras.Add($camera)
    }
    $missing = New-Object FireflyLite.Model.Devices.CameraAssembly
    $missing.Key = 'missing'
    $assembly.Cameras.Add($missing)
    $builder = [FireflyLite.Application.Settings.DeviceSettings.ViewModels.DeviceSettingsViewModelBuilder]
    $multiItems = $builder::BuildDeviceList($assembly)
    $form.ClientSize = New-Object System.Drawing.Size(1280, 800)
    $page.ShowDevices($multiItems, 'C3')
    $group = $tree.Nodes[1]
    Assert-Check ($tree.Nodes.Count -eq 2 -and $group.Text -ceq '相机（5）' -and $group.Nodes.Count -eq 5) 'Multi-camera group differs.'
    Assert-Check ($page.SelectedDeviceId -ceq 'C3' -and $tree.SelectedNode.Tag.Id -ceq 'C3') 'Duplicate row selection differs.'

    # 1、核对真实树节点与原始行身份；不依靠截图或仅比较总数。
    for ($i = 0; $i -lt 5; $i++) {
        Assert-Check ($group.Nodes[$i].Tag.Id -ceq "C$i") "Camera row order differs: $i"
    }
    Assert-Check ($group.Nodes[0].Text.Contains('[fixture-a]') -and $group.Nodes[0].Text.Contains('[C0]') -and $group.Nodes[3].Text.Contains('[C3]') -and $group.Nodes[0].Text -cne $group.Nodes[3].Text) 'Duplicate camera captions differ from reviewed identity rules.'
    Assert-Check ($group.Nodes[1].Text.Contains('[fixture-b]') -and $group.Nodes[2].Text.Contains('[fixture-c]') -and $group.Nodes[4].Text.Contains('配置缺失')) 'Camera captions lost source identity or missing state.'
    Assert-Check ($group.Nodes[0].ForeColor.ToArgb() -eq $group.Nodes[3].ForeColor.ToArgb() -and $group.Nodes[0].ForeColor.ToArgb() -eq $group.Nodes[4].ForeColor.ToArgb() -and $group.Nodes[0].ForeColor.ToArgb() -ne $group.Nodes[1].ForeColor.ToArgb()) 'Existing diagnostic color is not preserved.'

    # HW-M04a：直接检查真实树节点的厂家/成像声明及完整文字提示。
    Assert-Check ($tree.ShowNodeToolTips) 'Full device caption tooltips are disabled.'
    $expectedCaptions = @('KWM · 单目', 'RVBUST · 单目', 'RVBUST · 双目', 'Fixture · Unknown', '配置缺失')
    for ($i = 0; $i -lt $expectedCaptions.Count; $i++) {
        $node = $group.Nodes[$i]
        Assert-Check ($node.Text.Contains($expectedCaptions[$i]) -and $node.ToolTipText -ceq $node.Text) "Camera caption or tooltip differs: $i"
    }

    # 2、通过正式详情构建器获取摘要，仅传递展示文本，不绑定任何可编辑设备对象。
    foreach ($index in @(3, 2, 1, 0)) {
        $id = "C$index"
        $page.ShowDevices($multiItems, $id)
        $cameraDetail = $builder::BuildDetail($assembly, $id)
        $deviceRow = @($cameraDetail.Resources | Where-Object { $_.Id -ceq 'Device' })[0]
        $page.ShowDevice($cameraDetail, 'Device')
        $readOnlyContent = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceContent
        $readOnlyContent.OfflineSummary = $deviceRow.Content.OfflineSummary
        $page.ShowResourceContent($readOnlyContent)
        Assert-Check ($page.SelectedDeviceId -ceq $id -and $page.ActiveResourceSlot -ceq 'Device' -and $summary.Visible -and $summary.ReadOnly -and $summary.Text -ceq $deviceRow.Content.OfflineSummary) "Camera summary or selection differs: $id"
        # HW-M03：真实页面摘要来自公共资料描述，并明确未经实机验证。
        Assert-Check ($summary.Text.Contains('原始声明：') -and $summary.Text.Contains('实际设备支持未验证')) 'Shared camera description is incomplete.'
        switch ($index) {
            3 { Assert-Check ($summary.Text.Contains('未知配置格式') -and $summary.Text.Contains('未知成像类型')) 'Unknown camera description replaced.'; Save-Page $page 'offline-multi-camera-unknown' }
            2 { Assert-Check ($summary.Text.Contains('Rvb') -and $summary.Text.Contains('双目')) 'Stereo description missing.'; Save-Page $page 'offline-multi-camera-stereo' }
            1 { Assert-Check ($summary.Text.Contains('Rvb') -and $summary.Text.Contains('单目')) 'Rvb mono description missing.' }
            0 { Assert-Check ($summary.Text.Contains('Kwm') -and $summary.Text.Contains('单目')) 'Kwm mono description missing.' }
        }
    }
    $page.ShowDevices($multiItems, 'C4')
    $missingDetail = $builder::BuildDetail($assembly, 'C4')
    $page.ShowDevice($missingDetail, 'Device')
    $missingRow = @($missingDetail.Resources | Where-Object { $_.Id -ceq 'Device' })[0]
    $page.ShowResourceContent($missingRow.Content)
    Assert-Check ($page.SelectedDeviceId -ceq 'C4' -and -not $summary.Visible) 'Previous summary leaked into missing camera document.'
    Save-Page $page 'offline-multi-camera-missing'
    'PASS SettingsPageMultiCameraOfflineDisplay' | Set-Content -LiteralPath (Join-Path $results 'multi-camera-checks.log') -Encoding UTF8

    # HW-M04b：复用真实全局装配控件，检查完整统计文案及窄窗口只读布局。
    $galvoFixture = New-Object FireflyLite.Model.Devices.GalvoAssembly
    $galvoFixture.Key = 'fixture-g'
    $assembly.Galvos.Add($galvoFixture)
    $overview = $builder::BuildAssemblyView($assembly, 'fixture.json')
    $page.ShowDevices($builder::BuildDeviceList($assembly), 'Assembly')
    $overviewContent = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.ResourceContent
    $overviewContent.Data = $overview
    $page.ShowResourceContent($overviewContent)
    $assemblyControl = Get-Field $page '_DeviceAssembly'
    $overviewSummary = Get-Field $assemblyControl '_summary'
    # HW-M04c：检查实际全局表行与同一次设备树投影的完整身份一致。
    $cameraGrid = Get-Field $assemblyControl '_cameras'
    $galvoGrid = Get-Field $assemblyControl '_galvos'
    Assert-Check ($cameraGrid.Rows.Count -eq 5 -and $galvoGrid.Rows.Count -eq 1) 'Assembly tables lost configuration rows.'
    for ($i = 0; $i -lt 5; $i++) {
        $cell = $cameraGrid.Rows[$i].Cells[0]
        Assert-Check ($cell.Value -ceq $tree.Nodes[1].Nodes[$i].Text -and $cell.ToolTipText -ceq $cell.Value) "Assembly camera row identity differs: $i"
    }
    Assert-Check ($galvoGrid.Rows[0].Cells[0].Value -ceq $tree.Nodes[2].Nodes[0].Text) 'Assembly galvo row identity differs.'
    Assert-Check ($page.SelectedDeviceId -ceq 'Assembly' -and $assemblyControl.Visible -and $overviewSummary.Visible) 'Assembly overview is not selected.'
    Assert-Check ($overviewSummary.ReadOnly -and $overviewSummary.Multiline -and $overviewSummary.WordWrap -and $overviewSummary.ScrollBars -eq [System.Windows.Forms.ScrollBars]::Vertical) 'Assembly summary cannot display multiline read-only text.'
    Assert-Check ($overviewSummary.Text -ceq $overview.Summary -and $overviewSummary.Lines.Count -eq 3 -and $overviewSummary.Text.Contains('5 条相机配置') -and $overviewSummary.Text.Contains('1 条振镜配置') -and $overviewSummary.Text.Contains('文件缺失 2') -and $overviewSummary.Text.Contains('重复 Key 条目 2')) 'Assembly summary lost inventory statistics.'
    Save-Page $page 'offline-assembly-overview'
    $form.ClientSize = New-Object System.Drawing.Size(1000, 700)
    Save-Page $page 'offline-assembly-overview-compact'
    Assert-Check ($overviewSummary.Width -gt 0 -and $overviewSummary.Height -gt 24 -and $overviewSummary.Text -ceq $overview.Summary) 'Compact assembly summary layout differs.'
    # 配置身份缺失及文件声明差异：只检查人工资料的节点文字与现有诊断色。
    $identityFixture = New-Object FireflyLite.Model.Devices.DeviceAssembly
    $blankCamera = New-Object FireflyLite.Model.Devices.CameraAssembly
    $blankCamera.Key = ' '
    $blankCamera.Device = New-Object FireflyLite.Model.Devices.CameraDeviceFile
    $blankCamera.Device.Key = 'source'
    $blankCamera.Device.Name = '资料'
    $identityFixture.Cameras.Add($blankCamera)
    $identityGalvo = New-Object FireflyLite.Model.Devices.GalvoAssembly
    $identityGalvo.Key = 'fixture'
    $identityGalvo.Device = New-Object FireflyLite.Model.Devices.GalvoDeviceFile
    $identityGalvo.Device.Key = 'Fixture'
    $identityGalvo.Device.Name = '资料'
    $identityFixture.Galvos.Add($identityGalvo)
    $page.ShowDevices($builder::BuildDeviceList($identityFixture), 'Assembly')
    $overviewContent.Data = $builder::BuildAssemblyView($identityFixture, 'fixture.json')
    $page.ShowResourceContent($overviewContent)
    $cameraNode = $tree.Nodes[1].Nodes[0]
    $galvoNode = $tree.Nodes[2].Nodes[0]
    Assert-Check ($cameraNode.Text.Contains('Key 缺失') -and $cameraNode.Text.Contains('[C0]') -and $cameraNode.Text.Contains('文件 Key 不一致（source）') -and $galvoNode.Text.Contains('文件 Key 不一致（Fixture）')) 'Identity diagnostics not displayed.'
    Assert-Check ($cameraNode.ForeColor.ToArgb() -eq $galvoNode.ForeColor.ToArgb() -and $cameraNode.ForeColor.ToArgb() -ne [System.Drawing.Color]::Empty.ToArgb()) 'Identity diagnostic colors differ.'
    Assert-Check ($cameraGrid.Rows[0].Cells[0].Value -ceq $cameraNode.Text -and $galvoGrid.Rows[0].Cells[0].Value -ceq $galvoNode.Text) 'Identity diagnostics diverged between tree and overview.'
    # 仅检查资料页面：有记录、读取失败、恢复空记录三种展示不得混淆。
    $issueGrid = Get-Field $page '_issueGrid'
    $noIssueLabel = Get-Field $page '_noIssueLabel'
    $collapseIssues = Get-Field $page '_collapseIssues'
    $expandIssues = Get-Field $page '_expandIssues'
    $issueFixture = New-Object 'System.Collections.Generic.List[FireflyLite.Application.Settings.DeviceSettings.ViewModels.IssueRow]'
    $issueRow = New-Object FireflyLite.Application.Settings.DeviceSettings.ViewModels.IssueRow
    $issueRow.DeviceText = 'fixture'
    $issueRow.Message = '人工资料问题'
    $issueFixture.Add($issueRow)
    $page.ShowIssues($issueFixture)
    Assert-Check ($issueGrid.Rows.Count -eq 1 -and $expandIssues.Text -ceq '配置诊断 · 1 项记录') 'Issue count or label differs.'
    $page.ShowLoadFailed('人工资料读取失败')
    Assert-Check ($issueGrid.Rows.Count -eq 0 -and $noIssueLabel.Text.Contains('读取失败') -and $expandIssues.Text -ceq '配置诊断不可用' -and $collapseIssues.Text.Contains('不可用')) 'Load failure was displayed as an empty successful diagnostic list.'
    $issueFixture.Clear()
    $page.ShowIssues($issueFixture)
    Assert-Check ($issueGrid.Rows.Count -eq 0 -and $noIssueLabel.Text -ceq '当前配置未记录装配问题。' -and $expandIssues.Text -ceq '配置诊断 · 0 项记录') 'Stale failure label persisted after new data.'
    'PASS SettingsPageAssemblyOverview' | Set-Content -LiteralPath (Join-Path $results 'assembly-overview-checks.log') -Encoding UTF8

}
finally {
    # 15、只释放测试窗体及其控件；不触发业务保存、连接或关闭设备。
    if ($null -ne $page) { $page.Dispose() }
    $form.Dispose()
}
