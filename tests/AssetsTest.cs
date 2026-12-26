using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using Point=System.Windows.Point;
using Rect=System.Windows.Rect;
using Color=System.Windows.Media.Color;
using Brushes=System.Windows.Media.Brushes;

namespace Glow
{
    internal static class AssetsTest
    {
        [DllImport("user32.dll",SetLastError=true)] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr h,int w,int height,uint frame,IntPtr brush,uint flags);
        [DllImport("gdi32.dll",EntryPoint="GetObjectW")] static extern int GetObject(IntPtr h,int bytes,out BitmapInfo bmp);
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo{public int Type,Width,Height,Stride; public ushort Planes,Pixel;public IntPtr Bits;}
        static int Digest(IntPtr handle,int n,uint frame)
        {
            using(var bmp=new Bitmap(n,n,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(bmp)) {
                    g.Clear(System.Drawing.Color.Black);
                    IntPtr dc=g.GetHdc();
                    bool ok=DrawIconEx(dc,0,0,handle,n,n,frame,IntPtr.Zero,3);
                    g.ReleaseHdc(dc);
                    if(!ok)return 0;
                }
                int index=0;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    index=unchecked(index*37+bmp.GetPixel(x,y).ToArgb());
                return index;
            }
        }
        static void Inspect(IntPtr h,Role r,int n,bool ani)
        {
            Native.IconInfo info;
            if(!Native.GetIconInfo(h,out info))throw new Exception("GetIconInfo failed "+r);
            try {
                BitmapInfo data;
                GetObject(info.Color,Marshal.SizeOf(typeof(BitmapInfo)),out data);
                var hot=Roles.Hot(r,n);
                if(info.IsIcon!=0||hot.X!=info.HotX||hot.Y!=info.HotY||n!=data.Width||n!=data.Height)
                    throw new Exception($"{r} actual {data.Width} {data.Height} {info.HotX}/{info.HotY} expected {n} ({hot})");
                if(ani){
                    int first=Digest(h,n,0),other=Digest(h,n,5);
                    if(first==0||other==0||first==other)throw new Exception("Animation failed "+r+" "+first+" "+other);
                }
            } finally {Native.DeleteObject(info.Color);Native.DeleteObject(info.Mask);}
        }
        static void SavePng(BitmapSource bmp,string path)
        {
            using(var stream=File.Create(path)){
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));encoder.Save(stream);
            }
        }
        static void Sheet()
        {
            var v=new DrawingVisual();
            var o=new Options();
            using(var dc=v.RenderOpen()){
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(17,27,42)),null,new Rect(0,0,1240,1122));
                dc.DrawRectangle(Brushes.WhiteSmoke,null,new Rect(640,0,600,964));
                for(int i=0;i<Names.Shape.Length;i++){
                    int k=0;
                    foreach(var a in new []{o.Chinese,o.English,o.Caps}){
                        dc.DrawImage(Art.Raster(i,Role.Arrow,a,104),new Rect(30+125*k,9+120*i,104,104));k++;
                    }
                    int x=400;
                    foreach(int n in new[]{16,24,32,48,60}){
                        dc.DrawImage(Art.Raster(i,Role.Arrow,o.Chinese,n),new Rect(x,61+120*i-n/2,n,n));x+=n+11;
                    }
                    x=669;
                    foreach(int n in new[]{16,24,32,48,60,72,96,110}){
                        dc.DrawImage(Art.Raster(i,Role.Arrow,o.English,n),new Rect(x,61+120*i-n/2,n,n));x+=n+13;
                    }
                }
                for(int i=0;i<Roles.Id.Length;i++){
                    dc.DrawImage(Art.Raster(0,(Role)i,o.Caps,56,.35),new Rect(22+71*i,988,56,56));
                    dc.DrawImage(Art.Raster(0,(Role)i,o.Chinese,32,.6),new Rect(33+71*i,1065,32,32));
                }
            }
            var rt=new RenderTargetBitmap(1240,1122,96,96,PixelFormats.Pbgra32);rt.Render(v);
            SavePng(rt,"bin/Assets.png");
        }
        [STAThread] public static void Main(string[] args)
        {
            try {
                Native.Pt pt;Native.GetCursorPos(out pt);
                Console.WriteLine("Monitor scale="+Native.MonitorScale(pt)+" input="+InputProbe.Read(Native.GetForegroundWindow()));
                foreach(uint id in Roles.Id)Console.WriteLine("System cursor "+id+" handle "+Native.LoadCursor(IntPtr.Zero,(IntPtr)(int)id));
                Sheet();Brand.Pack("bin/Glow.ico");
                var t=Stopwatch.StartNew();int checks=0;
                foreach(int n in new[]{48,16,24,32,64,96,144,224}){
                    long start=t.ElapsedMilliseconds;
                    for(int family=0;family<Names.Shape.Length;family++)foreach(Role r in Enum.GetValues(typeof(Role))){
                        var asset=Codec.Create(family,n,"#FF4050",r,true,900);
                        IntPtr h=asset.Open();
                        try{Inspect(h,r,n,asset.IsAnimated);checks++;}
                        finally{Native.DestroyCursor(h);}
                        if(asset.IsAnimated) {
                            h=asset.Open(false);try{Inspect(h,r,n,false);checks++;}finally{Native.DestroyCursor(h);}
                        }
                    }
                    Console.WriteLine("Size "+n+" OK  "+(t.ElapsedMilliseconds-start)+" ms");
                }
                Console.WriteLine("Passed "+checks+" checks, "+t.ElapsedMilliseconds+" ms.");
            }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
        }
    }
}
