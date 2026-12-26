using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Glow
{
    // No access to URLs, text, values, browser profiles, or the DOM.
    // Check the visible content window and its control types on a worker.
    internal sealed class PanSite
    {
        internal IntPtr Frame,View;
        internal uint Process;
        internal Native.Pt Point;
        internal Native.Rect Bounds;
        internal bool Horizontal,Vertical;
        internal long Checked;
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Native.Pt p);
        [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr window,uint level);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
        static string Class(IntPtr h)
        {
            var sb=new StringBuilder(100);
            return Native.GetClassName(h,sb,100)>0?sb.ToString():"";
        }
        internal static bool Browser(IntPtr root,Options o,InputProbe probe)
        {
            if(root==IntPtr.Zero||!o.BrowserPan||Class(root)!="Chrome_WidgetWin_1")return false;
            string app=probe.ProcessName(root);
            return o.PanChrome&&String.Equals(app,"chrome",StringComparison.OrdinalIgnoreCase)||
                o.PanEdge&&String.Equals(app,"msedge",StringComparison.OrdinalIgnoreCase);
        }
        internal static bool Contains(Native.Rect rect,Native.Pt p)
        {
            return p.X>=rect.L&&p.Y>=rect.T&&p.X<rect.R&&p.Y<rect.B;
        }
        internal static bool FitsMessage(Native.Pt p)
        {
            return p.X>=short.MinValue&&p.X<=short.MaxValue&&p.Y>=short.MinValue&&p.Y<=short.MaxValue;
        }
        internal static PanSite Target(IntPtr root,Native.Pt p)
        {
            if(root==IntPtr.Zero||!FitsMessage(p))return null;
            IntPtr view=WindowFromPoint(p);
            uint a,b;Native.Rect r;
            if(view==IntPtr.Zero||GetAncestor(view,2)!=root||Class(view)!="Chrome_RenderWidgetHostHWND"||
               !IsWindowVisible(view)||!Native.GetWindowRect(view,out r)||!Contains(r,p))return null;
            if(Native.GetWindowThreadProcessId(root,out a)==0||Native.GetWindowThreadProcessId(view,out b)==0||a!=b)return null;
            return new PanSite{Frame=root,View=view,Process=a,Point=p,Bounds=r};
        }
        internal bool StillHere(Native.Pt p)
        {
            Native.Rect r;uint a,b;
            return Contains(Bounds,p)&&WindowFromPoint(p)==View&&IsWindowVisible(View)
                &&Native.GetWindowThreadProcessId(Frame,out a)!=0&&a==Process
                &&Native.GetWindowThreadProcessId(View,out b)!=0&&b==Process
                &&GetAncestor(View,2)==Frame&&Native.GetWindowRect(View,out r)
                &&r.L==Bounds.L&&r.T==Bounds.T&&r.R==Bounds.R&&r.B==Bounds.B;
        }
        internal PanSite At(Native.Pt p)
        {
            var copy=(PanSite)MemberwiseClone();copy.Point=p;return copy;
        }
        internal bool Near(IntPtr frame,Native.Pt p,long now)
        {
            return Frame==frame&&Math.Abs(Point.X-p.X)<=2&&Math.Abs(Point.Y-p.Y)<=2&&
                now>=Checked&&now-Checked<=650&&(Vertical||Horizontal);
        }
        static bool Content(ControlType kind)
        {
            return kind==ControlType.Document||kind==ControlType.Text||kind==ControlType.Group||
                kind==ControlType.Pane||kind==ControlType.ListItem||kind==ControlType.List||
                kind==ControlType.Table||kind==ControlType.DataItem||kind==ControlType.Image;
        }
        bool ReadAxes(out bool x,out bool y)
        {
            x=y=false;
            var obj=AutomationElement.FromPoint(new System.Windows.Point(Point.X,Point.Y));
            for(int i=0;i<18&&obj!=null;i++){
                var kind=obj.Current.ControlType;
                if(!Content(kind)||obj.Current.IsPassword||!obj.Current.IsEnabled)return false;
                if(kind!=ControlType.Document&&((bool)obj.GetCurrentPropertyValue(AutomationElement.IsInvokePatternAvailableProperty)
                    ||(bool)obj.GetCurrentPropertyValue(AutomationElement.IsValuePatternAvailableProperty)))return false;
                object pattern;
                if(obj.TryGetCurrentPattern(ScrollPattern.Pattern,out pattern)){
                    var info=((ScrollPattern)pattern).Current;
                    x|=info.HorizontallyScrollable;y|=info.VerticallyScrollable;
                }
                if(kind==ControlType.Document)return x||y;
                obj=TreeWalker.RawViewWalker.GetParent(obj);
            }
            return false;
        }
        internal bool Confirm()
        {
            // Chromium can return a cached hit on the first query. Require
            // two consistent non-interactive results at this same point.
            bool x,y,xx,yy;
            if(!ReadAxes(out x,out y)){
                // The first accessibility request may precede the document.
                Thread.Sleep(52);
                if(!StillHere(Point)||!ReadAxes(out x,out y))return false;
            }
            Thread.Sleep(28);
            if(!StillHere(Point)||!ReadAxes(out xx,out yy)||x!=xx||y!=yy)return false;
            Horizontal=x;Vertical=y;Checked=Scene.Now;return true;
        }
        internal static IntPtr Packed(Native.Pt p)
        {
            return new IntPtr(unchecked((p.X&65535)|(p.Y<<16)));
        }
        internal bool Scroll(int dx,int dy)
        {
            // Send only to the top-level browser window, exactly once.
            // Forwarding to the child as well doubles wheel deltas on Chromium.
            var at=Packed(Point);
            if(dy!=0&&!Native.PostMessage(Frame,0x020a,new IntPtr(-dy<<16),at))return false;
            if(dx!=0&&!Native.PostMessage(Frame,0x020e,new IntPtr(dx<<16),at))return false;
            return true;
        }
    }

    internal sealed class WebMotion
    {
        internal readonly PanSite Site;
        internal readonly long Start;
        internal readonly int Mode;
        internal readonly float Zoom;
        internal readonly int Dead;
        internal readonly bool X,Y;
        long last;
        double carryX,carryY;
        internal WebMotion(PanSite site,long now,FxConfig cfg)
        {
            Site=site;Start=last=now;Mode=cfg.O.PanMode;Zoom=cfg.Zoom;Dead=cfg.O.PanDeadzone;
            X=site.Horizontal&&cfg.O.PanHorizontal;Y=site.Vertical;
        }
        internal int Direction(Native.Pt p)
        {
            int x=X?p.X-Site.Point.X:0,y=Y?p.Y-Site.Point.Y:0;
            if(Math.Max(Math.Abs(x),Math.Abs(y))<=Dead*Zoom)return -1;
            if(Math.Abs(x)>Math.Abs(y))return x<0?3:1;
            return y<0?0:2;
        }
        internal bool EndOnRelease(Native.Pt p,long now)
        {
            return Mode==1||Mode==0&&now-Start>=130&&Direction(p)>=0;
        }
        int Axis(int delta,int speed,long ms,ref double spare)
        {
            double amount=Math.Abs(delta)/Zoom-Dead;
            if(amount<=0){spare=0;return 0;}
            if(spare*delta<0)spare=0;
            double velocity=Math.Min(3800,1.68*Math.Pow(amount,1.45)*speed*.01);
            double pixels=spare+Math.Sign(delta)*velocity*ms*.001;
            int n=(int)pixels;spare=pixels-n;return n;
        }
        internal void Step(Native.Pt p,long now,int speed,out int dx,out int dy)
        {
            long elapsed=Math.Min(40,Math.Max(0,now-last));last=now;
            dx=X?Axis(p.X-Site.Point.X,speed,elapsed,ref carryX):0;
            dy=Y?Axis(p.Y-Site.Point.Y,speed,elapsed,ref carryY):0;
        }
    }
}
