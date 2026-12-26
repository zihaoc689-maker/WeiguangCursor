using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using static Glow.UiTest;
namespace Glow
{
    internal static class WebUiTest
    {
        static WindowDesk w;
        static void Click(string text){
            var t=Get<Button>(w,text);
            t.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(50);
        }
        static void Switch(string label){
            var t=Get<CheckBox>(w,label);t.IsChecked=!t.IsChecked;
            t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Wait(75);
        }
        static void Shot(string name){Dump((FrameworkElement)w.Content,"web-"+name,1);}
        [STAThread]public static int Main(){
            try{
                RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                app.Resources.MergedDictionaries.Add(Ui.Theme());Store.Root=Path.GetFullPath("bin/webui-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Store.Root);
                using(var session=new Session(true)){
                    w=new WindowDesk(session);w.ShowActivated=false;w.ShowInTaskbar=false;
                    w.WindowStartupLocation=WindowStartupLocation.Manual;w.Top=w.Left=-7122;w.Show();Wait(160);Click("中键滚动");Shot("disabled");
                    Switch("浏览器免扩展滚动");if(!session.S.BrowserPan||session.S.PanMark)throw new Exception("mode interference");
                    Shot("enabled");
                    Switch("Chrome");Switch("Edge");
                    if(session.S.PanChrome||session.S.PanEdge)throw new Exception("per-browser switches");
                    Switch("Edge");Switch("普通正文也可触发");var speed=Get<Slider>(w,"滚动速度");speed.Value=205;Wait(100);
                    if(session.S.PanChrome||!session.S.PanEdge||session.S.PanText||session.S.PanSpeed!=205)throw new Exception("setting values");
                    Click("标记外观");Click("B 夜翼");if(session.S.PanFamily!=1||session.S.Shape!=0)throw new Exception("bad shape");
                    w.Width=884;w.Height=620;Wait(200);Shot("narrow");
                    Click("播放演示");Wait(320);Shot("moving");Click("停止演示");
                    Click("更新");Shot("info");Click("通用");
                }
                app.Shutdown();Console.WriteLine("PASS integrated browser settings");return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
