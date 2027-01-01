$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing,System.Windows.Forms,UIAutomationClient,UIAutomationTypes
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class M { [DllImport("user32.dll")] public static extern void mouse_event(uint f,uint x,uint y,int d,IntPtr e); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y); [DllImport("user32.dll")] public static extern void keybd_event(byte k,byte s,uint f,IntPtr e); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
 public static void Click(int x,int y){ SetCursorPos(x,y); System.Threading.Thread.Sleep(150); mouse_event(2,0,0,0,IntPtr.Zero); mouse_event(4,0,0,0,IntPtr.Zero); } public static void Wheel(int d){ mouse_event(0x800,0,0,d,IntPtr.Zero);} }
'@
try { Set-DisplayResolution -Width 1600 -Height 900 -Force | Out-Null } catch { "res: $_" }
$out="$pwd\try"; mkdir $out -Force | Out-Null
# No image is made here, so the site is not contacted.
Add-Content "$env:windir\System32\drivers\etc\hosts" "`n127.0.0.1 perchance.org"
$A=[Windows.Automation.AutomationElement]; $T=[Windows.Automation.TreeScope]; $SI=[Windows.Automation.SelectionItemPattern]::Pattern
function Start-App { $script:p=Start-Process "$pwd\publish\Kolinsky.exe" -PassThru; for($i=0;$i -lt 60 -and $p.MainWindowHandle -eq [IntPtr]::Zero;$i++){Start-Sleep -Milliseconds 500;$p.Refresh()}; $script:w=$A::FromHandle($p.MainWindowHandle); Start-Sleep 5; [M]::SetForegroundWindow($p.MainWindowHandle) | Out-Null }
function ById($id){ $w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::AutomationIdProperty,$id)) }
function ByName($n){ $w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::NameProperty,$n)) }
function Tiles { (ById 'StyleBox').FindAll($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::ClassNameProperty,'ListBoxItem')) }
function Sel { (Tiles | ? { $_.GetCurrentPattern($SI).Current.IsSelected } | % { $_.Current.Name }) -join '|' }
function Mid($e){ $r=$e.Current.BoundingRectangle; ,@([int]($r.X+$r.Width/2),[int]($r.Y+$r.Height/2)) }
function Shot($n){ $s=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $b=New-Object Drawing.Bitmap $s.Width,$s.Height; $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0,0,0,0,$b.Size); $b.Save("$out\$n.png"); $g.Dispose(); $b.Dispose() }
function Check($what,$ok){ $m=if($ok){'PASS'}else{'FAIL'}; "$m $what" }
function StyleOnDisk { $f=Get-ChildItem "$env:LOCALAPPDATA\Kolinsky" -Filter settings.json -Recurse | select -First 1; if($f){ (Get-Content $f.FullName -Raw | ConvertFrom-Json).LastOptions.StyleKey } }
try {
  Start-App
  $n=@(Tiles | % { $_.Current.Name }); "tiles: $($n -join ', ')"
  Check '11 tiles' ($n.Count -eq 11)
  Check 'the first one is picked at first start' ((Sel) -eq $n[0])
  (Tiles)[3].GetCurrentPattern($SI).Select(); Start-Sleep -Milliseconds 400; Shot 'ar'
  $other=ByName 'English'; $fromArabic=$null -ne $other
  if($fromArabic){ $other.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep 1 }
  Check 'the pick stays after switching language' ((Sel) -eq 'Anime')
  Shot 'en'
  $c=Mid (Tiles)[7]; [M]::Click($c[0],$c[1]); Start-Sleep -Milliseconds 500; "after click: $(Sel)"
  Check 'mouse click picks Pixel art' ((Sel) -eq 'Pixel art')
  [Windows.Forms.SendKeys]::SendWait('{RIGHT}'); Start-Sleep -Milliseconds 300; "right: $(Sel)"
  [Windows.Forms.SendKeys]::SendWait('{LEFT}'); Start-Sleep -Milliseconds 300; "left: $(Sel)"
  [Windows.Forms.SendKeys]::SendWait('{UP}'); Start-Sleep -Milliseconds 300; "up: $(Sel)"
  Check 'arrow keys move between pictures' ((Sel) -eq 'Cinematic')
  Shot 'en-keys'
  $y0=(ById 'ResolutionBox').Current.BoundingRectangle.Y; $c=Mid (Tiles)[2]; [M]::SetCursorPos($c[0],$c[1]) | Out-Null; Start-Sleep -Milliseconds 200; [M]::Wheel(-360); Start-Sleep -Milliseconds 600
  $y1=(ById 'ResolutionBox').Current.BoundingRectangle.Y; "size box y: $y0 -> $y1"
  Check 'mouse wheel over the pictures scrolls the panel' ($y1 -lt $y0); Shot 'en-scrolled'; [M]::Wheel(720); Start-Sleep -Milliseconds 500
  $c=Mid (Tiles)[3]; [M]::Click($c[0],$c[1]); Start-Sleep -Milliseconds 900; "before ctrl+click: $(Sel)"; [M]::keybd_event(0x11,0,0,[IntPtr]::Zero); [M]::Click($c[0],$c[1]); Start-Sleep -Milliseconds 300; [M]::keybd_event(0x11,0,2,[IntPtr]::Zero); "ctrl+click: $(Sel)"
  Check 'ctrl + click falls back to No style' ((Sel) -eq 'No style')
  (Tiles)[6].GetCurrentPattern($SI).Select(); Start-Sleep -Milliseconds 300
  $p.CloseMainWindow() | Out-Null; $p.WaitForExit(15000) | Out-Null; "on disk: $(StyleOnDisk)"
  Check 'the style key is saved on close' ((StyleOnDisk) -eq 'watercolor')
  Start-App; "after restart: $(Sel)"
  Check 'the style is picked again after a restart' ((Sel) -eq 'Watercolor')
  Remove-Item publish\Assets\styles\oil.png; $p.CloseMainWindow() | Out-Null; $p.WaitForExit(15000) | Out-Null; Start-App
  Check 'a missing picture does not break the window' ((Tiles).Count -eq 11); Shot 'en-missing'
} catch { Check "script: $_ $($_.ScriptStackTrace)" $false; Shot 'error' }
Check 'app still running' (-not $p.HasExited)
Stop-Process $p -Force -ErrorAction SilentlyContinue
$enc=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | ? MimeType -eq 'image/jpeg'
$ep=New-Object Drawing.Imaging.EncoderParameters 1; $ep.Param[0]=[Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality,[long]82)
Get-ChildItem $out -Filter *.png | % { $i=[Drawing.Image]::FromFile($_.FullName); $m=New-Object IO.MemoryStream; $i.Save($m,$enc,$ep); $i.Dispose(); "IMG $($_.BaseName).jpg"; $x=[Convert]::ToBase64String($m.ToArray()); for($k=0;$k -lt $x.Length;$k+=4000){"B64 "+$x.Substring($k,[Math]::Min(4000,$x.Length-$k))} }
