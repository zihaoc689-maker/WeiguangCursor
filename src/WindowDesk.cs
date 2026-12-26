using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Media;
using System.Windows.Input;
using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Glow
{
    internal sealed partial class WindowDesk:Window
    {
        readonly Session session;
        Options S {get{return session.S;}}
        readonly DispatcherTimer infoDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(3500)};
        readonly ScrollViewer scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly StackPanel form=new StackPanel();
        readonly TextBlock sceneTitle=Ui.Text("",13.5,Ui.Fg,true),heading=Ui.Text("",23,Ui.Fg,true),note=Ui.Text("",12.5,Ui.Dim);
        internal readonly TextBlock State=Ui.Text("",12.5,Ui.Dim);
        readonly Ellipse statusDot=Ui.Dot(7,Ui.Green);
        readonly Button power=Ui.Button("",null,true),zoom=Ui.Button("",null,true);
        readonly Grid main=Ui.Grid("*","1.39*,18,*");
        readonly Grid root=Ui.Grid("*","196,*");
        readonly StackPanel primary=new StackPanel(),secondary=new StackPanel();
        readonly Grid address=Ui.Grid("*,1","*");
        readonly StackPanel pages=new StackPanel{Orientation=Orientation.Horizontal};
        readonly Border savedIndicator=Ui.Box(null,null,null);
        readonly Grid workspace=Ui.Grid("70,42,20,*,49","*");
        FrameworkElement trial,footer,accentStrip;
        bool ready,showInfo,refreshForm,narrow;
        string lastStatus;
        int tab;
        PreferencesEditor manager;

        internal WindowDesk(Session runtime)
        {
            session=runtime;background=Ui.Light?1:0;
            Title="微光 · Windows 鼠标指针";Ui.PrepareWindow(this);
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var wa=SystemParameters.WorkArea;
            Width=Math.Min(1140,wa.Width-28);Height=Math.Min(792,wa.Height-24);
            MinWidth=Math.Min(874,wa.Width-16);MinHeight=Math.Min(598,wa.Height-12);
            root.Put(Navigation());
            workspace.Put(TopBar());workspace.Put(Subnavigation(),1);
            form.Margin=new Thickness(0,0,12,6);
            scroll.Content=form;scroll.Margin=new Thickness(0,0,-12,0);
            main.Put(scroll);trial=Trial();main.Put(trial,0,2);
            workspace.Put(main,3);footer=Footer();workspace.Put(footer,4);
            root.Put(workspace,0,1);
            Content=Ui.Box(root,Ui.Bg,Ui.Border,0);
            SizeChanged+=(sender,e)=>Fit(e.NewSize.Width,e.NewSize.Height);
            Fit(Width,Height);
            tour.Tick+=(s,e)=>SelectRole((chosenRole+1)%roleButtons.Length,false);
            infoDelay.Tick+=(s,e)=>{infoDelay.Stop();showInfo=false;UpdateStatus();};
            IsVisibleChanged+=(s,e)=>VisibilityUpdate();
            StateChanged+=(s,e)=>{SetMaximize();VisibilityUpdate();};
            Deactivated+=(s,e)=>manager?.EndCapture();
            PreviewKeyDown+=ShortcutKey;Closing+=ClosingWindow;
            DpiChanged+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{pictureKey=null;UpdateArt();}));
            ready=true;backdrop.Select(background);
            InitializeGallery();BuildOptions();UpdateStatus();UpdateArt();
        }
        void Fit(double w,double h)
        {
            double k=Math.Min(1,Math.Min((w-2)/978.0,(h-2)/692.0));
            k=Math.Max(.5,k);
            root.LayoutTransform=k<.999?new ScaleTransform(k,k):Transform.Identity;
            Stage.LayoutScale=k;
            narrow=w/k<1080;
            double gap=narrow?18:28;
            root.ColumnDefinitions[0].Width=new GridLength(narrow?174:196);
            workspace.Margin=new Thickness(gap,0,gap,0);
            workspace.MaxWidth=1150;
            workspace.RowDefinitions[0].Height=new GridLength(h/k<740?59:70);
            workspace.RowDefinitions[2].Height=new GridLength(narrow?15:20);
            workspace.RowDefinitions[4].Height=new GridLength(narrow?42:49);
            main.ColumnDefinitions[1].Width=new GridLength(narrow?14:18);
            foreach(var item in items)item.Height=h/k<752?37:42;
            if(ready){LayoutPreview();FitSummary();}
        }
        void FitSummary()
        {
            if(accentStrip!=null){
                var transform=root.LayoutTransform as ScaleTransform;
                double h=(ActualHeight>0?ActualHeight:Height)/(transform?.ScaleY??1);
                accentStrip.Visibility=(h>=765||WindowState==WindowState.Maximized)?Visibility.Visible:Visibility.Collapsed;
            }
        }
        bool Asleep {get{return !IsVisible||WindowState==WindowState.Minimized;}}
        void VisibilityUpdate()
        {
            if(Asleep){
                manager?.EndCapture();gallery.Stop();StopTour();Stage.Stop();Stage.Sleep(true);session.Previewing(false);
            }else{
                Stage.Sleep(!VisualPage);UpdateStatus();
                if(refreshForm){refreshForm=false;BuildOptions(true);}
                UpdateArt();
            }
        }
        void ClosingWindow(object sender,CancelEventArgs e)
        {
            manager?.EndCapture();
            if(session.Closing||switching){rollbackFetch?.Cancel();return;}
            if(!session.PreviewOnly&&S.CloseToTray){e.Cancel=true;session.Hide();return;}
            e.Cancel=true;
            Dispatcher.BeginInvoke(new Action(session.Shutdown));
        }
        internal void OpenPreferences(int page)
        {
            OpenDetail(page==0?ScenePage:page==1?RulesPage:page==2?HotkeyPage:page==3?KeyPage:SpeedPage);
        }
        void SetMaximize()
        {
            bool full=WindowState==WindowState.Maximized;
            string label=full?"还原窗口":"最大化";
            zoom.Content=Ui.Glyph(full?"M5 8H16V19H5Z M8 8V5H19V16H16":"M5 5H19V19H5Z",16,Ui.Dim);
            zoom.Name(label);Ui.Tip(zoom,label);
        }
        UIElement TopBar()
        {
            var title=new Grid{Background=Brushes.Transparent};
            title.Children.Add(heading);
            Ui.Dragger(title,this,true);
            var minimize=Ui.Button(Ui.Glyph("M5 12H19",17,Ui.Dim),()=>WindowState=WindowState.Minimized,true).Name("最小化");
            var close=Ui.Button(Ui.Glyph("M5 5L19 19M19 5L5 19",16,Ui.Dim),Close,true).Name("关闭窗口");
            zoom.Click+=(s,e)=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
            SetMaximize();Ui.Tip(minimize,"最小化");Ui.Tip(close,"关闭设置窗口");
            foreach(var b in new[]{minimize,zoom,close}){b.Width=34;b.Height=32;b.Padding=new Thickness(3);}
            var line=new Border{Width=1,Height=16,Background=Ui.B(Ui.Border)};
            return Ui.Pair(title,Ui.Row(Tools(),line.Gap(13,0,12),minimize,zoom,close).Gap(0,0,-8));
        }
        FrameworkElement Footer()
        {
            note.TextTrimming=TextTrimming.CharacterEllipsis;
            savedIndicator.Child=Ui.Glyph("M3.5 12.5L9 18L20 6",14,Ui.Green,2);
            var left=Ui.Grid("*","a,*");
            left.Put(savedIndicator);left.Put(note.Gap(7,0,8),0,1);
            var hide=Ui.Button(session.PreviewOnly?"关闭预览":"收至托盘",session.PreviewOnly?(Action)session.Shutdown:session.Hide,true);
            hide.Padding=new Thickness(8,3,8,3);hide.Height=31;hide.FontSize=12.5;hide.Foreground=Ui.B(Ui.Dim);
            var close=Ui.Button("退出并还原",session.Shutdown,true);
            close.Visibility=session.PreviewOnly?Visibility.Collapsed:Visibility.Visible;
            close.Height=31;close.FontSize=12.5;close.Padding=new Thickness(9,3,9,3);close.Foreground=Ui.B(Ui.Dim);
            return Ui.Pair(left,Ui.Row(hide,close.Gap(3)).Gap(0,0,-7));
        }
        void ConfirmReset()
        {
            if(MessageBox.Show(this,"将「"+S.SceneName()+"」的外形、颜色和光效恢复为初始设置。其他场景、快捷键和开机启动偏好保持不变。","重置当前场景",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
            testing=0;background=Ui.Light?1:0;previewMode.Select(0);backdrop.Select(background);
            int index=Array.IndexOf(Options.Builtins,S.Selected);
            Options.MakeLook(Math.Max(0,index),new Options()).CopyTo(S);session.Edited();SettingsUpdated(true);
            Info("已重置「"+S.SceneName()+"」");
        }
        internal void Info(string s)
        {
            showInfo=true;note.Text=s;note.ToolTip=s;savedIndicator.Visibility=Visibility.Visible;note.Foreground=Ui.B(Ui.Green);
            infoDelay.Stop();infoDelay.Start();
        }
        internal void UpdateStatus()
        {
            if(!ready)return;
            var live=session.Live??S;
            string color=live.Accent(session.Current);
            sceneTitle.Text=S.SceneName();sceneTitle.ToolTip=sceneTitle.Text;
            bool active=session.Enabled&&!session.Excluded&&!session.UsingSystem;
            string caption=(!session.Enabled&&!session.PreviewOnly)?"已暂停":session.Excluded?"应用已排除":session.UsingSystem?"系统指针":
                ((live.FixedMode==0?"自动":"固定")+" · "+Names.Input[(int)session.Current]);
            State.Text=caption;
            statusDot.Fill=active||session.PreviewOnly?Ui.Raw(color):Ui.B(Ui.Dim);
            if(!session.PreviewOnly){
                string label=session.Enabled?"暂停并还原":"启用微光";
                if(AutomationProperties.GetName(power)!=label){
                    power.Name(label);Ui.Tip(power,label);
                    power.Content=Ui.Glyph(session.Enabled?"M8 6V18M16 6V18":"M6 4L19 12L6 20Z",17,session.Enabled?Ui.Dim:Ui.Green,2.4);
                }
            }
            string text=session.LastError;
            if(string.IsNullOrEmpty(text)){
                if(session.PreviewOnly)text="离线预览 · 不更改系统指针或保存设置";
                else if(session.Updates.Stage==UpdateStage.Ready)text="微光 "+session.Updates.NewVersion+" 已下载并校验，可在「更新」中重启安装。";
                else if(session.Updates.HasNew&&!session.Updates.Busy)text="发现微光 "+session.Updates.NewVersion+"，可在「更新」中查看。";
                else if(!session.Enabled)text="已还原 Windows 指针，仍可在试用区预览。";
                else if(session.Excluded)text="当前应用已排除，切换到其他窗口时恢复微光。";
                else if(session.GamePaused)text="全屏保护 · 已还原系统指针，退出全屏后自动恢复微光。";
                else if(session.UsingSystem)text="「"+session.ActiveScene+"」正在使用 Windows 指针，桌面光效已暂停。";
                else if(S.EffectsMuted)text="桌面光效已隐藏。可在「通用设置」或托盘菜单中重新开启。";
                else if(session.ShortcutWarning)text="有快捷键未能启用，请在「场景与应用 → 快捷键」中检查。";
                else if(session.IsRule)text="正在使用应用场景「"+session.ActiveScene+"」。主窗口编辑「"+S.SceneName()+"」。";
                else if(session.MotionOff)text="已跟随 Windows 减少动画，桌面光效暂停。";
                else if(session.FullScreen)text="全屏模式 · 已暂停桌面光效";
                else if(session.Current==Mode.Unknown)text="输入模式未识别，正在使用备用色。可在外观中固定配色。";
                else text=session.Saving?"正在保存…":"设置已自动保存";
            }
            if(session.Installed>0&&session.Installed<Roles.SystemRoles.Length&&session.Enabled&&!session.Excluded&&String.IsNullOrEmpty(session.LastError))
                text="本机已应用 "+session.Installed+" 种系统指针，其他角色沿用 Windows 原样式。";
            if(!showInfo||!String.IsNullOrEmpty(session.LastError)){
                savedIndicator.Visibility=text=="设置已自动保存"?Visibility.Visible:Visibility.Collapsed;
                note.Text=text;note.Foreground=Ui.B(!String.IsNullOrEmpty(session.LastError)?"#FF9B87":Ui.Dim);
                note.ToolTip=text;
            }
            string status=session.Current+"/"+color+"/"+session.MotionOff+"/"+S.Shape;
            if(lastStatus!=status){lastStatus=status;UpdateArt();}
        }
        internal void ResetPreviewMode(){testing=0;previewMode.Select(0);}
        internal void SettingsUpdated(bool resetRole)
        {
            if(!ready)return;
            HistoryChanged();
            if(resetRole){chosenRole=0;StopTour();}
            if(!IsVisible||WindowState==WindowState.Minimized){refreshForm=true;return;}
            BuildOptions(!resetRole);UpdateStatus();UpdateArt();
        }
    }
}
