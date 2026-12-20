$ErrorActionPreference = 'Stop'
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SunshoreSceneryAtlas {
    static byte[,] Alpha(Bitmap b, bool clearNoise) {
        var data = b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
        var buf = new byte[b.Height*data.Stride];
        Marshal.Copy(data.Scan0,buf,0,buf.Length);
        var alpha = new byte[b.Height,b.Width];
        // Some sheets carry low opacity matte noise over every empty gutter.
        // Use a separate alpha cutoff only on those sheets.
        int matte=0;
        for(int i=3; i<buf.Length; i+=4*71) if(buf[i]>18) matte++;
        bool hazy = matte > b.Height*b.Width*.84/71;
        for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++) {
            int k=y*data.Stride+x*4+3;
            if(clearNoise) {
                int floor = hazy ? 160 : 95;
                buf[k]=(byte)Math.Max(0, (buf[k]-floor)*255/(255-floor));
            }
            alpha[y,x]=buf[k];
        }
        if(clearNoise) Marshal.Copy(buf,0,data.Scan0,buf.Length);
        b.UnlockBits(data);
        return alpha;
    }

    static Rectangle Bounds(byte[,] a,int x0,int y0,int x1,int y1){
        int l=x1,t=y1,r=x0,b=y0;
        for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++) if(a[y,x]>100){
            l=Math.Min(l,x); t=Math.Min(t,y); r=Math.Max(r,x); b=Math.Max(b,y);
        }
        if(r-l<20 || b-t<20) throw new Exception("Empty frame");
        return Rectangle.FromLTRB(l,t,r+1,b+1);
    }

    public static void Slice(string src,int slot,int rows,string template,string dest){
        using(var art=new Bitmap(src))
        using(var old=new Bitmap(template)){
            var alpha=Alpha(art,true);
            int x=slot%3,y=slot/3;
            var bounds=Bounds(alpha,x*art.Width/3,y*art.Height/rows,(x+1)*art.Width/3,(y+1)*art.Height/rows);
            int w=rows==1?old.Width:256;
            int h=rows==1?old.Height:(int)Math.Round(256.0*bounds.Height/bounds.Width);
            using(var output=new Bitmap(w,h))
            using(var g=Graphics.FromImage(output)){
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(art,new Rectangle(0,0,w,h),bounds,GraphicsUnit.Pixel);
                output.Save(dest,ImageFormat.Png);
            }
        }
    }
}
"@
$base=(Resolve-Path "$PSScriptRoot/../Assets/Resources/Sprites/village").Path
$dir="$base/sunshore-painted"
New-Item -ItemType Directory -Force $dir|Out-Null
foreach($group in "Tall","Low","Rock","Boulders"){
    $rows=if($group -eq "Boulders"){2}else{1}
    for($i=0;$i -lt 3*$rows;$i++){
        $name=if($rows -eq 1){"ssbPalm$group$([char](65+$i))"}else{"boulder$i"}
        $old=if($rows -eq 1){"$base/props/$name.png"}else{"$base/props/ssbPalmTallA.png"}
        $out="$dir/$name.png"
        [SunshoreSceneryAtlas]::Slice("$PSScriptRoot/../docs/reference/sunshore-scenery/$group.png",$i,$rows,$old,$out)
        if(!(Test-Path "$out.meta")){
            $meta=[IO.File]::ReadAllText("$old.meta") -replace '(?m)^guid: [a-f0-9]{32}',("guid: "+[Guid]::NewGuid().ToString('N'))
            [IO.File]::WriteAllText("$out.meta",$meta)
        }
    }
}
