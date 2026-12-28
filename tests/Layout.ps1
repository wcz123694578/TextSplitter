$v='D:\Program Files\VEGAS\VEGAS Pro 18.0'; $a=[Reflection.Assembly]::LoadFrom("$v\ScriptPortal.Vegas.dll"); 
$b=[Reflection.Assembly]::LoadFrom("$v\ScriptPortal.MediaSoftware.TextGen.OFXInterop.dll")
$ErrorActionPreference='Stop'

$c=[Reflection.Assembly]::LoadFrom("$v\ScriptPortal.MediaSoftware.TextGen.CoreGraphics.dll")

$dll=[reflection.assembly]::LoadFrom((Resolve-Path (Join-Path $PSScriptRoot '..\TextSplitter.Presentations\bin\Release\TextSplitter.dll')))
$layout=$dll.GetType('TextSplitter.Presentations.Layout').GetMethod('Split')
function Measure-Letters([string]$rtf,[double]$scale=1,[int]$anchor=4){
 $layout.Invoke($null,@($rtf,1920,1080,$scale,0.0,1.0,0.5,0.5,$anchor))
}
$rtf='{\rtf1\ansi\ansicpg936\deff0{\fonttbl{\f0\fnil\fcharset134 Microsoft YaHei;}}\pard\qc\f0\fs96 \u20013?A B\par\qr C\u25991?\par}'

$letters=Measure-Letters $rtf
if (($letters.Text -join '') -ne '中ABC文') { throw '文字或空格处理错误' }
if ($letters[0].Y -le 0 -or $letters[4].Y -ge 0) { throw '行位置错误' }
$small=Measure-Letters $rtf 0.5
$topLeft=Measure-Letters $rtf 1 0
foreach ($letter in $letters) {
    $single=Measure-Letters $letter.Rtf
    if ($single.Text -ne $letter.Text -or [Math]::Abs($single.X)+[Math]::Abs($single.Y) -gt .01) { throw '单字未居中' }
}
if ([Math]::Abs($small[0].X*2-$letters[0].X) -gt .01) { throw '缩放错误' }
if ($topLeft[0].X -le 0 -or $topLeft[0].Y -ge 0) { throw '锚点错误' }
'Passed'

