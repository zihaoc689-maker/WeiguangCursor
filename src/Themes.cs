using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace Glow
{
    internal sealed class ThemeData
    {
        public string Format="Weiguang.Look.1";
        public string Name="";
        public Look Values;
    }

    internal static class Themes
    {
        internal static readonly string[] Names={"极简素白","深海蓝","薄荷绿","暮色紫","极光渐变"};
        internal static readonly string[] Notes={"轻量短尾，单圈涟漪","夜翼搭配水镜","新芽与微光萤火","星环搭配柔和双线","三色流动和彗星光点"};
        internal static Look Get(int id)
        {
            var o=new Look{Adaptive=true,SoftStop=true,SoftenTurn=true,ColorBlend=true};
            switch(id){
                case 0:
                    o.Shape=0;o.TrailPower=35;o.TrailLength=90;o.TrailMs=98;o.TrailWidth=18;
                    o.ClickPower=63;o.ClickWidth=16;o.ClickRadius=25;o.RightRings=1;o.Precise=true;break;
                case 1:
                    o.Shape=1;o.Chinese="#FF6578";o.English="#3F98FF";o.Caps="#28DFBC";
                    o.TrailStyle=4;o.TrailLength=245;o.TrailMs=252;o.TrailFollow=false;o.TrailColor="#4EADFF";
                    o.Gradient=true;o.GradientEnd="#5967EA";o.ClickStyle=6;o.ClickMs=553;o.ClickRadius=46;
                    o.ClickColor="#5FC9FF";o.ClickFollow=false;o.StarCount=8;break;
                case 2:
                    o.Shape=7;o.Chinese="#FF6864";o.English="#318EF3";o.Caps="#0DCC86";
                    o.TrailStyle=6;o.TrailWidth=44;o.TrailMs=336;o.TrailLength=268;o.TrailPower=72;
                    o.TrailFollow=false;o.TrailColor="#27DEAD";o.Gradient=true;o.GradientEnd="#B2F86C";
                    o.ClickStyle=4;o.ClickFollow=false;o.ClickColor="#39D89F";o.ClickMs=495;break;
                case 3:
                    o.Shape=3;o.Chinese="#FF547B";o.English="#8673FF";o.Caps="#54E5A9";
                    o.TrailStyle=2;o.TrailLength=280;o.TrailMs=250;o.TrailWidth=44;o.Gradient=true;
                    o.GradientEnd="#A574FF";o.Flow=true;o.ClickStyle=7;o.ClickColor="#BA91FF";
                    o.ClickFollow=false;o.ClickMs=612;o.ClickRadius=54;o.StarCount=11;break;
                case 4:
                    o.Shape=4;o.TrailStyle=3;o.TrailMs=360;o.TrailWidth=66;o.TrailLength=370;o.TrailPower=87;
                    o.AuroraSpan=52;o.Gradient=o.Triple=o.Flow=true;o.GradientMiddle="#8259FF";o.GradientEnd="#32E9C2";
                    o.ClickStyle=9;o.ClickWidth=30;o.ClickRadius=49;o.ClickMs=580;o.Spring=true;o.Press=true;break;
                default:throw new ArgumentOutOfRangeException("id");
            }
            o.NormalizeLook();return o;
        }
        internal static Profile Apply(Options options,string name,Look values)
        {
            if(options.Profiles.Count>=Options.MaxProfiles)return null;
            name=Clean(name);
            string use=name;
            for(int i=2;options.Profiles.Exists(p=>String.Equals(p.Name,use,StringComparison.OrdinalIgnoreCase));i++)
                use=name.Substring(0,Math.Min(name.Length,16))+" "+i;
            var copy=values.SnapshotLook();copy.NormalizeLook();
            var created=new Profile{Id=Guid.NewGuid().ToString("N"),Name=use,Values=copy};
            options.Profiles.Add(created);options.Switch(created.Id);
            return created;
        }
        static string Clean(string name)
        {
            var s=new StringBuilder();
            foreach(char c in (name??"").Trim())if(!Char.IsControl(c)&&s.Length<20)s.Append(c);
            return s.Length>0?s.ToString():"我的主题";
        }
        static JavaScriptSerializer Serializer(){return new JavaScriptSerializer{MaxJsonLength=131072,RecursionLimit=12};}
        internal static string Text(string name,Look o)
        {
            return Serializer().Serialize(new ThemeData{Name=Clean(name),Values=o.SnapshotLook()});
        }
        internal static ThemeData Read(string path)
        {
            var f=new FileInfo(path);
            if(!f.Exists||f.Length>131072)throw new InvalidDataException("主题文件不能超过 128 KB。");
            var json=File.ReadAllText(path,Encoding.UTF8);
            var item=Serializer().Deserialize<ThemeData>(json);
            if(item?.Values==null||item.Format!="Weiguang.Look.1"||!json.Contains("\"Format\""))
                throw new InvalidDataException("请使用「导出主题」生成的 JSON 文件。");
            item.Name=Clean(item.Name);item.Values.NormalizeLook();
            return item;
        }
    }
}
