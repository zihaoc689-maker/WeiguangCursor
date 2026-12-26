using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Glow
{
    internal sealed partial class PreferencesEditor
    {
        int capture=-1;
        Button recording;
        internal void EndCapture()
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
        internal void Record(object sender,KeyEventArgs e)
        {
            Key key=e.Key==Key.System?e.SystemKey:e.Key;
            if(key==Key.Escape){
                e.Handled=true;
                EndCapture();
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
    }
}
