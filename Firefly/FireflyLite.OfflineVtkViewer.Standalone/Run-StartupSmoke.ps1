<#
.SYNOPSIS
  检查已经构建的独立 VTK 普通空视口程序，提供进程级超时及结果核对。
.DESCRIPTION
  仅启动指定的独立浏览器及 --startup-smoke，不打开模型或主应用。
  不构建、不配置原生 SDK，也不把进程退出等同于渲染正确性。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$ViewerExe,
    [ValidateRange(2, 120)][int]$TimeoutSeconds = 30
)
$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $ViewerExe
if ($file.PSIsContainer -or $file.Name -ne 'FireflyLite.OfflineVtkViewer.exe') {
    throw 'Expected the standalone offline VTK viewer executable.'
}

# 1、仅启动本次明确指定的独立程序；原生窗口仍按其正常模式显示。
$info = New-Object System.Diagnostics.ProcessStartInfo
$info.FileName = $file.FullName
$info.WorkingDirectory = $file.DirectoryName
$info.Arguments = '--startup-smoke'
$info.UseShellExecute = $false
$info.RedirectStandardOutput = $true
$info.RedirectStandardError = $true
$process = New-Object System.Diagnostics.Process
$process.StartInfo = $info
$started = $false
try {
    if (-not $process.Start()) { throw 'Offline VTK startup process did not start.' }
    $started = $true
    # 2、异步排空两个输出流，避免子进程因管道写满而无法退出。
    $stdout = $process.StandardOutput.ReadToEndAsync()
    $stderr = $process.StandardError.ReadToEndAsync()
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        throw "Offline VTK startup process timed out after $TimeoutSeconds seconds."
    }
    # 3、输出读取也有独立上限；不得在已经超时的输出流上无限等待。
    if (-not [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]@($stdout, $stderr), 3000)) {
        throw 'Offline VTK startup output drain timed out.'
    }
    $outText = $stdout.GetAwaiter().GetResult()
    $errText = $stderr.GetAwaiter().GetResult()
    if ($outText) { Write-Host ($outText.TrimEnd()) }
    if ($errText) { Write-Host ($errText.TrimEnd()) }
    # 4、退出码与原生程序明确报告的完成标记必须同时通过。
    if ($process.ExitCode -ne 0) {
        throw "Offline VTK startup failed with exit code $($process.ExitCode)."
    }
    if (($outText -split '\r?\n') -notcontains 'Offline VTK empty viewport startup smoke passed.') {
        throw 'Offline VTK startup success marker missing.'
    }
    if (-not [string]::IsNullOrWhiteSpace($errText)) {
        throw 'Offline VTK startup reported standard error.'
    }
    Write-Host 'PASS standalone empty viewport process acceptance'
}
finally {
    try {
        # 5、仅终止本脚本创建、尚未退出的独立浏览进程，不按进程名称杀死其他窗口。
        if ($started -and -not $process.HasExited) {
            try { $process.Kill() }
            catch [System.InvalidOperationException] {
                if (-not $process.HasExited) { throw }
            }
            if (-not $process.WaitForExit(3000)) { throw 'Unable to confirm standalone process termination.' }
        }
    }
    finally { $process.Dispose() }
}
