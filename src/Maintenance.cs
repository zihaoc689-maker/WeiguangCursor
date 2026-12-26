using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Glow
{
    internal static class Maintenance
    {
        // v1.5.0 is the last released EXE with the same hand-off protocol.
        // No unsigned arbitrary sibling backup can be chosen for execution.
        internal static readonly Release Prior=new Release(new Version(1,5,0),726016,
            "c5eb2f2b0af7d75dfcdf79396d827dd6dcd99734923c56f6aac4b2942af72783");
        internal static string Cache {get{return Path.Combine(Store.Root,"Updates");}}
        internal static string Archive {get{return Path.Combine(Cache,"Previous");}}
        internal static bool Regular(string path)
        {
            try{return (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;}
            catch{return false;}
        }
        internal static string Previous()
        {
            if(!Directory.Exists(Cache)||!Regular(Cache))return null;
            try{
                if(Directory.Exists(Archive)&&Regular(Archive)){
                    foreach(var f in Directory.EnumerateFiles(Archive,"WeiguangCursor-*.bak"))
                        if(Regular(f)&&Prior.Matches(f))return f;
                }
                if(Regular(Prior.DirectoryName)&&Regular(Prior.FileName)&&Prior.Matches(Prior.FileName))
                    return Prior.FileName;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return null;
        }
        internal static List<string> Removable(string keep)
        {
            var files=new List<string>();
            if(!Directory.Exists(Cache)||!Regular(Cache))return files;
            foreach(var dir in Directory.EnumerateDirectories(Cache,"v*")){
                if(!Regex.IsMatch(Path.GetFileName(dir),@"^v[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}$")||!Regular(dir))continue;
                foreach(var f in Directory.EnumerateFiles(dir)){
                    var name=Path.GetFileName(f);
                    if(!Regular(f)||String.Equals(f,Names.Executable,StringComparison.OrdinalIgnoreCase)||
                        String.Equals(f,keep,StringComparison.OrdinalIgnoreCase))continue;
                    if(Regex.IsMatch(name,@"^download-[0-9a-f]{32}\.partial$")&&File.GetLastWriteTimeUtc(f)<DateTime.UtcNow.AddHours(-2)){
                        files.Add(f);continue;
                    }
                    if(!name.Equals(Release.Asset,StringComparison.OrdinalIgnoreCase)||Prior.Matches(f))continue;
                    var data=FileVersionInfo.GetVersionInfo(f);
                    if(data.ProductName=="微光 · Windows 鼠标指针"&&data.FileDescription=="微光")files.Add(f);
                }
            }
            return files;
        }
        internal static long Bytes(IEnumerable<string> paths)
        {
            long n=0;foreach(string f in paths)n+=new FileInfo(f).Length;return n;
        }
        internal static int Clean(string keep)
        {
            int n=0;
            foreach(var f in Removable(keep)){
                var parent=Path.GetDirectoryName(f);
                if(!Regular(Cache)||!Regular(parent)||!Regular(f))continue;
                File.Delete(f);n++;
            }
            return n;
        }
        internal static void KeepCurrent()
        {
            if(!File.Exists(Store.PathName))return;
            string dir=Path.Combine(Store.Root,"Backups");Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,"settings-"+Release.Current+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");
            File.Copy(Store.PathName,path,false);
        }
    }
    internal sealed partial class Session
    {
        internal void Revert(string path)
        {
            if(PreviewOnly||Closing||Updates.Busy)return;
            Save();if(dirty)throw new IOException("设置尚未保存，请检查目录写入权限。");
            if(!Maintenance.Prior.Matches(path)||!Maintenance.Regular(path)||!Maintenance.Regular(Names.Executable))
                throw new InvalidDataException("无法确认 1.5.0 程序，请重新校验。");
            Maintenance.KeepCurrent();
            UpdateInstaller.Swap(Maintenance.Prior,Names.Executable,id=>UpdateInstaller.Launch(id,!Enabled),path);
            Shutdown();
        }
    }

    internal sealed partial class WindowDesk
    {
        Button rollback,clean;
        TextBlock versionNotes;
        CancellationTokenSource rollbackFetch;
        const string IncludedChanges="• 设置改为侧栏导航，支持放大预览与分组查找。\n• Chrome 和 Edge 可直接使用微光中键滚动，无需安装扩展。\n• 保留场景、配色和快捷键，支持从体验版迁移中键设置。";
        void UpdateTools()
        {
            Section("更新内容");
            versionNotes=Ui.Text("",13,"#DDE6F2",false,true);versionNotes.LineHeight=25;
            Add(versionNotes.Gap(0,0,0,6));
            Divider();
            rollback=Ui.Button("回退到 1.5.0",Rollback);rollback.MinWidth=122;rollback.Height=35;
            clean=Ui.Button("清理更新缓存",CleanCache);clean.MinWidth=122;clean.Height=35;
            void ActionRow(string title,string help,Button button){
                var text=Ui.Col(Ui.Text(title,14,Ui.Fg,true),Ui.Text(help,12.5,Ui.Dim,false,true).Gap(0,5));
                Add(Ui.Pair(text.Gap(0,0,18),button).Gap(0,10,0,10));
            }
            ActionRow("版本回退","回退前会备份现有配置并校验上一版程序。",rollback);
            Add(Ui.Line().Gap(0,8,0,8));
            ActionRow("下载缓存","保留回退程序、已就绪的更新和所有设置。",clean);
        }
        void RefreshTools()
        {
            if(rollback==null)return;
            var u=session.Updates;bool ok=!session.PreviewOnly&&!u.Busy;
            rollback.IsEnabled=ok||rollbackFetch!=null;
            rollback.Content=rollbackFetch!=null?"取消下载":"回退到 1.5.0";
            clean.IsEnabled=ok&&rollbackFetch==null;
            versionNotes.Text=string.IsNullOrWhiteSpace(u.Candidate?.Notes)?"本版更新  ·  "+Release.Current+"\n"+IncludedChanges:
                "新版说明  ·  "+u.NewVersion+"\n"+u.Candidate.Notes;
        }
        async void Rollback()
        {
            if(rollbackFetch!=null){rollbackFetch.Cancel();return;}
            if(session.PreviewOnly||session.Closing||session.Updates.Busy)return;
            var old=Maintenance.Prior;
            try{
                var path=Maintenance.Previous();
                string verb=path==null?"从官方 GitHub 下载并校验 1.5.0，随后":"使用已校验的本地备份，";
                if(MessageBox.Show(this,"将"+verb+"替换当前程序并重启。\n\n当前设置会另存到本机 Backups 文件夹。1.5.0 无法识别新增功能，再次保存时可能丢弃这些参数。是否继续？",
                    "回退到微光 1.5.0",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
                if(path==null){
                    var cancel=rollbackFetch=new CancellationTokenSource(TimeSpan.FromSeconds(120));RefreshTools();
                    try{
                        await Task.Run(()=>new GitHubFeed().Download(old,null,cancel.Token),cancel.Token);
                        cancel.Token.ThrowIfCancellationRequested();
                        path=old.FileName;
                    }finally{cancel.Dispose();rollbackFetch=null;}
                }
                if(session.Closing)return;
                if(session.Updates.Busy){Info("更新检查正在进行，请稍后再回退。");return;}
                session.Revert(path);
            }catch(OperationCanceledException){if(!session.Closing)Info("下载已取消或超时，未更改程序。");}
            catch(Exception ex){if(!session.Closing)Warn("未能完成回退。\n"+ex.Message);}
            finally{if(!session.Closing){ShowUpdateStatus();session.RequestPalette();}}
        }
        void CleanCache()
        {
            if(session.PreviewOnly||session.Updates.Busy||rollbackFetch!=null)return;
            try{
                var keep=session.Updates.Candidate?.FileName;
                var list=Maintenance.Removable(keep);
                if(list.Count==0){Info("没有可清理的更新文件");return;}
                if(MessageBox.Show(this,"将清理 "+list.Count+" 个过期下载文件，共 "+(Maintenance.Bytes(list)/1024.0).ToString("0.0")+" KB。\n保留可回退的版本、当前更新和所有配置。",
                    "清理更新缓存",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)!=MessageBoxResult.OK)return;
                if(session.Updates.Busy)return;
                Info("已清理 "+Maintenance.Clean(session.Updates.Candidate?.FileName)+" 个过期下载文件");
            }catch(Exception ex){Warn("清理未完成。\n"+ex.Message);}
        }
    }
}
