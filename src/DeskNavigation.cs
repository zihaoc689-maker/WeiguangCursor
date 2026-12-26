using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

namespace Glow
{
    internal sealed partial class WindowDesk
    {
        const int PanTab=6,SceneTab=7,FindTab=8;
        const string VersionPage="版本与缓存",ColorsPage="输入配色",ScenePage="日常与场景",HotkeyPage="快捷键",ConfigPage="配置与导出",FilterPage="排除应用";
        const string StarPath="M12 2.5L15 8.7L21.8 9.6L16.9 14.4L18 21L12 17.9L6 21L7.1 14.4L2.2 9.6L9 8.7Z";
        const string SearchPath="M17 10.5A6.5 6.5 0 1 1 4 10.5A6.5 6.5 0 1 1 17 10.5M15.5 15.5L21 21";
        static readonly string[] Titles={"指针外观","移动拖尾","点击光效","光晕与定位","通用设置","版本更新","中键滚动","场景与应用","查找设置"};
        static readonly string[] RouteNames={"外观","拖尾","点击","光晕","通用","更新","中键滚动","场景与应用","查找设置"};
        static readonly string[] Paths={
            "M4 3L20.5 11L13 13.2L10.2 21Z M14 14L19 20",
            "M2.5 16C6.6 16 7 5.5 11.7 5.5C16.2 5.5 15.8 14 19 14 M3 20C9 20 9 12 12 12 M22 14A2.8 2.8 0 1 1 16.4 14A2.8 2.8 0 1 1 22 14Z",
            "M12 2V5M4.9 4.9L7 7M2 12H5M4.9 19.1L7 17M19.1 4.9L17 7 M10 10L21.5 14.5L16.7 16.7L14.5 21.5Z",
            "M21.5 12A9.5 9.5 0 1 1 2.5 12A9.5 9.5 0 1 1 21.5 12 M16 12A4 4 0 1 1 8 12A4 4 0 1 1 16 12",
            "M3 6H6M11 6H21M3 12H13M18 12H21M3 18H8M13 18H21 M11 6A2.5 2.5 0 1 1 6 6A2.5 2.5 0 1 1 11 6 M18 12A2.5 2.5 0 1 1 13 12A2.5 2.5 0 1 1 18 12 M13 18A2.5 2.5 0 1 1 8 18A2.5 2.5 0 1 1 13 18",
            "M3 10A9 9 0 0 1 19.8 7.2L21 10 M21 4V10H15M21 14A9 9 0 0 1 4.2 16.8L3 14M3 20V14H9",
            "M5 9A7 7 0 0 1 19 9V15A7 7 0 0 1 5 15Z M12 6V10",
            PreferencesEditor.Layers,StarPath
        };
        readonly Button[] items=new Button[Titles.Length];
        readonly Button favorite=Ui.Button("",null,true);
        readonly FrameworkElement updateDot=Ui.Dot(7,Ui.Green);
        readonly Button previous=Ui.Button("",null,true);
        string lastView="",searchOrigin="";
        bool returning;
        int panPart;
        UIElement Navigation()
        {
            var rail=Ui.Grid("72,38,*,a","*");
            var brand=Ui.Row(Ui.Logo(),Ui.Text("微光",21,Ui.Fg,true).Gap(10),Ui.Text(Release.Current.ToString(2),12.5,Ui.Dim).Gap(7,4));
            var title=new Grid{Background=Brushes.Transparent};
            title.Put(brand.Gap(10,0,0,0));Ui.Dragger(title,this,true);
            rail.Put(title);
            var find=Ui.Button(Ui.Pair(Ui.Row(Ui.Glyph(SearchPath,16,Ui.Dim),Ui.Text("搜索设置",12.5,Ui.Dim).Gap(7)),Ui.Text("Ctrl F",11.5,Ui.Dim)),()=>OpenDetail(FindPage)).Name("查找设置");
            find.Background=Ui.B(Ui.Card);find.BorderBrush=Ui.B(Ui.Border);find.Padding=new Thickness(11,0,10,0);
            find.HorizontalContentAlignment=HorizontalAlignment.Stretch;find.Height=35;
            rail.Put(find,1);
            Button Item(int i){
                var b=items[i]=Ui.Button("",()=>{if(i==FindTab)OpenDetail(FavoritePage);else Navigate(i);},true);
                b.Name(i==FindTab?"收藏":RouteNames[i]);
                b.Height=42;b.Margin=new Thickness(0,1,0,1);b.Padding=new Thickness(0);
                b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                return b;
            }
            primary.Children.Add(Ui.Text("个性化",12,Ui.Dim).Gap(12,19,0,7));
            foreach(int i in new[]{0,1,2,3,PanTab})primary.Children.Add(Item(i));
            secondary.Children.Add(Ui.Text("管理",12,Ui.Dim).Gap(12,19,0,7));
            foreach(int i in new[]{SceneTab,4,5,FindTab})secondary.Children.Add(Item(i));
            var list=Ui.Col(primary,secondary);
            var holder=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            rail.Put(holder,2);
            sceneTitle.MaxWidth=94;sceneTitle.TextTrimming=TextTrimming.CharacterEllipsis;
            var scene=Ui.Button(Ui.Pair(Ui.Row(Ui.Glyph(PreferencesEditor.Layers,17,Ui.Green),sceneTitle.Gap(10)),Ui.Glyph("M6 9L12 15L18 9",14,Ui.Dim)),
                ()=>OpenPreferences(0),true).Name("场景与偏好");
            scene.HorizontalContentAlignment=HorizontalAlignment.Stretch;scene.Height=36;scene.Padding=new Thickness(9,1,9,1);
            Ui.Tip(scene,"切换或管理当前场景");
            power.Height=32;power.Width=32;power.Padding=new Thickness(3);
            power.Click+=(s,e)=>session.Enable(!session.Enabled);
            if(session.PreviewOnly){power.Content=Ui.Glyph("M2 12Q12 -2 22 12Q12 26 2 12Z M15 12A3 3 0 1 1 9 12A3 3 0 1 1 15 12",17,Ui.Dim);power.IsEnabled=false;power.Name("仅预览");}
            var state=Ui.Pair(Ui.Row(statusDot,State.Gap(8)).Gap(14),power.Gap(0,0,1));
            rail.Put(Ui.Col(Ui.Line().Gap(6,10,6,10),scene,state.Gap(0,1,0,13)),3);
            var bkg=Ui.Box(rail.Gap(13,0,13), "#101216",Ui.Border,0);
            bkg.BorderThickness=new Thickness(0,0,1,0);
            return bkg;
        }
        int lastRail=-1;
        void Highlight(int selected)
        {
            if(lastRail==selected)return;
            lastRail=selected;
            for(int i=0;i<items.Length;i++){
                var b=items[i];bool active=i==selected;
                string text=i==FindTab?"我的收藏":Titles[i];
                var icon=Ui.Glyph(Paths[i],18,active?Ui.Green:Ui.Dim,1.75);
                var content=Ui.Row(icon,Ui.Text(text,14,active?Ui.Green:"#CED8E7",active).Gap(12)).Gap(12);
                var row=new Grid();row.Put(content);
                if(i==UpdateTab){
                    if(updateDot.Parent is Panel old)old.Children.Remove(updateDot);
                    updateDot.HorizontalAlignment=HorizontalAlignment.Right;
                    row.Put(updateDot.Gap(0,0,13));
                }
                b.Content=row;b.Background=active?Ui.B(Ui.Active):Brushes.Transparent;
            }
        }
        UIElement Subnavigation()
        {
            previous.Content=Ui.Glyph("M14.5 5L7.5 12L14.5 19",17,Ui.Dim,2);
            previous.Click+=(s,e)=>ReturnPage();previous.Width=30;previous.Height=30;previous.Padding=new Thickness(2);previous.Name("返回");
            previous.Visibility=Visibility.Collapsed;Ui.Tip(previous,"返回上一页  Esc");
            var tabs=Ui.Row(previous.Gap(-7,0,6),pages);tabs.VerticalAlignment=VerticalAlignment.Stretch;
            favorite.Padding=new Thickness(3);favorite.Width=32;favorite.Height=32;
            favorite.Click+=(s,e)=>Favorite(CurrentKey);
            address.Put(Ui.Line(),1);address.Put(Ui.Pair(tabs,favorite),0,0,2);
            return address;
        }
        void Tab(string label,string name,bool active,Action action)
        {
            var title=Ui.Text(label,13.5,active?Ui.Green:Ui.Dim,active);
            var box=Ui.Grid("*,2","*");box.Put(title.Gap(0,0,0,4));
            box.Put(Ui.Box(null,active?Ui.Green:null,null,1),1);
            var b=Ui.Button(box,action,true).Name(name);
            b.VerticalContentAlignment=VerticalAlignment.Stretch;b.Padding=new Thickness(3,0,3,0);
            b.BorderThickness=new Thickness(0);b.Margin=new Thickness(0,0,19,0);
            pages.Children.Add(b);
        }
        bool VisualPage {get{return tab<=3||tab==PanTab;}}
        string CurrentKey {
            get{
                if(detail==PanPage&&panPart!=0)return panPart==1?"标记外观":"兼容选项";
                if(detail!="")return detail;
                if(tab==1)return new[]{"移动拖尾","自适应拖尾","渐变与流光"}[trailPage];
                if(tab==2)return new[]{"点击光效","左键光效","中键光效","右键光效","按压反馈"}[inkPage];
                return new[]{"外观","","","光晕与定位","通用","版本更新"}[tab];
            }
        }
        void BuildNavigation()
        {
            Highlight(detail==FindPage?-1:tab);
            heading.Text=detail==FindPage||detail==FavoritePage?detail:Titles[tab];
            pages.Children.Clear();
            previous.Visibility=lastView!=""?Visibility.Visible:Visibility.Collapsed;
            bool marked=S.Favorites.Contains(CurrentKey);
            favorite.Visibility=tab==FindTab?Visibility.Collapsed:Visibility.Visible;
            var star=(Viewbox)Ui.Glyph(StarPath,17,marked?Ui.Green:Ui.Dim,1.7);
            if(marked)((System.Windows.Shapes.Path)((Canvas)star.Child).Children[0]).Fill=Ui.B(Ui.Green);
            favorite.Content=star;favorite.Name(marked?"取消收藏":"收藏此页");
            Ui.Tip(favorite,marked?"从我的收藏移除":"将本页加入我的收藏");
            void Detail(string key,string title=null){Tab(title??key,title??key,detail==key,()=>OpenDetail(key));}
            void Home(string label){Tab(label,label,detail=="",()=>Navigate(tab));}
            switch(tab){
                case 0:
                    Home("外形与大小");Detail(ColorsPage);Detail(MixPage);Detail(ThemePage);break;
                case 1:
                    string[] trail={"基础","自适应","渐变与流光"};
                    for(int j=0;j<trail.Length;j++){int n=j;Tab(trail[j],trail[j],detail==""&&trailPage==n,()=>Navigate(1,n));}
                    Detail(StrokePage);break;
                case 2:
                    string[] press={"共用","左键","中键","右键","按压"};
                    for(int j=0;j<press.Length;j++){int n=j;Tab(press[j],j==4?"按压":press[j]+"光效设置",detail==""&&inkPage==n,()=>Navigate(2,n));}
                    Detail(GesturePage);break;
                case 3:Home("光晕与定位");Detail(ShowPage);break;
                case 4:
                    Home("常规");Detail(LayoutPage);Detail(KeyPage);Detail(DisplayPage);Detail(SpeedPage);Detail(ConfigPage);break;
                case 5:Home("检查与下载");Detail(VersionPage);break;
                case PanTab:
                    string[] pans={"滚动方式","标记外观","兼容选项"};
                    for(int j=0;j<3;j++){int n=j;Tab(pans[j],pans[j],panPart==n,()=>{panPart=n;showRoles=false;BuildOptions();UpdateArt();});}
                    break;
                case SceneTab:
                    Detail(ScenePage,"场景预设");Detail(RulesPage);Detail(SmartPage);Detail(FilterPage);Detail(HotkeyPage);break;
                case FindTab:Detail(FindPage,"全部设置");Detail(FavoritePage);break;
            }
            HistoryChanged();
        }
    }
}
