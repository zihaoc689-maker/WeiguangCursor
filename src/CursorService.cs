using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Glow
{
    // Each guard observes a single instance and owns no settings. If Windows kills
    // the main process mid-change, it reloads the user's currently saved scheme.
    internal sealed class RestoreGuard : IDisposable
    {
        EventWaitHandle ready,armed,done;
        Process child;
        readonly string prefix;
        public RestoreGuard()
        {
            string ticket=Guid.NewGuid().ToString("N");
            prefix=Names.Id+ticket;
            try {
                ready=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+".Ready");
                armed=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+".Armed");
                done=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+".Done");
                int pid; using(var p=Process.GetCurrentProcess())pid=p.Id;
                child=Process.Start(new ProcessStartInfo(Names.Executable,"--watch "+pid+" "+ticket) {
                    UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
                });
                if(child==null||!ready.WaitOne(5500)||child.HasExited)
                    throw new InvalidOperationException("指针恢复保护未启动，请重新运行微光。");
            } catch {Dispose();throw;}
        }
        internal static int Watch(string[] args)
        {
            Guid ticket; int pid;
            if(args.Length!=3||!int.TryParse(args[1],out pid)||pid<=0||!Guid.TryParseExact(args[2],"N",out ticket))return 2;
            try {
                string p=Names.Id+ticket.ToString("N");
                using(var owner=Process.GetProcessById(pid))
                using(var ready=EventWaitHandle.OpenExisting(p+".Ready"))
                using(var armed=EventWaitHandle.OpenExisting(p+".Armed"))
                using(var done=EventWaitHandle.OpenExisting(p+".Done"))
                using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset)){
                    if(!String.Equals(owner.MainModule.FileName,Names.Executable,StringComparison.OrdinalIgnoreCase))return 3;
                    signal.SafeWaitHandle=new Microsoft.Win32.SafeHandles.SafeWaitHandle(owner.Handle,false);
                    using(var backup=new CursorBackup()){
                        ready.Set();
                        int source=WaitHandle.WaitAny(new WaitHandle[]{done,signal});
                        if(source==1&&armed.WaitOne(0)){
                            if(!backup.Restore()){Thread.Sleep(120);if(!backup.Restore())return 4;}
                        }
                    }
                }
                return 0;
            }catch {return 1;}
        }
        public bool Alive {get {return child!=null&&!child.HasExited;}}
        public void Arm(){armed.Set();}
        public void Disarm(){armed.Reset();}
        public void Dispose()
        {
            if(armed!=null&&!armed.WaitOne(0))done?.Set();
            child?.Dispose();child=null;
            ready?.Dispose();ready=null;
            armed?.Dispose();armed=null;
            done?.Dispose();done=null;
        }
    }

    internal sealed class CursorRequest
    {
        public int Shape,Size,Cycle;
        public bool Animated;
        public string Rgb;
        public string Key {get;private set;}
        readonly CursorSpec[] specs;
        internal readonly string[] Colors;
        readonly string design;
        internal CursorSpec Spec(Role role)
        {
            return specs!=null?specs[(int)role]:new CursorSpec{Family=Shape,Size=Size,Period=Cycle,Animated=Animated};
        }
        CursorRequest(CursorRequest source,string color)
        {
            specs=source.specs;Shape=source.Shape;Size=source.Size;Cycle=source.Cycle;
            Animated=source.Animated;Rgb=color;design=source.design;Key=color+design;
        }
        internal CursorRequest Recolor(string color){return new CursorRequest(this,color);}
        public CursorRequest(Options s,string accent,float dpi,bool motion)
        {
            Shape=s.Shape;Size=s.PixelSize(dpi);Cycle=s.Cycle;
            Rgb=accent;Animated=s.Animations&&motion;
            if(s.Mixed&&s.Mix!=null){
                specs=new CursorSpec[Roles.SystemRoles.Length];
                var b=new System.Text.StringBuilder("mixed");
                foreach(Role role in Roles.SystemRoles){
                    var spec=s.Resolve(role,dpi,motion);specs[(int)role]=spec;spec.Append(b);
                }
                design=b.ToString();
            }else design="/"+Shape+"/"+Size+"/"+Cycle+"/"+Animated;
            Key=accent+design;
            if(s.WarmColors&&s.FixedMode==0)Colors=new[]{s.Chinese,s.English,s.Caps};
        }
    }

    internal sealed class CursorPack
    {
        public string Key;
        public int Bytes;
        public readonly List<Asset> Items=new List<Asset>();
        public static CursorPack Build(CursorRequest next,Func<bool> cancel)
        {
            var pack=new CursorPack {Key=next.Key};
            foreach(var role in Roles.SystemRoles){
                if(cancel())return null;
                var a=next.Spec(role).Create(role,next.Rgb);
                pack.Items.Add(a);pack.Bytes+=a.Still.Length+(a.Animation?.Length??0);
            }
            return pack;
        }

        public IntPtr[] Prepare()
        {
            var handles=new IntPtr[Items.Count];
            try {
                for(int i=0;i<Items.Count;i++) handles[i]=Items[i].Open();
                return handles;
            } catch {Free(handles);throw;}
        }
        public static void Free(IntPtr[] handles)
        {
            if(handles==null)return;
            foreach(var h in handles) if(h!=IntPtr.Zero) Native.DestroyCursor(h);
        }
    }

    // Generation and disk work are off the UI thread. Applying a pack is serialized
    // with restoration; an obsolete generation must never re-apply after Pause.
    internal sealed class CursorService : IDisposable
    {
        readonly object gate=new object();
        readonly AutoResetEvent wake=new AutoResetEvent(false);
        readonly Thread thread;
        readonly List<CursorPack> cache=new List<CursorPack>();
        RestoreGuard guard;
        CursorBackup original;
        CursorRequest target;
        int generation;
        bool stopped,dirty;
        readonly Action<string> failure;
        readonly Action<int> success;
        readonly CursorFeedback feedback=new CursorFeedback(InstallFeedback);
        static void InstallFeedback(Asset item)
        {
            var handle=item.Open();
            if(Native.SetSystemCursor(handle,Roles.Id[(int)item.Role]))return;
            int error=Marshal.GetLastWin32Error();Native.DestroyCursor(handle);
            throw new Win32Exception(error,"无法更新按键反馈，Windows 错误 "+error+"。");
        }
        internal bool Feedback(IntPtr role,int percent)
        {
            string error=null;
            lock(gate){
                if(stopped||!dirty||target==null)return false;
                try{return feedback.Update(role,percent);}
                catch(Exception e){
                    generation++;target=null;Restore();error=e.Message;
                }
            }
            failure?.Invoke(error);
            return false;
        }

        public CursorService(Action<string> fail,Action<int> ok)
        {
            failure=fail;success=ok;
            thread=new Thread(Loop){IsBackground=true,Name="微光 · 指针资源"};
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
        }
        public void Change(CursorRequest r,bool force=false)
        {
            lock(gate){
                if(stopped)return;
                if(!force&&target!=null&&r.Key==target.Key)return;
                generation++;target=r;wake.Set();
            }
        }
        public bool Pause()
        {
            lock(gate){
                if(stopped)return true;
                target=null;generation++;wake.Set();
                return Restore();
            }
        }
        bool Restore()
        {
            if(!dirty)return true;
            if(!(original?.Restore()??Native.Reload()))return false;
            feedback.Forget();guard?.Disarm();dirty=false;
            original?.Dispose();original=null;
            guard?.Dispose();guard=null;
            return true;
        }
        CursorPack GetPack(CursorRequest r,int v)
        {
            int hit=cache.FindIndex(p=>p.Key==r.Key);
            CursorPack pack;
            if(hit>=0){pack=cache[hit];cache.RemoveAt(hit);}
            else pack=CursorPack.Build(r,()=>Volatile.Read(ref generation)!=v);
            if(pack==null)return null;
            cache.Insert(0,pack);
            int bytes=0;
            for(int i=0;i<cache.Count;i++){
                bytes+=cache[i].Bytes;
                if(i>0&&(bytes>32*1024*1024||i>=5)){cache.RemoveRange(i,cache.Count-i);break;}
            }
            return pack;
        }
        void Warm(CursorRequest r,CursorPack current,int version)
        {
            if(r.Colors==null||current.Bytes>9*1024*1024)return;
            // This is speculative work only. A changed request cancels even
            // while waiting, and failure cannot disable the current pack.
            for(int i=0;i<4;i++){
                if(Volatile.Read(ref generation)!=version)return;
                Thread.Sleep(30);
            }
            foreach(string color in r.Colors){
                if(color==r.Rgb)continue;
                if(Volatile.Read(ref generation)!=version)return;
                var candidate=r.Recolor(color);
                try{
                    if(cache.Exists(x=>x.Key==candidate.Key))continue;
                    var spare=CursorPack.Build(candidate,()=>Volatile.Read(ref generation)!=version);
                    if(spare==null)return;
                    int total=spare.Bytes;
                    foreach(var item in cache)total+=item.Bytes;
                    while(cache.Count>1&&(cache.Count>=5||total>32*1024*1024)){
                        total-=cache[cache.Count-1].Bytes;cache.RemoveAt(cache.Count-1);
                    }
                    if(total<=32*1024*1024)cache.Insert(1,spare);
                }catch(Exception){return;}
            }
        }
        void Loop()
        {
            while(wake.WaitOne()){
                CursorRequest r;int v;
                lock(gate){if(stopped)return;r=target;v=generation;}
                if(r==null)continue;
                IntPtr[] handles=null;
                try {
                    var pack=GetPack(r,v);
                    if(pack==null||v!=Volatile.Read(ref generation))continue;
                    handles=pack.Prepare();
                    bool need;
                    lock(gate){
                        if(stopped||v!=generation)continue;
                        need=guard==null||!guard.Alive;
                        if(need&&dirty&&!Restore())throw new InvalidOperationException("无法重新启动恢复保护。");
                    }
                    if(need){
                        var g=new RestoreGuard();
                        lock(gate){
                            if(stopped||v!=generation){g.Dispose();continue;}
                            guard?.Dispose();guard=g;
                        }
                    }
                    int applied=0;
                    lock(gate){
                        if(stopped||v!=generation)continue;
                        if(original==null)original=new CursorBackup();
                        guard.Arm();dirty=true;
                        feedback.Reset();feedback.Forget();
                        for(int i=0;i<handles.Length;i++){
                            var asset=pack.Items[i];
                            uint id=Roles.Id[(int)asset.Role];
                            if(!Native.SetSystemCursor(handles[i],id)){
                                int code=Marshal.GetLastWin32Error();
                                // Some Windows builds do not expose the extended roles.
                                if(asset.Role==Role.Pen||asset.Role==Role.Pin||asset.Role==Role.Person||asset.Role==Role.Help)continue;
                                throw new Win32Exception(code,"无法替换「"+Roles.Name[(int)asset.Role]+"」指针，Windows 错误 "+code+"。");
                            }
                            // Successful SetSystemCursor takes ownership of this handle.
                            handles[i]=IntPtr.Zero;applied++;
                            feedback.Bind(Native.LoadCursor(IntPtr.Zero,new IntPtr(id)),asset);
                        }
                    }
                    success?.Invoke(applied);
                    Warm(r,pack,v);
                }
                catch(Exception ex){
                    bool report=false;
                    lock(gate){
                        if(!stopped&&v==generation){Restore();target=null;report=true;}
                    }
                    if(report)failure?.Invoke(ex.Message);
                }
                finally {CursorPack.Free(handles);}
            }
        }
        public void Dispose()
        {
            lock(gate){
                if(stopped)return;
                stopped=true;generation++;target=null;
                if(!Restore())Restore();
                wake.Set();
            }
            if(thread.Join(6500)){
                original?.Dispose();guard?.Dispose();wake.Dispose();cache.Clear();
            }
        }
    }
}
