using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Glow
{
    // SPI_SETCURSORS restores file-backed animated cursors. Built-in monochrome
    // I-beams and crosshairs can receive different scaling/hotspots on Windows 11.
    // Preserve private copies of static originals to correct any such drift.
    internal sealed class CursorBackup:IDisposable
    {
        [DllImport("user32.dll",SetLastError=true)]
        static extern IntPtr CopyImage(IntPtr h,uint type,int w,int height,uint flags);
        [DllImport("gdi32.dll",EntryPoint="GetObjectW")]
        static extern int GetObject(IntPtr h,int bytes,out BitmapInfo bmp);
        [DllImport("gdi32.dll")]
        static extern int GetBitmapBits(IntPtr h,int count,byte[] bits);
        [StructLayout(LayoutKind.Sequential)]
        struct BitmapInfo {public int Type,Width,Height,Stride; public ushort Planes,Pixel;public IntPtr Bits;}
        readonly Dictionary<uint,IntPtr> originals=new Dictionary<uint,IntPtr>();
        readonly string[] profile;
        readonly float scale;
        static readonly string[] fields={"Arrow","IBeam","Hand","Wait","AppStarting","Crosshair","SizeAll","Help","No","SizeWE","SizeNS","SizeNWSE","SizeNESW","UpArrow","NWPen","Pin","Person","CursorBaseSize","","CursorType"};
        static string[] Scheme()
        {
            var names=new string[fields.Length];
            try{
                using(var k=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){
                    for(int i=0;i<names.Length;i++)names[i]=Convert.ToString(k?.GetValue(fields[i]))??"";
                }
            }catch{return null;}
            return names;
        }
        public CursorBackup()
        {
#if DESKTOP_TEST
            // The simulator has its own cursor table. Sampling the live
            // desktop here would mix another running app's feedback into it.
            profile=null;scale=Native.MonitorScale(new Native.Pt(0,0));
#else
            profile=Scheme();
            scale=Native.MonitorScale(new Native.Pt(0,0));
            foreach(var role in Roles.SystemRoles){
                int i=(int)role;
                // CopyImage of a moving cursor only contains a still frame.
                if(role==Role.Work||role==Role.Busy||profile!=null&&profile[i].EndsWith(".ani",StringComparison.OrdinalIgnoreCase))continue;
                uint id=Roles.Id[i];
                var h=Native.LoadCursor(IntPtr.Zero,new IntPtr((int)id));
                if(h==IntPtr.Zero)continue;
                var copy=CopyImage(h,2,0,0,0);
                if(copy!=IntPtr.Zero&&copy!=h)originals.Add(id,copy);
            }
#endif
        }
        static void Release(Native.IconInfo info)
        {
            if(info.Mask!=IntPtr.Zero)Native.DeleteObject(info.Mask);
            if(info.Color!=IntPtr.Zero)Native.DeleteObject(info.Color);
        }
        static bool SameBitmap(IntPtr a,IntPtr b)
        {
            if(a==b)return true;
            if(a==IntPtr.Zero||b==IntPtr.Zero)return false;
            int len=Marshal.SizeOf(typeof(BitmapInfo));
            BitmapInfo x,y;
            if(GetObject(a,len,out x)==0||GetObject(b,len,out y)==0)return false;
            if(x.Width!=y.Width||x.Height!=y.Height||x.Stride!=y.Stride||x.Pixel!=y.Pixel)return false;
            long size=(long)x.Stride*Math.Abs(x.Height);
            if(size<=0||size>4194304)return false;
            byte[] p=new byte[size],q=new byte[size];
            if(GetBitmapBits(a,(int)size,p)!=size||GetBitmapBits(b,(int)size,q)!=size)return false;
            for(int i=0;i<p.Length;i++)if(p[i]!=q[i])return false;
            return true;
        }
        static bool Same(IntPtr orig,IntPtr current)
        {
            Native.IconInfo a,b;
            if(!Native.GetIconInfo(orig,out a))return false;
            try{
                if(!Native.GetIconInfo(current,out b))return false;
                try{return a.HotX==b.HotX&&a.HotY==b.HotY&&SameBitmap(a.Color,b.Color)&&SameBitmap(a.Mask,b.Mask);}
                finally {Release(b);}
            }finally{Release(a);}
        }
        public bool Restore()
        {
            bool ok=Native.Reload();
            string[] present=Scheme();
            if(profile!=null&&present!=null)
                for(int i=0;i<profile.Length;i++)if(!String.Equals(present[i],profile[i],StringComparison.OrdinalIgnoreCase))return ok;
            if(scale!=Native.MonitorScale(new Native.Pt(0,0)))return ok;
            foreach(var entry in originals){
                var h=Native.LoadCursor(IntPtr.Zero,new IntPtr((int)entry.Key));
                if(h==IntPtr.Zero||Same(entry.Value,h))continue;
                var copy=CopyImage(entry.Value,2,0,0,0);
                if(copy==IntPtr.Zero||copy==entry.Value){ok=false;continue;}
                if(!Native.SetSystemCursor(copy,entry.Key)){Native.DestroyCursor(copy);ok=false;}
            }
            return ok;
        }
        public void Dispose()
        {
            foreach(var copy in originals.Values)Native.DestroyCursor(copy);
            originals.Clear();
        }
    }
}
