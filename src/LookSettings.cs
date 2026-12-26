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
            TipText("在左下方选择状态，点顶部任一外形可直接指定款式。");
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
            Divider(true);Toggle("其他页面同步八款预览",S.SyncGallery,x=>S.SyncGallery=x);
            Add(Ui.Button("导出当前混搭指针包",ExportCursors).Gap(0,6));
        }
        void PanSettings()
        {
            var o=S;
            ToggleReset("桌面中键标记",o.PanMark,x=>o.PanMark=x,"导出扩展",ExportScroll,"不拦截原应用的鼠标操作。");
            TipText("中键启动自动滚动后，移开指针查看方向。顶部八款可单独选择，左侧试用区可直接按中键。");
            Choices("触发方式",new[]{"智能识别","按住","点按"},o.PanMode,x=>{o.PanMode=x;BuildOptions(true);});
            if(o.PanMode==0)TipText("识别到应用自有光标时显示，原图标可能仍可见。需要完整替换网页标记时，请使用下方扩展。");
            else TipText(o.PanMode==1?"按住中键显示，松开即隐藏。":"再次点击、滚轮或 Esc 结束。桌面仅增加标记，不代替应用滚动。");
            Toggle("外形跟随整套",o.PanFamily<0,x=>o.PanFamily=x?-1:o.Shape,"",true);
            Follow("中键",o.PanFollow,v=>o.PanFollow=v,o.PanColor,v=>o.PanColor=v);
            Range("标记大小",o.PanSize,24,96,1,"px",v=>o.PanSize=v,reset:Defaults.PanSize);
            Range("亮度",o.PanPower,5,100,1,"%",v=>o.PanPower=v,reset:Defaults.PanPower);
            Range("静止区",o.PanDeadzone,4,40,1,"px",v=>o.PanDeadzone=v,reset:Defaults.PanDeadzone);
            Toggle("识别横向滚动",o.PanHorizontal,v=>o.PanHorizontal=v);
            Toggle("呼吸动画",o.PanAnimated,v=>o.PanAnimated=v,"",true);
            Range("呼吸周期",o.PanPeriod,350,2800,10,"ms",v=>o.PanPeriod=v,false,o.PanAnimated,reset:Defaults.PanPeriod);
            Divider();Section("Chrome / Edge 扩展");
            Range("网页速度",o.PanSpeed,10,260,5,"%",v=>o.PanSpeed=v,reset:Defaults.PanSpeed);
            TipText("扩展可独立使用，采用当前预览色。解压后到浏览器扩展页开启开发者模式，加载解压缩的扩展，再刷新网页。安装后可在扩展中调整。");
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
