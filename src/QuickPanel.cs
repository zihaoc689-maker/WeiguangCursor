using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using WF=System.Windows.Forms;

namespace Glow
{
    internal sealed class QuickPanel:Window
    {
        readonly Session session;
        internal QuickPanel(Session runtime,bool preview=false)
        {
            session=runtime;Title="微光 · 快捷面板";Ui.PrepareWindow(this,false);
            ShowInTaskbar=false;Topmost=!preview;Width=runtime.S.PanelWidth;
            SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.Manual;
            if(!preview){
                Deactivated+=(s,e)=>{if(IsVisible)Close();};
                ContentRendered+=(s,e)=>Place();
                PointAtCursor();
            }
            KeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
            Build();
        }
        void PointAtCursor()
        {
            var p=WF.Cursor.Position;float scale=Native.MonitorScale(new Native.Pt(p.X,p.Y));
            Left=p.X/scale-Width+20;Top=p.Y/scale-370;
        }
        void Place()
        {
            if(!IsVisible)return;
            var p=WF.Cursor.Position;var r=WF.Screen.FromPoint(p).WorkingArea;
            var dpi=VisualTreeHelper.GetDpi(this);
            int w=(int)Math.Ceiling(ActualWidth*dpi.DpiScaleX),h=(int)Math.Ceiling(ActualHeight*dpi.DpiScaleY);
            int x=Math.Max(r.Left+6,Math.Min(r.Right-w-6,p.X-w+35));
            int y=Math.Max(r.Top+6,Math.Min(r.Bottom-h-6,p.Y-h-12));
            Native.SetWindowPos(new System.Windows.Interop.WindowInteropHelper(this).Handle,IntPtr.Zero,x,y,0,0,0x15);
        }
        void Action(Action action){action();Build();}
        Button Pick(string text,bool on,Action act)
        {
            var button=Ui.Button(text,()=>Action(act),true);
            button.Padding=new Thickness(1,2,1,2);button.FontSize=12.5;
            Ui.Selected(button,on,true);return button.Gap(2,2,2,2);
        }
        void Build()
        {
            var live=session.Live??session.S;
            var title=Ui.Row(Ui.Logo(),Ui.Text("微光",17,Ui.Fg,true).Gap(9),Ui.Text(Names.Input[(int)session.Current],12,Ui.Dim).Gap(8));
            var more=Ui.Button("打开设置",()=>{Close();session.Show();},true);
            more.Foreground=Ui.B(Ui.Green);more.Height=32;more.FontSize=12.5;
            var outer=Ui.Col(Ui.Pair(title,more).Gap(0,0,0,11));
            var modes=new Segments(new[]{"自动","中文","英文","大写"},live.FixedMode,
                i=>Action(()=>session.ChangeActive(v=>v.FixedMode=i)),34,12.5,true);
            outer.Children.Add(modes);
            var row=new UniformGrid{Columns=4,Rows=2,Height=80};
            for(int j=0;j<8;j++){
                int n=j;row.Children.Add(Pick(Names.Shape[j],live.Shape==n,()=>session.ChangeActive(v=>v.Shape=n)));
            }
            outer.Children.Add(row.Gap(-2,9,-2,6));outer.Children.Add(Ui.Line());
            var scenes=new UniformGrid{Columns=3};
            foreach(var profile in session.S.Profiles){
                var b=Pick(profile.Name,live.Selected==profile.Id,()=>session.ChooseScene(profile.Id));b.Height=31;
                var label=Ui.Text(profile.Name,12.5,live.Selected==profile.Id?Ui.Green:Ui.Fg);
                label.TextTrimming=TextTrimming.CharacterEllipsis;b.Content=label;Ui.Tip(b,profile.Name);scenes.Children.Add(b);
            }
            outer.Children.Add(new ScrollViewer{Content=scenes,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=108}.Gap(-2,6,-2,6));
            outer.Children.Add(Ui.Line());
            var controls=new UniformGrid{Columns=3,Rows=1,Height=42};
            controls.Children.Add(Pick("拖尾",live.Trail,()=>session.ChangeActive(v=>v.Trail=!v.Trail)));
            controls.Children.Add(Pick("点击",live.Click,()=>session.ChangeActive(v=>v.Click=!v.Click)));
            controls.Children.Add(Pick("演示",live.Present,()=>session.ChangeActive(v=>v.Present=!v.Present)));
            outer.Children.Add(controls.Gap(-2,5,-2,6));
            var power=Ui.Button(session.Enabled?"暂停并还原":"启用微光",()=>Action(()=>session.Enable(!session.Enabled)));
            power.Height=34;power.IsEnabled=!session.PreviewOnly;outer.Children.Add(power);
            Content=Ui.Box(outer,Ui.Card,Ui.Border,10,14);
        }
    }
}
