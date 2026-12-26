using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Diagnostics;

namespace Glow
{
    internal static class TrailTest
    {
        static int tests;
        static void Check(bool value,string label)
        {
            if(!value)throw new Exception("FAIL: "+label);
            tests++;
        }
        static Options Selected()
        {
            return new Options{TrailWidth=44,TrailMs=685,TrailLength=300,TrailPower=76,TrailGlow=8};
        }
        static PointF Motion(float distance,int kind)
        {
            if(kind==0)return new PointF(634-distance,60.5f);
            if(kind==1)return new PointF(610-distance*.8f,213.5f-78*(float)Math.Sin(distance*.014));
            if(kind==2)return new PointF(580-distance*.84f,435-64*(float)Math.Sin(distance*.017));
            return new PointF(596-distance*.89f,600+30*(float)Math.Sin(distance*.022));
        }
        static Scene Build(int kind,FxConfig cfg,int n,int dt,float interval,int now)
        {
            var s=new Scene();
            for(int i=n-1;i>=0;i--){
                var p=Motion(i*interval,kind);
                s.Move(p.X,p.Y,now-i*dt,cfg);
            }
            return s;
        }
        static Bitmap Picture(bool alpha,int n,int dt,float interval,int lag,string hex=null)
        {
            int now=6000;
            var o=Selected();
            var bmp=new Bitmap(680,alpha?120:676,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(bmp)){
                g.Clear(alpha?Color.Transparent:Color.FromArgb(13,22,36));
                for(int k=0;k<(alpha?1:4);k++){
                    o.TrailStyle=k==2?2:k==3?1:0;
                    var cfg=new FxConfig(o,hex??(k==2?o.English:k==3?o.Caps:o.Chinese),2,true);
                    var s=Build(k,cfg,n,dt,interval,now);
                    var rect=s.Measure(now+lag,cfg);
                    if(!rect.IsEmpty)s.Draw(g,now+lag,cfg);
                }
            }
            return bmp;
        }
        static int Steps(Bitmap b)
        {
            int rises=0,peak=0,total=0,worst=0;
            int x0=630;int prev=b.GetPixel(x0,60).A;
            for(int x=x0-1;x>=65;x--){
                int a=b.GetPixel(x,60).A;
                if(a>prev+1)rises++;
                peak=Math.Max(peak,a-prev);
                worst=Math.Max(worst,Math.Abs(a-prev));
                total+=Math.Abs(a-prev);
                prev=a;
            }
            Console.WriteLine("Straight centerline: rises="+rises+" max rising step="+peak+" total variation="+total+" max step="+worst);
            Check(rises==0,"No bright joints");
            Check(worst<=3,"Continuous alpha");
            Check(b.GetPixel(x0,60).A>125,"Visible head");
            Check(b.GetPixel(16,60).A==0,"Bounded length");
            return rises;
        }
        static void Turns()
        {
            var o=Selected();
            o.TrailLength=680;o.TrailMs=830;
            using(var b=new Bitmap(1024,600,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                g.Clear(Color.FromArgb(13,22,36));
                for(int i=0;i<3;i++){
                    o.TrailStyle=i==1?2:0;
                    o.TrailSmooth=i==2?0:80;
                    var cfg=new FxConfig(o,i==1?o.English:o.Chinese,1.5f,true);
                    for(int k=0;k<2;k++){
                        var scene=new Scene();
                        for(int j=0;j<190;j++){
                            float t=j/189f;
                            float x=k==0?65+425*t:735+173*(float)Math.Sin((t-.17)*6.65f);
                            float y=k==0?75*(float)Math.Sin(t*10):75*(float)Math.Sin(12*t);
                            if(k==0)x+=(j%2==0?1:-1);
                            y+=100+i*200;
                            scene.Move((int)x,(int)y,3000+j*2,cfg);
                        }
                        scene.Measure(3378,cfg);scene.Draw(g,3378,cfg);scene.Release();
                    }
                }
                b.Save("bin/turns.png",ImageFormat.Png);
            }
        }
        static void Positions()
        {
            var o=Selected(); var cfg=new FxConfig(o,o.Chinese,1,true);
            var t=new Trail();
            for(int i=0;i<3800;i++){
                t.Record(i,0,i,cfg);
                t.Record(i+.5f,.5f,i,cfg);
            }
            var rect=t.Prepare(3799,cfg);
            var tip=t.PointAt(0);
            Check(t.Visible&&rect.Contains(3799,0)&&t.VertexCount>30,"High-rate samples are retained");
            Check(tip.X==3799.5f&&tip.Y==.5f,"Newest position fixed");
            var prev=tip;
            for(int i=1;i<t.VertexCount;i++){
                var q=t.PointAt(i);
                Check(q.Distance>prev.Distance&&q.Fade<=prev.Fade&&q.Fade>=0,"Continuous taper");
                prev=q;
            }
            Check(Math.Abs(prev.Distance-300)<.01f&&prev.Fade==0,"Length interpolated");
            Check(t.Prepare(3799+o.TrailMs,cfg).IsEmpty&&!t.Active,"Expired stroke clears");
            t.Record(10,10,100,cfg);t.Record(80,10,127,cfg);
            t.Record(1100,30,131,cfg);Check(t.Prepare(131,cfg).IsEmpty,"No bridge on teleport");
            t.Record(1150,30,157,cfg);Check(!t.Prepare(157,cfg).IsEmpty,"Re-entry");
            t.Record(1110,55,1300,cfg);Check(t.Prepare(1300,cfg).IsEmpty,"Pause longer than life");
            t.Release();
            t.Record(20,50,1000,cfg);t.Record(80,50,1060,cfg);t.Record(140,50,1120,cfg);
            t.Prepare(1000+o.TrailMs+15,cfg);
            var end=t.PointAt(t.VertexCount-1);
            Check(Math.Abs(end.X-35)<.02f&&end.Fade<.001f,"Time cutoff between samples");
            var scene=new Scene();
            scene.Move(12,10,10,cfg);scene.Move(30,10,30,cfg);
            Check(!scene.Measure(30,cfg).IsEmpty,"Trail enabled");
            scene.Move(50,10,50,cfg,false);
            Check(scene.Measure(50,cfg).IsEmpty,"Precision-mode suppression");
            foreach(int style in new[]{0,1,2}){
                o.TrailStyle=style;o.TrailPower=0;cfg=new FxConfig(o,o.Chinese,1,true);
                var empty=Build(1,cfg,20,10,20,1800);
                Check(empty.Measure(1800,cfg).IsEmpty,"Power zero");
            }
            Console.WriteLine("Anchoring, 1-ms samples, elapsed-time and length cuts, jump rejection: OK");
        }
        static void Taper()
        {
            const int now=7520;
            var o=Selected();
            o.TrailWidth=60;o.TrailGlow=0;
            var cfg=new FxConfig(o,o.English,2,true);
            var scene=Build(0,cfg,100,5,8,now);
            using(var image=new Bitmap(680,125,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(image)){
                int prior=255;
                for(int lag=0;lag<=o.TrailMs+20;lag+=5){
                    g.Clear(Color.Transparent);
                    if(!scene.Measure(now+lag,cfg).IsEmpty)scene.Draw(g,now+lag,cfg);
                    int a=image.GetPixel(606,60).A;
                    Check(a<=prior&&prior-a<=(lag==0?255:3),"Smooth stop fade at "+lag);
                    prior=a;
                }
                Check(prior==0,"Invisible on stop");
            }
            Console.WriteLine("Stop fade and zero glow: OK");
        }
        static void Lines()
        {
            int minAlpha=255,columns=0;
            foreach(float scale in new[]{1f,1.25f,1.5f,1.75f,2f}){
                foreach(int style in new[]{0,2})foreach(int width in new[]{5,44}){
                    var o=Selected();o.TrailWidth=width;o.TrailStyle=style;o.TrailGlow=0;
                    var cfg=new FxConfig(o,o.English,1,true);
                    using(var b=new Bitmap(700,360,PixelFormat.Format32bppPArgb))
                    using(var g=Graphics.FromImage(b)){
                        var scene=new Scene();
                        for(int i=0;i<=26;i++){
                            float x=i*12+18;
                            scene.Move(x,90+48*(float)Math.Sin(x*.036),i*12,cfg);
                        }
                        g.ScaleTransform(scale,scale);
                        scene.Measure(312,cfg);scene.Draw(g,312,cfg);
                        for(int x=(int)(189*scale);x<=(int)(325*scale);x++){
                            int a=0;
                            for(int y=24;y<320;y++)a=Math.Max(a,b.GetPixel(x,y).A);
                            if(a==0)throw new Exception("Gap in stroke at "+x+" for "+width+" / "+style+" scale "+scale);
                            minAlpha=Math.Min(minAlpha,a);columns++;
                        }
                        scene.Release();
                    }
                }
            }
            Check(minAlpha>0,"Native DPI continuity");
            Console.WriteLine(columns+" columns of curved thin + regular ribbons and twins, 100-200% DPI, no holes. Min peak="+minAlpha);
        }
        static void Coordinates()
        {
            var o=Selected(); o.TrailLength=1000;o.TrailMs=1200;o.TrailWidth=200;o.TrailGlow=32;
            var cfg=new FxConfig(o,o.English,2,true);
            using(var b=new Bitmap(2220,420,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                g.TranslateTransform(3400,1850);
                var scene=new Scene();
                for(int i=0;i<200;i++)scene.Move(-3340+10.5f*i,-1640.5f,6*i,cfg);
                var bounds=scene.Measure(1194,cfg);
                Check(bounds.Width<=2304&&bounds.Right<0,"Negative coordinates");
                scene.Draw(g,1194,cfg);
                int prev=0;
                for(int x=200;x<=2140;x++){
                    int a=b.GetPixel(x,209).A;
                    if(a<prev||a-prev>3)throw new Exception("Tiled alpha seam at x="+x+" a="+a+" prev="+prev);
                    prev=a;
                }
                Check(prev>=180,"Extended trail");
            }
            Console.WriteLine("Oversized glow, tiled rendering on negative desktop: OK");
        }
        static double Jitter(int smooth)
        {
            var o=Selected();o.TrailSmooth=smooth;
            var cfg=new FxConfig(o,o.English,1,true);
            var t=new Trail();
            for(int i=0;i<120;i++)t.Record(2.5f*i,50+(i%2==0?.65f:-.65f),4*i,cfg);
            t.Prepare(476,cfg);
            double total=0;
            for(int i=1;i<t.VertexCount;i++)total+=Math.Abs(t.PointAt(i).Y-t.PointAt(i-1).Y);
            return total;
        }
        static void Smooth()
        {
            double raw=Jitter(0),smooth=Jitter(80);
            Console.WriteLine("Vertical travel on a noisy straight path "+raw.ToString("F1")+" -> "+smooth.ToString("F1")+" px");
            Check(smooth<raw*.35,"Reduces small jerky reversals");
        }
        static void Benchmark(int count)
        {
            var o=Selected();
            var cfg=new FxConfig(o,o.Chinese,2,true);
            using(var bmp=new Bitmap(680,400,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(bmp)){
                var s=new Scene();long[] times=new long[count];
                var watch=Stopwatch.StartNew();
                for(int i=-16;i<count;i++){
                    long tick=watch.ElapsedTicks;
                    long now=10000+8*i;
                    for(int k=0;k<4;k++){
                        double a=(4*i+k)*.021;
                        s.Move(340+260*(float)Math.Cos(a),200+145*(float)Math.Sin(a*1.43),now+k*2,cfg);
                    }
                    g.Clear(Color.Transparent);
                    var bounds=s.Measure(now+6,cfg);if(!bounds.IsEmpty)s.Draw(g,now+6,cfg);
                    if(i>=0)times[i]=watch.ElapsedTicks-tick;
                }
                Array.Sort(times);
                double factor=1000.0/Stopwatch.Frequency;
                Console.WriteLine("Trail drawing over "+count+" frames: avg="+(times.Average()*factor).ToString("F3")+"ms median="+(times[count/2]*factor).ToString("F3")+"ms p95="+(times[(int)(count*.95)]*factor).ToString("F3")+"ms p99="+(times[(int)(count*.99)]*factor).ToString("F3")+"ms");
            }
        }
        [STAThread] public static int Main(string[] args)
        {
            try {
                string name="new";
                using(var b=Picture(false,28,16,36,0))b.Save("bin/"+name+"-trail.png",ImageFormat.Png);
                using(var b=Picture(false,140,4,6,0))b.Save("bin/"+name+"-dense.png",ImageFormat.Png);
                using(var b=Picture(true,26,16,32,0))Steps(b);
                Turns();Positions();Taper();Lines();Coordinates();Smooth();
                Benchmark(420);
                Console.WriteLine("PASS "+tests);
                return 0;
            } catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
