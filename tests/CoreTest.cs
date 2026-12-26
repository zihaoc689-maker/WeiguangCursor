using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using WF=System.Windows.Forms;

namespace Glow
{
    internal static class CoreTest
    {
        static int checks;
        static void Check(bool condition,string title)
        {
            if(!condition)throw new InvalidOperationException("FAILED: "+title);
            checks++;
        }
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr window,int i);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetKeyboardState([Out]byte[] state);
        [DllImport("user32.dll")] static extern bool SetKeyboardState(byte[] state);
        [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr proc,uint flags);
        static void Settings()
        {
            var a=new Options();
            Check(a.Shape==0&&a.Chinese=="#FF4050"&&a.English=="#3385FF"&&a.Caps=="#20CE74","Default palette");
            Check(a.PixelSize(1.5f)==48&&a.PixelSize(2f)==64,"DPI");
            a.Shape=2;a.ClickMs=500;a.TrailWidth=91;a.TrailSmooth=37;a.Chinese="#f734a4";
            a.Exclusions="abc.exe, de, xyz.exe\nC:\\Path\\有空 格.exe";
            Store.Root=Path.Combine(Environment.CurrentDirectory,"bin","config-"+Guid.NewGuid().ToString("N"));
            Store.Save(a);
            var b=Store.Load();
            Check(b.Shape==2&&b.Chinese=="#F734A4"&&b.ClickMs==500&&b.TrailWidth==91,"Read saved JSON");
            Check(b.TrailSmooth==37,"Saved smoothing value");
            Check(b.Excluded("ABC")&&b.Excluded("xyz")&&b.Excluded("DE")&&b.Excluded("有空 格")&&!b.Excluded("b"),"Exclusions");
            b.Shape=3;b.HaloAlways=true;b.LeftRings=4;
            Store.Save(b);
            var c=Store.Load();
            Check(c.Shape==3&&c.HaloAlways&&c.LeftRings==4,"Atomic write");
            File.WriteAllText(Store.PathName,"{broken}");
            Check(Store.Load().Shape==2,"Corrupt settings recovery");
            File.WriteAllText(Store.PathName,"{\"Shape\":99,\"Size\":-1,\"Chinese\":\"abc\",\"TrailWidth\":-123}");
            var d=Store.Read(Store.PathName);
            Check(d.Shape==Names.Shape.Length-1&&d.Size==16&&d.Chinese=="#FF4050"&&d.TrailWidth==5&&d.ClickMs==330,"Normalize old settings");
            Check(d.TrailSmooth==80,"Migrated default for missing smoothing");
            d.TrailSmooth=117;d.Normalize();Check(d.TrailSmooth==100,"Upper smooth bound");
            d.TrailSmooth=-9;d.Normalize();Check(d.TrailSmooth==0,"Lower smooth bound");
            var dest=Path.Combine(Store.Root,"test.zip");
            CursorExport.Write(new Options(),dest);
            using(var z=ZipFile.OpenRead(dest)){
                Check(z.Entries.Count==51,"Archive size");
                foreach(var entry in z.Entries){
                    bool ani=entry.Name.EndsWith(".ani");
                    using(var stream=entry.Open()){
                        var bytes=new byte[4];stream.Read(bytes,0,bytes.Length);
                        Check(ani?bytes[0]==82&&bytes[3]==70:bytes[2]==2&&bytes[0]==0,"Archive entry "+entry.Name);
                    }
                }
            }
            Console.WriteLine("Settings, exclusion matching, CUR/ANI export: OK");
        }
        static void Status()
        {
            Check(InputProbe.Resolve(false,4,true,0x401)==Mode.Chinese,"CN conversion");
            Check(InputProbe.Resolve(false,4,true,0x400)==Mode.English,"Chinese IME alphanumeric");
            Check(InputProbe.Resolve(false,4,false,0x401)==Mode.English,"IME closed");
            Check(InputProbe.Resolve(false,9,false,0)==Mode.English,"English keyboard");
            Check(InputProbe.Resolve(false,4,null,null)==Mode.Unknown,"IME blocked");
            Check(InputProbe.Resolve(true,4,true,0x401)==Mode.Caps,"Caps override Chinese");
            Check(InputProbe.Resolve(true,9,null,null)==Mode.Caps,"Caps override English");
            var old=new byte[256];Check(GetKeyboardState(old),"Thread-local keyboard state");
            var test=(byte[])old.Clone();
            try {
                test[0x14]=1;Check(SetKeyboardState(test),"Thread-local Caps");
                Check(InputProbe.Read(IntPtr.Zero)==Mode.Caps,"Caps true native");
            } finally {SetKeyboardState(old);}
            Console.WriteLine("Input detection priority OK; current foreground status="+InputProbe.Read(Native.GetForegroundWindow()));
        }
        static void CleanEffects()
        {
            var a=new Options{Halo=true};
            var cfg=new FxConfig(a,a.Chinese,1,true);
            Scene scene=new Scene();
            for(int i=0;i<64;i++)scene.Move(i*3,30+i,1000+i*4,cfg);
            scene.Click(220,90,1258,1,cfg);
            var box=scene.Measure(1360,cfg);
            Check(box.Width>40&&box.Height>40,"Effect bounds");
            Check(scene.Measure(4000,cfg).IsEmpty,"Fade out");
            scene.Clear();a.LeftRings=0;cfg=new FxConfig(a,a.English,1,true);
            scene.Click(36,53,200,0,cfg);
            Check(scene.Measure(240,cfg).IsEmpty,"Disabled left click");
            scene.Click(-2300,-1050,300,-1,cfg);var locator=scene.Measure(304,cfg);
            Check(locator.Left< -2300 && locator.Top< -1050 && locator.Width>60,"Negative desktop locator");
            a.HaloAlways=true;cfg=new FxConfig(a,a.English,1.5f,true);
            scene.Move(40,50,5000,cfg);scene.Measure(6000,cfg);
            Check(!scene.Measure(6000,cfg).IsEmpty&&scene.Steady(6000,cfg),"Persistent halo idle");
            var b=new Bitmap(960,356,PixelFormat.Format32bppPArgb);
            var g=Graphics.FromImage(b);
            g.Clear(Color.FromArgb(16,25,41));
            for(int i=0;i<3;i++){
                scene.Clear();a.TrailStyle=i;a.Halo=i==2;
                cfg=new FxConfig(a,i==0?a.Chinese:i==1?a.English:a.Caps,1.55f,true);
                for(int j=0;j<=35;j++)scene.Move(310+14*j,(float)(70+i*115-21*Math.Sin(j*.25)),j*7,cfg);
                scene.Click(114,65+i*115,100,i,cfg);scene.Measure(246,cfg);scene.Draw(g,246,cfg);
            }
            g.Dispose();b.Save("bin/fx.png",ImageFormat.Png);b.Dispose();
            Console.WriteLine("Effect lifetimes, locator, positions, styles OK");
        }
        static void NativeLayer()
        {
            IntPtr focus=Native.GetForegroundWindow();
            string error=null;
            var o=new Options();
            using(var app=new FxEngine(m=>{error=m;})){
                for(int n=0;n<50&&app.Hwnd==IntPtr.Zero;n++)Thread.Sleep(20);
                Check(app.Hwnd!=IntPtr.Zero,"FX window create "+error);
                int flags=GetStyle(app.Hwnd,-20);
                Console.WriteLine("Layer flags "+flags.ToString("X"));
                Check((flags&0x80800A8)==0x80800A8,"WS_EX_LAYERED + NOACTIVATE + TRANSPARENT + TOPMOST + TOOLWINDOW");
                var settings=new FxConfig(o,o.English,1.5f,true);
                using(var surface=new LayerSurface(app.Hwnd)){
                    // Draw only off the virtual desktop in this test.
                    var scene=new Scene();
                    var watch=Stopwatch.StartNew();
                    for(int i=0;i<550;i++){
                        long now=i*16;
                        int x=-14000+(int)(350*Math.Sin(i/49.0)),y=-8000+(int)(121*Math.Cos(i/33.0));
                        scene.Move(x,y,now,settings);
                        if(i%32==0)scene.Click(x,y,now,i%3,settings);
                        var bounds=scene.Measure(now,settings);
                        if(bounds.IsEmpty)continue;
                        surface.Present(scene,now,settings,bounds);
                    }
                    Console.WriteLine("550 layered-window frames in "+watch.ElapsedMilliseconds+" ms");
                    Check(IsWindowVisible(app.Hwnd),"Layer visible");
                    Check(focus==Native.GetForegroundWindow(),"Foreground retained");
                    surface.Hide();
                    Check(!IsWindowVisible(app.Hwnd),"Layer hidden");
                }
                app.Set(settings);
                Thread.Sleep(210);app.InPreview=true;Thread.Sleep(120);
                Check(!IsWindowVisible(app.Hwnd),"Overlay suppressed in preview");
                app.Set(null);Thread.Sleep(100);
                Check(error==null,"No frame error "+error);
            }
            Console.WriteLine("Native layer windows OK");
        }
        [STAThread]public static int Main(string[] args)
        {
            try{
                var proc=Process.GetCurrentProcess();
                var t=Stopwatch.StartNew();
                Settings();Status();CleanEffects();NativeLayer();
                Console.WriteLine("PASS "+checks+" checks; elapsed="+t.ElapsedMilliseconds+"ms  GDI="+GetGuiResources(proc.Handle,0)+" USER="+GetGuiResources(proc.Handle,1));
                return 0;
            } catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
