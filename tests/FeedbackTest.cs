using System;
using System.Collections.Generic;
using System.Diagnostics;
namespace Glow
{
    internal static class FeedbackTest
    {
        static int checks;
        static void Check(bool ok,string msg)
        {
            if(!ok)throw new Exception(msg);
            checks++;
        }
        static bool Near(double value,double expect){return Math.Abs(value-expect)<.0001;}
        static void Envelope()
        {
            var m=new PressMotion();
            var o=new Options{Press=true,Spring=true,PressDepth=20,PressTime=80,Overshoot=6,ReturnTime=200};
            m.Set(0,true,0,o);
            m.Set(0,false,12,o);
            Check(Near(m.Scale(0),1)&&Near(m.Scale(40),.9)&&Near(m.Scale(80),.8),"tap full stroke");
            Check(Near(m.Scale(188),1.06)&&Near(m.Scale(280),1)&&!m.Running,"spring at .54");
            m.Set(0,true,500,o);m.Set(2,true,510,o);m.Set(0,false,530,o);
            Check(Near(m.Scale(1000),.8)&&m.Held&&!m.Running,"multi-button hold");
            m.Set(2,false,1001,o);
            double prev=m.Scale(1072);m.Set(1,true,1072,o);
            Check(Near(m.Scale(1072),prev),"continuous re-press");
            m.Clear();o.Press=false;
            m.Set(0,true,1100,o);Check(Near(m.Scale(1170),1),"release only");m.Set(0,false,1170,o);
            Check(Near(m.Scale(1278),1.06)&&Near(m.Scale(1370),1),"release only peak");
            o.Press=true;o.Spring=false;o.PressMiddle=false;
            m.Set(2,true,1400,o);Check(!m.Running&&!m.Held,"per-button switch");
            m.Set(0,true,1401,o);m.Set(0,false,1420,o);
            double last=0;
            for(int i=1481;i<=1690;i++){double x=m.Scale(i);Check(x>=last&&x<=1,"monotone no spring");last=x;}
            Check(Near(last,1)&&!m.Running,"return");
        }
        static int Area(Asset a)
        {
            int total=0;
            for(int i=65;i<62+a.Size*a.Size*4;i+=4)total+=a.Still[i];
            return total;
        }
        static void Verify(Asset a)
        {
            var h=a.Open();
            try{
                Native.IconInfo info;
                Check(Native.GetIconInfo(h,out info),"open");
                try{
                    var hot=Roles.Hot(a.Role,a.Size);
                    Check(info.HotX==hot.X&&info.HotY==hot.Y&&info.IsIcon==0,"hotspot "+a.Role);
                }finally{Native.DeleteObject(info.Color);Native.DeleteObject(info.Mask);}
            }finally{Native.DestroyCursor(h);}
        }
        static void NativeAssets()
        {
            int count=0;
            foreach(int n in new[]{16,25,32,57,96,144})foreach(Role role in Roles.SystemRoles){
                var a=Codec.Create((int)role%Names.Shape.Length,n,"#20CE74",role,false,900);
                var small=FeedbackAssets.Scale(a,75);
                var large=FeedbackAssets.Scale(a,108);
                var hidden=FeedbackAssets.Scale(a,0);
                Check(Area(small)<Area(a)&&Area(small)>0,"shrink "+n+" "+role);
                Check(Area(large)>Area(a)*.96,"grow "+n+" "+role);
                Check(Area(hidden)==0,"transparent mask");
                Verify(small);Verify(large);Verify(hidden);count+=3;
            }
            Console.WriteLine("Windows native cursor resources with unchanged hotspots: "+count);
        }
        static void RoleChanges()
        {
            var calls=new List<Asset>();
            var f=new CursorFeedback(calls.Add);
            var arrow=Codec.Create(0,25,"#FF4050",Role.Arrow,false,900);
            var link=Codec.Create(0,25,"#FF4050",Role.Link,true,900);
            var busy=Codec.Create(0,25,"#FF4050",Role.Busy,true,900);
            IntPtr a=new IntPtr(1),l=new IntPtr(2),b=new IntPtr(3);
            f.Bind(a,arrow);f.Bind(l,link);f.Bind(b,busy);
            Check(f.Update(a,80)&&f.Update(a,80)&&calls.Count==1,"do not repeat");
            Check(f.Update(l,82)&&calls.Count==3&&calls[1]==arrow,"restore previous role");
            Check(!f.Update(IntPtr.Zero,90)&&calls.Count==4&&calls[3]==link&&calls[3].IsAnimated,"custom role restore");
            Check(f.Update(a,0)&&Area(calls[4])==0,"hide");
            Check(!f.Update(b,0)&&calls.Count==6&&calls[5]==arrow,"busy never hidden");
            Check(f.Update(l,0)&&!f.Update(l,100)&&calls[7]==link,"show on motion");
            f.Forget();Check(!f.Update(a,80)&&calls.Count==8,"stale map");
            var o=new Options{FrameLimit=true,MaxHz=85};
            Check(FxEngine.FxWindow.Limit(144,o)==85&&FxEngine.FxWindow.Limit(60,o)==60,"frame limit");
            o.Economy=true;Check(FxEngine.FxWindow.Limit(144,o)==30,"economy");
        }
        [STAThread] public static int Main()
        {
            try{Envelope();NativeAssets();RoleChanges();Console.WriteLine("PASS "+checks);return 0;}
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
