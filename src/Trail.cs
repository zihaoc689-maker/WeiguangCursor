using System;
using System.Collections.Generic;
using System.Drawing;

namespace Glow
{
    // Samples use screen positions after Windows pointer acceleration. Only the
    // history is filtered. The tip always stays exactly at the last position.
    internal sealed class Trail
    {
        struct Sample
        {
            public float X,Y;
            public long T;
        }

        struct Knot
        {
            public float X,Y,Age,Distance,Rate;
        }
        internal struct Vertex
        {
            internal float X,Y,Fade,Distance,Rate,Width,Mix;
        }
        const int Capacity=1210; // 1 ms samples over the maximum 1200 ms, plus tangent context.
        readonly Sample[] history=new Sample[Capacity];
        readonly Knot[] knots=new Knot[Capacity];
        readonly Knot[] scratch=new Knot[Capacity];
        readonly List<Vertex> curve=new List<Vertex>(320);
        readonly TrailRaster raster=new TrailRaster();
        int start,size;
        double walked;
        long precisionAt=-1,dragAt=-1;
        float dragFrom=1,dragTarget=1;
        float limit,life,slack,minimumLength,previousAge;
        long time;
        Rectangle bounds;
        public bool Visible {get {return curve.Count>=2;}}
        public bool Active {get {return size!=0;}}
        internal int VertexCount { get { return curve.Count; } }
        internal Vertex PointAt(int index) {return curve[index];}
        static float Length(float x,float y){return (float)Math.Sqrt(x*x+y*y);}
        static float Sat(float f){return f<=0?0:f>=1?1:f;}
        static float Min(float x,float y){return x<y?x:y;}

        public void Clear()
        {
            start=size=0;walked=0;precisionAt=-1;
            dragAt=-1;dragFrom=dragTarget=1;
            curve.Clear();
            bounds=Rectangle.Empty;
        }
        public void Release(){Clear();raster.Release();}
        int Index(int i) {return (start+i)%Capacity;}
        public void Record(float x,float y,long t,FxConfig cfg)
        {
            if(precisionAt>=0)Clear();
            var p=new Sample{X=x,Y=y,T=t};
            if(size>0){
                var prev=history[Index(size-1)];
                long elapsed=t-prev.T;
                float dx=x-prev.X,dy=y-prev.Y;
                walked+=Length(dx,dy);
                float jump=elapsed>90?112:640;
                jump*=cfg.Zoom;
                if(elapsed<0||elapsed>cfg.O.TrailMs||dx*dx+dy*dy>jump*jump)Clear();
                else if(elapsed==0){
                    history[Index(size-1)]=p;return;
                }else if(size>=2){
                    // Hold one provisional tip. Compare against the committed
                    // anchor, never against a timestamp that keeps moving.
                    var anchor=history[Index(size-2)];
                    dx=prev.X-anchor.X;dy=prev.Y-anchor.Y;
                    float step=cfg.Zoom*(.7f+.018f*cfg.O.TrailSmooth);
                    if(prev.T-anchor.T<16 && dx*dx+dy*dy<step*step && elapsed<=16){
                        history[Index(size-1)]=p;return;
                    }
                }
            }
            if(size==Capacity){start=(start+1)%Capacity;size--;}
            history[Index(size++)]=p;
        }

        static float Ease(float t){t=Sat(t);return t*t*(3-2*t);}
        internal void Interrupt(long now,Look o)
        {
            if(!o.EasePrecise||!o.Precise||size<2){Clear();return;}
            if(precisionAt<0)precisionAt=now;
        }
        float DragScale(long now)
        {
            if(dragAt<0)return 1;
            return dragFrom+(dragTarget-dragFrom)*Ease((now-dragAt)/88f);
        }
        internal void Drag(bool active,long now,Look o)
        {
            float target=active&&o.DragDim?o.DragPower*.01f:1;
            if(target==dragTarget)return;
            dragFrom=DragScale(now);dragAt=now;dragTarget=target;
        }
        int Collect(long now)
        {
            // Keep one point beyond the duration/length cut and its neighbour.
            // The end will be clipped inside the actual curve, not dropped one
            // mouse report at a time.
            int n=0;
            float seen=0;
            for(int i=size-1;i>=0;i--){
                Sample s=history[Index(i)];
                float age=Math.Max(0,now-s.T);
                if(n>0){
                    var q=knots[n-1];
                    float d=Length(q.X-s.X,q.Y-s.Y);
                    if(d<.025f)continue;
                    seen+=d;
                }
                knots[n]=new Knot {X=s.X,Y=s.Y,Age=age};
                n++;
                if(n>2&&(knots[n-3].Age>=life||seen>limit*1.65f+slack))break;
            }
            return n;
        }

        // Symmetric distance-aware filtering removes small stair steps without
        // cutting across intentional corners or pulling the hot point backwards.
        static void Filter(Knot[] src,Knot[] dst,int count,float strength,float reach)
        {
            dst[0]=src[0];dst[count-1]=src[count-1];
            for(int i=1;i<count-1;i++){
                var a=src[i-1];var p=src[i];var b=src[i+1];
                float x0=a.X-p.X,y0=a.Y-p.Y,x1=b.X-p.X,y1=b.Y-p.Y;
                float l0=Length(x0,y0),l1=Length(x1,y1);
                if(l0>.005f&&l1>.005f){
                    float alignment=(x0*x1+y0*y1)/(l0*l1);
                    float s=strength*Min(reach,Min(l0,l1))*Sat((1-alignment)*1.6f);
                    p.X+=s*(x0/l0+x1/l1);
                    p.Y+=s*(y0/l0+y1/l1);
                }
                dst[i]=p;
            }
        }

        // A symmetric spatial window suppresses residual pixel-grid
        // quantisation at high polling rates. Integrating chords weights
        // distance travelled, so closely clustered reports get no bias.
        void Stabilize(int count,float smooth,float zoom)
        {
            if(count<4||smooth<=0)return;
            float window=(3+6*smooth)*zoom;
            knots[0].Distance=0;
            for(int i=1;i<count;i++){
                var a=knots[i-1];var b=knots[i];
                knots[i].Distance=a.Distance+Length(b.X-a.X,b.Y-a.Y);
            }
            float total=knots[count-1].Distance;
            for(int i=1;i<count-1;i++){
                var p=knots[i];
                // Shrink the window as it approaches either endpoint.
                // This avoids a jump when an older point first enters it.
                float reach=Min(window,Min(p.Distance,total-p.Distance));
                scratch[i]=p;
                if(reach<.001f)continue;
                float span=knots[i+1].Distance-knots[i-1].Distance;
                float dense=Sat(1.45f-span*.67f/reach);
                if(dense==0)continue;
                float sx=0,sy=0;
                for(int sign=-1;sign<=1;sign+=2){
                    int j=i;
                    float left=reach;
                    while(left>.0005f&&j+sign>=0&&j+sign<count){
                        var a=knots[j];j+=sign;
                        var b=knots[j];
                        float dx=b.X-a.X,dy=b.Y-a.Y;
                        float d=Length(dx,dy);
                        if(d<.0001f)continue;
                        float w=Min(left,d);
                        sx+=w*(a.X-p.X+dx*.5f*w/d);
                        sy+=w*(a.Y-p.Y+dy*.5f*w/d);
                        left-=w;
                    }
                }
                float fade=dense*smooth*.45f/reach;
                float size=Length(sx,sy)*fade;
                if(size>1.4f*zoom)fade*=1.4f*zoom/size;
                scratch[i].X+=sx*fade;scratch[i].Y+=sy*fade;
            }
            Array.Copy(scratch,1,knots,1,count-2);
        }

        // Estimate speed from the travelled path in logical pixels/second.
        // The exponential time constant is independent of mouse report rate.
        void Rates(int n,FxConfig cfg)
        {
            if(!cfg.O.Adaptive){for(int i=0;i<n;i++)knots[i].Rate=1;return;}
            float speed=0;
            for(int i=n-2;i>=0;i--){
                var a=knots[i];var b=knots[i+1];
                float dt=Math.Max(1,b.Age-a.Age);
                float raw=Length(a.X-b.X,a.Y-b.Y)*1000/(cfg.Zoom*dt*cfg.O.FastSpeed);
                raw=Min(1.35f,raw);
                float weight=(float)(1-Math.Exp(-dt/38));
                speed=i==n-2||dt>120?raw:speed+(raw-speed)*weight;
                float v=Sat(speed);
                knots[i].Rate=v*v*(3-2*v);
            }
            knots[n-1].Rate=knots[n-2].Rate;
        }

        bool Emit(float x,float y,float age,float rate)
        {
            float length=0,cost=0;
            // Scale both time and distance budgets. A low-speed trace usually
            // hits the time cap first, so clipping distance alone has no effect.
            if(curve.Count==0){
                previousAge=age;
                age/=minimumLength+(1-minimumLength)*rate;
                if(age>=life)return true;
            }else{
                var a=curve[curve.Count-1];
                float dx=x-a.X,dy=y-a.Y,l=Length(dx,dy);
                if(l<.002f)return false;
                float f=1;
                float fraction=minimumLength+(1-minimumLength)*.5f*(rate+a.Rate);
                float delta=l/fraction;
                float elapsed=age-previousAge;
                previousAge=age;
                age=a.Fade+elapsed/fraction;
                if(a.Mix+delta>limit)f=(limit-a.Mix)/delta;
                if(age>=life&&age>a.Fade)f=Min(f,(life-a.Fade)/(age-a.Fade));
                if(f<=.0001f)return true;
                length=a.Distance+l*f;cost=a.Mix+delta*f;
                if(f<1){
                    x=a.X+f*dx;y=a.Y+f*dy;
                    age=a.Fade+(age-a.Fade)*f;rate=a.Rate+(rate-a.Rate)*f;
                }
            }
            // Until Bake(), Fade holds the interpolated age in milliseconds.
            curve.Add(new Vertex{X=x,Y=y,Fade=age,Distance=length,Rate=rate,Mix=cost});
            return cost>=limit-.001f||age>=life-.001f;
        }

        void Build(int count,float smooth,float zoom)
        {
            var a=knots[0];
            if(Emit(a.X,a.Y,a.Age,a.Rate))return;
            float lastX=0,lastY=0;
            for(int i=0;i<count-1;i++){
                a=knots[i];var b=knots[i+1];
                float dx=b.X-a.X,dy=b.Y-a.Y;
                float len=Length(dx,dy);if(len<.01f)continue;
                float x=dx/len,y=dy/len;
                float nextX=x,nextY=y;
                if(i+2<count){
                    var c=knots[i+2];
                    float l=Length(c.X-b.X,c.Y-b.Y);
                    if(l>.01f){nextX=(c.X-b.X)/l;nextY=(c.Y-b.Y)/l;}
                }
                if(i==0){lastX=2*x-nextX;lastY=2*y-nextY;}
                // Cubic Hermite with unit-length chord directions. It stays
                // bounded when neighbouring mouse reports have unequal spacing.
                float mix=Min(1,smooth*1.65f)*.5f;
                float mx=(lastX-x)*mix,my=(lastY-y)*mix;
                float nx=(nextX-x)*mix,ny=(nextY-y)*mix;
                if(i+2==count){nx=-mx;ny=-my;}
                if(i==0&&x*nextX+y*nextY<0){mx=my=0;}
                lastX=x;lastY=y;
                float bend=len*(Length(mx,my)+Length(nx,ny));
                int steps=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(bend*2.55f)));
                steps=Math.Min(64,Math.Max(steps,(int)Math.Ceiling(len/Math.Max(22,zoom*20))));
                for(int j=1;j<=steps;j++){
                    float t=j/(float)steps,u=1-t;
                    float s=t*u*len;
                    float px=a.X+dx*t+s*(u*mx-t*nx);
                    float py=a.Y+dy*t+s*(u*my-t*ny);
                    if(Emit(px,py,a.Age+(b.Age-a.Age)*t,a.Rate+(b.Rate-a.Rate)*t))return;
                }
            }
        }

        // Estimate the turn over physical distance on both sides. A single
        // noisy mouse sample at low speed must never erase the trail.
        float Reversal(float zoom)
        {
            int lo=0,hi=0,n=curve.Count;
            float span=12*zoom;
            for(int i=1;i<n-1;i++){
                var c=curve[i];
                while(lo<i-1&&curve[lo+1].Distance<=c.Distance-span)lo++;
                if(hi<=i)hi=i+1;
                while(hi<n-1&&curve[hi].Distance<c.Distance+span)hi++;
                var a=curve[lo];var b=curve[hi];
                float x=c.X-a.X,y=c.Y-a.Y,u=b.X-c.X,v=b.Y-c.Y;
                float m=Length(x,y),h=Length(u,v);
                if(m<span*.64f||h<span*.64f)continue;
                if(x*u+y*v<-.51f*m*h)return c.Distance;
            }
            return float.MaxValue;
        }
        static float Curve(int head,int middle,int tail,float mix)
        {
            float v=mix<.5f?head+(middle-head)*Ease(mix*2):middle+(tail-middle)*Ease(2*mix-1);
            return v*.01f;
        }
        void Bake(FxConfig cfg)
        {
            int n=curve.Count;
            if(n<2){curve.Clear();return;}
            var tail=curve[n-1];
            float total=tail.Distance;
            var o=cfg.O;float width=o.SlowWidth*.01f,power=o.SlowLight*.01f;
            float soft=Min(total,24*cfg.Zoom);
            float turn=o.SoftenTurn?Reversal(cfg.Zoom):float.MaxValue;
            float opacity=DragScale(time);
            if(precisionAt>=0)opacity*=1-Ease((time-precisionAt)/(float)o.PreciseMs);
            float rest=0;
            if(o.SoftStop){
                float age=Math.Max(0,time-history[Index(size-1)].T-24);
                rest=Ease(age/Math.Max(40,life*.86f));rest*=o.StopSpeed*.01f;
                opacity*=1-rest;
            }
            float left=float.MaxValue,top=float.MaxValue,right=float.MinValue,bottom=float.MinValue;
            for(int i=0;i<n;i++){
                var p=curve[i];
                float fade=Sat(1-p.Fade/life)*Sat(1-p.Mix/limit);
                // A newly started stroke can be shorter than both cutoffs.
                // Feather the natural beginning as well as the timed-out end.
                if(total-p.Distance<soft){
                    float t=Sat((total-p.Distance)/soft);
                    fade*=t*(2-t);
                }
                p.Width=(.2f+.8f*fade)*(o.Adaptive?width+(1-width)*p.Rate:1);
                p.Fade=fade*(o.Adaptive?power+(1-power)*p.Rate:1);
                p.Mix=Sat(p.Distance/total);
                p.Fade*=opacity;
                if(rest>0){p.Width*=1-.72f*rest;p.Fade*=1-Ease((p.Mix+rest-1)*3.2f);}
                if(p.Distance>turn)p.Fade*=1-o.TurnDim*.01f*Ease((p.Distance-turn)/(26*cfg.Zoom));
                if(o.ShapeCurve){
                    p.Width*=Curve(o.WidthStart,o.WidthMiddle,o.WidthEnd,p.Mix);
                    p.Fade*=Curve(o.LightStart,o.LightMiddle,o.LightEnd,p.Mix);
                }
                if(o.TrailStyle==4){
                    p.Width*=.26f+(o.CometHead*.01f-.26f)*(float)Math.Exp(-p.Distance/(cfg.Zoom*(2+o.TrailWidth*.21f)));
                    p.Fade*=1-p.Mix*(1-o.CometTail*.01f);
                }
                if(o.TrailStyle==5){
                    float phase=(float)((walked-p.Distance)/cfg.Zoom);
                    float pressure=.56f+.82f*(float)Math.Pow(Math.Sin(p.Mix*3.55f+.12f),2);
                    p.Width*=1+(pressure-1)*o.InkPressure*.01f;
                    p.Fade*=1-.24f*o.InkGrain*.01f*(float)Math.Pow(Math.Sin(phase*.57),2);
                }
                curve[i]=p;
                left=Math.Min(left,p.X);top=Math.Min(top,p.Y);
                right=Math.Max(right,p.X);bottom=Math.Max(bottom,p.Y);
            }
            float w=o.TrailWidth*.1f;
            float pad=4+(o.TrailStyle==2?w+2+o.TrailGlow:w*.68f+o.TrailGlow*1.3f)*cfg.Zoom;
            if(o.ShapeCurve||o.TrailStyle>=3)
                pad=5+(w*(o.TrailStyle==4?2.25f:1.8f)+o.TrailGlow*1.6f+
                    (o.TrailStyle==6?o.FireflyDrift:0)+3)*cfg.Zoom;
            bounds=Rectangle.FromLTRB((int)Math.Floor(left-pad),(int)Math.Floor(top-pad),
                (int)Math.Ceiling(right+pad),(int)Math.Ceiling(bottom+pad));
        }
        public Rectangle Prepare(long now,FxConfig cfg)
        {
            curve.Clear();bounds=Rectangle.Empty;
            var o=cfg.O;
            if(!o.Trail||o.TrailPower==0||size==0)return bounds;
            if(precisionAt>=0&&(now-precisionAt>=o.PreciseMs||!o.EasePrecise)){Clear();return bounds;}
            life=o.TrailMs;
            if(now-history[Index(size-1)].T>=life){Clear();return bounds;}
            if(size<2)return bounds;
            limit=o.TrailLength*cfg.Zoom;slack=64*cfg.Zoom;
            int n=Collect(now);
            if(n<2)return bounds;
            float smooth=o.TrailSmooth*.01f;
            if(smooth>0&&n>2){
                Filter(knots,scratch,n,.255f*smooth,10*cfg.Zoom);
                Filter(scratch,knots,n,.22f*smooth,7*cfg.Zoom);
                Stabilize(n,smooth,cfg.Zoom);
            }
            time=now;
            minimumLength=o.Adaptive?o.SlowLength*.01f:1;
            Rates(n,cfg);Build(n,smooth,cfg.Zoom);Bake(cfg);
            return bounds;
        }
        public void Draw(Graphics g,FxConfig cfg)
        {
            if(Visible)raster.Draw(g,cfg,curve,bounds,time,walked);
        }
    }
}
