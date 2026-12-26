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
            viewMode.Content=S.SimpleView?"简洁视图":"高级视图";
            Ui.Tip(viewMode,S.SimpleView?"切换到高级设置":"切换到简洁设置");
        }
        void ViewMode()
        {
            S.SimpleView=!S.SimpleView;
            if(tab<=3){detail="";trailPage=inkPage=0;}
            Changed();BuildOptions();UpdateArt();Info(S.SimpleView?"简洁视图 · 查找设置可直达所有选项":"高级视图 · 右击滑杆可恢复单项默认值");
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
            var b=Ui.Button(Ui.Glyph(glyph,17,Ui.Dim,1.65),action,true).Name(name);
            b.Width=31;b.Height=31;b.Padding=new Thickness(2);Ui.Tip(b,tip);return b;
        }
        UIElement Tools()
        {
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
            return Ui.Row(undo,redo,compare,viewMode.Gap(9));
        }
        long lastCtrl=-1000;
        void ShortcutKey(object sender,KeyEventArgs e)
        {
            if(manager?.Recording==true){manager.Record(sender,e);return;}
            if(e.Key==Key.Escape){
                if(Keyboard.FocusedElement is TextBoxBase&&detail!=FindPage)return;
                if(Stage.CancelMark()){e.Handled=true;return;}
                if(Stage.IsPlaying||tour.IsEnabled){Stage.Stop();StopTour();e.Handled=true;return;}
                if(expanded){Expand(false);e.Handled=true;return;}
                if(showRoles){showRoles=false;LayoutPreview();e.Handled=true;return;}
                if(lastView!=""){ReturnPage();e.Handled=true;return;}
                if(detail==FindPage||detail==FavoritePage){Navigate(0);e.Handled=true;return;}
            }
            if(!e.IsRepeat&&(e.Key==Key.LeftCtrl||e.Key==Key.RightCtrl)&&Stage.IsMouseOver){
                if(Scene.Now-lastCtrl<420){lastCtrl=-1000;Stage.Locate();}
                else lastCtrl=Scene.Now;
            }
            if(Keyboard.Modifiers!=ModifierKeys.Control)return;
            if(e.Key==Key.F){OpenDetail(FindPage);e.Handled=true;return;}
            if(Keyboard.FocusedElement is TextBoxBase)return;
            if(e.Key==Key.Z||e.Key==Key.Y){session.Step(e.Key==Key.Y);e.Handled=true;}
        }
        void ReturnPage()
        {
            var key=lastView;
            if(key.Length==0)return;
            var entry=Index().Find(t=>t.Item1==key);
            returning=true;
            try{if(key==FindPage||key==FavoritePage)OpenDetail(key);else if(entry!=null)entry.Item3();else Navigate(0);}
            finally{returning=false;}
        }
        void MoveTo(int section,string page,int sub=0)
        {
            if(returning)lastView=section==FindTab?searchOrigin:"";
            else if(section==FindTab){
                if(tab!=FindTab)searchOrigin=CurrentKey;
                lastView=searchOrigin;
            }else lastView=tab==FindTab?CurrentKey:"";
            StopTour();Stage.Stop();Stage.CancelMark();
            if(section!=tab||page!=detail){showRoles=false;expanded=false;}
            tab=section;detail=page;
            trailPage=tab==1?sub:0;inkPage=tab==2?sub:0;
            panPart=tab==PanTab?sub:0;
            BuildOptions();UpdateArt();
            if(tab==2&&detail==""&&inkPage>0&&inkPage<4)Stage.ReplayClicks(inkOrder[inkPage]);
        }
        void OpenDetail(string page)
        {
            switch(page){
                case "":Navigate(tab);break;
                case ThemePage:case MixPage:case ColorsPage:MoveTo(0,page);break;
                case PanPage:MoveTo(PanTab,page);break;
                case StrokePage:MoveTo(1,page);break;
                case GesturePage:MoveTo(2,page);break;
                case ShowPage:MoveTo(3,page);break;
                case VersionPage:MoveTo(5,page);break;
                case FilterPage:case SmartPage:case RulesPage:case HotkeyPage:case ScenePage:MoveTo(SceneTab,page);break;
                case FindPage:case FavoritePage:MoveTo(FindTab,page);break;
                default:MoveTo(4,page);break;
            }
        }
        void Navigate(int section,int sub=0)
        {
            MoveTo(section,section==SceneTab?ScenePage:section==PanTab?PanPage:section==FindTab?FindPage:"",sub);
        }
        void Link(string page,string subtitle)
        {
            var text=Ui.Text(subtitle,12.5,Ui.Dim,false,true);
            var box=Ui.Pair(Ui.Col(Ui.Text(page,13.5,Ui.Fg,true),text.Gap(0,3)),Ui.Glyph("M9 5L16 12L9 19",15,Ui.Dim));
            var b=Ui.Button(box,()=>OpenDetail(page),true);b.Name("前往"+page);
            b.MinHeight=52;b.Padding=new Thickness(0,4,4,4);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            Add(b.Gap(0,3,0,4));
        }
        void BuildDetail()
        {
            switch(detail){
                case ColorsPage:ColorSettings();break;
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
                case ConfigPage:FileSettings();break;
                case VersionPage:UpdateTools();break;
                case FilterPage:FilterSettings();break;
                case ScenePage:case RulesPage:case HotkeyPage:
                    manager=new PreferencesEditor(this,session,detail==ScenePage?0:detail==RulesPage?1:2);
                    form.Children.Add(manager);break;
                default:FindSettings(detail==FavoritePage);break;
            }
        }
        void Favorite(string name)
        {
            if(!S.Favorites.Remove(name)){
                if(S.Favorites.Count>=40){Info("已收藏 40 个页面，请先移除不需要的收藏");return;}
                S.Favorites.Add(name);
            }
            Changed();if(tab==FindTab)BuildOptions(true);else BuildNavigation();
        }
        List<Tuple<string,string,Action>> Index()
        {
            var index=new List<Tuple<string,string,Action>>();
            void Item(string title,string words,Action open=null)
            {
                index.Add(Tuple.Create(title,words,open??(()=>OpenDetail(title))));
            }
            Item("外观","指针 外形 大小 素白 夜翼 弧光 露珠 墨锋 新芽 纸鸢 像素 动画 周期 DPI 缩放",()=>Navigate(0));
            Item(ColorsPage,"自动 固定 中文 英文 色值 大写锁定 颜色 状态色");
            Item(ThemePage,"预设 素白 深海 蓝 绿 薄荷 暮色 紫 极光 模板 导入 保存 分享");
            Item(MixPage,"指针状态 自定义 单独 大小 速度 方案 外形 混合 动画");
            Item(PanPage,"自动滚动 中键 上下滑动 滚轮 网页 浏览器 中键接管 免扩展 滚动速度 触发方式 静止区 按住 点按 横向 Chrome Edge");
            Item("标记外观","中键 标记 外形 颜色 亮度 呼吸 周期 大小",()=>Navigate(PanTab,1));
            Item("兼容选项","中键 辅助 旧版 导出扩展 桌面标记",()=>Navigate(PanTab,2));
            Item("移动拖尾","亮度 时长 粗细 光带 星点 双线 极光 彗星 水墨 萤火 平滑 精细",()=>Navigate(1));
            Item(StrokePage,"急转 停笔 回折 拖拽 停止 收尾 宽度 渐隐 变色 曲线");
            Item("自适应拖尾","快慢 速度 阈值",()=>Navigate(1,1));
            Item("渐变与流光","拖尾 颜色 流动 明暗 三色",()=>Navigate(1,2));
            Item("点击光效",string.Join(" ",Names.ClickStyles)+" 左键 中键 右键 波纹 扩散",()=>Navigate(2));
            Item("左键光效","独立 左键 波纹 效果",()=>Navigate(2,1));
            Item("中键光效","独立 中键 波纹 效果",()=>Navigate(2,2));
            Item("右键光效","独立 右键 波纹 效果",()=>Navigate(2,3));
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
            Item(FilterPage,"排除 进程 忽略 禁用 应用");
            Item(ConfigPage,"导入 导出 备份 恢复 配置 重置 指针包");
            Item("通用","开机 自启动 自动启动 窗口 托盘",()=>Navigate(4));
            Item("版本更新","下载 检查 通知 提醒 自动更新",()=>Navigate(5));
            Item(VersionPage,"回退 清理 更新日志 缓存 上一版 1.5 版本说明");
            return index;
        }
        static string Describe(string key)
        {
            switch(key){
                case "外观":return "切换指针外形，调整尺寸、动画和显示缩放";
                case ColorsPage:return "设定中文、英文、大写锁定和未识别时的颜色";
                case ThemePage:return "使用预设，或导入、导出一套指针主题";
                case MixPage:return "为 17 种指针状态分别指定外形、大小和动画";
                case PanPage:return "选择 Chrome 和 Edge 免扩展滚动，调整速度与触发方式";
                case "标记外观":return "自定义中键标记的外形、配色、亮度与呼吸动画";
                case "兼容选项":return "桌面辅助标记、网页识别与旧版扩展";
                case "移动拖尾":return "选择七种样式，调整轨迹亮度、粗细、长度与平滑度";
                case StrokePage:return "控制停下、急转、拖动时的效果，编辑衰减曲线";
                case "自适应拖尾":return "根据速度改变拖尾的宽度、长度与亮度";
                case "渐变与流光":return "编辑颜色过渡和流光周期";
                case "点击光效":return "选择十种点击样式，设置共用参数与波纹数量";
                case "左键光效":case "中键光效":case "右键光效":return "单独设置"+key.Substring(0,2)+"，也可以沿用共用参数";
                case "按压反馈":return "调节按下时的收缩与松开后的回弹";
                case GesturePage:return "分别设置双击、长按与滚轮的光效";
                case "光晕与定位":return "设置跟随光晕和连按两次 Ctrl 定位";
                case ShowPage:return "启用聚光圈、十字引导线或额外强调点击";
                case LayoutPage:return "切换浅色、深色或跟随系统，设置托盘面板";
                case SmartPage:return "设置输入淡化、静止隐藏与全屏保护";
                case DisplayPage:return "为各显示器单独设定指针大小与光效";
                case SpeedPage:return "管理刷新率、空闲缓存和电池策略";
                case KeyPage:return "调整输入检测间隔、颜色切换和防闪烁";
                case ScenePage:return "新建、复制或切换场景";
                case RulesPage:return "根据前台程序自动切换场景";
                case HotkeyPage:return "录制快捷键，开关常用功能";
                case FilterPage:return "为指定程序还原系统指针并暂停光效";
                case ConfigPage:return "备份、导入配置，导出指针或重置当前场景";
                case "通用":return "设置开机自启动、窗口关闭行为和桌面光效";
                case VersionPage:return "查看更新内容，回退到上一版或清理缓存";
                default:return "检查、下载新版，管理自动更新和通知";
            }
        }
        void FindSettings(bool onlyFavorites)
        {
            var index=Index();var rows=new StackPanel();
            Action openFirst=null;
            void Refresh(){
                rows.Children.Clear();openFirst=null;
                foreach(var item in index){
                    bool fav=S.Favorites.Contains(item.Item1);
                    string words=item.Item1+" "+item.Item2+" "+Describe(item.Item1);
                    if(onlyFavorites?!fav:query.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Any(x=>words.IndexOf(x,StringComparison.OrdinalIgnoreCase)<0))continue;
                    if(openFirst==null)openFirst=item.Item3;
                    var list=Ui.Grid("*","156,*");
                    var name=Ui.Text(item.Item1,14,Ui.Fg,true);
                    var match=Ui.Text(Describe(item.Item1),13,Ui.Dim);
                    match.TextTrimming=TextTrimming.CharacterEllipsis;
                    list.Put(name);list.Put(match,0,1);
                    var b=Ui.Button(list,item.Item3,true).Name("打开"+item.Item1);b.Height=45;
                    b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                    var mark=Ui.Button(Ui.Glyph(StarPath,17,fav?Ui.Green:Ui.Dim),()=>Favorite(item.Item1),true).Name((fav?"取消收藏":"收藏")+item.Item1);
                    Ui.Tip(mark,fav?"取消收藏":"加入我的收藏");
                    mark.Width=38;mark.Height=34;mark.Padding=new Thickness(2);
                    rows.Children.Add(Ui.Pair(b,mark));
                }
                if(rows.Children.Count==0)rows.Children.Add(Ui.Text(onlyFavorites?"点页面右上角的星标，在这里收藏常用设置。":"没有匹配的设置，试试「滚动」或「颜色」。",13,Ui.Dim,false,true).Gap(6,16,6,16));
            }
            if(!onlyFavorites){
                var input=new TextBox{Text=query,MaxLength=40,Height=39,VerticalContentAlignment=VerticalAlignment.Center};
                input.Name("搜索设置");Ui.Tip(input,"输入功能名称或关键词，按 Enter 打开第一项");
                input.TextChanged+=(s,e)=>{query=input.Text;Refresh();scroll.ScrollToTop();};
                input.KeyDown+=(s,e)=>{if(e.Key==Key.Enter&&!e.IsRepeat){e.Handled=true;openFirst?.Invoke();}};
                input.Loaded+=(s,e)=>{input.Focus();input.SelectAll();};
                var line=Ui.Pair(input,Ui.Button("清空",()=>{input.Clear();input.Focus();},true).Gap(8));
                Add(line.Gap(0,6,0,9));
            }
            Add(rows);Refresh();
        }
    }
}
