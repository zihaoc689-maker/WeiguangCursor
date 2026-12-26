using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Automation;
using System.Collections.Generic;
using static Glow.UiTest;

namespace Glow
{
    internal static class ModernUiTest
    {
        static int count;
        static WindowDesk desk;
        static Session session;
        static void Check(bool state,string what)
        {
            if(!state)throw new Exception(what);
            count++;
        }
        static void Click(string name)
        {
            var b=Get<Button>(desk,name);Check(b.IsEnabled&&b.IsVisible,"disabled or missing "+name);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait(65);
        }
        static void Toggle(string name)
        {
            var t=Get<CheckBox>(desk,name);Check(t.IsEnabled,name);
            t.IsChecked=!t.IsChecked;t.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Wait(48);
        }
        static void Slide(string name,int value)
        {
            var s=Get<Slider>(desk,name);Check(s.IsEnabled,name);s.Value=value;Wait(46);
        }
        static void Picture(string name)
        {
            Wait(45);Dump((FrameworkElement)desk.Content,"modern-"+name);
        }
        static void Show(Window w)
        {
            w.ShowInTaskbar=w.ShowActivated=false;w.WindowStartupLocation=WindowStartupLocation.Manual;
            w.Top=w.Left=-8100;w.Show();Wait(125);
        }
        static void Attach(WindowDesk d)
        {
            typeof(Session).GetProperty("Desk",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(session,d);
            desk=d;
        }
        static void Detail(string name)
        {
            typeof(WindowDesk).GetMethod("OpenDetail",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(desk,new object[]{name});Wait(60);
        }
        static void CheckControls()
        {
            var options=session.S;
            Picture("home");
            Click("指针状态");Click("文本选择");Click("C 露珠");Check(desk.Stage.SelectedRole==Role.Text,"keep role after changing family");
            Click("状态混搭");Click("B 夜翼");Check(options.Mixed&&options.Resolve(Role.Text).Family==1&&options.Shape==2,"isolated mix");
            Click("忙碌");Click("F 墨锋");Toggle("单独指定大小");Slide("指针大小",53);
            Toggle("单独指定周期");Slide("动画周期",720);
            Check(options.Resolve(Role.Busy).Size==53&&options.Resolve(Role.Busy).Period==720,"role override");
            Picture("mix");
            Click("中键滚动");
            Click("播放演示");Wait(240);
            var demo=(Scene)typeof(Preview).GetField("scene",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(desk.Stage);
            Check(!options.PanMark&&demo.Panning,"demo without enabling pan");
            Click("停止演示");Click("兼容选项");Toggle("桌面中键标记");Click("标记外观");Click("A 素白");Slide("标记大小",56);
            Check(options.PanMark&&options.PanFamily==0&&options.Shape==2,"pan independent");
            Picture("pan");Click("播放演示");Wait(510);Check(desk.Stage.IsPlaying,"pan demo");
            Picture("pan-demo");Click("停止演示");
            Click("拖尾");Click("智能拖尾");Toggle("停下时收尾");Toggle("急转时减弱重叠");
            Toggle("三段衰减曲线");Slide("中段粗细",123);
            Check(options.WidthMiddle==123,"curve");Picture("stroke");
            var slider=Get<Slider>(desk,"中段粗细");
            var element=(FrameworkElement)slider.Parent;var menu=element.ContextMenu;
            Check(menu!=null,"single reset");
            ((MenuItem)menu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Check(options.WidthMiddle==77,"individual reset value");
            Click("基础");
            for(int i=0;i<7;i++){
                Click("拖尾样式 · "+Names.FxStyles[i]);Check(options.TrailStyle==i,"trail style");
                if(i==3){Wait(380);Picture("aurora");}
            }
            Click("点击");Click("更多手势");Toggle("启用双击光效");Slide("星点数量",16);
            Check(options.DoubleInk.Enabled&&options.DoubleInk.StarCount==16&&options.StarCount==9,"double separate");
            Click("长按");Toggle("启用长按光效");Toggle("重复播放");Slide("重复间隔",990);
            Check(options.HoldInk.Enabled&&options.HoldInterval==990,"hold tuning");
            Click("滚轮");Toggle("启用滚轮光效");Click("滚轮 · 水镜");Picture("wheel");
            Check(options.WheelInk.Enabled&&options.WheelInk.Style==6,"wheel tuning");
            Click("共用光效设置");Click("点击样式 · 星环");Slide("星点数量",18);Check(options.StarCount==18,"star");
            Picture("star");
            Click("场景与应用");Click("智能场景");Toggle("输入时淡化指针和光效");Toggle("全屏时还原系统指针");
            Check(options.TypeDim&&options.GamePause,"smart mode");Picture("smart");
            Click("通用");Click("多屏设置");Toggle("按显示器应用独立设置");Toggle("启用本屏规则");Slide("相对大小",151);
            Check(options.Monitors[0].Scale==151,"display");Picture("display");
            Click("性能与省电");Toggle("启用高刷新率");Toggle("动态降低帧率");Toggle("电池供电时自动节能");
            Check(options.HighRefresh&&options.DynamicFrames&&options.BatterySaver,"power");Picture("battery");
            Click("输入识别");Toggle("预生成三种状态的指针");Toggle("输入活跃时加速检测");
            Check(options.WarmColors&&options.SmartInput,"accelerate");Picture("input");
            Click("查找设置");var query=Get<TextBox>(desk,"搜索设置");query.Text="中键";Wait();
            Click("收藏中键滚动");Check(options.Favorites.Contains("中键滚动"),"favorite");Picture("search");
            Click("我的收藏");Click("打开中键滚动");Check(desk.Stage.SpecialPage==3,"favorite navigation");
            Click("外观");Click("主题库");Picture("themes");
            int old=options.Profiles.Count;
            Click("极光渐变 · 新建场景");Check(options.Profiles.Count==old+1&&options.TrailStyle==3,"starter");
            Click("撤销");Check(session.S.Profiles.Count==old,"undo");Click("重做");Check(session.S.Profiles.Count==old+1,"redo");
            Click("外形与大小");Click("切换简洁或高级设置");Check(session.S.SimpleView,"simple");Picture("simple");
            Click("切换简洁或高级设置");Check(!session.S.SimpleView,"advanced");
            Click("更新");Picture("update");Click("版本与缓存");Picture("maintenance");
            Check(!Get<Button>(desk,"回退到 1.5.0").IsEnabled&&!Get<Button>(desk,"清理更新缓存").IsEnabled,"offline update protections");
            var panel=new QuickPanel(session,true);Show(panel);Dump((FrameworkElement)panel.Content,"modern-quick");panel.Close();
        }
        [STAThread]public static int Main(string[] args)
        {
            try{
                RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                app.Resources.MergedDictionaries.Add(Ui.Theme());
                Store.Root=Path.GetFullPath("bin/config-modern");session=new Session(true);
                Attach(new WindowDesk(session));Show(desk);CheckControls();
                session.S.DeskTheme=1;session.RequestPalette();Wait(355);
                desk=session.Desk;Check(Ui.Light&&desk.IsVisible,"theme reload");
                Click("外观");Click("指针状态");Click("普通选择");Click("指针状态");desk.ResetPreviewMode();
                Picture("light-home");Click("主题库");Picture("light-themes");
                Click("中键滚动");Picture("light-scroll");
                Click("点击");Picture("light-click");
                Click("通用");desk.Width=884;desk.Height=620;Wait(100);Picture("light-small");
                Detail("演示聚焦");Toggle("启用演示聚焦");Toggle("十字引导线");Picture("light-show");
                Detail("界面与托盘");Toggle("单击托盘打开快捷面板");Picture("light-layout");
                session.S.DeskTheme=0;session.RequestPalette();Wait(330);
                Check(!Ui.Light&&session.Desk!=desk,"return to dark");
                session.Dispose();app.Shutdown();
                Console.WriteLine("PASS "+count);return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
