using System;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace Glow
{
    internal static class Stress
    {
        [DllImport("user32.dll",SetLastError=true)] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr h,int w,int height,uint frame,IntPtr brush,uint flags);
        [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr proc,uint flags);
        static long gdi,usr;
        static void Stat(string msg)
        {
            using(var p=Process.GetCurrentProcess()){
                gdi=GetGuiResources(p.Handle,0);usr=GetGuiResources(p.Handle,1);
                Console.WriteLine(msg+" GDI="+gdi+" USER="+usr+" handles="+p.HandleCount+" private="+p.PrivateMemorySize64/1048576+"MB managed="+GC.GetTotalMemory(false)/1048576+"MB");
            }
        }
        static int Hash(IntPtr h,int n,uint index)
        {
            using(var b=new Bitmap(n,n,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(b)){
                    g.Clear(Color.FromArgb(10,20,30));
                    var dc=g.GetHdc();bool ok=DrawIconEx(dc,0,0,h,n,n,index,IntPtr.Zero,3);
                    g.ReleaseHdc(dc);if(!ok)return 0;
                }
                int result=0;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)result=unchecked(result*31+b.GetPixel(x,y).ToArgb());
                return result;
            }
        }
        static void ProbeMemoryLoad()
        {
            foreach(int n in new[]{24,32,48,64,96,144,224}){
                int count=0;
                foreach(var role in Roles.SystemRoles){
                    var asset=Codec.Create(0,n,"#FF4050",role,true,900);
                    if(!asset.IsAnimated)continue;
                    var h=Native.CreateIconFromResourceEx(asset.Animation,(uint)asset.Animation.Length,false,0x30000,n,n,0);
                    if(h==IntPtr.Zero)continue;
                    try{
                        var baseline=asset.Open(true,false); 
                        try{
                            int f0=Hash(h,n,0),f3=Hash(h,n,6);
                            if(f0!=0&&f3!=0&&f0!=f3&&f0==Hash(baseline,n,0)&&f3==Hash(baseline,n,6))count++;
                        }finally {Native.DestroyCursor(baseline);}
                    } finally {Native.DestroyCursor(h);}
                }
                Console.WriteLine("Native animated memory load "+n+"px verified="+count);
            }
        }
        [STAThread] public static int Main(string[] args)
        {
            try{
                ProbeMemoryLoad();Stat("After memory test");
                var o=new Options();
                var packs=new List<CursorPack>();var timer=Stopwatch.StartNew();
                for(int i=0;i<64;i++){
                    o.Shape=i%Names.Shape.Length;
                    var c=new CursorRequest(o,o.Accent((Mode)(i%3+1)),1.5f,true);
                    var pack=CursorPack.Build(c,()=>false);
                    packs.Add(pack);if(packs.Count>5)packs.RemoveAt(0);
                    for(int j=0;j<5;j++)CursorPack.Free(pack.Prepare());
                    if(i%8==7)Stat((i+1)+" packs");
                }
                long time=timer.ElapsedMilliseconds;
                Stat("Switch baseline");
                long gbefore=gdi,ubefore=usr;
                timer.Restart();
                for(int i=0;i<300;i++)CursorPack.Free(packs[i%packs.Count].Prepare());
                Stat("300 prepared");
                Console.WriteLine("64 raster + 320 handle sets "+time+" ms. Cached 300 sets "+timer.ElapsedMilliseconds+" ms.");
                GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
                Stat("GC completed");
                if(gdi>gbefore+12||usr>ubefore+12)throw new Exception("Native handle leak");
                Console.WriteLine("PASS");
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
