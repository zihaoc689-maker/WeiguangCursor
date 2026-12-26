using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Glow
{
    internal static class MotionTest
    {
        static int checks;
        static void Check(bool state,string what){if(!state)throw new Exception(what);checks++;}
        static long Total(Bitmap b,out long signature)
        {
            var box=new Rectangle(0,0,b.Width,b.Height);
            var data=b.LockBits(box,ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
            byte[] cells=new byte[data.Stride*b.Height];Marshal.Copy(data.Scan0,cells,0,cells.Length);b.UnlockBits(data);
            long n=0,hash=31;
            unchecked{
                for(int i=0;i<cells.Length;i+=4){
                    int a=cells[i+3];n+=a;
                    if(cells[i]>a||cells[i+1]>a||cells[i+2]>a)throw new Exception("invalid premultiplied pixel");
                    hash=hash*31+BitConverter.ToUInt32(cells,i);
                }
            }
            signature=hash;return n;
        }
        static void Draw(Options o,Bitmap b,Graphics g,int style,float z,long rest,out long bytes,out long sig)
        {
            var s=new Scene();o.TrailStyle=style;
            var cfg=new FxConfig(o,"#53DCC8",z,true);
            for(int j=0;j<181;j++){
                float x=75+2.6f*j,y=101+31*(float)Math.Sin(j*.062);
                s.Move(x,y,j,cfg);
            }
            s.Measure(180+rest,cfg);
            g.Clear(Color.Transparent);s.Draw(g,180+rest,cfg);g.Flush();
            bytes=Total(b,out sig);s.Release();
        }
        static void Lines()
        {
            using(var b=new Bitmap(640,212,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b))
            using(var sheet=new Bitmap(640,7*138,PixelFormat.Format32bppPArgb))
            using(var outer=Graphics.FromImage(sheet)){
                var o=new Options{TrailMs=430,TrailLength=600,TrailWidth=64,TrailPower=94,TrailGlow=8,ShapeCurve=true,SoftStop=true};
                o.Normalize();outer.Clear(Color.FromArgb(9,20,35));
                foreach(float z in new[]{1f,1.25f,1.5f,2f}){
                    var hashes=new HashSet<long>();
                    for(int j=0;j<Names.FxStyles.Length;j++){
                        long total,sig;Draw(o,b,g,j,z,0,out total,out sig);Check(total>11000&&hashes.Add(sig),"unique "+j);
                        if(z==1.5f)outer.DrawImage(b,new Rectangle(0,j*138,640,138),new Rectangle(0,33,640,138),GraphicsUnit.Pixel);
                        long fade;Draw(o,b,g,j,z,270,out fade,out sig);Check(fade<total&&fade>=0,"stop attenuation "+j);
                        Draw(o,b,g,j,z,431,out fade,out sig);Check(fade==0,"end "+j);
                        o.TrailPower=0;Draw(o,b,g,j,z,0,out total,out sig);Check(total==0,"zero");
                        o.TrailPower=94;
                    }
                }
                sheet.Save("bin/trails15.png",ImageFormat.Png);
            }
        }
        static void SmartLine()
        {
            var o=new Options{TrailWidth=52,TrailLength=650,TrailMs=600,Precise=true,EasePrecise=true,PreciseMs=100,
                SoftenTurn=true,TurnDim=85,DragDim=true,DragPower=30};
            var cfg=new FxConfig(o,o.Chinese,1,true);
            var t=new Trail();
            for(int i=0;i<201;i++)t.Record(i,80,i,cfg);
            t.Prepare(200,cfg);
            float alpha=t.PointAt(0).Fade;Check(alpha>.95f,"live");
            t.Interrupt(200,o);t.Prepare(250,cfg);Check(t.Visible&&t.PointAt(0).Fade<alpha*.60f&&t.PointAt(0).Fade>.30f,"mid-precision");
            t.Prepare(300,cfg);Check(!t.Visible&&!t.Active,"precision expired");
            for(int i=0;i<201;i++)t.Record(220-Math.Abs(i-100)*2,10,i,cfg);
            t.Prepare(200,cfg);Check(t.VertexCount>5,"reverse");
            float after=0;int index=-1;
            for(int i=0;i<t.VertexCount;i++)if(t.PointAt(i).Distance>274){index=i;after=t.PointAt(i).Fade;break;}
            Check(index>0,"turn sample");
            cfg.O.SoftenTurn=false;t.Prepare(200,cfg);
            Check(t.PointAt(index).Fade>after*2,"attenuation at reversal");
            t.Drag(true,200,o);t.Prepare(300,cfg);Check(t.PointAt(0).Fade<.31f,"drag fade");
            t.Drag(false,301,o);t.Prepare(401,cfg);Check(t.PointAt(0).Fade>.50f,"drag release");
            o.EasePrecise=false;t.Interrupt(401,o);Check(!t.Visible,"immediate precision");
            t.Release();
        }
        static void Dimming()
        {
            foreach(var r in Roles.SystemRoles){
                var a=Codec.Create(0,48,"#FF4050",r,true,910);
                var dim=FeedbackAssets.Scale(a,-35);
                Check(dim.Size==a.Size&&dim.Role==a.Role&&dim.Still[10]==a.Still[10]&&dim.Still[12]==a.Still[12],"hotspot");
                int high=0;
                for(int i=65;i<62+48*48*4;i+=4)high=Math.Max(high,dim.Still[i]);
                Check(high>=85&&high<=90,"35% opacity "+r);
            }
        }
        [STAThread]public static int Main()
        {
            try{Lines();SmartLine();Dimming();Console.WriteLine("PASS "+checks);return 0;}
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
