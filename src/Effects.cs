using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Globalization;

namespace Glow
{
    internal sealed class FxConfig
    {
        internal readonly Options O;
        public readonly Color Color,Trail,Click,Halo;
        public readonly float Zoom;
        public readonly bool Enabled;
        public readonly string Key;
        readonly FxConfig[] overrides,extras;
        public FxConfig(Options options,string status,float zoom,bool enabled):this(options,status,zoom,enabled,true){}
        FxConfig(Options options,string status,float zoom,bool enabled,bool root)
        {
            O=options.VisualCopy(); Enabled=enabled; Zoom=zoom;
            Color=Parse(status);
            Trail=O.TrailFollow?Color:Parse(O.TrailColor);
            Click=O.ClickFollow?Color:Parse(O.ClickColor);
            Halo=O.HaloFollow?Color:Parse(O.HaloColor);
            Key=status+"/"+enabled+"/"+zoom;
            if(root)for(int i=0;i<3;i++)if(O.HasInk(i)){
                if(overrides==null)overrides=new FxConfig[3];
                overrides[i]=new FxConfig(O.ForButton(i),status,zoom,enabled,false);
            }
            if(root&&O.AnyGestures()){
                extras=new FxConfig[3];
                for(int i=0;i<3;i++){
                    var ink=O.Gesture(i);
                    if(!ink.Enabled)continue;
                    var copy=O.VisualCopy();ink.Apply(copy);
                    extras[i]=new FxConfig(copy,status,zoom,enabled,false);
                }
            }
        }
        internal FxConfig Extra(int id){return extras?[id];}
        internal FxConfig ForButton(int id){return overrides==null||id<0||id>2?this:overrides[id]??this;}
        internal static Color Parse(string hex)
        {
            return System.Drawing.Color.FromArgb(unchecked((int)0xff000000)|Int32.Parse(hex.TrimStart('#'),NumberStyles.HexNumber,CultureInfo.InvariantCulture));
        }
    }

    // All effect coordinates are physical pixels. The same scene class is used in
    // the interactive preview and by the native click-through layered window.
    internal sealed partial class Scene
    {
        struct Spot {
            public float X,Y;
            public long Time;
            public int Rings,Button,Extra;
            public bool Latched;
            public bool Locate;
            public FxConfig AtPress;
        }
        readonly Trail ribbon=new Trail();
        readonly ClickRaster flashes=new ClickRaster();
        readonly List<Spot> waves=new List<Spot>(24);
        Spot latest;
        bool positioned;
        public bool Active {get {return positioned||waves.Count!=0||ribbon.Active;}}
        public static readonly Stopwatch Timer=Stopwatch.StartNew();
        public static long Now { get {return Timer.ElapsedMilliseconds;} }

        public void Clear()
        {
            ribbon.Clear();waves.Clear();positioned=false;ClearGestures();
        }
        public void Release(){Clear();ribbon.Release();flashes.Release();panArt.Clear();}
        public void Move(float x,float y,long now,FxConfig cfg,bool trail=true)
        {
            bool draw=cfg.O.Trail&&trail&&cfg.O.TrailPower>0;
            if(!draw){if(cfg.O.Trail&&!trail)ribbon.Interrupt(now,cfg.O);else ribbon.Clear();}
            if(positioned&&latest.X==x&&latest.Y==y)return;
            latest=new Spot{X=x,Y=y,Time=now};
            Track(x,y,now,cfg);
            positioned=true;
            if(draw)ribbon.Record(x,y,now,cfg);
        }
        public void Click(float x,float y,long now,int button,FxConfig cfg)
        {
            bool locator=button<0;
            cfg=cfg.ForButton(button);
            if(!locator&&(!cfg.O.Click||cfg.O.Rings(button)==0||cfg.O.ClickPower<=0))return;
            if(waves.Count>=64)waves.RemoveAt(0);
            waves.Add(new Spot{X=x,Y=y,Time=now,Rings=locator?2:cfg.O.Rings(button),Locate=locator,AtPress=cfg,Button=button});
        }
        static float Sat(float f) {return f<0?0:f>1?1:f;}
        static int A(float a) {return (int)(255*Sat(a)+.5f);}
        static Color Tint(Color c,float a) {return Color.FromArgb(A(a),c);}
        float HaloPower(long now,Options o)
        {
            if(!positioned||!o.Halo)return 0;
            float strength=o.HaloPower*.01f;
            return o.HaloAlways?strength:strength*Sat(1-(now-latest.Time)/(float)o.HaloMs);
        }
        static void Enclose(ref Rectangle r,float x,float y,float margin)
        {
            int left=(int)Math.Floor(x-margin),top=(int)Math.Floor(y-margin);
            var other=Rectangle.FromLTRB(left,top,(int)Math.Ceiling(x+margin),(int)Math.Ceiling(y+margin));
            r=r.IsEmpty?other:Rectangle.Union(r,other);
        }
        public Rectangle Measure(long now,FxConfig cfg)
        {
            var o=cfg.O;float z=cfg.Zoom;
            Gestures(now,cfg);
            Rectangle bounds=ribbon.Prepare(now,cfg);
            MeasureGuide(ref bounds,now,cfg);
            if(HaloPower(now,o)>.001f)
                Enclose(ref bounds,latest.X,latest.Y,(o.HaloRadius+o.HaloGlow+o.HaloWidth*.1f)*z+4);
            for(int i=waves.Count-1;i>=0;i--){
                var w=waves[i];
                if(w.Latched&&now-w.Time>w.AtPress.O.ClickMs*.35){
                    w.Time=now-(long)(w.AtPress.O.ClickMs*.35);waves[i]=w;
                }
                if((!w.Locate&&(w.Extra==0?!o.CanClick(w.Button):!o.Gesture(w.Extra-1).Enabled))||now-w.Time>=(w.Locate?o.LocateMs:w.AtPress.O.ClickMs)){
                    waves.RemoveAt(i);continue;
                }
                float margin=w.Locate?(o.LocateRadius+20)*z+3:ClickMotion.Reach(w.AtPress.O,w.AtPress.Zoom);
                Enclose(ref bounds,w.X,w.Y,margin);
            }
            // Avoid allocating a full virtual desktop for disconnected click
            // locations. Keep the newest effect centered if displays are far apart.
            const int cap=2304;
            if(bounds.Width>cap||bounds.Height>cap){
                var p=positioned||waves.Count==0?latest:waves[waves.Count-1];
                bounds.Intersect(new Rectangle((int)p.X-cap/2,(int)p.Y-cap/2,cap,cap));
            }
            return bounds;
        }
        public bool Steady(long now,FxConfig cfg)
        {
            return !Pending(cfg.O)&&(cfg.O.Halo&&cfg.O.HaloAlways||cfg.O.Present&&(cfg.O.PresentSpot||cfg.O.PresentGuide))&&positioned&&!ribbon.Visible&&waves.Count==0&&now-latest.Time>60;
        }
        static void Circle(Graphics g,Pen p,float x,float y,float r)
        {
            if(r>.25f&&p.Color.A!=0)g.DrawEllipse(p,x-r,y-r,2*r,2*r);
        }
        static void Disk(Graphics g,SolidBrush b,float x,float y,float r)
        {
            if(r>.1f&&b.Color.A!=0)g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        static void Ring(Graphics g,Pen p,Color c,float x,float y,float radius,float width,float opacity,float glow)
        {
            if(radius<.4f||opacity<.003f||width<=0)return;
            if(glow>.1f)for(int i=6;i>0;i--){
                p.Color=Tint(c,opacity*(7-i)*.018f);
                p.Width=Math.Max(.2f,width+glow*i/3);
                Circle(g,p,x,y,radius);
            }
            p.Color=Tint(c,opacity);p.Width=Math.Max(.2f,width);
            Circle(g,p,x,y,radius);
        }
        public void Draw(Graphics g,long now,FxConfig cfg)
        {
            var o=cfg.O;float z=cfg.Zoom;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.CompositingMode=CompositingMode.SourceOver;
            using(var pen=new Pen(Color.Transparent))
            using(var brush=new SolidBrush(Color.Transparent)){
                float halo=HaloPower(now,o);
                if(halo>.001f){
                    float r=o.HaloRadius*z;
                    for(int i=18;i>0;i--){
                        brush.Color=Tint(cfg.Halo,halo*.075f);
                        Disk(g,brush,latest.X,latest.Y,r*i/18);
                    }
                    Ring(g,pen,cfg.Halo,latest.X,latest.Y,r,o.HaloWidth*.1f*z,halo,o.HaloGlow*z);
                }
                ribbon.Draw(g,cfg);
                foreach(var e in waves){
                    if(e.Locate){
                        float t=Sat((now-e.Time)/(float)o.LocateMs);
                        float r=z*(8+(o.LocateRadius-8)*(1-t)*(1-t));
                        float a=1-t*t*t;
                        Ring(g,pen,cfg.Color,e.X,e.Y,r,z*3,a,12*z);
                        Ring(g,pen,cfg.Color,e.X,e.Y,.67f*r,z*1.5f,a,5*z);
                        continue;
                    }
                    // Keep an in-flight effect stable if the user changes
                    // style, colour or timing before its release completes.
                    flashes.Add(e.AtPress,e.X,e.Y,now-e.Time,e.Rings);
                }
                flashes.Flush(g);
                DrawGuide(g,pen,brush,now,cfg);
            }
        }
    }
}
