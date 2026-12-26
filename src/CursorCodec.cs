using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Text;

namespace Glow
{
    internal sealed class Asset
    {
        public Role Role;
        public int Size;
        public byte[] Still;
        public byte[] Animation;
        public bool IsAnimated { get {return Animation!=null;} }
        public IntPtr Open(bool allowAnimation=true,bool memoryFirst=true)
        {
            if(IsAnimated&&allowAnimation) {
                // ACON data can be loaded directly on current Windows releases.
                // Retain the documented file loader as a compatibility fallback.
                if(memoryFirst){
                    IntPtr direct=Native.CreateIconFromResourceEx(Animation,(uint)Animation.Length,false,0x30000,Size,Size,0);
                    if(direct!=IntPtr.Zero)return direct;
                }
                string tmp=Path.Combine(Path.GetTempPath(),"wg-"+Guid.NewGuid().ToString("N")+".ani");
                try {
                    using(var writer=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        writer.Write(Animation,0,Animation.Length);
                    IntPtr ani=Native.LoadImage(IntPtr.Zero,tmp,2,Size,Size,0x10);
                    if(ani!=IntPtr.Zero) return ani;
                }
                catch(IOException) { }
                catch(UnauthorizedAccessException) { }
                finally {
                    try {File.Delete(tmp);} catch { }
                }
            }
            int len=Still.Length-22+4;
            byte[] data=new byte[len];
            Buffer.BlockCopy(Still,10,data,0,4);
            Buffer.BlockCopy(Still,22,data,4,len-4);
            var icon=Native.CreateIconFromResourceEx(data,(uint)len,false,0x30000,Size,Size,0);
            if(icon==IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(),"Windows 无法载入"+Roles.Name[(int)Role]+"指针。");
            return icon;
        }
    }

    internal static class Codec
    {
        static void Four(BinaryWriter b,string name) { b.Write(Encoding.ASCII.GetBytes(name)); }
        static void Length(BinaryWriter b,long begin)
        {
            long last=b.BaseStream.Position;
            b.BaseStream.Position=begin;b.Write((uint)(last-begin-4));
            b.BaseStream.Position=last;
        }

        public static byte[] Cur(BitmapSource bmp,Point hot)
        {
            int n=bmp.PixelWidth,stride=n*4,maskStride=((n+31)/32)*4;
            var raw=new byte[stride*n];bmp.CopyPixels(raw,stride,0);
            using(var ms=new MemoryStream())
            using(var b=new BinaryWriter(ms)){
                b.Write((ushort)0);b.Write((ushort)2);b.Write((ushort)1);
                b.Write((byte)n);b.Write((byte)n);b.Write((ushort)0);
                b.Write((ushort)hot.X);b.Write((ushort)hot.Y);
                b.Write(40+n*(stride+maskStride));b.Write(22);
                b.Write(40);b.Write(n);b.Write(n*2);b.Write((ushort)1);b.Write((ushort)32);
                b.Write(0);b.Write(stride*n);b.Write(0);b.Write(0);b.Write(0);b.Write(0);
                for(int y=n-1;y>=0;y--)b.Write(raw,y*stride,stride);
                var mask=new byte[maskStride*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    if(raw[(n-y-1)*stride+4*x+3]==0)mask[y*maskStride+x/8]|=(byte)(128>>(x&7));
                b.Write(mask);return ms.ToArray();
            }
        }

        static byte[] Ani(byte[][] frames,int period)
        {
            int count=frames.Length;
            int jiffies=Math.Max(count,(int)Math.Round(period*60.0/1000));
            using(var stream=new MemoryStream())
            using(var b=new BinaryWriter(stream)){
                Four(b,"RIFF");b.Write(0);Four(b,"ACON");
                Four(b,"anih");b.Write(36);b.Write(36);
                b.Write(count);b.Write(count);b.Write(0);b.Write(0);b.Write(0);b.Write(0);
                b.Write(Math.Max(1,jiffies/count));b.Write(1);
                Four(b,"rate");b.Write(count*4);
                for(int i=0;i<count;i++)b.Write((i+1)*jiffies/count-i*jiffies/count);
                Four(b,"LIST");long list=stream.Position;b.Write(0);Four(b,"fram");
                foreach(var frame in frames){
                    Four(b,"icon");b.Write(frame.Length);b.Write(frame);
                    if((frame.Length&1)!=0)b.Write((byte)0);
                }
                Length(b,list);Length(b,4);
                return stream.ToArray();
            }
        }

        public static Asset Create(int type,int size,string color,Role role,bool anim,int cycle)
        {
            var hotspot=Roles.Hot(role,size);
            int count=Roles.Frames(role,anim);
            var frames=new byte[count][];
            for(int i=0;i<count;i++){
                var bmp=Art.Raster(type,role,color,size,(double)i/count);
                frames[i]=Cur(bmp,hotspot);
            }
            return new Asset {Role=role,Size=size,Still=frames[0],Animation=count==1?null:Ani(frames,role==Role.Busy||role==Role.Work?cycle:cycle*2)};
        }
    }
}

