using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        static readonly Options Defaults=new Options();
        TextBlock mixSummary;
        static string MixCaption(CursorSpec spec)
        {
            return Names.Shape[spec.Family]+"  ·  "+spec.Size+" px"+(spec.Animated?"  ·  "+spec.Period+" ms":"");
        }
        void MixSettings()
        {
            var role=Roles.Visible[chosenRole];
            var v=S.Slot(role)??new RoleStyle();
            RoleStyle Edit(){return S.Slot(role,true);}
            void Rerender(){Changed();BuildOptions(true);}
            ToggleReset("启用指针混搭",S.Mixed,x=>S.Mixed=x,"全部跟随",()=>{
                S.Mix=null;S.Mixed=false;Rerender();Info("已清除混搭，可撤销");
            },"每个状态都可保留不同的外形、大小与动画。",true);
            var spec=S.Resolve(role);
            var icon=Ui.Picture(42);icon.Source=Art.Raster(spec.Family,role,S.Accent(Stage.Input),96,.24);
            var desc=Ui.Col(Ui.Text(Roles.Name[(int)role],14,Ui.Fg,true),
                mixSummary=Ui.Text(MixCaption(spec),12,Ui.Dim).Gap(0,5));
            var reset=Ui.Button("还原此项",()=>{if(S.Mix!=null)S.Mix[(int)role]=null;Rerender();},true);
            reset.FontSize=12;
            Add(Ui.Box(Ui.Pair(Ui.Row(icon,desc.Gap(11)),reset),Ui.Dark,null,10,10).Gap(0,5,0,7));
            Toggle("使用独立设置",v.Enabled&&S.Slot(role)!=null,x=>{Edit().Enabled=x;if(x)S.Mixed=true;},"关闭后保留当前状态的混搭参数。",true);
            Add(Cards());
            void Set(Action<RoleStyle> edit)
            {
                S.Mixed=true;var m=Edit();m.Enabled=true;edit(m);
            }
            var inherit=Ui.Button("外形跟随整套",()=>{Set(m=>m.Family=-1);Rerender();});
            inherit.Height=32;Ui.Selected(inherit,v.Family<0,true);Add(inherit.Gap(0,4,0,4));
            Toggle("单独指定大小",v.Pixels>0,x=>Set(m=>m.Pixels=x?S.Size:0),"",true);
            Range("指针大小",v.Pixels>0?v.Pixels:S.Size,16,96,1,"px",x=>Set(m=>m.Pixels=x),false,v.Pixels>0,true,32);
            if(Roles.Frames(role,true)>1){
                Choices("动画",new[]{"跟随","静态","动态"},v.Motion,x=>{Set(m=>m.Motion=x);BuildOptions(true);});
                Toggle("单独指定周期",v.Period>0,x=>Set(m=>m.Period=x?S.Cycle:0),"",true);
                Range("动画周期",v.Period>0?v.Period:S.Cycle,400,2400,20,"ms",x=>Set(m=>m.Period=x),false,v.Period>0,true,900);
            }else TipText("此状态为静态指针。忙碌、后台工作、链接、移动和帮助可以调整动画。");
            Divider(true);Toggle("外形页同步预览状态",S.SyncGallery,x=>S.SyncGallery=x);
            Add(Ui.Button("导出当前混搭指针包",ExportCursors).Gap(0,6));
        }
        void PanSettings()
        {
            var o=S;
            if(panPart==0){
                DescriptionToggle("浏览器免扩展滚动","让微光接管可滚动网页的中键操作。",o.BrowserPan,v=>o.BrowserPan=v,true);
                if(o.BrowserPan){
                    Add(Ui.Line().Gap(0,7,0,4));
                    var first=Toggle("Chrome",o.PanChrome,v=>o.PanChrome=v,"仅当前台窗口是 Chrome 时使用。",true);
                    var second=Toggle("Edge",o.PanEdge,v=>o.PanEdge=v,"仅当前台窗口是 Edge 时使用。",true);
                    group.Children.Remove(first);group.Children.Remove(second);
                    var apps=Ui.Grid("43","*,30,*");apps.Put(first);apps.Put(second,0,2);Add(apps);
                    if(!o.PanChrome&&!o.PanEdge)TipText("请至少开启一款浏览器。");
                    Toggle("普通正文也可触发",o.PanText,v=>o.PanText=v,"关闭后，仅在普通箭头区域尝试接管。");
                    Range("滚动速度",o.PanSpeed,10,260,5,"%",v=>o.PanSpeed=v,reset:Defaults.PanSpeed);
                    if(o.EffectsMuted)TipText("桌面光效已关闭。在「通用设置」中开启后生效。");
                    else if(session.MotionOff)TipText("已跟随系统减少动画，桌面滚动暂时停用。");
                    else TipText("在网页空白处稍停，按中键后移动鼠标。单击、滚轮或 Esc 可退出。");
                }else TipText("支持 Chrome 和 Edge。链接、输入框和标签栏保留原有操作。");
                Divider();Section("操作方式");
                Choices("触发方式",new[]{"智能识别","按住","点按"},o.PanMode,x=>{o.PanMode=x;BuildOptions(true);});
                TipText(o.PanMode==1?"按住中键并移动，松开结束。":o.PanMode==2?"轻按中键开始滚动，再按一次结束。":"轻按后可松手滚动。按住并移开时，松手即结束。");
                Toggle("识别横向滚动",o.PanHorizontal,v=>o.PanHorizontal=v);
                Range("静止区",o.PanDeadzone,4,40,1,"px",v=>o.PanDeadzone=v,reset:Defaults.PanDeadzone);
                return;
            }
            if(panPart==1){
                Toggle("外形跟随整套",o.PanFamily<0,x=>o.PanFamily=x?-1:o.Shape,"点击下方外形可单独指定中键样式。",true);
                Add(Cards());
                Follow("中键",o.PanFollow,v=>o.PanFollow=v,o.PanColor,v=>o.PanColor=v);
                Divider();
                Section("大小与动画");
                Range("标记大小",o.PanSize,24,96,1,"px",v=>o.PanSize=v,reset:Defaults.PanSize);
                Range("亮度",o.PanPower,5,100,1,"%",v=>o.PanPower=v,reset:Defaults.PanPower);
                Toggle("呼吸动画",o.PanAnimated,v=>o.PanAnimated=v,"",true);
                if(o.PanAnimated)Range("呼吸周期",o.PanPeriod,350,2800,10,"ms",v=>o.PanPeriod=v,reset:Defaults.PanPeriod);
                return;
            }
            DescriptionToggle("桌面中键标记","在其他应用中显示辅助标记，滚动仍由应用处理。应用自绘的图标可能同时出现。",o.PanMark,v=>o.PanMark=v);
            Divider();Section("网页识别");
            TipText("免扩展滚动仅在选中的浏览器处于前台时判断控件类型及可滚动方向，不读取网页正文。");
            TipText("页面未就绪、无法识别或程序已排除时，保留原操作。特殊容器和受保护页面可能不适用。");
            Divider();Section("旧版网页扩展","导出扩展",ExportScroll);
            TipText("使用免扩展滚动时，请停用旧扩展并刷新页面。只有需要单独适配的网页才需考虑扩展。");
            if(!o.BrowserPan)Range("扩展速度",o.PanSpeed,10,260,5,"%",v=>o.PanSpeed=v,reset:Defaults.PanSpeed);
        }
        void ExportScroll()
        {
            var dlg=new SaveFileDialog{FileName="微光-中键滚动.zip",Title="导出网页中键扩展",Filter="扩展压缩包 (*.zip)|*.zip"};
            if(dlg.ShowDialog(this)!=true)return;
            try{ScrollPackage.Export(dlg.FileName,S,Stage.Input);Info("已导出扩展 · 解压后请阅读使用说明");}
            catch(Exception ex){Warn(ex.Message);}
        }
        void ThemeSettings()
        {
            TipText("选择主题后会新建场景，原场景保留。也可以把当前外观、混搭和光效另存为主题。");
            for(int j=0;j<Themes.Names.Length;j++){
                int index=j;var look=Themes.Get(index);var pic=Ui.Picture(36);
                pic.Source=Art.Raster(look.Shape,Role.Arrow,look.English,80);
                var colors=new StackPanel{Orientation=Orientation.Horizontal};
                foreach(var hex in new[]{look.Chinese,look.English,look.Caps}){
                    var dot=Ui.Dot(11,hex);dot.Fill=Ui.Raw(hex);colors.Children.Add(dot.Gap(5));
                }
                var label=Ui.Col(Ui.Text(Themes.Names[index],13.5,Ui.Fg,true),Ui.Text(Themes.Notes[index],11.5,Ui.Dim).Gap(0,3));
                var item=Ui.Button(Ui.Pair(Ui.Row(pic,label.Gap(10)),colors),()=>ApplyTheme(Themes.Names[index],look));
                item.HorizontalContentAlignment=HorizontalAlignment.Stretch;item.Name(Themes.Names[index]+" · 新建场景");
                Add(item.Gap(0,4,0,2));
            }
            Divider(true);Section("我的主题","管理场景",()=>OpenPreferences(0));
            var title=new TextBox{Text=S.SceneName()+" 副本",MaxLength=20,Height=33,VerticalContentAlignment=VerticalAlignment.Center};
            title.Name("主题名称");
            Add(Ui.Pair(title,Ui.Button("另存为场景",()=>ApplyTheme(title.Text,S)).Gap(8)).Gap(0,0,0,8));
            var buttons=new UniformGrid{Columns=2,Rows=1,Height=35};
            buttons.Children.Add(Ui.Button("导入主题",()=>{
                var dialog=new OpenFileDialog{Title="导入主题",Filter="微光主题 (*.json)|*.json"};
                if(dialog.ShowDialog(this)!=true)return;
                try{var item=Themes.Read(dialog.FileName);ApplyTheme(item.Name,item.Values);}catch(Exception ex){Warn(ex.Message);}
            }).Gap(0,0,4));
            buttons.Children.Add(Ui.Button("导出当前主题",()=>{
                var dialog=new SaveFileDialog{Title="导出当前主题",FileName="微光主题.json",Filter="微光主题 (*.json)|*.json"};
                if(dialog.ShowDialog(this)!=true)return;
                try{File.WriteAllText(dialog.FileName,Themes.Text(S.SceneName(),S),new UTF8Encoding(false));Info("已导出当前主题");}
                catch(Exception ex){Warn(ex.Message);}
            }).Gap(4));
            Add(buttons);TipText("主题文件只包含名称、外观与光效，不含应用规则、快捷键或其他场景。");
        }
        void ApplyTheme(string name,Look look)
        {
            var copy=Themes.Apply(S,name,look);
            if(copy==null){Warn("场景数量已达上限，请先整理已有场景。");return;}
            session.ChooseScene(copy.Id);Info("已新建场景「"+copy.Name+"」 · 可撤销");
        }
    }
}
