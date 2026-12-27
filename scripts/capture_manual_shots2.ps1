Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

$win32 = @"
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class Cap2 {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, int dwData, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
    public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const uint MOUSEEVENTF_LEFTUP   = 0x0004;
    public const uint MOUSEEVENTF_WHEEL    = 0x0800;
}
"@
Add-Type -TypeDefinition $win32
[void][Cap2]::SetProcessDPIAware()

$outDir = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\images'
# Move the gorgeous edit dialog shot captured previously into 06_edit_dialog.png
if (Test-Path "$outDir\03_main_focusing.png") {
    Move-Item -LiteralPath "$outDir\03_main_focusing.png" -Destination "$outDir\06_edit_dialog.png" -Force
}

$cfgPath = Join-Path $env:APPDATA 'FocusGuard\config.json'
$cfgBak = $null
if (Test-Path $cfgPath) {
    $cfgBak = [System.IO.File]::ReadAllText($cfgPath, [System.Text.UTF8Encoding]::new($false))
}

$shotCfg = @"
{
  "FocusMinutes": 45,
  "GraceSeconds": 1,
  "CountdownSeconds": 10,
  "TempAllowMinutes": 3,
  "SoundEnabled": false,
  "CustomSoundPath": "",
  "MinimizeToTrayOnClose": true,
  "Rules": [
    { "Id": "douyin", "Name": "抖音", "Keywords": "抖音, douyin", "ProcessNames": "douyin", "Enabled": true },
    { "Id": "bilibili", "Name": "B站", "Keywords": "哔哩哔哩, bilibili, B站", "ProcessNames": "bilibili", "Enabled": true },
    { "Id": "youtube", "Name": "YouTube", "Keywords": "youtube", "ProcessNames": "", "Enabled": true }
  ]
}
"@
[System.IO.File]::WriteAllText($cfgPath, $shotCfg, [System.Text.UTF8Encoding]::new($false))

function Get-FrameRect([IntPtr]$hwnd) {
    $r = New-Object Cap2+RECT
    $hr = [Cap2]::DwmGetWindowAttribute($hwnd, 9, [ref]$r, [System.Runtime.InteropServices.Marshal]::SizeOf($r))
    if ($hr -ne 0 -or ($r.Right - $r.Left) -le 0) {
        [void][Cap2]::GetWindowRect($hwnd, [ref]$r)
    }
    return $r
}

function Save-WindowShot([IntPtr]$hwnd, [string]$fileName) {
    [void][Cap2]::SetForegroundWindow($hwnd)
    Start-Sleep -Milliseconds 350
    $r = Get-FrameRect $hwnd
    $w = $r.Right - $r.Left
    $h = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($r.Left, $r.Top, 0, 0, (New-Object System.Drawing.Size($w, $h)))
    $g.Dispose()
    $bmp.Save((Join-Path $outDir $fileName), [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output "SAVED $fileName (${w}x${h})"
}

function Click-ByName([IntPtr]$hwnd, [string]$name) {
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    $el = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    if ($el -eq $null) { Write-Output "NOT_FOUND: $name"; return $false }
    $rect = $el.Current.BoundingRectangle
    $px = [int]($rect.Left + $rect.Width / 2)
    $py = [int]($rect.Top + $rect.Height / 2)
    [void][Cap2]::SetForegroundWindow($hwnd)
    [void][Cap2]::SetCursorPos($px, $py)
    Start-Sleep -Milliseconds 120
    [Cap2]::mouse_event([Cap2]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [Cap2]::mouse_event([Cap2]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 420
    return $true
}

Get-Process -Name FocusGuard -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 350

$exe = Join-Path (Split-Path -Parent $PSScriptRoot) 'release\FocusGuard.exe'
$proc = Start-Process -FilePath $exe -PassThru
$hwnd = [IntPtr]::Zero
for ($i = 0; $i -lt 40; $i++) {
    Start-Sleep -Milliseconds 250
    $p = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
    if ($p -and $p.MainWindowHandle -ne [IntPtr]::Zero) { $hwnd = $p.MainWindowHandle; break }
}
Start-Sleep -Milliseconds 700
[void][Cap2]::SetCursorPos(10, 10)
Start-Sleep -Milliseconds 200

# 1. Re-capture fixed 05_rules_bottom.png (and make sure SoundEnabled shows crisp enabled toggle)
[void](Click-ByName $hwnd '规则与设置')
Start-Sleep -Milliseconds 250
$r = Get-FrameRect $hwnd
[void][Cap2]::SetCursorPos([int](($r.Left + $r.Right)/2), [int](($r.Top + $r.Bottom)/2))
for ($s = 0; $s -lt 8; $s++) {
    [Cap2]::mouse_event([Cap2]::MOUSEEVENTF_WHEEL, 0, 0, -240, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 50
}
Start-Sleep -Milliseconds 400
Save-WindowShot $hwnd '05_rules_bottom.png'

# 2. Switch to Focus tab and click "开始专注" -> capture 03_main_focusing.png
[void](Click-ByName $hwnd '专注')
Start-Sleep -Milliseconds 250
[void](Click-ByName $hwnd '开始专注')
[void][Cap2]::SetCursorPos(10, 10)
Start-Sleep -Milliseconds 1100
Save-WindowShot $hwnd '03_main_focusing.png'

# 3. Create dummy window titled "哔哩哔哩 - 专注守卫效果演示" to trigger real overlay
$dummyForm = New-Object System.Windows.Forms.Form
$dummyForm.Text = '哔哩哔哩 - 专注守卫效果演示'
$dummyForm.Size = New-Object System.Drawing.Size(1120, 700)
$dummyForm.StartPosition = 'CenterScreen'
$dummyForm.BackColor = [System.Drawing.Color]::FromArgb(20, 28, 44)
$dummyForm.TopMost = $false
$lbl = New-Object System.Windows.Forms.Label
$lbl.Text = '模拟正在打开 B站 视频页面 — 背景自动半透明压暗并强制冷静倒计时'
$lbl.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
$lbl.Font = New-Object System.Drawing.Font('Microsoft YaHei UI', 14)
$lbl.AutoSize = $true
$lbl.Location = New-Object System.Drawing.Point(210, 315)
$dummyForm.Controls.Add($lbl)
$dummyForm.Show()
$dummyForm.Activate()
[void][Cap2]::SetForegroundWindow($dummyForm.Handle)
[System.Windows.Forms.Application]::DoEvents()

$overlayHwnd = [IntPtr]::Zero
for ($k = 0; $k -lt 30; $k++) {
    Start-Sleep -Milliseconds 250
    [System.Windows.Forms.Application]::DoEvents()
    $ov = [Cap2]::FindWindow($null, '专注守卫 - 拦截提示')
    if ($ov -ne [IntPtr]::Zero) {
        $overlayHwnd = $ov
        break
    }
}

if ($overlayHwnd -ne [IntPtr]::Zero) {
    Start-Sleep -Milliseconds 1600
    [System.Windows.Forms.Application]::DoEvents()
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $sbmp = New-Object System.Drawing.Bitmap($screen.Width, $screen.Height)
    $sg = [System.Drawing.Graphics]::FromImage($sbmp)
    $sg.CopyFromScreen($screen.Location, [System.Drawing.Point]::Empty, $screen.Size)
    $sg.Dispose()
    $targetW = 1280
    $targetH = [int]($screen.Height * ($targetW / $screen.Width))
    $small = New-Object System.Drawing.Bitmap($targetW, $targetH)
    $sg2 = [System.Drawing.Graphics]::FromImage($small)
    $sg2.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $sg2.DrawImage($sbmp, 0, 0, $targetW, $targetH)
    $sg2.Dispose()
    $sbmp.Dispose()
    $small.Save((Join-Path $outDir '07_overlay_block.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    $small.Dispose()
    Write-Output "SAVED 07_overlay_block.png (${targetW}x${targetH})"
} else {
    Write-Output 'WARN: Overlay not found via FindWindow'
}

$dummyForm.Close()
$dummyForm.Dispose()
Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

# Restore clean default user config
if ($cfgBak -ne $null) {
    [System.IO.File]::WriteAllText($cfgPath, $cfgBak, [System.Text.UTF8Encoding]::new($false))
} else {
    Remove-Item $cfgPath -ErrorAction SilentlyContinue
}
Write-Output 'CAP2_DONE'
