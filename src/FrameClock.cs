using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Glow
{
    // The effects window owns a single STA thread. Wait for input *or* the
    // next frame on that same thread. A stream of WM_INPUT never resets the
    // render deadline, and missed frames never build up in a work queue.
    internal sealed class FrameClock
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Message
        {
            internal IntPtr Window;
            internal uint Id;
            internal IntPtr WParam,LParam;
            internal uint Time;
            internal Native.Pt Position;
            internal uint Reserved;
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        struct MonitorEx
        {
            internal int Size;
            internal Native.Rect Screen,Work;
            internal uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]internal string Name;
        }
        [StructLayout(LayoutKind.Explicit,Size=220)]
        struct DeviceMode
        {
            [FieldOffset(68)]internal ushort Size;
            [FieldOffset(184)]internal uint Frequency;
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWaitableTimerEx(IntPtr attrs,string name,uint flags,uint access);
        [DllImport("kernel32.dll")]static extern bool SetWaitableTimer(IntPtr timer,ref long due,int period,IntPtr cb,IntPtr arg,bool wake);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        [DllImport("user32.dll",SetLastError=true)]static extern uint MsgWaitForMultipleObjectsEx(uint count,ref IntPtr timer,uint ms,uint mask,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool PeekMessage(out Message msg,IntPtr hwnd,uint first,uint last,uint flags);
        [DllImport("user32.dll")]static extern bool TranslateMessage(ref Message msg);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr DispatchMessage(ref Message msg);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr h,ref MonitorEx info);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplaySettings(string device,int mode,ref DeviceMode info);
        IntPtr monitor;
        long checkedAt=-10000;
        int hz=60,cap=165;
        bool wake;
        internal void Request(){wake=true;}
        internal int Rate(Native.Pt p,long now,int limit=165)
        {
            IntPtr current=Native.MonitorFromPoint(p,2);
            if(limit==cap&&current==monitor && now-checkedAt<5000)return hz;
            checkedAt=now;monitor=current;
            var info=new MonitorEx{Size=Marshal.SizeOf(typeof(MonitorEx))};
            var mode=new DeviceMode{Size=220};
            int rate=60;
            if(GetMonitorInfo(current,ref info)&&EnumDisplaySettings(info.Name,-1,ref mode)&&mode.Frequency>=30&&mode.Frequency<=1000)
                rate=(int)mode.Frequency;
            // Use a whole refresh divisor on very fast displays.
            cap=Math.Max(30,limit);hz=rate/((rate+cap-1)/cap);
            return hz;
        }

        // Positive tick results are animated frame rates. Negative results
        // are idle polling delays in ms, without a high-resolution wakeup.
        internal void Run(Func<bool> stopping,Func<int> tick)
        {
            IntPtr h=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x00100002);
            try{
                long frequency=Stopwatch.Frequency;
                long deadline=0,armed=0;
                int rate=0;
                while(!stopping()){
                    Message msg;
                    for(int i=0;i<128&&PeekMessage(out msg,IntPtr.Zero,0,0,1);i++){
                        if(msg.Id==0x12)return; // WM_QUIT
                        TranslateMessage(ref msg);DispatchMessage(ref msg);
                    }
                    if(stopping())return;
                    long now=Stopwatch.GetTimestamp();
                    if(now>=deadline||(wake&&rate<=0)){
                        wake=false;
                        int next=tick();
                        if(next>0){
                            long period=frequency/next;
                            deadline=(rate==next&&now-deadline<period/2?deadline:now)+period;
                        }else deadline=now+frequency*Math.Max(1,-next)/1000;
                        rate=next;armed=0;
                        now=Stopwatch.GetTimestamp();
                    }
                    long remaining=deadline-now;
                    if(remaining<=0)continue;
                    if(rate>0&&h!=IntPtr.Zero&&armed!=deadline){
                        long due=-Math.Max(1,remaining*10000000/frequency);
                        if(SetWaitableTimer(h,ref due,0,IntPtr.Zero,IntPtr.Zero,false))armed=deadline;
                    }
                    uint wait=(uint)Math.Max(1,(remaining*1000+frequency-1)/frequency);
                    bool precise=armed==deadline;
                    uint result=MsgWaitForMultipleObjectsEx(precise?1u:0u,ref h,precise?wait+50:wait,0x04ff,4);
                    if(result==0xffffffff)throw new Win32Exception(Marshal.GetLastWin32Error());
                    if(precise&&result==0)armed=0;
                }
            }finally{
                if(h!=IntPtr.Zero)CloseHandle(h);
            }
        }
    }
}
