using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Win32;

namespace Glow
{
    internal sealed partial class PreferencesWindow
    {
        string pendingName="",pendingTarget="";
        Button TargetChoice(string selected,string label,Action<string> set)
        {
            var text=Ui.Text(S.FindProfile(selected)?.Name??S.SceneName(),13);
            text.TextTrimming=TextTrimming.CharacterEllipsis;
            var choice=Ui.Button(Ui.Pair(text,Ui.Glyph("M6 9L12 15L18 9",15,Ui.Dim))).Name(label);
            choice.Height=34;choice.Width=143;choice.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            choice.Padding=new Thickness(11,1,8,2);
            choice.Click+=(s,e)=>{
                var popup=new Popup{PlacementTarget=choice,Placement=PlacementMode.Bottom,StaysOpen=false,
                    AllowsTransparency=true,VerticalOffset=4};
                var list=Ui.Col();
                foreach(var p in S.Profiles){
                    var title=Ui.Text(p.Name,13,p.Id==selected?Ui.Green:Ui.Fg);
                    title.TextTrimming=TextTrimming.CharacterEllipsis;
                    var b=Ui.Button(title,()=>{
                        popup.IsOpen=false;selected=p.Id;text.Text=p.Name;set(p.Id);
                    },true).Name("绑定场景 · "+p.Name);
                    b.Height=33;b.HorizontalContentAlignment=HorizontalAlignment.Left;
                    Ui.Selected(b,p.Id==selected,true);list.Children.Add(b);
                }
                var sc=new ScrollViewer{Content=list,MaxHeight=251,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
                var card=Ui.Box(sc,"#162131","#35475B",9,5);card.Width=188;popup.Child=card;
                popup.Opened+=(a,b)=>{if(list.Children.Count>0)((Button)list.Children[0]).Focus();};
                popup.PreviewKeyDown+=(a,b)=>{if(b.Key==Key.Escape){b.Handled=true;popup.IsOpen=false;}};
                popup.IsOpen=true;
            };
            return choice;
        }
        void Applications()
        {
            Add(Card(Switch("按前台应用自动切换场景",S.AutoRules,v=>S.AutoRules=v,true),
                Hint("离开应用后回到手动选择的场景。「通用」中的排除应用始终优先。")));
            if(S.FindProfile(pendingTarget)==null)pendingTarget=S.Selected;
            var exe=Entry("应用进程名",300);
            exe.Text=pendingName;
            exe.TextChanged+=(s,e)=>pendingName=exe.Text;
            var file=Ui.Button("选择程序",()=>{
                var dialog=new OpenFileDialog{Title="选择应用程序",Filter="应用程序 (*.exe)|*.exe"};
                if(dialog.ShowDialog(this)==true)exe.Text=AppRule.Key(dialog.FileName)+".exe";
            });
            var target=TargetChoice(pendingTarget,"应用目标场景",v=>pendingTarget=v);
            var save=Ui.Primary("保存规则",()=>{
                string app=AppRule.Key(exe.Text);
                if(String.IsNullOrWhiteSpace(app)||app=="."||app==".."){Say("请选择程序或输入有效的进程名。",true);return;}
                var rule=S.Rules.Find(r=>r.App.Equals(app,StringComparison.OrdinalIgnoreCase));
                if(rule==null){
                    if(S.Rules.Count>=Options.MaxRules){Say("应用规则已达上限。",true);return;}
                    rule=new AppRule{App=app};S.Rules.Add(rule);
                }
                rule.Target=pendingTarget;rule.Enabled=true;
                pendingName="";Commit(true);
                if(S.Excluded(app))Say("此应用在排除列表内，移出列表后规则才会生效。",true);
                else Say(S.AutoRules?"已保存 "+app+".exe 的规则。":"规则已保存，开启上方总开关后生效。");
            });
            exe.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.Handled=true;}};
            var controls=Ui.Grid("35","*,8,a,12,a,8,a");
            controls.Put(exe);controls.Put(file,0,2);controls.Put(target,0,4);controls.Put(save,0,6);
            var running=Ui.Button("从运行中选择",null,true);running.Height=30;running.FontSize=12.5;
            running.Click+=(s,e)=>RunningApps.Popup(running,app=>exe.Text=app+".exe");
            Add(Ui.Pair(Ui.Text("应用进程名",13.5,Ui.Fg,true),running).Gap(1,12,0,5));
            Add(controls);
            Add(Hint("可直接输入进程名，例如 notepad.exe。重复保存同名程序会更新它的场景。").Gap(1,7,0,14));
            if(S.Rules.Count==0){
                var empty=Ui.Col(Ui.Glyph("M3 4H21V17H3Z M3 8H21 M9 20H15 M12 17V20",31,Ui.Dim,1.35),
                    Ui.Text("尚未添加应用规则",14,Ui.Dim).Gap(0,10));
                empty.HorizontalAlignment=HorizontalAlignment.Center;
                Add(Ui.Box(empty,Ui.Card,Ui.Border,12,30));return;
            }
            Add(Ui.Pair(Ui.Text("已添加的应用",13.5,Ui.Fg,true),Ui.Text(S.Rules.Count+" 条",12,Ui.Dim)).Gap(1,0,0,9));
            var rows=Ui.Col();
            foreach(var r in S.Rules){
                if(rows.Children.Count>0)rows.Children.Add(Ui.Line());
                string name=r.App+".exe";
                var title=Ui.Text(name,13.5);title.TextTrimming=TextTrimming.CharacterEllipsis;Ui.Tip(title,name);
                bool exclude=S.Excluded(r.App);
                var state=Ui.Text(exclude?"已排除":!r.Enabled?"已关闭":S.AutoRules?"已启用":"待启用",12,exclude?"#FFAB94":S.AutoRules&&r.Enabled?Ui.Green:Ui.Dim);
                var enabled=Switch("",r.Enabled,v=>r.Enabled=v,true).Name("启用规则 · "+name);
                var choose=TargetChoice(r.Target,"切换规则 · "+name,id=>{r.Target=id;Commit();Say("已更新 "+name+" 的场景。");});
                var remove=Ui.Button(Ui.Glyph("M5 5L19 19M19 5L5 19",15,Ui.Dim),()=>{
                    S.Rules.Remove(r);Commit(true);Say("已移除 "+name+" 的规则。");
                },true).Name("删除规则 · "+name);
                Ui.Tip(remove,"移除规则");remove.Padding=new Thickness(6);remove.Height=31;
                var line=Ui.Grid("52","*,65,a,63,30");
                line.Put(title.Gap(0,0,9));line.Put(state,0,1);line.Put(choose,0,2);line.Put(enabled.Gap(8,0,11),0,3);
                line.Put(remove,0,4);rows.Children.Add(line);
            }
            Add(Card(rows));
        }
    }
}
