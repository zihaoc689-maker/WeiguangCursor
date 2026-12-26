using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text;

namespace Glow
{
    internal static class BrowserUpgradeTest
    {
        static int checks;
        static readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=2097152};
        static void Verify(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
        static void Independent()
        {
            Store.Root=Path.GetFullPath("bin/upgrade-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.GetDirectoryName(BrowserUpgrade.Preview));
        }
        static string Legacy(Options options)
        {
            Store.Save(options);
            var data=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Store.PathName));
            foreach(string key in new[]{"BrowserPan","PanChrome","PanEdge","PanText"})data.Remove(key);
            string text=json.Serialize(data);
            File.WriteAllText(Store.PathName,text,new UTF8Encoding(false));
            return text;
        }
        static void Synthetic()
        {
            Independent();
            Verify(!BrowserUpgrade.Merge(new Options()),"no migration on an empty machine");
            var s=new Options{Shape=5,Size=51,CloseToTray=false,DeskTheme=2,Chinese="#445566",PanPower=50};
            s.Normalize();s.Snapshot();
            var old=Legacy(s);
            var regular=Store.Load();
            Verify(!regular.BrowserPan&&!BrowserUpgrade.Merge(regular),"normal upgrades remain opt-in");
            var trial=s.Clone();trial.PanPower=94;trial.PanFamily=2;trial.PanSize=63;
            trial.BrowserPan=true;trial.PanChrome=false;trial.PanText=false;trial.PanEdge=true;
            trial.PanMark=true;trial.Size=36;trial.Shape=7;trial.CloseToTray=true;trial.DeskTheme=1;
            trial.FindProfile("game").Values.PanDeadzone=33;trial.English="#FF8822";
            trial.Exclusions="different.exe";trial.Shortcuts=true;
            Store.Save(trial,BrowserUpgrade.Preview);
            var bytes=File.ReadAllBytes(BrowserUpgrade.Preview);
            File.SetLastWriteTimeUtc(BrowserUpgrade.Preview,DateTime.UtcNow.AddDays(-2));
            Verify(!BrowserUpgrade.Merge(regular),"stale preview cannot override current settings");
            File.SetLastWriteTimeUtc(BrowserUpgrade.Preview,DateTime.UtcNow);
            Verify(BrowserUpgrade.Merge(regular),"recognize standalone preview");
            Verify(regular.BrowserPan&&!regular.PanChrome&&!regular.PanText&&regular.PanEdge,"global preferences");
            Verify(regular.PanPower==94&&regular.PanFamily==2&&regular.PanMark&&regular.PanSize==63&&regular.FindProfile("game").Values.PanDeadzone==33,"per scene preferences");
            Verify(regular.Shape==5&&regular.Size==51&&regular.DeskTheme==2&&!regular.CloseToTray&&regular.Exclusions==""&&!regular.Shortcuts&&regular.English==s.English,"official non-pan data wins");
            Verify(File.ReadAllText(Store.PathName)==old,"read-only migration until save");
            Store.Save(regular);Verify(File.ReadAllText(BrowserUpgrade.Backup)==old,"immutable original");
            var again=Store.Load();Verify(again.BrowserPan&&again.PanPower==94&&again.PanMark&&again.PanSize==63,"round trip");
            again.BrowserPan=false;again.PanMark=false;Store.Save(again);
            File.SetLastWriteTimeUtc(BrowserUpgrade.Preview,DateTime.UtcNow);
            Verify(!BrowserUpgrade.Merge(again)&&!again.BrowserPan&&!again.PanMark,"disabled settings aren't re-enabled");
            Verify(File.ReadAllText(BrowserUpgrade.Backup)==old&&File.ReadAllBytes(BrowserUpgrade.Preview).SequenceEqual(bytes),"both old files preserved");
            Independent();Legacy(s);
            foreach(var malformed in new[]{"{","{}","{\"Shape\":3,\"BrowserPan\":true}","{\"Shape\":4,\"PanMark\":false,\"BrowserPan\":\"true\",\"PanChrome\":true,\"PanEdge\":true,\"PanText\":true}"}){
                File.WriteAllText(BrowserUpgrade.Preview,malformed);
                Verify(!BrowserUpgrade.Merge(s)&&!s.BrowserPan,"malformed previews ignored");
            }
            Verify(!Themes.Text("test",trial).Contains("BrowserPan"),"a theme never opts into web processing");
        }
        static void CopyOfProfile(string root)
        {
            Independent();
            var original=Path.Combine(root,"settings.json");
            var preview=Path.Combine(root,"BrowserPreview","settings.json");
            File.Copy(original,Store.PathName);File.Copy(preview,BrowserUpgrade.Preview);
            var data=Store.Load();Verify(BrowserUpgrade.Merge(data),"merge from sample");
            Store.Save(data);Verify(!BrowserUpgrade.Merge(data),"once only");
            Verify(File.ReadAllBytes(BrowserUpgrade.Backup).SequenceEqual(File.ReadAllBytes(original)),"profile backed up");
            Verify(File.ReadAllBytes(BrowserUpgrade.Preview).SequenceEqual(File.ReadAllBytes(preview)),"preview not edited");
            Console.WriteLine("Sample output "+Store.PathName);
        }
        [STAThread] public static int Main(string[] args)
        {
            try{Synthetic();if(args.Length==1)CopyOfProfile(args[0]);Console.WriteLine("PASS "+checks+" migration checks");return 0;}
            catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
