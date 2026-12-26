using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using WF=System.Windows.Forms;

namespace Glow
{
    internal static class ClockTest
    {
        sealed class Probe:WF.NativeWindow,IDisposable
        {
            internal int count;
            public Probe(){
                CreateHandle(new WF.CreateParams{Caption="Frame cadence test",Parent=new IntPtr(-3)});
            }
            protected override void WndProc(ref WF.Message m){
                if(m.Msg==0x8111){count++;return;}
                base.WndProc(ref m);
            }
            public void Dispose(){DestroyHandle();}
        }
        static void Run(int hz,int frames,bool stream)
        {
            using(var p=new Probe()){
                var handle=p.Handle;
                var clock=new FrameClock();
                var times=new long[frames+1];int n=0;
                using(var stop=new ManualResetEvent(false)){
                    var source=new Thread(()=>{
                        var reports=new FrameClock();
                        reports.Run(()=>stop.WaitOne(0),()=>{
                            Native.PostMessage(handle,0x8111,IntPtr.Zero,IntPtr.Zero);return 1000;
                        });
                    }){IsBackground=true};
                    if(stream)source.Start();
                    try{
                        clock.Run(()=>n>frames,()=>{times[n++]=Stopwatch.GetTimestamp();return hz;});
                    }finally{
                        stop.Set();if(stream)source.Join(1000);
                    }
                }
                var deltas=Enumerable.Range(1,frames).Select(i=>(times[i]-times[i-1])*1000.0/Stopwatch.Frequency).OrderBy(x=>x).ToArray();
                double avg=deltas.Average();
                Console.WriteLine("Target "+hz+" Hz, msg="+p.count+", measured "+(1000.0/avg).ToString("F1")+" Hz, median "+deltas[frames/2].ToString("F2")+"ms p95 "+deltas[(int)(frames*.95)].ToString("F2")+"ms max "+deltas.Last().ToString("F2")+"ms");
                if(avg<.75*1000/hz||avg>2200.0/hz||(stream&&p.count<5))throw new Exception("Timer or message pump failed");
            }
        }
        [STAThread]public static int Main()
        {
            try{
                var probe=new FrameClock();
                Native.Pt pos;Native.GetCursorPos(out pos);
                int measured=probe.Rate(pos,0);
                Console.WriteLine("Detected render target "+measured+" Hz");
                Run(measured,measured,false);Run(120,150,true);Run(30,30,false);
                Console.WriteLine("PASS");return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
