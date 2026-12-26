using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.ComponentModel;
using System.Threading;
using System.Runtime.InteropServices;
using WF=System.Windows.Forms;

namespace Glow
{
    // Reusable premultiplied BGRA surface. The window is only as large as the
    // current light effect and is completely hidden once the last pixel fades.
    internal sealed class LayerSurface : IDisposable
    {
        IntPtr dc,dib,old;
        Bitmap buffer;
        Graphics painter;
        int width,height,smallFrames;
        bool visible;
        readonly IntPtr hwnd;
        public LayerSurface(IntPtr h) {hwnd=h;}
        internal void Release()
        {
            painter?.Dispose();painter=null;
            buffer?.Dispose();buffer=null;
            if(old!=IntPtr.Zero&&dc!=IntPtr.Zero)Native.SelectObject(dc,old);
            if(dib!=IntPtr.Zero)Native.DeleteObject(dib);
            if(dc!=IntPtr.Zero)Native.DeleteDC(dc);
            old=dib=dc=IntPtr.Zero;width=height=0;
        }
        void Ensure(int w,int h)
        {
            if(w*h*5<width*height)smallFrames++;else smallFrames=0;
            if(w<=width&&h<=height&&smallFrames<36)return;
            int targetW=((w+95)/96)*96,targetH=((h+95)/96)*96;
            if(width*height<900000&&smallFrames<36){
                targetW=Math.Max(width,targetW);targetH=Math.Max(height,targetH);
            }
            Release();
            smallFrames=0;
            IntPtr bits;
            var info=new Native.DIB {Size=(uint)Marshal.SizeOf(typeof(Native.DIB)),Width=targetW,Height=-targetH,Planes=1,Bits=32};
            dc=Native.CreateCompatibleDC(IntPtr.Zero);
            if(dc==IntPtr.Zero)throw new Win32Exception();
            dib=Native.CreateDIBSection(dc,ref info,0,out bits,IntPtr.Zero,0);
            if(dib==IntPtr.Zero||bits==IntPtr.Zero)throw new Win32Exception();
            old=Native.SelectObject(dc,dib);
            if(old==IntPtr.Zero)throw new Win32Exception();
            buffer=new Bitmap(targetW,targetH,targetW*4,PixelFormat.Format32bppPArgb,bits);
            painter=Graphics.FromImage(buffer);
            width=targetW;height=targetH;
        }
        internal void Present(Scene scene,long now,FxConfig cfg,Rectangle box,byte opacity=255)
        {
            if(box.Width<1||box.Height<1){Hide();return;}
            scene.Draw(Begin(box),now,cfg);
            Commit(box,opacity);
        }
        internal Graphics Begin(Rectangle box)
        {
            Ensure(box.Width,box.Height);
            painter.ResetTransform();painter.Clear(Color.Transparent);
            painter.TranslateTransform(-box.X,-box.Y);
            return painter;
        }
        internal void Commit(Rectangle box,byte opacity=255)
        {
            painter.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            var pos=new Native.Pt(box.X,box.Y);
            var size=new Native.Pt(box.Width,box.Height);
            var zero=new Native.Pt(0,0);
            var blend=new Native.Blend{Opacity=opacity,Alpha=1};
            if(!Native.UpdateLayeredWindow(hwnd,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if(!visible){
                // SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW
                if(!Native.SetWindowPos(hwnd,new IntPtr(-1),0,0,0,0,0x53))throw new Win32Exception();
                visible=true;
            }
        }
        internal void Hide()
        {
            if(visible){Native.ShowWindow(hwnd,0);visible=false;}
            if(width*height>1048576)Release();
        }
        public void Dispose(){Hide();Release();}
    }

    internal sealed class FxEngine : IDisposable
    {
        volatile FxConfig next;
        volatile bool preview;
        internal bool InPreview {
            get {return preview;}
            set {if(preview!=value){preview=value;Wake();}}
        }
        internal volatile bool Stopping;
        internal volatile IntPtr Hwnd;
        readonly Action<string> report;
        readonly Thread thread;
        readonly CursorService pointers;
        int locate;
        internal FxEngine(Action<string> fail,CursorService service=null)
        {
            pointers=service;report=fail;
            thread=new Thread(Run){IsBackground=true,Name="微光 · 光效"};
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
        }
        void Wake()
        {
            IntPtr h=Hwnd;
            if(h!=IntPtr.Zero)Native.PostMessage(h,0x8011,IntPtr.Zero,IntPtr.Zero);
        }
        public void Set(FxConfig config) {next=config;Wake();}
        internal void Locate(){Interlocked.Exchange(ref locate,1);Wake();}
        void Run()
        {
            try {
                using(var w=new FxWindow(this)){
                    Hwnd=w.Handle;
                    if(!Stopping)w.Run();
                }
            }catch(Exception e){if(!Stopping)report?.Invoke(e.Message);}
            finally{Hwnd=IntPtr.Zero;}
        }
        public void Dispose()
        {
            Stopping=true;Wake();
            thread.Join(1800);
        }

        internal sealed class FxWindow:WF.NativeWindow,IDisposable
        {
            readonly FxEngine owner;
            readonly LayerSurface layer;
            readonly FrameClock clock=new FrameClock();
            WebGate web;
            WebMarker marker;
            WebMotion showing;
            FxConfig WebConfig(){return owner.Stopping||owner.InPreview?null:owner.next;}
            readonly Scene scene=new Scene();
            readonly bool[] pressed=new bool[3];
            readonly long[] latestClick={-999,-999,-999};
            static readonly int[] keys={1,2,4};
            static readonly uint header=(uint)(8+IntPtr.Size*2);
            static readonly uint rawSize=(uint)Marshal.SizeOf(typeof(Native.RawMouse));
            static readonly uint regSize=(uint)Marshal.SizeOf(typeof(Native.RawDevice));
            static readonly int cursorSize=Marshal.SizeOf(typeof(Native.CursorInfo));
            readonly IntPtr text,cross,hand;
            readonly TypingFade typing=new TypingFade();
            readonly System.Collections.Generic.HashSet<IntPtr> standard=new System.Collections.Generic.HashSet<IntPtr>();
            IntPtr panFocus,cursor;
            bool typingDim,wasPrecise;
            long lastMouse=-1000;
            readonly PressMotion press=new PressMotion();
            bool registered,steady,suspended,ctrl,modified,trimmed,lit;
            long lastAction,feedbackAt=-100;
            long lastDown=-1000,lastSample=-1;
            FxConfig config;
            int lastX=int.MinValue,lastY=int.MinValue;
            internal FxWindow(FxEngine parent)
            {
                owner=parent;
                CreateHandle(new WF.CreateParams {
                    Caption="微光 · 效果层",
                    Style=unchecked((int)0x80000000),
                    ExStyle=0x80000|0x20|0x80|0x8000000|8, // Layered, click-through, tool window, never activate, topmost.
                    X=-32000,Y=-32000,Width=1,Height=1
                });
                layer=new LayerSurface(Handle);
                text=Native.LoadCursor(IntPtr.Zero,new IntPtr(32513));
                cross=Native.LoadCursor(IntPtr.Zero,new IntPtr(32515));
                hand=Native.LoadCursor(IntPtr.Zero,new IntPtr(32649));
                foreach(uint code in Roles.Id)standard.Add(Native.LoadCursor(IntPtr.Zero,new IntPtr(code)));
                registered=Native.RegisterRawInputDevices(new[]{new Native.RawDevice {Page=1,Usage=2,Flags=0x100,Hwnd=Handle}},1,regSize);
            }
            internal void Run()
            {
                clock.Run(()=>owner.Stopping,Update);
            }
            void Button(int i,bool down,long now,Native.Pt pt)
            {
                if(pressed[i]==down)return;
                lastAction=now;trimmed=false;
                press.Set(i,down,now,config.O);
                clock.Request();
                bool normal=down&&now-latestClick[i]>15;
                if(normal)latestClick[i]=now;
                if(down&&i==2&&config.O.PanMark)panFocus=Native.GetForegroundWindow();
                scene.InputButton(i,down,pt.X,pt.Y,now,config,true,cursor!=hand,normal,web?.InBrowser!=true);
                steady=false;lastMouse=now;
                pressed[i]=down;
            }
            void Sample(Native.CursorInfo ci,long now)
            {
                cursor=ci.Cursor;
                var p=ci.Screen;
                bool precise=config.O.Precise&&(ci.Cursor==text||ci.Cursor==cross);
                if(p.X==lastX&&p.Y==lastY){
                    if(precise&&!wasPrecise){scene.Move(p.X,p.Y,now,config,false);steady=false;}
                    wasPrecise=precise;return;
                }
                wasPrecise=precise;
                scene.Move(p.X,p.Y,now,config,!precise);
                lastX=p.X;lastY=p.Y;steady=false;lastMouse=lastAction=now;trimmed=false;
                clock.Request();
            }
            void Raw(IntPtr raw)
            {
                if(config==null||config!=owner.next||!config.Enabled||owner.InPreview||suspended||showing!=null||web?.Active!=null)return;
                var o=config.O;
                bool feedback=o.Press||o.Spring||o.HideResting||o.TypeDim;
                bool extras=o.AnyGestures()||o.PanMark||o.Present||o.DragDim||WebGate.Enabled(config);
                if(!o.Click&&!o.Trail&&!o.Halo&&!feedback&&!extras)return;
                Native.RawMouse data;
                uint size=rawSize;
                uint bytes=Native.GetRawInputData(raw,0x10000003,out data,ref size,header);
                if(bytes!=rawSize||data.Type!=0)return;
                bool button=(o.Click||feedback||extras)&&(data.Buttons&63)!=0;
                bool wheel=(data.Buttons&0xc00)!=0;
                long now=Scene.Now;
                // WM_INPUT is a signal to sample. Adding raw deltas would
                // miss Windows acceleration and drift away from the pointer.
                bool move=(o.Trail||o.Halo||o.HideResting||extras||o.TypeDim)&&(data.Dx!=0||data.Dy!=0||(data.Flags&1)!=0)
                    &&now-lastSample>=(o.Economy?4:1);
                if((o.TypeDim||o.HideResting)&&data.Buttons!=0){lastMouse=lastAction=now;clock.Request();}
                if(!move&&!button&&!wheel)return;
                var ci=new Native.CursorInfo{Size=cursorSize};
                if(!Native.GetCursorInfo(ref ci)||ci.Flags!=1)return;
                Sample(ci,now);lastSample=now;
                if(wheel){
                    scene.Wheel(ci.Screen.X,ci.Screen.Y,now,unchecked((short)data.Data),(data.Buttons&0x800)!=0,config);
                    steady=false;lastMouse=lastAction=now;clock.Request();
                }
                if(!button)return;
                for(int i=0;i<3;i++){
                    if((data.Buttons&(1<<(i*2)))!=0)Button(i,true,now,ci.Screen);
                    if((data.Buttons&(2<<(i*2)))!=0)Button(i,false,now,ci.Screen);
                }
            }
            protected override void WndProc(ref WF.Message m)
            {
                if(m.Msg==0x84){m.Result=new IntPtr(-1);return;} // HTTRANSPARENT
                if(m.Msg==0x21){m.Result=new IntPtr(3);return;} // MA_NOACTIVATE
                if(m.Msg==0x8011){clock.Request();return;}
                if(m.Msg==0xff&&registered)Raw(m.LParam);
                base.WndProc(ref m);
            }
            void RestorePointer()
            {
                press.Clear();
                if(modified)owner.pointers?.Feedback(IntPtr.Zero,100);
                modified=false;feedbackAt=-100;
            }
            void AnimatePointer(Native.CursorInfo ci,long now,Options o)
            {
                if(owner.pointers==null)return;
                bool hide=o.HideResting&&!pressed[0]&&!pressed[1]&&!pressed[2]&&now-lastAction>=o.HideAfter;
                if(!hide&&!modified&&!typingDim&&!press.Running&&!press.Held)return;
                int scale=hide?0:typingDim?-o.TypePower:(int)Math.Round(press.Scale(now)*100);
                if(scale==100&&!modified)return;
                // Feedback changes at most one installed role. Steady positions
                // and repeated scales are cached by CursorService.
                if(!hide&&scale!=100&&now-feedbackAt<12)return;
                modified=owner.pointers.Feedback(ci.Cursor,scale);feedbackAt=now;
                if(hide&&!modified)lastAction=now;
            }
            internal static int Limit(int rate,Options o)
            {
                return Math.Min(o.Economy?Math.Min(rate,30):rate,o.FrameLimit?o.MaxHz:rate);
            }
            int Next(Options o,Native.Pt p,long now)
            {
                if(!steady||press.Running){
                    int rate=Limit(clock.Rate(p,now,o.HighRefresh?o.RefreshMax:165),o);
                    if(o.DynamicFrames&&now-lastAction>=o.DynamicAfter&&!press.Running)rate=Math.Min(o.StillRate,rate);
                    return rate;
                }
                if(!lit&&o.IdleSaver&&now-lastAction>=o.IdleSeconds*1000L){
                    if(!trimmed){scene.Release();layer.Release();trimmed=true;}
                    if(registered&&!o.Locator&&!modified&&!press.Held&&!o.TypeDim&&!scene.Pending(o))return -125;
                }
                return -16;
            }
            void CloseWeb()
            {
                if(showing==null)return;
                showing=null;marker?.Hide();layer.Hide();
                RestorePointer();scene.Clear();steady=false;lit=false;
                lastX=lastY=int.MinValue;lastMouse=lastAction=Scene.Now;
                for(int i=0;i<3;i++)pressed[i]=Native.GetAsyncKeyState(keys[i])<0;
            }
            bool ShowWeb(Native.CursorInfo ci,long now,FxConfig cfg)
            {
                var motion=web?.Active;
                if(motion==null){CloseWeb();return false;}
                var pt=ci.Screen;
                if(!WebGate.Enabled(cfg)||WebGate.Abort()||Native.GetForegroundWindow()!=motion.Site.Frame||
                   !motion.Site.StillHere(pt)||!motion.Site.StillHere(motion.Site.Point)||
                   !WebGate.Enabled(WebConfig())){
                    web.Cancel();CloseWeb();return false;
                }
                if(showing!=motion){
                    CloseWeb();RestorePointer();scene.Clear();layer.Hide();lit=false;steady=false;
                    typing.Reset();typingDim=false;
                    showing=motion;lastMouse=lastAction=now;
                }
                if(marker==null)marker=new WebMarker();
                marker.Draw(layer,motion,pt,now,cfg);
                if(owner.pointers==null||!owner.pointers.Feedback(ci.Cursor,0)){
                    web.Cancel();CloseWeb();return false;
                }
                modified=true;
                motion.Step(pt,now,cfg.O.PanSpeed,out int dx,out int dy);
                if(web.Active==motion&&(dx!=0||dy!=0)&&!motion.Site.Scroll(dx,dy)){
                    web.Cancel();CloseWeb();return false;
                }
                return true;
            }
            void Idle()
            {
                web?.Cancel();CloseWeb();
                if(!suspended){
                    RestorePointer();typing.Reset();typingDim=false;scene.Clear();layer.Hide();lit=false;steady=false;
                    if(config!=null&&config.O.IdleSaver){scene.Release();layer.Release();trimmed=true;}
                    lastX=lastY=int.MinValue;lastSample=-1;
                    for(int i=0;i<3;i++)pressed[i]=false;
                    ctrl=false;lastDown=-1000;
                }
                suspended=true;
            }
            int Update()
            {
                var cfg=owner.next;
                if(cfg!=config){
                    // Allow colour and brush changes to re-style the live
                    // geometry without dropping a frame or breaking a stroke.
                    if(cfg==null||config==null||cfg.Zoom!=config.Zoom||
                        cfg.O.Precise!=config.O.Precise||cfg.O.Trail!=config.O.Trail||
                        cfg.O.Click!=config.O.Click||cfg.O.Locator!=config.O.Locator||
                        cfg.O.Press!=config.O.Press||cfg.O.Spring!=config.O.Spring||cfg.O.HideResting!=config.O.HideResting||
                        cfg.O.PressLeft!=config.O.PressLeft||cfg.O.PressMiddle!=config.O.PressMiddle||cfg.O.PressRight!=config.O.PressRight||
                        cfg.O.Selected!=config.O.Selected||
                        (cfg.O.TrailPower==0)!=(config.O.TrailPower==0))Idle();
                    config=cfg;steady=false;
                }
                if(WebGate.Enabled(cfg)){
                    if(web==null)web=new WebGate(WebConfig,owner.Wake,owner.report);
                }else if(web!=null){
                    web.Dispose();web=null;CloseWeb();
                    marker?.Dispose();marker=null;
                }
                bool locate=Interlocked.Exchange(ref owner.locate,0)!=0;
                if(cfg==null||!cfg.Enabled||owner.InPreview){Idle();return -500;}
                var o=cfg.O;
                bool feedback=o.Press||o.Spring||o.HideResting||o.TypeDim;
                bool extras=o.AnyGestures()||o.PanMark||o.Present||o.DragDim||WebGate.Enabled(config);
                if(!(o.Trail||o.Click||o.Locator||o.Halo||feedback||extras||locate||lit)){Idle();return -500;}
                var ci=new Native.CursorInfo {Size=cursorSize};
                if(!Native.GetCursorInfo(ref ci)||ci.Flags!=1){Idle();return -16;}
                var p=ci.Screen;
                long now=Scene.Now;
                if(ShowWeb(ci,now,cfg)){
                    int hz=Limit(clock.Rate(p,now,Math.Min(o.HighRefresh?o.RefreshMax:165,120)),o);
                    return showing.Direction(p)<0?Math.Min(48,hz):hz;
                }
                bool wake=suspended;
                suspended=false;
                Sample(ci,now);
                if(o.Click||feedback||extras){
                    for(int i=0;i<3;i++){
                        bool down=Native.GetAsyncKeyState(keys[i])<0;
                        if(wake)pressed[i]=down;
                        if(pressed[i]!=down)Button(i,down,now,p);
                    }
                }
                if(o.Locator){
                    bool held=Native.GetAsyncKeyState(0x11)<0;
                    if(held&&!ctrl&&!wake){
                        if(now-lastDown<=420){locate=true;lastDown=-1000;}
                        else lastDown=now;
                    }
                    ctrl=held;
                }
                if(locate){scene.Click(p.X,p.Y,now,-1,cfg);steady=false;lastAction=now;trimmed=false;}
                if(scene.Panning){
                    scene.CheckPan(now,ci.Cursor!=IntPtr.Zero&&!standard.Contains(ci.Cursor),
                        Native.GetAsyncKeyState(0x1b)<0||panFocus!=Native.GetForegroundWindow());
                    steady=false;
                }
                if(o.TypeDim||typingDim){
                    bool dim=typing.Test(now,Activity.LastTick(),now-lastMouse<55||pressed[0]||pressed[1]||pressed[2],
                        !o.TypeOnlyText||TypingFade.Editing(ci.Cursor,text),o);
                    if(dim!=typingDim){typingDim=dim;steady=false;}
                }
                if(feedback||modified)AnimatePointer(ci,now,o);
                if(steady)return Next(o,p,now);
                Rectangle b=scene.Measure(now,cfg);
                if(b.IsEmpty){
                    layer.Hide();lit=false;steady=!scene.Pending(o);
                    if(!steady&&!press.Running)return -16;
                    return Next(o,p,now);
                }
                layer.Present(scene,now,cfg,b,typingDim?(byte)(o.TypePower*255/100):(byte)255);lit=true;
                steady=scene.Steady(now,cfg);
                return Next(o,p,now);
            }
            public void Dispose()
            {
                RestorePointer();
                if(registered)Native.RegisterRawInputDevices(new[]{new Native.RawDevice {Page=1,Usage=2,Flags=1}},1,regSize);
                web?.Dispose();marker?.Dispose();scene.Release();layer.Dispose(); DestroyHandle();
            }
        }
    }
}
