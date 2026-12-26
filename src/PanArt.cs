using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using G=System.Drawing;
using M=System.Windows.Media;
using W=System.Windows;

namespace Glow
{
    // The same compact vector paths are exported to the optional web adapter.
    // Origin (32,32) is the exact centre, positive rotation is clockwise.
    internal sealed class PanArt:IDisposable
    {
        const string Round="M32 3 A29 29 0 1 1 31.99 3 Z";
        const string Dot="M32 26.5 A5.5 5.5 0 1 1 31.99 26.5 Z";
        const string Triangle="M32 10 L42 21 H22 Z";
        const string Diamond="M32 25 L39 32 L32 39 L25 32 Z";
        // Plate, arrow, core, inlay, background, foreground, border, border width.
        internal static readonly string[][] All={
            new[]{Round,Triangle,Dot,"","#FAFCFF","#182138","#182138","2.6"},
            new[]{"M32 3 L53 11 L61 31 L53 51 L32 61 L11 51 L3 31 L11 11 Z",
                "M15 17 L32 9 L49 17 L39 22 L32 17 L25 22 Z",Diamond,
                "M8 27 L19 32 L8 37 Z M56 27 L45 32 L56 37 Z","#141C30","#FAFCFF","#EAF2FF","2.6"},
            new[]{"M32 3 C47 3 58 21 58 34 A26 26 0 1 1 6 34 C6 21 17 3 32 3 Z",
                "M22 21 Q20 19 23 16 L29 11 Q32 8 35 11 L41 16 Q44 19 42 21 Q40 23 37 21 L32 17 L27 21 Q24 23 22 21 Z",
                "M32 25 C41 33 38 39 32 39 C26 39 23 33 32 25 Z",
                "M12 27 Q8 39 19 46 Q12 35 16 28 Z","#ECFAFF","#203758","#294266","2.5"},
            new[]{Round,"M20 21 L32 9 L44 21 L41 24 L32 15 L23 24 Z",
                "M32 25 A7 7 0 1 1 31.99 25 Z M32 29 A3 3 0 1 0 32.01 29 Z",
                "M5 26 H10 V38 H5 Z M54 26 H59 V38 H54 Z","#172234","#F4FAFF","#ECF8FF","2.1"},
            new[]{"M32 2 L61 32 L32 62 L3 32 Z",
                "M21 23 L32 9 L43 23 L32 19 Z",Diamond,
                "M32 9 L43 23 L32 19 Z M32 55 L21 41 L32 45 Z","#FCFAF4","#303045","#292842","2.3"},
            new[]{"M32 3 Q58 10 60 32 Q57 54 32 61 Q6 54 4 32 Q7 10 32 3 Z",
                "M18 23 L32 8 L46 22 L32 18 Z",
                "M32 24 L39 32 L32 40 L25 32 Z M32 29 A3 3 0 1 0 32.01 29 Z",
                "M9 30 L24 32 L9 34 Z M55 30 L40 32 L55 34 Z","#161D25","#FDF8ED","#FDF8ED","2.4"},
            new[]{"M16 4 H48 V8 H56 V16 H60 V48 H56 V56 H48 V60 H16 V56 H8 V48 H4 V16 H8 V8 H16 Z",
                "M28 10 H36 V14 H40 V18 H44 V22 H20 V18 H24 V14 H28 Z",
                "M26 26 H38 V38 H26 Z","M9 30 H17 V34 H9 Z M47 30 H55 V34 H47 Z","#FCFCFF","#1B2135","#1B2135","3"},
            new[]{"M6 28 Q6 4 32 4 H58 V36 Q58 60 32 60 H6 Z",
                "M17 22 Q20 12 32 10 Q44 12 47 22 Q37 23 32 16 Q27 23 17 22 Z",
                "M25 39 Q23 26 39 25 Q41 39 25 39 Z",
                "M12 28 Q20 28 20 36 Q11 36 12 28 Z M52 36 Q44 36 44 28 Q53 28 52 36 Z",
                "#EFFCF4","#174037","#174037","2.6"}
        };
        static M.SolidColorBrush B(string rgb)
        {
            var c=FxConfig.Parse(rgb);
            var b=new M.SolidColorBrush(M.Color.FromRgb(c.R,c.G,c.B));b.Freeze();return b;
        }
        internal static BitmapSource Raster(int family,string accent,int size,int dir=-1)
        {
            var set=All[family];var fg=B(set[5]);var key=B(accent);var vis=new DrawingVisual();
            using(var dc=vis.RenderOpen()){
                dc.PushTransform(new ScaleTransform(size/64.0,size/64.0));
                var pen=new M.Pen(B(set[6]),double.Parse(set[7],System.Globalization.CultureInfo.InvariantCulture)){LineJoin=PenLineJoin.Round};
                dc.DrawGeometry(B(set[4]),pen,Geometry.Parse(set[0]));
                if(dir<0||dir%2==0)if(set[3]!="")dc.DrawGeometry(key,null,Geometry.Parse(set[3]));
                for(int i=0;i<4;i++){
                    if((dir<0?0:dir%2)!=i%2)continue;
                    dc.PushTransform(new RotateTransform(i*90,32,32));
                    dc.DrawGeometry(i==dir?key:fg,null,Geometry.Parse(set[1]));dc.Pop();
                }
                dc.DrawGeometry(key,null,Geometry.Parse(set[2]));dc.Pop();
            }
            var bmp=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
            bmp.Render(vis);bmp.Freeze();return bmp;
        }
        G.Bitmap image;
        int lastFamily=-1,lastDir=-2,lastRgb;
        ImageAttributes attributes;
        readonly ColorMatrix matrix=new ColorMatrix();
        internal void Draw(Graphics g,Look o,G.Color color,float x,float y,float side,int dir,float wave)
        {
            int family=o.PanFamily<0?o.Shape:o.PanFamily;
            int size=Math.Max(64,Math.Min(512,(int)Math.Ceiling(side*2)));
            if(image==null||image.Width!=size||lastFamily!=family||lastDir!=dir||lastRgb!=color.ToArgb()){
                image?.Dispose();image=null;var source=Raster(family,"#"+(color.ToArgb()&0xffffff).ToString("X6"),size,dir);
                image=new G.Bitmap(size,size,G.Imaging.PixelFormat.Format32bppPArgb);
                var data=image.LockBits(new Rectangle(0,0,size,size),ImageLockMode.WriteOnly,G.Imaging.PixelFormat.Format32bppPArgb);
                try{source.CopyPixels(W.Int32Rect.Empty,data.Scan0,data.Stride*size,data.Stride);}
                finally{image.UnlockBits(data);}
                lastFamily=family;lastDir=dir;lastRgb=color.ToArgb();
            }
            if(attributes==null)attributes=new ImageAttributes();
            matrix.Matrix33=o.PanPower*.01f*(1-.08f*wave);attributes.SetColorMatrix(matrix);
            float a=side*(.5f+.028f*wave);
            var old=g.InterpolationMode;
            g.InterpolationMode=G.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(image,new[]{new PointF(x-a,y-a),new PointF(x+a,y-a),new PointF(x-a,y+a)},
                new RectangleF(0,0,size,size),GraphicsUnit.Pixel,attributes);
            g.InterpolationMode=old;
        }
        internal void Clear(){image?.Dispose();image=null;attributes?.Dispose();attributes=null;}
        public void Dispose(){Clear();}
    }
}
