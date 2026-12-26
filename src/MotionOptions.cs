using System;

namespace Glow
{
    // Extra gestures never overwrite an existing left / middle / right setup.
    internal sealed class GestureInk
    {
        public bool Enabled=false,Follow=true;
        public string Color="#50D6BE";
        public int MirrorDepth=60,StarCount=9,GravityReach=75,PulseFill=76;
        public int Style=7, Power=82, Duration=460, Width=20, Radius=42, Glow=7, Fade=86, Pace=0, Rings=1;
        internal GestureInk Clone(){return (GestureInk)MemberwiseClone();}
        internal static GestureInk Fresh(int kind)
        {
            if(kind==1)return new GestureInk{Style=8,Duration=700,Radius=40};
            if(kind==2)return new GestureInk{Style=9,Duration=255,Radius=19,Power=64,Width=15,Glow=4};
            return new GestureInk{Style=7,Rings=2};
        }
        internal void Normalize()
        {
            Color=Look.Hex(Color,"#50D6BE");Style=Look.Bound(Style,0,Names.ClickStyles.Length-1);
            MirrorDepth=Look.Bound(MirrorDepth,0,100);StarCount=Look.Bound(StarCount,4,24);
            GravityReach=Look.Bound(GravityReach,20,100);PulseFill=Look.Bound(PulseFill,0,100);
            Power=Look.Bound(Power,0,100);Duration=Look.Bound(Duration,80,2000);
            Width=Look.Bound(Width,5,160);Radius=Look.Bound(Radius,8,160);Glow=Look.Bound(Glow,0,32);
            Fade=Look.Bound(Fade,25,95);Pace=Look.Bound(Pace,0,2);Rings=Look.Bound(Rings,1,4);
        }
        internal void Apply(Look o)
        {
            o.Click=true;o.ClickFollow=Follow;o.ClickColor=Color;o.ClickStyle=Style;o.ClickPace=Pace;
            o.ClickFade=Fade;o.MirrorDepth=MirrorDepth;o.StarCount=StarCount;o.GravityReach=GravityReach;o.PulseFill=PulseFill;
            o.ClickPower=Power;o.ClickMs=Duration;o.ClickWidth=Width;
            o.ClickRadius=Radius;o.ClickGlow=Glow;
        }
    }
    internal partial class Look
    {
        public bool SoftStop=false,SoftenTurn=false,DragDim=false,ColorBlend=false,ShapeCurve=false;
        public bool EasePrecise=true;
        public int StopSpeed=62,TurnDim=66,DragPower=24,DragDistance=5,BlendTime=210,PreciseMs=105;
        public int WidthStart=100,WidthMiddle=77,WidthEnd=20,LightStart=100,LightMiddle=68,LightEnd=5;
        public int AuroraSpan=64,AuroraCycle=2100,CometHead=155,CometTail=65;
        public int InkPressure=64,InkGrain=38,FireflyGap=18,FireflyDrift=14,FireflyCycle=1300;
        public int MirrorDepth=60,StarCount=9,GravityReach=75,PulseFill=76;
        public GestureInk DoubleInk=GestureInk.Fresh(0),HoldInk=GestureInk.Fresh(1),WheelInk=GestureInk.Fresh(2);
        public int DoubleGap=380,DoubleRange=6,HoldMs=490,HoldRange=7,WheelGap=92;
        public bool HoldRepeat=false,WheelDirection=true;
        public int HoldInterval=740,DoubleButtons=1,HoldButtons=1;
        public bool PanMark=false,PanAnimated=true,PanFollow=true,PanHorizontal=true;
        public int PanFamily=-1,PanSize=44,PanPower=96,PanPeriod=960,PanDeadzone=12,PanSpeed=100,PanMode=0;
        public string PanColor="#4CE4C0";
        public bool TypeDim=false,TypeOnlyText=true;
        public int TypeDelay=100,TypePower=18,TypeResume=900;
        public bool Present=false,PresentSpot=true,PresentClicks=true,PresentGuide=false;
        public int PresentRadius=58,PresentPower=52,PresentMs=570,PresentSize=130;
        public string PresentColor="#FFD266";
        internal GestureInk Gesture(int id){return id==0?DoubleInk:id==1?HoldInk:WheelInk;}
        internal bool AnyGestures(){return DoubleInk.Enabled||HoldInk.Enabled||WheelInk.Enabled;}
        internal void CopyInks15(Look dst)
        {
            dst.DoubleInk=DoubleInk?.Clone()??GestureInk.Fresh(0);
            dst.HoldInk=HoldInk?.Clone()??GestureInk.Fresh(1);
            dst.WheelInk=WheelInk?.Clone()??GestureInk.Fresh(2);
        }
        void NormalizeMotion()
        {
            if(DoubleInk==null)DoubleInk=GestureInk.Fresh(0);
            if(HoldInk==null)HoldInk=GestureInk.Fresh(1);
            if(WheelInk==null)WheelInk=GestureInk.Fresh(2);
            DoubleInk.Normalize();HoldInk.Normalize();WheelInk.Normalize();
            StopSpeed=Bound(StopSpeed,0,100);TurnDim=Bound(TurnDim,0,100);DragPower=Bound(DragPower,0,100);
            DragDistance=Bound(DragDistance,1,28);BlendTime=Bound(BlendTime,40,800);PreciseMs=Bound(PreciseMs,40,320);
            WidthStart=Bound(WidthStart,5,180);WidthMiddle=Bound(WidthMiddle,5,180);WidthEnd=Bound(WidthEnd,0,180);
            LightStart=Bound(LightStart,0,100);LightMiddle=Bound(LightMiddle,0,100);LightEnd=Bound(LightEnd,0,100);
            AuroraSpan=Bound(AuroraSpan,5,100);AuroraCycle=Bound(AuroraCycle,300,6000);
            CometHead=Bound(CometHead,100,240);CometTail=Bound(CometTail,5,100);
            InkPressure=Bound(InkPressure,0,100);InkGrain=Bound(InkGrain,0,100);
            FireflyGap=Bound(FireflyGap,6,56);FireflyDrift=Bound(FireflyDrift,0,45);FireflyCycle=Bound(FireflyCycle,300,5000);
            MirrorDepth=Bound(MirrorDepth,0,100);StarCount=Bound(StarCount,4,24);
            GravityReach=Bound(GravityReach,20,100);PulseFill=Bound(PulseFill,0,100);
            DoubleGap=Bound(DoubleGap,120,750);DoubleRange=Bound(DoubleRange,1,24);
            HoldMs=Bound(HoldMs,200,1800);HoldRange=Bound(HoldRange,2,30);HoldInterval=Bound(HoldInterval,200,2300);
            WheelGap=Bound(WheelGap,25,400);DoubleButtons&=7;HoldButtons&=7;
            PanFamily=Bound(PanFamily,-1,Names.Shape.Length-1);PanSize=Bound(PanSize,24,96);
            PanPeriod=Bound(PanPeriod,350,2800);PanPower=Bound(PanPower,5,100);PanDeadzone=Bound(PanDeadzone,4,40);
            PanSpeed=Bound(PanSpeed,10,260);PanMode=Bound(PanMode,0,2);PanColor=Hex(PanColor,"#4CE4C0");
            TypeDelay=Bound(TypeDelay,0,750);TypePower=Bound(TypePower,0,90);TypeResume=Bound(TypeResume,200,4000);
            PresentRadius=Bound(PresentRadius,22,160);PresentPower=Bound(PresentPower,5,100);
            PresentMs=Bound(PresentMs,200,1600);PresentSize=Bound(PresentSize,100,220);PresentColor=Hex(PresentColor,"#FFD266");
        }
    }
}
