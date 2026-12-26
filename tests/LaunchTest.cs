using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.ComponentModel;
using System.Threading;
using System.Runtime.InteropServices;

namespace Glow
{
    // Bring up the actual release binary on a private, never-activated desktop.
    // Prevents a GUI test from moving the user's real keyboard or mouse focus.
    internal static class LaunchTest
    {
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct Startup {
            public int cb;public string reserved,desktop,title;
            public int x,y,w,h,charsX,charsY,fill,flags;
            public short showWindow,bytesReserved;public IntPtr reserved2,input,output,error;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Info {public IntPtr process,thread; public int id,tid;}
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr devmode,int flags,uint access,IntPtr security);
        [DllImport("user32.dll",SetLastError=true)]static extern bool CloseDesktop(IntPtr desk);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string name,StringBuilder cmd,IntPtr procAttr,IntPtr threadAttr,bool inherit,uint flags,IntPtr env,string cwd,ref Startup startup,out Info info);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll")]static extern bool GetExitCodeProcess(IntPtr process,out int code);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder text,int length);
        delegate bool Callback(IntPtr window,IntPtr context);
        [DllImport("user32.dll",SetLastError=true)]static extern bool EnumDesktopWindows(IntPtr desk,Callback cb,IntPtr state);
#if WEB_DESKTOP_TEST
        // Run the fixed local fixture on a new desktop, with separate temporary
        // browser profiles. Neither the active desktop nor its cursor is used.
        internal static int BrowserFixture(string node)
        {
            node=Path.GetFullPath(node);
            string script=Path.GetFullPath("tests/browser.test.cjs");
            if(!File.Exists(script)||!File.Exists(node)||!Path.GetFileName(node).Equals("node.exe",StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Supply the local path to node.exe and run from the repository root.");
            string name="WeiguangBrowserTest"+Guid.NewGuid().ToString("N");
            var d=CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0xf01ff,IntPtr.Zero);
            if(d==IntPtr.Zero)throw new Win32Exception();
            try{
                var si=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop=name};
                Info pi;
                var args=new StringBuilder("\""+node+"\" \""+script+"\" --test");
                if(!CreateProcess(node,args,IntPtr.Zero,IntPtr.Zero,false,0x08000000,IntPtr.Zero,Path.GetDirectoryName(script),ref si,out pi))
                    throw new Win32Exception();
                CloseHandle(pi.thread);
                try{
                    using(var p=Process.GetProcessById(pi.id)){
                        if(!p.WaitForExit(150000))throw new TimeoutException("Browser fixture timed out");
                        int code;if(!GetExitCodeProcess(pi.process,out code))throw new Win32Exception();
                        string log=Path.GetFullPath("bin/browser-test.log");
                        if(File.Exists(log))Console.WriteLine(File.ReadAllText(log));
                        return code;
                    }
                }finally{CloseHandle(pi.process);}
            }finally{CloseDesktop(d);}
        }
#endif
        static int Test(string exe,bool paused)
        {
            if(!File.Exists(exe))throw new FileNotFoundException(exe);
            string name="WeiguangUI"+Guid.NewGuid().ToString("N");
            var d=CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0xf01ff,IntPtr.Zero);
            if(d==IntPtr.Zero)throw new Win32Exception();
            try{
                Startup si=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop=name};
                Info pi;
                if(!CreateProcess(exe,new StringBuilder("\""+exe+"\" "+(paused?"--paused":"--preview")),IntPtr.Zero,IntPtr.Zero,false,0,IntPtr.Zero,Path.GetDirectoryName(exe),ref si,out pi))throw new Win32Exception();
                CloseHandle(pi.thread);
                using(var p=Process.GetProcessById(pi.id)){
                    var t=Stopwatch.StartNew();
                    try {
                        IntPtr form=IntPtr.Zero;
                        while(t.ElapsedMilliseconds<6500&&form==IntPtr.Zero&&!p.HasExited){
                            EnumDesktopWindows(d,(h,unused)=>{
                                uint pid;Native.GetWindowThreadProcessId(h,out pid);
                                if(pid==p.Id&&IsWindowVisible(h)){
                                    var s=new StringBuilder(512);
                                    GetWindowText(h,s,s.Capacity);
                                    if(s.ToString().Contains("Windows 鼠标指针"))form=h;
                                }
                                return true;
                            },IntPtr.Zero);
                            Thread.Sleep(40);
                        }
                        if(p.HasExited||form==IntPtr.Zero)throw new Exception("Preview not visible");
                        Native.Rect rect;Native.GetWindowRect(form,out rect);
                        Console.WriteLine("Window preview loaded "+(rect.R-rect.L)+"x"+(rect.B-rect.T)+" px in "+t.ElapsedMilliseconds+"ms");
                        Thread.Sleep(420);
                        var before=p.TotalProcessorTime;var elapsed=Stopwatch.StartNew();
                        Thread.Sleep(3400);p.Refresh();
                        Console.WriteLine("Idle CPU time "+(int)(p.TotalProcessorTime-before).TotalMilliseconds+" ms over "+elapsed.ElapsedMilliseconds+"ms, private "+p.PrivateMemorySize64/1048576+" MB");
                        Native.PostMessage(form,0x10,IntPtr.Zero,IntPtr.Zero);
                        if(paused){
                            Thread.Sleep(1000);p.Refresh();
                            if(p.HasExited||IsWindowVisible(form))throw new Exception("Unexpected close, expected tray");
                            before=p.TotalProcessorTime;elapsed.Restart();
                            Thread.Sleep(4800);p.Refresh();
                            Console.WriteLine("Tray idle time "+(int)(p.TotalProcessorTime-before).TotalMilliseconds+" ms over "+elapsed.ElapsedMilliseconds+"ms, private "+p.PrivateMemorySize64/1048576+" MB; working "+p.WorkingSet64/1048576+" MB");
                            using(var quit=EventWaitHandle.OpenExisting(Names.Id+"Quit"))quit.Set();
                        }
                        if(!p.WaitForExit(3200))throw new Exception("Window close timeout");
                        int code;if(!GetExitCodeProcess(pi.process,out code))throw new Win32Exception();
                        Console.WriteLine("Window exited "+code);return code;
                    }finally {if(!p.HasExited){p.Kill();p.WaitForExit(4000);}CloseHandle(pi.process);}
                }
            }finally {CloseDesktop(d);}
        }
        [STAThread] public static int Main(string[] args)
        {
            try {return Test(Path.GetFullPath(args[0]),args.Length>1);}
            catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
