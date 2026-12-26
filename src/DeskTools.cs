using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        const string MixPage="状态混搭",PanPage="中键滚动",ThemePage="主题库",SmartPage="智能场景",DisplayPage="多屏设置",
            SpeedPage="性能与省电",StrokePage="智能拖尾",GesturePage="更多手势",FindPage="查找设置",KeyPage="输入识别",
            LayoutPage="界面与托盘",RulesPage="应用规则",FavoritePage="我的收藏",ShowPage="演示聚焦";
        string detail="",query="";
        int gesture;
        bool comparing;
        Button undo,redo,compare,viewMode;
        internal void HistoryChanged()
        {
            if(undo==null)return;
            undo.IsEnabled=compare.IsEnabled=session.History.CanUndo;
            redo.IsEnabled=session.History.CanRedo;
            viewMode.Content=S.SimpleView?"简洁":"高级";
            Ui.Tip(viewMode,S.SimpleView?"切换到高级设置":"切换到简洁设置");
        }
        void ViewMode()
        {
            S.SimpleView=!S.SimpleView;detail="";trailPage=inkPage=0;
            Changed();BuildOptions();Info(S.SimpleView?"简洁视图 · 查找设置可直达所有选项":"高级视图 · 右击滑杆可恢复单项默认值");
        }
        void Comparing(bool enabled)
        {
            if(comparing==enabled)return;
            comparing=enabled;Stage.Stop();UpdateArt();
            Ui.Selected(compare,enabled,true);
            if(enabled&&!session.MotionOff&&!Stage.IsPlaying&&(tab==1||tab==3||detail==ShowPage||detail==StrokePage))Stage.TogglePlay();
        }
        Button Tool(string name,string tip,string glyph,Action action)
        {
            var b=Ui.Button(Ui.Glyph(glyph,17,Ui.Fg,1.65),action,true).Name(name);
            b.Width=31;b.Height=31;b.Padding=new Thickness(2);Ui.Tip(b,tip);return b;
        }
        UIElement Tools()
        {
            var search=Tool("查找设置","搜索功能或调整收藏  Ctrl + F","M17 10.5A6.5 6.5 0 1 1 4 10.5A6.5 6.5 0 1 1 17 10.5M15.5 15.5L21 21",()=>OpenDetail(FindPage));
            var star=Tool("收藏","我的收藏","M12 2L15 8L22 9L17 14L18.5 21L12 17.5L5.5 21L7 14L2 9L9 8Z",()=>OpenDetail(FavoritePage));
            undo=Tool("撤销","撤销  Ctrl + Z","M8 5L3 10L8 15M3 10H15A5 5 0 0 1 15 20H11",()=>session.Step(false));
            redo=Tool("重做","重做  Ctrl + Y","M16 5L21 10L16 15M21 10H9A5 5 0 0 0 9 20H13",()=>session.Step(true));
            compare=Tool("按住对比","按住查看上次调整前的预览，松开恢复","M10 4H4V20H10M14 4H20V20H14M12 2V22",null);
            compare.PreviewMouseLeftButtonDown+=(s,e)=>{compare.CaptureMouse();Comparing(true);e.Handled=true;};
            compare.PreviewMouseLeftButtonUp+=(s,e)=>{compare.ReleaseMouseCapture();Comparing(false);e.Handled=true;};
            compare.LostMouseCapture+=(s,e)=>Comparing(false);
            compare.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Space)Comparing(true);};
            compare.PreviewKeyUp+=(s,e)=>{if(e.Key==Key.Space)Comparing(false);};
            compare.LostKeyboardFocus+=(s,e)=>Comparing(false);
            viewMode=Ui.Button("",ViewMode,true).Name("切换简洁或高级设置");
            viewMode.Height=30;viewMode.Padding=new Thickness(8,0,8,0);viewMode.FontSize=12;
            HistoryChanged();
            return Ui.Row(search,star,undo,redo,compare,new Border{Height=15,Width=1,Background=Ui.B(Ui.Border)}.Gap(7,0,5),viewMode);
        }
        void ShortcutKey(object sender,KeyEventArgs e)
        {
            if(e.Key==Key.Escape&&Stage.CancelMark()){e.Handled=true;return;}
            if(e.Key==Key.Escape&&detail!=""&&!Stage.IsPlaying){OpenDetail("");e.Handled=true;return;}
            if(Keyboard.Modifiers!=ModifierKeys.Control)return;
            if(e.Key==Key.F){OpenDetail(FindPage);e.Handled=true;return;}
            if(Keyboard.FocusedElement is TextBoxBase)return;
            if(e.Key==Key.Z||e.Key==Key.Y){session.Step(e.Key==Key.Y);e.Handled=true;}
        }
        void OpenDetail(string page)
        {
            detail=page;StopTour();Stage.Stop();BuildOptions();UpdateArt();
        }
        void Navigate(int section,int sub=0)
        {
            detail="";tab=section;sections.Select(tab);
            trailPage=tab==1?sub:0;inkPage=tab==2?sub:0;
            if(S.SimpleView&&sub!=0){S.SimpleView=false;Changed();}
            BuildOptions();UpdateArt();
        }
        void Shortcuts(params string[] pages)
        {
            var row=new UniformGrid{Rows=1,Columns=pages.Length,Height=33};
            foreach(var page in pages){
                var b=Ui.Button(page,()=>OpenDetail(page));b.Name(page);
                b.Padding=new Thickness(2,0,2,1);b.FontSize=12.5;row.Children.Add(b.Gap(3,0,3));
            }
            Add(row.Gap(-3,3,-3,7));
        }
        void Link(string page,string subtitle)
        {
            var text=Ui.Text(subtitle,11.5,Ui.Dim);text.TextTrimming=TextTrimming.CharacterEllipsis;
            var box=Ui.Pair(Ui.Row(Ui.Text(page,13.5,Ui.Fg,true),text.Gap(11)),Ui.Glyph("M9 5L16 12L9 19",14,Ui.Dim));
            var b=Ui.Button(box,()=>OpenDetail(page));b.Name(page);
            b.Height=40;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            Add(b.Gap(0,3,0,4));
        }
        void BuildDetail()
        {
            var back=Ui.Button(Ui.Row(Ui.Glyph("M15 5L8 12L15 19",16,Ui.Green),Ui.Text(detail,14,Ui.Fg,true).Gap(6)),()=>OpenDetail(""),true).Name("返回");
            back.Padding=new Thickness(3);back.Height=32;
            if(detail!=FindPage&&detail!=FavoritePage){
                bool marked=S.Favorites.Contains(detail);
                var fav=Ui.Button(marked?"★  已收藏":"☆  收藏",()=>Favorite(detail),true);
                fav.Foreground=Ui.B(marked?Ui.Green:Ui.Dim);fav.FontSize=12;
                Add(Ui.Pair(back,fav).Gap(0,0,0,6));
            }else{
                var other=Ui.Button(detail==FindPage?"我的收藏":"查找设置",()=>OpenDetail(detail==FindPage?FavoritePage:FindPage),true);
                Add(Ui.Pair(back,other).Gap(0,0,0,6));
            }
            switch(detail){
                case MixPage:MixSettings();break;
                case ThemePage:ThemeSettings();break;
                case PanPage:PanSettings();break;
                case SmartPage:SmartSettings();break;
                case SpeedPage:SpeedSettings();break;
                case KeyPage:InputSettings();break;
                case LayoutPage:LayoutSettings();break;
                case StrokePage:StrokeSettings();break;
                case GesturePage:GestureSettings();break;
                case DisplayPage:DisplaySettings();break;
                case ShowPage:ShowSettings();break;
                default:FindSettings(detail==FavoritePage);break;
            }
        }
        void Favorite(string name)
        {
            if(!S.Favorites.Remove(name)&&S.Favorites.Count<40)S.Favorites.Add(name);
            Changed();BuildOptions(true);
        }
        void FindSettings(bool onlyFavorites)
        {
            var index=new List<Tuple<string,string,Action>>();
            void Item(string title,string words,Action open=null)
            {
                index.Add(Tuple.Create(title,words,open??(()=>OpenDetail(title))));
            }
            Item("外观","大小 颜色 自动 中文 英文 大写锁定 动画 周期 DPI 缩放",()=>Navigate(0));
            Item(ThemePage,"预设 素白 深海 蓝 绿 薄荷 暮色 紫 极光 模板 导入 保存 分享");
            Item(MixPage,"指针状态 自定义 单独 大小 速度 方案 外形 混合 动画");
            Item(PanPage,"自动滚动 中键 上下滑动 滚轮 网页 浏览器 扩展 Chrome Edge");
            Item("移动拖尾","亮度 时长 粗细 光带 星点 双线 极光 彗星 水墨 萤火 平滑 精细",()=>Navigate(1));
            Item(StrokePage,"急转 停笔 回折 拖拽 停止 收尾 宽度 渐隐 变色 曲线");
            Item("自适应拖尾","快慢 速度 阈值",()=>Navigate(1,1));
            Item("渐变与流光","拖尾 颜色 流动 明暗 三色",()=>Navigate(1,2));
            Item("点击光效",string.Join(" ",Names.ClickStyles)+" 左键 中键 右键 波纹 扩散",()=>Navigate(2));
            Item("按压反馈","收缩 回弹 按下 松开",()=>Navigate(2,4));
            Item(GesturePage,"双击 长按 滚轮 方向 点击 独立 波纹 触发");
            Item("光晕与定位","常亮 灵动 光圈 Ctrl 双击",()=>Navigate(3));
            Item(ShowPage,"教学 录屏 演示 高亮 辅助线 十字 聚焦");
            Item(LayoutPage,"颜色 浅色 深色 跟随系统 简洁 高级 托盘 面板 缩略图");
            Item(SmartPage,"打字 输入 隐藏 透明 游戏 自动暂停 全屏 恢复");
            Item(DisplayPage,"屏幕 显示器 多屏 缩放 亮度 DPI");
            Item(SpeedPage,"帧率 刷新率 省电 节能 电池 限帧 动态 高刷");
            Item(KeyPage,"中英 大写 延迟 颜色 加速 预热 识别");
            Item("日常与场景","办公 编程 游戏 演示 阅读 保存 复制",()=>OpenPreferences(0));
            Item(RulesPage,"程序 进程 自动 切换 场景",()=>OpenPreferences(1));
            Item("快捷键","热键 组合键",()=>OpenPreferences(2));
            Item("通用","开机 自启动 自动启动 窗口 托盘 排除 导出 备份 恢复 配置",()=>Navigate(4));
            Item("版本更新","回退 下载 检查 更新日志 缓存",()=>Navigate(5));
            var rows=new StackPanel();
            Action refresh=()=>{
                rows.Children.Clear();
                foreach(var item in index){
                    bool fav=S.Favorites.Contains(item.Item1);
                    if(onlyFavorites?!fav:(item.Item1+" "+item.Item2).IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
                    var b=Ui.Button(item.Item1,item.Item3,true);b.Height=37;
                    b.HorizontalContentAlignment=HorizontalAlignment.Left;
                    var mark=Ui.Button(fav?"★":"☆",()=>Favorite(item.Item1),true).Name((fav?"取消收藏":"收藏")+item.Item1);
                    mark.FontSize=17;mark.Foreground=Ui.B(fav?Ui.Green:Ui.Dim);
                    rows.Children.Add(Ui.Pair(b,mark));
                }
                if(rows.Children.Count==0)rows.Children.Add(Ui.Text(onlyFavorites?"在查找设置里点星号，把常用页面放在这里。":"没有匹配项，试试「滚动」或「颜色」。",12.5,Ui.Dim,false,true).Gap(4,16));
            };
            if(!onlyFavorites){
                var input=new TextBox{Text=query,MaxLength=40,Height=34,VerticalContentAlignment=VerticalAlignment.Center};
                input.Name("搜索设置");Ui.Tip(input,"可按设置名称或关键词查找");
                input.TextChanged+=(s,e)=>{query=input.Text;refresh();scroll.ScrollToTop();};
                input.Loaded+=(s,e)=>{input.Focus();input.SelectAll();};
                Add(input.Gap(0,0,0,6));
            }
            Add(rows);refresh();
        }
    }
}
