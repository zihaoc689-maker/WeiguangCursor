using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Glow
{
    internal sealed partial class PreferencesWindow:Window
    {
        internal const string Layers="M12 3L22 8L12 13L2 8Z M2 12L12 17L22 12 M2 16L12 21L22 16";
        static readonly string[] Pages={"场景预设","应用规则","快捷键","输入识别","性能"};
        static readonly string[] Icons={
            "M3 11L12 3L21 11 M5 10V21H10V15H14V21H19V10",
            "M3 7H21V20H3Z M8 7V4H16V7 M3 12Q12 16 21 12 M12 12V15",
            "M7 6L1 12L7 18 M17 6L23 12L17 18 M14 3L10 21",
            "M5 7Q12 5 19 7Q22 9 22 17Q21 21 16 16H8Q3 21 2 17Q2 10 5 7Z M5.8 11.5H10 M7.9 9.4V13.6 M16 10H16.3 M18.3 12H18.6",
            "M3 4H21V16H3Z M12 16V21 M8 21H16 M10 8L15 10L10 12Z",
            "M12 7Q7 3 2 5V19Q7 17 12 21Q17 17 22 19V5Q17 3 12 7V21",
            Layers
        };
        readonly Session session;
        Options S {get{return session.S;}}
        readonly StackPanel body=new StackPanel();
        readonly ScrollViewer scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly TextBlock status=Ui.Text("",12.5,Ui.Dim);
        readonly TextBlock current=Ui.Text("",12.5,Ui.Dim);
        readonly Segments tabs;
        int page;
        string BaseStatus {get{return session.PreviewOnly?"离线预览 · 关闭程序后不保存":"设置自动保存到本机";}}
        internal PreferencesWindow(Session owner,int index)
        {
            session=owner;page=Options.Bound(index,0,Pages.Length-1);
            Title="微光 · 场景与偏好";Ui.PrepareWindow(this);ShowInTaskbar=false;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            var area=SystemParameters.WorkArea;
            Width=Math.Min(754,area.Width-24);Height=Math.Min(618,area.Height-24);
            MinWidth=Math.Min(633,area.Width-20);MinHeight=Math.Min(440,area.Height-20);
            var root=Ui.Grid("62,39,14,*,60","*");root.Margin=new Thickness(22,0,22,0);
            current.MaxWidth=196;current.TextTrimming=TextTrimming.CharacterEllipsis;
            var header=Ui.Row(Ui.Glyph(Layers,23,Ui.Green,1.85),Ui.Text("场景与偏好",18,Ui.Fg,true).Gap(10),current.Gap(16));
            var drag=new Grid{Background=Brushes.Transparent};drag.Children.Add(header);Ui.Dragger(drag,this,true);
            var close=Ui.Button(Ui.Glyph("M5 5L19 19M19 5L5 19",16),Close,true).Name("关闭偏好设置");
            close.Width=34;close.Height=34;close.Padding=new Thickness(6);
            root.Put(Ui.Pair(drag,close));
            tabs=new Segments(Pages,page,k=>{page=k;Draw();},39,13.5,true);
            tabs.Background=Ui.B("#121E2D");root.Put(tabs,1);
            scroll.Content=body;scroll.Margin=new Thickness(0,0,-10,0);
            body.Margin=new Thickness(0,0,10,0);root.Put(scroll,3);
            var done=Ui.Primary("完成",Close);done.Height=34;done.Width=88;
            status.TextTrimming=TextTrimming.CharacterEllipsis;
            root.Put(Ui.Pair(status.Gap(1,0,8),done),4);
            Content=Ui.Box(root,Ui.Bg,Ui.Border,0);
            SizeChanged+=(s,e)=>{
                double k=Math.Min(1,Math.Min(e.NewSize.Width/675,e.NewSize.Height/482));
                root.LayoutTransform=k<.999?new ScaleTransform(Math.Max(.55,k),Math.Max(.55,k)):Transform.Identity;
            };
            PreviewKeyDown+=Record;
            Deactivated+=(s,e)=>EndCapture();
            Closed+=(s,e)=>EndCapture();
            Draw();
        }
        internal void Sync(){if(IsVisible)Draw(true);}
        void Say(string value=null,bool problem=false)
        {
            status.Text=value??BaseStatus;status.ToolTip=status.Text;
            status.Foreground=Ui.B(problem?"#FFAB94":value==null?Ui.Dim:Ui.Green);
        }
        void Draw(bool keep=false)
        {
            EndCapture();
            double y=keep?scroll.VerticalOffset:0;
            current.Text="当前场景  ·  "+S.SceneName();current.ToolTip=current.Text;
            body.Children.Clear();Say();
            switch(page){
                case 0:Profiles();break;
                case 1:Applications();break;
                case 2:Keys();break;
                case 3:InputOptions();break;
                default:Performance();break;
            }
            scroll.ScrollToVerticalOffset(y);
        }
        void Commit(bool refresh=false)
        {
            session.Edited();
            if(refresh)Draw(true);
        }
        void Add(UIElement el){body.Children.Add(el);}
        TextBlock Hint(string message)
        {
            var t=Ui.Text(message,12.5,Ui.Dim,false,true);t.LineHeight=20;return t;
        }
        static Border Card(params UIElement[] items)
        {
            var box=Ui.Box(Ui.Col(items),Ui.Card,Ui.Border,12);
            box.Padding=new Thickness(17,11,17,12);return box;
        }
        CheckBox Switch(string title,bool value,Action<bool> set,bool rebuild=false)
        {
            var b=new CheckBox{Content=title,IsChecked=value,MinHeight=35};
            b.Name(title);b.Click+=(s,e)=>{set(b.IsChecked==true);Commit(rebuild);};return b;
        }
        static TextBox Entry(string label,int max)
        {
            return new TextBox{Height=34,MaxLength=max,VerticalContentAlignment=VerticalAlignment.Center,
                Padding=new Thickness(10,1,10,2)}.Name(label);
        }
        Grid Range(string label,int value,int min,int max,int step,string unit,Action<int> set,bool enabled=true)
        {
            var g=Ui.Grid("40","122,*,55,40");
            g.Put(Ui.Text(label));
            var slider=new Slider{Minimum=min,Maximum=max,Value=value,SmallChange=step,LargeChange=step*5,
                TickFrequency=step,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center}.Name(label);
            g.Put(slider.Gap(2,0,15),0,1);
            var box=Entry(label+"数值",5);box.Height=28;box.Text=value.ToString();
            box.TextAlignment=TextAlignment.Center;box.Padding=new Thickness(1);box.FontFamily=Ui.Mono;
            Ui.Tip(box,"输入 "+min+" – "+max+" "+unit+"，按 Enter 确认。");
            g.Put(box,0,2);g.Put(Ui.Text(unit,12,Ui.Dim).Gap(6),0,3);
            Action save=()=>{
                int n;
                if(Int32.TryParse(box.Text,out n)){
                    n=Options.Bound(n,min,max);
                    slider.Value=Options.Bound(min+step*(int)Math.Round((n-min)/(double)step),min,max);
                }
                box.Text=((int)slider.Value).ToString();
            };
            box.GotKeyboardFocus+=(s,e)=>box.SelectAll();
            box.LostKeyboardFocus+=(s,e)=>save();
            box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){save();slider.Focus();e.Handled=true;}};
            slider.ValueChanged+=(s,e)=>{int n=(int)Math.Round(slider.Value);box.Text=n.ToString();set(n);session.Edited(false,slider);};
            int seed=label=="帧率上限"?90:label=="空闲时长"?5:label=="检测间隔"?55:label=="切换确认时间"?35:label=="未识别时保留"?420:3500;
            var menu=new ContextMenu();var item=new MenuItem{Header="单项还原 · "+seed+" "+unit};
            item.Click+=(s,e)=>slider.Value=seed;menu.Items.Add(item);g.ContextMenu=menu;
            g.IsEnabled=enabled;g.Opacity=enabled?1:.5;return g;
        }
        void Profiles()
        {
            var list=new UniformGrid{Columns=3,Margin=new Thickness(-5,-4,-5,6)};
            foreach(var p in S.Profiles){
                bool active=S.Selected==p.Id;
                int i=Array.IndexOf(Options.Builtins,p.Id);
                string col=active?Ui.Green:"#A8BCD5";
                var title=Ui.Text(p.Name,15,active?Ui.Green:Ui.Fg,true);
                title.TextTrimming=TextTrimming.CharacterEllipsis;
                var row=Ui.Grid("25","26,*,17");
                row.Put(Ui.Glyph(Icons[i<0?6:i],18,col,1.8).Gap(0,0,8));
                row.Put(title,0,1);
                if(active)row.Put(Ui.Glyph("M4 12L10 18L20 6",16,Ui.Green,2.2),0,2);
                string note=i>=0?Options.Notes[i]:p.Values.SystemScheme?"Windows 原指针":"自定义场景";
                var explain=Ui.Text(note,12,active?"#AECFCA":Ui.Dim);
                explain.TextTrimming=TextTrimming.CharacterEllipsis;
                var content=Ui.Col(row,explain.Gap(0,5));
                var pick=Ui.Button(content,()=>{
                    session.ChooseScene(p.Id);Draw(true);Say("已切换到「"+S.SceneName()+"」。在主窗口调整此场景的外观和光效。");
                }).Name("选择场景 · "+p.Name);
                pick.Height=78;pick.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                pick.Padding=new Thickness(14,8,14,9);
                pick.Background=Ui.B(active?Ui.Active:Ui.Card);pick.BorderBrush=Ui.B(active?"#49B79F":Ui.Border);
                Ui.Tip(pick,p.Name+" · "+note);list.Children.Add(pick.Gap(5,4,5,4));
            }
            Add(list);
            var panel=Ui.Col();
            panel.Children.Add(Switch("使用 Windows 原指针",S.SystemScheme,v=>S.SystemScheme=v,true));
            if(S.SystemScheme)panel.Children.Add(Hint("本场景还原 Windows 指针，同时暂停桌面光效。切换到其他场景时自动恢复。"));
            else{
                panel.Children.Add(Switch("静止后隐藏指针",S.HideResting,v=>S.HideResting=v,true));
                if(S.HideResting){
                    panel.Children.Add(Range("静止时长",S.HideAfter,1000,20000,100,"ms",v=>S.HideAfter=v));
                    panel.Children.Add(Hint("仅隐藏普通、文本和链接指针。移动鼠标、滚动或点击即可恢复。"));
                }
            }
            Add(Card(panel));
            bool custom=!Options.Builtins.Contains(S.Selected);
            var entry=Entry("场景名称",20);
            var save=Ui.Button("另存为新场景",()=>{
                var p=S.SaveAs(entry.Text);
                if(p==null){Say("请填写 1 至 20 个字的名称，不能重复。最多保留 48 个场景。",true);return;}
                Commit(true);Say("已保存并切换到「"+p.Name+"」。");
            });
            entry.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}};
            var actions=Ui.Row(save);
            if(custom){
                var rename=Ui.Button("重命名",()=>{
                    string name=entry.Text.Trim();
                    if(name.Length==0||S.Profiles.Exists(p=>p.Id!=S.Selected&&String.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase))){
                        Say("请填写新的场景名称，不能与已有场景重复。",true);return;
                    }
                    S.FindProfile(S.Selected).Name=name;Commit(true);Say("场景已重命名");
                });
                var remove=Ui.Button("删除",()=>{
                    if(MessageBox.Show(this,"删除「"+S.SceneName()+"」及其关联的应用规则？","删除场景",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
                    S.Remove(S.Selected);Commit(true);Say("已删除场景，当前使用「日常」。");
                },true);
                remove.Foreground=Ui.B("#FFAB94");
                actions.Children.Add(rename.Gap(8));actions.Children.Add(remove.Gap(7));
            }
            var input=Ui.Grid("35","70,*,a");input.Put(Ui.Text("场景名称"));input.Put(entry.Gap(0,0,10),0,1);input.Put(actions,0,2);
            Add(input.Gap(1,14,0,8));
            Add(Hint("选择场景后，在主窗口调整外形、颜色和光效。输入新名称可复制当前配置，各场景单独保存。"));
            if(S.FindProfile(Options.DemoId)==null&&S.Profiles.Count<Options.MaxProfiles){
                var button=Ui.Button("试用动效",()=>{
                    var p=S.CreateDemo();
                    if(p==null){Say("场景已达上限。",true);return;}
                    Commit(true);Say("已创建「"+p.Name+"」，其他场景保持不变。");
                });
                Ui.Selected(button,true,true);
                var intro=Ui.Row(Ui.Glyph("M2 15C7 15 7 8 12 8S17 15 22 15 M2 20C7 20 7 13 12 13S17 20 22 20 M15 2V7 M12.5 4.5H17.5",21,Ui.Green),
                    Ui.Text("将三色流光、三键光效和按压反馈保存为独立场景",12.5,"#B8CBDB").Gap(12));
                Add(Card(Ui.Pair(intro,button,34)).Gap(0,15));
            }
        }
    }
}
