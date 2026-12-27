$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing,System.Windows.Forms,UIAutomationClient,UIAutomationTypes
try { Set-DisplayResolution -Width 1600 -Height 900 -Force | Out-Null } catch { "res: $_" }
$out="$pwd\try"; mkdir $out -Force | Out-Null
# The chat page itself is not part of this check, so nothing is sent to it.
Add-Content "$env:windir\System32\drivers\etc\hosts" "`n127.0.0.1 perchance.org"
$p=Start-Process "$pwd\publish\Kolinsky.exe" -PassThru
$A=[Windows.Automation.AutomationElement]; $T=[Windows.Automation.TreeScope]
for($i=0;$i -lt 60 -and $p.MainWindowHandle -eq [IntPtr]::Zero;$i++){Start-Sleep -Milliseconds 500;$p.Refresh()}
$w=$A::FromHandle($p.MainWindowHandle); Start-Sleep 7
function ById($id){ $w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::AutomationIdProperty,$id)) }
function Click($e){ $e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 800 }
function Box { (ById 'PromptBox').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern) }
function Shot($n){ $s=[Windows.Forms.Screen]::PrimaryScreen.Bounds; $b=New-Object Drawing.Bitmap $s.Width,$s.Height; $g=[Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0,0,0,0,$b.Size); $b.Save("$out\$n.png"); $g.Dispose(); $b.Dispose() }
function Check($what,$ok){ $m=if($ok){'PASS'}else{'FAIL'}; "$m $what" }
$idea=-join([char[]](0x0642,0x0637,0x0629,0x20,0x062A,0x0634,0x0631,0x0628,0x20,0x0634,0x0627,0x064A))
try {
  [Windows.Forms.Clipboard]::Clear()
  Click (ById 'ImproveButton'); "status: $((ById 'StatusText').Current.Name)"
  Check 'an empty box copies nothing and stays on images' (-not [Windows.Forms.Clipboard]::ContainsText() -and (ById 'GenerateButton'))
  (Box).SetValue($idea); Start-Sleep -Milliseconds 300; Shot 'ar-images'
  Click (ById 'ImproveButton'); Start-Sleep 3; Shot 'ar-chat'
  $c=[Windows.Forms.Clipboard]::GetText(); $c
  Check 'request with the arabic idea is on the clipboard' ($c.StartsWith('Turn the idea') -and $c.EndsWith("Idea: $idea"))
  Check 'chat is open' ($null -eq (ById 'GenerateButton'))
  [Windows.Forms.Clipboard]::SetText('A cat drinking tea on a rooftop at sunset')
  $w.SetFocus(); Click (ById 'ChatButton'); Start-Sleep -Milliseconds 500; Shot 'ar-back'
  [Windows.Forms.SendKeys]::SendWait('^v'); Start-Sleep -Milliseconds 700
  "box: $((Box).Current.Value)"
  Check 'pasting the answer replaces the idea' ((Box).Current.Value -eq 'A cat drinking tea on a rooftop at sunset')
  Click ($w.FindFirst($T::Descendants,(New-Object Windows.Automation.PropertyCondition $A::NameProperty,'English')))
  Click (ById 'ImproveButton'); Start-Sleep 1; Shot 'en-chat'; Click (ById 'ChatButton'); Shot 'en-images'
  Click (ById 'ChatButton'); Start-Sleep 1; Shot 'en-chat-plain'
} catch { Check "script: $_" $false; Shot 'error' }
Check 'app still running' (-not $p.HasExited)
Stop-Process $p -Force -ErrorAction SilentlyContinue
$enc=[Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | ? MimeType -eq 'image/jpeg'
$ep=New-Object Drawing.Imaging.EncoderParameters 1; $ep.Param[0]=[Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality,[long]62)
Get-ChildItem $out -Filter *.png | % { $i=[Drawing.Image]::FromFile($_.FullName); $m=New-Object IO.MemoryStream; $i.Save($m,$enc,$ep); $i.Dispose(); "IMG $($_.BaseName).jpg"; $x=[Convert]::ToBase64String($m.ToArray()); for($k=0;$k -lt $x.Length;$k+=4000){"B64 "+$x.Substring($k,[Math]::Min(4000,$x.Length-$k))} }
