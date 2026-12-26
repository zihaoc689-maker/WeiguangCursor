using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Glow
{
    // This code runs only after a user accepts "重启并更新". It never executes
    // from the download cache, elevates, or accepts a destination on the CLI.
    internal static class UpdateInstaller
    {
        internal const string Switch="--after-update";
        static string Backup(string target,string id){return target+".previous-"+id+".bak";}
        static string Signal(string id){return Names.Id+"Install."+id;}
        internal static void Install(Release release,bool paused)
        {
            if(release==null||release.Version<=Release.Current)throw new InvalidOperationException("需要更高的正式版。");
            var target=Names.Executable;
            if(!String.Equals(Path.GetExtension(target),".exe",StringComparison.OrdinalIgnoreCase)||
                (File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)
                throw new InvalidOperationException("请从原始 EXE 所在目录手动更新。");
            Swap(release,target,id=>Launch(id,paused));
        }

        // No deletion of the original binary. A successful child archives it
        // after the parent shuts down. A failed launch restores it immediately.
        internal static void Swap(Release release,string target,Action<string> launch,string source=null)
        {
            source=source??release.FileName;
            if(!release.Matches(source))throw new InvalidDataException("安装前校验失败，请重新下载。");
            string id=Guid.NewGuid().ToString("N");
            string temp=Path.Combine(Path.GetDirectoryName(target),"wg-"+id+".tmp"),backup=Backup(target,id);
            try{
                File.Copy(source,temp,false);
                if(!release.Matches(temp))throw new InvalidDataException("复制后校验失败，未更改程序。");
                try{
                    File.Replace(temp,target,backup);
                    using(var locked=new FileStream(target,FileMode.Open,FileAccess.Read,FileShare.Read)){
                        if(!release.Matches(target))throw new InvalidDataException("安装文件校验失败。");
                        launch(id);
                    }
                }catch{
                    if(File.Exists(backup)){
                        if(File.Exists(target))File.Replace(backup,target,null);
                        else File.Move(backup,target);
                    }
                    throw;
                }
            }finally{try{if(File.Exists(temp))File.Delete(temp);}catch{}}
        }

        internal static void Launch(string id,bool paused)
        {
            var prefix=Signal(id);
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+".Ready"))
            using(var accept=new EventWaitHandle(false,EventResetMode.ManualReset,prefix+".Accept"))
            using(var self=Process.GetCurrentProcess())
            using(var next=Process.Start(new ProcessStartInfo(Names.Executable,Switch+" "+self.Id+" "+id+(paused?" --paused":"")){
                UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(Names.Executable)
            })){
                if(next==null)throw new IOException("未能启动新版。");
                var clock=Stopwatch.StartNew();
                while(!ready.WaitOne(80)){
                    if(next.HasExited||clock.ElapsedMilliseconds>10000)
                        throw new IOException("新版未能正常启动。");
                }
                if(next.HasExited)throw new IOException("新版已退出。");
                accept.Set();
            }
        }
        internal static bool WaitForPrevious(string[] args)
        {
            int pid;Guid guid;
            if(args.Length<3||args.Length>4||args[0]!=Switch||!int.TryParse(args[1],out pid)||pid<=0||
               !Guid.TryParseExact(args[2],"N",out guid)||args.Length==4&&args[3]!="--paused")return false;
            string id=guid.ToString("N"),prefix=Signal(id),backup=Backup(Names.Executable,id);
            try{
                using(var ready=EventWaitHandle.OpenExisting(prefix+".Ready"))
                using(var accept=EventWaitHandle.OpenExisting(prefix+".Accept"))
                using(var self=Process.GetCurrentProcess())
                using(var previous=Process.GetProcessById(pid)){
                    if(self.SessionId!=previous.SessionId||pid==self.Id||!File.Exists(backup))return false;
                    string path=previous.MainModule.FileName;
                    if(!String.Equals(path,Names.Executable,StringComparison.OrdinalIgnoreCase)&&
                       !String.Equals(path,backup,StringComparison.OrdinalIgnoreCase))return false;
                    ready.Set();
                    if(!accept.WaitOne(13000)||!previous.WaitForExit(30000))return false;
                }
            }catch{return false;}
            try{
                var dest=Path.Combine(Store.Root,"Updates","Previous");
                Directory.CreateDirectory(dest);
                string saved=Path.Combine(dest,"WeiguangCursor-"+id+".bak");
                File.Move(backup,saved);
            }catch{} // A read-only or cross-volume archive leaves the sibling backup intact.
            return true;
        }
    }
}
