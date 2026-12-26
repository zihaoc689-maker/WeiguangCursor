using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Glow
{
    // A stroke is one coverage field, even when a turn is approximated by
    // many small chords. Overlapping portions contribute their strongest
    // coverage, never multiple coats of the same translucent colour.
    internal sealed class TrailRaster
    {
        struct Edge
        {
            internal float X,Y,F,U,V,Length,Width,Mix;
        }
        Edge[] points=new Edge[384];
        int[] pixels;
        int width,height;
        float red,green,blue,power,glow,glowInv,radius;
        struct Tint {internal float R,G,B,Gain,Light;}
        readonly Tint[] palette=new Tint[513];
        bool varying;
        FxConfig last;
        void Palette(FxConfig cfg,long now)
        {
            var o=cfg.O;
            varying=o.Gradient||o.Flow;
            if(!varying||(!o.Flow&&last==cfg))return;
            last=cfg;
            Color start=cfg.Trail,middle=FxConfig.Parse(o.GradientMiddle),end=FxConfig.Parse(o.GradientEnd);
            float split=o.GradientStop*.01f;
            double phase=(now%o.FlowPeriod)/(double)o.FlowPeriod;
            for(int i=0;i<palette.Length;i++){
                float x=i/(float)(palette.Length-1),t=x;
                var a=start;var b=end;
                if(o.Triple){
                    if(x<split){b=middle;t=x/split;}else{a=middle;t=(x-split)/(1-split);}
                }
                t=t*t*(3-2*t);
                float r=o.Gradient?(a.R+(b.R-a.R)*t)/255:red;
                float g=o.Gradient?(a.G+(b.G-a.G)*t)/255:green;
                float bluePart=o.Gradient?(a.B+(b.B-a.B)*t)/255:blue;
                float beam=1,light=0;
                if(o.Flow){
                    double pulse=.5+.5*Math.Cos(2*Math.PI*(x*o.FlowBands-phase));
                    float strength=o.FlowDepth*.01f;
                    beam=1-strength*(1-(float)(pulse*pulse))*.78f;
                    light=.32f*strength*(float)(pulse*pulse*pulse);
                }
                palette[i]=new Tint{R=r,G=g,B=bluePart,Gain=beam,Light=light};
            }
        }
        static float Sat(float x){return x<=0?0:x>=1?1:x;}
        static float Abs(float x){return x>=0?x:-x;}
        static float Root(float x){return (float)Math.Sqrt(x);}
        public void Release(){pixels=null;}
        void SetBrush(float diameter,float spread)
        {
            radius=diameter*.5f;
            glow=spread;
            glowInv=spread>0?1/spread:0;
        }
        void Cover(int index,float distance,float fade,float thickness,float mix)
        {
            float half=radius*thickness;
            float edge=distance-half;
            if(edge>=glow+.5f)return;
            // Difference of two subpixel edges for narrow tips (including
            // user-selected lines less than one device pixel wide).
            float fill=Sat(.5f-edge)-Sat(.5f-distance-half);
            if(glow>0&&fill<1){
                float g=Sat(1-Math.Max(edge,0)*glowInv);
                fill+=(1-fill)*g*g*.39f;
            }
            float cr=red,cg=green,cb=blue,extra=0;
            if(varying){
                var color=palette[(int)(Sat(mix)*512+.5f)];
                cr=color.R;cg=color.G;cb=color.B;fade*=color.Gain;extra=color.Light;
            }
            int a=(int)(power*fade*fill+.5f);
            if(a<=(int)((uint)pixels[index]>>24))return;
            float shine=(.23f+extra)*Sat(1-distance/(.79f*half+.45f));
            float lit=a*shine,baseLight=a-lit;
            int r=(int)(cr*baseLight+lit+.5f);
            int g1=(int)(cg*baseLight+lit+.5f);
            int b=(int)(cb*baseLight+lit+.5f);
            pixels[index]=a<<24|r<<16|g1<<8|b;
        }
        void Star(float x,float y,float f,float thickness,float mix)
        {
            float reach=radius*thickness+glow+1;
            int x0=Math.Max(0,(int)(x-reach)),x1=Math.Min(width,(int)(x+reach));
            int y0=Math.Max(0,(int)(y-reach)),y1=Math.Min(height,(int)(y+reach));
            for(int row=y0;row<y1;row++){
                float dy=row+.5f-y;
                for(int col=x0;col<x1;col++){
                    float dx=col+.5f-x;
                    float d=dx*dx+dy*dy;
                    if(d<reach*reach)Cover(row*width+col,Root(d),f,thickness,mix);
                }
            }
        }
        static float Turn(Edge a,Edge b)
        {
            return a.U*b.U+a.V*b.V<0?1:Abs(a.U*b.V-a.V*b.U);
        }

        void Stroke(int n)
        {
            for(int i=0;i<n-1;i++){
                Edge a=points[i],b=points[i+1];
                float dx=b.X-a.X,dy=b.Y-a.Y;
                float len=Root(dx*dx+dy*dy);
                if(len<.0001f)continue;
                points[i].U=dx/len;points[i].V=dy/len;points[i].Length=len;
            }
            for(int i=0;i<n-1;i++){
                Edge a=points[i],b=points[i+1];
                if(a.Length==0||power*Math.Max(a.F,b.F)<.5f)continue;
                bool head=i==0||points[i-1].Length==0,tail=i+2==n||b.Length==0;
                var prior=head?a:points[i-1];
                float slope=(b.F-a.F)/a.Length;
                float dw=(b.Width-a.Width)/a.Length,dm=(b.Mix-a.Mix)/a.Length;
                float reach=radius*Math.Max(a.Width,b.Width)+glow+.55f;
                float front=head?reach:reach*Turn(prior,a);
                float back=tail?reach:reach*Turn(a,b);
                // A shallow curve needs only a narrow strip per chord.
                float ex=Abs(a.V)*reach+1,ey=Abs(a.U)*reach+1;
                float ax=a.X-front*a.U,ay=a.Y-front*a.V;
                float bx=b.X+back*a.U,by=b.Y+back*a.V;
                int left=Math.Max(0,(int)(Math.Min(ax,bx)-ex));
                int top=Math.Max(0,(int)(Math.Min(ay,by)-ey));
                int right=Math.Min(width,(int)(Math.Max(ax,bx)+ex));
                int bottom=Math.Min(height,(int)(Math.Max(ay,by)+ey));
                if(left>=right||top>=bottom)continue;
                for(int y=top;y<bottom;y++){
                    float dy=y+.5f-a.Y;
                    int addr=y*width;
                    for(int x=left;x<right;x++){
                        float dx=x+.5f-a.X;
                        float t=dx*a.U+dy*a.V;
                        if(t<-front||t>a.Length+back)continue;
                        float d=Abs(dx*a.V-dy*a.U);
                        if(d>reach)continue;
                        float fade;
                        if(t<0){
                            // A round join fills only the exposed wedge.
                            // No round cap is painted down the next chord.
                            if(!head&&dx*prior.U+dy*prior.V<0)continue;
                            d=Root(d*d+t*t);
                            fade=a.F;t=0;
                        }else if(t>a.Length){
                            if(!tail&&(x+.5f-b.X)*b.U+(y+.5f-b.Y)*b.V>0)continue;
                            t-=a.Length;d=Root(d*d+t*t);
                            fade=b.F;t=a.Length;
                        }else fade=a.F+slope*t;
                        Cover(addr+x,d,fade,a.Width+dw*t,a.Mix+dm*t);
                    }
                }
            }
        }

        static Trail.Vertex Along(List<Trail.Vertex> curve,float d,ref int index)
        {
            while(index+1<curve.Count-1&&curve[index+1].Distance<d)index++;
            var a=curve[index];var b=curve[index+1];
            float t=Sat((d-a.Distance)/Math.Max(.00001f,b.Distance-a.Distance));
            return new Trail.Vertex{X=a.X+(b.X-a.X)*t,Y=a.Y+(b.Y-a.Y)*t};
        }
        // Estimate a shared tangent over a fixed arc-length window, not
        // over a variable number of mouse reports. At a hairpin its chord
        // is shorter than the arc, so the rails naturally converge instead
        // of folding over and creating a small loop on the inner side.
        int Path(List<Trail.Vertex> curve,float scale,float tx,float ty,float offset)
        {
            int n=curve.Count,count=0,lo=0,hi=0;
            float span=Abs(offset)*1.55f/scale,total=curve[n-1].Distance;
            for(int i=0;i<n;i++){
                var p=curve[i];
                float x=p.X*scale+tx,y=p.Y*scale+ty;
                if(offset!=0){
                    float start=Math.Max(0,p.Distance-span),end=Math.Min(total,p.Distance+span);
                    var before=Along(curve,start,ref lo);
                    var after=Along(curve,end,ref hi);
                    float gap=offset*(.44f+.56f*p.Fade)/Math.Max(.001f,end-start);
                    x-=(after.Y-before.Y)*gap;y+=(after.X-before.X)*gap;
                }
                if(count>0&&Abs(x-points[count-1].X)+Abs(y-points[count-1].Y)<.0005f)continue;
                points[count++]=new Edge{X=x,Y=y,F=p.Fade,Width=p.Width,Mix=p.Mix};
            }
            return count;
        }
        void Paint(FxConfig cfg,List<Trail.Vertex> curve,float scale,float tx,float ty)
        {
            float z=cfg.Zoom*scale,w=cfg.O.TrailWidth*.1f*z,spread=cfg.O.TrailGlow*z;
            int style=cfg.O.TrailStyle;
            if(style==1){
                SetBrush(w*1.28f,spread*1.2f);
                float next=0,step=Math.Max(4.8f*z,w*2.1f)/scale;
                for(int i=1;i<curve.Count;i++){
                    var p=curve[i-1];var q=curve[i];
                    while(next<q.Distance){
                        float t=Sat((next-p.Distance)/Math.Max(.001f,q.Distance-p.Distance));
                        Star((p.X+t*(q.X-p.X))*scale+tx,(p.Y+t*(q.Y-p.Y))*scale+ty,p.Fade+t*(q.Fade-p.Fade),
                            p.Width+t*(q.Width-p.Width),p.Mix+t*(q.Mix-p.Mix));
                        next+=step;
                    }
                }
            }else if(style==2){
                SetBrush(w*.52f,spread*.52f);
                float gap=1.2f*z+w*.62f;
                Stroke(Path(curve,scale,tx,ty,gap));
                Stroke(Path(curve,scale,tx,ty,-gap));
            }else{
                SetBrush(w,spread);
                Stroke(Path(curve,scale,tx,ty,0));
            }
        }
        public void Draw(Graphics g,FxConfig cfg,List<Trail.Vertex> curve,Rectangle bounds,long now)
        {
            // Overlay coordinates are translated screen pixels. The settings
            // preview uses a positive, uniform DPI scale. Rasterise natively
            // in both cases, including fractional display scale factors.
            float scale,tx,ty;
            using(var m=g.Transform){
                var e=m.Elements;scale=e[0];tx=e[4];ty=e[5];
            }
            RectangleF clip=RectangleF.Intersect(bounds,g.VisibleClipBounds);
            if(clip.Width<=0||clip.Height<=0||scale<=0)return;
            int left=(int)Math.Floor(clip.Left*scale+tx),top=(int)Math.Floor(clip.Top*scale+ty);
            int right=(int)Math.Ceiling(clip.Right*scale+tx),bottom=(int)Math.Ceiling(clip.Bottom*scale+ty);
            if(points.Length<curve.Count)points=new Edge[curve.Count+128];
            red=cfg.Trail.R/255f;green=cfg.Trail.G/255f;blue=cfg.Trail.B/255f;
            power=cfg.O.TrailPower*2.55f;Palette(cfg,now);
            const int tile=1024;
            int want=Math.Min(tile,right-left)*Math.Min(tile,bottom-top);
            if(want<1)return;
            if(pixels==null||pixels.Length<want)
                pixels=new int[Math.Min(tile*tile,Math.Max(4096,want+want/3))];
            var state=g.Save();
            var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
            try{
                g.ResetTransform();
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                for(int y=top;y<bottom;y+=tile)for(int x=left;x<right;x+=tile){
                    width=Math.Min(tile,right-x);height=Math.Min(tile,bottom-y);
                    Array.Clear(pixels,0,width*height);
                    Paint(cfg,curve,scale,tx-x,ty-y);
                    using(var bmp=new Bitmap(width,height,width*4,PixelFormat.Format32bppPArgb,pin.AddrOfPinnedObject()))
                        g.DrawImageUnscaled(bmp,x,y);
                }
            } finally{
                pin.Free();g.Restore(state);
            }
        }
    }
}
