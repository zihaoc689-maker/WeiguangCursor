using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Glow
{
    internal sealed partial class Preview
    {
        internal bool ClickPage{get;private set;}
        internal bool IsPlaying{get{return playing;}}
        readonly Dictionary<int,BitmapSource> stills=new Dictionary<int,BitmapSource>();
        static readonly int[] displayOrder={0,2,1};
        static readonly string[] mouseLabels={"左键","中键","右键"};
        int solo=-1;
        long returnAt;
        float previewScale=1;
        internal void ShowClickPage(bool on)
        {
            if(ClickPage==on)return;
            Stop();ClickPage=on;stills.Clear();Refresh();
        }
        double ClickCenter(int col){return ActualWidth*(.185+col*.315);}
        double ClickHeight(){return ActualHeight*.425;}
        bool Available(int button)
        {
            return options.CanClick(button);
        }
        internal void ReplayClicks(int button=-1)
        {
            if(!ClickPage||config==null||asleep||!IsVisible||hovered)return;
            if(playing)Stop();
            if(reduced||!options.AnyClick())return;
            scene.Clear();start=Scene.Now;solo=button;
            float room=(float)Math.Max(10,Math.Min(ActualWidth*.148,ActualHeight*.34));
            float maximum=1;
            for(int i=0;i<3;i++)if(Available(i)&&(button==-1||button==i))
                maximum=Math.Max(maximum,ClickMotion.Reach(config.ForButton(i).O,config.Zoom));
            previewScale=Math.Min(1,room/maximum);
            var visual=previewScale>=1?config:new FxConfig(options,options.Accent(Input),config.Zoom*previewScale,true);
            int delay=0;returnAt=0;
            for(int col=0;col<3;col++){
                int id=displayOrder[col];
                if((button!=-1&&button!=id)||!Available(id))continue;
                scene.Click((float)ClickCenter(col),(float)ClickHeight(),start+delay,id,visual);
                int duration=visual.ForButton(id).O.ClickMs;
                returnAt=Math.Max(returnAt,delay+duration+295);
                delay+=Math.Min(185,Math.Max(80,duration*38/100));
            }
            if(delay==0)return;
            last=-1;playing=true;needsRedraw=true;Playing?.Invoke(true);UpdateTimer();InvalidateVisual();
        }

        void DrawClickGallery(DrawingContext dc,long now)
        {
            double w=ActualWidth,h=ActualHeight;
            double y=ClickHeight();
            double side=Math.Max(20,Math.Min(w*.29,h*.69));
            string muted=Back==0?"#AFC2DB":"#425570";
            long elapsed=now-start;
            bool any=false;
            double opacity=playing?Smooth((elapsed-returnAt)/220.0):1;
            if(Back==2)dc.DrawRectangle(Ui.B("#E4FBFBF9"),null,new Rect(0,0,w,h));
            for(int col=0;col<3;col++){
                int id=displayOrder[col],count=options.Rings(id);
                bool enabled=Available(id);
                double x=ClickCenter(col);
                if(enabled){
                    any=true;
                    BitmapSource image;
                    if(!stills.TryGetValue(id,out image)){
                        var opt=config.ForButton(id).O;
                        string accent=opt.ClickFollow?options.Accent(Input):opt.ClickColor;
                        // Match slider changes at a constant magnification, then fit large effects.
                        float reach=opt.ClickRadius*.94f+opt.ClickWidth*.10f+opt.ClickGlow+2;
                        float scale=128f/Math.Max(46,reach);
                        image=ClickArtwork.Sample(opt,accent,256,count,count>2?.535f:count==2?.445f:.389f,scale);
                        stills[id]=image;
                    }
                    double alpha=solo>=0&&id!=solo?1:opacity;
                    if(alpha>.001){
                        dc.PushOpacity(alpha);
                        dc.DrawImage(image,new Rect(x-side/2,y-side/2,side,side));
                        dc.Pop();
                    }
                }else{
                    var pen=new Pen(Ui.B(Back==0?"#425065":"#B4C1D0"),1.45);
                    dc.DrawEllipse(null,pen,new Point(x,y),13,13);
                    dc.DrawLine(pen,new Point(x-9,y+9),new Point(x+9,y-9));
                }
                double labelY=Math.Min(h-23,y+side*.44);
                string text=mouseLabels[col]+"  ·  "+(enabled?(options.HasInk(id)?Names.ClickStyles[config.ForButton(id).O.ClickStyle]+" · ":"")+count+" 圈":"已关闭");
                if(h>85){
                    if(w<435&&options.HasInk(id)&&enabled){
                        DrawText(dc,mouseLabels[col]+" · "+count+" 圈",x,labelY,12,muted,true);
                        DrawText(dc,Names.ClickStyles[config.ForButton(id).O.ClickStyle],x,labelY+18,11.5,muted,true);
                    }else DrawText(dc,text,x,labelY,w<320?11.5:12.5,muted,true);
                }
            }
            if(h>186){
                string replay=previewScale>.999f?"原尺寸演示":"演示缩放至 "+(int)Math.Round(100*previewScale)+"%";
                string note=!options.Click?"点击光效已关闭":!any?"请检查按键开关与光效亮度":
                    reduced?"已跟随系统减少动画":playing?replay:"在画布中单击可按原尺寸试用";
                DrawText(dc,note,w/2,h-22,12,Back==0?"#8FA4BF":"#566D89",true);
            }
            if(playing)PaintFx(dc,now);else needsRedraw=false;
        }
    }
}
