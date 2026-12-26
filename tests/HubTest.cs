using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Windows.Input;
using System.Threading;

namespace Glow
{
    internal static class HubTest
    {
        internal static void Wait(int ms=80)
        {
            var d=new DispatcherFrame();
            var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
            t.Tick+=(s,e)=>{t.Stop();d.Continue=false;};t.Start();
            Dispatcher.PushFrame(d);
        }
        internal static void Dump(FrameworkElement view,string name,double scale=1)
        {
            view.UpdateLayout();Wait(50);
            int w=(int)Math.Round(view.ActualWidth*scale),h=(int)Math.Round(view.ActualHeight*scale);
            var bmp=new RenderTargetBitmap(w,h,96*scale,96*scale,PixelFormats.Pbgra32);
            bmp.Render(view);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create("bin/"+name+".png"))encoder.Save(f);
            Console.WriteLine(name+" "+w+"x"+h);
        }
        static IEnumerable<T> Desc<T>(DependencyObject root) where T:DependencyObject
        {
            int n=VisualTreeHelper.GetChildrenCount(root);
            for(int i=0;i<n;i++){
                var x=VisualTreeHelper.GetChild(root,i);if(x is T match)yield return match;
                foreach(var c in Desc<T>(x))yield return c;
            }
        }
        internal static T Get<T>(Window w,string label) where T:FrameworkElement
        {
            return Desc<T>(w).FirstOrDefault(x=>AutomationProperties.GetName(x)==label||((x as ContentControl)?.Content as string)==label)??throw new Exception("Cannot find "+label);
        }
        static void Click(Window w,string label)
        {
            var b=Get<Button>(w,label);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(60);
        }
        static void Offscreen(Window window)
        {
            window.WindowStartupLocation=WindowStartupLocation.Manual;
            window.Top=-6400;window.Left=-6400;window.ShowActivated=false;window.ShowInTaskbar=false;
            window.Show();Wait(180);
        }
        static int count;
        static void Assert(bool b,string name){if(!b)throw new Exception("FAIL "+name);count++;}
        static void Toggle(Window w,string label)
        {
            var t=Get<CheckBox>(w,label);
            t.IsChecked=t.IsChecked!=true;t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Wait(43);
        }
        static void Slide(Window w,string label,int n)
        {
            var control=Get<Slider>(w,label);
            Assert(control.IsEnabled,label+" enabled");control.Value=n;Wait(15);
        }
        static void TestHub(Session app)
        {
            var w=new WindowDesk(app);Offscreen(w);Click(w,"场景与应用");var ui=(FrameworkElement)w.Content;
            var s=app.S;
            int size=s.Size;
            Dump(ui,"hub-scenes");
            Click(w,"选择场景 · 游戏");Assert(s.SystemScheme&&s.Selected=="game","game");
            Toggle(w,"使用 Windows 原指针");Assert(!s.SystemScheme,"disable default mouse");
            Toggle(w,"使用 Windows 原指针");
            Click(w,"选择场景 · 阅读");Slide(w,"静止时长",5200);
            Assert(s.HideAfter==5200&&s.HideResting,"reading");Dump(ui,"hub-reading");
            Click(w,"选择场景 · 日常");Assert(s.Size==size&&!s.HideResting,"daily");
            Get<TextBox>(w,"场景名称").Text="我的场景";Click(w,"另存为新场景");
            Assert(s.Profiles.Count==7&&s.SceneName()=="我的场景","save as");string id=s.Selected;
            Get<TextBox>(w,"场景名称").Text="设计";Click(w,"重命名");Assert(s.SceneName()=="设计","rename");
            Click(w,"选择场景 · 阅读");Assert(s.HideAfter==5200,"persist reading");
            Click(w,"选择场景 · 设计");
            Click(w,"应用规则");
            Get<TextBox>(w,"应用进程名").Text=@"C:\folder\application.exe";Click(w,"保存规则");
            Assert(!s.AutoRules&&s.Rules.Count==1&&s.Rules[0].App=="application"&&s.Rules[0].Target==id,"process base name");
            Toggle(w,"按前台应用自动切换场景");
            Click(w,"场景预设");Click(w,"选择场景 · 日常");Click(w,"应用规则");
            Toggle(w,"启用规则 · application.exe");Assert(s.Match("APPLICATION")=="home","rule off");
            Toggle(w,"启用规则 · application.exe");Assert(s.Match("APPLICATION")==id,"rule on");
            s.Rules.Add(new AppRule{App="notepad",Target="office"});
            s.Rules.Add(new AppRule{App="Code",Target="code"});
            s.Rules.Add(new AppRule{App="POWERPNT",Target="show"});app.Edited();
            Click(w,"场景预设");Click(w,"应用规则");Dump(ui,"hub-rules");
            Click(w,"删除规则 · application.exe");Assert(s.Match("APPLICATION")=="home","remove rule");
            Click(w,"快捷键");Toggle(w,"启用全局快捷键");
            Toggle(w,"启用快捷键 · 暂停或启用");Toggle(w,"启用快捷键 · 切换场景");
            Desc<PreferencesEditor>(w).Single().SaveCombo(3,3,'P');Assert(app.ShortcutError(3)!=null,"duplicate");
            Desc<PreferencesEditor>(w).Single().SaveCombo(3,6,'Z');Assert(app.ShortcutError(3)==null&&s.Keys[3].Display()=="Ctrl + Shift + Z","swap");
            Dump(ui,"hub-keys");
            Click(w,"恢复默认组合");Assert(s.Keys[3].Key=='S'&&s.Keys[3].Enabled,"combo reset");
            Click(w,"通用");Click(w,"输入识别");Toggle(w,"自定义常规识别频率");Toggle(w,"减少输入状态闪烁");
            Slide(w,"检测间隔",35);Slide(w,"切换确认",45);Slide(w,"未知保留",680);
            Assert(s.ProbeMs==35&&s.ConfirmMs==45&&s.HoldUnknown==680,"input settings");Dump(ui,"hub-input");
            Click(w,"性能与省电");Toggle(w,"限制桌面光效帧率");Toggle(w,"空闲时释放光效缓存");
            Slide(w,"帧率上限",75);Slide(w,"空闲时长",11);
            Assert(s.FrameLimit&&s.MaxHz==75&&s.IdleSaver&&s.IdleSeconds==11,"perf settings");Dump(ui,"hub-perf");
            Click(w,"场景与应用");Click(w,"试用动效");Assert(s.Selected==Options.DemoId&&s.Flow&&s.Press&&s.Ink(2).Style==4,"try example");
            Click(w,"选择场景 · 日常");Assert(!s.Flow&&s.Size==size,"daily untouched by example");
            Click(w,"通用");w.Width=874;w.Height=598;Wait(100);Click(w,"场景与应用");Dump(ui,"hub-small");
            w.Hide();Assert(!w.IsVisible,"hide integrated hub");
        }
        static void TestPanel(Session app)
        {
            var s=app.S;var w=new WindowDesk(app);Offscreen(w);var ui=(FrameworkElement)w.Content;
            Dump(ui,"daily13");Click(w,"点击");Click(w,"按压");Toggle(w,"按下收缩");Toggle(w,"松开回弹");
            Slide(w,"收缩幅度",19);Slide(w,"按下时长",58);Slide(w,"恢复时长",220);Slide(w,"回弹幅度",6);Toggle(w,"中键反馈");
            Assert(s.Press&&s.Spring&&s.PressDepth==19&&s.PressTime==58&&s.ReturnTime==220&&s.Overshoot==6&&!s.HasPress(2),"press switches");
            Click(w,"演示按压");Wait(200);Assert(w.Stage.PressPage&&w.Stage.IsPlaying,"press preview");Dump(ui,"feedback13");Wait(950);Assert(!w.Stage.IsPlaying,"press timer end");
            Click(w,"拖尾");
            Click(w,"自适应");Toggle(w,"自适应拖尾");Slide(w,"慢速粗细",34);Slide(w,"慢速长度",37);Slide(w,"慢速亮度",25);Slide(w,"快速阈值",1400);
            Dump(ui,"speed13");Click(w,"渐变与流光");Toggle(w,"渐变配色");Toggle(w,"加入中间色");Slide(w,"中间位置",46);Toggle(w,"流光");Slide(w,"流动周期",1260);Slide(w,"明暗变化",21);Slide(w,"光带数量",3);
            Assert(s.Adaptive&&s.SlowWidth==34&&s.SlowLength==37&&s.SlowLight==25&&s.FastSpeed==1400,"adaptive values");
            Assert(s.Gradient&&s.Triple&&s.Flow&&s.GradientStop==46&&s.FlowPeriod==1260&&s.FlowDepth==21&&s.FlowBands==3,"gradient values");
            Wait(75);Click(w,"播放演示");Wait(1520);Dump(ui,"trail13");Click(w,"停止演示");Click(w,"自适应");Dump(ui,"speed-rgb13");
            Click(w,"点击");int old=s.ClickMs;
            string[] labels={"左键","右键","中键"};
            for(int j=0;j<3;j++){
                string b=labels[j];
                Click(w,b+"光效设置");Toggle(w,b+"独立设置");
                Click(w,"点击样式 · "+Names.ClickStyles[j+2]);Slide(w,"持续时间",460+j*140);
                Slide(w,"辉光宽度",6+j);Slide(w,"亮度",84+j*4);
                Toggle(w,"跟随指针配色");
                Assert(s.HasInk(j)&&s.Inks[j].Style==j+2&&s.Inks[j].Duration==460+j*140&&!s.Inks[j].Follow&&s.ClickMs==old,"per-button switch "+j);
                s.Inks[j].Color=new[]{"#43E6BD","#58A6FF","#FF7896"}[j];app.Edited();
                Toggle(w,b+"独立设置");Assert(s.ForButton(j).ClickMs==old,"shared restore");
                Toggle(w,b+"独立设置");Assert(s.ForButton(j).ClickMs==460+j*140,"remember override");
            }
            Click(w,"共用光效设置");Click(w,"左键光效设置");Wait(1250);Dump(ui,"buttons13");
            Click(w,"通用");Dump(ui,"general13");
            app.ChooseScene("game");app.ChooseScene("home");
            Assert(s.Press&&s.Spring&&s.Gradient&&s.Ink(1).Style==3,"saved across switch");
            Store.Save(s);
            var copy=Store.Load();Assert(copy.Gradient&&copy.Press&&copy.Ink(1).Style==3&&copy.IdleSaver&&copy.FastInput&&copy.Keys[0].Enabled&&copy.Rules.Count==3,"all stored");
            w.Hide();
        }
        [STAThread]public static int Main(string[] args)
        {
            try{
                System.Windows.Media.RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                Store.Root=Path.GetFullPath("bin/hub-test");
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                app.Resources.MergedDictionaries.Add(Ui.Theme());
                using(var session=new Session(true)){
                    if(args.Length>0)session.Replace(Store.Read(args[0]));
                    TestHub(session);TestPanel(session);
                }
                app.Shutdown();Console.WriteLine("PASS "+count);return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
