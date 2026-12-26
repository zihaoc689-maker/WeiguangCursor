using System;
using System.Runtime.InteropServices;

namespace Glow
{
    // Use the age of the last user input, never a keyboard hook or text.
    internal static class Activity
    {
        [StructLayout(LayoutKind.Sequential)]struct Last {internal uint size,tick;}
        [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Last value);
        internal static uint LastTick()
        {
            var x=new Last{size=8};
            return GetLastInputInfo(ref x)?x.tick:0;
        }
        internal static int Age()
        {
            uint input=LastTick();if(input==0)return int.MaxValue;
            return (int)Math.Min(int.MaxValue,unchecked((uint)Environment.TickCount-input));
        }
        internal static int Interval(Options options,int age,bool changed)
        {
            int normal=options.FastInput?options.ProbeMs:125;
            if(!options.SmartInput)return normal;
            return changed||age<options.BurstTime?Math.Min(normal,options.BurstMs):normal;
        }
    }
    internal sealed class TypingFade
    {
        long since=-1,last=-1;
        uint tick;
        internal void Reset(){since=last=-1;tick=0;}
        internal bool Test(long now,uint stamp,bool mouse,bool permitted,Look o)
        {
            if(!o.TypeDim||mouse||!permitted||now-last>=o.TypeResume){
                since=last=-1;
                if(!o.TypeDim||mouse||!permitted){tick=stamp;return false;}
            }
            if(stamp!=tick&&tick!=0){
                if(since<0)since=now;
                last=now;
            }
            tick=stamp;
            return since>=0&&now-since>=o.TypeDelay;
        }
        internal static bool Editing(IntPtr cursor,IntPtr text)
        {
            if(cursor==text)return true;
            uint pid;
            uint tid=Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out pid);
            var gui=new Native.GUIINFO{Size=Marshal.SizeOf(typeof(Native.GUIINFO))};
            return tid!=0&&Native.GetGUIThreadInfo(tid,ref gui)&&gui.Caret!=IntPtr.Zero;
        }
    }
}
