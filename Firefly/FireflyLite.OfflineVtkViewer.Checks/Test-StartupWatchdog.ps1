<#
.SYNOPSIS
  使用普通人工测试进程核对独立启动验收脚本，不加载 VTK。
#>
$ErrorActionPreference = 'Stop'
$runner = Join-Path $PSScriptRoot '..\FireflyLite.OfflineVtkViewer.Standalone\Run-StartupSmoke.ps1'
$root = Join-Path ([IO.Path]::GetTempPath()) ('offline-vtk-watchdog-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
try {
    # 1、生成一个普通控制台测试程序，运行模式仅由临时目录名决定。
    #    不把它作为 VTK 原生程序或真实渲染证据。
    $fixture = Join-Path $root 'Fixture.exe'
    Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Threading;
public static class SmokeProcessFixture
{
    public static int Main(string[] args)
    {
        if (args.Length != 1 || args[0] != "--startup-smoke") return 7;
        string mode = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory).Name;
        if (mode == "timeout")
        {
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pid.txt"),
                System.Diagnostics.Process.GetCurrentProcess().Id.ToString());
            Thread.Sleep(15000);
        }
        if (mode == "failure") return 9;
        if (mode != "missing") Console.WriteLine("Offline VTK empty viewport startup smoke passed.");
        if (mode == "stderr") Console.Error.WriteLine("Synthetic ordinary diagnostic.");
        return 0;
    }
}
'@ -OutputAssembly $fixture -OutputType ConsoleApplication

    # 2、每个目录独立复制一次临时程序，保持真实脚本的文件名及参数契约。
    $expected = [ordered]@{
        pass = ''
        failure = 'exit code 9'
        missing = 'success marker missing'
        stderr = 'reported standard error'
        timeout = 'timed out'
    }
    foreach ($mode in $expected.Keys) {
        $directory = Join-Path $root $mode
        New-Item -ItemType Directory -Path $directory | Out-Null
        $exe = Join-Path $directory 'FireflyLite.OfflineVtkViewer.exe'
        Copy-Item -LiteralPath $fixture -Destination $exe
        $failure = $null
        $limit = if ($mode -eq 'timeout') { 2 } else { 15 }
        try { & $runner -ViewerExe $exe -TimeoutSeconds $limit }
        catch { $failure = $_.Exception.Message }
        if ($expected[$mode] -eq '') {
            if ($null -ne $failure) { throw "Expected successful process: $failure" }
        }
        elseif ($null -eq $failure -or -not $failure.Contains($expected[$mode])) {
            throw "Unexpected result for $($mode): $failure"
        }
        # 3、超时路径必须实际终止刚启动的普通测试进程。
        if ($mode -eq 'timeout') {
            $pidFile = Join-Path $directory 'pid.txt'
            if (-not (Test-Path -LiteralPath $pidFile -PathType Leaf)) { throw 'Timeout fixture did not start.' }
            $fixtureId = [int](Get-Content -LiteralPath $pidFile -Raw)
            if (Get-Process -Id $fixtureId -ErrorAction SilentlyContinue) { throw 'Timeout fixture still running.' }
        }
        Write-Host "PASS watchdog-$mode"
    }
    Write-Host 'Standalone watchdog fixtures: 5 / 5 (not native VTK)'
}
finally { Remove-Item -LiteralPath $root -Recurse -Force }
