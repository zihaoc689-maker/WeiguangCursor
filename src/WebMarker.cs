using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using WF=System.Windows.Forms;

namespace Glow
{
    // A second tiny surface keeps the fixed origin independent of the
    // moving arrow, even if they are far apart on a high-DPI monitor.
    internal sealed class WebMarker:WF.NativeWindow,IDisposable
    {
        readonly LayerSurface badge;
        readonly PanArt art=new PanArt();
        internal WebMarker()
        {
            CreateHandle(new WF.CreateParams {Caption="微光 · 滚动起点",X=-32000,Y=-32000,Width=1,Height=1,
                Style=unchecked((int)0x80000000),ExStyle=0x80000|0x20|0x80|0x8000000|8});
            badge=new LayerSurface(Handle);
        }
        protected override void WndProc(ref WF.Message m)
        {
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
            base.WndProc(ref m);
        }
        internal static Rectangle Box(Native.Pt center,double extent)
        {
            int r=(int)Math.Ceiling(extent)+3;
            return new Rectangle(center.X-r,center.Y-r,2*r,2*r);
        }
        internal static void Arrow(Graphics g,Native.Pt p,int dir,float zoom,Color accent,Color outline)
        {
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TranslateTransform(p.X,p.Y);
            g.RotateTransform(dir*90f);g.ScaleTransform(zoom,zoom);
            var points=new[]{new PointF(0,-10),new PointF(8.5f,7),new PointF(0,3.6f),new PointF(-8.5f,7)};
            using(var edge=new Pen(outline,2.6f){LineJoin=LineJoin.Round})
            using(var brush=new SolidBrush(accent)){
                g.DrawPolygon(edge,points);g.FillPolygon(brush,points);
            }
            g.Restore(state);
        }
        internal void Draw(LayerSurface pointer,WebMotion motion,Native.Pt pt,long now,FxConfig cfg)
        {
            var o=cfg.O;var center=motion.Site.Point;
            var accent=o.PanFollow?cfg.Color:FxConfig.Parse(o.PanColor);
            int dir=motion.Direction(pt);
            float z=cfg.Zoom,side=o.PanSize*z;
            float wave=o.PanAnimated?(float)(.5-.5*Math.Cos((now-motion.Start)*Math.PI*2/o.PanPeriod)):0;
            var box=Box(center,side*.62);
            int face=dir<0&&!motion.Y?5:dir;
            art.Draw(badge.Begin(box),o,accent,center.X,center.Y,side,face,wave);
            badge.Commit(box);
            double dx=pt.X-center.X,dy=pt.Y-center.Y;
            if(dir<0||dx*dx+dy*dy<Math.Pow(side*.54+7*z,2)){
                pointer.Hide();return;
            }
            var area=Box(pt,15*z);
            var edge=accent.GetBrightness()>.53f?Color.FromArgb(20,30,47):Color.White;
            Arrow(pointer.Begin(area),pt,dir,z,accent,edge);
            pointer.Commit(area,(byte)Math.Max(70,255*o.PanPower/100));
        }
        internal void Hide(){badge.Hide();}
        public void Dispose(){art.Dispose();badge.Dispose();DestroyHandle();}
    }
}
