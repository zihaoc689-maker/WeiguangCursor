using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
namespace Glow
{
    internal static class AdaptiveTest
    {
        static int checks;
        static void Check(bool ok,string why){if(!ok)throw new Exception(why);checks++;}
        static Options Basis()
        {
            return new Options{
                Trail=true,TrailLength=984,TrailWidth=51,TrailMs=415,TrailSmooth=48,TrailPower=76,
                SlowLength=32,SlowLight=54,SlowWidth=42,FastSpeed=1200,Adaptive=true
            };
        }
        static Trail Line(Options options,int speed,float dpi,int dt)
        {
            var trail=new Trail();var cfg=new FxConfig(options,"#FF4050",dpi,true);
            for(int t=0;t<=960;t+=dt)trail.Record(680+(t-960)*.001f*speed*dpi,80,t,cfg);
            trail.Prepare(960,cfg);return trail;
        }
        static float Length(Trail trail){return trail.PointAt(trail.VertexCount-1).Distance;}
        static void Geometry()
        {
            foreach(float dpi in new[]{1f,1.25f,1.5f,1.75f,2f})foreach(int dt in new[]{1,2,4,8,16}){
                var s=Basis();
                var slow=Line(s,120,dpi,dt);var fast=Line(s,1500,dpi,dt);
                s.Adaptive=false;
                var normal=Line(s,120,dpi,dt);var normalFast=Line(s,1500,dpi,dt);
                Check(Length(slow)/Length(normal)>.31&&Length(slow)/Length(normal)<.36,"time-limited slow trace "+Length(slow));
                Check(Math.Abs(Length(fast)-Length(normalFast))<.03,"fast reaches base length");
                Check(Math.Abs(slow.PointAt(0).X-680)<.001,"anchor");
                Check(slow.PointAt(0).Width<.46&&slow.PointAt(0).Fade<.57&&fast.PointAt(0).Width>.99&&fast.PointAt(0).Fade>.99,"adaptive pressure");
                s.Adaptive=true;s.TrailLength=80;s.TrailMs=1200;
                var shortTrail=Line(s,120,dpi,dt);
                Check(Math.Abs(Length(shortTrail)/dpi-27.12)<.22,"distance-limited trace "+Length(shortTrail)/dpi);
                s.SlowWidth=100;s.SlowLight=100;s.SlowLength=100;
                var maximum=Line(s,120,dpi,dt);
                Check(Math.Abs(Length(maximum)/dpi-80)<.05&&maximum.PointAt(0).Fade==1&&maximum.PointAt(0).Width==1,"100% control");
            }
            var o=Basis();var cfg2=new FxConfig(o,"#0088FF",1,true);
            var fade=Line(o,120,1,8);
            Check(!fade.Prepare(1050,cfg2).IsEmpty&&fade.Prepare(1160,cfg2).IsEmpty,"slow stop fade");
            Console.WriteLine("Speed thresholds, both length caps, 25 sampling rate/DPI combinations OK");
        }
        static Bitmap Render(Options s,int now)
        {
            var cfg=new FxConfig(s,"#FF0000",1,true);var trail=new Trail();
            for(int i=0;i<=320;i+=4)trail.Record(20.5f+i,45.5f,now-320+i,cfg);
            trail.Prepare(now,cfg);
            var image=new Bitmap(390,90,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(image)){g.Clear(Color.Transparent);trail.Draw(g,cfg);}
            trail.Release();return image;
        }
        static int Difference(Bitmap a,Bitmap b)
        {
            int dif=0;
            for(int x=0;x<a.Width;x++)for(int y=0;y<a.Height;y++)
                if(a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb())dif++;
            return dif;
        }
        static void Colors()
        {
            var s=Basis();s.Adaptive=false;s.TrailMs=1200;s.TrailWidth=77;s.TrailPower=100;s.TrailGlow=6;
            s.GradientEnd="#0000FF";s.GradientMiddle="#00FF00";s.GradientStop=50;s.FlowPeriod=1300;
            for(int style=0;style<3;style++){
                s.TrailStyle=style;s.Gradient=false;s.Triple=false;s.Flow=false;
                using(var basis=Render(s,1300)){
                    s.Gradient=true;
                    using(var gradient=Render(s,1300)){
                        Check(Difference(basis,gradient)>450,"two colors "+style);
                        if(style==0){
                            var start=gradient.GetPixel(335,45);var end=gradient.GetPixel(46,45);
                            Check(start.R>start.B+130&&end.B>end.R+130,"head and tail spectrum");
                            int misses=0;
                            for(int x=27;x<=339;x++)if(gradient.GetPixel(x,45).A==0)misses++;
                            Check(misses==0,"no gradient gaps");
                        }
                        s.Triple=true;
                        using(var triple=Render(s,1300)){
                            Check(Difference(triple,gradient)>450,"three colors "+style);
                            if(style==0){var mid=triple.GetPixel(180,45);Check(mid.G>mid.R+145&&mid.G>mid.B+145,"green midpoint");}
                            s.GradientStop=25;
                            using(var moved=Render(s,1300))Check(Difference(triple,moved)>300,"move stop "+style);
                            s.GradientStop=50;
                            s.Flow=true;s.FlowDepth=82;
                            using(var pulse=Render(s,1300))
                            using(var shift=Render(s,1950))
                            using(var loop=Render(s,2600)){
                                Check(Difference(pulse,shift)>350,"flow changes "+style);
                                Check(Difference(pulse,loop)==0,"seamless loop "+style);
                            }
                            s.FlowDepth=0;
                            using(var still=Render(s,1900))Check(Difference(triple,still)==0,"zero flow "+style);
                            s.Gradient=false;s.FlowDepth=100;
                            using(var mono=Render(s,1300))Check(Difference(mono,basis)>300,"standalone flow "+style);
                        }
                    }
                }
            }
            Console.WriteLine("All three trail styles: RGB stops, flow speed and independent toggles OK");
        }
        static void Performance()
        {
            var o=Basis();o.Flow=true;o.Gradient=true;o.Triple=true;
            var scene=new Scene();var cfg=new FxConfig(o,"#FF4050",1,true);
            using(var image=new Bitmap(1080,540,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(image)){
                var costs=new double[360];var clock=new Stopwatch();
                for(int i=0;i<360;i++){
                    int t=i*8;
                    for(int j=0;j<8;j++){
                        float x=(float)(540+420*Math.Sin(.006*(t+j))),y=(float)(270+160*Math.Cos(.011*(t+j)));
                        scene.Move(x,y,t+j,cfg);
                    }
                    clock.Restart();
                    scene.Measure(t+7,cfg);
                    g.Clear(Color.Transparent);scene.Draw(g,t+7,cfg);
                    clock.Stop();costs[i]=clock.Elapsed.TotalMilliseconds;
                }
                Array.Sort(costs);
                Console.WriteLine("360 frames, 1000 Hz input, velocity + gradient + flow, median "+costs[180].ToString("0.00")+" ms, p95 "+costs[342].ToString("0.00")+" ms");
                scene.Release();scene.Move(0,0,3000,cfg);scene.Move(50,50,3010,cfg);
                Check(!scene.Measure(3010,cfg).IsEmpty,"rebuild after idle");scene.Draw(g,3010,cfg);scene.Release();
            }
        }
        [STAThread]public static int Main()
        {
            try{Geometry();Colors();Performance();Console.WriteLine("PASS "+checks);return 0;}
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
