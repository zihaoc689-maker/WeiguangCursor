using System;
using System.Collections.Generic;

namespace Glow
{
    // One envelope for all held buttons. A quick tap still goes through the
    // compression peak. A second press starts exactly at the current scale.
    internal sealed class PressMotion
    {
        int held;
        double from=1,low=1,peak=1;
        long start,release;
        int downMs,upMs;
        internal bool Held {get{return held!=0;}}
        internal bool Running {get;private set;}
        internal void Clear(){held=0;Running=false;from=low=peak=1;}
        static double Ease(double x)
        {
            return x<=0?0:x>=1?1:x*x*(3-2*x);
        }
        internal void Set(int button,bool down,long now,Look o)
        {
            if(button<0||button>2)return;
            int bit=1<<button;
            if(down){
                if(!o.HasPress(button)||(held&bit)!=0)return;
                if(held!=0){held|=bit;return;}
                from=Scale(now);held|=bit;
                start=now;downMs=o.Press?o.PressTime:0;upMs=o.ReturnTime;
                low=o.Press?1-.01*o.PressDepth:1;
                peak=o.Spring?1+.01*o.Overshoot:1;
                Running=true;
            }else if((held&bit)!=0){
                held&=~bit;
                if(held==0){
                    release=Math.Max(now,start+downMs);
                    Running=true;
                }
            }
        }
        internal double Scale(long now)
        {
            if(!Running)return held==0?1:low;
            if(now<start+downMs)return from+(low-from)*Ease((now-start)/(double)downMs);
            if(held!=0){Running=false;return low;}
            double t=(now-release)/(double)upMs;
            if(t>=1){Running=false;return 1;}
            if(peak<=1)return low+(1-low)*Ease(t);
            const double apex=.54;
            return t<apex?low+(peak-low)*Ease(t/apex):peak+(1-peak)*Ease((t-apex)/(1-apex));
        }
    }

    // CUR buffers produced by Codec.Cur are bottom-up straight-alpha BGRA.
    // Resample around the existing hotspot, in premultiplied space, keeping
    // both the logical canvas and the native x/y hotspot unchanged.
    internal static class FeedbackAssets
    {
        internal static Asset Scale(Asset a,int percent)
        {
            if(percent==100)return a;
            int n=a.Size,row=4*n,maskStride=((n+31)/32)*4,mask=62+n*row;
            var src=a.Still;var b=new byte[src.Length];
            Buffer.BlockCopy(src,0,b,0,62);
            int hx=BitConverter.ToUInt16(src,10),hy=n-1-BitConverter.ToUInt16(src,12);
            if(percent<0){
                int opacity=Math.Min(100,-percent);
                Buffer.BlockCopy(src,62,b,62,n*row);
                for(int i=65;i<mask;i+=4)b[i]=(byte)((b[i]*opacity+50)/100);
            }else if(percent>0){
                double inv=100.0/percent;
                for(int y=0;y<n;y++){
                    double fy=hy+(y-hy)*inv;
                    int iy=(int)Math.Floor(fy);
                    if(iy< -1||iy>=n)continue;
                    fy-=iy;
                    for(int x=0;x<n;x++){
                        double fx=hx+(x-hx)*inv;
                        int ix=(int)Math.Floor(fx);
                        if(ix< -1||ix>=n)continue;
                        fx-=ix;
                        double alpha=0,blue=0,green=0,red=0;
                        for(int j=0;j<=1;j++){
                            if(iy+j<0||iy+j>=n)continue;
                            int offset=62+(iy+j)*row+ix*4;
                            double wy=j==0?1-fy:fy;
                            for(int i=0;i<=1;i++){
                                if(ix+i<0||ix+i>=n)continue;
                                int p=offset+i*4;
                                double w=src[p+3]*wy*(i==0?1-fx:fx);
                                alpha+=w;blue+=w*src[p];green+=w*src[p+1];red+=w*src[p+2];
                            }
                        }
                        if(alpha<.5)continue;
                        int d=62+y*row+x*4;
                        b[d]=(byte)(blue/alpha+.5);b[d+1]=(byte)(green/alpha+.5);
                        b[d+2]=(byte)(red/alpha+.5);b[d+3]=(byte)(alpha+.5);
                    }
                }
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                if(b[62+y*row+4*x+3]==0)b[mask+maskStride*y+x/8]|=(byte)(128>>(x&7));
            return new Asset {Size=n,Role=a.Role,Still=b};
        }
    }

    // Only system roles successfully installed by this instance are eligible.
    // The owner serializes every operation with pack swaps and restoration.
    internal sealed class CursorFeedback
    {
        readonly Dictionary<IntPtr,Asset> active=new Dictionary<IntPtr,Asset>();
        readonly Dictionary<int,Asset> cache=new Dictionary<int,Asset>();
        readonly Action<Asset> install;
        Asset changed;
        int last=100;
        internal CursorFeedback(Action<Asset> set){install=set;}
        internal void Bind(IntPtr handle,Asset asset)
        {
            if(handle!=IntPtr.Zero)active[handle]=asset;
        }
        internal void Forget()
        {
            active.Clear();cache.Clear();changed=null;last=100;
        }
        internal void Reset()
        {
            if(changed==null)return;
            install(changed);
            changed=null;last=100;
        }
        internal bool Update(IntPtr handle,int percent)
        {
            Asset basis;
            if(percent==100||!active.TryGetValue(handle,out basis)||
                (percent<=0&&basis.Role!=Role.Arrow&&basis.Role!=Role.Text&&basis.Role!=Role.Link)){
                Reset();return false;
            }
            if(changed!=basis)Reset();
            if(last==percent)return true;
            int key=(int)basis.Role*512+percent;
            Asset value;
            if(!cache.TryGetValue(key,out value)){
                value=FeedbackAssets.Scale(basis,percent);
                if(cache.Count>=54)cache.Clear();
                cache[key]=value;
            }
            install(value);
            last=percent;changed=basis;return true;
        }
    }
}
