using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        readonly DispatcherTimer gallery=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(50)};
        BitmapSource[,] galleryFrames;
        string galleryKey,galleryColor;
        Role galleryState;
        int galleryIndex=-1,period;
        Role GalleryRole(){return S.SyncGallery||detail==MixPage?Roles.Visible[chosenRole]:Role.Arrow;}
        void InitializeGallery()
        {
            gallery.Tick+=(s,e)=>{
                if(!IsVisible||WindowState==WindowState.Minimized||galleryFrames==null){gallery.Stop();return;}
                int n=galleryFrames.GetLength(1);
                int frame=(int)(Scene.Now%period*n/period);
                if(galleryIndex==frame)return;
                galleryIndex=frame;
                for(int i=0;i<8;i++){
                    var pic=galleryFrames[i,frame];
                    if(pic==null)galleryFrames[i,frame]=pic=Art.Raster(i,galleryState,galleryColor,82,frame/(double)n);
                    shapePics[i].Source=pic;
                }
            };
        }
        void RefreshGallery(Role role,string col)
        {
            var spec=S.Resolve(role,1,!session.MotionOff);
            int n=Roles.Frames(role,spec.Animated);
            if(detail==PanPage||n<2||!IsVisible||WindowState==WindowState.Minimized){
                gallery.Stop();
                if(galleryFrames!=null&&detail!=PanPage)for(int i=0;i<8;i++)shapePics[i].Source=Art.Raster(i,role,col,96);
                galleryFrames=null;galleryKey=null;return;
            }
            period=spec.Period*(role==Role.Work||role==Role.Busy?1:2);
            string key=role+"/"+col+"/"+n;
            if(galleryKey!=key){
                galleryKey=key;galleryFrames=new BitmapSource[8,n];
                galleryColor=col;galleryState=role;galleryIndex=-1;
            }
            if(!gallery.IsEnabled)gallery.Start();
        }
        void PickFamily(int family)
        {
            if(detail==PanPage){S.PanFamily=family;Changed();BuildOptions(true);return;}
            if(detail==MixPage){
                S.Mixed=true;var m=S.Slot(Roles.Visible[chosenRole],true);
                m.Enabled=true;m.Family=family;Changed();BuildOptions(true);return;
            }
            if(S.Shape!=family)session.ChooseShape(family);
        }
    }

    internal sealed partial class Preview
    {
        internal int SpecialPage {get;private set;}=-1;
        BitmapSource panHero;
        string panHeroKey;
        internal void Special(int id)
        {
            if(SpecialPage==id)return;
            Stop();SpecialPage=id;scene.Clear();Refresh();
        }
        internal bool CancelMark()
        {
            if(!scene.Panning)return false;
            scene.CancelPan();needsRedraw=true;InvalidateVisual();return true;
        }
        bool SpecialDemo(long t)
        {
            if(SpecialPage<0)return false;
            float x=(float)ActualWidth*.5f,y=(float)ActualHeight*.49f;
            var o=options;
            if(SpecialPage==3){
                if(t>2680){Stop();return true;}
                if(last<0){
                    scene.Move(x,y,Scene.Now,config,false);
                    scene.InputButton(2,true,x,y,Scene.Now,config,false,true,false);
                }
                float dy=(float)(Math.Min(78,ActualHeight*.32)*Math.Sin(t*Math.PI/1250)*Smooth(t/300.0)*Smooth((2600-t)/300.0));
                position=new Point(x,y+dy);scene.Move(x,y+dy,Scene.Now,config,false);
                if(last<2500&&t>=2500)scene.InputButton(2,false,x,y,Scene.Now,config);
            }else{
                int button=0;int mask=SpecialPage==0?o.DoubleButtons:o.HoldButtons;
                if((mask&1)==0)button=(mask&2)!=0?1:2;
                var ink=o.Gesture(SpecialPage);
                long when=SpecialPage==1?o.HoldMs+100:SpecialPage==0?Math.Min(o.DoubleGap-15,160)+80:90;
                if(t>when+ink.Duration+485){Stop();return true;}
                position=new Point(x,y);scene.Move(x,y,Scene.Now,config,false);
                if(SpecialPage==2){
                    if(last<when&&t>=when)scene.Wheel(x,y,Scene.Now,120,false,config);
                }else{
                    void Hit(bool state){scene.InputButton(button,state,x,y,Scene.Now,config,false,false,false);press.Set(button,state,Scene.Now,o);}
                    if(last<80&&t>=80)Hit(true);
                    if(SpecialPage==0&&last<137&&t>=137)Hit(false);
                    if(SpecialPage==0&&last<when&&t>=when)Hit(true);
                    if(last<when+295&&t>=when+295)Hit(false);
                }
            }
            needsRedraw=true;last=t;return true;
        }
        void SpecialHero(DrawingContext dc,Point center,double h,string muted)
        {
            int id=SpecialPage;double side=Math.Min(134,h*.57);
            if(id==3){
                int family=options.PanFamily<0?options.Shape:options.PanFamily;
                string col=options.PanFollow?options.Accent(Input):options.PanColor;
                var key=family+col;
                if(panHeroKey!=key){panHero=PanArt.Raster(family,col,288);panHeroKey=key;}
                dc.PushOpacity(options.PanPower*.01);
                dc.DrawImage(panHero,new Rect(center.X-side*.5,center.Y-side*.55,side,side));
                dc.Pop();
                DrawText(dc,options.PanSize+" px  ·  "+(options.PanMark?"已启用":"桌面标记已关闭"),center.X,center.Y+side*.54,12,muted,true);
            }else{
                var ink=options.Gesture(id);var style=options.VisualCopy();ink.Apply(style);
                string col=ink.Follow?options.Accent(Input):ink.Color;
                BitmapSource frame;
                if(!stills.TryGetValue(10+id,out frame))
                    stills[10+id]=frame=ClickArtwork.Sample(style,col,300,ink.Rings,.42f,140f/(ink.Radius+ink.Glow+8));
                dc.DrawImage(frame,new Rect(center.X-side*.67,center.Y-side*.71,side*1.34,side*1.34));
                DrawText(dc,Names.ClickStyles[ink.Style]+"  ·  "+(ink.Enabled?ink.Duration+" ms":"已关闭"),center.X,center.Y+side*.57,12,muted,true);
            }
            needsRedraw=false;
        }
    }
}
