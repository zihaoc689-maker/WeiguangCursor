using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Glow
{
    internal enum Role { Arrow,Text,Link,Busy,Work,Cross,Move,Help,No,Horizontal,Vertical,DownRight,DownLeft,Up,Pen,Pin,Person }

    internal static class Roles
    {
        public static readonly uint[] Id={32512,32513,32649,32514,32650,32515,32646,32651,32648,32644,32645,32642,32643,32516,32631,32671,32672};
        public static readonly string[] Name={"普通选择","文本选择","链接选择","忙碌","后台工作","精确选择","移动","帮助","不可用","水平调整","垂直调整","斜向调整 ↘","斜向调整 ↙","备用选择","手写","位置选择","人员选择"};
        public static readonly Role[] Visible={Role.Arrow,Role.Text,Role.Link,Role.Busy,Role.Work,Role.Cross,Role.Move,Role.Help,Role.No,Role.Horizontal,Role.Vertical,Role.DownRight,Role.DownLeft,Role.Up,Role.Pen,Role.Pin,Role.Person};
        public static readonly Role[] SystemRoles=Visible;
        public static Point Hot(Role r,int size)
        {
            double x=16,y=16;
            switch(r) {
                case Role.Arrow: case Role.Work: case Role.Help: x=2;y=2; break;
                case Role.Link: x=12.75;y=2; break;
                case Role.Up: x=16;y=2.2; break;
                case Role.Pen: x=3;y=29;break;
                case Role.Pin: case Role.Person:x=12.75;y=2;break;
            }
            return new Point(Math.Round(x*size/32),Math.Round(y*size/32));
        }
        public static int Frames(Role r,bool enabled)
        {
            if(!enabled)return 1;
            if(r==Role.Busy||r==Role.Work)return 20;
            if(r==Role.Help||r==Role.Link||r==Role.Move)return 12;
            return 1;
        }
    }

    // UI thumbnails and native cursors are drawn from the same 32-unit geometry.
    // Drawing is thread-local, with no dependencies on an installed icon font.
    internal sealed partial class Art
    {
        [ThreadStatic] static Dictionary<string,Geometry> geometries;
        readonly DrawingContext g;
        readonly Color c;
        readonly Brush accent,edge,ink,light,snow,shine;
        readonly bool small;
        static Color From(string rgb)
        {
            int v=Int32.Parse(rgb.TrimStart('#'),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return Color.FromRgb((byte)(v>>16),(byte)(v>>8),(byte)v);
        }
        static Color Mix(Color a,Color b,double k)
        {
            return Color.FromRgb((byte)(a.R+(b.R-a.R)*k),(byte)(a.G+(b.G-a.G)*k),(byte)(a.B+(b.B-a.B)*k));
        }
        static Brush B(string hex) { return new SolidColorBrush(From(hex)); }
        static LinearGradientBrush Grad(Color a,Color b,Color d)
        {
            var brush=new LinearGradientBrush(a,d,new Point(.24,0),new Point(.84,1));
            brush.GradientStops.Add(new GradientStop(b,.57));
            return brush;
        }
        static Pen P(Brush brush,double thickness)
        {
            return brush==null?null:new Pen(brush,thickness) {LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        }
        static Geometry PathFor(string path)
        {
            if(geometries==null)geometries=new Dictionary<string,Geometry>();
            Geometry gg;
            if(!geometries.TryGetValue(path,out gg)){
                gg=Geometry.Parse(path);gg.Freeze();geometries.Add(path,gg);
            }
            return gg;
        }
        void Shape(string d,Brush fill,Brush stroke=null,double width=0) {g.DrawGeometry(fill,P(stroke,width),PathFor(d));}
        void Line(string d,Brush stroke,double width) {Shape(d,null,stroke,width);}
        void Twin(string d,double w) {Line(d,ink,w+2.4);Line(d,light,w);}
        void Dot(double x,double y,double r,Brush fill,Brush stroke=null,double w=0)
        {g.DrawEllipse(fill,P(stroke,w),new Point(x,y),r,r);}
        void White(string d){Shape(d,snow,ink,1.58);}
        Art(DrawingContext dc,string color,int size)
        {
            g=dc; c=From(color);small=size<=60;
            ink=B("#101B2F");light=B("#F7FBFF");
            snow=Grad(Colors.White,From("#F6F8FD"),From("#CCD6E4"));
            edge=new SolidColorBrush(Mix(c,From("#0c1825"),.42));
            accent=new SolidColorBrush(c);
            shine=Grad(Mix(c,Colors.White,.45),c,Mix(c,Colors.Black,.12));
        }
        void Arrow(int type)
        {
            if(type>=4){EditionArrow(type);return;}
            switch(type)
            {
                case 0:
                    White("M2 2L20.8 20.4H13.35L17.05 28.25L12.25 30.45L8.6 22.48L2 28.5Z");
                    Line("M3 25.6V4.35L18.65 19.55",Brushes.White,.45);
                    const string stripe="M10.91 21.21L13.70 27.24";
                    Line(stripe,edge,small?3.16:2.70);
                    Line(stripe,accent,small?2.6:2.08);
                    break;
                case 1:
                    const string wing="M2 2L29.7 22.9C17.45 19.55 16.7 19.72 11.35 30.05Z";
                    var metal=new LinearGradientBrush(From("#111b2f"),From("#152138"),new Point(.3,.94),new Point(.8,.16));
                    metal.GradientStops.Add(new GradientStop(From("#435169"),.45));
                    metal.GradientStops.Add(new GradientStop(From("#152135"),.73));
                    Shape(wing,metal,ink,2.32); Line(wing,snow,1.34);
                    Shape("M11.4 27.65Q14.9 18.05 17.5 18.55L26.3 21.35C17.6 18.7 16.3 18.15 11.4 27.65Z",ink);
                    if(small) Shape("M10.16 9.57L25.9 20.7L15.05 18.12Z",accent,ink,.32);
                    else {
                        Shape("M11.1 10L25.8 20.65L16.65 18.21Z",shine,ink,.52);
                        Line("M13.52 12.02L24.33 19.95",new SolidColorBrush(Mix(c,Colors.White,.62)),.35);
                    }
                    break;
                case 2:
                    White("M2 2Q3.6 .92 5.72 2.58L25 17.74C28.85 20.87 27.83 24.05 23.42 24.16Q15.77 24.19 10.29 29.09C7.98 31.12 5.86 30.06 5.33 26.74L1.67 4.43Q1.36 2.76 2 2Z");
                    Line("M3.18 3.13Q4.04 2.67 6.63 4.93L24.26 18.72",Brushes.White,1.02);
                    var gem=new RadialGradientBrush(Mix(c,Colors.White,.6),c){GradientOrigin=new Point(.33,.22),RadiusX=.66,RadiusY=.66};
                    gem.GradientStops.Add(new GradientStop(c,.62));
                    Dot(19.94,19.78,small?2.94:2.68,gem,edge,.53);
                    Dot(19.15,18.8,.57,Brushes.White);
                    break;
                default:
                    const string arc="M2.5 2.5L27.75 22.7Q28.15 23.35 27.3 23.27Q14.38 20.5 5.92 29.13Q5.36 29.74 5.25 28.78Z";
                    Line(arc,ink,4.28);Line(arc,snow,2.65);
                    Line("M9.24 26.38Q14.58 22.53 21.38 22.57",edge,2.76);
                    Line("M9.24 26.38Q14.58 22.53 21.38 22.57",accent,2.32);
                    break;
            }
        }
        void Spinner(double x,double y,double r,double w,double phase)
        {
            Dot(x,y,r,null,ink,w+2.18);Dot(x,y,r,null,light,w);
            g.PushTransform(new RotateTransform(phase*360,x,y));
            var stream=new StreamGeometry();
            using(var cc=stream.Open()){
                cc.BeginFigure(new Point(x-r*.88,y+r*.475),false,false);
                cc.ArcTo(new Point(x+r*.84,y-r*.54),new Size(r,r),0,false,SweepDirection.Clockwise,true,true);
            }
            g.DrawGeometry(null,P(edge,w+.13),stream);g.DrawGeometry(null,P(accent,w*.83),stream);
            Dot(x+r*.84,y-r*.54,w*.31,new SolidColorBrush(Mix(c,Colors.White,.75)));
            g.Pop();
        }
        void Hand(double pulse)
        {
            White("M10.47 16.95V4.68C10.47 .82 15.05 .82 15.05 4.67V12.6C15.05 10.35 19.39 10.13 19.39 13.07V14.34C19.39 11.75 23.65 11.67 23.65 14.64V16.11C24.2 14.02 27.87 14.61 27.87 17.47V20.02Q27.87 23.96 24.86 27.56V29.91H11.56L11.22 27.3C6.65 23.21 6.85 20.83 3.68 17.75C1.35 14.65 4.46 12.43 6.99 14.54L10.47 17.91Z");
            Line("M15.05 11.9V15.55M19.39 13.6V16.32M23.64 15.7V17.08",B("#354356"),1.2);
            Shape("M11.48 26.55H24.93V29.61H11.48Z",new SolidColorBrush(Mix(c,Colors.White,.36*pulse)),ink,1.16);
        }
        void Draw(int type,Role role,double phase)
        {
            double pulse=.5-.5*Math.Cos(2*Math.PI*phase);
            if(type>=4&&EditionRole(type,role,phase,pulse))return;
            if(type>=1&&type<=3&&ThemeRole(type,role,phase,pulse))return;
            switch(role){
                case Role.Arrow:Arrow(type);break;
                case Role.Text:
                    Twin("M10.35 3Q15.92 3 16 6Q16.2 3 21.65 3M16 6V26M10.35 29Q15.92 29 16 26Q16.2 29 21.65 29",1.85);
                    Line("M16 11.2V20.8",edge,2.6);Line("M16 11.2V20.8",accent,2);break;
                case Role.Link:Hand(pulse);break;
                case Role.Busy:Spinner(16,16,10.7,4.18,phase);break;
                case Role.Work:
                    g.PushTransform(new ScaleTransform(.81,.81,2,2));Arrow(type);g.Pop();
                    Spinner(24,23.95,5.34,2.72,phase);break;
                case Role.Cross:
                    Twin("M2.5 16H10.1M21.9 16H29.5M16 2.5V10.1M16 21.9V29.5",1.59);
                    Dot(16,16,2.52,accent,ink,1.24);break;
                case Role.Move:
                    Twin("M16 3V29M3 16H29M11.9 7L16 2.9L20.1 7M11.9 25L16 29.1L20.1 25M7 12L2.9 16L7 20M25 12L29.1 16L25 20",1.81);
                    Dot(16,16,2.5+pulse*.97,accent,ink,1.2);break;
                case Role.Help:
                    g.PushTransform(new ScaleTransform(.8,.8,2,2));Arrow(type);g.Pop();
                    g.PushTransform(new ScaleTransform(.94+pulse*.07,.94+pulse*.07,23.95,23.01));
                    Dot(23.95,23.01,7.08,accent,ink,1.44);
                    var f=c.R*.3+c.G*.58+c.B*.12>133?ink:light;
                    Line("M21.72 20.9C21.98 18.28 26.9 18.28 26.35 21.39C25.98 23.29 24 22.46 24 24.65",f,1.84);
                    Dot(24,27,1,f);g.Pop();break;
                case Role.No:
                    Dot(16,16,11.1,null,ink,5.6);Line("M8.31 8.28L23.64 23.77",ink,5.6);
                    Dot(16,16,11.1,null,accent,3.2);Line("M8.31 8.28L23.64 23.77",accent,3.2);
                    Dot(16,16,13.04,null,light,.63);break;
                case Role.Horizontal: case Role.Vertical: case Role.DownRight: case Role.DownLeft:
                    g.PushTransform(new RotateTransform(role==Role.Horizontal?0:role==Role.Vertical?90:role==Role.DownRight?45:135,16,16));
                    Twin("M3 16H29M8.45 10.46L2.8 16L8.45 21.54M23.55 10.46L29.2 16L23.55 21.54",2.35);
                    Line("M12.25 16H19.75",accent,2.65);
                    g.Pop();break;
                case Role.Up:
                    White("M16 2L27 15H19.4V29.5H12.6V15H5Z");
                    Line("M16 17V26",accent,3.3);break;
                case Role.Pen:
                    White("M2.5 29.5L5 20L23 2Q24 1 25 2L30 7Q31 8 30 9L12 27Z");
                    Line("M7 19L13 25",ink,1.3);Line("M11 19.7L24 6.7",accent,2.6);break;
                case Role.Pin: case Role.Person:
                    Hand(0);
                    if(role==Role.Pin) {
                        Shape("M24 15C22.8 13.3 18.5 9 18.5 6A5.5 5.5 0 1 1 29.5 6C29.5 9 25.4 13.3 24 15Z",accent,ink,1.14);Dot(24,6,1.8,light);
                    } else {Dot(24,4.7,3.24,accent,ink,1.15);Shape("M18.5 14C18.5 6.5 29.5 6.5 29.5 14Z",accent,ink,1.15);}
                    break;
            }
        }

        public static BitmapSource Raster(int type,Role role,string rgb,int size,double phase=0)
        {
            int factor=size<=56?3:size<=128?2:1;
            int p=size*factor;
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){
                dc.PushTransform(new ScaleTransform(p/32.0,p/32.0));
                new Art(dc,rgb,size).Draw(type,role,phase);
                dc.Pop();
            }
            var rt=new RenderTargetBitmap(p,p,96,96,PixelFormats.Pbgra32);
            rt.Render(visual);
            var hi=new byte[p*p*4];
            rt.CopyPixels(hi,p*4,0);
            // Store straight-alpha BGRA in Windows CUR and premultiply only once
            // when Windows renders it. Downsample in premultiplied color space.
            var pixels=new byte[size*size*4];
            for(int y=0,i=0;y<size;y++)for(int x=0;x<size;x++,i+=4){
                int b=0,g=0,r=0,a=0;
                for(int j=0;j<factor;j++){
                    int k=((y*factor+j)*p+x*factor)*4;
                    for(int l=0;l<factor;l++){
                        b+=hi[k++];g+=hi[k++];r+=hi[k++];a+=hi[k++];
                    }
                }
                if(a==0)continue;
                pixels[i]=(byte)Math.Min(255,(255*b+a/2)/a);
                pixels[i+1]=(byte)Math.Min(255,(255*g+a/2)/a);
                pixels[i+2]=(byte)Math.Min(255,(255*r+a/2)/a);
                pixels[i+3]=(byte)((a+factor*factor/2)/(factor*factor));
            }
            var bmp=BitmapSource.Create(size,size,96,96,PixelFormats.Bgra32,null,pixels,size*4);
            bmp.Freeze();return bmp;
        }
    }
}
