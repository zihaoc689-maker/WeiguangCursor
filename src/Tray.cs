using System;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;

namespace Glow
{
    internal sealed class Tray:IDisposable
    {
        readonly Session session;
        readonly NotifyIcon tray;
        readonly Icon icon;
        readonly ContextMenuStrip menu;
        readonly ToolStripMenuItem power,mode,shape,status,login,profiles,lights;
        readonly ToolStripMenuItem[] shapes=new ToolStripMenuItem[4],modes=new ToolStripMenuItem[4];
        internal Tray(Session runtime)
        {
            session=runtime;
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Glow.ico"))
            using(var source=new Icon(stream,SystemInformation.SmallIconSize))icon=(Icon)source.Clone();
            menu=new ContextMenuStrip {ShowCheckMargin=false,ShowImageMargin=true,Font=new Font("Microsoft YaHei UI",9.5f)};
            status=Item("微光",s=>runtime.Show());
            status.Font=new Font(menu.Font,FontStyle.Bold);
            menu.Items.Add(status);
            menu.Items.Add(Item("打开设置",s=>runtime.Show()));
            menu.Items.Add(new ToolStripSeparator());
            shape=Item("指针外形",null);mode=Item("配色模式",null);
            for(int i=0;i<4;i++){
                var k=i;
                shapes[i]=Item(Names.Letter[k]+"   "+Names.Shape[k],s=>runtime.ChangeActive(v=>v.Shape=k));
                modes[i]=Item(k==0?"自动识别":"固定为"+Names.Input[k]+"色",s=>runtime.ChangeActive(v=>v.FixedMode=k));
                shape.DropDownItems.Add(shapes[i]);mode.DropDownItems.Add(modes[i]);
            }
            profiles=Item("场景",null);
            lights=Item("桌面光效",s=>runtime.Command(1));
            menu.Items.Add(profiles);menu.Items.Add(shape);menu.Items.Add(mode);menu.Items.Add(lights);
            power=Item("暂停并还原",s=>runtime.Enable(!runtime.Enabled));
            menu.Items.Add(power);
            login=Item("开机自启动",s=>{
                try{Store.AutoStart=!Store.AutoStart;runtime.Desk?.SettingsUpdated(false);}
                catch(Exception ex){MessageBox.Show(ex.Message,"微光",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            });
            menu.Items.Add(login);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Item("退出并还原指针",s=>runtime.Shutdown()));
            menu.Opening+=(s,e)=>{
                login.Checked=Store.AutoStart;
                PopulateScenes();Update();
            };
            tray=new NotifyIcon {Icon=icon,Text=Names.App+" · 鼠标指针",ContextMenuStrip=menu,Visible=true};
            tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)runtime.Show();};
        }
        internal void PopulateScenes()
        {
            var items=profiles.DropDownItems;
            for(int i=items.Count-1;i>=0;i--){
                var old=items[i];items.RemoveAt(i);old.Dispose();
            }
            foreach(var p in session.S.Profiles){
                var choice=Item(p.Name.Replace("&","&&"),v=>session.ChooseScene(p.Id));
                choice.Checked=p.Id==session.Live.Selected;items.Add(choice);
            }
        }
        ToolStripMenuItem Item(string caption,Action<object> click)
        {
            var mi=new ToolStripMenuItem(caption){AutoSize=true,Padding=new Padding(1,4,1,4)};
            if(click!=null)mi.Click+=(s,e)=>click(s);
            return mi;
        }
        internal void Update()
        {
            string note=!session.Enabled?"已暂停":session.Excluded?"应用已排除":session.UsingSystem?"系统指针":Names.Input[(int)session.Current];
            var s=session.Live;
            string headline="微光 · "+session.ActiveScene+" · "+note;
            tray.Text=headline;status.Text=headline.Replace("&","&&");
            profiles.Text="场景 · "+session.ActiveScene.Replace("&","&&")+(session.IsRule?"（自动）":"");
            lights.Checked=!s.EffectsMuted;

            power.Text=session.Enabled?"暂停并还原":"启用微光";
            for(int i=0;i<4;i++){
                shapes[i].Checked=i==s.Shape;
                modes[i].Checked=i==s.FixedMode;
            }
        }
        public void Dispose()
        {
            tray.Visible=false;tray.Dispose();menu.Dispose();icon.Dispose();
        }
    }
}
