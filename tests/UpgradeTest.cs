using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Glow
{
    internal static class UpgradeTest
    {
        static int checks;
        internal static void Check(bool condition,string why){
            if(!condition)throw new Exception("FAILED "+why);checks++;
        }
        static void Migration(string input)
        {
            if(String.IsNullOrWhiteSpace(input)){
                input=Path.Combine(Store.Root,"v12.json");
                File.WriteAllText(input,"{\"Shape\":0,\"Size\":25,\"ClickRadius\":30,\"TrailPower\":76,\"TrailLength\":984,\"TrailWidth\":51,\"TrailSmooth\":48,\"TrailMs\":415,\"Exclusions\":\"Notepad.exe\"}");
            }
            File.Copy(input,Store.PathName);
            var current=Store.Load();
            Check(!File.Exists(Store.BeforeUpgrade),"Read never writes legacy settings");
            Store.Save(current);
            Check(File.ReadAllBytes(Store.BeforeUpgrade).SequenceEqual(File.ReadAllBytes(input)),"Exact pre-upgrade copy");
            Store.Save(current);
            Check(File.ReadAllBytes(Store.BeforeUpgrade).SequenceEqual(File.ReadAllBytes(input)),"Legacy copy survives rotation");
            var s=Store.Load();
            var old=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(input));
            int n=0;
            foreach(var entry in old){
                var f=typeof(Options).GetField(entry.Key);
                if(f==null)throw new Exception("Lost legacy property "+entry.Key);
                Check(Object.Equals(entry.Value,f.GetValue(s)),"Preserve setting "+entry.Key);n++;
            }
            Check(!s.Gradient&&!s.Adaptive&&!s.Flow&&!s.Press&&!s.AutoRules&&!s.Shortcuts&&!s.HideResting,"Opt-in default");
            Check(s.Selected=="home"&&s.SceneName()=="日常"&&s.Profiles.Count==6,"Built-in profiles");
            Console.WriteLine("Verified "+n+" existing preferences unchanged through load, migration, save and reload");
        }
        static void Profiles()
        {
            var s=Store.Load();int size=s.Size;
            Check(s.Switch("show")&&s.Size>=48&&s.Halo&&!s.FullScreen,"Presentation preset");
            s.Ink(0).Own=true;s.Ink(0).Style=3;s.Adaptive=true;s.Size=78;
            Check(s.Switch("game")&&s.SystemScheme&&!s.Click,"Game preset");
            Check(s.Switch("read")&&s.HideResting,"Reading preset");
            Check(s.Switch("home")&&s.Size==size&&!s.HasInk(0)&&!s.SystemScheme,"Home restored");
            var original=s.SnapshotLook();var demo=s.CreateDemo();
            Check(demo!=null&&s.Adaptive&&s.Flow&&s.Gradient&&s.Triple&&s.Press&&s.Spring&&s.HasInk(0)&&s.HasInk(2)&&s.HasInk(1),"demo scene opt in");
            s.Size=83;s.Switch("home");
            Check(s.Size==original.Size&&!s.Flow&&!s.Spring&&s.Chinese==original.Chinese,"demo leaves daily intact");
            s.CreateDemo();Check(s.Size==83,"example is not overwritten");
            s.Remove(demo.Id);Check(s.Selected=="home"&&s.FindProfile(demo.Id)==null,"delete optional preset");
            var custom=s.SaveAs("我的场景");
            Check(custom!=null&&s.SaveAs("我的场景")==null&&s.Selected==custom.Id,"Save as new");
            s.Ink(0).Own=true;s.Ink(0).Style=5;s.TrailLength=874;s.TrailSmooth=96;s.Press=true;
            s.Rules.Add(new AppRule{App=@"C:\Apps\Text.EDITOR.exe",Target="show"});
            s.Rules.Add(new AppRule{App="text.editor",Target="home"});
            s.Rules.Add(new AppRule{App="sandbox.exe",Target=custom.Id});
            s.Rules.Add(new AppRule{App="bogus.exe",Target="missing"});
            s.Normalize();Check(s.Rules.Count==2,"Deduplicate and drop orphan rules");
            Check(s.Match("Text.Editor")==custom.Id,"Auto rules off");
            s.AutoRules=true;Store.Save(s);s=Store.Load();
            var matched=s.Runtime(s.Match("TEXT.editor"));
            Check(matched.Selected=="show"&&matched.Size==78&&matched.Ink(0).Style==3&&matched.Adaptive,"Application rule matches");
            matched.Ink(0).Style=1;
            Check(s.Ink(0).Style==5&&s.Press&&s.TrailSmooth==96&&s.FindProfile("show").Values.Ink(0).Style==3,"Manual and application profiles independent");
            s.Rules[0].Enabled=false;Check(s.Match("text.editor")==custom.Id,"Disable individual rule");
            var c=s.Clone();c.Rules.Clear();c.Keys[0].Enabled=true;c.Inks[0].Style=0;c.FindProfile("show").Values.Size=21;
            Check(s.Rules.Count==2&&!s.Keys[0].Enabled&&s.Ink(0).Style==5&&s.FindProfile("show").Values.Size==78,"Deep clone");
            Check(s.Remove(custom.Id)&&s.Selected=="home"&&s.Rules.Count==1&&s.Size==size,"Delete custom and restore daily");
            Check(!s.Remove("home"),"Protect presets");
            Console.WriteLine("Saved scenes, separate per-app look, exact process matching and fallback OK");
        }
        static void Buttons()
        {
            var o=new Options{ClickPower=0};
            var right=o.Ink(1);right.Own=true;right.Color="#22DD55";right.Follow=false;right.Style=4;right.Power=91;right.Duration=860;
            var mid=o.Ink(2);mid.Own=true;mid.Color="#6644FF";mid.Follow=false;mid.Style=2;mid.Power=79;mid.Duration=190;
            o.Normalize();
            var cfg=new FxConfig(o,o.Chinese,1,true);
            Check(!o.CanClick(0)&&o.CanClick(1)&&o.CanClick(2)&&o.AnyClick(),"Individual power");
            Check(cfg.ForButton(1).Click.G==221&&cfg.ForButton(2).Click.B==255,"Independent colour");
            Check(cfg.ForButton(1).O.ClickStyle==4&&cfg.ForButton(2).O.ClickStyle==2,"Individual style");
            var scene=new Scene();scene.Click(30,30,0,0,cfg);Check(scene.Measure(1,cfg).IsEmpty,"Shared key remains off");
            scene.Click(160,85,0,1,cfg);scene.Click(270,85,0,2,cfg);
            var box=scene.Measure(200,cfg);
            Check(box.Contains(160,85)&&!box.Contains(270,85),"Independent lifetimes");
            using(var b=new Bitmap(330,170,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(b)){
                scene.Draw(g,200,cfg);int green=0;
                for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){
                    var p=b.GetPixel(x,y);if(p.A>95&&p.G>p.B&&p.G>p.R)green++;
                }
                Check(green>5,"Per button pixels");
            }
            right.Own=false;o.ClickPower=76;
            Check(o.ForButton(1).ClickStyle==0&&o.ForButton(1).ClickPower==76,"Disable returns to common");
            right.Own=true;Store.Save(o);o=Store.Load();
            Check(o.HasInk(1)&&o.ForButton(1).ClickMs==860&&o.ForButton(1).ClickColor=="#22DD55","Restore saved override");
            Console.WriteLine("Independent click override toggles, timing and rendered colours OK");
        }
        [STAThread] public static int Main(string[] args)
        {
            try{
                Store.Root=Path.Combine(Environment.CurrentDirectory,"bin","upgrade-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Store.Root);
                Migration(args.FirstOrDefault());Profiles();Buttons();
                Console.WriteLine("PASS "+checks);return 0;
            }catch(Exception e){Console.WriteLine(e);return 1;}
        }
    }
}
