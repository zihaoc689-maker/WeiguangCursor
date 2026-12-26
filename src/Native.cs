using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;
using System.ComponentModel;

namespace Glow
{
    internal static class Native
    {
        internal const uint SPI_SETCURSORS = 0x0057, SPI_GETCLIENTAREAANIMATION = 0x1042;
        [StructLayout(LayoutKind.Sequential)]
        internal struct Pt {
            public int X,Y;
            public Pt(int x,int y) { X=x; Y=y; }
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect { public int L,T,R,B; }
        [StructLayout(LayoutKind.Sequential)]
        internal struct MonitorInfo { public int Size; public Rect Screen,Work; public uint Flags; }
        [StructLayout(LayoutKind.Sequential)]
        internal struct CursorInfo { public int Size,Flags; public IntPtr Cursor; public Pt Screen; }
        [StructLayout(LayoutKind.Sequential)]
        internal struct GUIINFO {
            public int Size,Flags;
            public IntPtr Active,Focus,Capture,MenuOwner,MoveSize,Caret;
            public Rect CaretRect;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct IconInfo {
            public int IsIcon,HotX,HotY;
            public IntPtr Mask,Color;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct RawDevice {public ushort Page,Usage; public uint Flags; public IntPtr Hwnd;}
        [StructLayout(LayoutKind.Sequential)]
        internal struct RawMouse {
            public uint Type,Size;
            public IntPtr Device,Param;
            public ushort Flags,Reserved,Buttons,Data;
            public uint RawButtons;
            public int Dx,Dy;
            public uint Extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        internal struct DIB {
            public uint Size;
            public int Width,Height;
            public ushort Planes,Bits;
            public uint Compression,ImageSize;
            public int X,Y;
            public uint Used,Important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        internal struct Blend {public byte Operation,Flags,Opacity,Alpha;}

#if DESKTOP_TEST
        // The simulator consumes *real* HCURSOR resources without changing
        // the interactive desktop or registering for physical mouse events.
        internal static bool SetSystemCursor(IntPtr h,uint id){return DesktopTest.Accept(h,id);}
        internal static bool GetCursorInfo(ref CursorInfo ci){return DesktopTest.Probe(ref ci);}
        internal static short GetAsyncKeyState(int key){return DesktopTest.ButtonState(key);}
        internal static bool RegisterRawInputDevices(RawDevice[] list,uint count,uint size){return false;}
        internal static bool Reload(){return DesktopTest.Restore();}
#else
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetSystemCursor(IntPtr h,uint id);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool GetCursorInfo(ref CursorInfo ci);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterRawInputDevices([In] RawDevice[] list,uint count,uint size);
        internal static bool Reload() { return SystemParametersInfo(SPI_SETCURSORS,0,IntPtr.Zero,0); }
#endif
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern bool SystemParametersInfo(uint action,uint param,IntPtr data,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern bool SystemParametersInfo(uint action,uint param,out int data,uint flags);
        [DllImport("user32.dll",SetLastError=true)] internal static extern IntPtr CreateIconFromResourceEx(byte[] data,uint length,bool icon,uint version,int width,int height,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern IntPtr LoadImage(IntPtr mod,string file,uint type,int w,int h,uint flags);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool DestroyCursor(IntPtr h);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool GetIconInfo(IntPtr h,out IconInfo info);

        [DllImport("user32.dll",SetLastError=true)] internal static extern bool GetCursorPos(out Pt point);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr LoadCursor(IntPtr mod,IntPtr id);
#if WEB_DESKTOP_TEST
        internal static IntPtr GetForegroundWindow(){return DesktopTest.Focus;}
#else
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
#endif
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
        [DllImport("user32.dll")] internal static extern bool GetGUIThreadInfo(uint tid,ref GUIINFO info);
        [DllImport("user32.dll")] internal static extern IntPtr GetKeyboardLayout(uint tid);
        [DllImport("user32.dll")] internal static extern short GetKeyState(int key);

        [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Pt pt,uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
        [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr hwnd,StringBuilder text,int max);
        [DllImport("shcore.dll")] internal static extern int GetDpiForMonitor(IntPtr mon,int type,out uint x,out uint y);
        [DllImport("imm32.dll")] internal static extern IntPtr ImmGetDefaultIMEWnd(IntPtr hwnd);
        [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp,uint flags,uint timeout,out IntPtr result);

        [DllImport("user32.dll",SetLastError=true)] internal static extern uint GetRawInputData(IntPtr data,uint command,out RawMouse info,ref uint size,uint header);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref Pt topLeft,ref Pt size,IntPtr src,ref Pt origin,uint key,ref Blend blend,uint flags);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr h,int cmd);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int hgt,uint flags);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
        [DllImport("gdi32.dll",SetLastError=true)] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll",SetLastError=true)] internal static extern IntPtr CreateDIBSection(IntPtr dc,ref DIB info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("gdi32.dll",SetLastError=true)] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(int pid);
        [DllImport("dwmapi.dll")] internal static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int val,int size);

        internal static bool MotionAllowed()
        {
            int enabled;
            return !SystemParametersInfo(SPI_GETCLIENTAREAANIMATION,0,out enabled,0)||enabled!=0;
        }
        internal static float MonitorScale(Pt position)
        {
            uint x,y;
            return GetDpiForMonitor(MonitorFromPoint(position,2),0,out x,out y)==0 && x>=72 && x<=768?x/96f:1f;
        }
        internal static bool Fullscreen(IntPtr h)
        {
            if(h==IntPtr.Zero||h==GetShellWindow()||IsIconic(h))return false;
            Rect r;
            var mi=new MonitorInfo {Size=Marshal.SizeOf(typeof(MonitorInfo))};
            if(!GetMonitorInfo(MonitorFromWindow(h,2),ref mi)||!GetWindowRect(h,out r)) return false;
            if(r.L>mi.Screen.L+1||r.T>mi.Screen.T+1||r.B<mi.Screen.B-1||r.R<mi.Screen.R-1) return false;
            var sb=new StringBuilder(96);
            GetClassName(h,sb,sb.Capacity);
            string name=sb.ToString();
            return name!="Progman" && name!="WorkerW" && name!="Shell_TrayWnd" && name!="Shell_SecondaryTrayWnd" && name!="Windows.UI.Core.CoreWindow.Desktop";
        }
    }

    internal sealed class InputProbe
    {
        const uint WM_IME_CONTROL=0x0283;
        const int IMC_GETOPENSTATUS=5, IMC_GETCONVERSIONMODE=1;
        internal static bool Imc(IntPtr ime,int cmd,out int result)
        {
            IntPtr val;
            // Block only briefly, never attach input queues to another application.
            var ok=Native.SendMessageTimeout(ime,WM_IME_CONTROL,new IntPtr(cmd),IntPtr.Zero,0x0023,18,out val);
            result=unchecked((int)val.ToInt64());
            return ok!=IntPtr.Zero;
        }

        internal static Mode Resolve(bool caps,int primary,bool? open,int? conversion)
        {
            if(caps)return Mode.Caps;
            if(primary!=4)return primary==0?Mode.Unknown:Mode.English;
            if(open==false)return Mode.English;
            if(conversion.HasValue && conversion.Value>=0)
                return (conversion.Value&1)!=0?Mode.Chinese:Mode.English;
            return open==true?Mode.Chinese:Mode.Unknown;
        }
        internal static Mode Read(IntPtr h,bool capsFirst=true)
        {
            if(capsFirst&&(Native.GetKeyState(0x14)&1)!=0)return Mode.Caps;
            if(h==IntPtr.Zero)return Mode.Unknown;
            uint pid;
            var tid=Native.GetWindowThreadProcessId(h,out pid);
            if(tid==0) return Mode.Unknown;
            var gui=new Native.GUIINFO {Size=Marshal.SizeOf(typeof(Native.GUIINFO))};
            var focus=Native.GetGUIThreadInfo(tid,ref gui)&&gui.Focus!=IntPtr.Zero?gui.Focus:h;
            if(focus!=h) { var t=Native.GetWindowThreadProcessId(focus,out pid); if(t!=0) tid=t; }
            int lang=(int)(Native.GetKeyboardLayout(tid).ToInt64()&0x3ff);
            if(lang!=4)return Resolve(false,lang,null,null);
            var ime=Native.ImmGetDefaultIMEWnd(focus);
            if(ime==IntPtr.Zero && h!=focus)ime=Native.ImmGetDefaultIMEWnd(h);
            if(ime==IntPtr.Zero)return Mode.Unknown;
            int x;
            bool? open=Imc(ime,IMC_GETOPENSTATUS,out x)?(bool?)(x!=0):null;
            if(open==false)return Mode.English;
            int? conversion=Imc(ime,IMC_GETCONVERSIONMODE,out x)?(int?)x:null;
            return Resolve(false,lang,open,conversion);
        }

        uint lastPid; string lastName="";
        public string ProcessName(IntPtr h)
        {
            if(h==IntPtr.Zero)return "";
            uint pid; Native.GetWindowThreadProcessId(h,out pid);
            if(lastPid!=pid) {
                lastPid=pid;
                try {using(var p=Process.GetProcessById((int)pid)) lastName=p.ProcessName;}
                catch {lastName="";}
            }
            return lastName;
        }
    }
}
