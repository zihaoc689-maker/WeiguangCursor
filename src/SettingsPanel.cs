using System;
using System.IO;
using System.IO.Compression;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Threading;
using Microsoft.Win32;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        void Changed(bool delay=false,object group=null)
        {
            session.Edited(delay,group);UpdateArt();UpdateStatus();
        }
        void Add(UIElement el){form.Children.Add(el);}
        void Section(string title,string action=null,Action handle=null)
        {
            var text=Ui.Text(title,14,Ui.Fg,true);
            if(action==null)Add(text.Gap(0,6,0,7));
            else {
                var btn=Ui.Button(action,handle,true);
                btn.FontSize=12;btn.Foreground=Ui.B("#A6B9CF");btn.Padding=new Thickness(5,3,5,3);
                Add(Ui.Pair(text,btn,31).Gap(0,1,0,6));
            }
        }
        void TipText(string value)
        {
            var text=Ui.Text(value,12,Ui.Dim,false,true);
            text.LineHeight=19;Add(text.Gap(0,4,0,5));
        }
        void Divider(bool compact=false){Add(Ui.Line().Gap(0,compact?7:10,0,compact?6:9));}
        CheckBox Toggle(string label,bool value,Action<bool> change,string tip="",bool rebuild=false,bool enabled=true)
        {
            var t=new CheckBox{Content=label,IsChecked=value,IsEnabled=enabled,MinHeight=35};
            if(!String.IsNullOrEmpty(tip))Ui.Tip(t,tip);
            t.Click+=(s,e)=>{
                try{
                    change(t.IsChecked==true);Changed();
                    if(rebuild)BuildOptions(true);
                }catch(Exception ex){t.IsChecked=t.IsChecked!=true;Warn(ex.Message);}
            };
            t.Name(label);Add(t);return t;
        }
        void Range(string label,int first,int min,int max,int step,string unit,Action<int> change,bool decimalPoint=false,bool enable=true,bool delay=false,int? reset=null)
        {
            Func<int,string> fmt=n=>decimalPoint?(n/10.0).ToString("0.0",CultureInfo.InvariantCulture):n.ToString();
            var line=Ui.Grid("39","88,*,51,26");
            var slider=new Slider {Minimum=min,Maximum=max,Value=first,SmallChange=step,LargeChange=step*5,TickFrequency=step,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center};
            slider.Name(label);
            if(label=="渐隐占比")Ui.Tip(slider,"渐隐时间占总时长的比例。数值越高，越早开始变淡，尾段越柔和。");
            if(label=="平滑度")Ui.Tip(slider,"数值越高，拖尾转弯越圆滑。指针位置始终与鼠标同步。");
            var box=new TextBox {Text=fmt(first),FontFamily=Ui.Mono,FontSize=12.5,Padding=new Thickness(1,1,1,1),Height=27,VerticalContentAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,MaxLength=6};
            box.Name(label+"数值");
            Ui.Tip(box,"直接输入 "+fmt(min)+" – "+fmt(max)+" "+unit+"，按 Enter 确认。");
            line.Put(Ui.Text(label,13,"#DDE6F2"));line.Put(slider.Gap(1,0,12),0,1);line.Put(box,0,2);
            line.Put(Ui.Text(unit,11.5,Ui.Dim).Gap(5),0,3);
            Action commit=()=>{
                double num;
                if(double.TryParse(box.Text.Trim(),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out num)){
                    int raw=Options.Bound((int)Math.Round(num*(decimalPoint?10:1)),min,max);
                    slider.Value=Options.Bound(min+step*(int)Math.Round((raw-min)/(double)step),min,max);
                }
                box.Text=fmt((int)slider.Value);
            };
            box.GotKeyboardFocus+=(s,e)=>box.SelectAll();
            box.LostKeyboardFocus+=(s,e)=>commit();
            box.KeyDown+=(s,e)=>{
                if(e.Key==Key.Enter){commit();slider.Focus();e.Handled=true;}
                if(e.Key==Key.Escape){box.Text=fmt((int)slider.Value);slider.Focus();e.Handled=true;}
            };
            slider.ValueChanged+=(s,e)=>{
                int v=(int)Math.Round(slider.Value);box.Text=fmt(v);change(v);Changed(delay,slider);
            };
            if(reset.HasValue){
                string tip="单项还原 · "+fmt(reset.Value)+" "+unit;
                var menu=new ContextMenu();var item=new MenuItem{Header=tip};
                item.Click+=(s,e)=>slider.Value=reset.Value;
                menu.Items.Add(item);line.ContextMenu=menu;
                Ui.Tip(line,"右键可单独还原此项");
            }
            line.IsEnabled=enable;if(!enable)line.Opacity=.48;
            Add(line);
        }
        void Choices(string label,string[] labels,int selected,Action<int> change)
        {
            var g=Ui.Grid("43","84,*");
            g.Put(Ui.Text(label));g.Put(new Segments(labels,selected,i=>{change(i);Changed();if(labels==Names.ClickPaces&&detail==""&&inkPage<4)Stage.ReplayClicks(inkOrder[inkPage]);},33,12.5),0,1);
            Add(g);
        }
        void Swatch(string caption,string color,Action<string> change,string suffix=null)
        {
            var sw=Ui.Box(null,color,"#45FFFFFF",5);sw.Background=Ui.Raw(color);
            sw.Width=35;sw.Height=18;sw.VerticalAlignment=VerticalAlignment.Center;
            var hex=Ui.Text(color,12.5,"#DFE9F4");
            hex.FontFamily=Ui.Mono;hex.Width=76;
            var pick=Ui.Button(Ui.Row(sw,hex.Gap(13),Ui.Glyph("M9 5L16 12L9 19",13,Ui.Dim)),()=>{
                var dialog=new ColorPicker(caption,color){Owner=this};
                if(dialog.ShowDialog()==true){
                    change(dialog.Value);
                    Changed();BuildOptions(true);
                }
            });
            pick.Name("修改"+caption+(caption.EndsWith("颜色")?"":"颜色"));pick.Height=32;
            pick.Padding=new Thickness(10,0,9,0);pick.Background=Ui.B("#111A28");
            var describe=Ui.Row(Ui.Text(caption,13),Ui.Text(suffix??"",11.5,Ui.Dim).Gap(8));
            Add(Ui.Pair(describe,pick,41));
        }
        void Follow(string name,bool follow,Action<bool> use,string fixedColor,Action<string> pick)
        {
            Toggle("跟随指针配色",follow,use,"关闭后可以为"+name+"单独指定颜色。",true);
            if(!follow)Swatch(name+"颜色",fixedColor,pick);
        }
        void InPageReset(Action defaults)
        {
            defaults();Changed();BuildOptions(true);Info("已恢复本页默认值");
        }
        void ToggleReset(string title,bool value,Action<bool> change,string text,Action reset,string tip="",bool rebuild=false)
        {
            var action=Ui.Button(text,reset,true);
            action.Foreground=Ui.B(Ui.Dim);action.FontSize=12;action.Padding=new Thickness(6,2,6,2);
            var check=Toggle(title,value,change,tip,rebuild);
            form.Children.Remove(check);Add(Ui.Pair(check.Gap(0,0,12),action,35));
        }
        void PressOptions(Options o)
        {
            ToggleReset("按下收缩",o.Press,v=>o.Press=v,"恢复默认",()=>InPageReset(()=>{
                var d=new Options();o.Press=o.Spring=false;o.PressLeft=o.PressRight=o.PressMiddle=true;
                o.PressDepth=d.PressDepth;o.PressTime=d.PressTime;o.ReturnTime=d.ReturnTime;o.Overshoot=d.Overshoot;
            }),"按下鼠标时指针缩小，尖端保持在点击位置。",true);
            Range("收缩幅度",o.PressDepth,3,36,1,"%",v=>o.PressDepth=v,false,o.Press,reset:Defaults.PressDepth);
            Range("按下时长",o.PressTime,30,240,1,"ms",v=>o.PressTime=v,false,o.Press,reset:Defaults.PressTime);
            Divider(true);
            Toggle("松开回弹",o.Spring,v=>o.Spring=v,"松开时稍微放大指针再回到原尺寸。可独立使用。",true);
            Range("回弹幅度",o.Overshoot,1,10,1,"%",v=>o.Overshoot=v,false,o.Spring,reset:Defaults.Overshoot);
            Range("恢复时长",o.ReturnTime,60,600,1,"ms",v=>o.ReturnTime=v,false,o.Spring||o.Press,reset:Defaults.ReturnTime);
            Divider(true);
            Toggle("左键反馈",o.PressLeft,v=>o.PressLeft=v);
            Toggle("中键反馈",o.PressMiddle,v=>o.PressMiddle=v);
            Toggle("右键反馈",o.PressRight,v=>o.PressRight=v);
            TipText("适用于微光接管的系统指针，不影响波纹开关和实际点击位置。移入左侧试用区可体验真实尺寸。");
        }
        void BuildOptions(bool keep=false)
        {
            double y=keep?scroll.VerticalOffset:0;
            form.Children.Clear();trailExample=null;gradientBar=null;ChangePanel();
            var o=S;
            if(detail!="")BuildDetail();
            else if(S.SimpleView&&tab!=5)BuildSimple();
            else switch(tab){
                case 0:
                    Shortcuts(ThemePage,MixPage,PanPage);
                    Range("指针大小",o.Size,16,96,1,"px",v=>o.Size=v,false,true,true,reset:Defaults.Size);
                    Choices("配色模式",new[]{"自动","中文","英文","大写"},o.FixedMode,v=>{o.FixedMode=v;ResetPreviewMode();});
                    Divider();
                    Section("状态颜色","恢复配色",()=>InPageReset(()=>{
                        var d=new Options();o.Chinese=d.Chinese;o.English=d.English;o.Caps=d.Caps;o.Unknown=d.Unknown;
                    }));
                    Swatch("中文输入",o.Chinese,v=>o.Chinese=v);
                    Swatch("英文输入",o.English,v=>o.English=v);
                    Swatch("大写锁定",o.Caps,v=>o.Caps=v);
                    Swatch("未识别",o.Unknown,v=>o.Unknown=v);
                    if(o.FixedMode!=0||!o.CapsFirst)TipText(o.FixedMode==0?(o.CapsFirst?"点击色块可自定义。大写锁定时优先使用大写色。":"大写锁定优先配色已关闭，可在「输入识别」中调整。"):"固定配色已开启。选择「自动」即可跟随输入状态。");
                    Divider();
                    Toggle("动画指针",o.Animations,v=>o.Animations=v,"忙碌、后台工作、帮助、链接和移动图标使用原生动画。",true);
                    Range("旋转周期",o.Cycle,400,2400,20,"ms",v=>o.Cycle=v,false,o.Animations,true,reset:Defaults.Cycle);
                    Toggle("跟随各显示器缩放",o.DpiScale,v=>o.DpiScale=v,"开启时，32 px 的指针在 150% 缩放的屏幕上使用 48 个物理像素。");
                    break;
                case 1:
                    TrailOptions(o);
                    break;
                case 2:
                    ClickOptions();
                    break;
                case 3:
                    Link(ShowPage,"聚光圈、点击强调与十字线");
                    Section("指针光晕","恢复默认",()=>InPageReset(()=>{
                        var d=new Options();o.Halo=d.Halo;o.HaloFollow=d.HaloFollow;o.HaloColor=d.HaloColor;o.HaloAlways=d.HaloAlways;
                        o.HaloPower=d.HaloPower;o.HaloMs=d.HaloMs;o.HaloWidth=d.HaloWidth;o.HaloRadius=d.HaloRadius;o.HaloGlow=d.HaloGlow;
                        o.Locator=d.Locator;o.LocateRadius=d.LocateRadius;o.LocateMs=d.LocateMs;
                    }));
                    Toggle("启用指针光晕",o.Halo,v=>o.Halo=v);
                    Follow("光晕",o.HaloFollow,v=>o.HaloFollow=v,o.HaloColor,v=>o.HaloColor=v);
                    Toggle("静止时也显示",o.HaloAlways,v=>o.HaloAlways=v,"常亮时无需设置消退时间。",true);
                    Range("亮度",o.HaloPower,0,100,1,"%",v=>o.HaloPower=v,reset:Defaults.HaloPower);
                    Range("消退时间",o.HaloMs,60,2400,10,"ms",v=>o.HaloMs=v,false,!o.HaloAlways,reset:Defaults.HaloMs);
                    Range("外圈粗细",o.HaloWidth,0,120,1,"px",v=>o.HaloWidth=v,true,reset:Defaults.HaloWidth);
                    Range("半径",o.HaloRadius,6,130,1,"px",v=>o.HaloRadius=v,reset:Defaults.HaloRadius);
                    Range("辉光宽度",o.HaloGlow,0,48,1,"px",v=>o.HaloGlow=v,reset:Defaults.HaloGlow);
                    Divider();
                    Toggle("连按两次 Ctrl 定位指针",o.Locator,v=>o.Locator=v);
                    Range("定位半径",o.LocateRadius,32,240,2,"px",v=>o.LocateRadius=v,reset:Defaults.LocateRadius);
                    Range("定位时长",o.LocateMs,200,1500,10,"ms",v=>o.LocateMs=v,reset:Defaults.LocateMs);
                    break;
                case 5:UpdateOptions();break;
                default:
                    Shortcuts(LayoutPage,SmartPage,DisplayPage);
                    Shortcuts(KeyPage,SpeedPage,ThemePage);
                    var extras=Ui.Grid("34","*,8,*,8,1.15*");
                    extras.Put(Ui.Button("场景与应用",()=>OpenPreferences(0)));
                    extras.Put(Ui.Button("快捷键",()=>OpenPreferences(2)),0,2);
                    extras.Put(Ui.Button("识别与性能",()=>OpenPreferences(3)),0,4);
                    Add(extras.Gap(0,1,0,6));
                    Toggle("启用桌面光效",!o.EffectsMuted,v=>o.EffectsMuted=!v,"统一控制拖尾、点击、按键反馈和光晕，保留各自的设置。");
                    Toggle("开机自启动",Store.AutoStart,v=>{Store.AutoStart=v;Info(v?"已开启自启动，登录 Windows 后在托盘运行":"已关闭开机自启动");},"开启后随登录在系统托盘启动。移动程序后请重新启用此项。",false,!session.PreviewOnly);
                    Toggle("关闭窗口时收至托盘",o.CloseToTray,v=>o.CloseToTray=v);
                    Toggle("全屏时暂停光效",o.FullScreen,v=>o.FullScreen=v);
                    Toggle("跟随 Windows 减少动画",o.Reduce,v=>o.Reduce=v,"系统关闭动画时暂停光效，改用静态指针。");
                    Toggle("节能模式",o.Economy,v=>o.Economy=v,"降低拖尾、波纹和光晕的绘制频率。");
                    Divider(true);
                    Section("排除应用","选择程序",PickExcluded);
                    var box=new TextBox {Text=o.Exclusions,AcceptsReturn=true,Height=58,MaxLength=3000,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=12.5};
                    box.Name("排除应用列表");
                    box.TextChanged+=(sender,e)=>{o.Exclusions=box.Text;session.Edited(false,box);};
                    Add(box);
                    TipText("进程名用逗号或换行分隔。前台时还原指针并暂停光效。");
                    Divider(true);
                    Add(Ui.Pair(Ui.Text("配置与导出",14,Ui.Fg,true),Ui.Text("微光  "+Release.Current+"   ·   Windows 10 / 11",11.5,Ui.Dim),27).Gap(0,0,0,7));
                    var tools=Ui.Grid("34","*,8,*,8,1.2*");
                    var load=Ui.Button("导入配置",Import);var save=Ui.Button("导出配置",ExportSettings);var pointers=Ui.Button("导出指针",ExportCursors);
                    Ui.Tip(load,"从微光 JSON 文件载入整套设置，开机启动偏好保持不变。");
                    Ui.Tip(save,"导出所有场景、应用规则和快捷键设置。");
                    Ui.Tip(pointers,"导出当前外形的中文、英文、大写三套颜色和动画文件。");
                    tools.Put(load);tools.Put(save,0,2);tools.Put(pointers,0,4);Add(tools);
                    break;
            }
            ShowUpdateStatus();
            scroll.ScrollToVerticalOffset(y);
        }
        void PickExcluded()
        {
            var dialog=new OpenFileDialog {Title="选择要排除的应用",Filter="应用程序 (*.exe)|*.exe",Multiselect=true};
            if(dialog.ShowDialog(this)!=true)return;
            foreach(var path in dialog.FileNames){
                string name=System.IO.Path.GetFileNameWithoutExtension(path);
                if(S.Excluded(name))continue;
                S.Exclusions=S.Exclusions.Trim();
                if(S.Exclusions.Length>0)S.Exclusions+=Environment.NewLine;
                S.Exclusions+=name+".exe";
            }
            Changed();BuildOptions(true);
        }
        void Warn(string text){MessageBox.Show(this,text,"微光",MessageBoxButton.OK,MessageBoxImage.Warning);}
        void Import()
        {
            var dialog=new OpenFileDialog{Title="导入微光配置",Filter="微光设置 (*.json)|*.json"};
            if(File.Exists(Store.BeforeUpgrade))dialog.InitialDirectory=Store.Root;
            if(dialog.ShowDialog(this)!=true)return;
            try {session.Replace(Store.Read(dialog.FileName));Info("配置已导入");}
            catch(Exception ex){Warn("无法导入配置。\n"+ex.Message);}
        }
        void ExportSettings()
        {
            var dialog=new SaveFileDialog{Title="导出微光配置",Filter="微光设置 (*.json)|*.json",FileName="微光设置.json"};
            if(dialog.ShowDialog(this)!=true)return;
            try {Store.Save(S,dialog.FileName);Info("已导出设置");}catch(Exception ex){Warn(ex.Message);}
        }
        bool exporting;
        void ExportCursors()
        {
            if(exporting){Info("正在生成指针包…");return;}
            var dialog=new SaveFileDialog{Title="导出静态与动画指针",Filter="指针包 (*.zip)|*.zip",FileName="微光-"+Names.Shape[S.Shape]+".zip"};
            if(dialog.ShowDialog(this)!=true)return;
            string dest=dialog.FileName;
            var opts=S.Clone();exporting=true;Info("正在生成三套指针…");
            var thread=new Thread(()=>{
                string error=null;
                try{CursorExport.Write(opts,dest);}catch(Exception ex){error=ex.Message;}
                if(!session.Closing)Dispatcher.BeginInvoke(new Action(()=>{
                    exporting=false;
                    if(error!=null)Warn(error);else Info("指针包已导出");
                }));
            });
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
        }
    }

    internal static class CursorExport
    {
        internal static void Write(Options opts,string dest)
        {
            string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var fs=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))
                using(var zip=new ZipArchive(fs,ZipArchiveMode.Create)){
                    foreach(var mode in new[]{Mode.Chinese,Mode.English,Mode.Caps}){
                        foreach(Role role in Roles.SystemRoles){
                            var a=opts.Resolve(role).Create(role,opts.Accent(mode));
                            var data=a.Animation??a.Still;
                            string name=Names.Input[(int)mode]+"/"+((int)role+1).ToString("00")+"-"+Roles.Name[(int)role]+(a.IsAnimated?".ani":".cur");
                            using(var stream=zip.CreateEntry(name,CompressionLevel.Optimal).Open())stream.Write(data,0,data.Length);
                        }
                    }
                }
                if(File.Exists(dest))File.Replace(tmp,dest,null,true);
                else File.Move(tmp,dest);
            } finally {if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
