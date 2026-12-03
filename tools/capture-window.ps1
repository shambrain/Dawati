# Captures the foreground DawatiHub window (not the whole desktop) to a PNG.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\capture-window.ps1 `
#       -ProcessName DawatiHub -Path D:\DawatiForensics\working\ui-phase4\home-en.png
#
# The script becomes per-monitor DPI aware before reading the window rectangle. Without this,
# Windows virtualizes coordinates on a 125%/150% display and the capture silently crops the
# right and bottom of the window.

param(
    [string]$ProcessName = 'DawatiHub',
    [Parameter(Mandatory = $true)][string]$Path,
    [int]$Width = 0,
    [int]$Height = 0
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class CaptureWin32 {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT rect);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
"@

# PER_MONITOR_AWARE_V2 = -4. Fall back to system DPI awareness on older builds.
try {
    [CaptureWin32]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null
}
catch {
    [CaptureWin32]::SetProcessDPIAware() | Out-Null
}

$process = Get-Process $ProcessName -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $process) { throw "process '$ProcessName' is not running" }

[CaptureWin32]::ShowWindow($process.MainWindowHandle, 9) | Out-Null   # SW_RESTORE
[CaptureWin32]::SetForegroundWindow($process.MainWindowHandle) | Out-Null
Start-Sleep -Milliseconds 900

if ($Width -gt 0 -and $Height -gt 0) {
    # SWP_NOZORDER; place at 0,0 so a large test window stays fully on screen.
    [CaptureWin32]::SetWindowPos($process.MainWindowHandle, [IntPtr]::Zero, 0, 0, $Width, $Height, 0x0004) | Out-Null
    Start-Sleep -Milliseconds 900
}

$rect = New-Object CaptureWin32+RECT
if (-not [CaptureWin32]::GetWindowRect($process.MainWindowHandle, [ref]$rect)) {
    throw 'GetWindowRect failed'
}

$width = $rect.Right - $rect.Left
$height = $rect.Bottom - $rect.Top
if ($width -le 0 -or $height -le 0) { throw "invalid window rectangle ${width}x${height}" }

$bitmap = New-Object System.Drawing.Bitmap($width, $height)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, (New-Object System.Drawing.Size($width, $height)))
$directory = Split-Path $Path -Parent
if ($directory) { New-Item -ItemType Directory -Force -Path $directory | Out-Null }
$bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
$graphics.Dispose()
$bitmap.Dispose()

Write-Output "captured $width x $height -> $Path"
