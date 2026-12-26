using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using G=System.Drawing;
using GI=System.Drawing.Imaging;

namespace Glow
{
    internal sealed class ClickArtwork
    {
        // Both the buttons and the magnified still use the exact desktop shader.
        internal static BitmapSource Sample(Options source,string color,int size,int count,float moment,float zoom)
        {
            var o=source.VisualCopy();o.Click=true;
            o.ClickFollow=true;
            var cfg=new FxConfig(o,color,zoom,true);
            var renderer=new ClickRaster();
            using(var bitmap=new G.Bitmap(size,size,GI.PixelFormat.Format32bppPArgb)){
                using(var g=G.Graphics.FromImage(bitmap)){
                    g.Clear(G.Color.Transparent);
                    renderer.Draw(g,cfg,size*.5f,size*.5f,o.ClickMs*moment,count);
                }
                renderer.Release();
                var area=new G.Rectangle(0,0,size,size);
                var data=bitmap.LockBits(area,GI.ImageLockMode.ReadOnly,GI.PixelFormat.Format32bppPArgb);
                try{
                    var image=BitmapSource.Create(size,size,96,96,PixelFormats.Pbgra32,null,data.Scan0,size*data.Stride,data.Stride);
                    image.Freeze();return image;
                }finally{bitmap.UnlockBits(data);}
            }
        }
        static readonly BitmapSource[,] icons=new BitmapSource[Names.ClickStyles.Length,4];
        internal static BitmapSource Icon(int style,bool selected)
        {
            int state=(selected?1:0)+(Ui.Light?2:0);
            if(icons[style,state]==null){
                var o=new Options{ClickStyle=style,ClickPower=100,ClickRadius=49,ClickWidth=59,ClickGlow=8,ClickFade=50};
                icons[style,state]=Sample(o,Ui.Light?(selected?"#007863":"#456384"):(selected?"#51F0C8":"#C8D6EB"),96,1,.426f,1f);
            }
            return icons[style,state];
        }
    }

    internal sealed partial class WindowDesk
    {
        Border roleBox,buttonBox;
        readonly Segments[] buttonCounts=new Segments[3];
        static readonly string[] buttonNames={"左键","右键","中键"};
        static readonly string[] effectTips={
            "一圈轻柔的水纹，向外扩散后淡出",
            "边缘柔和的光晕，轻轻铺开",
            "三段弧光旋转着向外散开",
            "长短交替的细光线向外绽开",
            "六瓣曲线缓缓舒展",
            "大小不同的小气泡向外漂散",
            "水面双环伴随弧形反光","环绕星点向外散开","按住时向内汇聚，松开后回弹","柔和实心波与回声"
        };
        int inkPage;
        static readonly int[] inkOrder={-1,0,2,1};
        void ClickOptions()
        {
            var pages=new Segments(new[]{"共用","左键","中键","右键","按压"},inkPage,v=>{
                inkPage=v;BuildOptions();if(v<4)Stage.ReplayClicks(inkOrder[v]);
            },35,13);
            for(int i=0;i<4;i++)pages.Buttons[i].Name((i==0?"共用":buttonNames[inkOrder[i]])+"光效设置");
            Add(pages.Gap(0,1,0,6));
            if(inkPage==4){PressOptions(S);return;}
            if(inkPage==0||inkPage==2)Shortcuts(GesturePage,PanPage);
            var id=inkOrder[inkPage];
            var ink=id<0?null:S.Ink(id);
            if(ink==null){
                ToggleReset("启用点击光效",S.Click,v=>S.Click=v,"恢复默认",()=>InPageReset(()=>{
                    var d=new Options();var shared=new ButtonInk();shared.Capture(d);shared.Apply(S);
                    S.Click=d.Click;S.LeftRings=d.LeftRings;S.RightRings=d.RightRings;S.MiddleRings=d.MiddleRings;
                }),"控制三个按键的点击光效。收缩和回弹在「按压」中单独设置。");
            }else{
                string label=buttonNames[id];
                if(ink.Own)ToggleReset(label+"独立设置",true,v=>ink.Own=v,"复制共用参数",()=>{
                    ink.Capture(S);Changed();BuildOptions(true);Stage.ReplayClicks(id);
                },"关闭时使用共用参数，独立设置会保留。",true);
                else Toggle(label+"独立设置",false,v=>ink.Own=v,"为此按键设置单独的点击效果。",true);
                if(!ink.Own){
                    TipText(label+"正在使用共用样式「"+Names.ClickStyles[S.ClickStyle]+"」。开启后可单独调整颜色、节奏和光效参数。");
                    if(S.Rings(id)==0)TipText("此按键光效已关闭，可在左侧选择波纹数量。");
                    return;
                }
                if(!S.Click||S.Rings(id)==0)TipText(!S.Click?"请先在「共用」中启用点击光效。":"此按键光效已关闭，可在左侧选择波纹数量。");
            }
            var o=id<0?S:S.ForButton(id);
            Action save=()=>{if(ink!=null)ink.Capture(o);};
            ClickStyles(o,save,id);
            StyleTuning(o.ClickStyle, id);
            Follow("波纹",o.ClickFollow,v=>{o.ClickFollow=v;save();},o.ClickColor,v=>{o.ClickColor=v;save();});
            Divider(true);
            Choices("扩散节奏",Names.ClickPaces,o.ClickPace,v=>{o.ClickPace=v;save();});
            Range("亮度",o.ClickPower,0,100,1,"%",v=>{o.ClickPower=v;save();},reset:Defaults.ClickPower);
            Range("持续时间",o.ClickMs,80,2000,10,"ms",v=>{o.ClickMs=v;save();},reset:Defaults.ClickMs);
            Range("渐隐占比",o.ClickFade,25,95,1,"%",v=>{o.ClickFade=v;save();},reset:Defaults.ClickFade);
            Range("线条粗细",o.ClickWidth,5,160,1,"px",v=>{o.ClickWidth=v;save();},true,reset:Defaults.ClickWidth);
            Range("扩散半径",o.ClickRadius,8,160,1,"px",v=>{o.ClickRadius=v;save();},reset:Defaults.ClickRadius);
            Range("辉光宽度",o.ClickGlow,0,32,1,"px",v=>{o.ClickGlow=v;save();},reset:Defaults.ClickGlow);
        }
        void ClickStyles(Options o,Action save,int id)
        {
            var row=new UniformGrid{Columns=5,Rows=2,Height=122};
            var choices=new Button[Names.ClickStyles.Length];
            var pics=new Image[choices.Length];var labels=new TextBlock[choices.Length];
            Action update=()=>{
                for(int j=0;j<choices.Length;j++){
                    bool on=j==o.ClickStyle;
                    Ui.Selected(choices[j],on,true);
                    pics[j].Source=ClickArtwork.Icon(j,on);
                    labels[j].Foreground=Ui.B(on?Ui.Green:"#C1CFE2");
                }
            };
            for(int j=0;j<choices.Length;j++){
                int k=j;pics[j]=Ui.Picture(33);
                labels[j]=Ui.Text(Names.ClickStyles[j],12);labels[j].HorizontalAlignment=HorizontalAlignment.Center;
                var item=Ui.Col(pics[j],labels[j].Gap(0,1));
                var b=choices[j]=Ui.Button(item,()=>{
                    if(o.ClickStyle!=k){
                        bool rebuild=o.ClickStyle>=6||k>=6;
                        o.ClickStyle=k;save();update();Changed();
                        if(rebuild)BuildOptions(true);
                    }
                    int page=inkPage;
                    Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(()=>{
                        if(Stage.ClickPage&&page==inkPage)Stage.ReplayClicks(id);
                    }));
                },true).Name("点击样式 · "+Names.ClickStyles[j]);
                b.Padding=new Thickness(0);b.Margin=new Thickness(1,0,1,0);
                Ui.Tip(b,effectTips[j]+"。再次点击可重播。");
                row.Children.Add(b);
            }
            update();Add(Ui.Box(row,Ui.Dark,null,10,3).Gap(0,3,0,3));
        }

        FrameworkElement ButtonMark(int which)
        {
            var c=new Canvas{Width=24,Height=28};
            var outline=new Path{Data=Geometry.Parse("M12 2C6 2 3 6 3 11V17C3 23 6.5 26 12 26C17.5 26 21 23 21 17V11C21 6 18 2 12 2Z M3 14H21M12 2V14"),
                Stroke=Ui.B("#A8BCD3"),StrokeThickness=1.45};
            c.Children.Add(outline);
            string hit=which==0?"M4.5 12.5V10Q4.5 4 10.6 3.5L10.6 12.5Z":
                which==1?"M19.5 12.5V10Q19.5 4 13.4 3.5L13.4 12.5Z":"M9.6 6Q12 3 14.4 6V11Q12 14 9.6 11Z";
            c.Children.Add(new Path{Data=Geometry.Parse(hit),Fill=Ui.B(Ui.Green)});
            return c;
        }
        Border ClickButtons()
        {
            var box=Ui.Grid("34,*","*");
            box.Put(Ui.Pair(Ui.Text("按键设置",14.5,Ui.Fg,true),Ui.Text("每次点击的波纹数量，可单独关闭",12,Ui.Dim)).Gap(6,0,6,0));
            var row=new UniformGrid{Columns=3,Rows=1};
            foreach(int button in new[]{0,2,1}){
                int n=button;
                var name=Ui.Row(ButtonMark(n),Ui.Text(buttonNames[n],13.5,Ui.Fg,true).Gap(7));
                name.HorizontalAlignment=HorizontalAlignment.Center;
                var strip=buttonCounts[n]=new Segments(new[]{"关","1","2","3","4"},S.Rings(n),v=>{
                    if(n==0)S.LeftRings=v;else if(n==1)S.RightRings=v;else S.MiddleRings=v;
                    Changed();Stage.ReplayClicks(n);
                },33,12.5,true);
                for(int i=0;i<strip.Buttons.Length;i++){
                    string text=buttonNames[n]+(i==0?"关闭光效":" "+i+" 圈");
                    strip.Buttons[i].Name(text);Ui.Tip(strip.Buttons[i],text);
                }
                var pair=Ui.Col(name,strip.Gap(0,12));
                pair.VerticalAlignment=VerticalAlignment.Center;
                row.Children.Add(Ui.Box(pair,"#111B29","#243246",10,7).Gap(4,5,4,4));
            }
            box.Put(row,1);
            return Ui.Box(box,Ui.Card,Ui.Border,14,10);
        }
        void ChangePanel()
        {
            bool active=detail==""&&tab==2&&inkPage!=4;
            Stage.Special(detail==PanPage?3:detail==GesturePage?gesture:-1);
            Stage.SetPressPage(detail==""&&tab==2&&inkPage==4);
            if(Stage.ClickPage!=active){Stage.Stop();StopTour();}
            roleBox.Visibility=active?Visibility.Collapsed:Visibility.Visible;
            buttonBox.Visibility=active?Visibility.Visible:Visibility.Collapsed;
            for(int n=0;n<3;n++)buttonCounts[n].Select(S.Rings(n));
            Stage.ShowClickPage(active);
            SetPlay(Stage.IsPlaying);
            UpdatePreviewLabels();
        }
    }
}
