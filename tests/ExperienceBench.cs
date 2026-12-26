using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
namespace Glow{
internal static class ExperienceBench{
 static string Stats(List<double> d){
   d.Sort();return string.Format("n {0} | median {1:F2}ms | p95 {2:F2}ms | >8.33ms {3:F1}%",d.Count,d[d.Count/2],d[(int)Math.Floor(d.Count*.95)],100.0*d.Count(x=>x>1000.0/120)/d.Count);
 }
 static void Packs(Options o,float zoom){
  var build=new List<double>();var open=new List<double>();var sizes=new List<int>();
  var watch=Stopwatch.StartNew();
  for(int i=0;i<36;i++){
    var req=new CursorRequest(o,o.Accent((Mode)(1+i%3)),zoom,true);
    watch.Restart();var pack=CursorPack.Build(req,()=>false);double dt=watch.Elapsed.TotalMilliseconds;
    if(i>=6){build.Add(dt);sizes.Add(pack.Bytes);}
    watch.Restart();var c=pack.Prepare();dt=watch.Elapsed.TotalMilliseconds;CursorPack.Free(c);
    if(i>=6)open.Add(dt);
  }
  Console.WriteLine("pack raster (uncached) "+Stats(build));
  Console.WriteLine("prepare handles (cached bytes) "+Stats(open)+" mean bytes "+sizes.Average());
 }
 static void Draw(Options o,float z,string label,double travel){
    var s=new Scene();var cfg=new FxConfig(o,o.Chinese,z,true);
    var times=new List<double>(); var areas=new List<double>();
    double sec=0;
    int previous=0;var watch=Stopwatch.StartNew();
    using(var b=new Bitmap(2200,1800,PixelFormat.Format32bppPArgb))
    using(var g=Graphics.FromImage(b)){
      for(int i=0;i<411;i++){
        int now=(int)Math.Round(1000.0*i/120);
        for(int j=previous;j<=now;j++){
          sec=j*.001*travel;
          float x=(float)(z*(975+670*Math.Sin(sec*.96)));
          float y=(float)(z*(650+420*Math.Sin(sec*1.87+.74)));
          s.Move((int)x,(int)y,j,cfg);
        }
        previous=now+1;
        watch.Restart();var bounds=s.Measure(now,cfg);if(!bounds.IsEmpty){
           g.ResetTransform();g.SetClip(new Rectangle(0,0,bounds.Width,bounds.Height));
           g.TranslateTransform(-bounds.X,-bounds.Y);
           s.Draw(g,now,cfg);g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
           g.ResetClip();
        }
        double dt=watch.Elapsed.TotalMilliseconds;
        if(i>=51){times.Add(dt);areas.Add((double)bounds.Width*bounds.Height);}
      }
    }
    Console.WriteLine(label+" "+Stats(times)+"  avg drawing area "+Math.Round(areas.Average()));
    s.Release();
 }
 [STAThread] public static int Main(string[] a){
   var o=a.Length>0?Store.Read(a[0]):new Options{TrailMs=500,TrailLength=800,TrailWidth=68,TrailGlow=9,TrailSmooth=50,Gradient=true,Adaptive=true};o.Normalize();
   var def=new Options();def.Normalize();
   Store.Root=System.IO.Path.GetFullPath("bin/isolated");
   Native.Pt p; float scale=Native.GetCursorPos(out p)?Native.MonitorScale(p):1.5f;
   Console.WriteLine("zoom {0} size {1}  life {2}  len {3}  smooth {4}  prefer fast {5}",scale,o.Size,o.TrailMs,o.TrailLength,o.TrailSmooth,o.FastInput);
   Packs(o,scale);
   for(int i=0;i<2;i++){
    Draw(def,scale,"default quick",3.25);
    Draw(o,scale,"selected slow",.44);
    Draw(o,scale,"selected quick",3.25);
   }
   return 0;
 }
}
}
