Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

$win32 = @"
using System;
using System.Runtime.InteropServices;
public static class ShotWin32 {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int cmd);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, int dwData, UIntPtr dwExtraInfo);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);
    [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);
    public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    public const uint MOUSEEVENTF_LEFTUP   = 0x0004;
    public const uint MOUSEEVENTF_WHEEL    = 0x0800;
}
"@
Add-Type -TypeDefinition $win32
[void][ShotWin32]::SetProcessDPIAware()

$outDir = Join-Path (Split-Path -Parent $PSScriptRoot) 'docs\images'
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

# Backup existing user config
$cfgPath = Join-Path $env:APPDATA 'FocusGuard\config.json'
$cfgBak = $null
if (Test-Path $cfgPath) {
    $cfgBak = [System.IO.File]::ReadAllText($cfgPath, [System.Text.UTF8Encoding]::new($false))
}

# Write clean deterministic config for screenshots (muted during automated capture)
$shotCfg = @"
{
  "FocusMinutes": 45,
  "GraceSeconds": 2,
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
New-Item -ItemType Directory -Force -Path (Split-Path $cfgPath) | Out-Null
[System.IO.File]::WriteAllText($cfgPath, $shotCfg, [System.Text.UTF8Encoding]::new($false))

function Get-FrameRect([IntPtr]$hwnd) {
    $r = New-Object ShotWin32+RECT
    $hr = [ShotWin32]::DwmGetWindowAttribute($hwnd, 9, [ref]$r, [System.Runtime.InteropServices.Marshal]::SizeOf($r))
    if ($hr -ne 0 -or ($r.Right - $r.Left) -le 0) {
        [void][ShotWin32]::GetWindowRect($hwnd, [ref]$r)
    }
    return $r
}

function Save-WindowShot([IntPtr]$hwnd, [string]$fileName, [int]$pad = 0) {
    [void][ShotWin32]::SetForegroundWindow($hwnd)
    Start-Sleep -Milliseconds 320
    $r = Get-FrameRect $hwnd
    $x = [Math]::Max(0, $r.Left - $pad)
    $y = [Math]::Max(0, $r.Top - $pad)
    $w = ($r.Right - $r.Left) + $pad * 2
    $h = ($r.Bottom - $r.Top) + $pad * 2
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($x, $y, 0, 0, (New-Object System.Drawing.Size($w, $h)))
    $g.Dispose()
    $path = Join-Path $outDir $fileName
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Output "SAVED $fileName (${w}x${h})"
}

function Click-Rel([IntPtr]$hwnd, [double]$rx, [double]$ry) {
    $r = Get-FrameRect $hwnd
    $w = $r.Right - $r.Left
    $h = $r.Bottom - $r.Top
    $px = [int]($r.Left + $w * $rx)
    $py = [int]($r.Top + $h * $ry)
    [void][ShotWin32]::SetForegroundWindow($hwnd)
    [void][ShotWin32]::SetCursorPos($px, $py)
    Start-Sleep -Milliseconds 120
    [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 380
}

function Click-ByName([IntPtr]$hwnd, [string]$name) {
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    $el = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    if ($el -eq $null) {
        Write-Output "NOT_FOUND_ELEMENT: $name"
        return $false
    }
    $rect = $el.Current.BoundingRectangle
    $px = [int]($rect.Left + $rect.Width / 2)
    $py = [int]($rect.Top + $rect.Height / 2)
    [void][ShotWin32]::SetForegroundWindow($hwnd)
    [void][ShotWin32]::SetCursorPos($px, $py)
    Start-Sleep -Milliseconds 120
    [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 420
    return $true
}

# Stop existing FocusGuard
Get-Process -Name FocusGuard -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

$exe = Join-Path (Split-Path -Parent $PSScriptRoot) 'release\FocusGuard.exe'
$proc = Start-Process -FilePath $exe -PassThru

$hwnd = [IntPtr]::Zero
for ($i = 0; $i -lt 40; $i++) {
    Start-Sleep -Milliseconds 250
    $p = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
    if ($p -and $p.MainWindowHandle -ne [IntPtr]::Zero) {
        $hwnd = $p.MainWindowHandle
        break
    }
}
if ($hwnd -eq [IntPtr]::Zero) {
    Write-Output 'FAIL: MainWindowHandle not found'
    exit 1
}
Start-Sleep -Milliseconds 700
# Move mouse off window so no stray hover state
[void][ShotWin32]::SetCursorPos(10, 10)
Start-Sleep -Milliseconds 250

# 1. Idle Focus screen
Save-WindowShot $hwnd '01_main_idle.png'

# 2. Inline custom minutes edit (click "自定义" pill)
[void](Click-ByName $hwnd '自定义')
Start-Sleep -Milliseconds 250
Save-WindowShot $hwnd '02_inline_edit.png'
# Press Esc to cancel inline edit
[System.Windows.Forms.SendKeys]::SendWait('{ESC}')
Start-Sleep -Milliseconds 250
[void][ShotWin32]::SetCursorPos(10, 10)
Start-Sleep -Milliseconds 200

# 3. Rules & Settings tab (top)
[void](Click-ByName $hwnd '规则与设置')
[void][ShotWin32]::SetCursorPos(10, 10)
Start-Sleep -Milliseconds 350
Save-WindowShot $hwnd '04_rules_top.png'

# 4. Rules & Settings tab (scrolled down)
$r = Get-FrameRect $hwnd
$cx = [int](($r.Left + $r.Right) / 2)
$cy = [int](($r.Top + $r.Bottom) / 2)
[void][ShotWin32]::SetCursorPos($cx, $cy)
for ($s = 0; $s -lt 8; $s++) {
    [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_WHEEL, 0, 0, -240, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
}
Start-Sleep -Milliseconds 450
Save-WindowShot $hwnd '05_rules_bottom.png'

# Scroll back to top
for ($s = 0; $s -lt 8; $s++) {
    [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_WHEEL, 0, 0, 240, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 60
}
Start-Sleep -Milliseconds 350

# 5. Open Edit Rule dialog (find pencil button by automation class/type or click first rule's right side)
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
$btnCond = New-Object System.Windows.Automation.PropertyCondition(
    [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
    [System.Windows.Automation.ControlType]::Button)
$btns = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $btnCond)
foreach ($b in $btns) {
    if ($b.Current.HelpText -like '*编辑或删除*') {
        $br = $b.Current.BoundingRectangle
        [void][ShotWin32]::SetCursorPos([int]($br.Left + $br.Width/2), [int]($br.Top + $br.Height/2))
        Start-Sleep -Milliseconds 100
        [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_LEFTDOWN, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Milliseconds 50
        [ShotWin32]::mouse_event([ShotWin32]::MOUSEEVENTF_LEFTUP, 0, 0, 0, [UIntPtr]::Zero)
        break
    }
}
Start-Sleep -Milliseconds 500
# Find child edit dialog window handle
$dlgHwnd = [IntPtr]::Zero
$allTop = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
    [System.Windows.Automation.TreeScope]::Children,
    (New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $proc.Id)))
foreach ($w in $allTop) {
    if ($w.Current.Name -like '*编辑拦截规则*') {
        $dlgHwnd = [IntPtr]$w.Current.NativeWindowHandle
        break
    }
}
if ($dlgHwnd -ne [IntPtr]::Zero) {
    [void][ShotWin32]::SetCursorPos(10, 10)
    Start-Sleep -Milliseconds 200
    Save-WindowShot $dlgHwnd '06_edit_dialog.png'
    [void][ShotWin32]::SetForegroundWindow($dlgHwnd)
    [System.Windows.Forms.SendKeys]::SendWait('{ESC}')
    [void](Click-ByName $dlgHwnd '取消')
    Start-Sleep -Milliseconds 300
} else {
    Write-Output 'WARN: Edit dialog not captured'
}

# 6. Switch back to Focus tab and start focus
[void](Click-ByName $hwnd '专注')
Start-Sleep -Milliseconds 250
[void](Click-ByName $hwnd '开始专注')
[void][ShotWin32]::SetCursorPos(10, 10)
Start-Sleep -Milliseconds 800
Save-WindowShot $hwnd '03_main_focusing.png'

# 7. Trigger REAL blocking overlay using a harmless dummy WinForms window titled "哔哩哔哩 - 专注守卫效果演示"
$dummyForm = New-Object System.Windows.Forms.Form
$dummyForm.Text = '哔哩哔哩 - 专注守卫效果演示'
$dummyForm.Size = New-Object System.Drawing.Size(1100, 680)
$dummyForm.StartPosition = 'CenterScreen'
$dummyForm.BackColor = [System.Drawing.Color]::FromArgb(24, 32, 48)
$lbl = New-Object System.Windows.Forms.Label
$lbl.Text = '（模拟正在刷视频的网页窗口 — 背景遮罩效果演示）'
$lbl.ForeColor = [System.Drawing.Color]::FromArgb(148, 163, 184)
$lbl.Font = New-Object System.Drawing.Font('Microsoft YaHei UI', 14)
$lbl.AutoSize = $true
$lbl.Location = New-Object System.Drawing.Point(280, 310)
$dummyForm.Controls.Add($lbl)
$dummyForm.Show()
[void][ShotWin32]::SetForegroundWindow($dummyForm.Handle)
[System.Windows.Forms.Application]::DoEvents()

# Wait grace period (2s) + a tiny buffer so overlay appears and shows e.g. 9s/8s countdown
$overlayFound = $false
for ($k = 0; $k -lt 25; $k++) {
    Start-Sleep -Milliseconds 300
    [System.Windows.Forms.Application]::DoEvents()
    $wins = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children,
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ProcessIdProperty, $proc.Id)))
    foreach ($w in $wins) {
        if ($w.Current.Name -like '*拦截提示*') {
            $overlayFound = $true
            break
        }
    }
    if ($overlayFound) { break }
}

if ($overlayFound) {
    Start-Sleep -Milliseconds 1200
    [System.Windows.Forms.Application]::DoEvents()
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $sbmp = New-Object System.Drawing.Bitmap($screen.Width, $screen.Height)
    $sg = [System.Drawing.Graphics]::FromImage($sbmp)
    $sg.CopyFromScreen($screen.Location, [System.Drawing.Point]::Empty, $screen.Size)
    $sg.Dispose()
    # Resize smoothly to 1280px wide for compact crisp HTML embedding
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
    Write-Output 'WARN: Overlay not triggered in time'
}

$dummyForm.Close()
$dummyForm.Dispose()

# Cleanly stop FocusGuard and restore config
Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300
if ($cfgBak -ne $null) {
    [System.IO.File]::WriteAllText($cfgPath, $cfgBak, [System.Text.UTF8Encoding]::new($false))
} else {
    Remove-Item $cfgPath -ErrorAction SilentlyContinue
}
Write-Output 'DONE_CAPTURE'
