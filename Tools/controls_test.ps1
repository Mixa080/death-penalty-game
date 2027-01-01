param(
    [string]$Out = "D:\WAR\Build\controls.png"
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class U {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, UIntPtr extra);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    public const uint LEFTDOWN = 0x0002, LEFTUP = 0x0004, RIGHTDOWN = 0x0008, RIGHTUP = 0x0010;
}
"@

$proc = Get-Process -Name Rubezh -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $proc) { Write-Output "NO_PROCESS"; exit 1 }
$hwnd = $proc.MainWindowHandle
$shell = New-Object -ComObject WScript.Shell
$shell.AppActivate($proc.Id) | Out-Null
[U]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 900

# Активировать окно кликом в пустое место
[U]::SetCursorPos(960, 420) | Out-Null
Start-Sleep -Milliseconds 150
[U]::mouse_event([U]::LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
[U]::mouse_event([U]::LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 600

# Выбрать первый отряд
[System.Windows.Forms.SendKeys]::SendWait("1")
Start-Sleep -Milliseconds 500

# Приказ фронтом: зажать ПКМ и протянуть
[U]::SetCursorPos(700, 780) | Out-Null
Start-Sleep -Milliseconds 250
[U]::mouse_event([U]::RIGHTDOWN, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 200
for ($x = 720; $x -le 1240; $x += 40) {
    [U]::SetCursorPos($x, 780) | Out-Null
    Start-Sleep -Milliseconds 40
}
Start-Sleep -Milliseconds 200
[U]::mouse_event([U]::RIGHTUP, 0, 0, 0, [UIntPtr]::Zero)
Start-Sleep -Milliseconds 700

# Увести курсор из края и снять кадр
[U]::SetCursorPos(1500, 500) | Out-Null
Start-Sleep -Milliseconds 2500

$rect = New-Object U+RECT
[U]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
$w = $rect.Right - $rect.Left
$h = $rect.Bottom - $rect.Top
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
$g.Dispose()
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output "SAVED $Out ${w}x${h}"
