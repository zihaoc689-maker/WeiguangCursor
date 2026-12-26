using System;
using System.Linq;
using System.Text;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Web.Script.Serialization;

namespace Glow
{
    internal static class ModernTest
    {
        static int n;
        static void Check(bool state,string title){if(!state)throw new Exception(title);n++;}
        static int Compare(object a,object b,string path)
        {
            if(a is Dictionary<string,object> left){
                var right=b as Dictionary<string,object>;Check(right!=null,"object "+path);
                int count=0;
                foreach(var item in left){
                    Check(right.ContainsKey(item.Key),"missing "+path+"."+item.Key);
                    count+=Compare(item.Value,right[item.Key],path+"."+item.Key);
                }
                return count;
            }
            if(a is object[] old){
                var current=b as object[];Check(current!=null&&old.Length==current.Length,"length "+path);
                int size=0;for(int i=0;i<old.Length;i++)size+=Compare(old[i],current[i],path+"["+i+"]");
                return size;
            }
            Check(Equals(a,b),"changed "+path);return 1;
        }
        static void Profile(string input)
        {
            string src=File.ReadAllText(input,Encoding.UTF8);var js=new JavaScriptSerializer();
            File.Copy(input,Store.PathName);
            var o=Store.Load();var initial=File.ReadAllBytes(input);
            Check(!o.Mixed&&!o.AnyGestures()&&!o.PanMark&&!o.SoftStop&&!o.TypeDim&&!o.Present&&!o.HighRefresh,"legacy opt-in");
            Store.Save(o);
            Check(File.ReadAllBytes(Path.Combine(Store.Root,"settings.before-1.5.json")).SequenceEqual(initial),"pre-1.5 backup");
            int same=Compare(js.DeserializeObject(src),js.DeserializeObject(File.ReadAllText(Store.PathName)),"profile");
            Console.WriteLine("Preserved "+same+" original values");
            o.ClickStyle=9;o.Mixed=true;o.Slot(Role.Busy,true).Period=480;
            o.PanMark=true;o.HoldInk.Enabled=true;o.ShapeCurve=true;Store.Save(o);
            Check(File.ReadAllBytes(Path.Combine(Store.Root,"settings.before-1.5.json")).SequenceEqual(initial),"immutable backup");
            var again=Store.Load();
            Check(again.ClickStyle==9&&again.Slot(Role.Busy).Period==480&&again.PanMark&&again.HoldInk.Enabled&&again.ShapeCurve,"round-trip");
        }
        static void ThemesAndHistory()
        {
            var o=new Options{Exclusions="never-export",Shape=4,Size=25,ClickStyle=7};o.Normalize();
            var group=new object();var journal=new EditHistory(o);
            for(int i=0;i<8;i++){o.Size=32+i;journal.Record(o,group,75*i);}
            o.Shape=6;journal.Record(o,null,560);
            var a=journal.Step(false);Check(a.Shape==4&&a.Size==39,"discrete undo");
            var b=journal.Step(false);Check(b.Shape==4&&b.Size==25&&!journal.CanUndo,"drag undo");
            Check(journal.Step(true).Size==39&&journal.Step(true).Shape==6,"redo");
            for(int i=0;i<5;i++){
                var look=Themes.Get(i);
                var added=Themes.Apply(o,Themes.Names[i],look);Check(added!=null&&o.Selected==added.Id,"new preset");
                Check(o.Shape==look.Shape&&o.ClickStyle==look.ClickStyle&&o.TrailStyle==look.TrailStyle,"preset look");
                var text=Themes.Text(added.Name,o);
                Check(!text.Contains("never-export")&&!text.Contains("Profiles")&&!text.Contains("Rules")&&!text.Contains("Shortcuts"),"private");
                var file=Path.Combine(Store.Root,"theme.json");File.WriteAllText(file,text);
                Check(Themes.Text(added.Name,Themes.Read(file).Values)==text,"theme JSON");
            }
            Check(o.Switch("home")&&o.Shape==6&&o.Size==39&&o.ClickStyle==7,"preserve source");
            var copy=o.Clone();copy.DoubleInk.Power=9;Check(copy.DoubleInk.Power!=o.DoubleInk.Power,"inks independent");
        }
        static void RolesAndMonitors()
        {
            var o=new Options{Shape=3,Size=32,Mixed=true,Animations=false};o.Normalize();
            for(int k=0;k<17;k++){
                var v=o.Slot((Role)k,true);v.Pixels=k+20;v.Family=k%8;v.Period=800+k*20;v.Motion=2;
            }
            var req=new CursorRequest(o,o.English,1.5f,true);
            var original=o.Clone();o.Slot(Role.Link).Pixels=95;
            var pack=CursorPack.Build(req,()=>false);Check(pack.Items.Count==17,"17 roles");
            foreach(var item in pack.Items){
                int k=(int)item.Role;
                var spec=req.Spec(item.Role);
                Check(spec.Family==k%8&&spec.Size==(int)Math.Round((k+20)*1.5)&&spec.Period==800+k*20,"DPI / animation");
                Check(item.IsAnimated==(Roles.Frames(item.Role,true)>1),"native ANI / CUR");
            }
            Check(req.Key!=new CursorRequest(o,o.English,1.5f,true).Key,"size invalidates pack");
            Check(!new CursorRequest(o,o.English,1.5f,false).Spec(Role.Busy).Animated,"reduced motion precedence");
            string file=Path.Combine(Store.Root,"mixed.zip");CursorExport.Write(original,file);
            using(var zip=ZipFile.OpenRead(file)){
                Check(zip.Entries.Count==51,"export count");
                for(int i=0;i<51;i++){
                    var role=(Role)(i%17);var spec=original.Resolve(role);
                    var wanted=spec.Create(role,original.Accent((Mode)(i/17+1)));
                    using(var ms=new MemoryStream()){
                        using(var f=zip.Entries[i].Open())f.CopyTo(ms);
                        Check(ms.ToArray().SequenceEqual(wanted.Animation??wanted.Still),"exact export "+i);
                    }
                }
            }
            var rule=o.ScreenRule("DISPLAY-A",true);rule.Scale=150;rule.Power=60;rule.Trail=false;
            o.DisplayRules=o.BatterySaver=o.BatteryMotion=true;o.BatteryPower=50;o.BatteryHz=35;
            var v1=o.Adjusted(o,"DISPLAY-A",true);
            Check(v1!=o&&v1.Size==48&&!v1.Trail&&v1.MaxHz==35&&v1.ClickPower==26,"monitor power");
            Check(v1.Slot(Role.Busy).Pixels==35&&!v1.Resolve(Role.Busy).Animated,"monitor/mix independent");
            Check(o.Slot(Role.Busy).Pixels==23&&o.Trail&&o.Size==32&&o.ClickPower==89,"source unmodified");
            Check(o.Adjusted(o,"DISPLAY-B",false)==o,"restore on second monitor");
            o.Mix[0].Enabled=false;Check(o.Resolve(Role.Arrow).Family==3,"disabled slot");
            o.Mixed=false;Check(o.Resolve(Role.Link).Size==32,"disabled master");
            o.SmartInput=true;Check(Activity.Interval(o,30,false)==36&&Activity.Interval(o,1800,false)==125,"burst ends");
            var fade=new TypingFade();o.TypeDim=true;
            Check(!fade.Test(100,1,false,true,o)&&!fade.Test(110,2,false,true,o)&&fade.Test(240,3,false,true,o),"typing fade");
            Check(!fade.Test(300,4,true,true,o)&&!fade.Test(500,6,false,false,o),"motion and control restore");
        }
        static void Gestures()
        {
            var o=new Options{Click=false,Trail=false,Locator=false,HoldMs=350,DragDim=true};
            o.HoldInk.Enabled=o.DoubleInk.Enabled=o.WheelInk.Enabled=true;
            o.Normalize();
            var s=new Scene();var cfg=new FxConfig(o,o.Chinese,1,true);
            s.Move(100,100,0,cfg);s.InputButton(0,true,100,100,20,cfg);s.InputButton(0,false,100,100,85,cfg);
            Check(s.WaveCount==0,"simple click off");
            s.InputButton(0,true,102,100,172,cfg);Check(s.WaveCount==1,"double separate");
            s.InputButton(0,false,102,100,225,cfg);s.Measure(1000,cfg);Check(s.WaveCount==0,"end double");
            s.InputButton(0,true,100,100,1400,cfg);s.Measure(1749,cfg);Check(s.WaveCount==0&&s.Pending(o),"wait for hold");
            s.Measure(1750,cfg);Check(s.WaveCount==1,"hold");
            s.Measure(4200,cfg);Check(s.WaveCount==1,"gravity held");
            s.InputButton(0,false,100,100,4201,cfg);s.Measure(4902,cfg);Check(s.WaveCount==0,"gravity released");
            s.InputButton(0,true,100,100,5000,cfg);s.Move(122,110,5100,cfg);s.Measure(5650,cfg);
            Check(s.WaveCount==0&&s.Dragging,"drag cancels long press");
            s.InputButton(0,false,122,110,5700,cfg);Check(!s.Dragging,"release drag");
            s.Wheel(122,110,6000,120,false,cfg);s.Wheel(122,110,6020,-120,false,cfg);
            Check(s.WaveCount==1,"wheel gate");
            s.Wheel(122,110,6200,120,true,cfg);Check(s.WaveCount==2,"horizontal wheel");
            o.WheelInk.Enabled=false;s.Measure(6230,new FxConfig(o,o.Chinese,1,true));Check(s.WaveCount==0,"independent disable");
            s.Clear();o.WheelGap=400;o.WheelInk.Enabled=true;o.WheelInk.Duration=90;
            cfg=new FxConfig(o,o.Chinese,1,true);s.Wheel(122,110,7000,120,false,cfg);s.Measure(7120,cfg);
            s.Wheel(122,110,7190,120,false,cfg);Check(s.WaveCount==0,"gap survives short wheel effect");
            s.Wheel(122,110,7400,120,false,cfg);Check(s.WaveCount==1,"wheel available after gap");
            s.Clear();o.Present=o.PresentGuide=true;o.PresentSpot=o.Halo=false;
            cfg=new FxConfig(o,o.Chinese,1,true);s.Move(90,90,8000,cfg);
            Check(!s.Measure(8280,cfg).IsEmpty&&s.Steady(8280,cfg),"static guide can sleep");
            s.Clear();s.Release();
        }
        [STAThread]public static int Main(string[] args)
        {
            try{
                Store.Root=Path.GetFullPath("bin/modern-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Store.Root);
                if(args.Length>0)Profile(args[0]);else{
                    var file=Path.Combine(Store.Root,"legacy.json");
                    File.WriteAllText(file,"{\"Shape\":2,\"Size\":47,\"Press\":true,\"ClickStyle\":4,\"TrailMs\":320,\"LeftRings\":4}");
                    Profile(file);
                }
                ThemesAndHistory();RolesAndMonitors();Gestures();
                Console.WriteLine("PASS "+n);return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
