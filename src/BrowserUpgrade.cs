using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Web.Script.Serialization;
using System.Collections.Generic;

namespace Glow
{
    // Only the standalone browser preview stored settings in this sibling
    // directory. Never look for a preview next to an imported theme/config.
    internal static class BrowserUpgrade
    {
        internal static string Backup {get{return Path.Combine(Store.Root,"settings.before-1.6.json");}}
        internal static string Preview {get{return Path.Combine(Store.Root,"BrowserPreview","settings.json");}}

        internal static bool FinishPreview()
        {
            EventWaitHandle marker,quit;
            if(!EventWaitHandle.TryOpenExisting(Names.Id+"WebScrollPreview",out marker))return true;
            marker.Dispose();
            if(!EventWaitHandle.TryOpenExisting(Names.Id+"Quit",out quit))return true;
            using(quit){
                if(MessageBox.Show("微光 1.6 已内置免扩展滚动。要正常退出中键体验版，打开正式版吗？\n\n两份配置会分别保留。首次升级时会沿用较新的中键设置。",
                    "切换到微光 1.6",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return false;
                // Confirm the same edition still owns the instance at the time
                // of the click; the user may already have closed the preview.
                if(EventWaitHandle.TryOpenExisting(Names.Id+"WebScrollPreview",out marker)){
                    marker.Dispose();quit.Set();
                }
            }
            for(int i=0;i<120;i++){
                Mutex current;
                if(!Mutex.TryOpenExisting(Names.Id+"Instance",out current))return true;
                current.Dispose();Thread.Sleep(50);
            }
            return false;
        }
        static void CopyPan(Look from,Look to)
        {
            to.PanMark=from.PanMark;to.PanAnimated=from.PanAnimated;to.PanFollow=from.PanFollow;
            to.PanHorizontal=from.PanHorizontal;to.PanFamily=from.PanFamily;to.PanSize=from.PanSize;
            to.PanPower=from.PanPower;to.PanPeriod=from.PanPeriod;to.PanDeadzone=from.PanDeadzone;
            to.PanSpeed=from.PanSpeed;to.PanMode=from.PanMode;to.PanColor=from.PanColor;
        }
        internal static bool Merge(Options target)
        {
            try{
                var current=new FileInfo(Store.PathName);
                var trial=new FileInfo(Preview);
                if(File.Exists(Backup)||!current.Exists||!trial.Exists||current.Length>2097152||trial.Length>2097152||
                    trial.LastWriteTimeUtc<current.LastWriteTimeUtc||!Maintenance.Regular(trial.DirectoryName)||!Maintenance.Regular(Preview))return false;
                string json=File.ReadAllText(Store.PathName);
                if(json.Contains("\"BrowserPan\"")||!json.Contains("\"PanMark\""))return false;
                Store.Read(Store.PathName); // Do not mix a recovered .bak with an unrelated preview.
                var data=new JavaScriptSerializer{MaxJsonLength=2097152,RecursionLimit=16}.DeserializeObject(File.ReadAllText(Preview)) as Dictionary<string,object>;
                if(data==null||!(data.ContainsKey("Profiles")&&data["Profiles"] is object[] profiles&&profiles.Length>0)||
                    !data.ContainsKey("Selected")||!(data["Selected"] is string))return false;
                foreach(string key in new[]{"BrowserPan","PanChrome","PanEdge","PanText","PanMark"})
                    if(!data.ContainsKey(key)||!(data[key] is bool))return false;
                var src=Store.Read(Preview);
                if(src.FindProfile(target.Selected)==null)return false;
                target.BrowserPan=src.BrowserPan;target.PanChrome=src.PanChrome;
                target.PanEdge=src.PanEdge;target.PanText=src.PanText;
                src.Snapshot();
                foreach(var p in target.Profiles){
                    var peer=src.FindProfile(p.Id);
                    if(peer==null)continue;
                    CopyPan(peer.Values,p.Values);
                    if(p.Id==target.Selected)CopyPan(p.Values,target);
                }
                return true;
            }catch(Exception){return false;} // Missing/corrupt previews must never block normal startup.
        }
    }
}
