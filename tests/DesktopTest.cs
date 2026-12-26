#if !DESKTOP_TEST
#error DesktopTest must be compiled by the isolated desktop test profile.
#endif
using System;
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
        static volatile int alpha=-1,position=-28101,held,installed,restored,received;
        static volatile string error;
        static volatile bool reject;
        static readonly List<int> path=new List<int>();
        static IntPtr arrow=Native.LoadCursor(IntPtr.Zero,new IntPtr((int)Roles.Id[0]));
        internal static bool Probe(ref Native.CursorInfo ci)
        {
            ci.Flags=1;ci.Screen=new Native.Pt(position,-28202);ci.Cursor=arrow;return true;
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
        static void Check(bool ok,string msg){if(!ok)throw new Exception(msg+" alpha="+alpha+" msg="+error);checks++;}
        static void Until(Func<bool> condition,string label,int timeout=1700)
        {
            var sw=Stopwatch.StartNew();
            while(!condition()&&error==null&&sw.ElapsedMilliseconds<timeout)Thread.Sleep(4);
            Check(error==null&&condition(),label);
        }
        static void Run()
        {
            var o=new Options{Size=48,Trail=false,Click=false,Halo=false,Locator=false,Press=true,
                PressTime=100,PressDepth=26,ReturnTime=260,Spring=true,Overshoot=9,PressMiddle=false,IdleSaver=true,IdleSeconds=1};
            using(var service=new CursorService(e=>error=e,n=>installed=n))
            using(var fx=new FxEngine(e=>error=e,service)){
                Action refresh=()=>fx.Set(new FxConfig(o,o.Chinese,1,true));
                service.Change(new CursorRequest(o,o.Chinese,1,true));
                Until(()=>installed==17,"full cursor pack install",8200);int normal=alpha;
                Check(normal>0&&received==17,"Windows assets, all roles");
                refresh();Thread.Sleep(120);
                held=1;Until(()=>alpha>0&&alpha<normal*.7,"effect with waves disabled");
                Thread.Sleep(135);int stable=received;Thread.Sleep(95);
                Check(stable==received,"holding does not republish native cursor");
                held=0;Until(()=>alpha>normal*1.03,"release overshoot");Until(()=>alpha==normal,"release back to base");
                int changes=received-17;
                Check(changes>=5&&changes<=33,"bounded feedback updates "+changes);
                held=4;Thread.Sleep(158);held=0;Thread.Sleep(80);
                Check(alpha==normal&&received==17+changes,"disabled middle button");
                held=2;Until(()=>alpha<normal*.8,"right press");
                fx.InPreview=true;Until(()=>alpha==normal,"hovering the trial area restores native cursor");
                held=0;Thread.Sleep(70);fx.InPreview=false;Thread.Sleep(110);
                held=1;Until(()=>alpha<normal*.8,"press again");
                o.Press=o.Spring=false;o.HideResting=true;o.HideAfter=1000;refresh();
                Until(()=>alpha==normal,"disable press while held");held=0;
                Until(()=>alpha==0,"automatic reading hide",2400);
                position++;Until(()=>alpha==normal,"show on motion",450);
                Until(()=>alpha==0,"hide second time",2400);
                held=1;Until(()=>alpha==normal,"show on click",450);held=0;
                o.HideResting=false;o.Press=true;refresh();Thread.Sleep(100);
                held=1;Until(()=>alpha<normal*.8,"press before pause");
                int resets=restored;fx.Set(null);service.Pause();held=0;Thread.Sleep(150);
                Check(alpha==-1&&restored==resets+1,"pause restoration");
                int paused=received;Thread.Sleep(150);Check(received==paused,"no stale updates after pause");
                installed=0;service.Change(new CursorRequest(o,o.Chinese,1,true));
                Until(()=>installed==17,"re-enable",7800);
                Check(alpha==normal,"same shape on re-enable");refresh();Thread.Sleep(135);
                reject=true;held=1;
                for(int i=0;i<450&&error==null;i++)Thread.Sleep(4);
                held=0;Check(error!=null&&error.Contains("按键反馈")&&alpha==-1,"native apply failure restores pack");
                Console.WriteLine("Press frame updates "+changes+", cursor handles consumed "+received+", simulated restores "+restored);
            }
        }
        [STAThread]public static int Main(string[] args)
        {
            if(args.Length>0&&args[0]=="--watch")return RestoreGuard.Watch(args);
            try{Run();Console.WriteLine("PASS "+checks);return 0;}
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
