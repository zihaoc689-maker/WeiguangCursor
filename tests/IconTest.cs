using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Glow
{
    internal static class IconTest
    {
        static void Png(BitmapSource image,string name)
        {
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(image));
            using(var s=File.Create(name))enc.Save(s);
        }
        [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
        static void Check(string file)
        {
            var ice=new IconBitmapDecoder(new Uri(Path.GetFullPath(file)),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            Console.WriteLine("Frames "+string.Join(", ",ice.Frames.Select(x=>x.PixelWidth+"x"+x.PixelHeight)));
            if(!Brand.Sizes.SequenceEqual(ice.Frames.Select(x=>x.PixelWidth).OrderBy(x=>x)))throw new Exception("ICO entries");
            if(!ice.Frames.All(x=>x.PixelHeight==x.PixelWidth))throw new Exception("Non-square entry");
            foreach(int n in Brand.Sizes){
                // Test the native handle, not the legacy Icon.ToBitmap PNG parser.
                IntPtr h=Native.LoadImage(IntPtr.Zero,file,1,n,n,0x10);
                if(h==IntPtr.Zero)throw new Exception("Cannot load "+n);
                try{
                    using(var ic=System.Drawing.Icon.FromHandle(h))
                    using(var bmp=ic.ToBitmap()){
                        if(bmp.Width!=n||bmp.Height!=n||bmp.GetPixel(0,0).A>5||bmp.GetPixel(n/2,n/2).A!=255)
                            throw new Exception("Native icon failed at "+n+" (width "+bmp.Width+", corner "+bmp.GetPixel(0,0).A+")");
                    }
                }finally{DestroyIcon(h);}
                if(n<256)using(var stream=File.OpenRead(file))
                using(var icon=new System.Drawing.Icon(stream,n,n))
                using(var bmp=icon.ToBitmap()){
                    if(icon.Width!=n||bmp.Width!=n||bmp.GetPixel(0,0).A>5||bmp.GetPixel(n/2,n/2).A!=255)
                        throw new Exception("Framework icon failed at "+n);
                }
            }
            Console.WriteLine("Decoded all sizes "+string.Join(", ",Brand.Sizes));
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern uint PrivateExtractIcons(string file,int index,int w,int h,out IntPtr icon,out uint id,uint count,uint flags);
        static void CheckExe(string file)
        {
            foreach(int n in Brand.Sizes){
                IntPtr h;uint id;
                if(PrivateExtractIcons(file,0,n,n,out h,out id,1,0)!=1||h==IntPtr.Zero)throw new Exception("No EXE icon at "+n);
                try{
                    using(var icon=System.Drawing.Icon.FromHandle(h))
                    using(var b=icon.ToBitmap()){
                        var ink=b.GetPixel(n/2,n/2);var mint=b.GetPixel(3*n/4,n/4);
                        if(icon.Width!=n||b.GetPixel(0,0).A>15||ink.G>100||mint.G<170||mint.R>130)
                            throw new Exception("Unexpected EXE artwork "+n+" at "+ink+" "+mint);
                    }
                }finally{DestroyIcon(h);}
            }
            Console.WriteLine("Win32 icon extraction from "+Path.GetFileName(file)+" verified");
        }
        [STAThread] public static int Main(string[] args)
        {
            try{
                Directory.CreateDirectory("bin");
                string file="bin/Glow.ico";Brand.Pack(file);
                Png(Brand.Raster(256),"bin/brand.png");
                var v=new DrawingVisual();
                using(var g=v.RenderOpen()){
                    for(int i=0;i<2;i++){
                        double y=80+160*i;
                        g.DrawRectangle(i==0?new SolidColorBrush(Color.FromRgb(11,17,27)):Brushes.WhiteSmoke,null,new Rect(0,y-80,688,160));
                        double x=28;
                        foreach(int n in new[]{128,72,48,40,32,28,24,20,16}){
                            g.DrawImage(Brand.Raster(n),new Rect(x,y-n/2,n,n));
                            x+=n+28;
                        }
                    }
                }
                var rt=new RenderTargetBitmap(688,320,96,96,PixelFormats.Pbgra32);rt.Render(v);
                Png(rt,"bin/brand-sizes.png");
                Check(file);
                if(args.Length>0&&args[0].EndsWith(".exe",StringComparison.OrdinalIgnoreCase))CheckExe(Path.GetFullPath(args[0]));
                if(args.Contains("--pack"))File.Copy(file,"assets/Glow.ico",true);
                if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes("assets/Glow.ico")))throw new Exception("Icon resource out of date");
                Console.WriteLine("PASS");return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
