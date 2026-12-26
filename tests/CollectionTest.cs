using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;

namespace Glow
{
    internal static class CollectionTest
    {
        static int count;
        static void Check(bool value,string what)
        {
            if(!value)throw new Exception(what);
            count++;
        }
        static int Signature(BitmapSource image)
        {
            int n=image.PixelWidth;
            var buf=new byte[4*n*n];image.CopyPixels(buf,n*4,0);
            int hash=0;
            foreach(byte b in buf)hash=unchecked(hash*31+b);
            return hash;
        }
        // Axis and diagonal resize handles must keep the Windows direction
        // even in themes drawn on a hand-placed pixel grid.
        static void ResizeDirection(int family,Role role,BitmapSource image)
        {
            int n=image.PixelWidth;
            var buf=new byte[n*n*4];image.CopyPixels(buf,n*4,0);
            double xx=0,yy=0,xy=0;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                double w=buf[4*(y*n+x)+3],dx=x+.5-n*.5,dy=y+.5-n*.5;
                xx+=w*dx*dx;yy+=w*dy*dy;xy+=w*dx*dy;
            }
            bool valid=role==Role.Vertical?yy>xx*1.5:role==Role.Horizontal?xx>yy*1.5:
                role==Role.DownRight?xy>.16*(xx+yy):xy<-.16*(xx+yy);
            Check(valid,"wrong resize direction "+family+" "+role+" "+n);
        }
        static void Compare()
        {
            Check(Names.Shape.Length==8&&Names.Letter.Length==8&&Names.Subtitle.Length==8,"families");
            Check(new Options().Shape==0&&Names.Shape[0]=="素白"&&Names.Shape[3]=="弧光","legacy order");
            var all=new HashSet<int>();
            foreach(Role role in Roles.SystemRoles){
                var seen=new HashSet<int>();
                for(int family=0;family<Names.Shape.Length;family++){
                    var a=Art.Raster(family,role,"#FF4050",64,.31);
                    var b=Art.Raster(family,role,"#3385FF",64,.31);
                    var c=Art.Raster(family,role,"#20CE74",64,.31);
                    var trio=new HashSet<int>{Signature(a),Signature(b),Signature(c)};
                    Check(trio.All(all.Add),"duplicate between roles "+family+" "+role);
                    Check(trio.Count==3,"state colour "+family+" "+role);
                    Check(seen.Add(Signature(a)),"missing variation "+family+" "+role);
                    if(Roles.Frames(role,true)>1)
                        Check(Signature(a)!=Signature(Art.Raster(family,role,"#FF4050",64,.02)),"animation "+family+" "+role);
                    foreach(int n in new[]{16,20,24,25,32,48,53,64,96,144,224}){
                        var bmp=Art.Raster(family,role,"#3385FF",n);
                        var buf=new byte[n*n*4];bmp.CopyPixels(buf,n*4,0);
                        if(role==Role.Vertical||role==Role.Horizontal||role==Role.DownRight||role==Role.DownLeft)
                            ResizeDirection(family,role,bmp);
                        var p=Roles.Hot(role,n);
                        Check(p.X>=0&&p.X<n&&p.Y>=0&&p.Y<n,"hotspot outside "+role);
                        if(role==Role.Arrow||role==Role.Link||role==Role.Up||role==Role.Help||role==Role.Work||role==Role.Pen){
                            int max=0;
                            for(int i=Math.Max(0,(int)p.Y-1);i<=Math.Min(n-1,(int)p.Y+1);i++)
                                for(int j=Math.Max(0,(int)p.X-1);j<=Math.Min(n-1,(int)p.X+1);j++)
                                    max=Math.Max(max,buf[4*(i*n+j)+3]);
                            Check(max>42,"empty tip "+family+" "+role+" "+n);
                        }
                    }
                }
            }
            Console.WriteLine("Eight distinct families, all 17 roles, 3 input colours, 11 scales, animated phases and active tips OK");
        }
        static void Save()
        {
            var o=new Options();o.Normalize();
            for(int i=0;i<8;i++){
                o.Shape=i;o.Switch("code");o.Shape=7-i;o.Switch("home");Store.Save(o);o=Store.Load();
                Check(o.Shape==i&&o.FindProfile("code").Values.Shape==7-i,"saved family "+i);
                string path=Path.Combine(Store.Root,Names.Letter[i]+"-"+Names.Shape[i]+".zip");
                CursorExport.Write(o,path);
                using(var zip=ZipFile.OpenRead(path)){
                    Check(zip.Entries.Count==51,"pack "+i);
                    Check(zip.Entries.Count(x=>x.Name.EndsWith(".ani"))==15,"animated states");
                }
            }
            Console.WriteLine("Scene persistence and 408 individual cursor exports OK");
        }
        [STAThread] public static int Main(string[] args)
        {
            try{
                Store.Root=Path.GetFullPath("bin/collections-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Store.Root);
                Compare();Save();
                if(args.Length==1){
                    var o=Store.Read(args[0]);
                    string copy=Path.Combine(Store.Root,"roundtrip.json");
                    Store.Save(o,copy);
                    var js=new JavaScriptSerializer();
                    Check(js.Serialize(js.DeserializeObject(File.ReadAllText(args[0])))==js.Serialize(js.DeserializeObject(File.ReadAllText(copy))),"1.3 profile roundtrip");
                    Console.WriteLine("1.3 config unchanged after roundtrip in test directory");
                }
                Console.WriteLine("PASS "+count);return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
