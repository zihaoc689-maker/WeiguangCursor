using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WF=System.Windows.Forms;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        void LayoutSettings()
        {
            var o=S;
            Choices("界面配色",new[]{"深色","浅色","随系统"},o.DeskTheme,v=>o.DeskTheme=v);
            Toggle("简洁视图",o.SimpleView,v=>o.SimpleView=v,"保留常用设置。左下角可以随时切换。",true);
            Toggle("八款外形同步预览状态",o.SyncGallery,v=>o.SyncGallery=v);
            TipText("选中忙碌、移动等状态后，可在八张卡片上同步比较。");
            Divider();
            Toggle("单击托盘打开快捷面板",o.QuickPanel,v=>o.QuickPanel=v,"关闭时单击仍打开主窗口。",true);
            Range("面板宽度",o.PanelWidth,300,460,5,"px",v=>o.PanelWidth=v,false,o.QuickPanel,reset:Defaults.PanelWidth);
            Toggle("关闭窗口时收至托盘",o.CloseToTray,v=>o.CloseToTray=v);
            Divider();
            TipText("Ctrl + F 查找设置，Ctrl + Z 撤销，Ctrl + Y 重做。右击滑杆可单独恢复默认值。按住底部对比键可查看上一次调整前的预览。");
        }
        void SmartSettings()
        {
            var o=S;
            Toggle("输入时淡化指针和光效",o.TypeDim,v=>o.TypeDim=v,"",true);
            if(o.TypeDim){
                Toggle("仅在文本区域触发",o.TypeOnlyText,v=>o.TypeOnlyText=v);
                Range("开始延时",o.TypeDelay,0,750,5,"ms",v=>o.TypeDelay=v,reset:Defaults.TypeDelay);
                Range("保留亮度",o.TypePower,0,90,1,"%",v=>o.TypePower=v,reset:Defaults.TypePower);
                Range("自动恢复",o.TypeResume,200,4000,10,"ms",v=>o.TypeResume=v,reset:Defaults.TypeResume);
            }
            TipText("根据最近输入时间和鼠标活动推断，移动或点击立即恢复。不记录输入内容。部分应用自绘光标不受影响。");
            Divider(true);
            Toggle("全屏时还原系统指针",o.GamePause,v=>o.GamePause=v);
            Toggle("全屏时暂停光效",o.FullScreen,v=>o.FullScreen=v);
            TipText("还原系统指针时一并暂停光效，退出全屏后恢复。需要区分不同应用时可使用场景规则。");
            Toggle("静止时隐藏指针",o.HideResting,v=>o.HideResting=v,"",true);
            if(o.HideResting)Range("静止时长",o.HideAfter,1000,20000,100,"ms",v=>o.HideAfter=v,reset:Defaults.HideAfter);
            Divider(true);
            Link(ShowPage,"教学与录屏");
            Link(DisplayPage,"按屏幕调整大小和光效");
            Link(SpeedPage,"高刷与电池策略");
            Add(Ui.Button("前台应用规则",()=>OpenPreferences(1)).Gap(0,5));
        }
        void InputSettings()
        {
            var o=S;
            Toggle("大写锁定优先配色",o.CapsFirst,v=>o.CapsFirst=v);
            Toggle("预生成三种状态的指针",o.WarmColors,v=>o.WarmColors=v);
            TipText("自动配色下，后台预生成当前方案的其他颜色。切换更快，会额外使用少量内存。");
            Toggle("输入活跃时加速检测",o.SmartInput,v=>o.SmartInput=v,"",true);
            Range("快速间隔",o.BurstMs,20,100,1,"ms",v=>o.BurstMs=v,false,o.SmartInput,reset:Defaults.BurstMs);
            Range("维持时长",o.BurstTime,250,3500,10,"ms",v=>o.BurstTime=v,false,o.SmartInput,reset:Defaults.BurstTime);
            Toggle("自定义常规识别频率",o.FastInput,v=>o.FastInput=v,"",true);
            Range("检测间隔",o.ProbeMs,25,250,5,"ms",v=>o.ProbeMs=v,false,o.FastInput,reset:Defaults.ProbeMs);
            Toggle("减少输入状态闪烁",o.StableInput,v=>o.StableInput=v,"",true);
            Range("切换确认",o.ConfirmMs,0,200,5,"ms",v=>o.ConfirmMs=v,false,o.StableInput,reset:Defaults.ConfirmMs);
            Range("未知保留",o.HoldUnknown,50,2000,10,"ms",v=>o.HoldUnknown=v,false,o.StableInput,reset:Defaults.HoldUnknown);
            TipText("配色模式选择「自动」时生效。检测间隔越短，响应越快，后台查询也更频繁。");
        }
        void SpeedSettings()
        {
            var o=S;
            Toggle("启用高刷新率",o.HighRefresh,v=>o.HighRefresh=v,"",true);
            Range("刷新上限",o.RefreshMax,166,500,1,"Hz",v=>o.RefreshMax=v,false,o.HighRefresh,reset:Defaults.RefreshMax);
            Toggle("限制桌面光效帧率",o.FrameLimit,v=>o.FrameLimit=v,"",true);
            Range("帧率上限",o.MaxHz,30,500,1,"fps",v=>o.MaxHz=v,false,o.FrameLimit,reset:Defaults.MaxHz);
            Toggle("动态降低帧率",o.DynamicFrames,v=>o.DynamicFrames=v,"",true);
            if(o.DynamicFrames){
                Range("静止延时",o.DynamicAfter,40,800,5,"ms",v=>o.DynamicAfter=v,reset:Defaults.DynamicAfter);
                Range("静止帧率",o.StillRate,15,120,1,"fps",v=>o.StillRate=v,reset:Defaults.StillRate);
            }
            Toggle("空闲时释放光效缓存",o.IdleSaver,v=>o.IdleSaver=v,"",true);
            if(o.IdleSaver)Range("空闲时长",o.IdleSeconds,1,60,1,"秒",v=>o.IdleSeconds=v,reset:Defaults.IdleSeconds);
            TipText("默认跟随屏幕刷新率，最高 165 Hz。高刷上限和帧率上限取较低值，实际速度取决于设备。");
            Divider();
            Toggle("电池供电时自动节能",o.BatterySaver,v=>o.BatterySaver=v,"",true);
            if(o.BatterySaver){
                Toggle("电池供电时限帧",o.BatteryFrames,v=>o.BatteryFrames=v,"",true);
                Range("电池帧率",o.BatteryHz,20,120,1,"fps",v=>o.BatteryHz=v,false,o.BatteryFrames,reset:Defaults.BatteryHz);
                Toggle("电池供电时降低亮度",o.BatteryLight,v=>o.BatteryLight=v,"",true);
                Range("光效亮度",o.BatteryPower,0,100,1,"%",v=>o.BatteryPower=v,false,o.BatteryLight,reset:Defaults.BatteryPower);
                Toggle("电池供电时关闭动画指针",o.BatteryMotion,v=>o.BatteryMotion=v);
                Toggle("电池供电时关闭拖尾",o.BatteryTrail,v=>o.BatteryTrail=v);
            }
            TipText("接通电源自动恢复。当前场景的「节能模式」会将帧率进一步限制在 30 fps。");
        }
        void ShowSettings()
        {
            var o=S;
            Toggle("启用演示聚焦",o.Present,v=>o.Present=v);
            Swatch("强调颜色",o.PresentColor,v=>o.PresentColor=v);
            Toggle("跟随聚光圈",o.PresentSpot,v=>o.PresentSpot=v);
            Toggle("十字引导线",o.PresentGuide,v=>o.PresentGuide=v);
            Range("半径",o.PresentRadius,22,160,1,"px",v=>o.PresentRadius=v,reset:Defaults.PresentRadius);
            Range("亮度",o.PresentPower,5,100,1,"%",v=>o.PresentPower=v,reset:Defaults.PresentPower);
            Divider(true);
            Toggle("点击时额外强调",o.PresentClicks,v=>o.PresentClicks=v,"",true);
            Range("强调大小",o.PresentSize,100,220,1,"%",v=>o.PresentSize=v,false,o.PresentClicks,reset:Defaults.PresentSize);
            Range("强调时长",o.PresentMs,200,1600,10,"ms",v=>o.PresentMs=v,false,o.PresentClicks,reset:Defaults.PresentMs);
            Divider(true);
            Toggle("全屏时暂停光效",o.FullScreen,v=>o.FullScreen=v);
            if(o.GamePause||o.FullScreen)TipText("如需在全屏演示中使用，请关闭「智能场景」中的全屏还原和全屏暂停。");
            TipText("演示聚焦只添加屏幕标记。录制时请选择能捕捉桌面效果层的模式。");
        }
        string selectedScreen;
        void DisplaySettings()
        {
            var o=S;
            Toggle("按显示器应用独立设置",o.DisplayRules,v=>o.DisplayRules=v);
            var screens=WF.Screen.AllScreens;
            if(screens.Length==0){TipText("未检测到可用的显示器。");return;}
            if(!screens.Any(x=>x.DeviceName==selectedScreen))selectedScreen=screens[0].DeviceName;
            for(int i=0;i<screens.Length;i++){
                var screen=screens[i];
                string title="显示器 "+(i+1)+(screen.Primary?"  ·  主屏":"")+"     "+screen.Bounds.Width+" × "+screen.Bounds.Height;
                var btn=Ui.Button(title,()=>{selectedScreen=screen.DeviceName;BuildOptions(true);});
                btn.Height=34;Ui.Selected(btn,selectedScreen==screen.DeviceName,true);Add(btn.Gap(0,3,0,3));
            }
            var rule=o.ScreenRule(selectedScreen)??new MonitorRule();
            MonitorRule Edit(){return o.ScreenRule(selectedScreen,true);}
            ToggleReset("启用本屏规则",rule.Enabled&&o.ScreenRule(selectedScreen)!=null,v=>{
                var item=Edit();if(item!=null)item.Enabled=v;
            },"恢复默认",()=>InPageReset(()=>o.Monitors.RemoveAll(m=>m.Device==selectedScreen)),"",true);
            if(o.ScreenRule(selectedScreen)!=null){
                Toggle("单独缩放指针",rule.SizeOn,v=>rule.SizeOn=v,"",true);
                Range("相对大小",rule.Scale,50,200,1,"%",v=>rule.Scale=v,false,rule.SizeOn,true,100);
                Toggle("单独调整光效亮度",rule.LightOn,v=>rule.LightOn=v,"",true);
                Range("相对亮度",rule.Power,0,100,1,"%",v=>rule.Power=v,false,rule.LightOn,false,100);
                Toggle("允许拖尾",rule.Trail,v=>rule.Trail=v);
                Toggle("允许点击与手势",rule.Click,v=>rule.Click=v);
            }
            TipText("相对当前场景和 Windows 缩放计算。移动到其他屏幕时切换，显示器编号变化后请重新核对。");
        }
        void BuildSimple()
        {
            var o=S;
            switch(tab){
                case 0:
                    Shortcuts(ThemePage,MixPage,PanPage);
                    Range("指针大小",o.Size,16,96,1,"px",v=>o.Size=v,false,true,true,reset:Defaults.Size);
                    Choices("配色模式",new[]{"自动","中文","英文","大写"},o.FixedMode,v=>{o.FixedMode=v;ResetPreviewMode();});
                    Swatch("中文输入",o.Chinese,v=>o.Chinese=v);Swatch("英文输入",o.English,v=>o.English=v);
                    Swatch("大写锁定",o.Caps,v=>o.Caps=v);
                    Toggle("动画指针",o.Animations,v=>o.Animations=v);
                    Toggle("跟随各显示器缩放",o.DpiScale,v=>o.DpiScale=v);
                    Link(LayoutPage,"深浅配色与托盘");break;
                case 1:
                    Toggle("启用移动拖尾",o.Trail,v=>o.Trail=v);TrailStyles(o);
                    Range("亮度",o.TrailPower,0,100,1,"%",v=>o.TrailPower=v,reset:Defaults.TrailPower);
                    Range("持续时间",o.TrailMs,40,1200,5,"ms",v=>o.TrailMs=v,reset:Defaults.TrailMs);
                    Range("线条粗细",o.TrailWidth,5,200,1,"px",v=>o.TrailWidth=v,true,reset:Defaults.TrailWidth);
                    Range("平滑度",o.TrailSmooth,0,100,1,"%",v=>o.TrailSmooth=v,reset:Defaults.TrailSmooth);
                    Link(StrokePage,"拖动、转向与衰减");break;
                case 2:
                    Shortcuts(GesturePage,PanPage);
                    Toggle("启用点击光效",o.Click,v=>o.Click=v);
                    ClickStyles(o,()=>{},-1);StyleTuning(o.ClickStyle,-1);
                    Range("亮度",o.ClickPower,0,100,1,"%",v=>o.ClickPower=v,reset:Defaults.ClickPower);
                    Range("持续时间",o.ClickMs,80,2000,10,"ms",v=>o.ClickMs=v,reset:Defaults.ClickMs);
                    Range("扩散半径",o.ClickRadius,8,160,1,"px",v=>o.ClickRadius=v,reset:Defaults.ClickRadius);
                    Toggle("按下收缩",o.Press,v=>o.Press=v);Toggle("松开回弹",o.Spring,v=>o.Spring=v);break;
                case 3:
                    Toggle("启用指针光晕",o.Halo,v=>o.Halo=v);Toggle("静止时也显示",o.HaloAlways,v=>o.HaloAlways=v);
                    Range("亮度",o.HaloPower,0,100,1,"%",v=>o.HaloPower=v,reset:Defaults.HaloPower);
                    Range("半径",o.HaloRadius,6,130,1,"px",v=>o.HaloRadius=v,reset:Defaults.HaloRadius);
                    Toggle("连按两次 Ctrl 定位指针",o.Locator,v=>o.Locator=v);
                    Link(ShowPage,"录屏与演示");break;
                default:
                    Shortcuts(LayoutPage,SmartPage,DisplayPage);Shortcuts(KeyPage,SpeedPage,ThemePage);
                    Toggle("开机自启动",Store.AutoStart,v=>Store.AutoStart=v,"登录后在托盘运行。",false,!session.PreviewOnly);
                    Toggle("关闭窗口时收至托盘",o.CloseToTray,v=>o.CloseToTray=v);
                    Toggle("启用桌面光效",!o.EffectsMuted,v=>o.EffectsMuted=!v);
                    Toggle("全屏时暂停光效",o.FullScreen,v=>o.FullScreen=v);
                    Add(Ui.Button("场景、应用规则与快捷键",()=>OpenPreferences(0)).Gap(0,5));break;
            }
            Divider(true);
            Add(Ui.Button("切换到高级设置",ViewMode,true));
        }
    }
}
