using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Glow
{
    // WM_HOTKEY is delivered only for the enabled combinations. No global
    // keyboard hook is installed, including while recording a new binding.
    internal sealed class HotkeyBank:IDisposable
    {
        [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint vk);
        [DllImport("user32.dll",SetLastError=true)]static extern bool UnregisterHotKey(IntPtr h,int id);
        const int BaseId=0x3150;
        readonly Action<int> invoke;
        readonly int[] active=new int[Shortcut.Labels.Length];
        readonly string[] errors=new string[Shortcut.Labels.Length];
        HwndSource window;
        internal HotkeyBank(Action<int> handler){invoke=handler;}
        internal IntPtr Handle {get{return window?.Handle??IntPtr.Zero;}}
        internal string Error(int i){return errors[i];}
        internal bool IsActive(int i){return active[i]!=0;}
        internal bool HasError {get{return Array.Exists(errors,x=>x!=null);}}
        static int Binding(Shortcut s){return (s.Key<<16)|s.Mods;}
        internal static int Duplicate(Options o,int index)
        {
            var key=o.Keys[index];
            if(!key.Enabled)return -1;
            for(int j=0;j<index;j++)
                if(o.Keys[j].Enabled&&Binding(o.Keys[j])==Binding(key))return j;
            return -1;
        }
        IntPtr Message(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled)
        {
            if(msg==0x0312){
                int index=unchecked((int)w.ToInt64())-BaseId;
                if(index>=0&&index<active.Length&&active[index]!=0&&
                    (unchecked((int)l.ToInt64())&0x00ff000f)==active[index]){
                    handled=true;invoke(index);
                }
            }
            return IntPtr.Zero;
        }
        void Release(int i)
        {
            if(active[i]!=0&&window!=null)UnregisterHotKey(window.Handle,BaseId+i);
            active[i]=0;
        }
        internal void Apply(Options options,bool suspended=false)
        {
            bool on=options.Shortcuts&&!suspended;
            for(int i=0;i<active.Length;i++){
                var b=options.Keys[i];
                errors[i]=null;
                if(!on||!b.Enabled||Binding(b)!=active[i]||Duplicate(options,i)>=0)Release(i);
            }
            if(!on)return;
            for(int i=0;i<active.Length;i++){
                var b=options.Keys[i];
                if(!b.Enabled||active[i]!=0)continue;
                int previous=Duplicate(options,i);
                if(previous>=0){errors[i]="与「"+Shortcut.Labels[previous]+"」重复";continue;}
                if(!Shortcut.Valid(b.Mods,b.Key)){errors[i]="请重新录入组合键";continue;}
                try{
                    if(window==null){
                        window=new HwndSource(new HwndSourceParameters("微光 · 快捷键"){
                            ParentWindow=new IntPtr(-3),WindowStyle=0,Width=0,Height=0});
                        window.AddHook(Message);
                    }
                    if(RegisterHotKey(window.Handle,BaseId+i,(uint)b.Mods|0x4000u,(uint)b.Key))active[i]=Binding(b);
                    else errors[i]="组合键已被占用或系统保留";
                }catch{errors[i]="暂时无法注册";}
            }
        }
        public void Dispose()
        {
            for(int i=0;i<active.Length;i++)Release(i);
            if(window!=null){window.RemoveHook(Message);window.Dispose();window=null;}
        }
    }
}
