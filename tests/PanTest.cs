using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

namespace Glow
{
    internal static class PanTest
    {
        static int checks;
        static void Check(bool value,string msg){if(!value)throw new Exception(msg);checks++;}
        [STAThread]public static int Main(string[] args)
        {
            try{return Run(args);}catch(Exception e){Console.Error.WriteLine(e.GetType().FullName+" "+e.Message+" "+e.StackTrace);return 1;}
        }
        static int Run(string[] args)
        {
            var o=new Options{Click=false,Trail=false,PanMark=true,Exclusions="secret-program",PanFollow=false,PanColor="#26AC8C"};
            o.Normalize();var scene=new Scene();var cfg=new FxConfig(o,o.Chinese,1,true);
            scene.Move(111,200,0,cfg);scene.InputButton(2,true,111,200,0,cfg);
            Check(scene.Panning&&scene.Direction(o,1)==-1&&scene.WaveCount==0,"center");
            scene.InputButton(2,false,111,200,45,cfg);scene.Move(111,156,80,cfg);
            Check(scene.Panning&&scene.Direction(o,1)==0,"up");
            scene.Move(111,241,90,cfg);Check(scene.Direction(o,1)==2,"down");
            scene.Move(140,200,100,cfg);Check(scene.Direction(o,1)==1,"right");
            scene.Move(72,200,110,cfg);Check(scene.Direction(o,1)==3,"left");
            scene.InputButton(2,true,72,200,141,cfg);Check(!scene.Panning,"toggle stop");
            scene.InputButton(2,false,72,200,157,cfg);
            scene.InputButton(2,true,72,200,240,cfg,true,false);Check(!scene.Panning,"link");
            scene.InputButton(2,false,72,200,265,cfg);
            scene.InputButton(2,true,72,200,320,cfg,true,true);Check(scene.Measure(321,cfg).IsEmpty,"pending real cursor");
            scene.CheckPan(720,false,false);Check(!scene.Panning,"unproven native cursor");
            scene.InputButton(2,false,72,200,775,cfg);scene.InputButton(2,true,72,200,899,cfg,true,true);
            scene.CheckPan(930,true,false);Check(!scene.Measure(931,cfg).IsEmpty,"native marker accepted");
            scene.Wheel(72,200,975,120,false,cfg);Check(!scene.Panning,"wheel stops");
            scene.Clear();
            var hashes=new HashSet<string>();
            using(var sheet=new Bitmap(8*104,4*104,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(sheet)){
                g.Clear(Color.FromArgb(44,57,76));
                for(int i=0;i<8;i++)for(int j=0;j<4;j++){
                    var variant=o.Clone();variant.PanFamily=i;variant.PanSize=76;variant.PanPower=100;
                    var art=new FxConfig(variant,variant.Chinese,1,true);
                    scene.Clear();
                    float x=52+i*104,y=52+j*104;
                    scene.Move(x,y,1000,art);scene.InputButton(2,true,x,y,1000,art);
                    if(j>0)scene.Move(x+(j==3?80:0),y+(j==1?-80:j==2?80:0),1070,art);
                    var area=scene.Measure(1071,art);Check(area.Contains((int)x,(int)y),"plate bounds");
                    scene.Draw(g,1071,art);
                    var bmp=PanArt.Raster(i,variant.PanColor,56,scene.Direction(variant,1));
                    var pixels=new byte[56*56*4];bmp.CopyPixels(pixels,56*4,0);
                    Check(hashes.Add(Convert.ToBase64String(pixels)),"distinct marker "+i+" "+j);
                }
                sheet.Save("bin/pan.png",ImageFormat.Png);
            }
            scene.Release();
            string output=args.Length==0?"bin/scroll.zip":args[0];
            ScrollPackage.Export(output,new Options(),Mode.English);
            using(var z=ZipFile.OpenRead(output)){
                Check(z.Entries.Count==7,"package");
                foreach(var name in ScrollPackage.Files)Check(z.GetEntry(name)?.Length>100,"content "+name);
                Check(z.GetEntry("mark.png").Length>256,"icon");
            }
            Check(!ScrollPackage.MarkData(o,Mode.English).Contains(o.Exclusions),"no user settings");
            Console.WriteLine("PASS "+checks);return 0;
        }
    }
}
