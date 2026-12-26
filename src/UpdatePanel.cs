using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        const int UpdateTab=5;
        TextBlock updateTitle,updateMessage,updateChecked,updateDetail;
        Button updateAction,updateAlt,updateFolder;
        Border meter,meterFill;
        Grid updateCommands;
        internal void GoToUpdates()
        {
            if(tab==UpdateTab&&detail==""){ShowUpdateStatus();return;}
            Navigate(UpdateTab);
        }
        void OpenUpdatePath(string location)
        {
            if(session.PreviewOnly)return;
            try{Process.Start(new ProcessStartInfo(location){UseShellExecute=true})?.Dispose();}
            catch{Warn("无法打开该位置。\n"+location);}
        }
        void UpdateCommand()
        {
            var u=session.Updates;
            if(session.PreviewOnly)return;
            if(u.Busy){u.Cancel();return;}
            if(u.Stage==UpdateStage.Ready){
                var v=u.NewVersion;
                if(MessageBox.Show(this,"将微光 "+Release.Current+" 更新至 "+v+" 并重启。\n\n程序会再次校验下载文件，保留当前设置、文件名和开机启动路径。","重启并更新",MessageBoxButton.OKCancel,MessageBoxImage.Question,MessageBoxResult.Cancel)==MessageBoxResult.OK
                    &&v==u.NewVersion)session.RestartUpdated();
            }else if(u.Stage==UpdateStage.Available||u.Stage==UpdateStage.Error&&u.Candidate!=null)_=u.Download();
            else _=u.Check();
        }
        void UpdateToggle(string label,bool value,Action<bool> action,bool rebuild=false)
        {
            var check=new CheckBox{Content=label,IsChecked=value,IsEnabled=!session.PreviewOnly,MinHeight=42}.Name(label);
            check.Click+=(s,e)=>{
                if(session.PreviewOnly)return;
                action(check.IsChecked==true);
                session.Updates.PreferencesChanged();
                if(rebuild)BuildOptions(true);
            };
            Add(check);
        }
        void UpdateOptions()
        {
            var u=session.Updates;var settings=u.Settings;
            var release=Ui.Button(Ui.Row(Ui.Text("发布说明",12,Ui.Dim),Ui.Glyph("M6 18L18 6M7 6H18V17",14,Ui.Dim).Gap(4)),
                ()=>OpenUpdatePath(u.Candidate?.Page??Release.Site+"/releases/latest"),true).Name("查看发布说明");
            release.Padding=new Thickness(4,3,1,3);release.IsEnabled=!session.PreviewOnly;
            var product=Ui.Row(Ui.Logo(),Ui.Col(Ui.Text("微光 "+Release.Current,15,Ui.Fg,true),Ui.Text("Windows 正式版",12,Ui.Dim).Gap(0,3)).Gap(12));
            Add(Ui.Pair(product,release,51).Gap(0,4,0,4));
            Add(Ui.Line().Gap(0,10,0,14));
            updateTitle=Ui.Text("",15,Ui.Fg,true,true);
            updateDetail=Ui.Text("",12.5,Ui.Dim,false,true);updateDetail.LineHeight=18;
            updateAction=Ui.Primary("检查更新",UpdateCommand);
            updateAlt=Ui.Button("重新检查",()=>{if(!u.Busy&&!session.PreviewOnly)_=u.Check();},true);
            updateFolder=Ui.Button(Ui.Glyph("M2 7V5Q2 4 4 4H9L11.5 7H20Q22 7 22 9V18Q22 20 20 20H4Q2 20 2 18Z M2 10H22",17),()=>{
                if(u.Candidate!=null&&Directory.Exists(u.Candidate.DirectoryName))OpenUpdatePath(u.Candidate.DirectoryName);
                else Warn("更新文件夹已不存在，请重新检查更新。");
            }).Name("打开下载文件夹");
            Ui.Tip(updateFolder,"打开下载文件夹");
            updateFolder.Width=34;updateFolder.Padding=new Thickness(3);
            updateAction.Height=updateAlt.Height=updateFolder.Height=32;
            updateAction.MinWidth=94;updateAction.Padding=new Thickness(10,3,10,3);
            updateAlt.Padding=new Thickness(7,3,7,3);updateAlt.FontSize=12;
            updateCommands=Ui.Grid("32","a,*,a");
            updateCommands.Put(updateAction);updateCommands.Put(updateAlt,0,1);updateCommands.Put(updateFolder,0,2);
            updateAlt.HorizontalAlignment=HorizontalAlignment.Left;updateAlt.Gap(5);
            meterFill=Ui.Box(null,Ui.Green,null,3);meterFill.HorizontalAlignment=HorizontalAlignment.Left;
            meter=Ui.Box(meterFill,Ui.Border,null,3);meter.Height=4;
            meter.SizeChanged+=(s,e)=>{if(meter==s)meterFill.Width=meter.ActualWidth*u.Percent/100.0;};
            var card=Ui.Col(updateTitle,updateDetail.Gap(0,5),meter.Gap(0,11));
            updateCommands.VerticalAlignment=VerticalAlignment.Center;
            Add(Ui.Pair(card.Gap(0,0,18),updateCommands).Gap(0,4));
            updateChecked=Ui.Text("",11.5,Ui.Dim,false,true);
            Add(updateChecked.Gap(1,9,0,6));
            Divider(true);
            Section("更新偏好");
            UpdateToggle("自动检查更新",settings.Check,v=>settings.Check=v,true);
            var period=Ui.Grid("44","144,*");
            period.Put(Ui.Text("检查间隔"));
            var choices=new Segments(new[]{"6 小时","每天","每周"},settings.Hours==6?0:settings.Hours==168?2:1,i=>{
                if(session.PreviewOnly)return;
                settings.Hours=new[]{6,24,168}[i];u.PreferencesChanged();
            },33,12.5);
            choices.IsEnabled=settings.Check&&!session.PreviewOnly;
            if(!choices.IsEnabled)choices.Opacity=.48;
            period.Put(choices,0,1);Add(period);
            UpdateToggle("自动下载新版",settings.Download,v=>settings.Download=v);
            UpdateToggle("托盘更新提醒",settings.Notify,v=>settings.Notify=v);
            updateMessage=Ui.Text("",12.5,Ui.Dim,false,true);updateMessage.LineHeight=18;
            Add(updateMessage.Gap(0,7,0,5));
        }
        internal void ShowUpdateStatus()
        {
            if(!ready)return;
            var u=session.Updates;var s=u.Settings;
            updateDot.Visibility=u.HasNew?Visibility.Visible:Visibility.Collapsed;
            if(tab!=UpdateTab)return;
            if(this.detail==VersionPage){RefreshTools();return;}
            if(updateTitle==null)return;
            var v=u.NewVersion;
            bool offline=session.PreviewOnly;
            bool retry=u.Stage==UpdateStage.Error&&u.Candidate!=null;
            bool download=u.Stage==UpdateStage.Downloading;
            string title="检查新版本",detail="从 GitHub 获取微光的最新正式版。",action="检查更新";
            switch(u.Stage){
                case UpdateStage.Checking:
                    title="正在检查更新";detail="正在获取正式版信息…";action="取消";break;
                case UpdateStage.Current:
                    title="已是最新版本";detail="当前版本 "+Release.Current+"，无需更新。";break;
                case UpdateStage.Available:
                    title="发现微光 "+v;detail="Windows 单文件程序  ·  "+Math.Ceiling(u.Candidate.Size/1024.0)+" KB";action="下载新版";break;
                case UpdateStage.Downloading:
                    title="正在下载  "+u.Percent+"%";detail="微光 "+v+"  ·  下载后自动校验";action="取消下载";break;
                case UpdateStage.Ready:
                    title="微光 "+v+" 已就绪";detail="文件已通过 SHA-256 校验。安装时保留设置。";action="重启并更新";break;
                case UpdateStage.Installing:
                    title="正在更新微光";detail="正在校验并准备重启…";action="更新中";break;
                case UpdateStage.Error:
                    title=retry?"更新暂未完成":"暂时无法检查更新";detail=u.Error;action=retry?"重试下载":"重新检查";break;
                default:
                    if(u.HasNew){title="上次发现微光 "+v;detail="重新检查即可核对版本和本地下载。";}
                    break;
            }
            if(offline){title="离线预览";detail="正常启动后即可检查和下载更新。";}
            updateTitle.Text=title;
            updateTitle.Foreground=Ui.B(u.Stage==UpdateStage.Ready?Ui.Green:Ui.Fg);
            updateDetail.Text=detail;
            updateDetail.Foreground=Ui.B(u.Stage==UpdateStage.Error?"#FFBAA8":Ui.Dim);
            updateAction.Content=action;updateAction.Name(action);
            updateAction.IsEnabled=!offline&&u.Stage!=UpdateStage.Installing&&rollbackFetch==null;
            updateAlt.IsEnabled=!offline&&rollbackFetch==null;
            updateAction.Background=Ui.B(u.Busy?Ui.Soft:Ui.Green);
            updateAction.Foreground=Ui.B(u.Busy?Ui.Fg:"#102523");
            updateAlt.Visibility=(u.Stage==UpdateStage.Ready||u.Stage==UpdateStage.Available||retry)?Visibility.Visible:Visibility.Collapsed;
            updateFolder.Visibility=(u.Stage==UpdateStage.Ready||retry&&File.Exists(u.Candidate.FileName))?Visibility.Visible:Visibility.Collapsed;
            meter.Visibility=download?Visibility.Visible:Visibility.Collapsed;
            meterFill.Width=meter.ActualWidth*u.Percent/100.0;
            updateChecked.Text=s.CheckedUtc<=0?"尚未检查过更新":"上次检查   "+new DateTime(s.CheckedUtc,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd  HH:mm",CultureInfo.InvariantCulture);
            updateMessage.Foreground=Ui.B(u.WriteFailed?"#FFBAA8":Ui.Dim);
            updateMessage.Text=u.WriteFailed?"更新偏好保存失败，请检查本机设置目录的写入权限。":
                (s.Check?"仅在微光运行时检查。":"关闭自动检查后，仅在手动检查时联网。")+
                (s.Download?"发现新版后自动下载，确认才会安装。":"发现新版后由你决定是否下载。");
        }
    }
}
