using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Glow
{
    // Draw the entire burst into a small premultiplied coverage field. The
    // subpixel rim, the interior and the glow all move at the same speed.
    // Taking the strongest coverage keeps multi-wave clicks from flashing.
    internal sealed class ClickRaster
    {
        struct Pending
        {
            internal FxConfig Config;
            internal float X,Y,Age;
            internal int Count;
        }
        readonly Pending[] pending=new Pending[64];
        readonly int[] batch=new int[64];
        readonly ClickScale upscale=new ClickScale();
        int used;
        int[] pixels;
        float[] profile;
        float red,green,blue,cx,cy;
        int width,height;
        const float Tau=6.28318530718f;
        const int Steps=8;
        const int Tile=768;
        static float Sat(float x){return x<=0?0:x>=1?1:x;}
        static float Root(float x){return (float)Math.Sqrt(x);}
        static float Smooth(float x){x=Sat(x);return x*x*(3-2*x);}
        static float Sin(float x){return (float)Math.Sin(x);}
        static float Cos(float x){return (float)Math.Cos(x);}
        static float Min(float a,float b){return a<b?a:b;}
        static float Max(float a,float b){return a>b?a:b;}
        static float Abs(float x){return x>=0?x:-x;}

        internal void Release(){pixels=null;profile=null;upscale.Release();used=0;Array.Clear(pending,0,pending.Length);}

        void Put(int index,float alpha,float sheen)
        {
            int a=(int)(alpha*255+.5f);
            if(a<=(int)((uint)pixels[index]>>24))return;
            if(a>255)a=255;
            float light=sheen*a,color=a-light;
            int r=(int)(red*color+light+.5f);
            int g=(int)(green*color+light+.5f);
            int b=(int)(blue*color+light+.5f);
            pixels[index]=(a<<24)|(r<<16)|(g<<8)|b;
        }

        // Signed distance is expressed in physical pixels. The difference
        // of two soft edges also covers line widths below a single pixel.
        static float Rim(float d,float half,float glow)
        {
            float edge=d-half;
            if(edge>=glow+.55f)return 0;
            float core=Sat(.5f-edge)-Sat(.5f-half-d);
            if(glow<.01f||core>=1)return core;
            float tail=Sat(1-Max(0,edge)/glow);
            return core+(1-core)*.35f*tail*tail*tail;
        }

        void Region(float x,float y,float rx,float ry,out int l,out int t,out int r,out int b)
        {
            l=Math.Max(0,(int)(x-rx-1));t=Math.Max(0,(int)(y-ry-1));
            r=Math.Min(width,(int)(x+rx+1));b=Math.Min(height,(int)(y+ry+1));
        }

        // The circular profiles are sampled at 1/8-pixel intervals and
        // interpolated, so expanding rings never switch between colour bands.
        void Ripple(ClickMotion m,bool haze)
        {
            float radius=m.Radius;
            float reach=radius+m.Half+m.Glow+1;
            int n=(int)Math.Ceiling(reach*Steps)+2;
            if(profile==null||profile.Length<n)profile=new float[n+512];
            float wash=.115f*(1-m.Progress);
            float feather=Min(radius*.48f,Max(m.Half*2.5f,radius*.3f));
            for(int i=0;i<n;i++){
                float distance=i/(float)Steps;
                float f;
                if(!haze){
                    float line=Rim(Abs(distance-radius),m.Half,m.Glow);
                    float inside=Sat(1-distance/radius);
                    f=line+(1-line)*wash*Smooth(inside*5)*(1-.64f*inside);
                }else{
                    // A soft, translucent pool with a diffused travelling edge.
                    float rim=Smooth(1-Abs(distance-radius*.74f)/(feather+m.Half+.5f));
                    float center=Smooth(1-distance/(radius+m.Half+m.Glow*.74f));
                    float bloom=Smooth(1-distance/(radius+m.Half+m.Glow));
                    float outline=Rim(Abs(distance-radius*.85f),m.Half*.52f,m.Glow*.81f);
                    f=Min(1,.42f*rim+(.68f-.34f*m.Travel)*center+.22f*bloom+.21f*outline);
                }
                profile[i]=m.Alpha*f;
            }
            int left,top,right,bottom;
            Region(cx,cy,reach,reach,out left,out top,out right,out bottom);
            float rr=reach*reach;
            for(int y=top;y<bottom;y++){
                float dy=y+.5f-cy,dy2=dy*dy;
                int at=y*width;
                for(int x=left;x<right;x++){
                    float dx=x+.5f-cx,sq=dx*dx+dy2;
                    if(sq>=rr)continue;
                    float v=Root(sq)*Steps;
                    int i=(int)v;
                    float f=profile[i]+(profile[i+1]-profile[i])*(v-i);
                    if(f>.001f)Put(at+x,f,(haze?.25f:.165f)*f);
                }
            }
        }

        // Three tapered arcs or a smooth rotating six-petal contour.
        // Multiple-angle identities avoid atan2 per pixel.
        void Contour(ClickMotion m,bool flower)
        {
            float radius=m.Radius,half=m.Half*(flower?.9f:1.18f);
            float glow=m.Glow*(flower?.81f:.89f);
            float twist=flower?.31f*m.Travel+m.Index*.46f:-.98f+1.58f*m.Travel+m.Index*.88f;
            float ca=Cos(twist),sa=Sin(twist);
            float reach=radius+half+glow+1;
            float inner=Max(0,(flower?.59f:1)*radius-half-glow-1);
            int left,top,right,bottom;
            Region(cx,cy,reach,reach,out left,out top,out right,out bottom);
            for(int y=top;y<bottom;y++){
                float dy=y+.5f-cy;
                int at=y*width;
                for(int x=left;x<right;x++){
                    float dx=x+.5f-cx,rr=dx*dx+dy*dy;
                    if(rr>reach*reach||rr<inner*inner||rr<.00001f)continue;
                    float d=Root(rr);
                    float u=(dx*ca+dy*sa)/d,v=(dy*ca-dx*sa)/d;
                    float c=(4*u*u-3)*u,s=(3-4*v*v)*v;
                    float f,shine;
                    if(flower){
                        // Cos(6a) = 2cos(3a)^2 - 1. Compensate for the slope
                        // of the polar curve to preserve visual line weight.
                        float k=.62f+.38f*c*c;
                        float slope=2.28f*c*s/k;
                        float delta=d-k*radius;
                        float fall=1/Root(1+slope*slope);
                        float rim=Rim(Abs(delta)*fall,half,glow);
                        float wash=Smooth(1-Abs(delta)/(radius*.28f+.1f));
                        f=rim+(1-rim)*.14f*wash;
                        shine=.21f*c*c;
                    }else{
                        // A single smooth brush along the arc. The light tip
                        // is part of the profile, without a pasted-on dot.
                        float portion=Smooth((c+.72f)*.65f);
                        float edge=Sat(portion*(1+.74f*s));
                        float highlight=Smooth((.84f*c+.543f*s-.57f)/.43f);
                        float light=Sat(edge*(.78f+.29f*s)+.12f*highlight);
                        if(light<=.001f)continue;
                        f=Rim(Abs(d-radius),half*(.14f+.94f*edge),glow)*light;
                        shine=.1f+.27f*highlight;
                    }
                    if(f>.001f)Put(at+x,f*m.Alpha,shine);
                }
            }
        }

        void Dot(float ax,float ay,float radius,float border,float glow,float opacity,float shine)
        {
            float reach=radius+border+glow+1;
            int left,top,right,bottom;
            Region(ax,ay,reach,reach,out left,out top,out right,out bottom);
            for(int y=top;y<bottom;y++){
                float dy=y+.5f-ay;
                for(int x=left;x<right;x++){
                    float dx=x+.5f-ax;
                    float d=Root(dx*dx+dy*dy);
                    float f=border>0?Rim(Abs(d-radius),border,glow):Rim(d,radius,glow);
                    if(f>.001f)Put(y*width+x,opacity*f,shine*Sat(1-.52f*(dx+dy)/(radius+.4f)));
                }
            }
        }
        void Bubbles(ClickMotion m)
        {
            float twist=.16f+m.Index*.42f+.25f*m.Travel;
            for(int k=0;k<9;k++){
                float seed=Sin(8.136f*k+1.7f*m.Index);
                float a=twist+k*Tau/9+.103f*seed;
                float r=Min(m.Radius*.152f,m.Radius*(.069f+.037f*seed)+m.Half*.64f);
                float dist=(.70f+.135f*Cos(4.2f*k)+.035f*seed)*m.Radius;
                float x=cx+dist*Cos(a),y=cy+dist*Sin(a);
                float size=r*(1-.26f*m.Progress);
                float edge=Min(size*.45f,m.Half*.67f);
                float opacity=m.Alpha*(.81f+.18f*seed);
                if((k&1)==0)Dot(x,y,size,edge,m.Glow*.53f,opacity,.42f);
                else Dot(x,y,size*.59f,0,m.Glow*.56f,opacity,.27f);
            }
        }
        void Burst(ClickMotion m)
        {
            float twist=m.Index*Tau/24;
            for(int k=0;k<12;k++){
                float angle=k*Tau/12+twist;
                bool major=k%3==0;
                float ray=m.Radius*(major?1:.76f);
                float x=Cos(angle),y=Sin(angle);
                float start=ray*(.21f+.65f*m.Travel);
                float length=Max(.001f,ray-start);
                float half=m.Half*(major?1:.66f),glow=m.Glow*(major?.73f:.47f);
                float margin=half+glow+1;
                float mid=(ray+start)*.5f;
                int left,top,right,bottom;
                Region(cx+x*mid,cy+y*mid,margin+Abs(x)*length*.5f,margin+Abs(y)*length*.5f,
                    out left,out top,out right,out bottom);
                for(int row=top;row<bottom;row++){
                    float dy=row+.5f-cy;
                    for(int col=left;col<right;col++){
                        float dx=col+.5f-cx;
                        float u=dx*x+dy*y-start;
                        float v=Abs(dx*y-dy*x);
                        float tail=Sat(u/length);
                        float beyond=Max(0,Max(-u,u-length));
                        float d=Root(v*v+beyond*beyond);
                        float a=Rim(d,half*(.35f+.65f*tail),glow)*(.48f+.52f*tail);
                        if(a>.001f)Put(row*width+col,m.Alpha*a*(major?1:.86f),.26f*tail);
                    }
                }
                if(k%3==1){
                    float spin=angle+.25f;
                    Dot(cx+Cos(spin)*m.Radius*.93f,cy+Sin(spin)*m.Radius*.93f,
                        m.Half*.64f,0,m.Glow*.38f,m.Alpha*.82f,.34f);
                }
            }
        }

        void Mirror(ClickMotion m,Options o)
        {
            float f=o.MirrorDepth*.01f;
            float r=m.Radius;
            Dot(cx,cy,r,m.Half*.73f,m.Glow*.61f,m.Alpha,.31f);
            Dot(cx,cy,r*(.78f+.09f*m.Travel),m.Half*.41f,m.Glow*.54f,m.Alpha*(.29f+.6f*f),.55f);
            Dot(cx,cy,r*.64f,0,m.Glow*.6f,m.Alpha*.26f*f,.22f);
            // Evaluate the moving crescent as a continuous band. A fixed number
            // of dots would separate when the radius or monitor scale grows.
            if(f<=0||r<.01f)return;
            float mid=4.13f+.45f*m.Travel,ux=Cos(mid),uy=Sin(mid);
            float arc=r*.94f,span=m.Half*1.49f+m.Glow*.43f+1;
            float outer=arc+span,inner=Max(0,arc-span);
            int left,top,right,bottom;
            Region(cx,cy,outer,outer,out left,out top,out right,out bottom);
            float edge=Cos(.86f),scale=1/(1-edge);
            for(int y=top;y<bottom;y++){
                float dy=y+.5f-cy;
                for(int x=left;x<right;x++){
                    float dx=x+.5f-cx,sq=dx*dx+dy*dy;
                    if(sq<inner*inner||sq>outer*outer)continue;
                    float dist=Root(sq),dot=dx*ux+dy*uy;
                    if(dot<=dist*edge)continue;
                    float light=Sat((dot/dist-edge)*scale);
                    float line=Rim(Abs(dist-arc),m.Half*(.45f+1.04f*light),m.Glow*.43f);
                    if(line>.001f)Put(y*width+x,line*m.Alpha*f*light,.85f);
                }
            }
        }
        void StarRing(ClickMotion m,Options o)
        {
            Dot(cx,cy,m.Radius*.83f,m.Half*.63f,m.Glow*.73f,m.Alpha*.89f,.18f);
            int count=o.StarCount;
            for(int j=0;j<count;j++){
                float a=Tau*j/count+.67f*m.Travel+m.Index*.44f;
                float strength=.6f+.34f*Cos(3*a+1.8f*m.Progress);
                float r=m.Radius*(.73f+.19f*strength);
                float x=cx+Cos(a)*r,y=cy+Sin(a)*r;
                float arm=Min(r*.19f,(1.2f+2*m.Half)*(.75f+.56f*strength));
                float shine=Min(1,m.Alpha*(.5f+.63f*strength));
                Dot(x,y,m.Half*.65f,0,m.Glow*.83f,shine,.52f);
                if(j%2==0||count<=6){
                    for(int k=1;k<=5;k++){
                        float f=k*.2f,w=Max(.21f,m.Half*(.84f-.73f*f)),p=shine*(1-.6f*f);
                        Dot(x+arm*f*.84f,y,w,0,.7f,p,.7f);Dot(x-arm*f*.84f,y,w,0,.7f,p,.7f);
                        Dot(x,y+arm*f,w,0,.7f,p,.7f);Dot(x,y-arm*f,w,0,.7f,p,.7f);
                    }
                }
            }
        }
        void Gravity(ClickMotion m,Options o,float z)
        {
            float max=o.ClickRadius*z*(1-.111f*m.Index);
            float q=m.Progress;
            // While the button remains pressed, the input layer holds the
            // envelope at its waist. The second half plays on release.
            float part=q<.35f?1-Smooth(q/.35f):Smooth((q-.35f)/.65f);
            m.Radius=max*(.19f+.81f*part*o.GravityReach*.01f);
            Dot(cx,cy,m.Radius,m.Half,m.Glow,m.Alpha,.34f);
            for(int j=0;j<5;j++){
                float a=j*Tau/5+q*3.42f;
                float r=Min(max,m.Radius+max*.15f);
                Dot(cx+Cos(a)*r,cy+Sin(a)*r,m.Half*.78f,0,m.Glow*.43f,m.Alpha*.82f,.5f);
            }
            Dot(cx,cy,m.Half*(2.7f-1.45f*part),0,m.Glow,m.Alpha*(1-part),.64f);
        }
        void Pulse(ClickMotion m,Options o)
        {
            float t=m.Progress;
            float radius=m.Radius*(.74f+.2f*Smooth(t));
            Dot(cx,cy,radius,0,m.Glow*.77f,m.Alpha*o.PulseFill*.008f*(1-t),.18f);
            Dot(cx,cy,radius,m.Half*(1.68f-.6f*t),m.Glow*.85f,m.Alpha,.25f);
            float echo=Smooth((t-.16f)/.54f);
            if(echo>.002f)Dot(cx,cy,radius*echo,m.Half*.66f,m.Glow*.6f,m.Alpha*Sin(3.14159f*echo),.49f);
        }
        void Paint(Options o,float elapsed,int count,float z)
        {
            for(int j=0;j<count;j++){
                var m=ClickMotion.Sample(o,elapsed,count,j,z);
                if(m.Alpha<.0015f)continue;
                switch(o.ClickStyle){
                    case 1:Ripple(m,true);break;
                    case 2:Contour(m,false);break;
                    case 3:Burst(m);break;
                    case 4:Contour(m,true);break;
                    case 5:Bubbles(m);break;
                    case 6:Mirror(m,o);break;
                    case 7:StarRing(m,o);break;
                    case 8:Gravity(m,o,z);break;
                    case 9:Pulse(m,o);break;
                    default:Ripple(m,false);break;
                }
            }
        }

        // Large, broad strokes need far fewer samples than fine lines.
        // The factor is constant over an entire burst to avoid shimmer.
        // Small circles and subpixel strokes always render at native DPI.
        static int Divider(Options o,float z)
        {
            float radius=o.ClickRadius*z,stroke=o.ClickWidth*.1f*z;
            if(radius<128||stroke<4.2f)return 1;
            if(radius>=290&&stroke>=10)return 4;
            if(radius>=230&&stroke>=7.2f)return 3;
            return 2;
        }
        internal void Draw(Graphics g,FxConfig cfg,float x,float y,float elapsed,int count)
        {
            Add(cfg,x,y,elapsed,count);Flush(g);
        }
        internal void Add(FxConfig cfg,float x,float y,float elapsed,int count)
        {
            var o=cfg.O;
            if(elapsed<=0||elapsed>=o.ClickMs||count==0||o.ClickPower==0||!o.Click)return;
            if(used>=pending.Length)return;
            pending[used++]=new Pending{Config=cfg,X=x,Y=y,Age=elapsed,Count=count};
        }
        internal void Flush(Graphics g)
        {
            if(used==0)return;
            float scale,tx,ty;
            using(var m=g.Transform){
                var e=m.Elements;scale=e[0];tx=e[4];ty=e[5];
            }
            var visible=g.VisibleClipBounds;
            var state=g.Save();
            try{
                g.ResetTransform();
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                for(int i=0;i<used;i++){
                    var first=pending[i];
                    if(first.Config==null)continue;
                    var cfg=first.Config;
                    float reach=ClickMotion.Reach(cfg.O,cfg.Zoom);
                    int n=0;
                    float x0=first.X,x1=x0,y0=first.Y,y1=y0;
                    // Coincident or close clicks share the same field. This
                    // also prevents overexposure when double-clicking.
                    for(int k=i;k<used;k++){
                        var p=pending[k];
                        if(p.Config!=cfg||Abs(first.X-p.X)>reach*.72f||Abs(first.Y-p.Y)>reach*.72f)continue;
                        x0=Min(x0,p.X);y0=Min(y0,p.Y);x1=Max(x1,p.X);y1=Max(y1,p.Y);
                        batch[n++]=k;pending[k].Config=null;
                    }
                    var area=RectangleF.FromLTRB(x0-reach,y0-reach,x1+reach,y1+reach);
                    area.Intersect(visible);
                    if(area.Width>0&&area.Height>0&&scale>0)Group(g,cfg,n,area,scale,tx,ty);
                }
            }finally{
                Array.Clear(pending,0,used);used=0;g.Restore(state);
            }
        }

        void Group(Graphics g,FxConfig cfg,int count,RectangleF clip,float scale,float tx,float ty)
        {
            var o=cfg.O;
            int left=(int)Math.Floor(clip.Left*scale+tx),top=(int)Math.Floor(clip.Top*scale+ty);
            int right=(int)Math.Ceiling(clip.Right*scale+tx),bottom=(int)Math.Ceiling(clip.Bottom*scale+ty);
            int factor=Divider(o,cfg.Zoom*scale),border=factor==1?0:1;
            // Anchor the grid to the desktop even if the overlay itself moves.
            left-=((left-(int)tx)%factor+factor)%factor;
            top-=((top-(int)ty)%factor+factor)%factor;
            int nx=(right-left+factor-1)/factor,ny=(bottom-top+factor-1)/factor;
            int tile=Math.Min(Tile,1024/factor);
            int tw=Math.Min(tile,nx),th=Math.Min(tile,ny);
            int want=(tw+2*border)*(th+2*border);
            if(nx<1||ny<1)return;
            if(pixels==null||pixels.Length<want)pixels=new int[Math.Max(4096,want+want/4)];
            red=cfg.Click.R/255f;green=cfg.Click.G/255f;blue=cfg.Click.B/255f;
            if(factor>1)upscale.Reserve(tw*factor,th*factor,factor);
            var pin=GCHandle.Alloc(factor>1?upscale.Result:pixels,GCHandleType.Pinned);
            try{
                for(int oy=0;oy<ny;oy+=tile)for(int ox=0;ox<nx;ox+=tile){
                    int dx=left+ox*factor,dy=top+oy*factor;
                    int w=Math.Min(tile,nx-ox),h=Math.Min(tile,ny-oy);
                    width=w+border*2;height=h+border*2;
                    Array.Clear(pixels,0,width*height);
                    for(int j=0;j<count;j++){
                        var p=pending[batch[j]];
                        cx=(p.X*scale+tx-dx)/factor+border;
                        cy=(p.Y*scale+ty-dy)/factor+border;
                        Paint(o,p.Age,p.Count,cfg.Zoom*scale/factor);
                    }
                    if(factor>1)upscale.Reconstruct(pixels,width,height,factor);
                    using(var image=new Bitmap(w*factor,h*factor,w*factor*4,PixelFormat.Format32bppPArgb,pin.AddrOfPinnedObject()))
                        g.DrawImageUnscaled(image,dx,dy);
                }
            }finally{pin.Free();}
        }
    }
}
