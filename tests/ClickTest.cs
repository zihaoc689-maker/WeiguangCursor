using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace Glow
{
    internal static class ClickTest
    {
        static int tests;
        static void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);tests++;}
        static FxConfig Config(int style=0,int bands=1,float zoom=2f)
        {
            var o=new Options{ClickStyle=style,LeftRings=bands,ClickMs=330,ClickRadius=36,ClickWidth=24,ClickGlow=8};
            return new FxConfig(o,o.English,zoom,true);
        }
        static void Sheet(int count)
        {
            const int cell=174;
            var steps=new[]{15,54,96,142,191,249,302};
            using(var b=new Bitmap(cell*steps.Length,cell*Names.ClickStyles.Length,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                g.Clear(Color.FromArgb(13,22,36));
                for(int k=0;k<Names.ClickStyles.Length;k++){
                    var cfg=Config(k,count);
                    var scene=new Scene();
                    int i=0;
                    foreach(int ms in steps){
                        scene.Clear();
                        scene.Click(cell*i+cell/2,cell*k+cell/2,100,0,cfg);
                        scene.Measure(100+ms,cfg);scene.Draw(g,100+ms,cfg);i++;
                    }
                }
                b.Save("bin/clicks"+count+".png",ImageFormat.Png);
            }
        }
        static void Timing()
        {
            foreach(int duration in new[]{80,330,2000})foreach(int fade in new[]{25,85,95})
            foreach(int pace in new[]{0,1,2})foreach(int count in new[]{1,2,3,4}){
                var o=new Options{ClickPace=pace,ClickMs=duration,ClickFade=fade};
                for(int i=0;i<count;i++){
                    var start=ClickMotion.Sample(o,0,count,i,1);
                    var end=ClickMotion.Sample(o,duration,count,i,1);
                    Check(start.Alpha==0&&end.Alpha<.000001f,"zero at birth and death");
                    float max=0;bool past=false;
                    var prev=start;
                    for(int j=1;j<=1000;j++){
                        var m=ClickMotion.Sample(o,j*.001f*duration,count,i,1);
                        if(m.Radius+1e-5<prev.Radius||m.Travel<0||m.Travel>1)throw new Exception("radius not monotonic");
                        if(m.Alpha<-.001f||m.Alpha>.90f||Math.Abs(m.Alpha-prev.Alpha)>.12f)
                            throw new Exception("alpha jump");
                        if(m.Alpha<prev.Alpha-.0001f)past=true;
                        if(past&&m.Alpha>prev.Alpha+.0001f)throw new Exception("re-brightened");
                        max=Math.Max(max,m.Alpha);prev=m;
                    }
                    Check(max>.48f&&Math.Abs(1-prev.Travel)<.0001f,"attack then release");
                }
            }
            var a=new Options();
            float s=ClickMotion.Sample(a,140,1,0,1).Travel;
            a.ClickPace=1;float slow=ClickMotion.Sample(a,140,1,0,1).Travel;
            a.ClickPace=2;float fast=ClickMotion.Sample(a,140,1,0,1).Travel;
            Check(fast>s&&s>slow,"pace control");
            Console.WriteLine("Motion envelopes, staggered waves, no radius reversal: OK");
        }

        static int Peak(Bitmap b,out long sum)
        {
            var bytes=new byte[b.Width*b.Height*4];
            var data=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            Marshal.Copy(data.Scan0,bytes,0,bytes.Length);b.UnlockBits(data);
            int peak=0;sum=0;
            for(int i=3;i<bytes.Length;i+=4){
                int a=bytes[i];sum+=a;if(a>peak)peak=a;
                if(bytes[i-1]>a||bytes[i-2]>a||bytes[i-3]>a)throw new Exception("Premultiplied alpha violation");
            }
            return peak;
        }
        static void CheckPixels()
        {
            using(var b=new Bitmap(192,192,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                var scene=new Scene();
                var scores=new HashSet<long>();
                for(int i=0;i<Names.ClickStyles.Length;i++){
                    var cfg=Config(i);
                    int[] ages={0,8,24,70,140,240,295,320,329,330};
                    scene.Clear();scene.Click(96,96,100,0,cfg);
                    long sum=0;
                    int[] peaks=ages.Select(ms=>{
                        g.Clear(Color.Transparent);
                        if(!scene.Measure(100+ms,cfg).IsEmpty)scene.Draw(g,100+ms,cfg);
                        int peak=Peak(b,out sum);
                        if(ms==140)scores.Add(sum);
                        return peak;
                    }).ToArray();
                    Console.WriteLine("Peak "+i+" at "+string.Join("/",ages)+" ms = "+string.Join("/",peaks));
                    Check(peaks[0]==0&&peaks[1]>0&&peaks[1]<peaks[2],"soft attack");
                    Check(peaks[3]>75&&peaks[3]<=228,"visible power");
                    Check(peaks[6]<40&&peaks[7]<3&&peaks[8]==0&&peaks[9]==0,"smooth release");
                    Check(scene.Measure(431,cfg).IsEmpty,"nothing left after click");
                }
                Check(scores.Count==Names.ClickStyles.Length,"distinct style images");
            }
        }
        static void Settings()
        {
            Store.Root=Path.Combine(Environment.CurrentDirectory,"bin","click-settings-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Store.Root);
            File.WriteAllText(Store.PathName,"{\"Shape\":1,\"Size\":29,\"ClickPower\":89,\"ClickMs\":330,\"TrailSmooth\":48,\"TrailMs\":415,\"TrailWidth\":51}");
            var o=Store.Load();
            Check(o.ClickPace==0&&o.ClickStyle==0&&o.ClickFade==85,"1.1 settings migration");
            Check(o.Shape==1&&o.TrailMs==415&&o.TrailSmooth==48&&o.TrailWidth==51&&o.ClickMs==330,"Retain old preferences");
            o.ClickPace=2;o.ClickStyle=5;o.ClickFade=56;o.MiddleRings=0;o.RightRings=4;
            Store.Save(o);o=Store.Load();
            Check(o.ClickPace==2&&o.ClickStyle==5&&o.ClickFade==56&&o.MiddleRings==0&&o.RightRings==4,"persist style and timings");
            o.ClickPace=29;o.ClickStyle=-1;o.ClickFade=-24;o.Normalize();
            Check(o.ClickPace==2&&o.ClickStyle==0&&o.ClickFade==25,"clamp bad input");
            Console.WriteLine("Existing configuration migration and round trip OK");
        }

        static void Stress(int size,int rate,int count,int style,float zoom)
        {
            var o=new Options{ClickRadius=size,ClickStyle=style,LeftRings=count,ClickMs=rate>4?850:330};
            if(size==160){o.ClickGlow=32;o.ClickWidth=160;}
            var cfg=new FxConfig(o,o.Chinese,zoom,true);
            int n=size==160?36:240;
            int w=(int)(2*ClickMotion.Reach(o,zoom))+40;
            var scene=new Scene();
            using(var b=new Bitmap(w,w,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                double[] frames=new double[n];long last=-1000;
                var timer=Stopwatch.StartNew();
                for(int i=0;i<n+5;i++){
                    long time=i*8,stamp=timer.ElapsedTicks;
                    if(time-last>=1000/rate){
                        last=time;scene.Click(w/2,w/2,time,0,cfg);
                    }
                    if(i==0&&size==160)for(int j=1;j<Math.Max(1,rate/2);j++)
                        scene.Click(w/2,w/2,-1000*j/rate,0,cfg);
                    g.Clear(Color.Transparent);
                    var extent=scene.Measure(time,cfg);
                    if(extent.IsEmpty&&time-last<o.ClickMs)throw new Exception("Prematurely empty frame");
                    scene.Draw(g,time,cfg);
                    double ms=(timer.ElapsedTicks-stamp)*1000.0/Stopwatch.Frequency;
                    if(i>=5)frames[i-5]=ms;
                }
                Array.Sort(frames);
                Console.WriteLine("style="+style+" "+size+"px x"+zoom+" rings="+count+" cps="+rate+" median="+frames[n/2].ToString("F3")+"ms p95="+frames[(int)(n*.95)].ToString("F3")+"ms");
                Check(scene.Measure(100000,cfg).IsEmpty,"empty after clicking");
            }
        }

        static void Scaling()
        {
            var scale=new ClickScale();
            foreach(int f in new[]{2,3,4}){
                // A constant premultiplied colour must remain exact across
                // all phases, including a tile's reconstruction gutter.
                int p=unchecked((int)0xE00B62CC);
                int[] field=Enumerable.Repeat(p,14*19).ToArray();
                scale.Reserve(12*f,17*f,f);
                scale.Reconstruct(field,14,19,f);
                Check(scale.Result.Take(12*f*17*f).All(x=>x==p),"constant press colour");
            }
            scale.Release();
            var o=new Options{ClickPower=100,ClickRadius=160,ClickGlow=32,ClickWidth=160,LeftRings=4};
            using(var b=new Bitmap(1740,940,PixelFormat.Format32bppPArgb))
            using(var crop=new Bitmap(220,170,PixelFormat.Format32bppPArgb))
            using(var large=Graphics.FromImage(b))
            using(var part=Graphics.FromImage(crop)){
                for(int i=0;i<Names.ClickStyles.Length;i++){
                    o.ClickStyle=i;
                    var cfg=new FxConfig(o,o.Caps,4,true);
                    var scene=new Scene();
                    scene.Click(-1311,550,100,0,cfg);
                    scene.Measure(294,cfg);
                    large.Clear(Color.Transparent);large.ResetTransform();large.TranslateTransform(2181,-80);
                    part.Clear(Color.Transparent);part.ResetTransform();part.TranslateTransform(1228,-188);
                    scene.Draw(large,294,cfg);scene.Draw(part,294,cfg);
                    int changed=0;
                    for(int y=0;y<crop.Height;y++)for(int x=0;x<crop.Width;x++){
                        var a=crop.GetPixel(x,y);var other=b.GetPixel(953+x,108+y);
                        if(Math.Abs(a.A-other.A)>1)changed++;
                    }
                    Check(changed==0,"clipping and multi-tile seams "+i+" count "+changed);
                    scene.Release();
                }
            }
            Console.WriteLine("Multi-tile phase, DPI translation and independent clip checks OK");
        }
        static void Geometry()
        {
            foreach(float scale in new[]{1f,1.25f,1.5f,1.75f,2f}){
                using(var b=new Bitmap(260,260,PixelFormat.Format32bppPArgb))
                using(var g=Graphics.FromImage(b)){
                    g.TranslateTransform(130,130);g.ScaleTransform(scale,scale);
                    for(int k=0;k<Names.ClickStyles.Length;k++){
                        var cfg=Config(k,4,1f);
                        var scene=new Scene();
                        scene.Click(0,0,0,0,cfg);scene.Click(0,0,40,1,cfg);scene.Click(0,0,97,2,cfg);
                        var box=scene.Measure(170,cfg);
                        Check(box.Left<0&&box.Top<0&&box.Right>0&&box.Bottom>0,"negative desktop coords");
                        g.Clear(Color.Transparent);scene.Draw(g,170,cfg);
                        long sum;
                        Check(Peak(b,out sum)>60&&sum>0,"DPI and double click");
                        for(int j=0;j<260;j++){
                            if((b.GetPixel(j,0).A|b.GetPixel(j,259).A|b.GetPixel(0,j).A|b.GetPixel(259,j).A)!=0)
                                throw new Exception("outside click bounds");
                        }
                        scene.Release();
                    }
                }
            }
            var set=new Options{ClickPower=0};var quiet=new FxConfig(set,set.Caps,1,true);
            var s=new Scene();s.Click(0,0,0,0,quiet);
            Check(s.Measure(1,quiet).IsEmpty,"no light at power 0");
            s.Click(0,0,0,-1,quiet);
            Check(!s.Measure(1,quiet).IsEmpty,"separate locator");
            s.Clear();set.Click=false;set.ClickPower=100;quiet=new FxConfig(set,set.Caps,1,true);
            s.Click(0,0,0,1,quiet);
            Check(s.Measure(1,quiet).IsEmpty,"disabled");
            var first=Config(0);var second=Config(4);
            s.Click(0,0,0,0,first);
            using(var b=new Bitmap(200,200,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                long original,updated;
                g.TranslateTransform(100,100);
                s.Measure(129,first);s.Draw(g,129,first);Peak(b,out original);
                g.Clear(Color.Transparent);s.Measure(129,second);s.Draw(g,129,second);Peak(b,out updated);
                Check(original==updated&&updated!=0,"active burst keeps the original style");
            }
            Check(s.Measure(130,quiet).IsEmpty,"disable immediately clears existing pulses");
            Console.WriteLine("Multiple buttons, DPI, disable, indicator isolation, in-flight switch OK");
        }
        [STAThread] public static int Main()
        {
            try{
                Sheet(1);Sheet(2);Timing();CheckPixels();Settings();Geometry();Scaling();
                for(int k=0;k<Names.ClickStyles.Length;k++)Stress(36,10,2,k,1.5f);
                Stress(160,2,4,0,2f);Stress(160,8,4,0,2f);Stress(160,8,4,4,2f);
                Console.WriteLine("PASS "+tests);return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
