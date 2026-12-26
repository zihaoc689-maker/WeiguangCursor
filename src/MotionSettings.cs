using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        static readonly string[] GestureNames={"双击","长按","滚轮"};
        void TrailStyles(Options o)
        {
            var row=new UniformGrid{Columns=4,Rows=2,Height=75};
            for(int j=0;j<Names.FxStyles.Length;j++){
                int k=j;
                var item=Ui.Button(Names.FxStyles[k],()=>{
                    o.TrailStyle=k;Changed();BuildOptions(true);
                    if(Stage.IsPlaying)Stage.Stop();
                    if(o.Trail&&!session.MotionOff)Stage.TogglePlay();
                },true).Name("拖尾样式 · "+Names.FxStyles[k]);
                item.Padding=new Thickness(1);Ui.Selected(item,o.TrailStyle==k,true);
                row.Children.Add(item.Gap(1,1,1,1));
            }
            var demo=Ui.Button(Ui.Row(Ui.Glyph("M6 4L19 12L6 20Z",14,Ui.Green),Ui.Text("试播",12,Ui.Green).Gap(4)),()=>{
                if(Stage.IsPlaying)Stage.Stop();Stage.TogglePlay();
            },true).Name("试播拖尾");
            demo.Padding=new Thickness(1);row.Children.Add(demo);
            Add(Ui.Box(row,Ui.Dark,null,10,3).Gap(0,4,0,5));
            switch(o.TrailStyle){
                case 3:
                    Range("色相跨度",o.AuroraSpan,5,100,1,"%",v=>o.AuroraSpan=v,reset:Defaults.AuroraSpan);
                    Range("变化周期",o.AuroraCycle,300,6000,10,"ms",v=>o.AuroraCycle=v,reset:Defaults.AuroraCycle);break;
                case 4:
                    Range("彗头大小",o.CometHead,100,240,1,"%",v=>o.CometHead=v,reset:Defaults.CometHead);
                    Range("收尾强度",o.CometTail,5,100,1,"%",v=>o.CometTail=v,reset:Defaults.CometTail);break;
                case 5:
                    Range("笔压变化",o.InkPressure,0,100,1,"%",v=>o.InkPressure=v,reset:Defaults.InkPressure);
                    Range("墨迹纹理",o.InkGrain,0,100,1,"%",v=>o.InkGrain=v,reset:Defaults.InkGrain);break;
                case 6:
                    Range("光点间隔",o.FireflyGap,6,56,1,"px",v=>o.FireflyGap=v,reset:Defaults.FireflyGap);
                    Range("漂移幅度",o.FireflyDrift,0,45,1,"px",v=>o.FireflyDrift=v,reset:Defaults.FireflyDrift);
                    Range("闪烁周期",o.FireflyCycle,300,5000,10,"ms",v=>o.FireflyCycle=v,reset:Defaults.FireflyCycle);break;
            }
        }
        void StrokeSettings()
        {
            var o=S;
            if(!o.Trail)Toggle("启用移动拖尾",o.Trail,v=>o.Trail=v);
            Toggle("停下时收尾",o.SoftStop,v=>o.SoftStop=v,"停止移动时从尾端逐渐缩短。",true);
            Range("收束强度",o.StopSpeed,0,100,1,"%",v=>o.StopSpeed=v,false,o.SoftStop,reset:Defaults.StopSpeed);
            Toggle("急转时减弱重叠",o.SoftenTurn,v=>o.SoftenTurn=v,"",true);
            Range("减弱幅度",o.TurnDim,0,100,1,"%",v=>o.TurnDim=v,false,o.SoftenTurn,reset:Defaults.TurnDim);
            Toggle("拖动时减淡",o.DragDim,v=>o.DragDim=v,"",true);
            Range("移动阈值",o.DragDistance,1,28,1,"px",v=>o.DragDistance=v,false,o.DragDim,reset:Defaults.DragDistance);
            Range("保留亮度",o.DragPower,0,100,1,"%",v=>o.DragPower=v,false,o.DragDim,reset:Defaults.DragPower);
            Toggle("切换配色时平滑过渡",o.ColorBlend,v=>o.ColorBlend=v,"",true);
            Range("过渡时间",o.BlendTime,40,800,5,"ms",v=>o.BlendTime=v,false,o.ColorBlend,reset:Defaults.BlendTime);
            Divider(true);
            ToggleReset("三段衰减曲线",o.ShapeCurve,v=>o.ShapeCurve=v,"还原曲线",()=>InPageReset(()=>{
                o.WidthStart=Defaults.WidthStart;o.WidthMiddle=Defaults.WidthMiddle;o.WidthEnd=Defaults.WidthEnd;
                o.LightStart=Defaults.LightStart;o.LightMiddle=Defaults.LightMiddle;o.LightEnd=Defaults.LightEnd;
            }),"以基础值为 100%，可分别设置头部、中段和尾端。",true);
            TipText("以基础粗细和亮度为 100%，三点之间平滑过渡。");
            Range("头部粗细",o.WidthStart,5,180,1,"%",v=>o.WidthStart=v,false,o.ShapeCurve,reset:Defaults.WidthStart);
            Range("中段粗细",o.WidthMiddle,5,180,1,"%",v=>o.WidthMiddle=v,false,o.ShapeCurve,reset:Defaults.WidthMiddle);
            Range("尾端粗细",o.WidthEnd,0,180,1,"%",v=>o.WidthEnd=v,false,o.ShapeCurve,reset:Defaults.WidthEnd);
            Range("头部亮度",o.LightStart,0,100,1,"%",v=>o.LightStart=v,false,o.ShapeCurve,reset:Defaults.LightStart);
            Range("中段亮度",o.LightMiddle,0,100,1,"%",v=>o.LightMiddle=v,false,o.ShapeCurve,reset:Defaults.LightMiddle);
            Range("尾端亮度",o.LightEnd,0,100,1,"%",v=>o.LightEnd=v,false,o.ShapeCurve,reset:Defaults.LightEnd);
        }
        void StyleTuning(int style,int button,GestureInk extra=null)
        {
            var ink=button>=0?S.Ink(button):null;
            if(style==6)Range("镜面反光",extra?.MirrorDepth??ink?.MirrorDepth??S.MirrorDepth,0,100,1,"%",v=>{
                if(extra!=null)extra.MirrorDepth=v;else if(ink!=null)ink.MirrorDepth=v;else S.MirrorDepth=v;
            },reset:60);
            if(style==7)Range("星点数量",extra?.StarCount??ink?.StarCount??S.StarCount,4,24,1,"个",v=>{
                if(extra!=null)extra.StarCount=v;else if(ink!=null)ink.StarCount=v;else S.StarCount=v;
            },reset:9);
            if(style==8)Range("聚拢范围",extra?.GravityReach??ink?.GravityReach??S.GravityReach,20,100,1,"%",v=>{
                if(extra!=null)extra.GravityReach=v;else if(ink!=null)ink.GravityReach=v;else S.GravityReach=v;
            },reset:75);
            if(style==9)Range("脉冲填充",extra?.PulseFill??ink?.PulseFill??S.PulseFill,0,100,1,"%",v=>{
                if(extra!=null)extra.PulseFill=v;else if(ink!=null)ink.PulseFill=v;else S.PulseFill=v;
            },reset:76);
        }
        void GestureSettings()
        {
            var o=S;var item=o.Gesture(gesture);var name=GestureNames[gesture];
            var tabs=new Segments(GestureNames,gesture,n=>{gesture=n;BuildOptions();UpdateArt();},35,13);
            Add(tabs.Gap(0,0,0,6));
            ToggleReset("启用"+name+"光效",item.Enabled,v=>item.Enabled=v,"恢复默认",()=>{
                var seed=GestureInk.Fresh(gesture);
                if(gesture==0){o.DoubleInk=seed;o.DoubleGap=380;o.DoubleRange=6;o.DoubleButtons=1;}
                if(gesture==1){o.HoldInk=seed;o.HoldMs=490;o.HoldRange=7;o.HoldRepeat=false;o.HoldInterval=740;o.HoldButtons=1;}
                if(gesture==2){o.WheelInk=seed;o.WheelGap=92;o.WheelDirection=true;}
                Changed();BuildOptions(true);
            },"独立于普通点击开关。关闭后保留参数。");
            if(gesture<2){
                for(int j=0;j<3;j++){
                    int id=new[]{0,2,1}[j];int mask=1<<id;
                    int enabled=gesture==0?o.DoubleButtons:o.HoldButtons;
                    Toggle(buttonNames[id]+"触发",(enabled&mask)!=0,v=>{
                        int m=gesture==0?o.DoubleButtons:o.HoldButtons;
                        m=v?m|mask:m&~mask;
                        if(gesture==0)o.DoubleButtons=m;else o.HoldButtons=m;
                    });
                }
                if(gesture==0){
                    Range("最长间隔",o.DoubleGap,120,750,5,"ms",v=>o.DoubleGap=v,reset:Defaults.DoubleGap);
                    Range("最大偏移",o.DoubleRange,1,24,1,"px",v=>o.DoubleRange=v,reset:Defaults.DoubleRange);
                }else{
                    Range("按住时长",o.HoldMs,200,1800,10,"ms",v=>o.HoldMs=v,reset:Defaults.HoldMs);
                    Range("移动容差",o.HoldRange,2,30,1,"px",v=>o.HoldRange=v,reset:Defaults.HoldRange);
                    Toggle("重复播放",o.HoldRepeat,v=>o.HoldRepeat=v,"",true);
                    if(o.HoldRepeat)Range("重复间隔",o.HoldInterval,200,2300,10,"ms",v=>o.HoldInterval=v,reset:Defaults.HoldInterval);
                }
            }else{
                Toggle("显示滚动方向",o.WheelDirection,v=>o.WheelDirection=v);
                Range("最短间隔",o.WheelGap,25,400,1,"ms",v=>o.WheelGap=v,reset:Defaults.WheelGap);
                TipText("此处控制转动滚轮的光效。按下滚轮后的图标在「中键滚动」设置。");
                Link(PanPage,"设置浏览器免扩展滚动");
            }
            Divider(true);
            var grid=new UniformGrid{Rows=2,Columns=5,Height=120};
            for(int j=0;j<Names.ClickStyles.Length;j++){
                int k=j;bool on=k==item.Style;var img=Ui.Picture(30);img.Source=ClickArtwork.Icon(k,on);
                var b=Ui.Button(Ui.Col(img,Ui.Text(Names.ClickStyles[k],12,on?Ui.Green:Ui.Dim)),()=>{
                    item.Style=k;Changed();BuildOptions(true);
                    if(Stage.IsPlaying)Stage.Stop();if(item.Enabled)Stage.TogglePlay();
                },true);b.Padding=new Thickness(0);Ui.Selected(b,on,true);
                b.Name(name+" · "+Names.ClickStyles[k]);grid.Children.Add(b);
            }
            Add(Ui.Box(grid,Ui.Dark,null,10,3).Gap(0,2,0,5));
            StyleTuning(item.Style,-1,item);
            Follow(name,item.Follow,v=>item.Follow=v,item.Color,v=>item.Color=v);
            Choices("扩散节奏",Names.ClickPaces,item.Pace,v=>item.Pace=v);
            var d=GestureInk.Fresh(gesture);
            Range("波纹数量",item.Rings,1,4,1,"圈",v=>item.Rings=v,reset:d.Rings);
            Range("亮度",item.Power,0,100,1,"%",v=>item.Power=v,reset:d.Power);
            Range("持续时间",item.Duration,80,2000,5,"ms",v=>item.Duration=v,reset:d.Duration);
            Range("渐隐占比",item.Fade,25,95,1,"%",v=>item.Fade=v,reset:d.Fade);
            Range("线条粗细",item.Width,5,160,1,"px",v=>item.Width=v,true,reset:d.Width);
            Range("扩散半径",item.Radius,8,160,1,"px",v=>item.Radius=v,reset:d.Radius);
            Range("辉光宽度",item.Glow,0,32,1,"px",v=>item.Glow=v,reset:d.Glow);
        }
    }
}
