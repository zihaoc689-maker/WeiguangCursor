using System;
using System.Runtime.CompilerServices;

namespace Glow
{
    // Bilinear reconstruction for broad, very large effects. Do it once
    // for the whole group, directly in premultiplied BGRA. The caller
    // renders a one-sample gutter on all four sides, including tile seams.
    internal sealed class ClickScale
    {
        internal int[] Result;
        int[] temp;
        int[] bases,weights;
        int cachedFactor;
        internal void Release(){Result=temp=bases=weights=null;cachedFactor=0;}
        internal void Reserve(int width,int height,int factor)
        {
            int length=Math.Max(width,height);
            if(Result==null||Result.Length<width*height)Result=new int[width*height];
            int required=width*(height/factor+2);
            if(temp==null||temp.Length<required)temp=new int[required];
            if(bases!=null&&bases.Length>=length&&cachedFactor==factor)return;
            cachedFactor=factor;
            bases=new int[length];weights=new int[length];
            for(int i=0;i<length;i++){
                int q=2*i+1+factor;
                bases[i]=q/(2*factor);
                weights[i]=((q%(2*factor))*256+factor)/(2*factor);
            }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Mix(int x,int y,int w)
        {
            if(x==y)return x;
            const uint pair=0x00ff00ff;
            uint a=(uint)x,b=(uint)y,k=(uint)w,j=256-k;
            uint rb=(((a&pair)*j+(b&pair)*k+0x800080)>>8)&pair;
            uint ga=((((a>>8)&pair)*j+((b>>8)&pair)*k+0x800080)>>8)&pair;
            return (int)(rb|(ga<<8));
        }
        internal void Reconstruct(int[] input,int width,int height,int factor)
        {
            int w=(width-2)*factor,h=(height-2)*factor;
            var mid=temp;var final=Result;var ix=bases;var wt=weights;
            for(int y=0;y<height;y++){
                int start=y*width,dest=y*w;
                for(int x=0;x<w;x++){
                    int p=start+ix[x];
                    mid[dest+x]=Mix(input[p],input[p+1],wt[x]);
                }
            }
            for(int y=0;y<h;y++){
                int start=ix[y]*w,dest=y*w,k=wt[y];
                for(int x=0;x<w;x++)final[dest+x]=Mix(mid[start+x],mid[start+w+x],k);
            }
        }
    }
}
