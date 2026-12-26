using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Threading;
using Microsoft.Win32;

namespace Glow
{
    // Explicit opt-in, temporary session test. It never writes the cursor scheme.
    internal static class LiveTest
    {
        [DllImport("user32.dll",SetLastError=true)] static extern bool DrawIconEx(IntPtr dc,int x,int y,IntPtr h,int w,int height,uint frame,IntPtr brush,uint flags);
        [DllImport("gdi32.dll",EntryPoint="GetObjectW")] static extern int GetObject(IntPtr h,int bytes,out BitmapInfo bmp);
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo{public int Type,Width,Height,Stride; public ushort Planes,Pixel;public IntPtr Bits;}
        static int Fingerprint(IntPtr handle,int n,uint frame)
        {
            using(var bmp=new Bitmap(n,n,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(bmp)) {
                    g.Clear(System.Drawing.Color.FromArgb(35,48,61));
                    IntPtr dc=g.GetHdc();
                    bool ok=DrawIconEx(dc,0,0,handle,n,n,frame,IntPtr.Zero,3);
                    g.ReleaseHdc(dc);
                    if(!ok)return 0;
                }
                int value=0;
                var d=bmp.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadOnly,bmp.PixelFormat);
                byte[] a=new byte[d.Stride*n];Marshal.Copy(d.Scan0,a,0,a.Length);bmp.UnlockBits(d);
                foreach(byte b in a)value=unchecked(value*37+b);
                return value;
            }
        }
        static string Inspect(Role role,uint frame=0)
        {
            IntPtr h=Native.LoadCursor(IntPtr.Zero,new IntPtr((int)Roles.Id[(int)role]));
            return InspectHandle(h,frame);
        }
        static string InspectHandle(IntPtr h,uint frame){
            Native.IconInfo info;
            if(h==IntPtr.Zero||!Native.GetIconInfo(h,out info))return "missing";
            try {
                BitmapInfo data;
                GetObject(info.Color==IntPtr.Zero?info.Mask:info.Color,Marshal.SizeOf(typeof(BitmapInfo)),out data);
                int n=data.Width;
                return n+"/"+info.HotX+","+info.HotY+"/"+Fingerprint(h,n,frame).ToString("X8");
            } finally {
                if(info.Color!=IntPtr.Zero)Native.DeleteObject(info.Color);
                if(info.Mask!=IntPtr.Zero)Native.DeleteObject(info.Mask);
            }
        }
        static string[] Snap(){return Roles.SystemRoles.Select(r=>Inspect(r)).ToArray();}
        static int Diffs(string[] a,string[] b){return a.Zip(b,(x,y)=>x!=y?1:0).Sum();}
        static string Profile()
        {
            using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){
                return String.Join("|",k.GetValueNames().OrderBy(s=>s).Select(n=>n+"="+k.GetValue(n)));
            }
        }
        static void SwitchTest()
        {
            var before=Snap();string profile=Profile();int applied=0;
            var o=new Options();string fault=null;
            var done=new AutoResetEvent(false);
            using(var c=new CursorService(e=>{fault=e;done.Set();},n=>{applied=n;done.Set();})){
                try{
                    var watch=Stopwatch.StartNew();
                    for(int idx=0;idx<Names.Shape.Length;idx++){
                        o.Shape=idx;o.Size=new[]{32,24,40,48}[idx%4];
                        o.Animations=idx!=3;
                        var request=new CursorRequest(o,o.Accent((Mode)(1+idx%3)),1.5f,true);
                        IntPtr expected=Codec.Create(idx,request.Size,request.Rgb,Role.Arrow,request.Animated,request.Cycle).Open();
                        try {
                            c.Change(request);
                            if(!done.WaitOne(4000)||fault!=null)throw new Exception("Switch failed "+fault);
                            string a=InspectHandle(expected,0),b=Inspect(Role.Arrow);
                            if(a!=b)throw new Exception("Installed cursor differs "+a+" <> "+b);
                            if(applied!=17)throw new Exception("role count "+applied);
                            bool animation=Inspect(Role.Busy,6)!=Inspect(Role.Busy);
                            if(animation!=request.Animated)throw new Exception("Animation switch mismatch");
                            Console.WriteLine(Names.Shape[idx]+" "+b+" "+request.Rgb+" animated="+animation+" t="+watch.ElapsedMilliseconds);
                        } finally{Native.DestroyCursor(expected);}
                    }
                    for(int i=0;i<55;i++){
                        o.Size=18+i;o.Shape=i%Names.Shape.Length;
                        c.Change(new CursorRequest(o,o.Chinese,1,true));
                    }
                }
                finally{if(!c.Pause())throw new Exception("Pause failed");}
                Thread.Sleep(200);
                if(Diffs(before,Snap())!=0||Profile()!=profile)throw new Exception("Leaked change after pause");
                Console.WriteLine("Queued changes cancelled, original cursors preserved");
            }
        }
        static void Once()
        {
            string profile=Profile();
            var before=Snap();
            Native.Pt pt;if(!Native.GetCursorPos(out pt))throw new Exception("Desktop unavailable");
            float zoom=Native.MonitorScale(pt);
            var o=new Options();
            var request=new CursorRequest(o,o.Chinese,zoom,true);
            int applied=0;string fault=null;
            var done=new AutoResetEvent(false);
            string[] during=null,after=null;
            using(var cs=new CursorService(msg=>{fault=msg;done.Set();},i=>{applied=i;done.Set();})){
                try {
                    cs.Change(request);
                    if(!done.WaitOne(6000))throw new Exception("Cursor service timeout");
                    if(fault!=null)throw new Exception(fault);
                    during=Snap();
                    Console.WriteLine("roles set="+applied+"  modified="+Diffs(before,during)+"  scale="+zoom);
                    bool animation=true;
                    for(int i=0;i<during.Length;i++){
                        var role=Roles.SystemRoles[i];
                        string frames="";
                        if(Roles.Frames(role,true)>1){
                            var frame=Inspect(role,6);
                            bool ok=!frame.EndsWith("00000000")&&frame!=during[i];animation&=ok;
                            frames=ok?" animated":" animation mismatch";
                        }
                        Console.WriteLine(role+" "+before[i]+" -> "+during[i]+frames);
                    }
                    if(!animation)throw new Exception("Lost animation");
                    if(Diffs(before,during)<13) throw new Exception("Not enough roles applied");
                } finally {
                    if(!cs.Pause())Native.Reload();
                    after=Snap();
                    Console.WriteLine("After pause differences="+Diffs(before,after)+" profile same="+(profile==Profile()));
                }
            }
            if(Diffs(before,after)!=0||profile!=Profile())throw new Exception("Restoration mismatch");
        }
        static Process Run(string exe,string args)
        {
            return Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
        }
        static void Life(string exe,bool abnormal)
        {
            exe=Path.GetFullPath(exe);
            if(!File.Exists(exe))throw new FileNotFoundException(exe);
            using(var p=Process.GetCurrentProcess()){
                if(!String.Equals(Path.GetDirectoryName(exe),Directory.GetCurrentDirectory()+@"\bin",StringComparison.OrdinalIgnoreCase))throw new Exception("Exercise only local build under bin");
                Mutex other;
                if(Mutex.TryOpenExisting(Names.Id+"Instance",out other)){other.Dispose();throw new Exception("User instance open");}
            }
            var before=Snap();string config=Profile();
            var t=Stopwatch.StartNew();
            using(var proc=Run(exe,"--tray")){
                try {
                    while(!proc.HasExited&&t.ElapsedMilliseconds<4000&&Inspect(Role.Arrow)==before[0])Thread.Sleep(15);
                    if(proc.HasExited||Inspect(Role.Arrow)==before[0])throw new Exception("App did not apply cursor");
                    Console.WriteLine("Started, first cursor "+Inspect(Role.Arrow)+" latency "+t.ElapsedMilliseconds+" ms");
                    Thread.Sleep(75);
                    if(abnormal){
                        // Only the test instance just started by this harness.
                        proc.Kill();
                    }else{
                        using(var quit=Run(exe,"--quit"))if(!quit.WaitForExit(2000)||quit.ExitCode!=0)throw new Exception("Quit signal failed");
                    }
                    if(!proc.WaitForExit(3000))throw new Exception("Exit timeout");
                    var elapsed=t.ElapsedMilliseconds;
                    while(t.ElapsedMilliseconds-elapsed<1800&&Inspect(Role.Arrow)!=before[0])Thread.Sleep(15);
                    var after=Snap();
                    Console.WriteLine("Abnormal="+abnormal+", user profile unchanged="+(Profile()==config)+", role differences="+Diffs(before,after)+", restore from exit "+(t.ElapsedMilliseconds-elapsed)+" ms");
                    if(Diffs(before,after)!=0||config!=Profile())throw new Exception("Cursor mismatch after process close");
                } finally {
                    if(!proc.HasExited) {
                        using(var quit=Run(exe,"--quit"))quit.WaitForExit(2000);
                        if(!proc.WaitForExit(2000)){proc.Kill();proc.WaitForExit(2000);}
                    }
                    if(Diffs(before,Snap())!=0)Native.Reload();
                }
            }
        }
        [STAThread] public static int Main(string[] args)
        {
            if(args.Length!=0&&args[0]=="--watch")return RestoreGuard.Watch(args);

            if(args.Length==0) {foreach(Role r in Roles.SystemRoles)Console.WriteLine(r+" "+Inspect(r));return 0;}
            if(args[0]!="--temporary")return 2;
            Mutex existing;
            if(Mutex.TryOpenExisting(Names.Id+"Instance",out existing)){
                existing.Dispose();Console.WriteLine("Close the running app before the live test.");return 2;
            }
            try {
                if(args.Length>1&&args[1]=="--switch")SwitchTest();
                else if(args.Length==1)Once();
                else Life(args[1],args.Length==3&&args[2]=="--crash");
                Console.WriteLine("PASS");return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
