using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Threading;

namespace Glow
{
    // Machine-local preferences and timestamps. Importing a cursor profile
    // must never re-enable networking or supply the address of a download.
    internal sealed class UpdateSettings
    {
        public bool Check=true,Download=true,Notify=true;
        public int Hours=24;
        public long CheckedUtc,AttemptUtc;
        public string Found="",Notified="";
        internal static string FileName {get{return Path.Combine(Store.Root,"updates.json");}}
        static bool ValidTime(long n){return n>0&&n<=DateTime.UtcNow.Ticks;}
        internal static UpdateSettings Load()
        {
            try{
                var fi=new FileInfo(FileName);
                if(!fi.Exists)return new UpdateSettings();
                if(fi.Length>8192)throw new InvalidDataException();
                var s=new JavaScriptSerializer().Deserialize<UpdateSettings>(File.ReadAllText(FileName));
                if(s.Hours!=6&&s.Hours!=24&&s.Hours!=168)s.Hours=24;
                if(!ValidTime(s.CheckedUtc))s.CheckedUtc=0;
                if(!ValidTime(s.AttemptUtc))s.AttemptUtc=0;
                Version v;
                if(!Version.TryParse(s.Found,out v)||v<=Release.Current||v.Build<0||v.Revision>=0)s.Found="";
                if(!Version.TryParse(s.Notified,out v)||v<=Release.Current)s.Notified="";
                return s;
            }catch{
                // A damaged preferences file is not consent to resume network activity.
                return new UpdateSettings{Check=false,Download=false};
            }
        }
        internal void Save()
        {
            Directory.CreateDirectory(Store.Root);
            string dest=FileName,tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(this),new UTF8Encoding(false));
                if(File.Exists(dest))File.Replace(tmp,dest,null);else File.Move(tmp,dest);
            }finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}
        }
        internal bool Due(DateTime utc)
        {
            if(!Check)return false;
            if(AttemptUtc>CheckedUtc&&utc.Ticks>=AttemptUtc)return utc.Ticks-AttemptUtc>=TimeSpan.TicksPerHour;
            return CheckedUtc<=0||utc.Ticks<CheckedUtc||utc.Ticks-CheckedUtc>=Hours*TimeSpan.TicksPerHour;
        }
    }

    internal enum UpdateStage {Idle,Checking,Current,Available,Downloading,Ready,Error,Installing}
    internal sealed class Updater:IDisposable
    {
        readonly IReleaseFeed feed;
        readonly DispatcherTimer schedule=new DispatcherTimer(DispatcherPriority.Background);
        readonly bool offline;
        readonly Version current;
        bool disposed,automatic,downloadRequested,started;
        CancellationTokenSource operation;
        internal UpdateSettings Settings {get;private set;}
        internal Release Candidate {get;private set;}
        internal UpdateStage Stage {get;private set;}
        internal string Error {get;private set;}
        internal bool WriteFailed {get;private set;}
        internal int Percent {get;private set;}
        internal bool Busy {get{return operation!=null||Stage==UpdateStage.Installing;}}
        internal bool HasNew {get{return Candidate!=null||!string.IsNullOrEmpty(Settings.Found);}}
        internal string NewVersion {get{return Candidate?.Version.ToString(3)??Settings.Found;}}
        internal event Action Changed;
        internal event Action<string> Notice;
        internal Updater(bool preview,IReleaseFeed source=null,Version running=null)
        {
            offline=preview;feed=source??new GitHubFeed();current=running??Release.Current;
            Settings=offline?new UpdateSettings():UpdateSettings.Load();
            if(Settings.CheckedUtc>0&&!HasNew&&Settings.AttemptUtc<=Settings.CheckedUtc)Stage=UpdateStage.Current;
            schedule.Tick+=Tick;
        }
        internal void Start()
        {
            if(offline||disposed||started)return;
            started=true;Schedule();
        }
        void Schedule()
        {
            schedule.Stop();
            if(!Settings.Check||!started||offline||disposed)return;
            schedule.Interval=TimeSpan.FromSeconds(15);schedule.Start();
        }
        async void Tick(object sender,EventArgs args)
        {
            schedule.Interval=TimeSpan.FromMinutes(3);
            if(!Busy&&Settings.Due(DateTime.UtcNow))await Check(true);
        }
        void Save()
        {
            if(offline||disposed)return;
            try{Settings.Save();WriteFailed=false;}catch{WriteFailed=true;}
        }
        internal void PreferencesChanged()
        {
            if(offline||disposed)return;
            if(automatic&&!Settings.Check||Stage==UpdateStage.Downloading&&!downloadRequested&&!Settings.Download)Cancel();
            Save();Schedule();Publish();
        }
        void Publish(){if(!disposed)Changed?.Invoke();}
        void Set(UpdateStage stage){Stage=stage;Publish();}
        internal void Cancel()
        {
            if(operation!=null&&!operation.IsCancellationRequested)operation.Cancel();
        }
        internal Task Check(bool background=false){return Run(background,false);}
        internal Task Download(){return Run(false,true);}

        static string Explain(Exception ex,bool receiving)
        {
            var web=ex as WebException;
            if(web!=null){
                var response=web.Response as HttpWebResponse;
                int status=response==null?0:(int)response.StatusCode;
                response?.Dispose();
                if(status==403||status==429)return "GitHub 暂时限制了请求次数，请稍后再试。";
                if(status==404)return "目前没有可下载的正式版。请稍后再试。";
                if(web.Status==WebExceptionStatus.Timeout)return "连接超时，请稍后重试。";
                return "无法连接 GitHub，请检查网络或稍后再试。";
            }
            if(ex is InvalidDataException)return ex.Message;
            if(ex is UnauthorizedAccessException)return "更新目录无法写入，请检查文件夹权限。";
            return receiving?"下载未完成，请检查网络和可用空间。":"暂时无法读取版本信息，请稍后重试。";
        }
        async Task Run(bool background,bool download)
        {
            if(offline||disposed||Busy||background&&!Settings.Check)return;
            automatic=background;downloadRequested=download;
            var active=operation=new CancellationTokenSource();
            var before=Stage;var old=Candidate;
            Error=null;Percent=0;
            var token=active.Token;
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token))
            try{
                timeout.CancelAfter(TimeSpan.FromSeconds(120));
                Settings.AttemptUtc=DateTime.UtcNow.Ticks;Save();
                Set(UpdateStage.Checking);
                var next=await Task.Run(()=>feed.Find(timeout.Token),timeout.Token);
                timeout.Token.ThrowIfCancellationRequested();
                Candidate=next.Version>current?next:null;
                Settings.Found=Candidate==null?"":Candidate.Version.ToString(3);
                Settings.CheckedUtc=DateTime.UtcNow.Ticks;
                Settings.AttemptUtc=Settings.CheckedUtc;
                Save();
                if(Candidate==null){Stage=UpdateStage.Current;return;}
                bool ready=await Task.Run(()=>next.Matches(next.FileName),timeout.Token);
                timeout.Token.ThrowIfCancellationRequested();
                if(!ready&&(download||Settings.Download)){
                    Set(UpdateStage.Downloading);
                    IProgress<int> report=new Progress<int>(n=>{
                        if(!disposed&&operation==active&&Stage==UpdateStage.Downloading&&n>Percent){
                            Percent=n;Publish();
                        }
                    });
                    await Task.Run(()=>feed.Download(next,report.Report,timeout.Token),timeout.Token);
                    timeout.Token.ThrowIfCancellationRequested();
                    ready=await Task.Run(()=>next.Matches(next.FileName),timeout.Token);
                    if(!ready)throw new InvalidDataException("更新文件无法通过校验，请重新下载。");
                }
                timeout.Token.ThrowIfCancellationRequested();
                Percent=ready?100:0;
                Stage=ready?UpdateStage.Ready:UpdateStage.Available;
                if(background&&Settings.Notify&&Settings.Notified!=NewVersion&&!disposed){
                    Settings.Notified=NewVersion;Save();
                    Notice?.Invoke(ready?"微光 "+NewVersion+" 已下载，点击查看并确认安装。":"微光 "+NewVersion+" 已发布，点击查看更新。");
                }
            }catch(Exception ex){
                if(token.IsCancellationRequested){
                    if(ex is WebException)((WebException)ex).Response?.Dispose();
                    Stage=Candidate==null?UpdateStage.Idle:
                        before==UpdateStage.Ready&&Stage==UpdateStage.Checking&&ReferenceEquals(old,Candidate)?UpdateStage.Ready:UpdateStage.Available;
                }else{
                    if(Stage==UpdateStage.Downloading){
                        // Retry a failed automatic download after the back-off,
                        // without hammering the site each time the app restarts.
                        Settings.AttemptUtc=DateTime.UtcNow.Ticks;Save();
                    }
                    Error=timeout.IsCancellationRequested?"连接超时，请稍后重试。":Explain(ex,Stage==UpdateStage.Downloading);
                    Stage=UpdateStage.Error;
                }
            }finally{
                operation=null;automatic=false;downloadRequested=false;
                active.Dispose();Publish();
            }
        }

        internal bool BeginInstall()
        {
            if(offline||disposed||Busy||Stage!=UpdateStage.Ready||Candidate==null||Candidate.Version<=Release.Current)return false;
            Set(UpdateStage.Installing);return true;
        }
        internal void InstallFailed(string error)
        {
            Error=error;
            Set(UpdateStage.Error);
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            schedule.Stop();schedule.Tick-=Tick;Cancel();
            Notice=null;Changed=null;
        }
    }
}
