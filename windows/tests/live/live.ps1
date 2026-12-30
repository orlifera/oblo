. "$PSScriptRoot/kit.ps1"
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices; using System.Text;
public static class Sea {
  [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder t, int n);
  static string Class(IntPtr h) { var b = new StringBuilder(256); GetClassName(h, b, 256); return b.ToString(); }
  delegate bool Each(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, Each e, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
  [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
  [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint p, string v, uint f);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint p, IntPtr v, uint f);
  [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint a, uint p, out int v, uint f);
  public static void Wallpaper(string file) { SystemParametersInfo(20, 0, file, 3); }
  public static int Animations() { int v; SystemParametersInfo(0x1042, 0, out v, 0); return v; }
  public static void Animations(bool on) { SystemParametersInfo(0x1043, 0, (IntPtr)(on ? 1 : 0), 3); }
  /// The windows inside another one, from front to back.
  public static string Tree(IntPtr p) { var b = new StringBuilder(); EnumChildWindows(p, (h, _) => { Rect r; GetWindowRect(h, out r); uint pid; GetWindowThreadProcessId(h, out pid); int deep = 0; for (var x = GetParent(h); x != IntPtr.Zero && deep < 9; x = GetParent(x)) deep++;
      b.AppendLine(new string(' ', deep * 2) + Class(h) + " pid " + pid + " visible " + IsWindowVisible(h) + " ex " + ((long)GetWindowLongPtr(h, -20)).ToString("X") + " " + r.Left + "," + r.Top + " " + r.Right + "," + r.Bottom); return true; }, IntPtr.Zero); return b.ToString(); }
  public static bool Has(IntPtr p, uint pid) { bool found = false; EnumChildWindows(p, (h, _) => { uint o; GetWindowThreadProcessId(h, out o); found |= o == pid; return true; }, IntPtr.Zero); return found; }
  /// The share of pixels of a rectangle that are the same in two pictures (blue, green, red, alpha), give or take some.
  public static double Same(byte[] a, byte[] b, int wide, int x, int y, int w, int h, int give) { int n = 0; for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) { int k = (j * wide + i) * 4; if (Math.Abs(a[k] - b[k]) <= give && Math.Abs(a[k + 1] - b[k + 1]) <= give && Math.Abs(a[k + 2] - b[k + 2]) <= give) n++; } return (double)n / (w * h); }
  /// Mean red, green and blue.
  public static double[] Mean(byte[] a, int wide, int x, int y, int w, int h) { double r = 0, g = 0, b = 0; for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) { int k = (j * wide + i) * 4; b += a[k]; g += a[k + 1]; r += a[k + 2]; } double n = w * h; return new[] { Math.Round(r / n, 1), Math.Round(g / n, 1), Math.Round(b / n, 1) }; }
  public static int Bright(byte[] a, int wide, int x, int y, int w, int h, int least) { int n = 0; for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) { int k = (j * wide + i) * 4; if (a[k] >= least && a[k + 1] >= least && a[k + 2] >= least) n++; } return n; }
  public static double Difference(byte[] a, byte[] b) { double s = 0; for (int i = 0; i < a.Length; i++) if (i % 4 != 3) s += Math.Abs(a[i] - b[i]); return s / (a.Length * 0.75); }
}
'@
$W = [System.Windows.Forms.SystemInformation]::VirtualScreen.Width
# PowerShell turns a plain null into an empty text, which finds nothing.
function Progman { [Sea]::FindWindow('Progman', [NullString]::Value) }
function Bytes($b) {
  $r = New-Object System.Drawing.Rectangle 0, 0, $b.Width, $b.Height; $d = $b.LockBits($r, 'ReadOnly', [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $all = New-Object byte[] ($d.Stride * $b.Height); [Runtime.InteropServices.Marshal]::Copy($d.Scan0, $all, 0, $all.Length); $b.UnlockBits($d); , $all
}
function Screen($name) { $p = Picture $name; , (Bytes $p) }
function Between($x, $from, $to) { $x -ge $from -and $x -le $to }
# Open water in the middle of the screen, where there are no icons, no rock and no panel.
$box = 350, 200, 250, 200
function Mean($a, $r = $box) { , [Sea]::Mean($a, $W, $r[0], $r[1], $r[2], $r[3]) }
function Same($a, $b, $give = 3, $r = $box) { [Sea]::Same($a, $b, $W, $r[0], $r[1], $r[2], $r[3], $give) }
# At 6 metres the Mac's picture has about 65, 135, 155 there.
function Shallow($a) { $m = Mean $a; (Between $m[0] 25 100) -and (Between $m[1] 90 180) -and (Between $m[2] 110 195) -and $m[2] -gt $m[0] + 40 }
function SeaShows($seconds) { Until $seconds { Shallow (Screen 'now') } }
# Processor time that the app uses, as a share of one processor. Without a graphics card, drawing is done by the processor, in the app itself.
function Work($p, $seconds = 5) { $p.Refresh(); $a = $p.TotalProcessorTime; Start-Sleep $seconds; $p.Refresh(); [math]::Round(($p.TotalProcessorTime - $a).TotalSeconds / $seconds, 4) }
function Named($name, $pid1 = 0) {
  $c = New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::NameProperty), $name
  $from = [System.Windows.Automation.AutomationElement]::RootElement
  if ($pid1) { $h = [Win]::Of($pid1) | Where-Object { [Win]::Title($_) -eq 'Oblo' -and [Win]::OnScreen($_, 200) } | Select-Object -First 1; $from = [System.Windows.Automation.AutomationElement]::FromHandle($h) }
  else { $from = [System.Windows.Automation.AutomationElement]::FromHandle((Progman)) }
  $from.FindFirst('Descendants', $c)
}
function ClickOn($e) { $r = $e.Current.BoundingRectangle; [Win]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) }

Snapshot 'panel-light' '{"depth":18,"gauge":true}' @{ OBLO_LOOK = 'light' }
Snapshot 'panel-dark' '{"depth":6,"on":false,"fish":false}' @{ OBLO_LOOK = 'dark' }
# The same water as on the Mac, pixel by pixel. Light and dark are its reference pictures.
foreach ($s in @(@('shallow', 6), @('deep', 38))) {
  Snapshot "sea-$($s[0])" "{`"depth`":$($s[1])}" @{ OBLO_SEA = '1' }
  $a = Bytes (New-Object System.Drawing.Bitmap "$Out/sea-$($s[0]).png"); $b = Bytes (New-Object System.Drawing.Bitmap "$Root/Tests/Screens/sea-$($s[0]).png")
  $d = [Sea]::Difference($a, $b); $same = [Sea]::Same($a, $b, 960, 0, 0, 960, 600, 4); $m = [Sea]::Mean($b, 960, 330, 150, 200, 150)
  Check "the $($s[0]) sea is the one of the Mac: $([math]::Round($same * 100, 2))% the same, $([math]::Round($d, 3)) apart, the Mac's water is $m" ($a.Length -eq $b.Length -and $same -gt 0.985 -and $d -lt 1.5)
}
Snapshot 'sea-night' '{}' @{ OBLO_SEA = '1'; OBLO_HOUR = '23' }

# A desktop to recognise: orange stripes and a folder.
"animations $([Sea]::Animations())" | Set-Content "$Out/desktop.txt"; [Sea]::Animations($true)
function Stripes($name, $colour) {
  $b = New-Object System.Drawing.Bitmap 1024, 768; $g = [System.Drawing.Graphics]::FromImage($b); $g.Clear([System.Drawing.Color]::FromArgb(40, 20, 0)); $brush = New-Object System.Drawing.SolidBrush $colour
  for ($x = 0; $x -lt 1024; $x += 64) { $g.FillRectangle($brush, $x, 0, 32, 768) }; $g.Dispose(); $b.Save("$Out/$name.bmp", [System.Drawing.Imaging.ImageFormat]::Bmp); return "$Out\$name.bmp".Replace('/', '\')
}
$orange = Stripes 'wallpaper-orange' ([System.Drawing.Color]::FromArgb(240, 130, 10)); $red = Stripes 'wallpaper-red' ([System.Drawing.Color]::FromArgb(200, 20, 30))
New-Item -ItemType Directory -Force "$([Environment]::GetFolderPath('Desktop'))/Boats" | Out-Null; [Sea]::Wallpaper($orange)
foreach ($h in [Win]::Of(0)) { if ([Win]::Class($h) -notin 'Progman', 'WorkerW', 'Shell_TrayWnd') { [Win]::ShowWindow($h, 6) | Out-Null } }
[Win]::SetCursorPos(1000, 400) | Out-Null; Start-Sleep 5; $before = Screen 'desktop-before'
$m = Mean $before; Check "the test's wallpaper is there: $m" ((Between $m[0] 110 175) -and $m[2] -lt 15)

$app = StartApp 'sea' '{"depth":6}'
Check 'the sea shows on the desktop' (SeaShows 40); Start-Sleep 2; $one = Screen 'sea-on-desktop'; Start-Sleep 3; $two = Screen 'sea-later'
$progman = (Progman); [Sea]::Tree($progman) | Add-Content "$Out/desktop.txt"
Check "in its colours: $(Mean $one)" (Shallow $one)
Check 'its window is inside the desktop of Explorer' ($progman -ne [IntPtr]::Zero -and [Sea]::Has($progman, $app.Id))
$s = Same $one $two 1; Check "it moves, gently: $([math]::Round($s * 100))% unchanged after 3 seconds" ((Between $s 0.01 0.95) -and (Same $one $two 40) -gt 0.97)

$boats = Named 'Boats'; Check 'the folder is on the desktop' ($null -ne $boats)
$r = $boats.Current.BoundingRectangle; $icon = [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height
$s = Same $before $one 6 $icon; $water = Same $before $one 6; "icon $icon" | Add-Content "$Out/desktop.txt"
Check "its icon is still in front of the sea: $([math]::Round($s * 100))% as before, and $([math]::Round($water * 100))% of the water" ((Between $s 0.08 0.9) -and $water -lt 0.01)
ClickOn $boats; Start-Sleep 1
Check 'a click selects it' ($boats.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected)
ClickOn $boats; [Win]::Click([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2))
Check 'a double click opens it' (Until 25 { [Win]::Of(0) | Where-Object { [Win]::Class($_) -eq 'CabinetWClass' -and [Win]::Title($_) -like '*Boats*' } })
(New-Object -ComObject Shell.Application).Windows() | ForEach-Object { $_.Quit() }; Start-Sleep 2; [Win]::SetCursorPos(1000, 400) | Out-Null

$open = Work $app; Check "it draws while the desktop is in sight: $open of a processor" (Between $open 0.02 3.9)
$small = OpenNotepad 100 100 500 400; $part = Work $app; Check "and behind a small window: $part" ($part -gt $open * 0.4)
[Win]::ShowWindow($small, 3) | Out-Null; Start-Sleep 2; $covered = Work $app; Check "it stops behind a maximised window: $covered" ($covered -lt $open * 0.1 -and $covered -lt 0.02)
[Win]::ShowWindow($small, 9) | Out-Null; Start-Sleep 2; $again = Work $app; Check "it goes on when that window is small again: $again" ($again -gt $open * 0.4)
$area = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea; $half = [int]($area.Width / 2); $other = OpenNotepad 200 200 500 400
[Win]::MoveWindow($small, -8, 0, $half + 16, $area.Height + 8, $true) | Out-Null; [Win]::MoveWindow($other, $half - 8, 0, $half + 16, $area.Height + 8, $true) | Out-Null; Start-Sleep 2; Picture 'side-by-side' | Out-Null
$covered = Work $app; Check "it stops behind two windows side by side: $covered" ($covered -lt $open * 0.1 -and $covered -lt 0.02)
foreach ($h in $small, $other) { [Win]::ShowWindow($h, 6) | Out-Null }; Start-Sleep 2; Check 'and shows again without them' (SeaShows 5)

[Sea]::Wallpaper($red); Start-Sleep 6; $p = Screen 'sea-over-new-wallpaper'; Check "another wallpaper stays under the sea: $(Mean $p)" (Shallow $p); $s = Same $p (Screen 'now') 1
Start-Sleep 2; Check 'and the sea still moves' ((Same $p (Screen 'now') 1) -lt 0.95)
TrayPicture $app 'tray-on'; StopApp $app; Start-Sleep 2; $p = Screen 'after-end-task'; $m = Mean $p
Check "the new wallpaper shows when the app is ended by force: $m" ((Between $m[0] 90 150) -and (Between $m[2] 5 40))
[Sea]::Wallpaper($orange); Start-Sleep 3

# The panel, as a person uses it.
$app = StartApp 'panel' '{"depth":6}' @{ OBLO_PANEL = '1'; OBLO_KEEP = '1' }; $null = SeaShows 40; Start-Sleep 2; Picture 'panel-on-desktop' | Out-Null
Check 'the panel opens' ([bool]([Win]::Of($app.Id) | Where-Object { [Win]::Title($_) -eq 'Oblo' -and [Win]::OnScreen($_, 200) }))
ClickOn (Named 'On' $app.Id); Start-Sleep 3; $p = Screen 'switched-off'; $s = Same $before $p 3
Check "switched off, the wallpaper is back: $([math]::Round($s * 100))%" ($s -gt 0.99); TrayPicture $app 'tray-off'
Check 'the setting is saved' ((Get-Content "$($app.Data)/state.json" | ConvertFrom-Json).on -eq $false)
ClickOn (Named 'On' $app.Id); Check 'switched on, the sea is back' (SeaShows 15)
$e = Named 'Depth' $app.Id; $all = $e
if ($e.Current.ControlType -ne [System.Windows.Automation.ControlType]::Slider) { $all = [System.Windows.Automation.AutomationElement]::RootElement.FindFirst('Descendants', (New-Object System.Windows.Automation.AndCondition (New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ControlTypeProperty), ([System.Windows.Automation.ControlType]::Slider)), (New-Object System.Windows.Automation.PropertyCondition ([System.Windows.Automation.AutomationElement]::ProcessIdProperty), $app.Id))) }
$r = $all.Current.BoundingRectangle; [Win]::Click([int]($r.X + $r.Width * 0.9), [int]($r.Y + $r.Height / 2)); Start-Sleep 2; $p = Screen 'panel-deep'; $m = Mean $p
$d = (Get-Content "$($app.Data)/state.json" | ConvertFrom-Json).depth; Check "the slider goes down to $d m, and the water is darker: $m" ((Between $d 36 45) -and (Between $m[2] 15 75) -and $m[2] -gt $m[0])
ClickOn (Named 'Quit' $app.Id); Check 'Quit quits' ($app.WaitForExit(10000)); Start-Sleep 2; $p = Screen 'after-quit'; $s = Same $before $p 3
Check "and the wallpaper is back: $([math]::Round($s * 100))%" ($s -gt 0.99)

# The day, the depth in the corner, and energy saver.
$corner = 780, 640, 224, 80
$app = StartApp 'night' '{}' @{ OBLO_HOUR = '23' }; Start-Sleep 6; $p = Screen 'night'; $m = Mean $p; $none = [Sea]::Bright($p, $W, $corner[0], $corner[1], $corner[2], $corner[3], 120)
Check "at 23 it is night: $m" ((Between $m[2] 6 45) -and $m[2] -gt $m[0] + 4 -and $m[0] -lt 12); StopApp $app
$app = StartApp 'morning' '{"gauge":true}' @{ OBLO_HOUR = '9' }; Start-Sleep 6; $p = Screen 'morning-with-depth'; $m = Mean $p; $some = [Sea]::Bright($p, $W, $corner[0], $corner[1], $corner[2], $corner[3], 120)
Check "at 9 it is bright: $m" ((Between $m[2] 110 215) -and (Between $m[0] 30 125)); Check "the depth is in the corner: $some bright pixels, $none without (the name of Windows Server is there too)" (Between ($some - $none) 60 2000); StopApp $app
$app = StartApp 'saver' '{"depth":6}' @{ OBLO_POWER = 'saver' }; $null = SeaShows 40; Start-Sleep 2; $one = Screen 'saver-still'; $work = Work $app 6; $two = Screen 'now'; $s = Same $one $two 0
Check "with energy saver the sea is there and stands still: $([math]::Round($s * 100))% unchanged, $work of a processor" ((Shallow $one) -and $s -gt 0.999 -and $work -lt 0.05); StopApp $app

[Sea]::Animations($false); $app = StartApp 'still' '{"depth":6}'; $null = SeaShows 40; Start-Sleep 2; $one = Screen 'animations-off'; $work = Work $app 6; $two = Screen 'now'; $s = Same $one $two 0
Check "without animation effects it stands still too: $([math]::Round($s * 100))% unchanged, $work of a processor" ((Shallow $one) -and $s -gt 0.999 -and $work -lt 0.05)
[Sea]::Animations($true); Check 'and moves when they are back' (Until 45 { (Same $two (Screen 'now') 1) -lt 0.95 }); StopApp $app

# Explorer restarts, and takes the windows in its desktop with it.
$app = StartApp 'explorer' '{"depth":6}'; $null = SeaShows 40; $old = (Progman)
Get-Process explorer | Stop-Process -Force; Start-Sleep 5; if (-not (Get-Process explorer -ErrorAction Ignore)) { Start-Process explorer }
Check 'Explorer has restarted' (Until 40 { $x = (Progman); $x -ne [IntPtr]::Zero -and $x -ne $old }); Start-Sleep 6
(New-Object -ComObject Shell.Application).Windows() | ForEach-Object { $_.Quit() }
Check 'and the sea is back' (SeaShows 40); $one = Screen 'after-explorer'; Start-Sleep 2; Check 'and moves' ((Same $one (Screen 'now') 1) -lt 0.95)
[Sea]::Tree((Progman)) | Add-Content "$Out/desktop.txt"; StopApp $app
Remove-Item "$Out/now.png" -ErrorAction Ignore
LikeAPerson
Finish
