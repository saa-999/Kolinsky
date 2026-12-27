$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing,System.Windows.Forms,UIAutomationClient,UIAutomationTypes
try { Set-DisplayResolution -Width 1600 -Height 900 -Force | Out-Null } catch { "res: $_" }
$out="$pwd\try"; mkdir $out -Force | Out-Null
$h="$env:LOCALAPPDATA\Kolinsky\history"; mkdir $h -Force | Out-Null
function Pic($name,$kind){
  $b=New-Object Drawing.Bitmap 512,768,([Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'
  if($kind -eq 'opaque'){$g.Clear([Drawing.Color]::SteelBlue)}
  if($kind -eq 'noise'){
    $r=New-Object Random 3; $gp=New-Object Drawing.Drawing2D.GraphicsPath; $gp.AddEllipse(60,60,380,640); $g.SetClip($gp); $g.Clear([Drawing.Color]::Gray)
    for($i=0;$i -lt 60000;$i++){ $br=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255,$r.Next(256),$r.Next(256),$r.Next(256))); $g.FillRectangle($br,60+$r.Next(380),60+$r.Next(620),3,3); $br.Dispose() }
  } else {
    $br=New-Object Drawing.Drawing2D.LinearGradientBrush ([Drawing.Rectangle]::new(100,200,300,300)),([Drawing.Color]::Orange),([Drawing.Color]::Red),45
    $g.FillEllipse($br,100,200,300,300); $g.FillEllipse([Drawing.Brushes]::White,180,290,40,40); $g.FillEllipse([Drawing.Brushes]::White,280,290,40,40)
  }
  $g.Dispose(); $b.Save("$h\$name"); $b.Dispose() }
Pic 'cut.png' 'cut'; Pic 'opaque.png' 'opaque'; Pic 'noise.png' 'noise'
function Item($id,$min,$p,$f){ @{Id=$id;CreatedAt="2026-12-20T10:0${min}:00+03:00";Prompt=$p;NegativePrompt='';StyleKey='none';Resolution='512x768';GuidanceScale=7;Seed=1;RemoveBackground=$true;RemoteUrl=$null;FileName=$f} }
ConvertTo-Json @((Item 'c' 3 'cut out ball' 'cut.png'),(Item 'o' 2 'ball on blue' 'opaque.png'),(Item 'n' 1 'busy ball' 'noise.png')) | Set-Content "$h\index.json" -Encoding utf8
$p=Start-Process "$pwd\publish\Kolinsky.exe" -PassThru
$A=[Windows.Automation.AutomationElement]; $T=[Windows.Automation.TreeScope]
for($i=0;$i -lt 60 -and $p.MainWindowHandle -eq [IntPtr]::Zero;$i++){Start-Sleep -Milliseconds 500;$p.Refresh()}
if($p.MainWindowHandle -eq [IntPtr]::Zero){
  "exited: $($p.HasExited)"; dotnet --list-runtimes
  $b=New-Object Drawing.Bitmap 1600,900; $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0,0,0,0,$b.Size); $b.Save("$out\nowindow.png")
  Get-Process | ? MainWindowTitle | select Name,MainWindowTitle | Format-Table | Out-String
  Get-WinEvent -FilterHashtable @{LogName='Application';StartTime=(Get-Date).AddMinutes(-2)} -ErrorAction SilentlyContinue | ? Message -match 'Kolinsky' | select -First 3 -Expand Message
  exit 1
}
$w=$A::FromHandle($p.MainWindowHandle)
Start-Sleep 8
function ById($id){ $w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::AutomationIdProperty,$id)) }
function Click($e){ $e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Status { (ById 'StatusText').Current.Name }
function Shot($n){ Start-Sleep -Milliseconds 600; $s=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $b=New-Object Drawing.Bitmap $s.Width,$s.Height; $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0,0,0,0,$b.Size); $b.Save("$out\$n.png"); $g.Dispose(); $b.Dispose() }
function Rows { ,@((ById 'HistoryList').FindAll($T::Children,(New-Object Windows.Automation.PropertyCondition $A::ControlTypeProperty,([Windows.Automation.ControlType]::ListItem)))) }
function Pick($n){ (Rows)[$n].GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 500 }
function Check($what,$ok){ $m=if($ok){'PASS'}else{'FAIL'}; "$m $what" | Tee-Object -Append "$out\result.txt" }
function Sticker($name){
  Click (ById 'StickerButton'); Start-Sleep 5; Shot "dialog-$name"
  $file="$out\$name.webp"; [Windows.Forms.SendKeys]::SendWait($file); Start-Sleep -Milliseconds 400; [Windows.Forms.SendKeys]::SendWait('{ENTER}'); Start-Sleep 2
  "status: $(Status)"; if(Test-Path $file){ $by=[IO.File]::ReadAllBytes($file); "size $($by.Length) kind $([Text.Encoding]::ASCII.GetString($by,12,4)) w $(1+$by[24]+256*$by[25]) h $(1+$by[27]+256*$by[28])"; Check "$name sticker 512x512 <=100000" ($by.Length -le 100000 -and (1+$by[24]+256*$by[25]) -eq 512 -and (1+$by[27]+256*$by[28]) -eq 512) } else { Check "$name sticker saved" $false } }
try {
  Check 'old history opens with 3 images' ((Rows).Count -eq 3)
  "ready: $(Status)"
  Pick 0; Click (ById 'FavoriteButton'); Start-Sleep 1; "status: $(Status)"; Shot 'ar-favorite'
  Check 'star saved to disk' (((Get-Content "$h\index.json" -Raw | ConvertFrom-Json) | ? Id -eq 'c').IsFavorite)
  Sticker 'cut'
  Pick 2; Sticker 'noise'
  Pick 1; Click (ById 'StickerButton'); Start-Sleep 5; "status: $(Status)"; Shot 'ar-opaque'
} catch { Check "script: $_" $false; Shot 'error' }
try {
  $lang=$w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::NameProperty,'English')); Click $lang; Start-Sleep 1; Pick 0; Shot 'en-favorite'
  $clear=$w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::NameProperty,'Clear all'))
  $clear.SetFocus(); [Windows.Forms.SendKeys]::SendWait(' '); Start-Sleep 1; Shot 'en-clear'
  [Windows.Forms.SendKeys]::SendWait('y'); Start-Sleep 1
  Check 'clear keeps only the favorite' ((Rows).Count -eq 1 -and (Test-Path "$h\cut.png") -and -not (Test-Path "$h\opaque.png") -and -not (Test-Path "$h\noise.png"))
  Shot 'en-cleared'
  Pick 0; (ById 'HistoryList').SetFocus(); Pick 0; (Rows)[0].SetFocus(); [Windows.Forms.SendKeys]::SendWait('{DELETE}'); Start-Sleep 1; Shot 'en-delete'
  [Windows.Forms.SendKeys]::SendWait('n'); Start-Sleep 1
  Check 'answering No keeps the favorite' ((Rows).Count -eq 1 -and (Test-Path "$h\cut.png"))
} catch { Check "script2: $_" $false; Shot 'error2' }
Check 'app still running' (-not $p.HasExited)
Stop-Process $p -Force -ErrorAction SilentlyContinue
Get-Content "$out\result.txt"

$enc=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | ? MimeType -eq 'image/jpeg'
$ep=New-Object Drawing.Imaging.EncoderParameters 1; $ep.Param[0]=[Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality,[long]62)
Get-ChildItem $out -Filter *.png | % { $i=[Drawing.Image]::FromFile($_.FullName); $m=New-Object IO.MemoryStream; $i.Save($m,$enc,$ep); $i.Dispose(); "IMG $($_.BaseName).jpg"; $x=[Convert]::ToBase64String($m.ToArray()); for($k=0;$k -lt $x.Length;$k+=4000){"B64 "+$x.Substring($k,[Math]::Min(4000,$x.Length-$k))} }
Get-ChildItem $out -Filter *.webp | % { "IMG $($_.Name)"; $x=[Convert]::ToBase64String([IO.File]::ReadAllBytes($_.FullName)); for($k=0;$k -lt $x.Length;$k+=4000){"B64 "+$x.Substring($k,[Math]::Min(4000,$x.Length-$k))} }
