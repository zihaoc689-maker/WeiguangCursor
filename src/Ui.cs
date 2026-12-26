using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Reflection;
using System.Collections.Generic;

namespace Glow
{
    internal static partial class Ui
    {
        internal const string Bg="#0B111B",Card="#141D2B",Border="#293546",Dim="#98A9BF",Fg="#ECF2FA",Green="#50E3C0",Active="#173534",Soft="#223044",Dark="#0C1421";
        public static ResourceDictionary Theme()
        {
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
                using(var reader=new StreamReader(s)){
                string xaml=reader.ReadToEnd();
                if(Light)xaml=System.Text.RegularExpressions.Regex.Replace(xaml,@"#[a-fA-F0-9]{6,8}\b",m=>Tone(m.Value));
                return (ResourceDictionary)XamlReader.Parse(xaml);
            }
        }
        public static BitmapFrame Icon()
        {
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Glow.ico"))
                return BitmapFrame.Create(s,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
        }
        public static void PrepareWindow(Window w,bool resizable=true)
        {
            w.Icon=Icon();
            w.SetResourceReference(FrameworkElement.StyleProperty,typeof(Window));
            w.WindowStyle=WindowStyle.None;w.ResizeMode=resizable?ResizeMode.CanResize:ResizeMode.NoResize;
            WindowChrome.SetWindowChrome(w,new WindowChrome {
                CaptionHeight=0,ResizeBorderThickness=new Thickness(resizable?6:0),GlassFrameThickness=new Thickness(0),
                CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false
            });
            w.SourceInitialized+=(s,e)=>{
                try {
                    var hwnd=new WindowInteropHelper(w).Handle;
                    int dark=Light?0:1,round=2;
                    Native.DwmSetWindowAttribute(hwnd,20,ref dark,4);
                    Native.DwmSetWindowAttribute(hwnd,33,ref round,4);
                }catch{}
            };
        }
        public static readonly FontFamily Mono=new FontFamily("Cascadia Mono, Consolas");
        static readonly Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
        public static Color Color(string hex) { return (Color)ColorConverter.ConvertFromString(hex); }
        public static SolidColorBrush B(string hex)
        {
            if(hex==null)return null;
            hex=Tone(hex);
            SolidColorBrush b;
            if(!brushes.TryGetValue(hex,out b)){
                b=new SolidColorBrush(Color(hex));b.Freeze();
                if(brushes.Count>400)brushes.Clear();
                brushes[hex]=b;
            }
            return b;
        }
        public static TextBlock Text(string s,double size=13,string color=Fg,bool bold=false,bool wrap=false)
        {
            return new TextBlock {Text=s,FontSize=size,Foreground=B(color),VerticalAlignment=VerticalAlignment.Center,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=wrap?TextWrapping.Wrap:TextWrapping.NoWrap};
        }
        public static System.Windows.Controls.Border Box(UIElement child,string bg=Card,string border=Border,double radius=12,double pad=0)
        {
            return new System.Windows.Controls.Border {Child=child,Background=B(bg),BorderBrush=B(border),
                BorderThickness=new Thickness(border==null?0:1),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};
        }
        public static StackPanel Row(params UIElement[] children)
        {
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            foreach(var ch in children)row.Children.Add(ch);return row;
        }
        public static StackPanel Col(params UIElement[] children)
        {
            var col=new StackPanel{Orientation=Orientation.Vertical};
            foreach(var ch in children)col.Children.Add(ch);return col;
        }
        public static Grid Grid(string rows,string cols)
        {
            var g=new Grid();
            foreach(var r in rows.Split(','))g.RowDefinitions.Add(new RowDefinition{Height=Part(r)});
            foreach(var c in cols.Split(','))g.ColumnDefinitions.Add(new ColumnDefinition{Width=Part(c)});
            return g;
        }
        static GridLength Part(string p)
        {
            if(p=="a")return GridLength.Auto;
            if(p.EndsWith("*"))return new GridLength(p.Length==1?1:double.Parse(p.TrimEnd('*'),System.Globalization.CultureInfo.InvariantCulture),GridUnitType.Star);
            return new GridLength(double.Parse(p,System.Globalization.CultureInfo.InvariantCulture));
        }
        public static void Put(this Grid g,UIElement child,int r=0,int c=0,int rs=1,int cs=1)
        {
            System.Windows.Controls.Grid.SetRow(child,r);System.Windows.Controls.Grid.SetColumn(child,c);
            System.Windows.Controls.Grid.SetRowSpan(child,rs);System.Windows.Controls.Grid.SetColumnSpan(child,cs);
            g.Children.Add(child);
        }
        public static T Gap<T>(this T el,double l=0,double t=0,double r=0,double b=0) where T:FrameworkElement
        {el.Margin=new Thickness(l,t,r,b);return el;}
        public static T Name<T>(this T el,string value) where T:FrameworkElement
        { AutomationProperties.SetName(el,value); return el; }
        public static Grid Pair(UIElement left,UIElement right,double h=0)
        {
            var g=Grid("*","*,a");g.Put(left);g.Put(right,0,1);if(h>0)g.MinHeight=h;return g;
        }
        public static Button Button(object content,Action click=null,bool quiet=false)
        {
            var b=new Button{Content=content};
            if(quiet){b.Background=Brushes.Transparent;b.BorderBrush=Brushes.Transparent;}
            if(click!=null)b.Click+=(s,e)=>click();
            return b;
        }
        public static void Selected(Button b,bool active,bool accent=false)
        {
            b.Background=active?B(accent?Active:"#2A394E"):Brushes.Transparent;
            b.BorderBrush=active&&accent?B("#356D68"):Brushes.Transparent;
            b.Foreground=B(active?(accent?Green:Fg):"#AABBD0");
        }
        public static Button Primary(string content,Action click)
        {
            var b=Button(content,click);b.Background=B(Green);b.Foreground=B("#102523");
            b.FontWeight=FontWeights.SemiBold;b.BorderBrush=Brushes.Transparent;return b;
        }
        public static FrameworkElement Glyph(string path,double size=16,string stroke=Fg,double width=1.6)
        {
            var box=new Viewbox{Width=size,Height=size,Stretch=Stretch.Uniform};
            var canvas=new Canvas{Width=24,Height=24};
            var p=new System.Windows.Shapes.Path { Data=Geometry.Parse(path),Stroke=B(stroke),StrokeThickness=width,Fill=Brushes.Transparent,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round };
            canvas.Children.Add(p);box.Child=canvas;return box;
        }
        public static FrameworkElement Logo()
        {
            var image=Picture(32);
            image.Source=Brand.Raster(96);
            return image;
        }
        public static Ellipse Dot(double size,string hex){return new Ellipse{Width=size,Height=size,Fill=B(hex),VerticalAlignment=VerticalAlignment.Center};}
        public static System.Windows.Controls.Border Line(){return new System.Windows.Controls.Border{Height=1,Background=B(Border)};}
        public static void Dragger(FrameworkElement area,Window w,bool zoom=false)
        {
            area.MouseLeftButtonDown+=(s,e)=>{
                if(e.ChangedButton!=MouseButton.Left)return;
                if(e.ClickCount==2&&zoom){w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;return;}
                if(e.ButtonState==MouseButtonState.Pressed){try{w.DragMove();}catch(InvalidOperationException){}}
            };
        }
        public static void Tip(FrameworkElement e,string text)
        {e.ToolTip=text;ToolTipService.SetInitialShowDelay(e,360);ToolTipService.SetShowDuration(e,8000);}
        public static Image Picture(double size)
        {var n=new Image{Width=size,Height=size,Stretch=Stretch.Uniform};RenderOptions.SetBitmapScalingMode(n,BitmapScalingMode.HighQuality);return n;}
    }

    internal sealed class Segments:Border
    {
        public readonly Button[] Buttons;
        readonly bool accent;
        public int Value {get;private set;}
        public Segments(string[] labels,int selected,Action<int> change,double height=34,double size=12.5,bool highlight=false)
        {
            accent=highlight;
            Background=Ui.B(Ui.Dark);CornerRadius=new CornerRadius(9);Padding=new Thickness(3);
            Height=height;VerticalAlignment=VerticalAlignment.Center;
            var row=new UniformGrid{Rows=1,Columns=labels.Length};
            Buttons=new Button[labels.Length];
            for(int i=0;i<labels.Length;i++){
                int j=i;
                var b=Ui.Button(labels[i],()=>{if(Value==j)return;Select(j);change?.Invoke(j);},true);
                b.Padding=new Thickness(3,0,3,1);b.FontSize=size;
                b.Margin=new Thickness(1,0,1,0);Buttons[i]=b;
                row.Children.Add(b);
            }
            Child=row;Select(selected);
        }
        public void Select(int i)
        {
            Value=i;for(int j=0;j<Buttons.Length;j++)Ui.Selected(Buttons[j],j==i,accent);
        }
    }
}
