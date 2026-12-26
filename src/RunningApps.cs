using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Glow
{
    internal static class RunningApps
    {
        static IEnumerable<string> Names()
        {
            var names=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var process in Process.GetProcesses()){
                using(process){
                    try{
                        if(process.MainWindowHandle==IntPtr.Zero)continue;
                        var key=AppRule.Key(process.ProcessName+".exe");
                        if(!string.IsNullOrEmpty(key))names.Add(key);
                    }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
                }
            }
            return names;
        }
        internal static void Popup(Button button,Action<string> pick)
        {
            var popup=new Popup{PlacementTarget=button,Placement=PlacementMode.Bottom,StaysOpen=false,
                AllowsTransparency=true,VerticalOffset=4};
            var items=new StackPanel();
            foreach(var name in Names()){
                var item=Ui.Button(name+".exe",()=>{popup.IsOpen=false;pick(name);},true);
                item.HorizontalContentAlignment=HorizontalAlignment.Left;item.Height=32;
                items.Children.Add(item);
            }
            if(items.Children.Count==0)items.Children.Add(Ui.Text("没有可用的程序",12,Ui.Dim));
            var sc=new ScrollViewer{Content=items,MaxHeight=256,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            var box=Ui.Box(sc,Ui.Card,Ui.Border,9,5);box.Width=212;popup.Child=box;
            popup.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)popup.IsOpen=false;};
            popup.IsOpen=true;
        }
    }
}
