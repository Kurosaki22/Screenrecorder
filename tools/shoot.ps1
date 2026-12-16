param([string]$Out = "$PSScriptRoot\..\docs\screenshots", [string]$Lang = 'en')
# Takes the README screenshots (dark + light) by driving the real app through UI Automation.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
if (Get-Process Screenrecorder -ErrorAction SilentlyContinue) { throw 'Screenrecorder is already running; close it first.' }
$exe = (Resolve-Path "$PSScriptRoot\..\src\Screenrecorder\bin\Debug\net10.0-windows\Screenrecorder.exe").Path
$cfg = "$env:APPDATA\Screenrecorder\settings.json"
$backup = [IO.File]::ReadAllBytes($cfg) # bytes: restores the user's file exactly
$videos = Join-Path ([IO.Path]::GetTempPath()) "screenrecorder-shoot-$PID"
$Out = (New-Item -ItemType Directory -Force $Out).FullName
$root = [Windows.Automation.AutomationElement]::RootElement
$script:proc = $null

function Find($parent, $property, $value, $scope = 'Children') {
    $c = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::$property), $value
    $parent.FindAll([Windows.Automation.TreeScope]::$scope, $c)
}
function WaitFor([scriptblock]$get, $what) {
    for ($i = 0; $i -lt 80; $i++) { $r = & $get; if ($r) { return $r }; Start-Sleep -Milliseconds 250 }
    throw "timeout: $what"
}
Add-Type -Namespace Shoot -Name Dwm -MemberDefinition @'
public struct RECT { public int Left, Top, Right, Bottom; }
[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT rect, int size);
'@
# The visible frame: UIA's rectangle also holds the invisible resize border, whose width depends on the display scaling.
function Bounds($window) {
    $r = New-Object Shoot.Dwm+RECT
    $null = [Shoot.Dwm]::DwmGetWindowAttribute([IntPtr]$window.Current.NativeWindowHandle, 9, [ref]$r, 16) # EXTENDED_FRAME_BOUNDS
    [Drawing.Rectangle]::FromLTRB($r.Left, $r.Top, $r.Right, $r.Bottom)
}
function Snap([Drawing.Rectangle]$rect, $file) {
    $b = New-Object Drawing.Bitmap $rect.Width, $rect.Height
    $g = [Drawing.Graphics]::FromImage($b)
    $g.CopyFromScreen($rect.X, $rect.Y, 0, 0, $b.Size)
    $b.Save("$Out\$file", [Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $b.Dispose()
}
function Press($id) { (Find $script:main AutomationIdProperty $id 'Descendants')[0].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }

# Only the given values differ from the app's defaults, so nothing of the user's settings shows up in a shot.
function Start-App($theme, $folder) {
    @{ Language = $Lang; Theme = $theme; Encoder = 'h264_mf'; Area = 0; Region = @{ X = 40; Y = 40; Width = 320; Height = 240 }
       OutputFolder = $folder; FileNamePattern = 'Recording_<YYYY>_<MM>_<DD>_<HH>_<NN>_<SS>_<Z>' } |
        ConvertTo-Json | Set-Content $cfg -Encoding utf8
    $script:proc = Start-Process $exe -PassThru
    $script:main = WaitFor { Find $root ProcessIdProperty $script:proc.Id | Where-Object { $_.Current.Name -eq 'Screenrecorder' } | Select-Object -First 1 } 'main window'
    # Record gets enabled once the codec detection is done.
    $null = WaitFor { (Find $script:main AutomationIdProperty 'RecordButton' 'Descendants')[0].Current.IsEnabled } 'codec detection'
    $script:main.SetFocus(); Start-Sleep 1
}
# Stops only the instance this script started; closing normally also finishes a running recording and the tray icon.
function Stop-App {
    if (-not $script:proc -or $script:proc.HasExited) { return }
    $null = $script:proc.CloseMainWindow()
    if (-not $script:proc.WaitForExit(15000)) { $script:proc.Kill(); $script:proc.WaitForExit() }
}

try {
    $screen = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    [Windows.Forms.Cursor]::Position = [Drawing.Point]::new($screen.Right - 1, [int]($screen.Height / 2)) # no hover effects
    foreach ($theme in 'dark', 'light') {
        $suffix = if ($theme -eq 'dark') { '' } else { '-light' }
        $themeValue = if ($theme -eq 'dark') { 2 } else { 1 }
        $bd = New-Object Windows.Forms.Form
        $bd.FormBorderStyle = 'None'; $bd.StartPosition = 'Manual'; $bd.Bounds = $screen
        $bd.BackColor = if ($theme -eq 'dark') { [Drawing.Color]::FromArgb(70, 70, 78) } else { [Drawing.Color]::FromArgb(200, 200, 208) }
        $bd.ShowInTaskbar = $false; $bd.Show(); [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 500

        Start-App $themeValue 'C:\Users\you\Videos\Screenrecorder'
        Snap (Bounds $main) "main-window$suffix.png"
        # Settings, every page. The dialog is found as the main window's child, its title depends on the language.
        Press 'SettingsButton'
        $set = WaitFor { Find $main ControlTypeProperty ([Windows.Automation.ControlType]::Window) | Select-Object -First 1 } 'settings window'
        Start-Sleep 1
        $frame = Bounds $set; $frame.Inflate(-2, -2) # its see-through border shows the main window behind
        $items = @(Find $set ControlTypeProperty ([Windows.Automation.ControlType]::ListItem) 'Descendants')
        $names = 'recording', 'hotkeys', 'output', 'appearance' # not About: it shows local paths
        for ($i = 0; $i -lt $names.Count; $i++) {
            $items[$i].GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 600
            Snap $frame "settings-$($names[$i])$suffix.png"
        }
        $set.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close()
        Start-Sleep 1
        # Level -> mixer popup, shot of the window and the area below it.
        # The closed dialog hands focus to another app: put the backdrop above it, then the main window above the backdrop.
        $bd.TopMost = $true; [Windows.Forms.Application]::DoEvents(); $bd.TopMost = $false; [Windows.Forms.Application]::DoEvents()
        $main.SetFocus(); Start-Sleep 1
        Press 'LevelButton'; Start-Sleep 1
        $mr = Bounds $main
        $mr.Height += 270 # the popup hangs below the window
        Snap $mr "mixer$suffix.png"
        Stop-App

        # Recording: own start, because it needs a real (temporary) output folder.
        Start-App $themeValue $videos
        Press 'RecordButton'; Start-Sleep 3
        Snap (Bounds $main) "main-window-recording$suffix.png"
        Press 'RecordButton'
        $null = WaitFor { $main.Current.Name -eq 'Screenrecorder' } 'recording to finish'
        Stop-App
        $bd.Close()
    }
} finally {
    try { Stop-App }
    finally {
        [IO.File]::WriteAllBytes($cfg, $backup)
        if (Test-Path $videos) { Remove-Item -Recurse -Force $videos }
    }
}
