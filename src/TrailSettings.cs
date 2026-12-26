using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using G=System.Drawing;
using GI=System.Drawing.Imaging;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        int trailPage;
        Image trailExample;
        Border gradientBar;
        void TrailOptions(Options o)
        {
            var pages=new Segments(new[]{"基础","自适应","渐变与流光"},trailPage,i=>{trailPage=i;BuildOptions();},35,12.5);
            Add(pages.Gap(0,1,0,6));
            if(trailPage==0)Link(StrokePage,"拖动、转向与衰减曲线");
            if(trailPage==1){
                ToggleReset("自适应拖尾",o.Adaptive,v=>o.Adaptive=v,"恢复默认",()=>InPageReset(()=>{
                    var d=new Options();o.Adaptive=false;o.SlowLength=d.SlowLength;o.SlowLight=d.SlowLight;
                    o.SlowWidth=d.SlowWidth;o.FastSpeed=d.FastSpeed;
                }),"慢移更细、更短、更淡。快速移动时使用基础参数。",true);
                var sample=Ui.Grid("44,44","48,*");
                sample.Put(Ui.Text("慢移",12,Ui.Dim));sample.Put(Ui.Text("快移",12,Ui.Dim),1);
                trailExample=new Image{Stretch=Stretch.Fill,Height=88};
                sample.Put(trailExample,0,1,2);sample.ClipToBounds=true;
                var card=Ui.Box(sample,Ui.Dark,null,10);
                card.Padding=new Thickness(14,3,12,3);Add(card.Gap(0,5,0,7));
                Range("慢速粗细",o.SlowWidth,5,100,1,"%",v=>o.SlowWidth=v,false,o.Adaptive,reset:Defaults.SlowWidth);
                Range("慢速长度",o.SlowLength,5,100,1,"%",v=>o.SlowLength=v,false,o.Adaptive,reset:Defaults.SlowLength);
                Range("慢速亮度",o.SlowLight,0,100,1,"%",v=>o.SlowLight=v,false,o.Adaptive,reset:Defaults.SlowLight);
                Range("快速阈值",o.FastSpeed,150,4200,10,"px/s",v=>o.FastSpeed=v,false,o.Adaptive,reset:Defaults.FastSpeed);
                TipText("示意图按比例展示快慢差异。慢速参数取基础数值的百分比，速度达到阈值时使用完整效果。");
            }else if(trailPage==2){
                ToggleReset("渐变配色",o.Gradient,v=>o.Gradient=v,"恢复默认",()=>InPageReset(()=>{
                    var d=new Options();o.Gradient=o.Triple=o.Flow=false;o.GradientMiddle=d.GradientMiddle;o.GradientEnd=d.GradientEnd;
                    o.GradientStop=d.GradientStop;o.FlowPeriod=d.FlowPeriod;o.FlowDepth=d.FlowDepth;o.FlowBands=d.FlowBands;
                }),"使用两种或三种颜色。流光也可独立使用。",true);
                gradientBar=Ui.Box(null,Ui.Dark,null,6);gradientBar.Height=10;
                Add(gradientBar.Gap(1,5,1,6));
                Follow("拖尾",o.TrailFollow,v=>o.TrailFollow=v,o.TrailColor,v=>o.TrailColor=v);
                if(o.Gradient){
                    Toggle("加入中间色",o.Triple,v=>o.Triple=v,"开启三色渐变。",true);
                    if(o.Triple){
                        Swatch("中间颜色",o.GradientMiddle,v=>o.GradientMiddle=v);
                        Range("中间位置",o.GradientStop,10,90,1,"%",v=>o.GradientStop=v,reset:Defaults.GradientStop);
                    }
                    Swatch("尾部颜色",o.GradientEnd,v=>o.GradientEnd=v);
                }else TipText("起点沿用拖尾颜色，开启渐变可再选择尾色和中间色。");
                Divider(true);
                Toggle("流光",o.Flow,v=>o.Flow=v,"沿拖尾移动的明暗变化，可搭配纯色或渐变色。",true);
                Range("流动周期",o.FlowPeriod,300,6000,10,"ms",v=>o.FlowPeriod=v,false,o.Flow,reset:Defaults.FlowPeriod);
                Range("明暗变化",o.FlowDepth,0,100,1,"%",v=>o.FlowDepth=v,false,o.Flow,reset:Defaults.FlowDepth);
                Range("光带数量",o.FlowBands,1,6,1,"条",v=>o.FlowBands=v,false,o.Flow,reset:Defaults.FlowBands);
            }else{
                TrailBase(o);return;
            }
            UpdateTrailExample(o.Accent(testing==0?session.Current:(Mode)testing));
            if(!o.Trail)TipText("移动拖尾已关闭，可在「基础」中启用。");
        }
        void UpdateTrailExample(string accent)
        {
            var o=S;
            if(gradientBar!=null){
                var start=Ui.Color(o.TrailFollow?accent:o.TrailColor);
                var brush=new LinearGradientBrush(start,o.Gradient?Ui.Color(o.GradientEnd):start,0);
                if(o.Gradient&&o.Triple)brush.GradientStops.Add(new GradientStop(Ui.Color(o.GradientMiddle),o.GradientStop*.01));
                gradientBar.Background=brush;
            }
            if(trailExample==null)return;
            const int w=540,h=176;
            var user=o.VisualCopy();user.Trail=true;user.TrailWidth=72;user.TrailGlow=10;user.TrailPower=94;user.Flow=false;
            var config=new FxConfig(user,accent,2,true);
            var data=new byte[w*h*4];
            using(var bitmap=new G.Bitmap(w,h,GI.PixelFormat.Format32bppPArgb))
            using(var canvas=G.Graphics.FromImage(bitmap)){
                var pen=new TrailRaster();
                for(int k=0;k<2;k++){
                    var path=new List<Trail.Vertex>();
                    bool slow=k==0;
                    float width=slow?o.SlowWidth*.01f:1,energy=slow?o.SlowLight*.01f:1;
                    float length=(w-40)*(slow?o.SlowLength*.01f:1);
                    for(int i=0;i<=32;i++){
                        float t=i/32f;
                        path.Add(new Trail.Vertex{X=w-22-t*length,Y=44+88*k,Fade=energy*(1-t),
                            Width=width*(1-.78f*t),Mix=t,Distance=t*length});
                    }
                    pen.Draw(canvas,config,path,new G.Rectangle(0,k*88,w,88),0);
                }
                pen.Release();canvas.Flush();
                var bits=bitmap.LockBits(new G.Rectangle(0,0,w,h),GI.ImageLockMode.ReadOnly,GI.PixelFormat.Format32bppPArgb);
                try{System.Runtime.InteropServices.Marshal.Copy(bits.Scan0,data,0,data.Length);}
                finally{bitmap.UnlockBits(bits);}
            }
            var image=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,data,w*4);
            image.Freeze();trailExample.Source=image;
        }
        void TrailBase(Options o)
        {
            ToggleReset("启用移动拖尾",o.Trail,v=>o.Trail=v,"恢复默认",()=>InPageReset(()=>{
                var d=new Options();o.Trail=d.Trail;o.TrailFollow=d.TrailFollow;o.TrailColor=d.TrailColor;
                o.TrailStyle=d.TrailStyle;o.TrailPower=d.TrailPower;o.TrailMs=d.TrailMs;o.TrailWidth=d.TrailWidth;o.TrailLength=d.TrailLength;o.TrailGlow=d.TrailGlow;o.TrailSmooth=d.TrailSmooth;o.Precise=d.Precise;
            }));
            TrailStyles(o);
            Follow("拖尾",o.TrailFollow,v=>o.TrailFollow=v,o.TrailColor,v=>o.TrailColor=v);
            Divider(true);
            Range("亮度",o.TrailPower,0,100,1,"%",v=>o.TrailPower=v,reset:Defaults.TrailPower);
            Range("持续时间",o.TrailMs,40,1200,5,"ms",v=>o.TrailMs=v,reset:Defaults.TrailMs);
            Range("线条粗细",o.TrailWidth,5,200,1,"px",v=>o.TrailWidth=v,true,reset:Defaults.TrailWidth);
            Range("平滑度",o.TrailSmooth,0,100,1,"%",v=>o.TrailSmooth=v,reset:Defaults.TrailSmooth);
            Range("最大长度",o.TrailLength,24,1000,2,"px",v=>o.TrailLength=v,reset:Defaults.TrailLength);
            Range("辉光宽度",o.TrailGlow,0,32,1,"px",v=>o.TrailGlow=v,reset:Defaults.TrailGlow);
            Divider(true);
            Toggle("精细模式",o.Precise,v=>o.Precise=v,"",true);
            if(o.Precise){
                Toggle("平滑淡出",o.EasePrecise,v=>o.EasePrecise=v,"进入文字区或准星后淡出原有拖尾。",true);
                Range("淡出时间",o.PreciseMs,40,320,5,"ms",v=>o.PreciseMs=v,false,o.EasePrecise,reset:Defaults.PreciseMs);
            }
            TipText("精细模式在文本选择和准星状态下隐藏拖尾，适合编辑与绘图。");
        }
    }
}
