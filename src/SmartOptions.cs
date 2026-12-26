using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Glow
{
    internal sealed class MonitorRule
    {
        public string Device="";
        public bool Enabled=true,SizeOn=true,LightOn=true,Trail=true,Click=true;
        public int Scale=100,Power=100;
        internal MonitorRule Clone(){return (MonitorRule)MemberwiseClone();}
        internal void Normalize(){Scale=Look.Bound(Scale,50,200);Power=Look.Bound(Power,0,100);}
    }
    internal sealed partial class Options
    {
        public bool DisplayRules=false,BatterySaver=false,GamePause=false;
        public bool BatteryLight=true,BatteryFrames=true,BatteryMotion=false,BatteryTrail=false;
        public bool HighRefresh=false,DynamicFrames=false;
        public int RefreshMax=240,StillRate=45,DynamicAfter=120,BatteryHz=48,BatteryPower=65;
        public List<MonitorRule> Monitors=new List<MonitorRule>();
        public bool SimpleView=false,QuickPanel=false,SyncGallery=false;
        public int DeskTheme=0,PanelWidth=340;
        public List<string> Favorites=new List<string>();
        internal MonitorRule ScreenRule(string name,bool create=false)
        {
            var item=Monitors?.Find(m=>string.Equals(m.Device,name,StringComparison.OrdinalIgnoreCase));
            if(create&&item==null&&Monitors!=null&&Monitors.Count<32){
                item=new MonitorRule{Device=name};Monitors.Add(item);
            }
            return item;
        }
        void NormalizeSmart()
        {
            RefreshMax=Bound(RefreshMax,166,500);StillRate=Bound(StillRate,15,120);DynamicAfter=Bound(DynamicAfter,40,800);
            BatteryHz=Bound(BatteryHz,20,120);BatteryPower=Bound(BatteryPower,0,100);
            DeskTheme=Bound(DeskTheme,0,2);PanelWidth=Bound(PanelWidth,300,460);
            if(Monitors==null)Monitors=new List<MonitorRule>();
            Monitors=Monitors.Where(x=>x!=null&&!string.IsNullOrWhiteSpace(x.Device)&&x.Device.Length<=80)
                .GroupBy(x=>x.Device,StringComparer.OrdinalIgnoreCase).Select(x=>x.First()).Take(32).ToList();
            foreach(var m in Monitors)m.Normalize();
            Favorites=(Favorites??new List<string>()).Where(x=>!string.IsNullOrEmpty(x)&&x.Length<=64).Distinct().Take(40).ToList();
        }
        // Apply transient policy to a detached snapshot. Never save a display's
        // scaling factor or a battery cap into a profile (or compound them).
        internal Options Adjusted(Options owner,string device,bool battery)
        {
            var m=owner.DisplayRules?owner.ScreenRule(device):null;
            if(m!=null&&!m.Enabled)m=null;
            bool save=battery&&owner.BatterySaver;
            if(m==null&&!save)return this;
            var v=VisualCopy();
            int power=100;
            if(m!=null){
                if(m.SizeOn){
                    v.Size=Bound((v.Size*m.Scale+50)/100,16,96);
                    if(v.Mix!=null)foreach(var slot in v.Mix)if(slot!=null&&slot.Pixels>0)
                        slot.Pixels=Bound((slot.Pixels*m.Scale+50)/100,16,96);
                }
                if(m.LightOn)power=m.Power;
                if(!m.Trail)v.Trail=false;
                if(!m.Click){v.Click=false;v.DoubleInk.Enabled=v.HoldInk.Enabled=v.WheelInk.Enabled=v.PresentClicks=false;}
            }
            if(save){
                if(owner.BatteryFrames){v.MaxHz=v.FrameLimit?Math.Min(v.MaxHz,owner.BatteryHz):owner.BatteryHz;v.FrameLimit=true;}
                if(owner.BatteryLight)power=power*owner.BatteryPower/100;
                if(owner.BatteryMotion){
                    v.Animations=v.PanAnimated=v.Press=v.Spring=false;
                    if(v.Mix!=null)foreach(var slot in v.Mix)if(slot!=null)slot.Motion=1;
                }
                if(owner.BatteryTrail)v.Trail=false;
            }
            v.TrailPower=v.TrailPower*power/100;v.ClickPower=v.ClickPower*power/100;
            v.HaloPower=v.HaloPower*power/100;v.PresentPower=v.PresentPower*power/100;
            v.PanPower=v.PanPower*power/100;
            for(int i=0;i<3;i++){
                if(v.Inks[i]!=null)v.Inks[i].Power=v.Inks[i].Power*power/100;
                v.Gesture(i).Power=v.Gesture(i).Power*power/100;
            }
            return v;
        }
    }
    internal sealed class EnvironmentPolicy
    {
        IntPtr monitor;
        string screen;
        Options applied,source;
        bool battery,lastBattery;
        long powerAt,displayAt;
        internal bool OnBattery {get{return battery;}}
        internal string Name {get{return screen;}}
        internal Options Resolve(Options owner,Options look,Native.Pt pt,long now,bool force,out bool changed)
        {
            changed=source!=look||force;
            if(owner.BatterySaver&&(force||now>=powerAt)){
                powerAt=now+3000;
                try{battery=SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Offline;}catch{battery=false;}
            }
            if(!owner.BatterySaver)battery=false;
            if(lastBattery!=battery){changed=true;lastBattery=battery;}
            if(owner.DisplayRules){
                IntPtr id=Native.MonitorFromPoint(pt,2);
                if(force||id!=monitor||now>=displayAt){
                    displayAt=now+5000;monitor=id;
                    string key=Screen.FromPoint(new System.Drawing.Point(pt.X,pt.Y)).DeviceName;
                    if(key!=screen){screen=key;changed=true;}
                }
            }else screen=null;
            if(changed){source=look;applied=look.Adjusted(owner,screen,battery);}
            return applied;
        }
    }
}
