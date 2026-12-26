using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Globalization;
using System.Collections.Generic;
using G=System.Drawing;
using GI=System.Drawing.Imaging;

namespace Glow
{
    internal sealed partial class Preview : FrameworkElement
    {
        internal Action<bool> Entered;
        internal Action<bool> Playing;
        Options options=new Options();
        internal Role SelectedRole=Role.Arrow;
        internal Mode Input=Mode.Chinese;
        internal int Back=0;
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Render);
        readonly Scene scene=new Scene();
        readonly Dictionary<string,BitmapSource> frames=new Dictionary<string,BitmapSource>();
        WriteableBitmap fxImage;
        FxConfig config;
        Point position;
        bool hovered,playing,needsRedraw=true,showMoving;
        readonly PressMotion press=new PressMotion();
        bool reduced,asleep,synced;
        long start,last;
        int lastFrame;
        double dpi=1,layoutScale=1;
        internal double LayoutScale {
            set {if(Math.Abs(value-layoutScale)>.001){layoutScale=value;Refresh();}}
        }
        public Preview()
        {
            ClipToBounds=true;Focusable=false;Cursor=Cursors.None;
            System.Windows.Automation.AutomationProperties.SetName(this,"指针试用区");
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            timer.Tick+=Animated;
            IsVisibleChanged+=(s,e)=>{if(!IsVisible){Leave();Stop();Unhook();fxImage=null;}else Refresh();};
            SizeChanged+=(s,e)=>{Refresh();};
            MouseEnter+=(s,e)=>{
                if(playing)Stop();
                hovered=true;Entered?.Invoke(true);SetMouse(e);
            };
            MouseLeave+=(s,e)=>Leave();
            MouseMove+=(s,e)=>{if(!playing)SetMouse(e);};
            MouseDown+=(s,e)=>{
                if(playing)Stop();
                hovered=true;Entered?.Invoke(true);SetMouse(e);
                int button=e.ChangedButton==MouseButton.Left?0:e.ChangedButton==MouseButton.Right?1:2;
                if(!reduced)scene.InputButton(button,true,(float)position.X,(float)position.Y,Scene.Now,config);
                if(!reduced)press.Set(button,true,Scene.Now,options);
                needsRedraw=true;UpdateTimer();InvalidateVisual();e.Handled=true;
            };
            MouseUp+=(s,e)=>{
                var button=e.ChangedButton==MouseButton.Left?0:e.ChangedButton==MouseButton.Right?1:2;
                if(!reduced)scene.InputButton(button,false,(float)position.X,(float)position.Y,Scene.Now,config);
                press.Set(button,false,Scene.Now,options);needsRedraw=true;UpdateTimer();InvalidateVisual();
            };
            MouseWheel+=(s,e)=>{
                if(reduced||!hovered)return;
                SetMouse(e);
                scene.Wheel((float)position.X,(float)position.Y,Scene.Now,e.Delta,false,config);
                needsRedraw=true;UpdateTimer();InvalidateVisual();e.Handled=options.WheelInk.Enabled||SpecialPage==2;
            };
        }

        public void Sleep(bool sleep)
        {
            if(asleep==sleep)return;
            asleep=sleep;
            if(sleep)stillSample=null;
            if(sleep){Leave();Stop();Unhook();fxImage=null;frames.Clear();stills.Clear();scene.Release();}
            else Refresh();
        }
        public void Configure(Options o,Role role,Mode input,int background,bool noMotion)
        {
            bool redraw=o.Shape!=options.Shape||SelectedRole!=role||o.Size!=options.Size||o.Accent(input)!=options.Accent(Input)||o.Animations!=options.Animations;
            bool keepMotion=(playing||hovered)&&SelectedRole==role&&reduced==noMotion&&
                o.Trail==options.Trail&&o.Click==options.Click&&o.Locator==options.Locator&&
                o.DpiScale==options.DpiScale&&o.Precise==options.Precise;
            options=o.VisualCopy();
            var actual=o.Resolve(role,1,!noMotion);
            redraw|=actual.Family!=o.Shape||o.Mixed||this.SelectedRole!=role;
            options.Shape=SpecialPage==3?o.Shape:actual.Family;options.Size=actual.Size;
            options.Animations=actual.Animated;options.Cycle=actual.Period;
            SelectedRole=role;Input=input;Back=background;reduced=noMotion;
            if(redraw)frames.Clear();
            if(ClickPage&&playing)Stop();
            if(ClickPage||SpecialPage>=0)stills.Clear();
            Refresh(keepMotion);
        }
        void Refresh(bool keepMotion=false)
        {
            rebuildSample=true;
            if(SamplePage==0)stillSample=null;
            double scale=VisualTreeHelper.GetDpi(this).DpiScaleX*layoutScale;
            if(scale<=0)scale=1;
            if(scale!=dpi){dpi=scale;frames.Clear();keepMotion=false;}
            var render=options;
            // Preview a disabled gesture without opting the desktop into it.
            if(SpecialPage>=0){
                render=options.VisualCopy();
                if(SpecialPage==3)render.PanMark=true;
                else render.Gesture(SpecialPage).Enabled=true;
            }
            config=new FxConfig(render,options.Accent(Input),options.DpiScale?(float)(1/layoutScale):(float)(1/dpi),true);
            if(!keepMotion){
                if(ClickPage&&playing)Stop();
                press.Clear();scene.Clear();showMoving=false;
                if((hovered||playing)&&!reduced)scene.Move((float)position.X,(float)position.Y,Scene.Now,config,
                    !(options.Precise&&(SelectedRole==Role.Text||SelectedRole==Role.Cross)));
            }
            needsRedraw=true;lastFrame=-1;UpdateTimer();InvalidateVisual();
        }
        void SetMouse(MouseEventArgs e)
        {
            if(config==null)Refresh();
            position=e.GetPosition(this);
            if(!reduced)scene.Move((float)position.X,(float)position.Y,Scene.Now,config,!(options.Precise&&(SelectedRole==Role.Text||SelectedRole==Role.Cross)));
            needsRedraw=true;UpdateTimer();InvalidateVisual();
        }
        void Leave()
        {
            if(!hovered)return;hovered=false;Entered?.Invoke(false);press.Clear();
            if(!playing){scene.Clear();showMoving=false;}
            UpdateTimer();InvalidateVisual();
        }
        public void Locate()
        {
            if(!hovered||reduced||!options.Locator||config==null)return;
            scene.Click((float)position.X,(float)position.Y,Scene.Now,-1,config);
            needsRedraw=true;UpdateTimer();InvalidateVisual();
        }
        internal bool PressPage {get;private set;}
        internal void SetPressPage(bool enabled)
        {
            if(PressPage==enabled)return;
            Stop();PressPage=enabled;press.Clear();InvalidateVisual();UpdateTimer();
        }
        public void TogglePlay()
        {
            if(playing){Stop();return;}
            if(ClickPage){ReplayClicks();return;}
            scene.Clear();start=Scene.Now;last=-1;playing=true;
            Playing?.Invoke(true);UpdateTimer();Demo(0);InvalidateVisual();
        }
        public void Stop()
        {
            if(!playing)return;playing=false;press.Clear();scene.Clear();showMoving=false;
            Playing?.Invoke(false);UpdateTimer();InvalidateVisual();
        }
        static double Smooth(double t)
        {
            t=Math.Max(0,Math.Min(t,1));return t*t*(3-2*t);
        }
        void Demo(long t)
        {
            if(SpecialDemo(t))return;
            if(PressPage){
                if(t>=760+options.ReturnTime){Stop();return;}
                int id=options.HasPress(0)?0:options.HasPress(2)?2:1;
                if(last<125&&t>=125)press.Set(id,true,Scene.Now,options);
                if(last<525&&t>=525)press.Set(id,false,Scene.Now,options);
                last=t;needsRedraw=true;return;
            }
            if(ClickPage){if(t>=returnAt+220)Stop();else needsRedraw=true;return;}
            if(t>=3420){Stop();return;}
            double u=Smooth((t-60)/690.0),v=Smooth((t-1120)/930.0),w=Smooth((t-2490)/750.0);
            position=new Point(ActualWidth*(.48-.26*u+.5*v-.24*w),
                ActualHeight*(.39+.14*u-.12*Math.Sin(Math.PI*u)-.26*Math.Sin(Math.PI*v)-.14*w+.17*Math.Sin(Math.PI*w)));
            float x=(float)position.X,y=(float)position.Y;
            scene.Move(x,y,Scene.Now,config,!(options.Precise&&(SelectedRole==Role.Text||SelectedRole==Role.Cross)));
            if(last<765&&t>=765){scene.Click(x,y,Scene.Now,0,config);press.Set(0,true,Scene.Now,options);}
            if(last<860&&t>=860)press.Set(0,false,Scene.Now,options);
            if(last<2080&&t>=2080){scene.Click(x,y,Scene.Now,1,config);press.Set(1,true,Scene.Now,options);}
            if(last<2170&&t>=2170)press.Set(1,false,Scene.Now,options);
            last=t;needsRedraw=true;
        }
        void Unhook()
        {
            timer.Stop();
            if(synced){CompositionTarget.Rendering-=Animated;synced=false;}
        }
        void UpdateTimer()
        {
            bool animate=(!ClickPage||hovered)&&Roles.Frames(SelectedRole,options.Animations&&!reduced)>1;
            if(asleep||!IsVisible){Unhook();return;}
            bool moving=playing||showMoving||press.Running||(hovered&&needsRedraw);
            if(moving&&!options.Economy){
                timer.Stop();
                if(!synced){CompositionTarget.Rendering+=Animated;synced=true;}
            }else{
                if(synced){CompositionTarget.Rendering-=Animated;synced=false;}
                if(!moving&&!animate){timer.Stop();return;}
                timer.Interval=TimeSpan.FromMilliseconds(moving?32:42);
                if(!timer.IsEnabled)timer.Start();
            }
        }
        int Frame(long now)
        {
            int n=Roles.Frames(SelectedRole,options.Animations&&!reduced);
            int cycle=options.Cycle*(SelectedRole==Role.Busy||SelectedRole==Role.Work?1:2);
            return (int)((now%cycle)*n/cycle);
        }
        void Animated(object sender,EventArgs e)
        {
            long now=Scene.Now;
            if(playing)Demo(now-start);
            if(!playing&&!needsRedraw&&!showMoving&&!press.Running)UpdateTimer();
            if(Frame(now)!=lastFrame||playing||needsRedraw||showMoving||press.Running)InvalidateVisual();
        }
        BitmapSource Picture(int pixels,int index)
        {
            string key=options.Shape+"/"+pixels+"/"+index+"/"+SelectedRole+"/"+options.Accent(Input);
            BitmapSource bitmap;
            if(!frames.TryGetValue(key,out bitmap)){
                if(frames.Count>60)frames.Clear();
                double phase=(double)index/Roles.Frames(SelectedRole,options.Animations&&!reduced);
                bitmap=Art.Raster(options.Shape,SelectedRole,options.Accent(Input),pixels,phase);
                frames[key]=bitmap;
            }
            return bitmap;
        }
        void DrawText(DrawingContext dc,string text,double x,double y,double size,string color,bool centered=false)
        {
            var fmt=new FormattedText(text,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
                new Typeface("Microsoft YaHei UI"),size,Ui.B(color),dpi);
            if(centered)x-=fmt.Width/2;
            dc.DrawText(fmt,new Point(x,y));
        }
        // A restrained color wash makes the current input color visible even
        // on families with a tiny accent. It disappears during real pointer use.
        void Swell(DrawingContext dc,Point center,double r,string rgb)
        {
            Color color=Ui.Color(rgb);
            Color Tint(byte opacity){return Color.FromArgb(opacity,color.R,color.G,color.B);}
            var wash=new RadialGradientBrush(Tint(Back==0?(byte)39:(byte)29),Tint(0));
            dc.DrawEllipse(wash,null,center,r*1.62,r*1.62);
            var inner=new Pen(new SolidColorBrush(Tint(50)),1);
            var outer=new Pen(new SolidColorBrush(Tint(22)),1);
            dc.DrawEllipse(null,inner,center,r*.88,r*.88);
            dc.DrawEllipse(null,outer,center,r*1.12,r*1.12);
        }
        internal int SamplePage;
        WriteableBitmap stillSample;
        Point samplePointer;
        double sampleSide;
        bool rebuildSample=true;
        // Build a single stationary sample through the real renderer. Keeping
        // it cached lets the panel stay idle while sliders still have feedback.
        void SceneSample(DrawingContext dc,int index)
        {
            double w=ActualWidth,h=ActualHeight;
            int pw=(int)Math.Ceiling(Math.Min(1600,w*dpi)),ph=(int)Math.Ceiling(Math.Min(1100,h*dpi));
            if(stillSample==null||stillSample.PixelWidth!=pw||stillSample.PixelHeight!=ph){
                stillSample=new WriteableBitmap(pw,ph,96,96,PixelFormats.Pbgra32,null);rebuildSample=true;
            }
            if(rebuildSample){
                var o=options.VisualCopy();
                bool path=SamplePage==1;
                if(path)o.Halo=o.Present=false;
                else{o.Trail=false;if(SamplePage==2)o.Present=false;else o.Halo=false;}
                const long end=3600;
                float zoom=(float)Math.Min(1.8,Math.Min(w,h)/162);
                if(o.Halo)zoom=(float)Math.Min(zoom,Math.Min(w,h)*.45/(o.HaloRadius+o.HaloGlow+4));
                var fx=new FxConfig(o,o.Accent(Input),zoom,true);
                var stamp=new Scene();
                try{
                    double x=w*.5,y=h*.49;
                    if(path){
                        double span=Math.Min(w*.65,Math.Max(62,o.TrailLength*zoom));
                        for(int j=0;j<=48;j++){
                            double t=j/48d;
                            x=w*.5+(t-.5)*span;
                            y=h*.5+Math.Min(h*.32,span*.39)*(.5-t+.26*Math.Sin((t-.5)*Math.PI*2));
                            stamp.Move((float)x,(float)y,end-(long)((1-t)*Math.Min(195,o.TrailMs*.96)),fx);
                        }
                    }else stamp.Move((float)x,(float)y,end,fx,false);
                    samplePointer=new Point(x,y);sampleSide=Math.Max(18,Math.Min(Math.Min(w,h)*.31,o.Size*zoom));
                    stamp.Measure(end,fx);stillSample.Lock();
                    try{
                        using(var bmp=new G.Bitmap(pw,ph,stillSample.BackBufferStride,GI.PixelFormat.Format32bppPArgb,stillSample.BackBuffer))
                        using(var g=G.Graphics.FromImage(bmp)){
                            g.Clear(G.Color.Transparent);g.ScaleTransform((float)(pw/w),(float)(ph/h));stamp.Draw(g,end,fx);
                        }
                        stillSample.AddDirtyRect(new Int32Rect(0,0,pw,ph));
                    }finally{stillSample.Unlock();}
                }finally{stamp.Release();}
                rebuildSample=false;
            }
            dc.DrawImage(stillSample,new Rect(0,0,w,h));
            int pixels=(int)Math.Round(sampleSide*dpi);
            var hot=Roles.Hot(SelectedRole,pixels);
            dc.DrawImage(Picture(pixels,index),new Rect(samplePointer.X-hot.X/dpi,samplePointer.Y-hot.Y/dpi,sampleSide,sampleSide));
            needsRedraw=false;
        }
        void PaintFx(DrawingContext dc,long now)
        {
            var rect=scene.Measure(now,config);
            showMoving=scene.Pending(config.O)||!rect.IsEmpty&&!scene.Steady(now,config);
            if(rect.IsEmpty){needsRedraw=false;return;}
            int w=Math.Max(1,(int)Math.Ceiling(ActualWidth*dpi)),h=Math.Max(1,(int)Math.Ceiling(ActualHeight*dpi));
            if(fxImage==null||w!=fxImage.PixelWidth||h!=fxImage.PixelHeight)
                fxImage=new WriteableBitmap(w,h,96,96,PixelFormats.Pbgra32,null);
            if(needsRedraw||showMoving){
                fxImage.Lock();
                try {
                    using(var bmp=new G.Bitmap(w,h,fxImage.BackBufferStride,GI.PixelFormat.Format32bppPArgb,fxImage.BackBuffer))
                    using(var g=G.Graphics.FromImage(bmp)){
                        g.Clear(G.Color.Transparent);g.ScaleTransform((float)dpi,(float)dpi);
                        scene.Draw(g,now,config);
                    }
                    fxImage.AddDirtyRect(new Int32Rect(0,0,w,h));
                } finally {fxImage.Unlock();}
            }
            dc.DrawImage(fxImage,new Rect(0,0,ActualWidth,ActualHeight));
            needsRedraw=false;
        }
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w=ActualWidth,h=ActualHeight;
            if(w<2||h<2||config==null)return;
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,h));
            var center=new Point(w*.5,h*.49);
            string muted=Back==0?"#9EB0C8":"#536781";
            string col=options.Accent(Input);
            if(Back==2){
                dc.PushOpacity(hovered||playing?1:.4);
                string[] lines=w<475?new[]{"在文字上试一试","文字选择与标点之间的距离。","输入时观察指针的变化。","Letters, numbers and symbols.","Windows   /   1234567890","精细模式会隐藏文字区拖尾。"}:new[]{"在文字上试一试指针","移动到段落中，观察箭头尖端、彩色标记和文字的间距。","阅读、选字与调整窗口大小时，点击位置应当始终保持准确。","Try the cursor over text, numbers, and punctuation.","Windows   /   1234567890   /   24 px   32 px   48 px","开启精细模式后，文本选择和准星会自动隐藏拖尾。"};
                double startY=Math.Max(6,h/2-95);
                for(int i=0;i<lines.Length;i++)DrawText(dc,lines[i],24,startY+i*31,i==0?19:14,i==0?"#203047":"#526274");
                dc.Pop();
            } else {
                var brush=Ui.B(Back==0?"#44567998":"#397291AA");
                for(double x=w*.5%18;x<w;x+=18)for(double y=h*.5%18;y<h;y+=18)
                    dc.DrawEllipse(brush,null,new Point(x,y),.82,.82);
            }
            long now=Scene.Now;int index=Frame(now);
            lastFrame=index;
            if(ClickPage&&!hovered){DrawClickGallery(dc,now);return;}
            if(SpecialPage>=0&&!hovered&&!playing){SpecialHero(dc,center,h,muted);return;}
            if(!hovered&&!playing&&SamplePage!=0&&(SamplePage==1?options.Trail:SamplePage==2?options.Halo:options.Present)){
                SceneSample(dc,index);return;
            }
            int pixels=options.PixelSize((float)(dpi/layoutScale));
            double side=pixels/dpi;
            if((!playing||PressPage)&&!hovered){
                double r=Math.Min(115,Math.Max(32,Math.Min(w,h)*.349));
                if(Back!=2)Swell(dc,center,r,col);
                double size=r*1.13;
                int heroPixels=Math.Min(384,(int)Math.Round(size*dpi));
                double shift=SelectedRole==Role.Arrow&&(options.Shape==0||options.Shape==6)?size*.136:0;
                double k=PressPage?press.Scale(now):1;
                var anchor=Roles.Hot(SelectedRole,heroPixels);
                dc.DrawImage(Picture(heroPixels,index),new Rect(center.X-size/2+shift+(1-k)*anchor.X*size/heroPixels,
                    center.Y-size/2+(1-k)*anchor.Y*size/heroPixels,size*k,size*k));
                double ax=w-46-Math.Max(side*.5-19,0),ay=h-32;
                if(ax-side*.5>center.X+r+6&&side<h-40){
                    var hotspot=Roles.Hot(SelectedRole,pixels);
                    dc.DrawImage(Picture(pixels,index),new Rect(ax-side/2+(1-k)*hotspot.X/dpi,ay-side+(1-k)*hotspot.Y/dpi,side*k,side*k));
                    DrawText(dc,options.Size+" px",ax,ay+5,11.5,muted,true);
                }
                needsRedraw=false;
            }else{
                PaintFx(dc,now);
                var hot=Roles.Hot(SelectedRole,pixels);
                double k=press.Scale(now);
                if(scene.Panning){
                    int direction=scene.Direction(options,config.Zoom);
                    if(direction<0)return;
                    var marker=Ui.Raw(options.PanFollow?options.Accent(Input):options.PanColor);
                    dc.PushTransform(new TranslateTransform(position.X,position.Y));
                    dc.PushTransform(new RotateTransform(90*direction));
                    dc.DrawGeometry(marker,new Pen(Brushes.White,1.7){LineJoin=PenLineJoin.Round},Geometry.Parse("M0 -10 L9 6 L0 2 L-9 6 Z"));
                    dc.Pop();dc.Pop();return;
                }
                dc.DrawImage(Picture(pixels,index),new Rect(position.X-k*hot.X/dpi,position.Y-k*hot.Y/dpi,side*k,side*k));
            }
        }
    }
}
