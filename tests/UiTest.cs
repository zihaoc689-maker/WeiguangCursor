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
    internal static class UiTest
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
        [STAThread] public static int Main(string[] args)
        {
            if(args.Length>0&&args[0]=="--watch")return RestoreGuard.Watch(args);
            try {
                System.Windows.Media.RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                app.Resources.MergedDictionaries.Add(Ui.Theme());
                Store.Root=Path.Combine(Environment.CurrentDirectory,"bin","ui-config");
                var runtime=new Session(true);
                var desk=new WindowDesk(runtime);
                Offscreen(desk);
                var root=(FrameworkElement)desk.Content;
                Dump(root,"desktop");
                Dump(root,"desktop150",1.5);
                if(args.Length!=0)return 0;
                int sliderCount=0, switchCount=0;
                foreach(var section in new[]{"外观","拖尾","点击","光晕","通用"}){
                    Console.WriteLine("Tab "+section);Click(desk,section);
                    foreach(var slider in Desc<Slider>(desk).Where(x=>x.IsEnabled).ToArray()){
                        double old=slider.Value;
                        slider.Value=slider.Minimum;slider.Value=slider.Maximum;slider.Value=old;
                        sliderCount++;
                    }
                    foreach(var name in Desc<CheckBox>(desk).Where(x=>x.IsEnabled).Select(x=>x.Content.ToString()).ToArray()){
                        for(int i=0;i<2;i++){
                            var t=Get<CheckBox>(desk,name);
                            t.IsChecked=t.IsChecked!=true;t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Wait(25);
                            switchCount++;
                        }
                    }
                    if(section=="点击"){
                        if(!desk.Stage.ClickPage)throw new Exception("Click page not mounted");
                        for(int k=0;k<Names.ClickStyles.Length;k++){
                            Click(desk,"点击样式 · "+Names.ClickStyles[k]);
                            if(runtime.S.ClickStyle!=k||!desk.Stage.IsPlaying)throw new Exception("Style or preview "+k+" value="+runtime.S.ClickStyle+" playing="+desk.Stage.IsPlaying+" click="+runtime.S.Click+" rings="+runtime.S.LeftRings+" duration="+runtime.S.ClickMs);
                            if(k==3){Wait(92);Dump(root,"playing-clicks");}
                            Click(desk,"停止演示");
                            if(k==2||k==4||k==5)Dump(root,"click-style-"+k);
                        }
                        Click(desk,"左键 4 圈");Click(desk,"中键关闭光效");Click(desk,"右键 3 圈");
                        if(runtime.S.LeftRings!=4||runtime.S.RightRings!=3||runtime.S.MiddleRings!=0)
                            throw new Exception("button choices");
                        Click(desk,"舒缓");
                        Get<Slider>(desk,"渐隐占比").Value=76;
                        if(runtime.S.ClickPace!=1||runtime.S.ClickFade!=76)throw new Exception("Pace/fade controls");
                        Click(desk,"英文");Click(desk,"浅色");Dump(root,"click-blue");
                        Click(desk,"重播光效");Wait(1380);
                        if(desk.Stage.IsPlaying)throw new Exception("Playback never finishes");
                        Click(desk,"深色");Click(desk,"自动");Click(desk,"恢复默认");
                        if(runtime.S.ClickStyle!=0||runtime.S.ClickFade!=85||runtime.S.ClickPace!=0||
                            runtime.S.RightRings!=2||runtime.S.MiddleRings!=1||runtime.S.LeftRings!=1)throw new Exception("Click reset");
                        desk.Width=884;desk.Height=620;Wait(105);Dump(root,"click-small");
                        desk.Width=1100;desk.Height=806;Wait(100);
                    }
                    if(section=="拖尾"){
                        var smoothing=Get<Slider>(desk,"平滑度");
                        smoothing.Value=53;
                        if(runtime.S.TrailSmooth!=53)throw new Exception("Smoothing slider");
                        Click(desk,"恢复默认");
                        if(runtime.S.TrailSmooth!=80)throw new Exception("Smoothing reset");
                        var t=Get<CheckBox>(desk,"跟随指针配色");
                        t.IsChecked=false;t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Wait(100);
                        if(Get<Button>(desk,"修改拖尾颜色")==null)throw new Exception("Color change button missing");
                        t=Get<CheckBox>(desk,"跟随指针配色"); t.IsChecked=true;t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    }
                }
                Console.WriteLine("Slider extremes="+sliderCount+" switch changes="+switchCount);
                string[] tabs={"拖尾","点击","光晕","通用","外观"};
                int id=0;
                foreach(var t in tabs){
                    Click(desk,t);Dump(root,"tab"+(++id));
                    foreach(var scroll in Desc<ScrollViewer>(desk).Where(x=>x.Content is StackPanel))
                        Console.WriteLine(t+" height "+scroll.ExtentHeight+" viewport "+scroll.ViewportHeight);
                }
                foreach(int i in Enumerable.Range(1,Names.Shape.Length).Select(v=>v%Names.Shape.Length)){
                    string shape=Names.Letter[i]+" "+Names.Shape[i];
                    Click(desk,shape);
                    if(runtime.S.Shape!=i)throw new Exception("Shape "+shape);
                    desk.SettingsUpdated(true);
                    Dump(root,"shape"+i);
                }
                desk.GoToUpdates();Wait(80);Dump(root,"update-offline");
                if(Get<Button>(desk,"检查更新").IsEnabled||Get<CheckBox>(desk,"自动检查更新").IsEnabled)throw new Exception("preview networking");
                Click(desk,"外观");Click(desk,"英文");Click(desk,"浅色");Click(desk,"指针状态");Click(desk,"文本选择");Dump(root,"light");
                Click(desk,"大写");Click(desk,"正文");Click(desk,"后台工作");Dump(root,"paper");
                Click(desk,"深色");Click(desk,"普通选择");
                Click(desk,"播放演示");Wait(470);Dump(root,"demo");Wait(280);Dump(root,"demo2");Click(desk,"停止演示");
                Click(desk,"轮播");Wait(300);Click(desk,"停止轮播");
                Get<Slider>(desk,"指针大小").Value=61;
                if(runtime.S.Size!=61)throw new Exception("slider");
                Click(desk,"自动");desk.Width=884;desk.Height=620;Wait(160);Dump(root,"small");
                desk.MinWidth=590;desk.MinHeight=390;desk.Width=822;desk.Height=468;Wait(200);Dump(root,"tinydesk");
                desk.Width=1240;desk.Height=895;Wait(150);Dump(root,"large");
                var picker=new ColorPicker("中文输入","#FF4050");Offscreen(picker);
                Dump((FrameworkElement)picker.Content,"picker");
                var input=Get<TextBox>(picker,"十六进制颜色");input.Text="085BCA";
                if(picker.Value!="#085BCA")throw new Exception("color input "+picker.Value);
                picker.Close();
                runtime.Dispose();
                var paused=new Session(false);paused.Updates.Settings.Check=false;paused.Start(true,true);
                var tray=(Tray)typeof(Session).GetField("tray",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(paused);
                for(int i=0;i<15;i++)tray.PopulateScenes();
                var menus=(System.Windows.Forms.ToolStripMenuItem)typeof(Tray).GetField("profiles",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(tray);
                if(menus.DropDownItems.Count!=6)throw new Exception("Tray scene count");
                var shapes=(System.Windows.Forms.ToolStripMenuItem)typeof(Tray).GetField("shape",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(tray);
                if(shapes.DropDownItems.Count!=Names.Shape.Length)throw new Exception("Tray shape count");
                for(int i=0;i<Names.Shape.Length;i++){
                    shapes.DropDownItems[i].PerformClick();
                    if(paused.S.Shape!=i)throw new Exception("Tray select");
                    paused.Command(2);
                    if(paused.S.Shape!=(i+1)%Names.Shape.Length)throw new Exception("Shape cycle");
                }
                menus.DropDownItems[3].PerformClick();if(paused.S.Selected!="game")throw new Exception("Tray scene change");
                menus.DropDownItems[0].PerformClick();if(paused.S.Selected!="home")throw new Exception("Tray restore");
                var other=new WindowDesk(paused);
                Offscreen(other);
                var prop=typeof(Session).GetProperty("Desk",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                prop.SetValue(paused,other);
                other.Close();Wait(80);
                if(other.IsVisible)throw new Exception("Close to tray failed");
                Click(other,"B 夜翼");paused.S.ClickWidth=51;paused.Edited();Wait(530);
                if(Store.Load().ClickWidth!=51||Store.Load().Shape!=1)throw new Exception("Auto-save failed");
                paused.Replace(new Options());paused.Dispose();app.Shutdown();
                Console.WriteLine("PASS");return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
