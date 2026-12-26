using System;
using System.Threading;
using System.Runtime.InteropServices;

namespace Glow
{
    // The optional middle-button filter has its own message pump. No
    // accessibility calls, graphics, disk, IPC to the browser, or blocking
    // waits on its input callback. Disabled by default, never installed by
    // offline preview. Only an accepted middle-button pair is consumed.
    internal sealed partial class WebGate:IDisposable
    {
        delegate IntPtr Mouse(int code,IntPtr message,IntPtr data);
        [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookExW(int kind,Mouse callback,IntPtr module,uint id);
        [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
        readonly Thread pump;
        readonly Mouse callback;
        readonly Action wake;
        readonly Action<string> report;
        readonly Func<FxConfig> read;
        readonly InputProbe apps=new InputProbe();
        readonly IntPtr arrow=Native.LoadCursor(IntPtr.Zero,new IntPtr(32512));
        readonly IntPtr text=Native.LoadCursor(IntPtr.Zero,new IntPtr(32513));
        static readonly int infoSize=Marshal.SizeOf(typeof(Native.CursorInfo));
        IntPtr hook;
        volatile IntPtr frame;
        volatile bool stopping;
        bool consuming;
        int busy,epoch;
        long sampled=-10000,retry,consumedAt;
        Native.Pt last;
        PanSite ready;
        WebMotion active;
        internal WebMotion Active {get{return Volatile.Read(ref active);}}
        internal bool InBrowser {get{return frame!=IntPtr.Zero&&frame==Native.GetForegroundWindow();}}
        internal static bool Enabled(FxConfig c){return c!=null&&c.Enabled&&c.O.BrowserPan&&(c.O.PanChrome||c.O.PanEdge);}
        internal WebGate(Func<FxConfig> config,Action signal,Action<string> warn)
        {
            read=config;wake=signal;report=warn;callback=Filter;
            pump=new Thread(Run){IsBackground=true,Name="微光 · 网页中键"};
            pump.SetApartmentState(ApartmentState.MTA);pump.Start();
        }
        static bool Down(int code){return Native.GetAsyncKeyState(code)<0;}
        static bool Modifier(){return Down(0x11)||Down(0x12)||Down(0x10)||Down(0x5b)||Down(0x5c);}
        internal static bool Abort(){return Down(0x1b)||Modifier()||Down(0x09)||Down(1)||Down(2);}
        internal void Cancel()
        {
            if(Interlocked.Exchange(ref active,null)!=null){
                Interlocked.Increment(ref epoch);Volatile.Write(ref ready,null);wake();
            }
        }
        bool Pointer(IntPtr h,Options o){return h==arrow||o.PanText&&h==text;}
        void Invalidate()
        {
            Interlocked.Increment(ref epoch);
            Volatile.Write(ref ready,null);sampled=-10000;
        }
        internal static bool CanBegin(PanSite site,IntPtr foreground,Native.Pt position,long now,FxConfig c,bool ordinary,bool modified)
        {
            return Enabled(c)&&ordinary&&!modified&&site!=null&&site.Near(foreground,position,now)
                &&(site.Vertical||site.Horizontal&&c.O.PanHorizontal);
        }
        bool HandleMiddle(bool down,Native.Pt pos,long now)
        {
            if(!down){
                if(!consuming)return false;
                consuming=false;
                var old=Active;
                if(old!=null&&old.EndOnRelease(pos,now))Cancel();
                return true;
            }
            var current=Active;
            if(current!=null){
                Cancel();
                if(current.Site.Frame!=Native.GetForegroundWindow())return false;
                consumedAt=now;return consuming=true;
            }
            consuming=false;
            var c=read();var site=Volatile.Read(ref ready);
            if(!Enabled(c)||site==null)return false;
            var ci=new Native.CursorInfo{Size=infoSize};
            if(!Native.GetCursorInfo(ref ci)||ci.Flags!=1||frame!=site.Frame)return false;
            if(!CanBegin(site,Native.GetForegroundWindow(),pos,now,c,Pointer(ci.Cursor,c.O),Abort()))return false;
            if(!site.StillHere(pos))return false;
            var motion=new WebMotion(site.At(pos),now,c);
            Invalidate();
            Volatile.Write(ref active,motion);
            consumedAt=now;consuming=true;wake();return true;
        }
        IntPtr Filter(int code,IntPtr message,IntPtr data)
        {
            if(code==0&&!stopping){
                try{
                    int m=(int)message;
                    if(m==0x207||m==0x208){
                        // Leave synthetic middle clicks to their originating app.
                        if((Marshal.ReadInt32(data,12)&1)==0&&HandleMiddle(m==0x207,
                            new Native.Pt(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4)),Scene.Now))return new IntPtr(1);
                    }else if(m==0x201||m==0x204||m==0x20b||m==0x20a||m==0x20e){
                        Cancel();Invalidate();
                    }
                }catch{Cancel();}
            }
            return CallNextHookEx(IntPtr.Zero,code,message,data);
        }
        void Probe(PanSite point,int generation)
        {
            try{
                if(!stopping&&generation==Volatile.Read(ref epoch)&&point.Confirm()&&
                   !stopping&&generation==Volatile.Read(ref epoch)&&point.Frame==Native.GetForegroundWindow()&&
                   Enabled(read()))Volatile.Write(ref ready,point);
                else if(generation==Volatile.Read(ref epoch))Volatile.Write(ref ready,null);
            }catch{if(generation==Volatile.Read(ref epoch))Volatile.Write(ref ready,null);}
            finally{Volatile.Write(ref busy,0);}
        }
        void Remove()
        {
            if(hook!=IntPtr.Zero&&UnhookWindowsHookEx(hook))hook=IntPtr.Zero;
        }
        int Poll()
        {
#if WEB_DESKTOP_TEST
            TestTick();
#endif
            var cfg=read();
            var root=Native.GetForegroundWindow();
            long now=Scene.Now;
            bool allowed=Enabled(cfg)&&PanSite.Browser(root,cfg.O,apps);
            if(frame!=root||!allowed){
                if(frame!=IntPtr.Zero){Cancel();Invalidate();frame=IntPtr.Zero;}
                if(!allowed){
                    if(consuming&&now-consumedAt<2500)return -40;
                    consuming=false;Remove();return -90;
                }
                frame=root;
            }
            if(hook==IntPtr.Zero){
                if(now<retry)return -125;
                hook=SetWindowsHookExW(14,callback,GetModuleHandle(null),0);
                if(hook==IntPtr.Zero){
                    retry=now+10000;report?.Invoke("无法启用浏览器中键，保留原操作");return -125;
                }
            }
            if(Active!=null){
                if(Abort())Cancel();
                return -32;
            }
            var ci=new Native.CursorInfo{Size=infoSize};
            if(!Native.GetCursorInfo(ref ci)||ci.Flags!=1||!Pointer(ci.Cursor,cfg.O)||Abort()){
                Invalidate();return -50;
            }
            var p=ci.Screen;
            if(Math.Abs(p.X-last.X)>2||Math.Abs(p.Y-last.Y)>2){
                last=p;Invalidate();return -22;
            }
            if(now-sampled<365||Volatile.Read(ref busy)!=0)return -25;
            var site=PanSite.Target(frame,p);
            if(site==null){Invalidate();return -72;}
            sampled=now;
            int version=Volatile.Read(ref epoch);
            Volatile.Write(ref busy,1);
            ThreadPool.QueueUserWorkItem(_=>Probe(site,version));
            return -26;
        }
        void Run()
        {
            try{new FrameClock().Run(()=>stopping,Poll);}
            catch(Exception){if(!stopping)report?.Invoke("浏览器中键未启用，原中键操作不受影响");}
            finally{Cancel();Remove();frame=IntPtr.Zero;GC.KeepAlive(callback);}
        }
        public void Dispose(){stopping=true;Cancel();pump.Join(500);}
    }
}
