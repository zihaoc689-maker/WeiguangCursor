using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Shapes;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.ComponentModel;
using System.Windows.Automation;

namespace Glow
{
    internal sealed partial class WindowDesk:Window
    {
        readonly Session session;
        Options S {get {return session.S;}}
        readonly Button[] shapeCards=new Button[Names.Shape.Length],roleButtons=new Button[17];
        readonly Image[] shapePics=new Image[Names.Shape.Length],rolePics=new Image[17];
        readonly TextBlock[] letters=new TextBlock[Names.Shape.Length];
        readonly DispatcherTimer tour=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1560)};
        readonly DispatcherTimer infoDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(3600)};
        int chosenRole,background,testing,tab;
        string pictureKey,lastStatus;
        internal readonly Preview Stage=new Preview();
        internal readonly TextBlock State=Ui.Text("",13);
        readonly Ellipse statusDot=Ui.Dot(8,Ui.Green);
        readonly TextBlock pageTitle=Ui.Text("",14,Ui.Fg,true),hint=Ui.Text("",12,Ui.Dim),note=Ui.Text("",12,Ui.Dim);
        readonly Button power=Ui.Button(""),play=Ui.Button("",null,true),rotate=Ui.Button("",null,true);
        Border surface;
        Segments backdrop,previewMode,sections;
        readonly ScrollViewer scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly StackPanel form=new StackPanel();
        bool ready,showInfo;
        
        internal WindowDesk(Session runtime)
        {
            session=runtime;background=Ui.Light?1:0;
            Title="微光 · Windows 鼠标指针";Ui.PrepareWindow(this);
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            var wa=SystemParameters.WorkArea;
            Width=Math.Min(1100,wa.Width-28);Height=Math.Min(806,wa.Height-24);
            MinWidth=Math.Min(884,wa.Width-16);MinHeight=Math.Min(620,wa.Height-12);
            var root=Ui.Grid("65,96,15,*,56","*");
            root.Margin=new Thickness(22,0,22,0);
            root.Put(TopBar(),0);root.Put(Cards(),1);
            var main=Ui.Grid("*","1.60*,15,1*");
            main.Put(Trial());main.Put(SettingsPanel(),0,2);
            root.Put(main,3);root.Put(Footer(),4);
            Content=Ui.Box(root,Ui.Bg,"#263344",0);
            SizeChanged+=(sender,e)=>{
                double k=Math.Min(1,Math.Min(e.NewSize.Width/884.0,e.NewSize.Height/672.0));
                k=Math.Max(.55,k);
                root.LayoutTransform=k<.999?new ScaleTransform(k,k):Transform.Identity;
                Stage.LayoutScale=k;
            };
            tour.Tick+=(s,e)=>SelectRole((chosenRole+1)%roleButtons.Length,false);
            infoDelay.Tick+=(s,e)=>{infoDelay.Stop();showInfo=false;UpdateStatus();};
            IsVisibleChanged+=(s,e)=>VisibilityUpdate();
            StateChanged+=(s,e)=>VisibilityUpdate();
            long lastCtrl=-1000;
            PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape){Stage.Stop();StopTour();}
                if(!e.IsRepeat&&(e.Key==Key.LeftCtrl||e.Key==Key.RightCtrl)&&Stage.IsMouseOver){
                    if(Scene.Now-lastCtrl<420){lastCtrl=-1000;Stage.Locate();}
                    else lastCtrl=Scene.Now;
                }
            };
            Closing+=ClosingWindow;
            DpiChanged+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{pictureKey=null;UpdateArt();}));
            ready=true;backdrop.Select(background);PreviewKeyDown+=ShortcutKey;InitializeGallery();
            BuildOptions();UpdateStatus();UpdateArt();
        }
        void VisibilityUpdate()
        {
            bool asleep=!IsVisible||WindowState==WindowState.Minimized;
            if(asleep){
                gallery.Stop();StopTour();Stage.Stop();Stage.Sleep(true);session.Previewing(false);
            }else {
                Stage.Sleep(false);UpdateStatus();UpdateArt();
                if(refreshForm){refreshForm=false;BuildOptions(true);UpdateArt();}
            }
        }
        bool refreshForm;
        void ClosingWindow(object sender,CancelEventArgs e)
        {
            if(session.Closing||switching){rollbackFetch?.Cancel();return;}
            if(!session.PreviewOnly&&S.CloseToTray){e.Cancel=true;session.Hide();return;}
            e.Cancel=true;
            Dispatcher.BeginInvoke(new Action(session.Shutdown));
        }
        readonly TextBlock sceneTitle=Ui.Text("",13,Ui.Fg,true);
        PreferencesWindow manager;
        internal bool FocusManagerWindow()
        {
            if(manager?.IsVisible!=true)return false;
            manager.Activate();return true;
        }
        internal void OpenPreferences(int page)
        {
            if(FocusManagerWindow())return;
            manager=new PreferencesWindow(session,page){Owner=this};
            try{manager.ShowDialog();}
            finally{manager=null;SettingsUpdated(false);}
        }
        UIElement TopBar()
        {
            var caption=Ui.Row(Ui.Logo(),Ui.Text("微光",22,Ui.Fg,true).Gap(9),
                new Border{Background=Ui.B("#364357"),Height=18,Width=1}.Gap(17,0,15),Ui.Text("Windows 鼠标指针   ·   "+Release.Current.ToString(2),13,"#B4C3D8"));
            var title=new Grid{Background=Brushes.Transparent};
            title.Children.Add(caption);
            Ui.Dragger(title,this,true);
            power.MinWidth=95;power.Height=33;
            power.Click+=(s,e)=>{session.Enable(!session.Enabled);};
            if(session.PreviewOnly){power.Content="仅预览";power.IsEnabled=false;}
            var minimize=Ui.Button(Ui.Glyph("M5 12H19",17),()=>WindowState=WindowState.Minimized,true).Name("最小化");
            var close=Ui.Button(Ui.Glyph("M5 5L19 19M19 5L5 19",16),Close,true).Name("关闭窗口");
            minimize.Width=36;close.Width=36;minimize.Height=close.Height=34;
            minimize.Padding=close.Padding=new Thickness(4);
            Ui.Tip(minimize,"最小化");Ui.Tip(close,"关闭设置窗口。关闭行为可在「通用」中调整。");
            sceneTitle.MaxWidth=100;sceneTitle.TextTrimming=TextTrimming.CharacterEllipsis;
            var scene=Ui.Button(Ui.Row(Ui.Glyph(PreferencesWindow.Layers,17,Ui.Green),sceneTitle.Gap(7,0,8),
                Ui.Glyph("M6 9L12 15L18 9",14,Ui.Dim)),()=>OpenPreferences(0)).Name("场景与偏好");
            scene.Height=33;scene.Padding=new Thickness(11,0,9,0);
            Ui.Tip(scene,"切换场景、设置应用规则和快捷键");
            var right=Ui.Row(scene.Gap(0,0,19),statusDot,State.Gap(8,0,15),power,new Border{Background=Ui.B("#2F3E51"),Width=1,Height=17}.Gap(17,0,7),minimize,close);
            return Ui.Pair(title,right);
        }
        UIElement Cards()
        {
            var row=new UniformGrid{Columns=shapeCards.Length,Rows=1,Margin=new Thickness(-4,0,-4,0)};
            for(int i=0;i<shapeCards.Length;i++){
                int k=i;
                var pic=shapePics[i]=Ui.Picture(44);
                pic.Margin=new Thickness(k==0||k==6?11:2,1,0,0);
                pic.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=Colors.Black,Opacity=.26,BlurRadius=6,ShadowDepth=2,Direction=270};
                var label=Ui.Text(Names.Shape[k],14,Ui.Fg,true);
                label.HorizontalAlignment=HorizontalAlignment.Center;
                letters[k]=Ui.Text(Names.Letter[k],11.5,Ui.Dim,true);
                letters[k].FontFamily=Ui.Mono;letters[k].VerticalAlignment=VerticalAlignment.Top;
                letters[k].HorizontalAlignment=HorizontalAlignment.Left;
                var g=Ui.Grid("*,24","*");
                g.Put(pic);g.Put(letters[k].Gap(2,0));g.Put(label,1);
                var b=shapeCards[k]=Ui.Button(g,()=>PickFamily(k)).Name(Names.Letter[k]+" "+Names.Shape[k]);
                b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.VerticalContentAlignment=VerticalAlignment.Stretch;
                b.Padding=new Thickness(8,7,8,7);b.Margin=new Thickness(4,0,4,0);
                Ui.Tip(b,Names.Letter[k]+"  "+Names.Shape[k]+" · "+Names.Subtitle[k]);
                row.Children.Add(b);
            }
            return row;
        }
        UIElement Trial()
        {
            var deck=Ui.Grid("*,13,177","*");
            var box=Ui.Grid("51,*,50","*");
            backdrop=new Segments(new[]{"深色","浅色","正文"},0,i=>{background=i;UpdateArt();},31,12);
            backdrop.Width=156;
            box.Put(Ui.Pair(pageTitle,backdrop).Gap(17,1,15),0);
            box.Put(Stage,1);
            Stage.Entered=on=>{session.Previewing(on);UpdatePreviewLabels();};
            Stage.Playing=on=>{SetPlay(on);UpdatePreviewLabels();};
            play.Click+=(s,e)=>{StopTour();Stage.TogglePlay();};
            play.Padding=new Thickness(7,4,7,4);play.MinWidth=86;play.Height=32;play.VerticalAlignment=VerticalAlignment.Center;
            SetPlay(false);
            previewMode=new Segments(new[]{"自动","中文","英文","大写"},0,i=>{testing=i;UpdateArt();},31,12,true);
            previewMode.Width=225;
            Ui.Tip(previewMode,"只切换试用区的颜色，不改变真实键盘状态或桌面配色。");
            var bottom=Ui.Grid("*","a,*,a");
            bottom.Put(previewMode);bottom.Put(play,0,2);
            box.Put(bottom.Gap(14,0,12,3),2);
            surface=Ui.Box(box,Ui.Card,Ui.Border,14);
            deck.Put(surface);
            var roles=Ui.Grid("31,*","*");
            var title=Ui.Text("指针状态",14.5,Ui.Fg,true);
            hint.Text="选择图标，在上方试用";
            roles.Put(Ui.Pair(title,hint).Gap(5,0,6));
            var list=new UniformGrid{Rows=2,Columns=9};
            for(int i=0;i<Roles.Visible.Length;i++){
                int k=i;var r=Roles.Visible[i];
                var image=rolePics[i]=Ui.Picture(27);
                var titleText=Roles.Name[(int)r];
                string shortName=titleText.Replace("斜向调整 ↘","斜向 ↘").Replace("斜向调整 ↙","斜向 ↙");
                var txt=Ui.Text(shortName,11.5,"#B6C4D8");txt.HorizontalAlignment=HorizontalAlignment.Center;
                var content=Ui.Col(image,txt.Gap(0,5));
                var b=roleButtons[i]=Ui.Button(content,()=>SelectRole(k),true).Name(titleText);
                b.Padding=new Thickness(0);b.Margin=new Thickness(1);
                Ui.Tip(b,titleText+(Roles.Frames(r,true)>1?" · 动画指针":""));
                list.Children.Add(b);
            }
            rotate.Padding=new Thickness(0);rotate.Margin=new Thickness(1);
            rotate.Click+=(s,e)=>{if(tour.IsEnabled)StopTour();else{Stage.Stop();tour.Start();SelectRole((chosenRole+1)%roleButtons.Length,false);SetRotate();}};
            SetRotate();list.Children.Add(rotate);
            roles.Put(list.Gap(0,3),1);
            deck.Put(roleBox=Ui.Box(roles,Ui.Card,Ui.Border,14,10),2);
            deck.Put(buttonBox=ClickButtons(),2);
            return deck;
        }
        void SetPlay(bool on)
        {
            string text=on?"停止演示":Stage.ClickPage?"重播光效":Stage.PressPage?"演示按压":"播放演示";
            play.Content=Ui.Row(Ui.Glyph(on?"M6 6H18V18H6Z":"M6 4L19 12L6 20Z",15,Ui.Green,2.1),
                Ui.Text(text,12,"#E0EBF7").Gap(5));
            play.Name(text);
        }
        void SetRotate()
        {
            bool active=tour.IsEnabled;
            var glyph=Ui.Glyph(active?"M8 5V19M16 5V19":"M4 9A9 9 0 0 1 20 8L21 4M20 8L16 7M20 15A9 9 0 0 1 4 16L3 20M4 16L8 17",23,Ui.Green);
            var label=Ui.Text(active?"停止":"轮播",11.5,Ui.Green);
            rotate.Content=Ui.Col(glyph,label.Gap(0,8));rotate.Name(active?"停止轮播":"轮播");
            Ui.Selected(rotate,active,true);
        }
        void StopTour(){if(!tour.IsEnabled)return;tour.Stop();SetRotate();}
        void SelectRole(int selected,bool stop=true)
        {
            if(stop)StopTour();
            chosenRole=selected;if(detail==MixPage)BuildOptions();UpdateArt();
        }
        UIElement SettingsPanel()
        {
            var panel=Ui.Grid("a,*","*");
            sections=new Segments(new[]{"外观","拖尾","点击","光晕","通用","更新"},0,i=>{Navigate(i);},39,13,true);
            for(int j=0;j<sections.Buttons.Length;j++){
                int k=j;sections.Buttons[j].PreviewMouseLeftButtonUp+=(s,e)=>{
                    if(detail!=""&&tab==k)Navigate(k);
                };
            }
            panel.Put(sections.Gap(15,15,15,3));
            form.Margin=new Thickness(18,8,14,14);
            scroll.Content=form;scroll.Margin=new Thickness(1,3,4,10);
            panel.Put(scroll,1);
            return Ui.Box(panel,Ui.Card,Ui.Border,14);
        }
        UIElement Footer()
        {
            var reset=Ui.Button("重置当前场景",ConfirmReset,true);
            var hide=Ui.Button("收至托盘",session.Hide);
            var quit=Ui.Button(session.PreviewOnly?"关闭预览":"退出并还原",session.Shutdown);
            reset.Height=hide.Height=quit.Height=32;reset.FontSize=hide.FontSize=quit.FontSize=12.5;
            if(session.PreviewOnly)hide.Visibility=Visibility.Collapsed;
            note.TextTrimming=TextTrimming.CharacterEllipsis;
            var right=Ui.Row(reset,hide.Gap(7),quit.Gap(9));
            var footer=Ui.Grid("*","a,*,a");footer.Put(Tools());footer.Put(note.Gap(12,0,10),0,1);footer.Put(right,0,2);
            return footer;
        }
        void ConfirmReset()
        {
            if(MessageBox.Show(this,"将「"+S.SceneName()+"」的外形、颜色和光效恢复为初始设置。其他场景、快捷键和开机启动偏好保持不变。","重置当前场景",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
            testing=0;background=0;previewMode.Select(0);backdrop.Select(0);
            int index=Array.IndexOf(Options.Builtins,S.Selected);
            Options.MakeLook(Math.Max(0,index),new Options()).CopyTo(S);session.Edited();SettingsUpdated(true);
            Info("已重置「"+S.SceneName()+"」");
        }
        internal void Info(string s)
        {
            showInfo=true;note.Text=s;note.Foreground=Ui.B(Ui.Green);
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
                power.Content=session.Enabled?"暂停并还原":"启用微光";
                power.Background=Ui.B(session.Enabled?"#1E2D3E":Ui.Green);
                power.Foreground=Ui.B(session.Enabled?Ui.Fg:"#092421");
                power.BorderBrush=Ui.B(session.Enabled?"#34465C":Ui.Green);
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
                else if(S.EffectsMuted)text="桌面光效已隐藏。可在「通用」或托盘菜单中重新开启。";
                else if(session.ShortcutWarning)text="有快捷键未能启用，请在「通用 → 快捷键」中检查。";
                else if(session.IsRule)text="正在使用应用场景「"+session.ActiveScene+"」。主窗口编辑「"+S.SceneName()+"」。";
                else if(session.MotionOff)text="已跟随 Windows 减少动画，桌面光效暂停。";
                else if(session.FullScreen)text="全屏模式 · 已暂停桌面光效";
                else if(session.Current==Mode.Unknown)text="输入模式未识别，正在使用备用色。可在外观中固定配色。";
                else text="设置自动保存"+(S.Locator?"    ·    连按两次 Ctrl 定位指针":"")+(S.CloseToTray?"    ·    关闭窗口后在托盘运行":"");
            }
            if(session.Installed>0&&session.Installed<Roles.SystemRoles.Length&&session.Enabled&&!session.Excluded&&String.IsNullOrEmpty(session.LastError))
                text="本机已应用 "+session.Installed+" 种系统指针，其他角色沿用 Windows 原样式。";
            if(!showInfo||!String.IsNullOrEmpty(session.LastError)){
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
            HistoryChanged();manager?.Sync();
            if(resetRole){chosenRole=0;StopTour();}
            if(!IsVisible||WindowState==WindowState.Minimized){refreshForm=true;return;}
            BuildOptions();UpdateStatus();UpdateArt();
        }
        internal void UpdateArt()
        {
            if(!ready)return;
            Mode viewed=testing==0?session.Current:(Mode)testing;
            if(detail==MixPage&&mixSummary!=null)mixSummary.Text=MixCaption(S.Resolve(Roles.Visible[chosenRole]));
            var staged=comparing?session.History.Previous:S;
            string col=staged.Accent(viewed);
            UpdateTrailExample(col);
            Role galleryRole=GalleryRole();
            string key=S.Shape+"/"+col+S.MixKey()+"/"+galleryRole+"/"+detail+"/"+S.PanColor+"/"+S.PanFollow+"/"+S.PanFamily;
            if(pictureKey!=key){
                for(int i=0;i<shapeCards.Length;i++){
                    shapePics[i].Source=detail==PanPage?PanArt.Raster(i,S.PanFollow?col:S.PanColor,108):
                        Art.Raster(i,galleryRole,col,96);
                    shapePics[i].Margin=new Thickness(detail!=PanPage&&galleryRole==Role.Arrow&&(i==0||i==6)?11:2,1,0,0);
                    bool on=i==(detail==PanPage&&S.PanFamily>=0?S.PanFamily:detail==MixPage?S.Resolve(Roles.Visible[chosenRole]).Family:S.Shape);
                    shapeCards[i].Background=on?new LinearGradientBrush(Ui.Color(Ui.Light?"#D8F7EE":"#193535"),Ui.Color(Ui.Light?"#E7F9F3":"#13262D"),30):new LinearGradientBrush(Ui.Color(Ui.Light?"#FFFFFF":"#182332"),Ui.Color(Ui.Light?"#F5F8FB":"#131C2A"),30);
                    shapeCards[i].BorderBrush=Ui.B(on?Ui.Green:Ui.Border);
                    letters[i].Foreground=Ui.B(on?Ui.Green:Ui.Dim);
                }
                for(int i=0;i<roleButtons.Length;i++)rolePics[i].Source=Art.Raster(S.Resolve(Roles.Visible[i]).Family,Roles.Visible[i],col,54,.18);
                pictureKey=key;
            }
            for(int i=0;i<roleButtons.Length;i++)Ui.Selected(roleButtons[i],chosenRole==i,true);
            surface.Background=background==0?(Brush)new LinearGradientBrush(Ui.Color("#111F31"),Ui.Color("#101825"),33):Ui.B(background==1?"#EFF4FA":"#FBFBF9");
            surface.BorderBrush=Ui.B(background==0?"#2B3B4F":"#C8D2E2");
            pageTitle.Foreground=Ui.Raw(background==0?Ui.Fg:"#1D2D42");
            play.Background=Ui.B(background==0?"#182537":"#283A4F");
            UpdatePreviewLabels();
            Stage.Configure(staged,Roles.Visible[chosenRole],viewed,background,session.MotionOff);
            RefreshGallery(galleryRole,col);
        }
        void UpdatePreviewLabels()
        {
            play.IsEnabled=detail!=""||tab!=2||(!session.MotionOff&&(Stage.PressPage?S.HasPress(0)||S.HasPress(1)||S.HasPress(2):S.AnyClick()));
            if(comparing){pageTitle.Text="调整前  ·  "+Roles.Name[chosenRole];return;}
            if(detail==PanPage){pageTitle.Text="中键滚动  ·  "+Names.Shape[S.PanFamily<0?S.Shape:S.PanFamily];hint.Text="移入上方按中键，移动试用，Esc 结束";return;}
            if(detail==GesturePage){pageTitle.Text=GestureNames[gesture]+"  ·  光效预览";hint.Text="在上方试用，或点击播放演示";return;}
            if(detail==""&&tab==2&&inkPage!=4){
                int id=inkOrder[inkPage];
                pageTitle.Text=(id>=0?buttonNames[id]+" · "+Names.ClickStyles[S.ForButton(id).ClickStyle]:S.HasInk(0)||S.HasInk(1)||S.HasInk(2)?"按键光效":Names.ClickStyles[S.ClickStyle])+"  ·  "+(Stage.IsMouseOver?"实时试用":Stage.IsPlaying?"按键演示":"点击预览");
                return;
            }
            if(Stage.PressPage){
                pageTitle.Text=Roles.Name[(int)Roles.Visible[chosenRole]]+"  ·  "+(Stage.IsMouseOver?"实时试用":"按压预览");
                hint.Text="移入试用区，按住或松开鼠标查看反馈";return;
            }
            pageTitle.Text=Roles.Name[(int)Roles.Visible[chosenRole]]+"  ·  "+(Stage.IsMouseOver?"实时试用":testing==0?"放大预览":Names.Input[testing]+"预览");
            hint.Text=tour.IsEnabled?"正在轮播 "+(chosenRole+1)+" / 17":testing==0?"移入上方区域试用，点击查看波纹":"预览配色不改变系统输入状态";
        }
    }
}
