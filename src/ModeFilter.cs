using System;

namespace Glow
{
    // Uncertain samples never borrow the input mode of another window.
    // Caps Lock takes effect immediately on both transitions.
    internal sealed class ModeFilter
    {
        IntPtr previous;
        Mode value=Mode.Unknown,pending=Mode.Auto;
        long since,reliable;
        internal int Wait {get;private set;}
        internal void Reset()
        {
            previous=IntPtr.Zero;value=Mode.Unknown;pending=Mode.Auto;
            Wait=0;reliable=0;
        }
        internal Mode Update(IntPtr window,Mode sample,long now,Options o)
        {
            Wait=0;
            if(window!=previous||!o.StableInput||sample==Mode.Caps||value==Mode.Caps||value==Mode.Unknown){
                previous=window;value=sample;pending=Mode.Auto;reliable=now;
                return value;
            }
            if(sample==Mode.Unknown){
                pending=Mode.Auto;
                if(now-reliable<o.HoldUnknown){
                    Wait=(int)(o.HoldUnknown-(now-reliable));return value;
                }
                value=Mode.Unknown;return value;
            }
            reliable=now;
            if(sample==value){pending=Mode.Auto;return value;}
            if(pending!=sample){pending=sample;since=now;}
            if(now-since>=o.ConfirmMs){value=sample;pending=Mode.Auto;}
            else Wait=(int)(o.ConfirmMs-(now-since));
            return value;
        }
    }
}
