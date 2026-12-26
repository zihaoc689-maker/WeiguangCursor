#if !WEB_DESKTOP_TEST
#error This fixture requires the WebIntegrationTest build profile.
#endif
using System;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
namespace Glow
{
    internal static class DesktopTest
    {
        [DllImport("gdi32.dll",EntryPoint="GetObjectW")]
        static extern int GetObject(IntPtr h,int bytes,out BitmapInfo bmp);
        [DllImport("gdi32.dll")]static extern int GetBitmapBits(IntPtr h,int count,byte[] bits);
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo{public int Type,Width,Height,Stride;public ushort Planes,Pixel;public IntPtr Bits;}
        internal static volatile int alpha=-1,position,top,held,installed,restored,received;
        internal static volatile IntPtr Focus;
        internal static volatile string error;
        static volatile bool reject=false;
        static readonly List<int> path=new List<int>();
        internal static IntPtr arrow=Native.LoadCursor(IntPtr.Zero,new IntPtr((int)Roles.Id[0]));
        internal static bool Probe(ref Native.CursorInfo ci)
        {
            ci.Flags=1;ci.Screen=new Native.Pt(position,top);ci.Cursor=arrow;return true;
        }
        internal static short ButtonState(int key){return (short)(held==key?-32768:0);}
        internal static bool Restore(){restored++;alpha=-1;return true;}
        internal static bool Accept(IntPtr cursor,uint id)
        {
            if(reject&&id==Roles.Id[0]){reject=false;return false;}
            received++;
            if(id==Roles.Id[0]){
                Native.IconInfo info;
                if(!Native.GetIconInfo(cursor,out info))throw new Exception("GetIconInfo");
                try{
                    BitmapInfo data;
                    if(GetObject(info.Color,Marshal.SizeOf(typeof(BitmapInfo)),out data)==0)throw new Exception("GetObject");
                    int size=data.Stride*Math.Abs(data.Height);
                    byte[] bytes=new byte[size];
                    if(GetBitmapBits(info.Color,size,bytes)!=size)throw new Exception("GetBitmapBits");
                    int sum=0;
                    for(int p=3;p<bytes.Length;p+=4)sum+=bytes[p];
                    lock(path)path.Add(sum);
                    alpha=sum;
                }finally{Native.DeleteObject(info.Color);Native.DeleteObject(info.Mask);}
            }
            if(!Native.DestroyCursor(cursor))throw new Exception("Native resource cleanup");
            return true;
        }
        static int checks;
        internal static void Check(bool ok,string msg){if(!ok)throw new Exception(msg+" alpha="+alpha+" msg="+error);checks++;}
        internal static void Until(Func<bool> condition,string label,int timeout=1700)
        {
            var sw=Stopwatch.StartNew();
            while(!condition()&&error==null&&sw.ElapsedMilliseconds<timeout)Thread.Sleep(4);
            Check(error==null&&condition(),label);
        }
        internal static int Count{get{return checks;}}
    }
    internal sealed partial class WebGate
    {
        static volatile WebGate test;
        static Action<WebGate> nextTest;
        void TestTick(){
            test=this;
            Interlocked.Exchange(ref nextTest,null)?.Invoke(this);
        }
        internal static bool Loaded{get{return test!=null&&test.hook!=IntPtr.Zero;}}
        internal static bool Ready{get{return test!=null&&Volatile.Read(ref test.ready)!=null;}}
        internal static bool Live{get{return test?.Active!=null;}}
        internal static bool Send(int code){
            var done=new ManualResetEventSlim(false);bool result=false;
            Interlocked.Exchange(ref nextTest,g=>{
                IntPtr raw=Marshal.AllocHGlobal(48);
                try{
                    for(int i=0;i<48;i+=4)Marshal.WriteInt32(raw,i,0);
                    Marshal.WriteInt32(raw,0,DesktopTest.position);
                    Marshal.WriteInt32(raw,4,DesktopTest.top);
                    // Exercise the same mouse event callback. The test does not
                    // synthesize any input on the user's interactive desktop.
                    result=g.Filter(0,new IntPtr(code),raw)!=IntPtr.Zero;
                }finally{Marshal.FreeHGlobal(raw);done.Set();}
            });
            if(!done.Wait(1500))throw new Exception("gate tick failed");
            return result;
        }
    }
    internal static class WebIntegrationTest
    {
        delegate bool EnumProc(IntPtr h,IntPtr data);
        [StructLayout(LayoutKind.Sequential)]struct Rect { public int l,t,r,b;public override string ToString(){return l+","+t+":"+r+","+b;} }
        [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc cb,IntPtr data);
        [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr root,EnumProc cb,IntPtr data);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect rect);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder sb,int n);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder sb,int n);
        [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
        static string Class(IntPtr h){var b=new StringBuilder(128);GetClassName(h,b,128);return b.ToString();}
        static void PointAt(int x,int y){DesktopTest.position=x;DesktopTest.top=y;}
        static void Wait(Func<bool> fn,string msg,int ms=2100){DesktopTest.Until(fn,msg,ms);}
        static void Check(bool condition,string msg){DesktopTest.Check(condition,msg);}
        static void Move(int y,int ms){DesktopTest.top+=y;Thread.Sleep(ms);}
        static void Start(){
            Wait(()=>WebGate.Ready,"no eligible hit");
            Check(WebGate.Send(0x207),"middle press not accepted");
            Wait(()=>WebGate.Live&&DesktopTest.alpha==0,"pointer hide failed");
        }
        static void End(int a){Wait(()=>!WebGate.Live&&DesktopTest.alpha==a,"not restored");}
        [STAThread] public static int Main(string[] args){

            if(args.Length>0&&args[0]=="--watch")return RestoreGuard.Watch(args);
            try{
                if(args.Length==2&&args[0]=="--run")return LaunchTest.BrowserFixture(args[1]);
                if(args.Length==0)throw new ArgumentException("Use --run followed by the local node.exe path.");
                IntPtr root=IntPtr.Zero,view=IntPtr.Zero;
                EnumWindows((h,d)=>{
                    if(Class(h)!="Chrome_WidgetWin_1"||!IsWindowVisible(h))return true;
                    var b=new StringBuilder(128);GetWindowText(h,b,128);
                    if(!b.ToString().Contains("WG-Private-Scroll-QA"))return true;
                    root=h;return false;
                },IntPtr.Zero);
                if(root==IntPtr.Zero){Console.WriteLine("No test browser");return 1;}
                EnumChildWindows(root,(h,d)=>{

                    if(IsWindowVisible(h)&&Class(h)=="Chrome_RenderWidgetHostHWND")view=h;
                    return true;
                },IntPtr.Zero);
                if(view==IntPtr.Zero){Console.WriteLine("No view");return 2;}
                Rect rect;GetWindowRect(view,out rect);
                int x=rect.l+700,y=rect.t+340;
                if(args[0]=="preflight"){
                    if(!PostMessage(root,0x020a,new IntPtr(-120<<16),PanSite.Packed(new Native.Pt(x,y))))throw new Exception("Cannot send test wheel");
                    return 0;
                }
                Console.WriteLine("Browser "+Class(root)+" "+rect);
                var o=new Options{Shape=0,Size=38,Trail=true,Click=true,Press=true,Spring=true,PanMark=false,BrowserPan=true,PanSpeed=100};
                DesktopTest.Focus=root;PointAt(x,y);
                using(var cs=new CursorService(e=>DesktopTest.error=e,n=>DesktopTest.installed=n))
                using(var fx=new FxEngine(e=>DesktopTest.error=e,cs)){
                    cs.Change(new CursorRequest(o,o.Chinese,1,true));
                    Wait(()=>DesktopTest.installed==17,"cursor service",9000);int normal=DesktopTest.alpha;
                    Action refresh=()=>fx.Set(new FxConfig(o,o.Chinese,1.5f,true));refresh();
                    Wait(()=>WebGate.Loaded,"missing filter");
                    if(args[0]=="scope"){
                        bool chrome=new InputProbe().ProcessName(root).Equals("chrome",StringComparison.OrdinalIgnoreCase);
                        Wait(()=>WebGate.Ready,"missing first sample");
                        o.PanChrome=!chrome;o.PanEdge=chrome;refresh();
                        Wait(()=>!WebGate.Loaded,"filter present on an unselected browser");
                        Check(!WebGate.Ready,"stale site on disabled browser");
                        o.PanChrome=chrome;o.PanEdge=!chrome;refresh();
                        Wait(()=>WebGate.Loaded&&WebGate.Ready,"selected browser not reactivated");
                        DesktopTest.held=17;Check(!WebGate.Send(0x207),"Ctrl click captured");DesktopTest.held=0;
                        Start();WebGate.Send(0x208);DesktopTest.held=27;End(normal);
                    }else if(args[0]=="flow"){
                        Start();Check(WebGate.Send(0x208),"up");
                        Thread.Sleep(120);Check(WebGate.Live,"latch");
                        Move(158,610);Check(WebGate.Live,"movement prematurely cancelled");
                        Move(-158,350);
                        Move(-129,370);Check(WebGate.Live,"upwards");
                        DesktopTest.held=27;End(normal);DesktopTest.held=0;
                        Thread.Sleep(200);
                    }else if(args[0]=="exit"){
                        for(int i=0;i<11;i++){
                            o.PanFamily=i%8;o.PanMode=0;refresh();PointAt(x,y);Start();Check(WebGate.Send(0x208),"up cancel");
                            Thread.Sleep(50);
                            switch(i){
                                case 0:Check(WebGate.Send(0x207),"stop click");Check(WebGate.Send(0x208),"stop up");break;
                                case 1:WebGate.Send(0x20a);break;
                                case 2:WebGate.Send(0x201);break;
                                case 3:DesktopTest.Focus=IntPtr.Zero;break;
                                case 4:DesktopTest.held=17;break;
                                case 5:fx.InPreview=true;break;
                                case 6:PointAt(x,rect.t-8);break;
                                case 7:DesktopTest.held=16;break;
                                case 8:DesktopTest.held=18;break;
                                case 9:DesktopTest.held=27;break;
                                case 10:o.BrowserPan=false;refresh();break;
                            }
                            End(normal);DesktopTest.held=0;DesktopTest.Focus=root;fx.InPreview=false;PointAt(x,y);
                            Console.WriteLine("Restored "+i);
                        }
                        o.BrowserPan=true;o.PanMode=1;refresh();Start();Check(WebGate.Send(0x208),"hold release");End(normal);
                        o.PanMode=0;refresh();Start();Move(80,210);Check(WebGate.Send(0x208),"drag end");End(normal);PointAt(x,y);
                        o.PanMode=2;refresh();Start();Move(80,210);Check(WebGate.Send(0x208),"tap end");Check(WebGate.Live,"tap should stay");
                        WebGate.Send(0x20a);End(normal);
                    }else if(args[0]=="deny"){
                        for(int i=1;i<args.Length;i+=2){
                            PointAt(rect.l+int.Parse(args[i]),rect.t+int.Parse(args[i+1]));Thread.Sleep(490);
                            Check(!WebGate.Ready,"unexpected hit id "+i);
                            Check(!WebGate.Send(0x207),"intercepted invalid target "+i);
                        }
                    }else if(args[0]=="nested"){
                        PointAt(rect.l+130,rect.t+118);Start();WebGate.Send(0x208);
                        Move(112,400);DesktopTest.held=27;End(normal);DesktopTest.held=0;
                    }else if(args[0]=="horizontal"){
                        Start();WebGate.Send(0x208);PointAt(x+173,y);Thread.Sleep(440);
                        DesktopTest.held=27;End(normal);DesktopTest.held=0;
                    }
                }
                Console.WriteLine("PASS "+args[0]+" "+DesktopTest.Count);return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
