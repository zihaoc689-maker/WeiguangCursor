using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        readonly Button[] shapeCards=new Button[Names.Shape.Length],roleButtons=new Button[17];
        readonly Image[] shapePics=new Image[Names.Shape.Length],rolePics=new Image[17];
        readonly TextBlock[] shapeNames=new TextBlock[Names.Shape.Length];
        readonly Border[] ticks=new Border[Names.Shape.Length];
        readonly DispatcherTimer tour=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1560)};
        int chosenRole,background,testing;
        string pictureKey;
        internal readonly Preview Stage=new Preview();
        readonly TextBlock pageTitle=Ui.Text("",13,Ui.Fg,true),hint=Ui.Text("",12,Ui.Dim);
        readonly Button play=Ui.Button("",null,true),rotate=Ui.Button("",null,true);
        readonly Button grow=Ui.Button("",null,true),browse=Ui.Button("",null,true);
        readonly TextBlock roleName=Ui.Text("",13.5,Ui.Fg,true);
        readonly Image roleChip=Ui.Picture(24);
        readonly Border galleryHost=new Border(),browser=new Border();
        readonly Grid previewFrame=Ui.Grid("52,*,44,a,a","*");
        Border surface,roleBox,buttonBox;
        FrameworkElement shapeGrid,chooser;
        Segments backdrop,previewMode;
        bool expanded,showRoles;
        bool HasShapes {get{return tab==0&&(detail==""||detail==MixPage)||detail==PanPage&&panPart==1;}}
        UIElement Cards()
        {
            if(shapeGrid!=null)return shapeGrid;
            var row=new UniformGrid{Columns=4,Rows=2,Height=174};
            for(int i=0;i<shapeCards.Length;i++){
                int k=i;
                var pic=shapePics[i]=Ui.Picture(39);
                var label=shapeNames[k]=Ui.Text(Names.Shape[k],13);
                label.HorizontalAlignment=HorizontalAlignment.Center;
                var g=Ui.Grid("*,23","*");
                g.Put(pic);g.Put(label,1);
                var icon=Ui.Glyph("M5 12L10 17L19 7",11,"#102523",2.9);
                var tick=ticks[i]=Ui.Box(icon,Ui.Green,null,9);
                tick.Height=tick.Width=15;tick.HorizontalAlignment=HorizontalAlignment.Right;tick.VerticalAlignment=VerticalAlignment.Top;
                g.Put(tick.Gap(0,-1,1,0));
                var b=shapeCards[k]=Ui.Button(g,()=>PickFamily(k)).Name(Names.Letter[k]+" "+Names.Shape[k]);
                b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.VerticalContentAlignment=VerticalAlignment.Stretch;
                b.Padding=new Thickness(5,7,5,6);b.Margin=new Thickness(4);
                Ui.Tip(b,Names.Letter[k]+"   "+Names.Shape[k]+" · "+Names.Subtitle[k]);
                row.Children.Add(b);
            }
            shapeGrid=row.Gap(-4,1,-4,4);return shapeGrid;
        }
        FrameworkElement Trial()
        {
            Cards();
            backdrop=new Segments(new[]{"深色","浅色","正文"},0,i=>{background=i;UpdateArt();},30,12);
            backdrop.Width=135;
            Ui.Tip(backdrop,"切换试用区背景");
            Stage.Entered=on=>{session.Previewing(on);UpdatePreviewLabels();};
            Stage.Playing=on=>{SetPlay(on);UpdatePreviewLabels();};
            grow.Click+=(s,e)=>Expand(!expanded);grow.Padding=new Thickness(3);grow.Width=30;grow.Height=30;
            var head=Ui.Pair(Ui.Text("实时预览",14,Ui.Fg,true),Ui.Row(backdrop,grow.Gap(7)));
            previewFrame.Put(head.Gap(16,0,10));
            surface=Ui.Box(Stage,null,null,10);
            surface.SizeChanged+=(s,e)=>surface.Clip=new RectangleGeometry(new Rect(e.NewSize),10,10);
            previewFrame.Put(surface.Gap(12,0,12),1);
            play.Click+=(s,e)=>{StopTour();Stage.TogglePlay();};
            play.Padding=new Thickness(5,3,5,3);play.Height=31;
            SetPlay(false);
            pageTitle.TextTrimming=TextTrimming.CharacterEllipsis;
            previewFrame.Put(Ui.Pair(pageTitle,play).Gap(17,0,10),2);
            previewMode=new Segments(new[]{"自动","中文","英文","大写"},0,i=>{testing=i;UpdateArt();},34,12.5,true);
            Ui.Tip(previewMode,"只改变试用区的输入状态，不影响桌面或键盘。");
            hint.TextTrimming=TextTrimming.CharacterEllipsis;
            roleBox=States();buttonBox=ClickButtons();
            browser.Child=roleBox;
            var instructions=Ui.Col(Ui.Line(),previewMode.Gap(0,13,0,5),browser,hint.Gap(0,6,0,0));
            previewFrame.Put(instructions.Gap(16,0,16,15),3);
            previewFrame.Put(galleryHost.Gap(12,0,12,12),4);
            return Ui.Box(previewFrame,Ui.Card,Ui.Border,14);
        }
        void Expand(bool enabled)
        {
            if(!VisualPage)return;
            Stage.Stop();StopTour();expanded=enabled;
            LayoutPreview();UpdateArt();
        }
        void LayoutPreview()
        {
            bool visual=VisualPage;
            if(!visual)expanded=false;
            scroll.Visibility=expanded?Visibility.Collapsed:Visibility.Visible;
            address.Visibility=footer.Visibility=scroll.Visibility;
            Grid.SetRow(main,expanded?1:3);Grid.SetRowSpan(main,expanded?4:1);
            main.Margin=new Thickness(0,0,0,expanded?20:0);
            trial.Visibility=visual?Visibility.Visible:Visibility.Collapsed;
            Grid.SetColumnSpan(scroll,visual?1:3);
            Grid.SetColumn(trial,expanded?0:2);Grid.SetColumnSpan(trial,expanded?3:1);
            Stage.Sleep(Asleep||!visual);
            grow.Content=Ui.Glyph(expanded?"M9 3V9H3M21 9H15V3M15 21V15H21M3 15H9V21":
                "M9 4H4V9M20 9V4H15M15 20H20V15M4 15V20H9",16,Ui.Dim,1.9);
            string text=expanded?"收起预览":"放大预览";grow.Name(text);Ui.Tip(grow,text+(expanded?"  Esc":""));
            bool roles=detail!=PanPage&&detail!=GesturePage&&!(tab==2&&inkPage!=4);
            bool list=roles&&(showRoles||detail==MixPage);
            if(!roles)StopTour();
            var next=roles?roleBox:tab==2&&detail==""&&inkPage<4?buttonBox:null;
            if(browser.Child!=next)browser.Child=next;
            browser.Visibility=next==null?Visibility.Collapsed:Visibility.Visible;
            galleryHost.Visibility=list?Visibility.Visible:Visibility.Collapsed;
            var grid=(UniformGrid)chooser;
            grid.Columns=expanded?9:6;grid.Rows=expanded?2:3;grid.Height=expanded?90:117;
            previewMode.MaxWidth=expanded?330:500;
            roleBox.MaxWidth=expanded?410:500;buttonBox.MaxWidth=expanded?440:500;
            hint.HorizontalAlignment=expanded?HorizontalAlignment.Center:HorizontalAlignment.Left;
            if(detail==MixPage){browse.IsEnabled=true;Ui.Tip(browse,"选择下方图标切换指针状态");}
            else Ui.Tip(browse,list?"收起指针状态列表":"展开全部 17 种指针状态");
            compare.Visibility=visual?Visibility.Visible:Visibility.Collapsed;
            viewMode.Visibility=tab<=3&&detail==""&&inkPage==0&&trailPage==0&&!expanded?Visibility.Visible:Visibility.Collapsed;
        }
        Border States()
        {
            var list=new UniformGrid{Rows=3,Columns=6};
            for(int i=0;i<Roles.Visible.Length;i++){
                int k=i;var r=Roles.Visible[i];var pic=rolePics[i]=Ui.Picture(25);
                string label=Roles.Name[(int)r];
                var b=roleButtons[i]=Ui.Button(pic,()=>SelectRole(k),true).Name(label);
                b.Padding=new Thickness(0);b.Margin=new Thickness(1);
                Ui.Tip(b,label+(Roles.Frames(r,true)>1?" · 动画指针":""));
                list.Children.Add(b);
            }
            rotate.Padding=new Thickness(0);rotate.Margin=new Thickness(1);
            rotate.Click+=(s,e)=>{if(tour.IsEnabled)StopTour();else{Stage.Stop();tour.Start();SelectRole((chosenRole+1)%roleButtons.Length,false);SetRotate();}};
            SetRotate();list.Children.Add(rotate);
            chooser=list;galleryHost.Child=list;
            roleName.TextTrimming=TextTrimming.CharacterEllipsis;
            var caption=Ui.Grid("*","27,*,16");
            caption.Put(roleChip);caption.Put(roleName.Gap(7),0,1);caption.Put(Ui.Glyph("M6 9L12 15L18 9",14,Ui.Dim),0,2);
            browse.Content=caption;browse.Height=35;browse.Padding=new Thickness(7,0,8,0);
            browse.HorizontalContentAlignment=HorizontalAlignment.Stretch;browse.Name("指针状态");
            browse.Click+=(s,e)=>{
                if(detail==MixPage){roleButtons[chosenRole].Focus();return;}
                showRoles=!showRoles;LayoutPreview();
            };
            Button Arrow(int d){
                var b=Ui.Button(Ui.Glyph(d>0?"M9 5L16 12L9 19":"M15 5L8 12L15 19",16,Ui.Dim,1.9),
                    ()=>SelectRole((chosenRole+d+17)%17),true);
                b.Padding=new Thickness(0);b.Width=32;b.Height=34;
                string name=d>0?"下一个状态":"上一个状态";b.Name(name);Ui.Tip(b,name);
                return b;
            }
            var controls=Ui.Pair(browse,Ui.Row(Arrow(-1),Arrow(1)).Gap(6),38);
            return Ui.Box(controls.Gap(0,4),null,null);
        }
        void SetPlay(bool on)
        {
            string text=on?"停止演示":Stage.ClickPage?"重播光效":Stage.PressPage?"演示按压":"播放演示";
            play.Content=Ui.Row(Ui.Glyph(on?"M6 6H18V18H6Z":"M6 4L19 12L6 20Z",15,Ui.Green,2.1),Ui.Text(text,12.5,Ui.Green).Gap(5));
            play.Name(text);
        }
        void SetRotate()
        {
            bool active=tour.IsEnabled;
            var glyph=Ui.Glyph(active?"M8 5V19M16 5V19":"M4 9A9 9 0 0 1 20 8L21 4M20 8L16 7M20 15A9 9 0 0 1 4 16L3 20M4 16L8 17",20,Ui.Green);
            rotate.Content=glyph;rotate.Name(active?"停止轮播":"轮播");Ui.Tip(rotate,active?"停止轮播":"轮播指针状态");
            Ui.Selected(rotate,active,true);
        }
        void StopTour(){if(!tour.IsEnabled)return;tour.Stop();SetRotate();}
        void SelectRole(int selected,bool stop=true)
        {
            if(stop)StopTour();
            chosenRole=selected;if(detail==MixPage)BuildOptions(true);UpdateArt();
        }

        internal void UpdateArt()
        {
            if(!ready)return;
            bool visible=VisualPage;
            if(!visible){gallery.Stop();return;}
            Mode viewed=testing==0?session.Current:(Mode)testing;
            var role=Roles.Visible[chosenRole];
            if(detail==MixPage&&mixSummary!=null)mixSummary.Text=MixCaption(S.Resolve(role));
            var staged=comparing?session.History.Previous:S;
            string col=staged.Accent(viewed);
            UpdateTrailExample(col);
            Role art=GalleryRole();
            string key=S.Shape+"/"+col+S.MixKey()+"/"+art+"/"+detail+"/"+S.PanColor+"/"+S.PanFollow+"/"+S.PanFamily+"/"+HasShapes;
            if(pictureKey!=key){
                if(HasShapes)for(int i=0;i<shapeCards.Length;i++){
                    shapePics[i].Source=detail==PanPage?PanArt.Raster(i,S.PanFollow?col:S.PanColor,108):Art.Raster(i,art,col,96);
                    shapePics[i].Margin=new Thickness(detail!=PanPage&&art==Role.Arrow&&(i==0||i==6)?9:1,0,0,0);
                    bool on=i==(detail==PanPage&&S.PanFamily>=0?S.PanFamily:detail==MixPage?S.Resolve(role).Family:S.Shape);
                    shapeCards[i].Background=Ui.B(on?Ui.Active:Ui.Dark);
                    shapeCards[i].BorderBrush=Ui.B(on?Ui.Green:Ui.Dark);
                    shapeNames[i].Foreground=Ui.B(on?Ui.Green:"#DDE6F2");
                    ticks[i].Visibility=on?Visibility.Visible:Visibility.Collapsed;
                }
                for(int i=0;i<roleButtons.Length;i++)rolePics[i].Source=Art.Raster(S.Resolve(Roles.Visible[i]).Family,Roles.Visible[i],col,64,.18);
                pictureKey=key;
            }
            for(int i=0;i<roleButtons.Length;i++)Ui.Selected(roleButtons[i],chosenRole==i,true);
            roleChip.Source=rolePics[chosenRole].Source;roleName.Text=Roles.Name[(int)role];
            surface.Background=background==0?(Brush)new LinearGradientBrush(Ui.Color("#10181D"),Ui.Color("#101217"),48):
                Ui.Raw(background==1?"#F2F5F8":"#FAFAF7");
            Stage.Configure(staged,role,viewed,background,session.MotionOff);
            UpdatePreviewLabels();
            RefreshGallery(art,col);
        }
        void UpdatePreviewLabels()
        {
            if(!ready||!VisualPage)return;
            play.IsEnabled=detail!=""||tab!=2||(!session.MotionOff&&(Stage.PressPage?S.HasPress(0)||S.HasPress(1)||S.HasPress(2):S.AnyClick()));
            var role=Roles.Visible[chosenRole];var spec=S.Resolve(role);
            string title=Names.Shape[spec.Family]+"  ·  "+spec.Size+" px";
            string help=tour.IsEnabled?"正在轮播 "+(chosenRole+1)+" / 17":testing==0?"移入画布试用，点击查看光效":"这里的配色仅用于预览";
            if(detail==PanPage){
                title=Names.Shape[S.PanFamily<0?S.Shape:S.PanFamily]+"  ·  "+S.PanSize+" px";
                help="移入画布按中键，按 Esc 结束";
            }else if(detail==GesturePage){
                title=GestureNames[gesture]+"光效";help="移入画布试用，或播放演示";
            }else if(detail==""&&tab==2&&inkPage!=4){
                int id=inkOrder[inkPage];
                title=id>=0?buttonNames[id]+" · "+Names.ClickStyles[S.ForButton(id).ClickStyle]:"按键预览";
                help="每次点击显示的波纹数量，关表示停用";
            }else if(Stage.PressPage)help="在画布中按住或松开鼠标试用";
            else if(detail==MixPage)help="在下方选择需要单独调整的状态";
            else if(tab==1)help="在画布中移动，查看实际拖尾";
            if(comparing)title="调整前  ·  "+title;
            pageTitle.Text=title;pageTitle.ToolTip=title;hint.Text=help;hint.ToolTip=help;
        }
    }
}
