param(
    [string]$OutPath = (Join-Path $PSScriptRoot "栗子.exe"),
    [switch]$Run
)

$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $fx "csc.exe"
$wpf = Join-Path $fx "WPF"

if (-not (Test-Path $csc)) {
    Write-Error "未找到 .NET Framework 4.x 编译器: $csc"
    exit 1
}

Get-Process -Name "栗子" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

& $csc /nologo /utf8output /target:winexe /optimize+ `
    /out:$OutPath `
    /reference:"$wpf\PresentationCore.dll" `
    /reference:"$wpf\PresentationFramework.dll" `
    /reference:"$wpf\WindowsBase.dll" `
    /reference:"$fx\System.Xaml.dll" `
    (Join-Path $PSScriptRoot "Chestnut.cs") `
    (Join-Path $PSScriptRoot "Desktop.cs")

if ($LASTEXITCODE -ne 0) {
    Write-Error "编译失败，退出码: $LASTEXITCODE"
    exit $LASTEXITCODE
}

Write-Host "编译成功: $OutPath"
if ($Run) {
    $dir = Split-Path -Parent $OutPath
    Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{
        CommandLine = "`"$OutPath`""
        CurrentDirectory = $dir
    } | Out-Null
    Write-Host "已启动小栗子桌宠"
}