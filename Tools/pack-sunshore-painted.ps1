param([string]$Pattern = '*.png')
$ErrorActionPreference = 'Stop'
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SunshoreAtlas {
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
                int floor = hazy ? 160 : 72;
                buf[k]=(byte)Math.Max(0, (buf[k]-floor)*255/(255-floor));
            }
            alpha[y,x]=buf[k];
        }
        if(clearNoise) Marshal.Copy(buf,0,data.Scan0,buf.Length);
        b.UnlockBits(data);
        return alpha;
    }

    // A generated sheet can have unequal gutters. Find the lowest-alpha cut
    // near each expected boundary, independently for every row.
    static int Cut(byte[,] a,int n,bool rows,int first,int last) {
        int len=a.GetLength(rows?0:1);
        if(n==0 || n==4) return n*len/4;
        int center=n*len/4, best=center;
        double min=double.MaxValue;
        for(int k=center-len/15;k<=center+len/15;k++){
            double score=Math.Abs(k-center)*.03;
            for(int j=first;j<last;j++) for(int off=-2;off<2;off++)
                if((rows?a[k+off,j]:a[j,k+off])>70) score+=1;
            if(score<min){best=k;min=score;}
        }
        if(min>25) Console.WriteLine("Check gutter {0} {1} {2}",rows,first,best);
        return best;
    }
    static Rectangle Bounds(byte[,] a,int x0,int y0,int x1,int y1){
        int l=x1,t=y1,r=x0,b=y0;
        for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++) if(a[y,x]>100){
            l=Math.Min(l,x); t=Math.Min(t,y); r=Math.Max(r,x); b=Math.Max(b,y);
        }
        if(r-l<20 || b-t<20) throw new Exception("Empty frame");
        return Rectangle.FromLTRB(l,t,r+1,b+1);
    }
    public static void Pack(string src,string original,string dest){
        using(var art=new Bitmap(src))
        using(var old=new Bitmap(original))
        using(var atlas=new Bitmap(old.Width,old.Height))
        using(var g=Graphics.FromImage(atlas)){
            byte[,] a=Alpha(art,true), b=Alpha(old,false);
            int cell=old.Width/4;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.CompositingMode=CompositingMode.SourceCopy;
            for(int y=0;y<4;y++){
                int top=Cut(a,y,true,0,art.Width),bottom=Cut(a,y+1,true,0,art.Width);
                for(int x=0;x<4;x++){
                    int l=Cut(a,x,false,top,bottom),r=Cut(a,x+1,false,top,bottom);
                    var from=Bounds(a,l,top,r,bottom);
                    var to=Bounds(b,x*cell,y*cell,(x+1)*cell,(y+1)*cell);
                    double ratio=(double)from.Width*to.Height/from.Height/to.Width;
                    if(ratio<.72 || ratio>1.34) Console.WriteLine("Check aspect {0},{1} {2:F2}",x,y,ratio);
                    g.DrawImage(art,to,from,GraphicsUnit.Pixel);
                }
            }
            atlas.Save(dest,ImageFormat.Png);
        }
    }
}
"@
$root=(Resolve-Path "$PSScriptRoot/../Assets/Resources/Sprites/monsters").Path
foreach ($file in Get-ChildItem "$PSScriptRoot/../docs/reference/sunshore-painted" -Filter $Pattern) {
    $id=$file.BaseName.Split('-')[0]
    $original="$root/sunshore/$id/$($file.Name)"
    $dir="$root/sunshore-painted/$id"
    New-Item -ItemType Directory -Force $dir | Out-Null
    $out="$dir/$($file.Name)"
    Write-Host $file.Name
    [SunshoreAtlas]::Pack($file.FullName,$original,$out)
    if(!(Test-Path "$out.meta")){
        $meta=[IO.File]::ReadAllText("$original.meta") -replace '(?m)^guid: [a-f0-9]{32}',("guid: "+[Guid]::NewGuid().ToString('N'))
        [IO.File]::WriteAllText("$out.meta",$meta)
    }
}
