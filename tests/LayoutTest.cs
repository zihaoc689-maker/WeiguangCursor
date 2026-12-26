using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Collections.Generic;
using static Glow.UiTest;

namespace Glow
{
    internal static class LayoutTest
    {
        static WindowDesk w;
        static Session session;
        static int count;
        static string prefix;
        static bool shots,highDpi;
        static int issues;
        static IEnumerable<T> Tree<T>(DependencyObject parent) where T:DependencyObject
        {
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
                var child=VisualTreeHelper.GetChild(parent,i);
                if(child is T item)yield return item;
                foreach(var v in Tree<T>(child))yield return v;
            }
        }
        static void Click(string text)
        {
            var b=Get<Button>(w,text);
            if(!b.IsVisible||!b.IsEnabled)throw new Exception("Cannot click "+text);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));w.UpdateLayout();
        }
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        static void CheckPage(string name)
        {
            w.UpdateLayout();Wait(32);
            var root=(FrameworkElement)w.Content;
            if(shots)Dump(root,prefix+name,1);
            if(highDpi&&!prefix.Contains("small")&&new[]{"home","pan","busy","mix","scenes","updates","maintenance","color"}.Contains(name))Dump(root,prefix+name+"-hd",1.5);
            int clipped=0;
            foreach(var t in Tree<TextBlock>(root)){
                if(!t.IsVisible||String.IsNullOrEmpty(t.Text)||t.TextTrimming!=TextTrimming.None)continue;
                if(t.TextWrapping==TextWrapping.Wrap)continue;
                var rect=VisualTreeHelper.GetDescendantBounds(t);
                if(Rect.Empty==rect)continue;
                if(rect.Width>t.ActualWidth+3||rect.Height>t.ActualHeight+4){
                    Console.WriteLine("CLIP "+prefix+name+" "+t.Text+" "+t.ActualWidth+"/"+Math.Round(rect.Width)+" h="+t.ActualHeight+"/"+Math.Round(rect.Height));clipped++;
                }
            }
            foreach(var b in Tree<Button>(root)){
                if(!b.IsVisible||b.ActualWidth>1&&b.ActualHeight>1)continue;
                Console.WriteLine("EMPTY "+name+" "+AutomationProperties.GetName(b));clipped++;
            }
            if(w.Stage.IsVisible){
                Check(w.Stage.ActualHeight>=110&&w.Stage.ActualWidth>=255,name+" area "+w.Stage.RenderSize);
            }
            issues+=clipped;count++;
        }
        static void Open(string button,string page){Click(button);CheckPage(page);}
        static void Toggle(string label)
        {
            var t=Get<CheckBox>(w,label);t.IsChecked=!t.IsChecked;
            t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Wait(50);
        }
        static void Views(bool narrow,bool light)
        {
            Ui.ApplyPalette(light?1:0);
            session=new Session(true);session.S.DeskTheme=light?1:0;
            w=new WindowDesk(session);w.ShowActivated=false;w.ShowInTaskbar=false;
            w.WindowStartupLocation=WindowStartupLocation.Manual;w.Top=w.Left=-7122;
            w.Width=narrow?874:1140;w.Height=narrow?598:792;w.Show();Wait(120);
            prefix=(light?"day":"night")+(narrow?"-small-":"-");
            CheckPage("home");
            var sidebar=Tree<ScrollViewer>(w).First(v=>v.Content is StackPanel);
            Check(sidebar.ScrollableHeight<=0.01,"Side navigation scrolls "+sidebar.ScrollableHeight);
            Check(w.Stage.IsVisible,"home preview");
            var oldWidth=w.Stage.ActualWidth;
            Open("指针状态","roles");Open("放大预览","large");Check(w.Stage.ActualWidth>oldWidth*1.8,"expanded preview");Click("收起预览");Click("指针状态");
            Open("输入配色","color");Open("状态混搭","mix");Open("忙碌","busy");Open("主题库","themes");
            Open("中键滚动","disabled");Toggle("浏览器免扩展滚动");CheckPage("pan");
            Open("标记外观","mark");Open("兼容选项","compatibility");
            Open("拖尾","trail");Open("自适应","adapt");Open("渐变与流光","gradient");Open("智能拖尾","stroke");
            Open("点击","click");Open("中键光效设置","middle");Toggle("中键独立设置");CheckPage("middle-own");Click("共用光效设置");
            Open("按压","press");Open("更多手势","gesture");Open("滚轮","wheel");
            Open("光晕","halo");Toggle("启用指针光晕");CheckPage("halo-on");Open("演示聚焦","focus");Toggle("启用演示聚焦");CheckPage("focus-on");
            Open("场景与应用","scenes");Open("应用规则","rules");Open("智能场景","smart");Open("排除应用","exclude");Open("快捷键","keys");
            Open("通用","general");Open("输入识别","input");Open("多屏设置","display");Open("性能与省电","speed");Open("配置与导出","config");Open("界面与托盘","ui");
            Open("更新","updates");Open("版本与缓存","maintenance");
            Check(!w.Stage.IsVisible,"preview hidden in management");
            Open("查找设置","search");var field=Get<TextBox>(w,"搜索设置");
            field.Text="呼吸动画";Wait(75);Click("打开标记外观");Check(Get<Slider>(w,"标记大小").IsVisible,"deep link");
            Click("返回");Check(Get<TextBox>(w,"搜索设置").Text=="呼吸动画","search context restored");
            Click("返回");Check(Get<Button>(w,"回退到 1.5.0").IsVisible,"back to originating page");
            Open("收藏","favorites");
            Click("中键滚动");Click("标记外观");Click("收藏此页");Click("收藏");
            Click("打开标记外观");Check(Get<Slider>(w,"标记大小").IsVisible,"saved nested page");Click("取消收藏");
            Click("外观");Click("切换简洁或高级设置");CheckPage("simple");
            Open("拖尾","simple-trail");Open("点击","simple-click");Open("光晕","simple-halo");Click("切换简洁或高级设置");
            w.Hide();session.Dispose();session=null;
        }
        [STAThread]public static int Main(string[] args){
            try{
                RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                app.Resources.MergedDictionaries.Add(Ui.Theme());Store.Root=Path.GetFullPath("bin/layout-"+Guid.NewGuid().ToString("N"));
                shots=!args.Contains("--check");highDpi=args.Contains("--hd");
                Views(false,false);
                if(!args.Contains("--quick")){Views(true,false);Views(false,true);Views(true,true);}
                Check(issues==0,issues+" clipped or empty elements");
                app.Shutdown();Console.WriteLine("PASS "+count+" layouts");return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
