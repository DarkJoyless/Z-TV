Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new("$pwd\logo.png")
$ico=[IO.BinaryWriter]::new([IO.File]::Create("$pwd\z.ico"))
$ico.Write([int16]0);$ico.Write([int16]1);$ico.Write([int16]6)
$offset=102
$images=@()
foreach($n in 16,24,32,48,64,256){
$t=[Drawing.Bitmap]::new($n,$n)
$g=[Drawing.Graphics]::FromImage($t)
$g.SmoothingMode='AntiAlias'
$g.InterpolationMode='HighQualityBicubic'
$p=[Drawing.Drawing2D.GraphicsPath]::new()
$d=$n*.42;$q=$n-$d
$p.AddArc(0,0,$d,$d,180,90);$p.AddArc($q,0,$d,$d,270,90);$p.AddArc($q,$q,$d,$d,0,90);$p.AddArc(0,$q,$d,$d,90,90);$p.CloseFigure()
$g.FillPath([Drawing.Drawing2D.LinearGradientBrush]::new($t.GetBounds([ref]([Drawing.GraphicsUnit]::Pixel)),[Drawing.Color]::FromArgb(0,0,0),[Drawing.Color]::FromArgb(0,0,0),45.0),$p)
$g.DrawImage($b,[int]($n*.14),[int]($n*.14),[int]($n*.72),[int]($n*.72))
if($n -eq 256){$t.Save("$pwd\mark.png",[Drawing.Imaging.ImageFormat]::Png)}
$m=[IO.MemoryStream]::new();$t.Save($m,[Drawing.Imaging.ImageFormat]::Png)
$images+=,($m.ToArray())
$ico.Write([byte]($n%256));$ico.Write([byte]($n%256));$ico.Write([int16]0);$ico.Write([int16]1);$ico.Write([int16]32);$ico.Write([int32]$m.Length);$ico.Write([int32]$offset);$offset+=$m.Length
}
foreach($img in $images){$ico.Write([byte[]]$img)};$ico.Close()


