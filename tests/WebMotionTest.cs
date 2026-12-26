using System;
using System.Drawing;
using System.Linq;
namespace Glow
{
    internal static class WebMotionTest
    {
        static int checks;
        static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);checks++;}
        static Native.Pt P(int x,int y){return new Native.Pt(x,y);}
        static FxConfig C(Options o,float zoom=1){return new FxConfig(o,o.Chinese,zoom,true);}
        static int Travel(WebMotion motion,int x,int y,int hz,int power,bool axis=false)
        {
            int total=0;
            for(int i=1;i<=hz;i++){
                motion.Step(P(x,y),i*1000/hz,power,out int dx,out int dy);
                total+=axis?dx:dy;
            }
            return total;
        }
        [STAThread]public static int Main(){
            try{
                var focus=new IntPtr(7);var origin=P(0,0);
                var t=new PanSite{Frame=focus,Point=origin,Horizontal=true,Vertical=true,Checked=0};
                var o=new Options();o.Normalize();
                Check(!WebGate.Enabled(C(o)),"off initially");o.BrowserPan=true;
                Check(WebGate.Enabled(C(o)),"enabled");
                Check(!WebGate.Enabled(new FxConfig(o,o.Chinese,1,false)),"effects off");
                Check(!WebGate.CanBegin(t,focus,origin,700,C(o),true,false),"stale");
                Check(!WebGate.CanBegin(t,new IntPtr(21),origin,35,C(o),true,false),"other window");
                Check(!WebGate.CanBegin(t,focus,P(3,4),80,C(o),true,false),"other hit");
                Check(!WebGate.CanBegin(t,focus,origin,35,C(o),true,true),"modifiers");
                Check(!WebGate.CanBegin(t,focus,origin,35,C(o),false,false),"not a managed role");
                Check(WebGate.CanBegin(t,focus,origin,50,C(o),true,false),"eligible");
                o.PanChrome=o.PanEdge=false;Check(!WebGate.Enabled(C(o)),"both disabled");o.PanEdge=true;
                foreach(float zoom in new[]{1f,1.25f,1.5f,2f,3f}){
                    var cfg=C(o,zoom);var m=new WebMotion(t,0,cfg);
                    int limit=(int)(zoom*o.PanDeadzone);
                    Check(m.Direction(P(limit,-limit))<0,"centre");
                    Check(m.Direction(P(limit+1,0))==1&&m.Direction(P(-limit-1,0))==3,"horizontal");
                    Check(m.Direction(P(0,-limit-1))==0&&m.Direction(P(0,limit+1))==2,"vertical");
                    Check(!m.EndOnRelease(P(0,0),280)&&!m.EndOnRelease(P(100,0),125)&&m.EndOnRelease(P(100,0),188),"smart");
                    int d=(int)(zoom*64);
                    var values=new[]{30,48,60,90,120,144,240}.Select(h=>Travel(new WebMotion(t,0,cfg),0,d,h,100)).ToArray();
                    Check(values.Max()-values.Min()<=1,"frame independence");
                    Check(Travel(new WebMotion(t,0,cfg),0,-d,120,100)==-values[0],"upward");
                    Check(Travel(new WebMotion(t,0,cfg),d,0,60,100,true)==values[0],"horizontal speed");
                    Check(Travel(new WebMotion(t,0,cfg),0,d,60,200)>=2*values[0],"speed control");
                    Check(Travel(new WebMotion(t,0,cfg),0,limit,60,100)==0,"deadzone");
                    Check(Travel(new WebMotion(t,0,cfg),0,int.MaxValue/100,90,260)<=3800,"speed cap");
                    m.Step(P(0,2500),100000,150,out int dx,out int dy);Check(dx==0&&dy<=152,"frame stall");
                    m.Step(P(0,0),100016,150,out dx,out dy);Check(dx==0&&dy==0,"no coasting in centre");
                }
                o.PanMode=2;Check(!new WebMotion(t,0,C(o)).EndOnRelease(P(80,80),800),"tap");
                o.PanMode=1;Check(new WebMotion(t,0,C(o)).EndOnRelease(origin,1),"hold only");
                o.PanHorizontal=false;t.Vertical=false;
                Check(!WebGate.CanBegin(t,focus,origin,50,C(o),true,false),"disabled axis");
                t.Vertical=true;Check(Travel(new WebMotion(t,0,C(o)),100,0,120,140,true)==0,"disable sideways");
                var neg=P(-1288,-210);var packed=(int)PanSite.Packed(neg);
                Check((short)packed==-1288&&(short)(packed>>16)==-210,"negative monitors");
                Check(!PanSite.FitsMessage(P(34472,10)),"large virtual desktop");
                o.PanMark=true;var view=new Scene();view.InputButton(2,true,13,14,70,C(o),true,true,true,false);
                Check(!view.Panning,"no duplicate overlay");view.Release();
                var snapshot=o.SnapshotLook();var changes=new Options();snapshot.CopyTo(changes);Check(!changes.BrowserPan,"theme cannot opt in");
                using(var bmp=new Bitmap(150,150))
                using(var g=Graphics.FromImage(bmp)){
                    for(int i=0;i<4;i++){g.Clear(Color.Transparent);WebMarker.Arrow(g,P(75,75),i,2,Color.Blue,Color.White);
                        Check(bmp.GetPixel(75,75).A>200,"directional cursor centre");}
                }
                Console.WriteLine("PASS "+checks+" checks for scroll input, frame scheduling, bounds and isolation");return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
