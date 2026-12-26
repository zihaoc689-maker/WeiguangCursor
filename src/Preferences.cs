using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Glow
{
    // The shared effect retains the 1.2 field names. Each button can keep an
    // independent copy, including when its override is temporarily disabled.
    internal sealed class ButtonInk
    {
        public bool Own=false,Follow=true;
        public string Color="#7B88FF";
        public int MirrorDepth=60,StarCount=9,GravityReach=75,PulseFill=76;
        public int Style,Pace,Fade=85,Power=89,Duration=330,Width=24,Radius=36,Glow=8;
        public ButtonInk Clone(){return (ButtonInk)MemberwiseClone();}
        public void Capture(Look o)
        {
            Follow=o.ClickFollow;Color=o.ClickColor;Style=o.ClickStyle;Pace=o.ClickPace;Fade=o.ClickFade;
            MirrorDepth=o.MirrorDepth;StarCount=o.StarCount;GravityReach=o.GravityReach;PulseFill=o.PulseFill;
            Power=o.ClickPower;Duration=o.ClickMs;Width=o.ClickWidth;Radius=o.ClickRadius;Glow=o.ClickGlow;
        }
        public void Apply(Look o)
        {
            o.ClickFollow=Follow;o.ClickColor=Color;o.ClickStyle=Style;o.ClickPace=Pace;o.ClickFade=Fade;
            o.MirrorDepth=MirrorDepth;o.StarCount=StarCount;o.GravityReach=GravityReach;o.PulseFill=PulseFill;
            o.ClickPower=Power;o.ClickMs=Duration;o.ClickWidth=Width;o.ClickRadius=Radius;o.ClickGlow=Glow;
        }
        public void Normalize()
        {
            Color=Look.Hex(Color,"#7B88FF");Style=Look.Bound(Style,0,Names.ClickStyles.Length-1);
            Pace=Look.Bound(Pace,0,2);Fade=Look.Bound(Fade,25,95);
            MirrorDepth=Look.Bound(MirrorDepth,0,100);StarCount=Look.Bound(StarCount,4,24);
            GravityReach=Look.Bound(GravityReach,20,100);PulseFill=Look.Bound(PulseFill,0,100);
            Power=Look.Bound(Power,0,100);Duration=Look.Bound(Duration,80,2000);
            Width=Look.Bound(Width,5,160);Radius=Look.Bound(Radius,8,160);Glow=Look.Bound(Glow,0,32);
        }
    }

    internal partial class Look
    {
        public bool Adaptive=false, Gradient=false, Triple=false, Flow=false;
        public int SlowWidth=42,SlowLength=32,SlowLight=53,FastSpeed=1250;
        public string GradientMiddle="#906BFF",GradientEnd="#41E7C2";
        public int GradientStop=48,FlowPeriod=1350,FlowDepth=35,FlowBands=2;
        public ButtonInk[] Inks=new ButtonInk[3];

        public bool Press=false,Spring=false,PressLeft=true,PressRight=true,PressMiddle=true;
        public int PressDepth=14,PressTime=66,ReturnTime=195,Overshoot=4;
        public bool SystemScheme=false,HideResting=false;
        public int HideAfter=3500;

        public bool HasPress(int button)
        {
            return (Press||Spring)&&(button==0?PressLeft:button==1?PressRight:PressMiddle);
        }
        public bool HasInk(int button){return Inks[button]!=null&&Inks[button].Own;}
        public bool CanClick(int button)
        {
            return Click&&Rings(button)>0&&(HasInk(button)?Inks[button].Power:ClickPower)>0;
        }
        public bool AnyClick(){return CanClick(0)||CanClick(1)||CanClick(2);}
        public ButtonInk Ink(int button)
        {
            if(Inks[button]==null){Inks[button]=new ButtonInk();Inks[button].Capture(this);}
            return Inks[button];
        }
        public void SetRings(int button,int count)
        {
            if(button==0)LeftRings=count;else if(button==1)RightRings=count;else MiddleRings=count;
        }
        static readonly FieldInfo[] fields=typeof(Look).GetFields(BindingFlags.Instance|BindingFlags.Public);
        internal static ButtonInk[] CopyInks(ButtonInk[] inks)
        {
            var copy=new ButtonInk[3];
            if(inks!=null)for(int i=0;i<Math.Min(3,inks.Length);i++)copy[i]=inks[i]?.Clone();
            return copy;
        }
        internal void CopyTo(Look target)
        {
            foreach(var f in fields)f.SetValue(target,f.GetValue(this));
            target.Inks=CopyInks(Inks);target.Mix=CloneMix(Mix);CopyInks15(target);
        }
        internal Look SnapshotLook(){var result=new Look();CopyTo(result);return result;}
        void NormalizeExtras()
        {
            NormalizeMix();NormalizeMotion();
            if(Inks==null||Inks.Length!=3)Inks=CopyInks(Inks);
            foreach(var ink in Inks)ink?.Normalize();
            SlowWidth=Bound(SlowWidth,5,100);SlowLength=Bound(SlowLength,5,100);SlowLight=Bound(SlowLight,0,100);
            FastSpeed=Bound(FastSpeed,150,4200);
            GradientMiddle=Hex(GradientMiddle,"#906BFF");GradientEnd=Hex(GradientEnd,"#41E7C2");
            GradientStop=Bound(GradientStop,10,90);FlowPeriod=Bound(FlowPeriod,300,6000);
            FlowDepth=Bound(FlowDepth,0,100);FlowBands=Bound(FlowBands,1,6);
            PressDepth=Bound(PressDepth,3,36);PressTime=Bound(PressTime,30,240);
            ReturnTime=Bound(ReturnTime,60,600);Overshoot=Bound(Overshoot,1,10);
            HideAfter=Bound(HideAfter,1000,20000);
        }
    }

    internal sealed class Shortcut
    {
        public bool Enabled=false;
        // MOD_ALT, MOD_CONTROL, MOD_SHIFT, MOD_WIN, plus a virtual key code.
        public int Mods=3,Key;
        internal Shortcut Clone(){return (Shortcut)MemberwiseClone();}
        internal static readonly string[] Labels={"暂停或启用","显示或隐藏光效","切换外形","切换场景","打开设置","定位指针","切换应用规则","开关拖尾"};
        static readonly string letters="PFCSOLRT";
        internal static Shortcut Default(int i){return new Shortcut{Key=letters[i]};}
        internal static Shortcut[] Defaults()
        {
            var a=new Shortcut[Labels.Length];for(int i=0;i<a.Length;i++)a[i]=Default(i);return a;
        }
        internal static bool Valid(int mods,int key)
        {
            return mods>=1&&mods<=15&&((key>=0x41&&key<=0x5a)||(key>=0x30&&key<=0x39)||
                (key>=0x70&&key<=0x87&&key!=0x7B)||(key>=0x60&&key<=0x69)||
                (key>=0x21&&key<=0x28)||key==0x20||key==0x2D||key==0x2E);
        }
        internal string Display()
        {
            string key=Key>=0x70&&Key<=0x87?"F"+(Key-0x6F):
                Key>=0x60&&Key<0x6A?"Num "+(Key-0x60):
                Key==0x20?"Space":Key==0x21?"PgUp":Key==0x22?"PgDn":
                Key<0x30?((System.Windows.Forms.Keys)Key).ToString():((char)Key).ToString();
            return ((Mods&2)!=0?"Ctrl + ":"")+((Mods&1)!=0?"Alt + ":"")+((Mods&4)!=0?"Shift + ":"")+((Mods&8)!=0?"Win + ":"")+key;
        }
    }

    internal sealed class Profile
    {
        public string Id="",Name="";
        public Look Values=new Look();
        internal Profile Clone(){return new Profile{Id=Id,Name=Name,Values=Values?.SnapshotLook()};}
    }
    internal sealed class AppRule
    {
        public bool Enabled=true;
        public string App="",Target="";
        internal AppRule Clone(){return (AppRule)MemberwiseClone();}
        internal static string Key(string text)
        {
            string name=(text??"").Trim().Trim('"');
            int slash=Math.Max(name.LastIndexOf('/'),name.LastIndexOf('\\'));
            if(slash>=0)name=name.Substring(slash+1);
            if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
            if(name.Length>200||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return "";
            return name.Trim();
        }
    }

    // The active manual look is stored at the top level for backward
    // compatibility. A foreground-app override never writes into this look.
    internal sealed partial class Options
    {
        public string Selected="home";
        public List<Profile> Profiles=new List<Profile>();
        public List<AppRule> Rules=new List<AppRule>();
        public bool AutoRules=false,Shortcuts=false;
        public Shortcut[] Keys=Shortcut.Defaults();

        public bool FastInput=false,StableInput=false,CapsFirst=true;
        public bool SmartInput=false, WarmColors=false;
        public int BurstMs=36,BurstTime=1000;
        public int ProbeMs=55,HoldUnknown=420,ConfirmMs=35;
        public bool FrameLimit=false,IdleSaver=false;
        public int MaxHz=90,IdleSeconds=5;
        public bool EffectsMuted=false;

        internal static readonly string[] Builtins={"home","office","code","game","show","read"};
        internal static readonly string[] Titles={"日常","办公","编程","游戏","演示","阅读"};
        internal static readonly string[] Notes={"沿用原有指针和光效","弱化拖尾与点击反馈","文字区域隐藏拖尾","切回 Windows 原指针","放大指针和点击光圈","静止后暂时隐藏指针"};
        internal const int MaxProfiles=48,MaxRules=256;
        public Options VisualCopy()
        {
            var c=(Options)MemberwiseClone();
            c.Inks=CopyInks(Inks);c.Mix=CloneMix(Mix);CopyInks15(c);
            // No references to mutable UI collections on the effects thread.
            c.Profiles=null;c.Rules=null;c.Keys=null;c.Monitors=null;c.Favorites=null;
            return c;
        }
        public Options ForButton(int button)
        {
            if(!HasInk(button))return this;
            var c=VisualCopy();Inks[button].Apply(c);return c;
        }
        public Options Clone()
        {
            var c=VisualCopy();
            c.Profiles=Profiles?.Select(p=>p?.Clone()).ToList()??new List<Profile>();
            c.Rules=Rules?.Select(p=>p?.Clone()).ToList()??new List<AppRule>();
            c.Monitors=Monitors?.Select(m=>m?.Clone()).ToList()??new List<MonitorRule>();
            c.Favorites=Favorites==null?new List<string>():new List<string>(Favorites);
            c.Keys=Keys?.Select(p=>p?.Clone()).ToArray()??Shortcut.Defaults();
            return c;
        }
        public Profile FindProfile(string id){return Profiles?.Find(p=>p!=null&&p.Id==id);}
        public string SceneName(){return FindProfile(Selected)?.Name??Titles[0];}
        internal static Look MakeLook(int index,Look source)
        {
            var v=source.SnapshotLook();v.SystemScheme=false;v.HideResting=false;
            if(index==1){
                v.Trail=true;v.TrailPower=29;v.TrailMs=115;v.TrailWidth=18;v.TrailLength=116;
                v.TrailGlow=3;v.ClickPower=48;v.ClickRadius=21;v.Halo=false;v.Precise=true;
            }else if(index==2){
                v.FixedMode=0;v.Trail=true;v.TrailLength=110;v.TrailPower=43;v.TrailMs=100;
                v.ClickPower=45;v.ClickRadius=20;v.Halo=false;v.Precise=true;
            }else if(index==3){
                v.SystemScheme=true;v.Trail=false;v.Halo=false;v.Click=false;v.Press=v.Spring=false;v.FullScreen=true;
            }else if(index==4){
                v.Size=Math.Max(48,v.Size);v.Trail=true;v.TrailWidth=45;v.TrailLength=220;v.TrailMs=245;v.TrailPower=84;
                v.Click=true;v.ClickPower=95;v.ClickMs=560;v.ClickRadius=64;v.LeftRings=2;v.RightRings=3;
                v.Halo=true;v.HaloPower=28;v.HaloRadius=45;v.Locator=true;v.FullScreen=false;
            }else if(index==5){
                v.Trail=false;v.Click=false;v.Halo=false;v.Press=v.Spring=false;v.HideResting=true;v.HideAfter=3500;
            }
            return v;
        }
        internal void EnsureProfiles()
        {
            if(Profiles==null)Profiles=new List<Profile>();
            for(int i=0;i<Builtins.Length;i++){
                if(FindProfile(Builtins[i])!=null)continue;
                var seed=FindProfile("home")?.Values??this;
                Profiles.Insert(Math.Min(i,Profiles.Count),new Profile{Id=Builtins[i],Name=Titles[i],
                    Values=i==0?SnapshotLook():MakeLook(i,seed)});
            }
            if(FindProfile(Selected)==null)Selected="home";
        }
        internal void Snapshot()
        {
            var p=FindProfile(Selected);if(p!=null)p.Values=SnapshotLook();
        }
        internal bool Switch(string id)
        {
            var next=FindProfile(id);
            if(next==null||next.Id==Selected)return false;
            Snapshot();next.Values.CopyTo(this);Selected=id;return true;
        }
        internal Profile SaveAs(string name)
        {
            name=(name??"").Trim();
            if(name.Length==0||name.Length>20||Profiles.Count>=MaxProfiles||
                Profiles.Exists(p=>p.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))return null;
            var fresh=new Profile{Id=Guid.NewGuid().ToString("N"),Name=name,Values=SnapshotLook()};
            Profiles.Add(fresh);Switch(fresh.Id);return fresh;
        }
        internal const string DemoId="glow-1.3";
        internal Profile CreateDemo()
        {
            var existing=FindProfile(DemoId);
            if(existing!=null){Switch(existing.Id);return existing;}
            if(Profiles.Count>=MaxProfiles)return null;
            string name="动效示例";
            for(int n=2;Profiles.Exists(p=>p.Name.Equals(name,StringComparison.OrdinalIgnoreCase));n++)name="动效示例 "+n;
            var sample=new Look{
                Shape=0,Size=36,Chinese=Chinese,English=English,Caps=Caps,Unknown=Unknown,
                TrailPower=100,TrailSmooth=75,TrailLength=596,TrailMs=750,TrailWidth=100,TrailGlow=18,
                TrailFollow=false,TrailColor="#4DEBC4",Adaptive=true,SlowWidth=34,SlowLength=34,SlowLight=50,FastSpeed=500,
                Gradient=true,Triple=true,GradientMiddle="#6698FF",GradientEnd="#CA6EFF",GradientStop=42,
                Flow=true,FlowPeriod=2000,FlowDepth=42,FlowBands=2,
                ClickMs=1080,ClickFade=80,ClickRadius=79,ClickWidth=46,ClickGlow=13,ClickPower=98,
                LeftRings=2,RightRings=1,MiddleRings=1,
                Press=true,PressTime=95,PressDepth=25,Spring=true,ReturnTime=310,Overshoot=8
            };
            for(int j=0;j<3;j++){
                var ink=sample.Ink(j);ink.Own=true;ink.Follow=false;
                ink.Color=new[]{"#4DEBC4","#67A5FF","#FF7DA7"}[j];
                ink.Style=new[]{0,2,4}[j];ink.Duration=new[]{1060,1170,1120}[j];
            }
            var result=new Profile{Id=DemoId,Name=name,Values=sample};
            Profiles.Add(result);Switch(result.Id);return result;
        }
        internal bool Remove(string id)
        {
            if(Builtins.Contains(id))return false;
            if(Selected==id)Switch("home");
            Rules.RemoveAll(r=>r.Target==id);
            return Profiles.RemoveAll(p=>p.Id==id)>0;
        }
        internal string Match(string exe)
        {
            if(!AutoRules||String.IsNullOrEmpty(exe)||Rules==null)return Selected;
            var rule=Rules.Find(a=>a.Enabled&&String.Equals(a.App,exe,StringComparison.OrdinalIgnoreCase));
            return rule==null?Selected:rule.Target;
        }
        internal Options Runtime(string scene)
        {
            if(scene==Selected)return this;
            var p=FindProfile(scene);if(p==null)return this;
            var c=VisualCopy();p.Values.CopyTo(c);c.Selected=scene;return c;
        }
        internal void Normalize()
        {
            NormalizeLook();
            Exclusions=Exclusions??"";
            if(Exclusions.Length>3000)Exclusions=Exclusions.Substring(0,3000);
            BurstMs=Bound(BurstMs,20,100);BurstTime=Bound(BurstTime,250,3500);
            ProbeMs=Bound(ProbeMs,25,250);ConfirmMs=Bound(ConfirmMs,0,200);HoldUnknown=Bound(HoldUnknown,50,2000);
            NormalizeSmart();MaxHz=Bound(MaxHz,30,500);IdleSeconds=Bound(IdleSeconds,1,60);
            var hot=Keys;Keys=Shortcut.Defaults();
            if(hot!=null)for(int k=0;k<Math.Min(Keys.Length,hot.Length);k++)
                if(hot[k]!=null&&Shortcut.Valid(hot[k].Mods,hot[k].Key))Keys[k]=hot[k];
            if(Profiles==null)Profiles=new List<Profile>();
            var ids=new HashSet<string>(StringComparer.Ordinal);
            Profiles.RemoveAll(p=>p==null||p.Values==null||String.IsNullOrWhiteSpace(p.Name)||
                String.IsNullOrWhiteSpace(p.Id)||p.Id.Length>50||!ids.Add(p.Id));
            foreach(var p in Profiles){
                p.Name=p.Name.Trim();if(p.Name.Length>20)p.Name=p.Name.Substring(0,20);
                p.Values.NormalizeLook();
            }
            EnsureProfiles();
            if(Profiles.Count>MaxProfiles)Profiles.RemoveRange(MaxProfiles,Profiles.Count-MaxProfiles);
            if(FindProfile(Selected)==null)Selected="home";
            if(Rules==null)Rules=new List<AppRule>();
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Rules.RemoveAll(r=>r==null||FindProfile(r.Target)==null||(r.App=AppRule.Key(r.App)).Length==0||!seen.Add(r.App));
            if(Rules.Count>MaxRules)Rules.RemoveRange(MaxRules,Rules.Count-MaxRules);
        }
    }
}
