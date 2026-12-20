# Side-by-side inspection of source and painted first idle frames.
param([switch]$Anime)
Add-Type -AssemblyName System.Drawing
$base=(Resolve-Path "$PSScriptRoot/../Assets/Resources/Sprites/monsters").Path
$canvas=[Drawing.Bitmap]::new(1312,1260)
$g=[Drawing.Graphics]::FromImage($canvas)
$g.Clear([Drawing.ColorTranslator]::FromHtml('#fff0d4'))
$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$ink=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#54343a'))
$teal=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#167571'))
$label=[Drawing.Font]::new('Segoe UI',14,[Drawing.FontStyle]::Bold)
$small=[Drawing.Font]::new('Segoe UI',11,[Drawing.FontStyle]::Bold)
$title=[Drawing.Font]::new('Segoe UI',24,[Drawing.FontStyle]::Bold)
$keys=if($Anime){'F8','F6'}else{'F7','F8'}
$sets=if($Anime){'sunshore-painted','sunshore-anime'}else{'sunshore','sunshore-painted'}
$file=if($Anime){'sunshore-f8-f6'}else{'sunshore-eight-comparison'}
$g.DrawString(('SUNSHORE   /   '+($keys -join '  +  ')),$title,$ink,32,18)
$ids='CoralHopper','HermitBouncer','SandyPuffle','CoconutBruiser','MangoPuffer','ReefShaman','TideJelly','SuncrestColossus'
for($i=0;$i -lt 8;$i++){
    $id=$ids[$i]
    $x=26+($i%2)*646
    $y=80+[math]::Floor($i/2)*292
    $g.FillRectangle([Drawing.Brushes]::OldLace,$x,$y,616,274)
    $g.DrawString(($id -creplace '([a-z])([A-Z])','$1 $2'),$label,$ink,$x+16,$y+10)
    for($j=0;$j -lt 2;$j++){
        $set=$sets[$j]
        $im=[Drawing.Image]::FromFile("$base/$set/sun$id/sun$id-idle.png")
        $r=[Drawing.Rectangle]::new(($x+32+304*$j),($y+14),244,244)
        $g.DrawImage($im,$r,0,0,384,384,[Drawing.GraphicsUnit]::Pixel)
        $im.Dispose()
        $g.DrawString($keys[$j],$small,$teal,($x+14+304*$j),($y+235))
    }
}
$canvas.Save("$PSScriptRoot/../docs/reference/$file.png",[Drawing.Imaging.ImageFormat]::Png)
$canvas.Dispose()
$g.Dispose()
$ink.Dispose()
$teal.Dispose()
$label.Dispose()
$small.Dispose()
$title.Dispose()
