using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
namespace Glow
{
    internal static class RuntimeTest
    {
        static int checks;
        static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);checks++;}
        static void Pump(int ms=50)
        {
            var f=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
            timer.Tick+=(s,e)=>{timer.Stop();f.Continue=false;};timer.Start();Dispatcher.PushFrame(f);
        }
        static void Keys()
        {
            int fired=0,index=-1;
            using(var first=new HotkeyBank(i=>{fired++;index=i;}))
            using(var second=new HotkeyBank(i=>{})){
                var o=new Options();
                o.Normalize();
                o.Keys[2].Enabled=true;o.Keys[2].Mods=7;o.Keys[2].Key=0x86;
                first.Apply(o);Check(!first.IsActive(2)&&first.Handle==IntPtr.Zero,"master off");
                o.Shortcuts=true;first.Apply(o);
                Check(first.IsActive(2)&&!first.HasError,"temporary hotkey registration "+first.Error(2));
                second.Apply(o);Check(second.HasError&&!second.IsActive(2),"conflict on second owner");
                o.Keys[4]=o.Keys[2].Clone();first.Apply(o);
                Check(first.IsActive(2)&&!first.IsActive(4)&&first.Error(4)!=null,"detect duplicate without releasing winner");
                var id=new IntPtr(0x3152);
                Native.PostMessage(first.Handle,0x0312,id,new IntPtr((0x86<<16)|7));Pump();
                Check(fired==1&&index==2,"WM_HOTKEY delivered");
                first.Apply(o,true);Check(!first.IsActive(2),"suspend during recording");
                Native.PostMessage(first.Handle,0x0312,id,new IntPtr((0x86<<16)|7));Pump();
                Check(fired==1,"stale message ignored while recording");
                o.Keys[4].Enabled=false;second.Apply(o);Check(second.IsActive(2)&&!second.HasError,"released for reuse");
                second.Dispose();first.Apply(o);
                Check(first.IsActive(2)&&!first.HasError,"restore after recording");
                o.Keys[2].Key=0x85;first.Apply(o);
                Native.PostMessage(first.Handle,0x0312,id,new IntPtr((0x86<<16)|7));Pump();
                Check(fired==1,"stale message ignored after changed key");
                o.Keys[2].Enabled=false;first.Apply(o);Check(!first.IsActive(2),"single key off");
            }
            Check(!Shortcut.Valid(0,'C')&&!Shortcut.Valid(2,0x7b)&&!Shortcut.Valid(16,'A')&&Shortcut.Valid(3,'A'),"validity");
            Console.WriteLine("Native register / collision / WM_HOTKEY / release OK");
        }
        static void Inputs()
        {
            var f=new ModeFilter();
            var s=new Options{StableInput=true,ConfirmMs=50,HoldUnknown=250};
            var a=new IntPtr(1);var b=new IntPtr(2);
            Check(f.Update(a,Mode.Chinese,0,s)==Mode.Chinese,"first known");
            Check(f.Update(a,Mode.English,100,s)==Mode.Chinese&&f.Wait==50,"pending");
            Check(f.Update(a,Mode.Chinese,120,s)==Mode.Chinese&&f.Wait==0,"short glitch");
            Check(f.Update(a,Mode.English,145,s)==Mode.Chinese,"retry");
            Check(f.Update(a,Mode.English,195,s)==Mode.English,"confirmed");
            Check(f.Update(a,Mode.Unknown,240,s)==Mode.English&&f.Wait==205,"unknown hold");
            Check(f.Update(a,Mode.Unknown,445,s)==Mode.Unknown,"expiry");
            Check(f.Update(a,Mode.Chinese,455,s)==Mode.Chinese,"recovery");
            Check(f.Update(a,Mode.Caps,456,s)==Mode.Caps&&f.Update(a,Mode.English,457,s)==Mode.English,"Caps immediate");
            Check(f.Update(b,Mode.Unknown,460,s)==Mode.Unknown,"window isolation");
            f.Update(b,Mode.English,510,s);s.StableInput=false;
            Check(f.Update(b,Mode.Chinese,511,s)==Mode.Chinese,"filter independent");
            s.StableInput=true;s.ConfirmMs=0;
            Check(f.Update(b,Mode.English,512,s)==Mode.English,"zero delay");
            Console.WriteLine("Input jitter, expiration, window and Caps priority OK");
        }
        static void Runtime()
        {
            using(var run=new Session(true)){
                var s=run.S;
                s.Size=25;s.AutoRules=true;s.Exclusions="one.exe";
                s.Rules.Add(new AppRule{App="one",Target="game"});
                s.Rules.Add(new AppRule{App="two",Target="show"});
                s.Rules.Add(new AppRule{App="three",Target="code"});
                run.Edited();run.ResolveScene("two",true);
                Check(run.IsRule&&run.Live.Size>=48&&run.ActiveScene=="演示"&&s.Size==25,"match isolates appearance");
                var ref1=run.Live;
                for(int i=0;i<3500;i++)run.ResolveScene("TWO",false);
                Check(run.Live==ref1,"unchanged app doesn't allocate runtime clones");
                run.Command(2);run.ResolveScene("two",true);
                Check(s.Shape==0&&run.Live.Shape==1,"application-specific hotkey");
                run.ResolveScene("one",false);Check(s.Excluded("one")&&run.Live.SystemScheme,"exclusion");
                run.ResolveScene("random",false);Check(!run.IsRule&&run.Live==s&&s.Size==25,"fallback");
                run.ResolveScene("three",false);run.ChooseScene("office");run.ResolveScene("three",false);
                Check(!run.IsRule&&s.Selected=="office","manual override while foreground unchanged");
                run.ResolveScene("other",false);run.ResolveScene("three",false);
                Check(run.Live.Selected=="code"&&s.Selected=="office","rule applies on re-entry");
                run.ResolveScene("other",false);run.ChooseScene("home");run.Command(1);Check(s.EffectsMuted&&s.Trail,"separate master");
                run.Command(7);Check(!s.Trail,"toggle trail");run.Command(6);Check(!s.AutoRules,"toggle auto");
                run.Command(3);Check(s.Selected=="office"&&s.EffectsMuted,"cycle scene");
                run.Command(3);Check(s.Selected=="code","cycle further");
                run.ChooseScene("home");Check(!s.Trail&&s.Size==25,"manual survives switch");
            }
            Console.WriteLine("Runtime scene state and shortcut commands OK");
        }
        [STAThread]public static int Main(){
            try{
                Store.Root=Path.GetFullPath("bin/runtime-config");
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                Inputs();Runtime();Keys();app.Shutdown();
                Console.WriteLine("PASS "+checks);return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
