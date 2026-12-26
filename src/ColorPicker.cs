using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Globalization;

namespace Glow
{
    internal sealed class ColorPicker:Window
    {
        double hue,saturation,value;
        readonly Canvas area=new Canvas{Width=336,Height=172};
        readonly Canvas spectrum=new Canvas{Width=336,Height=18};
        readonly Border marker=Ui.Box(null,"Transparent",Ui.Fg,9);
        readonly Border pointer=Ui.Box(null,"Transparent",Ui.Fg,4);
        readonly Border sample=Ui.Box(null,"Transparent","#44FFFFFF",6);
        readonly TextBox hex=new TextBox{Width=126,MaxLength=7,FontFamily=Ui.Mono,FontSize=14,Height=36,VerticalContentAlignment=VerticalAlignment.Center};
        readonly Button apply;
        readonly string original;
        bool updating;
        internal string Value{get;private set;}
        public ColorPicker(string title,string start)
        {
            original=start;Value=start;
            Title=title+" · 颜色";Ui.PrepareWindow(this,false);ShowInTaskbar=false;
            WindowStartupLocation=WindowStartupLocation.CenterOwner;
            SizeToContent=SizeToContent.WidthAndHeight;
            var head=Ui.Pair(Ui.Text(title.EndsWith("颜色")?title:title+"颜色",16,Ui.Fg,true),
                Ui.Button(Ui.Glyph("M6 6L18 18M18 6L6 18",16),()=>DialogResult=false,true).Name("取消"),31);
            head.Background=Brushes.Transparent;Ui.Dragger(head,this);
            var fade=new Rectangle{Width=336,Height=172,Fill=new LinearGradientBrush(Color.FromArgb(0,0,0,0),Colors.Black,90)};
            area.Children.Add(fade);
            marker.Width=marker.Height=15;marker.BorderThickness=new Thickness(2);marker.IsHitTestVisible=false;
            marker.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=4,ShadowDepth=0,Opacity=.88};
            area.Children.Add(marker);
            var shades=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
            for(int i=0;i<=6;i++)shades.GradientStops.Add(new GradientStop(Hsv(i*60,1,1),i/6.0));
            spectrum.Background=shades;
            pointer.Width=9;pointer.Height=24;pointer.BorderThickness=new Thickness(2);pointer.IsHitTestVisible=false;
            pointer.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=3,ShadowDepth=0,Opacity=.8};
            Canvas.SetTop(pointer,-3);spectrum.Children.Add(pointer);
            Drag(area,(x,y)=>{saturation=x;value=1-y;Refresh(true);});
            Drag(spectrum,(x,y)=>{hue=x*360;Refresh(true);});
            var palette=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=10};
            foreach(var swatch in new[]{"#FF4050","#FF8C40","#FFCC35","#20CE74","#35E4C3","#24BCFF","#3385FF","#985DFF","#F254AF","#F5F8FF"}){
                string rgb=swatch;
                var dot=Ui.Box(null,rgb,"#4BFFFFFF",6);dot.Background=Ui.Raw(rgb);dot.Width=27;dot.Height=26;
                var b=Ui.Button(dot,()=>Load(rgb),true).Name(rgb);b.Padding=new Thickness(0);b.Height=30;
                palette.Children.Add(b);
            }
            sample.Width=50;sample.Height=34;sample.VerticalAlignment=VerticalAlignment.Center;
            hex.Name("十六进制颜色");
            var current=Ui.Pair(Ui.Row(sample,hex.Gap(9)),Ui.Button("还原原色",()=>Load(original),true));
            apply=Ui.Primary("应用",()=>DialogResult=true);apply.Width=86;apply.Height=34;apply.IsDefault=true;
            var cancel=Ui.Button("取消",()=>DialogResult=false);cancel.Width=80;cancel.Height=34;cancel.IsCancel=true;
            var actions=Ui.Row(cancel,apply.Gap(10));actions.HorizontalAlignment=HorizontalAlignment.Right;
            var wrap=Ui.Col(head,area.Gap(0,16),spectrum.Gap(0,17),palette.Gap(0,14),current.Gap(0,14),actions.Gap(0,19));
            wrap.Width=336;
            Content=Ui.Box(wrap,Ui.Card,Ui.Border,0,21);
            hex.TextChanged+=(s,e)=>{
                if(updating)return;
                var rgb=Options.Hex(hex.Text,null);
                apply.IsEnabled=rgb!=null;
                if(rgb!=null)Load(rgb,false);
            };
            Load(start);
        }
        static double Clamp(double d){return Math.Max(0,Math.Min(1,d));}
        static void Drag(Canvas canvas,Action<double,double> update)
        {
            canvas.Cursor=Cursors.Cross;
            Action<MouseEventArgs> move=e=>{var p=e.GetPosition(canvas);update(Clamp(p.X/canvas.Width),Clamp(p.Y/canvas.Height));};
            canvas.MouseLeftButtonDown+=(s,e)=>{canvas.CaptureMouse();move(e);e.Handled=true;};
            canvas.MouseMove+=(s,e)=>{if(canvas.IsMouseCaptured)move(e);};
            canvas.MouseLeftButtonUp+=(s,e)=>{if(canvas.IsMouseCaptured){move(e);canvas.ReleaseMouseCapture();}};
        }
        internal static Color Hsv(double h,double s,double v)
        {
            double c=v*s,m=v-c,x=c*(1-Math.Abs((h/60)%2-1)),r=0,g=0,b=0;
            switch((int)(h/60)%6){
                case 0:r=c;g=x;break;case 1:r=x;g=c;break;case 2:g=c;b=x;break;
                case 3:g=x;b=c;break;case 4:r=x;b=c;break;case 5:r=c;b=x;break;
            }
            return Color.FromRgb((byte)Math.Round((r+m)*255),(byte)Math.Round((g+m)*255),(byte)Math.Round((b+m)*255));
        }
        void Load(string rgb,bool edit=true)
        {
            var color=Ui.Color(rgb);
            var c=System.Drawing.Color.FromArgb(color.R,color.G,color.B);
            hue=c.GetHue();double max=Math.Max(c.R,Math.Max(c.G,c.B)),min=Math.Min(c.R,Math.Min(c.G,c.B));
            value=max/255.0;saturation=max==0?0:1-min/max;
            Refresh(edit);
        }
        void Refresh(bool edit)
        {
            var color=Hsv(hue,saturation,value);
            Value=String.Format(CultureInfo.InvariantCulture,"#{0:X2}{1:X2}{2:X2}",color.R,color.G,color.B);
            area.Background=new LinearGradientBrush(Colors.White,Hsv(hue,1,1),0);
            Canvas.SetLeft(marker,saturation*area.Width-7.5);Canvas.SetTop(marker,(1-value)*area.Height-7.5);
            Canvas.SetLeft(pointer,hue/360*spectrum.Width-4.5);
            sample.Background=new SolidColorBrush(color);
            if(edit){updating=true;hex.Text=Value;updating=false;apply.IsEnabled=true;}
        }
    }
}
