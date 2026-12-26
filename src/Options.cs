using System;
using System.IO;
using System.Text;
using Microsoft.Win32;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Diagnostics;

namespace Glow
{
    internal enum Mode { Auto=0, Chinese=1, English=2, Caps=3, Unknown=4 }

    internal static class Names
    {
        public static readonly string[] Shape = { "素白", "夜翼", "露珠", "弧光", "纸鸢", "墨锋", "像素", "新芽" };
        public static readonly string[] Subtitle = { "经典斜尾", "深色双翼", "柔和圆角", "镂空线条", "折纸飞翼", "钢笔尖与墨线", "复古阶梯", "双色叶片" };
        public static readonly string[] Input = { "自动", "中文", "英文", "大写锁定", "未识别" };
        public static readonly string[] Letter = { "A", "B", "C", "D", "E", "F", "G", "H" };
        public static readonly string[] FxStyles = { "光带", "星点", "双线", "极光", "彗星", "水墨", "萤火" };
        public static readonly string[] ClickStyles = { "涟漪", "柔光", "流弧", "星芒", "花绽", "气泡", "水镜", "星环", "引力", "脉冲" };
        public static readonly string[] ClickPaces = { "自然", "舒缓", "轻快" };
        public const string App = "微光";
#if UI_TEST
        public const string Id = @"Local\GlowCursor.Windows.Test.";
#else
        public const string Id = @"Local\GlowCursor.Windows.v1.";
#endif
        public static string Executable { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }
    }

    // All persisted properties have explicit defaults and bounds. This is also the
    // immutable-by-convention snapshot delivered to the rendering thread.
    internal partial class Look
    {
        public int Shape=0, Size=32, FixedMode=0, Cycle=900;
        public string Chinese="#FF4050", English="#3385FF", Caps="#20CE74", Unknown="#95A4B7";
        public bool Animations=true, DpiScale=true;
        public bool Trail=true, TrailFollow=true;
        public int TrailStyle=0, TrailPower=76, TrailMs=125, TrailWidth=30, TrailLength=156, TrailGlow=8, TrailSmooth=80;
        public string TrailColor="#51C8FF";
        public bool Click=true, ClickFollow=true;
        public int ClickStyle=0, ClickPace=0, ClickFade=85;
        public int ClickPower=89, ClickMs=330, ClickWidth=24, ClickRadius=36, ClickGlow=8;
        public int LeftRings=1, RightRings=2, MiddleRings=1;
        public string ClickColor="#7B88FF";
        public bool Halo=false, HaloFollow=true, HaloAlways=false;
        public int HaloPower=26, HaloRadius=32, HaloMs=340, HaloWidth=12, HaloGlow=15;
        public string HaloColor="#39CEEA";
        public bool Locator=true;
        public int LocateRadius=112, LocateMs=600;
        public bool FullScreen=true, Precise=false, Reduce=true, Economy=false;

        public string Accent(Mode mode)
        {
            switch(mode) {
                case Mode.Chinese: return Chinese;
                case Mode.English: return English;
                case Mode.Caps: return Caps;
                default: return Unknown;
            }
        }

        public void NormalizeLook()
        {
            Shape=Bound(Shape,0,Names.Shape.Length-1); Size=Bound(Size,16,96); FixedMode=Bound(FixedMode,0,3);
            Cycle=Bound(Cycle,400,2400);
            Chinese=Hex(Chinese,"#FF4050"); English=Hex(English,"#3385FF");
            Caps=Hex(Caps,"#20CE74"); Unknown=Hex(Unknown,"#95A4B7");
            TrailColor=Hex(TrailColor,"#51C8FF"); ClickColor=Hex(ClickColor,"#7B88FF"); HaloColor=Hex(HaloColor,"#39CEEA");
            TrailStyle=Bound(TrailStyle,0,Names.FxStyles.Length-1); TrailPower=Bound(TrailPower,0,100);
            TrailMs=Bound(TrailMs,40,1200); TrailWidth=Bound(TrailWidth,5,200);
            TrailLength=Bound(TrailLength,24,1000); TrailGlow=Bound(TrailGlow,0,32); TrailSmooth=Bound(TrailSmooth,0,100);
            ClickStyle=Bound(ClickStyle,0,Names.ClickStyles.Length-1);
            ClickPace=Bound(ClickPace,0,Names.ClickPaces.Length-1); ClickFade=Bound(ClickFade,25,95);
            ClickPower=Bound(ClickPower,0,100); ClickMs=Bound(ClickMs,80,2000);
            ClickWidth=Bound(ClickWidth,5,160); ClickRadius=Bound(ClickRadius,8,160); ClickGlow=Bound(ClickGlow,0,32);
            LeftRings=Bound(LeftRings,0,4); RightRings=Bound(RightRings,0,4); MiddleRings=Bound(MiddleRings,0,4);
            HaloPower=Bound(HaloPower,0,100); HaloRadius=Bound(HaloRadius,6,130);
            HaloMs=Bound(HaloMs,60,2400); HaloWidth=Bound(HaloWidth,0,120); HaloGlow=Bound(HaloGlow,0,48);
            LocateRadius=Bound(LocateRadius,32,240); LocateMs=Bound(LocateMs,200,1500);
            NormalizeExtras();
        }

        public static int Bound(int n, int a, int b) { return Math.Max(a,Math.Min(n,b)); }
        public static string Hex(string s,string fallback)
        {
            s=(s??"").Trim().TrimStart('#');
            uint rgb;
            return s.Length==6 && UInt32.TryParse(s,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out rgb)
                ? "#"+rgb.ToString("X6") : fallback;
        }
        public int Rings(int button) { return button==0?LeftRings:button==1?RightRings:MiddleRings; }
        public int PixelSize(float scale) { return Bound((int)Math.Round(Size*(DpiScale?scale:1)),16,224); }

    }

    internal sealed partial class Options : Look
    {
        public bool CloseToTray=true;
        // Application-level opt-in. Themes cannot enable input handling.
        public bool BrowserPan=false,PanChrome=true,PanEdge=true,PanText=true;
        public string Exclusions="";
        public bool Excluded(string exe)
        {
            if(String.IsNullOrWhiteSpace(Exclusions)||String.IsNullOrEmpty(exe)) return false;
            foreach(var part in Exclusions.Split(new[]{',',';','，','；','\r','\n','、'},StringSplitOptions.RemoveEmptyEntries))
            {
                string name=part.Trim().Trim('"');
                int slash=Math.Max(name.LastIndexOf('/'),name.LastIndexOf('\\'));
                if(slash>=0) name=name.Substring(slash+1);
                if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) name=name.Substring(0,name.Length-4);
                if(name.Equals(exe,StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }

    internal static class Store
    {
        internal static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WeiguangCursor");
        internal static string PathName { get { return Path.Combine(Root,"settings.json"); } }
        static JavaScriptSerializer Serializer() {return new JavaScriptSerializer {MaxJsonLength=2097152,RecursionLimit=16};}
        public static Options Read(string path)
        {
            var fi=new FileInfo(path);
            if(!fi.Exists || fi.Length>2097152) throw new IOException("设置文件无效或超过 2 MB。");
            string json=File.ReadAllText(path,Encoding.UTF8).Trim();
            if(!json.StartsWith("{")||json.IndexOf("\"Shape\"",StringComparison.Ordinal)<0)
                throw new InvalidDataException("请选择微光导出的 JSON 配置。");
            var s=Serializer().Deserialize<Options>(json);
            if(s==null) throw new InvalidDataException("配置为空。");
            s.Normalize();
            return s;
        }
        public static Options Load()
        {
            if(!File.Exists(PathName)) return new Options();
            try {return Read(PathName);} catch {try { return Read(PathName+".bak"); } catch {return new Options();}}
        }
        internal static string BeforeUpgrade {get{return Path.Combine(Root,"settings.before-1.3.json");}}
        // Preserve the last legacy file on first real save. This copy is
        // independent of the regular .bak file and is never auto-overwritten.
        static void KeepLegacy(string dest)
        {
            if(File.Exists(BeforeUpgrade)||!File.Exists(dest)||new FileInfo(dest).Length>2097152)return;
            string old=File.ReadAllText(dest,Encoding.UTF8);
            if(old.IndexOf("\"Shape\"",StringComparison.Ordinal)>=0&&old.IndexOf("\"Profiles\"",StringComparison.Ordinal)<0)
                File.Copy(dest,BeforeUpgrade,false);
        }
        public static void Save(Options s, string path=null)
        {
            s=s.Clone();s.Normalize();s.Snapshot();
            string dest=path??PathName;
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(tmp,Serializer().Serialize(s),new UTF8Encoding(false));
                if(path==null){
                    KeepLegacy(dest);
                    string before=Path.Combine(Root,"settings.before-1.5.json");
                    if(File.Exists(dest)&&!File.Exists(before)&&new FileInfo(dest).Length<=2097152){
                        var old=File.ReadAllText(dest,Encoding.UTF8);
                        if(old.Contains("\"Shape\"")&&!old.Contains("\"PanMark\""))File.Copy(dest,before,false);
                    }
                    if(File.Exists(dest)&&!File.Exists(BrowserUpgrade.Backup)&&new FileInfo(dest).Length<=2097152){
                        var old=File.ReadAllText(dest,Encoding.UTF8);
                        if(old.Contains("\"Shape\"")&&!old.Contains("\"BrowserPan\""))File.Copy(dest,BrowserUpgrade.Backup,false);
                    }
                }
                if(File.Exists(dest)) File.Replace(tmp,dest,path==null?dest+".bak":null,true);
                else File.Move(tmp,dest);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }

        internal const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal const string RunValue="WeiguangCursor";
        internal static string StartupCommand { get { return "\""+Names.Executable+"\" --tray"; } }
        public static bool AutoStart
        {
            get {
                try { using(var k=Registry.CurrentUser.OpenSubKey(RunKey))
                        return String.Equals(k?.GetValue(RunValue) as string,StartupCommand,StringComparison.OrdinalIgnoreCase); }
                catch { return false; }
            }
            set {
                using(var k=Registry.CurrentUser.CreateSubKey(RunKey)) {
                    if(value) {
                        if(StartupCommand.Length>260) throw new InvalidOperationException("开机自启动路径过长。请将微光移到较短的路径后重新开启。");
                        k.SetValue(RunValue,StartupCommand,RegistryValueKind.String);
                    }
                    else k.DeleteValue(RunValue,false);
                }
            }
        }
    }
}
