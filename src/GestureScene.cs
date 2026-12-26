using System;
using System.Drawing;

namespace Glow
{
    // Button state belongs to each surface. The interactive preview and the
    // desktop use identical thresholds, regardless of the render frame rate.
    internal sealed partial class Scene
    {
        struct Contact {
            internal bool Down,Drag,Moved,CanPair,Held;
            internal float X,Y;
            internal long Start,Next;
        }
        readonly Contact[] hands=new Contact[3];
        long lastWheel=-10000,wheelAt=-10000,guideAt=-10000,panAt,panSeen;
        int wheelX,wheelY;
        float wheelLeft,wheelTop,guideX,guideY,panX,panY;
        bool panActive,panNative,panProven,panCheck;
        internal bool Panning {get{return panActive;}}
        internal int WaveCount {get{return waves.Count;}}
        internal bool Dragging {get{return hands[0].Drag||hands[1].Drag||hands[2].Drag;}}
        internal bool Pending(Look o)
        {
            if(panActive||o.Present&&o.PresentClicks&&guideAt>=0||o.WheelInk.Enabled&&o.WheelDirection&&wheelAt>=0)return true;
            if(o.HoldInk.Enabled)for(int i=0;i<3;i++)
                if(hands[i].Down&&!hands[i].Moved&&(!hands[i].Held||o.HoldRepeat)&&(o.HoldButtons&(1<<i))!=0)return true;
            return false;
        }
        void ClearGestures()
        {
            Array.Clear(hands,0,3);lastWheel=wheelAt=guideAt=-10000;panActive=panProven=false;
        }
        void Release(int button)
        {
            for(int i=0;i<waves.Count;i++){
                var w=waves[i];if(!w.Latched||w.Button!=button)continue;
                w.Latched=false;waves[i]=w;
            }
        }
        void Bind(int button,int previous,long now)
        {
            if(waves.Count==0)return;
            int i=waves.Count-1;
            var w=waves[i];
            if(w.Time!=now||w.Button!=button||w.Locate||w.AtPress.O.ClickStyle!=8||previous==waves.Count&&previous<64)return;
            w.Latched=true;waves[i]=w;
        }
        void Extra(int id,int button,float x,float y,long now,FxConfig cfg,bool latch=false)
        {
            var ink=cfg.O.Gesture(id);if(!ink.Enabled||ink.Power<=0||cfg.Extra(id)==null)return;
            if(waves.Count>=64)waves.RemoveAt(0);
            var actual=cfg.Extra(id);
            waves.Add(new Spot{X=x,Y=y,Time=now,Rings=ink.Rings,AtPress=actual,Button=button,Extra=id+1,
                Latched=latch&&actual.O.ClickStyle==8});
        }
        internal void InputButton(int id,bool down,float x,float y,long now,FxConfig cfg,bool desktop=false,bool eligible=true,bool normal=true,bool allowMarker=true)
        {
            if((uint)id>2||hands[id].Down==down)return;
            var o=cfg.O;var h=hands[id];
            if(!down){
                Track(x,y,now,cfg);Gestures(now,cfg);
                h=hands[id];Release(id);
                if(id==2&&panActive&&(o.PanMode==1||o.PanMode==0&&Distance(x,y,panX,panY)>o.PanDeadzone*cfg.Zoom&&now-panAt>=130))CancelPan();
                h.Down=h.Drag=false;hands[id]=h;
                ribbon.Drag(Dragging,now,o);return;
            }
            bool stop=panActive;CancelPan();
            if(id==2&&allowMarker&&o.PanMark&&!stop&&(eligible||o.PanMode!=0)){
                panX=x;panY=y;panAt=panSeen=now;panActive=true;panNative=desktop;
                panCheck=desktop&&o.PanMode==0;panProven=!panCheck;
            }
            if(o.Present&&o.PresentClicks){guideAt=now;guideX=x;guideY=y;}
            bool pair=h.CanPair&&(o.DoubleButtons&(1<<id))!=0&&now-h.Start<=o.DoubleGap
                &&Distance(x,y,h.X,h.Y)<=o.DoubleRange*cfg.Zoom;
            hands[id]=new Contact{Down=true,Start=now,Next=now+o.HoldMs,X=x,Y=y,CanPair=!pair};
            if(normal){int before=waves.Count;Click(x,y,now,id,cfg);Bind(id,before,now);}
            if(pair)Extra(0,id,x,y,now,cfg,true);
        }
        static float Distance(float x,float y,float a,float b)
        {
            float dx=x-a,dy=y-b;return (float)Math.Sqrt(dx*dx+dy*dy);
        }
        void Track(float x,float y,long now,FxConfig cfg)
        {
            var o=cfg.O;
            for(int i=0;i<3;i++){
                var h=hands[i];if(!h.Down)continue;
                float d=Distance(x,y,h.X,h.Y)/cfg.Zoom;
                if(d>o.DoubleRange)h.CanPair=false;
                if(d>o.HoldRange){h.Moved=true;Release(i);}
                if(d>=o.DragDistance)h.Drag=true;
                hands[i]=h;
            }
            if(o.DragDim||Dragging)ribbon.Drag(Dragging,now,o);
        }
        internal void Wheel(float x,float y,long now,int delta,bool horizontal,FxConfig cfg)
        {
            CancelPan();
            var o=cfg.O;
            if(delta==0||!o.WheelInk.Enabled||now-lastWheel<o.WheelGap)return;
            lastWheel=wheelAt=now;wheelX=horizontal?Math.Sign(delta):0;wheelY=horizontal?0:-Math.Sign(delta);
            wheelLeft=x;wheelTop=y;
            float offset=o.WheelDirection?o.WheelInk.Radius*.7f*cfg.Zoom:0;
            Extra(2,0,x+wheelX*offset,y+wheelY*offset,now,cfg);
        }
        internal void CancelPan(){panActive=panProven=false;}
        internal void CheckPan(long now,bool custom,bool stale)
        {
            if(!panActive)return;
            if(stale){CancelPan();return;}
            if(custom){panProven=true;panSeen=now;}
            if(panCheck&&now-panSeen>(panProven?140:360))CancelPan();
        }
        void Gestures(long now,FxConfig cfg)
        {
            var o=cfg.O;
            if(!o.PanMark)CancelPan();
            if(!o.DragDim)ribbon.Drag(false,now,o);
            if(!o.Present||!o.PresentClicks||now-guideAt>=o.PresentMs)guideAt=-10000;
            if(!o.WheelInk.Enabled||now-wheelAt>=o.WheelInk.Duration)wheelAt=-10000;
            if(!o.HoldInk.Enabled)return;
            for(int i=0;i<3;i++){
                var h=hands[i];
                if(!h.Down||h.Moved||now<h.Next||h.Held&&!o.HoldRepeat||(o.HoldButtons&(1<<i))==0)continue;
                Extra(1,i,h.X,h.Y,now,cfg,!o.HoldRepeat);
                h.Held=true;h.CanPair=false;h.Next=now+o.HoldInterval;hands[i]=h;
            }
        }
        internal int Direction(Look o,float z)
        {
            float dx=o.PanHorizontal?latest.X-panX:0,dy=latest.Y-panY,dead=o.PanDeadzone*z;
            if(Math.Max(Math.Abs(dx),Math.Abs(dy))<=dead)return -1;
            if(o.PanHorizontal&&Math.Abs(dx)>Math.Abs(dy))return dx<0?3:1;
            return dy<0?0:2;
        }
        void MeasureGuide(ref Rectangle box,long now,FxConfig cfg)
        {
            var o=cfg.O;float z=cfg.Zoom;
            if(o.Present&&positioned){
                if(o.PresentSpot||o.PresentGuide)Enclose(ref box,latest.X,latest.Y,(o.PresentRadius+8)*z+3);
                if(guideAt>=0)Enclose(ref box,guideX,guideY,(o.PresentRadius*o.PresentSize*.01f+12)*z+3);
            }
            if(wheelAt>=0&&o.WheelDirection)Enclose(ref box,wheelLeft,wheelTop,(o.WheelInk.Radius+16)*z);
            if(panActive&&panProven)Enclose(ref box,panX,panY,(o.PanSize*.62f+4)*z);
        }
        void DrawGuide(Graphics g,Pen pen,SolidBrush brush,long now,FxConfig cfg)
        {
            var o=cfg.O;float z=cfg.Zoom;
            if(o.Present&&positioned){
                var color=FxConfig.Parse(o.PresentColor);float power=o.PresentPower*.01f;
                float r=o.PresentRadius*z,x=latest.X,y=latest.Y;
                if(o.PresentSpot){
                    brush.Color=Tint(color,power*.24f);Disk(g,brush,x,y,r);
                    Ring(g,pen,color,x,y,r,1.5f*z,power,z*4);
                }
                if(o.PresentGuide){
                    pen.Color=Tint(color,power);pen.Width=z*1.5f;
                    for(int i=-1;i<=1;i+=2){
                        g.DrawLine(pen,x+i*r*.22f,y,x+i*r,y);
                        g.DrawLine(pen,x,y+i*r*.22f,x,y+i*r);
                    }
                }
                if(guideAt>=0){
                    float t=ClickMotion.Ease((now-guideAt)/(float)o.PresentMs);
                    Ring(g,pen,color,guideX,guideY,r*o.PresentSize*.01f*(.18f+.82f*t),z*(4-2*t),power*(1-t),8*z);
                }
            }
            if(wheelAt>=0&&o.WheelDirection){
                var ink=o.WheelInk;float t=ClickMotion.Ease((now-wheelAt)/(float)ink.Duration);
                float k=Math.Min(6,ink.Radius*.34f)*z,r=ink.Radius*z*(.58f+.44f*t);
                float x=wheelLeft+wheelX*r,y=wheelTop+wheelY*r;
                pen.Color=Tint(cfg.Extra(2).Click,(1-t)*ink.Power*.01f);pen.Width=Math.Max(z,ink.Width*.1f*z);
                g.DrawLines(pen,new[]{new PointF(x-(wheelX+wheelY)*k,y-(wheelY-wheelX)*k),
                    new PointF(x,y),new PointF(x-(wheelX-wheelY)*k,y-(wheelY+wheelX)*k)});
            }
            if(panActive&&panProven){
                float side=o.PanSize*z;
                var col=o.PanFollow?cfg.Color:FxConfig.Parse(o.PanColor);
                float cycle=(float)((now-panAt)*Math.PI*2/o.PanPeriod);
                float wave=o.PanAnimated?(float)(.5-.5*Math.Cos(cycle)):0;
                if(panNative&&Distance(latest.X,latest.Y,panX,panY)<side*.59f){
                    // An application's cursor sits above layered windows. Keep
                    // its centre legible until it moves away from the anchor.
                    Ring(g,pen,col,panX,panY,side*(.49f+.035f*wave),1.6f*z,o.PanPower*.009f,3*z);
                }else{
                    panArt.Draw(g,o,col,panX,panY,side,Direction(o,z),wave);
                }
            }
        }
        readonly PanArt panArt=new PanArt();
    }
}
