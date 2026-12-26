using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace Glow
{
    internal static class UpdateTest
    {
        sealed class Fixture:IReleaseFeed
        {
            internal Release Release;
            internal byte[] Data=File.ReadAllBytes(Names.Executable);
            internal int Queries,Transfers;
            internal bool Wait,Stop,Fail;
            internal Fixture()
            {
                Release=new Release(Glow.Release.Current,Data.Length,Glow.Release.Digest(new MemoryStream(Data)));
            }
            public Release Find(CancellationToken c)
            {
                Queries++;
                if(Wait)c.WaitHandle.WaitOne(4000);
                c.ThrowIfCancellationRequested();
                if(Fail)throw new System.Net.WebException();
                return Release;
            }
            public void Download(Release r,Action<int> progress,CancellationToken c)
            {
                Transfers++;
                if(Stop){progress(21);c.WaitHandle.WaitOne(4000);}
                c.ThrowIfCancellationRequested();
                r.Save(new MemoryStream(Data),progress,c);
            }
        }
        static int count;
        static void Check(bool value,string name)
        {
            if(!value)throw new Exception(name);count++;
        }
        static async Task Exercise()
        {
            var feed=new Fixture();
            var old=new Version(1,3,0);
            var now=DateTime.UtcNow;
            var settings=new UpdateSettings();
            Check(settings.Check&&settings.Download&&settings.Hours==24&&settings.Due(now),"Default");
            foreach(int h in new[]{6,24,168}){
                settings.Hours=h;settings.AttemptUtc=settings.CheckedUtc=now.Ticks;
                Check(!settings.Due(now.AddHours(h).AddSeconds(-1))&&settings.Due(now.AddHours(h)),"Cadence");
                settings.AttemptUtc=now.AddMinutes(5).Ticks;
                Check(!settings.Due(now.AddHours(1))&&settings.Due(now.AddHours(1).AddMinutes(5)),"Failure");
            }
            using(var u=new Updater(true,feed,old)){
                u.Start();await u.Check();await u.Download();u.PreferencesChanged();
                Check(feed.Queries==0&&!File.Exists(UpdateSettings.FileName),"offline preview");
            }
            using(var u=new Updater(false,feed,old)){
                u.Settings.Check=false;u.Settings.Download=false;u.Settings.Hours=168;u.PreferencesChanged();
                u.Start();await u.Check(true);
                Check(feed.Queries==0,"auto disabled");
                await u.Check();
                Check(u.Stage==UpdateStage.Available&&u.HasNew&&feed.Transfers==0,"prompt without download");
                Check(!u.BeginInstall(),"unverified install");
                await u.Download();
                Check(u.Stage==UpdateStage.Ready&&u.Percent==100&&feed.Transfers==1,"manual download");
                await u.Check();Check(feed.Transfers==1&&u.Stage==UpdateStage.Ready,"cache reuse");
                File.WriteAllText(feed.Release.FileName,"corrupt");
                await u.Check();Check(u.Stage==UpdateStage.Available,"cache invalidated");
            }
            Check(!File.Exists(Store.PathName),"keeps user settings out of updater");
            using(var u=new Updater(false,feed,old)){
                Check(!u.Settings.Check&&!u.Settings.Download&&u.Settings.Hours==168,"preferences persisted");
                int notices=0;
                u.Notice+=text=>notices++;
                u.Settings.Check=true;u.Settings.Download=true;u.PreferencesChanged();
                feed.Wait=true;
                int queries=feed.Queries;
                var op=u.Check(true);
                await u.Check();await u.Download();
                Check(u.Busy,"busy");await Task.Delay(100);
                u.Settings.Check=false;u.PreferencesChanged();await op;
                Check(!u.Busy&&feed.Queries==queries+1&&notices==0,"single flight and cancellation");
                u.Settings.Check=true;u.PreferencesChanged();feed.Wait=false;feed.Stop=true;
                op=u.Check(true);
                for(int i=0;i<250&&u.Percent==0;i++)await Task.Delay(10);
                Check(u.Stage==UpdateStage.Downloading&&u.Percent==21,"progress");
                u.Settings.Download=false;u.PreferencesChanged();await op;
                Check(!u.Busy&&u.Stage==UpdateStage.Available,"disable download");
                feed.Stop=false;u.Settings.Download=true;u.PreferencesChanged();
                await u.Check(true);
                Check(u.Stage==UpdateStage.Ready&&notices==1&&feed.Release.Matches(feed.Release.FileName),"background download");
                await u.Check(true);
                Check(notices==1,"single silent notice per release");
                feed.Fail=true;await u.Check();Check(u.Stage==UpdateStage.Error&&u.Error.Contains("GitHub"),"offline failure");
                feed.Fail=false;await u.Check();Check(u.Stage==UpdateStage.Ready,"recover");
                Check(!u.BeginInstall(),"no same version activation");
            }
            using(var u=new Updater(false,feed)){
                await u.Check();Check(!u.HasNew&&u.Stage==UpdateStage.Current,"same version");
                feed.Release=new Release(new Version(1,2,0),feed.Release.Size,feed.Release.Hash);
                await u.Check();Check(!u.HasNew&&u.Stage==UpdateStage.Current,"no downgrade");
            }
            File.WriteAllText(UpdateSettings.FileName,"{");
            Check(!UpdateSettings.Load().Check,"malformed preferences");
            Console.WriteLine("Auto check/download, independent toggles, cache, cancel, retry, privacy and version checks OK");
        }
        // Exercise the real timer and HTTPS transport against an older reported
        // version. All files stay in a new test root. Never install the download.
        static async Task ScheduledDownload()
        {
            Store.Root=Path.GetFullPath("bin/scheduled-"+Guid.NewGuid().ToString("N"));
            using(var u=new Updater(false,new GitHubFeed(),new Version(1,2,0))){
                int notices=0;
                bool checking=false,downloading=false;
                u.Notice+=text=>notices++;
                u.Changed+=()=>{
                    checking|=u.Stage==UpdateStage.Checking;
                    downloading|=u.Stage==UpdateStage.Downloading;
                };
                var timer=Stopwatch.StartNew();
                u.Start();
                while((!checking||u.Busy)&&timer.Elapsed.TotalSeconds<147)await Task.Delay(100);
                Check(checking&&downloading&&u.Stage==UpdateStage.Ready&&u.Percent==100,
                    "scheduled GitHub update "+u.Stage+" "+u.Error);
                Check(u.Candidate.Matches(u.Candidate.FileName)&&notices==1,"verified once");
                var stamp=File.GetLastWriteTimeUtc(u.Candidate.FileName);
                var version=u.NewVersion;
                Console.WriteLine("Scheduled check and download OK after "+timer.ElapsedMilliseconds+
                    " ms. Latest "+version+" SHA256 "+u.Candidate.Hash);
                await u.Check(true);
                Check(u.Stage==UpdateStage.Ready&&u.NewVersion==version&&notices==1&&
                    File.GetLastWriteTimeUtc(u.Candidate.FileName)==stamp,"reuse downloaded update");
                Check(!File.Exists(Store.PathName),"settings untouched");
            }
        }
        [STAThread]public static int Main(string[] args)
        {
            try{
                Store.Root=Path.GetFullPath("bin/updater-"+Guid.NewGuid().ToString("N"));
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var frame=new DispatcherFrame();
                var task=Array.IndexOf(args,"--github")>=0?ScheduledDownload():Exercise();
                task.ContinueWith(t=>frame.Continue=false);
                Dispatcher.PushFrame(frame);task.GetAwaiter().GetResult();
                Console.WriteLine("PASS "+count);
                return 0;
            }catch(Exception ex){Console.WriteLine(ex);return 1;}
        }
    }
}
