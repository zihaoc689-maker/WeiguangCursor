using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Collections.Generic;

namespace Glow
{
    // A flat, two-colour click mark. It shares no resource with the
    // replaceable mouse cursors. The tile and the cut-outs stay legible
    // on both light and dark taskbars.
    internal static class Brand
    {
        internal static readonly int[] Sizes={16,20,24,28,32,40,48,64,96,128,256};
        static Brush Solid(byte r,byte g,byte b)
        {
            var brush=new SolidColorBrush(Color.FromRgb(r,g,b));brush.Freeze();return brush;
        }
        internal static BitmapSource Raster(int n)
        {
            int oversample=n<=48?8:n<=128?4:3,px=oversample*n;
            var surface=new DrawingVisual();
            using(var dc=surface.RenderOpen()){
                dc.PushTransform(new ScaleTransform(px/64.0,px/64.0));
                var mint=Solid(76,228,192);var ink=Solid(9,32,46);
                double inset=n<=24?0:1;
                dc.DrawRoundedRectangle(mint,null,new Rect(inset,inset,64-2*inset,64-2*inset),15.5,15.5);
                var line=new Pen(ink,n<=20?5.6:4.65){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                dc.DrawGeometry(null,line,Geometry.Parse("M15.2 35.2A14.15 14.15 0 1 1 35.2 15.2"));
                dc.DrawGeometry(ink,null,Geometry.Parse(
                    "M21.1 23.65Q19.36 19.32 23.7 21.1L52.55 32.72Q56.6 34.44 52.36 35.95L39.72 39.64 35.82 52.64Q34.4 56.47 32.8 52.58Z"));
                dc.Pop();
            }
            var rt=new RenderTargetBitmap(px,px,96,96,PixelFormats.Pbgra32);
            rt.Render(surface);
            var hi=new byte[px*px*4];rt.CopyPixels(hi,px*4,0);
            var pixels=new byte[n*n*4];
            for(int y=0,i=0;y<n;y++)for(int x=0;x<n;x++,i+=4){
                int b=0,g=0,r=0,a=0;
                for(int j=0;j<oversample;j++){
                    int k=((y*oversample+j)*px+x*oversample)*4;
                    for(int p=0;p<oversample;p++){b+=hi[k++];g+=hi[k++];r+=hi[k++];a+=hi[k++];}
                }
                if(a==0)continue;
                pixels[i]=(byte)Math.Min(255,(255*b+a/2)/a);
                pixels[i+1]=(byte)Math.Min(255,(255*g+a/2)/a);
                pixels[i+2]=(byte)Math.Min(255,(255*r+a/2)/a);
                pixels[i+3]=(byte)((a+oversample*oversample/2)/(oversample*oversample));
            }
            var result=BitmapSource.Create(n,n,96,96,PixelFormats.Bgra32,null,pixels,n*4);
            result.Freeze();return result;
        }
#if TEST
        static byte[] IconImage(int n)
        {
            var image=Raster(n);
            using(var m=new MemoryStream()){
                if(n==256){
                    var e=new PngBitmapEncoder();
                    e.Frames.Add(BitmapFrame.Create(image));e.Save(m);
                }else{
                    // Use classic BGRA + AND mask for the small frames. This
                    // also works in older .NET Framework icon consumers.
                    using(var w=new BinaryWriter(m,System.Text.Encoding.UTF8,true)){
                        w.Write(40);w.Write(n);w.Write(n*2);w.Write((ushort)1);w.Write((ushort)32);
                        w.Write(0);w.Write(4*n*n);w.Write(0);w.Write(0);w.Write(0);w.Write(0);
                        byte[] px=new byte[n*n*4];image.CopyPixels(px,n*4,0);
                        int stride=((n+31)/32)*4;
                        var mask=new byte[stride*n];
                        for(int y=0;y<n;y++){
                            int row=(n-1-y)*n*4;
                            w.Write(px,row,n*4);
                            for(int x=0;x<n;x++)if(px[row+x*4+3]==0)
                                mask[stride*y+x/8]|=(byte)(128>>(x%8));
                        }
                        w.Write(mask);
                    }
                }
                return m.ToArray();
            }
        }
        internal static void Pack(string dest)
        {
            using(var w=new BinaryWriter(File.Create(dest))){
                w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)Sizes.Length);
                var data=new List<byte[]>();int offset=16*Sizes.Length+6;
                foreach(int n in Sizes){
                    var bytes=IconImage(n);
                    data.Add(bytes);
                    w.Write((byte)n);w.Write((byte)n);w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)32);
                    w.Write(bytes.Length);w.Write(offset);offset+=bytes.Length;
                }
                foreach(var block in data)w.Write(block);
            }
        }
#endif
    }
}
