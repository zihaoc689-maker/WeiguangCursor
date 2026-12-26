using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

[assembly: AssemblyTitle("微光")]
[assembly: AssemblyProduct("微光 · Windows 鼠标指针")]
[assembly: AssemblyDescription("自定义 Windows 鼠标指针、输入状态颜色和鼠标光效")]
[assembly: AssemblyCompany("微光")]
[assembly: AssemblyVersion("1.6.0.0")]
[assembly: AssemblyFileVersion("1.6.0.0")]
[assembly: ComVisible(false)]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace Glow
{
    internal static class Program
    {
        internal static bool Has(string[] args,string option)
        {return Array.Exists(args,x=>x.Equals(option,StringComparison.OrdinalIgnoreCase));}

        [STAThread]
        public static int Main(string[] args)
        {
            if(args.Length>=1&&args[0]=="--watch")return RestoreGuard.Watch(args);
            if(args.Length>=1&&args[0]==UpdateInstaller.Switch&&!UpdateInstaller.WaitForPrevious(args))return 4;
            bool preview=Has(args,"--preview");
            bool restore=Has(args,"--restore");
            bool quit=Has(args,"--quit");
            if(!preview&&!restore&&!quit&&!Has(args,"--tray")&&!BrowserUpgrade.FinishPreview())return 0;
            var sessionKey=Names.Id+"Instance";
            bool acquired;
            using(var mutex=new Mutex(true,preview?null:sessionKey,out acquired)){
                if(!preview&&!acquired){
                    if(Has(args,"--tray")&&!restore)return 0;
                    for(int i=0;i<25;i++){
                        try {
                            using(var signal=EventWaitHandle.OpenExisting(Names.Id+(quit?"Quit":restore?"Pause":"Open"))){
                                if(!quit){
                                    using(var proc=Process.GetCurrentProcess())
                                    foreach(var peer in Process.GetProcessesByName(proc.ProcessName)){
                                        using(peer){
                                            try{if(proc.Id!=peer.Id&&peer.SessionId==proc.SessionId&&String.Equals(peer.MainModule.FileName,Names.Executable,StringComparison.OrdinalIgnoreCase))
                                                Native.AllowSetForegroundWindow(peer.Id);}catch{}
                                        }
                                    }
                                }
                                signal.Set();
                                return 0;
                            }
                        }catch(WaitHandleCannotBeOpenedException){Thread.Sleep(40);}
                    }
                    MessageBox.Show("微光已在运行，请从系统托盘打开设置。","微光",MessageBoxButton.OK,MessageBoxImage.Information);
                    return 2;
                }
                if(quit)return 0;
                if(restore&&!preview){
                    bool ok=Native.Reload();
                    if(!ok)MessageBox.Show("Windows 无法重新加载指针。请在“鼠标属性 → 指针”中应用原来的方案。","微光",MessageBoxButton.OK,MessageBoxImage.Warning);
                    return ok?0:3;
                }
                Session runtime=null;
                try {
                    // The small settings surface needs no dedicated GPU context.
                    // Pointer composition and the native light effect layer are independent.
                    System.Windows.Media.RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
                    var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    app.Resources.MergedDictionaries.Add(Ui.Theme());
                    runtime=new Session(preview);
                    var saved=runtime;
                    app.SessionEnding+=(s,e)=>saved.Shutdown();
                    app.Exit+=(s,e)=>saved.Dispose();
                    app.DispatcherUnhandledException+=(s,e)=>{
                        e.Handled=true;
                        try { saved.Shutdown(); }catch{}
                        Error(e.Exception);
                    };
                    runtime.Start(!preview&&Has(args,"--tray"),Has(args,"--paused"));
                    return app.Run();
                }catch(Exception ex){
                    try{runtime?.Dispose();}catch{}
                    Error(ex);
                    return 1;
                }finally{
                    runtime?.Dispose();
                    if(acquired)mutex.ReleaseMutex();
                }
            }
        }

        static void Error(Exception ex)
        {
            MessageBox.Show("微光未能继续运行，已尝试还原指针。\n\n"+ex.GetBaseException().Message+
                "\n\n如仍需还原，可用 --restore 参数启动程序。","微光",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }

    internal sealed partial class Session:IDisposable
    {
        readonly Dispatcher dispatcher=Dispatcher.CurrentDispatcher;
        readonly DispatcherTimer monitor=new DispatcherTimer(DispatcherPriority.Background);
        readonly DispatcherTimer write=new DispatcherTimer(DispatcherPriority.Background);
        readonly InputProbe probe=new InputProbe();
        CursorService cursors;
        FxEngine fx;
        Tray tray;
        EventWaitHandle open,pause,quit;
        string fxKey,appliedKey;
        readonly EnvironmentPolicy environment=new EnvironmentPolicy();
        internal bool GamePaused {get;private set;}
        internal bool OnBattery {get{return environment.OnBattery;}}
        readonly ModeFilter filter=new ModeFilter();
        HotkeyBank hotkeys;
        bool capturing;
        long motionAt;
        IntPtr lastFocus;
        bool warm;
        string manualFor,foreground="";
        internal Options Live {get;private set;}
        internal bool UsingSystem {get;private set;}
        internal bool IsRule {get{return Live!=null&&Live.Selected!=S.Selected;}}
        internal string ActiveScene {get{return S.FindProfile(Live?.Selected)?.Name??S.SceneName();}}
        internal bool ShortcutWarning {get{return hotkeys!=null&&hotkeys.HasError;}}
        internal string ShortcutError(int id)
        {
            int dup=HotkeyBank.Duplicate(S,id);
            return dup>=0?"与「"+Shortcut.Labels[dup]+"」重复":hotkeys?.Error(id);
        }
        internal void Capture(bool on)
        {
            capturing=on;
            if(!Closing)hotkeys?.Apply(S,capturing);
        }
        bool dirty,ready,disposed,allowMotion=true,active,lastEffective;
        long cursorNotBefore;
        long resumeAt;
        bool listening;
        internal Options S;
        internal readonly bool PreviewOnly;
        internal readonly Updater Updates;
        internal bool Enabled {get;private set;}
        internal bool Excluded {get;private set;}
        internal bool FullScreen {get;private set;}
        internal bool MotionOff {get;private set;}
        internal bool Closing {get;private set;}
        internal Mode Current {get;private set;}=Mode.Chinese;
        internal int Installed {get;private set;}
        internal WindowDesk Desk {get;private set;}

        internal string LastError {get;private set;}
        internal Session(bool preview)
        {
            PreviewOnly=preview;
            Updates=new Updater(preview);
            Updates.Changed+=()=>{if(!Closing){Desk?.ShowUpdateStatus();Status();}};
            Updates.Notice+=text=>{if(!Closing&&!FullScreen)tray?.NewVersion(text);};
            S=preview?new Options():Store.Load();
            if(!preview&&BrowserUpgrade.Merge(S))dirty=true;
            S.Normalize();Live=S;History=new EditHistory(S);
            monitor.Interval=TimeSpan.FromMilliseconds(125);
            monitor.Tick+=(sender,e)=>{
                if(quit!=null&&quit.WaitOne(0)){Shutdown();return;}
                if(open!=null&&open.WaitOne(0))Show();
                if(pause!=null&&pause.WaitOne(0)){Enable(false);Show();}
                Refresh();
            };
            write.Interval=TimeSpan.FromMilliseconds(380);
            write.Tick+=(sender,e)=>Save();
        }

        internal void Start(bool minimized,bool paused)
        {
            Ui.ApplyPalette(S.DeskTheme);
            if(!PreviewOnly){
                open=new EventWaitHandle(false,EventResetMode.AutoReset,Names.Id+"Open");
                pause=new EventWaitHandle(false,EventResetMode.AutoReset,Names.Id+"Pause");
                quit=new EventWaitHandle(false,EventResetMode.AutoReset,Names.Id+"Quit");
                tray=new Tray(this);
                cursors=new CursorService(msg=>Dispatch(()=>Failure(msg)),n=>Dispatch(()=>{if(active&&Enabled){Installed=n;Status();}}));
                fx=new FxEngine(msg=>Dispatch(()=>{LastError="光效暂不可用 · "+msg;Status();}),cursors);
                hotkeys=new HotkeyBank(i=>Dispatch(()=>{if(!capturing)Command(i);}));
                hotkeys.Apply(S);
            }
            Enabled=!PreviewOnly&&!paused;
            ready=true;allowMotion=Native.MotionAllowed();
            if(dirty)Save();
            Refresh(true);
            if(!minimized||PreviewOnly)Show();
            if(!PreviewOnly){
                monitor.Start();Updates.Start();
                try {
                    listening=true;
                    SystemEvents.DisplaySettingsChanged+=ScreenChanged;
                    SystemEvents.PowerModeChanged+=PowerChanged;
                    SystemEvents.SessionSwitch+=SessionChanged;
                }catch{Unsubscribe();}
                if(minimized)resumeAt=Scene.Now+4800;
            }
        }
        void Unsubscribe()
        {
            if(!listening)return;
            listening=false;
            try{SystemEvents.DisplaySettingsChanged-=ScreenChanged;}catch{}
            try{SystemEvents.PowerModeChanged-=PowerChanged;}catch{}
            try{SystemEvents.SessionSwitch-=SessionChanged;}catch{}
        }
        void ScreenChanged(object sender,EventArgs e){Dispatch(()=>resumeAt=Scene.Now+750);}
        void PowerChanged(object sender,PowerModeChangedEventArgs e)
        {
            if(e.Mode==PowerModes.Resume)ScreenChanged(sender,e);
        }
        void SessionChanged(object sender,SessionSwitchEventArgs e)
        {
            if(e.Reason==SessionSwitchReason.SessionUnlock||e.Reason==SessionSwitchReason.RemoteConnect||e.Reason==SessionSwitchReason.ConsoleConnect)
                ScreenChanged(sender,e);
        }
        void Dispatch(Action a)
        {
            if(!Closing&&!disposed&&!dispatcher.HasShutdownStarted)
                dispatcher.BeginInvoke(new Action(()=>{if(!Closing&&!disposed)a();}));
        }
        internal void Show()
        {
            if(Closing)return;
            if(Desk==null)Desk=new WindowDesk(this);
            if(!Desk.IsVisible)Desk.Show();
            if(Desk.WindowState==WindowState.Minimized)Desk.WindowState=WindowState.Normal;
            Desk.Activate();
            if(!PreviewOnly)Native.SetForegroundWindow(new System.Windows.Interop.WindowInteropHelper(Desk).Handle);
            Desk.UpdateStatus();
        }
        internal void OpenUpdates()
        {
            Show();
            Desk?.GoToUpdates();
        }
        internal void RestartUpdated()
        {
            if(PreviewOnly||Closing||!Updates.BeginInstall())return;
            Save();
            if(dirty){Updates.InstallFailed("设置尚未保存，请修复写入问题后再试。");return;}
            try{UpdateInstaller.Install(Updates.Candidate,!Enabled);}
            catch(Exception ex){
                Updates.InstallFailed(ex is InvalidDataException||ex is InvalidOperationException?ex.Message:
                    "未能在原目录更新。请检查写入权限，或打开下载目录手动替换。");
                return;
            }
            Shutdown();
        }
        internal void Hide()
        {
            if(PreviewOnly){Shutdown();return;}
            Desk?.Hide();
            Previewing(false);
        }
        internal void Previewing(bool inside)
        {
            if(fx!=null)fx.InPreview=inside;
        }
        internal void Enable(bool value)
        {
            if(PreviewOnly||Closing)return;
            Enabled=value;LastError=null;
            Refresh(true,true);Status();
        }
        internal void Edited(bool delayCursor=false,object group=null)
        {
            S.Normalize();
            if(!restoring)History.Record(S,group,Scene.Now);
            Desk?.HistoryChanged();
            if(ready)RequestPalette();
            hotkeys?.Apply(S,capturing);
            if(!PreviewOnly){
                dirty=true;write.Stop();write.Start();
            }
            if(delayCursor)cursorNotBefore=Scene.Now+105;else cursorNotBefore=0;
            if(ready)Refresh(true);
            else {Live=S;UsingSystem=S.SystemScheme;Current=S.FixedMode!=0?(Mode)S.FixedMode:Mode.Chinese;}
        }
        internal void ChooseShape(int index)
        {
            S.Shape=Options.Bound(index,0,Names.Shape.Length-1);Edited();Desk?.SettingsUpdated(false);
        }
        internal void ChooseScene(string id)
        {
            if(S.FindProfile(id)==null)return;
            if(S.AutoRules&&!string.IsNullOrEmpty(foreground)&&S.Match(foreground)!=id)manualFor=foreground;
            S.Switch(id);Desk?.ResetPreviewMode();Edited();Desk?.SettingsUpdated(true);
        }
        internal void ChangeActive(Action<Look> edit)
        {
            Look values=IsRule?S.FindProfile(Live.Selected)?.Values:null;
            edit(values??S);Edited();Desk?.SettingsUpdated(false);
        }
        internal void Command(int action)
        {
            switch(action){
                case 0:Enable(!Enabled);break;
                case 1:S.EffectsMuted=!S.EffectsMuted;Edited();Desk?.SettingsUpdated(false);break;
                case 2:ChangeActive(v=>v.Shape=(v.Shape+1)%Names.Shape.Length);break;
                case 3:
                    int i=S.Profiles.FindIndex(v=>v.Id==Live.Selected);
                    ChooseScene(S.Profiles[(i+1)%S.Profiles.Count].Id);break;
                case 4:Show();break;
                case 5:if(active)fx?.Locate();break;
                case 6:manualFor=null;S.AutoRules=!S.AutoRules;Edited();Desk?.SettingsUpdated(false);break;
                case 7:ChangeActive(v=>v.Trail=!v.Trail);break;
            }
        }
        internal void ChooseMode(int index)
        {
            S.FixedMode=Options.Bound(index,0,3);Desk?.ResetPreviewMode();Edited();Desk?.SettingsUpdated(false);
        }
        internal void Replace(Options s)
        {
            S=s;s.Normalize();Live=S;manualFor=null;filter.Reset();Desk?.ResetPreviewMode();Edited();Desk?.SettingsUpdated(true);
        }

        void Status()
        {
            if(Desk!=null&&Desk.IsVisible&&Desk.WindowState!=WindowState.Minimized)Desk.UpdateStatus();
            tray?.Update();
        }
        void Failure(string msg)
        {
            Enabled=false;active=false;appliedKey=null;Installed=0;
            fx?.Set(null);fxKey=null;
            cursors?.Pause();
            LastError=msg;Status();Show();
        }
        internal bool ResolveScene(string exe,bool edits)
        {
            if(!String.Equals(manualFor,exe,StringComparison.OrdinalIgnoreCase)||!S.AutoRules)manualFor=null;
            foreground=exe;
            string id=manualFor==null?S.Match(exe):S.Selected;
            bool changed=Live==null||Live.Selected!=id;
            if(edits||changed)Live=S.Runtime(id);
            return changed;
        }
        void Refresh(bool edits=false,bool force=false)
        {
            if(Closing||disposed)return;
            if(resumeAt!=0&&Scene.Now>=resumeAt){resumeAt=0;force=true;}
            var h=Native.GetForegroundWindow();
            long now=Scene.Now;
            if(now>=motionAt){allowMotion=Native.MotionAllowed();motionAt=now+2500;if(S.DeskTheme==2)RequestPalette();}
            bool checkApp=!PreviewOnly&&(S.AutoRules||!string.IsNullOrWhiteSpace(S.Exclusions));
            string exe=checkApp?(h==IntPtr.Zero?foreground:probe.ProcessName(h)):"";
            bool sceneChange=ResolveScene(exe,edits);
            Native.Pt pt;
            bool havePoint=Native.GetCursorPos(out pt);
            bool policyChanged;
            var look=environment.Resolve(S,Live,pt,now,edits||sceneChange||force,out policyChanged);
            bool excluded=Enabled&&!PreviewOnly&&S.Excluded(exe);
            Mode mode;
            if(look.FixedMode!=0||PreviewOnly){
                filter.Reset();mode=look.FixedMode!=0?(Mode)look.FixedMode:Mode.Chinese;
            }else{
                bool background=!Enabled&&Desk?.IsVisible!=true;
                if(background){filter.Reset();mode=Current;}
                else {
                    var sample=InputProbe.Read(h,S.CapsFirst);
                    mode=filter.Update(h,sample,now,S);
                }
            }
            int interval=Activity.Interval(S,S.SmartInput?Activity.Age():int.MaxValue,h!=lastFocus||Current!=mode);
            lastFocus=h;
            if(filter.Wait>0)interval=Math.Min(interval,Math.Max(15,filter.Wait));
            if(!Enabled&&Desk?.IsVisible!=true)interval=160;
            if((int)monitor.Interval.TotalMilliseconds!=interval)monitor.Interval=TimeSpan.FromMilliseconds(interval);
            bool screenFull=Enabled&&!PreviewOnly&&(look.FullScreen||S.GamePause)&&Native.Fullscreen(h);
            bool full=screenFull&&look.FullScreen;
            GamePaused=S.GamePause&&screenFull;
            bool reduced=look.Reduce&&!allowMotion;
            bool effective=Enabled&&!GamePaused&&!excluded&&!look.SystemScheme&&!PreviewOnly;
            bool changes=policyChanged||sceneChange||mode!=Current||full!=FullScreen||excluded!=Excluded||reduced!=MotionOff||effective!=lastEffective;
            Current=mode;FullScreen=full;Excluded=excluded;MotionOff=reduced;
            lastEffective=effective;UsingSystem=look.SystemScheme||GamePaused;
            if(effective){
                float zoom=1;
                if(havePoint)zoom=Native.MonitorScale(pt);
                string rgb=look.Accent(mode);
                var req=new CursorRequest(look,rgb,zoom,!reduced);
                if(force||warm!=look.WarmColors||(appliedKey!=req.Key&&Scene.Now>=cursorNotBefore)){
                    cursors.Change(req,force||warm!=look.WarmColors);appliedKey=req.Key;warm=look.WarmColors;
                }
                var fk=rgb+"/"+zoom+"/"+full+"/"+reduced+"/"+look.Selected+"/"+S.EffectsMuted;
                if(policyChanged||edits||sceneChange||fxKey!=fk){
                    fx.Set(new FxConfig(look,rgb,look.DpiScale?zoom:1,!full&&!reduced&&!S.EffectsMuted));fxKey=fk;
                }
                active=true;
            }else if(active||force){
                active=false;appliedKey=null;fxKey=null;
                fx?.Set(null);
                if(cursors!=null&&!cursors.Pause())LastError="系统指针还原失败，请在鼠标属性中重新应用原方案。";
                Installed=0;
            }
            if(changes||edits||force)Status();
        }
        internal bool Saving {get{return dirty;}}
        void Save()
        {
            write.Stop();if(!dirty||PreviewOnly)return;
            try{Store.Save(S);dirty=false;if(LastError?.StartsWith("设置未保存")==true)LastError=null;Status();}
            catch(Exception ex){LastError="设置未保存 · "+ex.Message;Status();}
        }
        internal void Shutdown()
        {
            if(Closing)return;Closing=true;
            Dispose();
            Application.Current?.Shutdown();
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;Closing=true;
            monitor.Stop();write.Stop();Updates.Dispose();Unsubscribe();hotkeys?.Dispose();
            try {fx?.Set(null);cursors?.Dispose();}
            finally{
                fx?.Dispose();Save();tray?.Dispose();
                open?.Dispose();pause?.Dispose();quit?.Dispose();
            }
        }
    }
}
