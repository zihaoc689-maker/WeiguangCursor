using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Glow
{
    internal sealed partial class PreferencesWindow
    {
        int capture=-1;
        Button recording;
        void EndCapture()
        {
            if(capture<0)return;
            if(recording!=null){
                recording.Content=S.Keys[capture].Display();
                recording.Background=Ui.B(Ui.Soft);recording.Foreground=Ui.B(Ui.Fg);
            }
            capture=-1;recording=null;session.Capture(false);Say();
        }
        void BeginCapture(int i,Button button)
        {
            if(capture==i){EndCapture();return;}
            EndCapture();capture=i;recording=button;
            session.Capture(true);button.Focus();
            button.Content="请按下组合键…";
            button.Background=Ui.B(Ui.Active);button.Foreground=Ui.B(Ui.Green);
            Say("按下新组合键。Esc 取消，至少需要一个修饰键。");
        }
        void Record(object sender,KeyEventArgs e)
        {
            Key key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key==Key.Escape){
                e.Handled=true;
                if(capture>=0)EndCapture();else Close();
                return;
            }
            if(capture<0)return;
            e.Handled=true;
            if(e.IsRepeat||key==Key.LeftAlt||key==Key.RightAlt||key==Key.LeftCtrl||key==Key.RightCtrl||
                key==Key.LeftShift||key==Key.RightShift||key==Key.LWin||key==Key.RWin)return;
            int mods=(int)Keyboard.Modifiers,code=KeyInterop.VirtualKeyFromKey(key);
            if(!Shortcut.Valid(mods,code)){
                Say("请用 Ctrl、Alt、Shift 或 Win 搭配字母、数字、功能键或方向键。F12 保留。",true);
                return;
            }
            SaveCombo(capture,mods,code);
        }
        internal void SaveCombo(int i,int mods,int code)
        {
            if(!Shortcut.Valid(mods,code))return;
            var combo=S.Keys[i];
            combo.Key=code;combo.Mods=mods;
            EndCapture();Commit(true);
            var error=session.ShortcutError(i);
            if(!String.IsNullOrEmpty(error))Say(error,true);
            else Say(Shortcut.Labels[i]+" 已改为 "+combo.Display()+(!combo.Enabled||!S.Shortcuts?"，启用后生效。":"。"));
        }
        void Keys()
        {
            var enable=Switch("启用全局快捷键",S.Shortcuts,v=>S.Shortcuts=v,true);
            var reset=Ui.Button("恢复默认组合",()=>{
                for(int i=0;i<S.Keys.Length;i++){
                    var key=Shortcut.Default(i);S.Keys[i].Mods=key.Mods;S.Keys[i].Key=key.Key;
                }
                Commit(true);Say("已恢复默认组合，保留各项开关。");
            },true);
            reset.FontSize=12.5;reset.Foreground=Ui.B(Ui.Dim);reset.Height=33;
            Add(Ui.Pair(enable.Gap(0,0,18),reset,38).Gap(1,0,0,5));
            var list=Ui.Col();
            for(int index=0;index<S.Keys.Length;index++){
                int i=index;var key=S.Keys[i];
                if(i!=0)list.Children.Add(Ui.Line());
                var line=Ui.Grid("43","1.1*,1.18*,1.65*,59");
                var title=Ui.Text(Shortcut.Labels[i],13.5);
                var err=session.ShortcutError(i);
                var state=Ui.Text(err??(key.Enabled?(S.Shortcuts?(session.PreviewOnly?"预览":"已启用"):"待启用"):""),11.5,
                    err!=null?"#FFAB94":key.Enabled&&S.Shortcuts?Ui.Green:Ui.Dim);
                state.TextTrimming=TextTrimming.CharacterEllipsis;
                if(err!=null)Ui.Tip(state,err);
                var edit=Ui.Button(key.Display()).Name("录入快捷键 · "+Shortcut.Labels[i]);edit.Height=31;
                edit.Foreground=Ui.B("#DAE6F5");edit.FontSize=12.5;edit.Padding=new Thickness(5,0,5,0);
                edit.Click+=(s,e)=>BeginCapture(i,edit);
                edit.LostKeyboardFocus+=(s,e)=>{if(recording==edit)EndCapture();};
                Ui.Tip(edit,"点击后按下新的组合键，Esc 取消。");
                var toggle=Switch("",key.Enabled,v=>key.Enabled=v,true).Name("启用快捷键 · "+Shortcut.Labels[i]);
                line.Put(title);line.Put(state.Gap(0,0,5),0,1);line.Put(edit,0,2);line.Put(toggle.Gap(8,0,2),0,3);
                list.Children.Add(line);
            }
            Add(Card(list));
            Add(Hint("点击组合键即可重新录入。总开关和单项开关同时开启后生效。").Gap(2,8));
        }
        void InputOptions()
        {
            Add(Card(Switch("大写锁定优先配色",S.CapsFirst,v=>S.CapsFirst=v),
                Hint("自动配色时优先使用大写色。关闭后沿用输入法的中英文配色。")));
            Add(Card(Switch("自定义识别频率",S.FastInput,v=>S.FastInput=v,true),
                Range("检测间隔",S.ProbeMs,25,250,5,"ms",v=>S.ProbeMs=v,S.FastInput),
                Hint("默认每 125 ms 检测一次。间隔越短，响应越快，后台查询也更频繁。")).Gap(0,11));
            Add(Card(Switch("减少输入状态闪烁",S.StableInput,v=>S.StableInput=v,true),
                Range("切换确认时间",S.ConfirmMs,0,200,5,"ms",v=>S.ConfirmMs=v,S.StableInput),
                Range("未识别时保留",S.HoldUnknown,50,2000,10,"ms",v=>S.HoldUnknown=v,S.StableInput),
                Hint("同一窗口短暂失去输入法信息时保留原配色。切换窗口或切换大写锁定时立即响应。")).Gap(0,11));
            Add(Hint("在「外观」里选择自动配色后生效。仅查询输入状态，不读取输入内容。").Gap(2,10));
        }
        void Performance()
        {
            Add(Card(Switch("限制桌面光效帧率",S.FrameLimit,v=>S.FrameLimit=v,true),
                Range("帧率上限",S.MaxHz,30,500,1,"fps",v=>S.MaxHz=v,S.FrameLimit),
                Hint("默认最高 165 fps，可在「通用 → 性能与省电」启用高刷。仅调整光效绘制频率，鼠标移动仍由 Windows 控制。")));
            Add(Card(Switch("空闲时释放光效缓存",S.IdleSaver,v=>S.IdleSaver=v,true),
                Range("空闲时长",S.IdleSeconds,1,60,1,"秒",v=>S.IdleSeconds=v,S.IdleSaver),
                Hint("光效消退且鼠标静止一段时间后释放绘制缓存。再次移动或点击时自动重建。")).Gap(0,11));
            Add(Card(Switch("当前场景使用节能模式",S.Economy,v=>S.Economy=v),
                Hint("将当前场景的桌面光效限制为 30 fps，优先于上方的全局帧率上限。")).Gap(0,11));
        }
    }
}
