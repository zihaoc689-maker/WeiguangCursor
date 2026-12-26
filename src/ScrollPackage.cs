using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Media.Imaging;

namespace Glow
{
    internal static class ScrollPackage
    {
        internal static readonly string[] Files={"manifest.json","scroll.js","popup.js","popup.html","使用说明.txt"};
        internal static string MarkData(Look o,Mode mode)
        {
            // Deliberate whitelist. No scene names, local paths, app rules or key bindings.
            var data=new {names=Names.Shape,paths=PanArt.All,defaults=new{
                enabled=true,family=o.PanFamily<0?o.Shape:o.PanFamily,color=o.PanFollow?o.Accent(mode):o.PanColor,
                size=o.PanSize,power=o.PanPower,period=o.PanPeriod,dead=o.PanDeadzone,speed=o.PanSpeed,
                motion=o.PanAnimated,horizontal=o.PanHorizontal,hold=o.PanMode==1
            }};
            return "const WG = "+new JavaScriptSerializer().Serialize(data)+";\n";
        }
        internal static void Export(string dest,Look o,Mode mode)
        {
            dest=Path.GetFullPath(dest);
            string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))
                using(var zip=new ZipArchive(file,ZipArchiveMode.Create)){
                    foreach(string name in Files){
                        using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Scroll."+name))
                        using(var output=Open(zip,name)){
                            if(input==null)throw new IOException("未找到中键滚动资源。");
                            input.CopyTo(output);
                        }
                    }
                    using(var sw=new StreamWriter(Open(zip,"marks.js"),new UTF8Encoding(false)))
                        sw.Write(MarkData(o,mode));
                    var icon=new PngBitmapEncoder();
                    icon.Frames.Add(BitmapFrame.Create(PanArt.Raster(o.PanFamily<0?o.Shape:o.PanFamily,
                        o.PanFollow?o.Accent(mode):o.PanColor,128)));
                    using(var temp=new MemoryStream()){
                        icon.Save(temp);temp.Position=0;
                        using(var output=Open(zip,"mark.png"))temp.CopyTo(output);
                    }
                }
                if(File.Exists(dest))File.Replace(tmp,dest,null,true);
                else File.Move(tmp,dest);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        static Stream Open(ZipArchive archive,string name)
        {
            var item=archive.CreateEntry(name,CompressionLevel.Optimal);
            item.LastWriteTime=new DateTimeOffset(2026,12,26,0,0,0,TimeSpan.Zero);return item.Open();
        }
    }
}
