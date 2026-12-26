using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Glow
{
    internal static partial class Ui
    {
        internal static bool Light {get;private set;}
        // The preview, cursor art and user colors bypass this UI palette.
        static readonly Dictionary<string,string> dayMap=BuildColors(true),nightMap=BuildColors(false);
        static Dictionary<string,string> BuildColors(bool day)
        {
            var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            void Use(string light,string dark,string keys){foreach(string k in keys.Split(' '))result["#"+k]="#"+(day?light:dark);}
            Use("F6F7F9","15171B","0B111B");
            Use("EDF0F4","101216","101216");
            Use("FFFFFF","1E2127","141D2B");
            Use("FFFFFF","181B20","0C1420 111A28 101A28 111B29 121E2D");
            Use("EFF2F5","15181D","0C1421 162131 182332 131C2A");
            Use("F0F3F6","282B32","1F2A3A 202D40 223044 1E2D3E");
            Use("DDF3ED","193730","173534 193535 13262D");
            Use("FFFFFF","343941","2A394E");
            Use("DFE4E9","2C3037","293546 293A4C 364357 243246 2F3E51 263344");
            Use("D9DFE6","373C45","304055 304158 34465C 35475B 344358");
            Use("BCC6D0","494F59","39485E 46546B 475D79");
            Use("85CEBA","38695E","356D68 49B79F");
            Use("171D26","F3F5F8","ECF2FA F0F4FA E6ECF5 E4EBF6 E8FDF8 EDF6FF F5F8FF");
            Use("303945","DDE1E7","DDE6F2 DFE9F4 DAE6F5 CED8E7 B7D5FF 9CE7DE AECFCA B8CBDB A8BCD3 B6C4D8 C1CFE2");
            Use("626D7B","A0A9B7","98A9BF B4C3D8 A6B9CF A8BCD5 AABBD0");
            Use("00765F","64DDBD","50E3C0 35E4C3 41AEAF 45DAB9 52DEBD 5EF1C9 65E5C9");
            Use("07836B","51C9AA","4EE0BD");
            Use("FFFFFF","102622","102523 092421 092522");
            Use("FFFFFF","F7FAFC","D5DFED");
            Use("A43C23","FFAB94","FF9B87 FFAB94 FFBAA8");
            Use("0E153048","10E6F2FF","14E2F5FF");
            Use("263A5664","45FFFFFF","45FFFFFF 44FFFFFF");
            return result;
        }
        internal static string Tone(string hex)
        {
            string value;
            return hex!=null&&(Light?dayMap:nightMap).TryGetValue(hex,out value)?value:hex;
        }
        internal static bool WantsLight(int mode)
        {
            if(mode!=2)return mode==1;
            try{
                using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    return Convert.ToInt32(k?.GetValue("AppsUseLightTheme",1))!=0;
            }catch{return false;}
        }
        internal static bool ApplyPalette(int mode)
        {
            bool light=WantsLight(mode);if(light==Light)return false;
            Light=light;brushes.Clear();
            var app=Application.Current;
            if(app!=null){
                var dict=app.Resources.MergedDictionaries;
                if(dict.Count==0)dict.Add(Theme());else dict[0]=Theme();
            }
            return true;
        }
        internal static SolidColorBrush Raw(string hex)
        {
            if(hex==null)return null;
            var b=new SolidColorBrush(Color(hex));b.Freeze();return b;
        }
    }
    internal sealed partial class Session
    {
        bool switchingPalette;
        internal void RequestPalette()
        {
            if(switchingPalette||Ui.WantsLight(S.DeskTheme)==Ui.Light)return;
            switchingPalette=true;
            dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                switchingPalette=false;if(Closing||Desk?.DialogOpen==true)return;
                if(!Ui.ApplyPalette(S.DeskTheme)||Desk==null)return;
                var old=Desk;
                Desk=old.Recreate();
            }));
        }
    }
    internal sealed partial class WindowDesk
    {
        bool switching;
        internal bool DialogOpen {get{return !IsEnabled||rollbackFetch!=null;}}
        internal WindowDesk Recreate()
        {
            var fresh=new WindowDesk(session);
            fresh.WindowStartupLocation=WindowStartupLocation.Manual;
            fresh.Left=Left;fresh.Top=Top;fresh.Height=Height;fresh.Width=Width;
            fresh.WindowState=WindowState;
            fresh.tab=tab;fresh.chosenRole=chosenRole;fresh.testing=testing;
            fresh.inkPage=inkPage;fresh.trailPage=trailPage;fresh.detail=detail;
            fresh.previewMode.Select(testing);fresh.gesture=gesture;fresh.query=query;
            fresh.panPart=panPart;fresh.expanded=expanded;fresh.showRoles=showRoles;fresh.lastView=lastView;fresh.searchOrigin=searchOrigin;
            fresh.background=background;fresh.backdrop.Select(background);
            fresh.BuildOptions();fresh.UpdateArt();
            if(IsVisible){
                fresh.Show();
                fresh.scroll.ScrollToVerticalOffset(scroll.VerticalOffset);
            }
            switching=true;Close();return fresh;
        }
    }
}
