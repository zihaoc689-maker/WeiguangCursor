using System;
using System.Windows;
using System.Windows.Media;

namespace Glow
{
    // B, C and D keep their original normal pointers. All other roles use
    // the same visual language as their own arrow, including the work spinner.
    internal sealed partial class Art
    {
        const int Night=1,Dew=2,Arc=3;
        Brush graphite;
        Brush Graphite {
            get{return graphite??(graphite=Grad(From("#112139"),From("#43526A"),From("#0E192C")));}
        }
        void Gem(double x,double y,double r)
        {
            var gem=new RadialGradientBrush(Mix(c,Colors.White,.56),c){
                GradientOrigin=new Point(.26,.22),RadiusX=.68,RadiusY=.68};
            gem.GradientStops.Add(new GradientStop(c,.66));
            Dot(x,y,r,gem,ink,Math.Max(.87,r*.3));
            Dot(x-r*.29,y-r*.38,r*.206,Brushes.White);
        }
        void GlowLine(string d,double width)
        {
            Line(d,ink,width+2.1);Line(d,accent,width);
        }
        void ThemeText(int theme)
        {
            if(theme==Night){
                OnDark("M8.5 2.6L16 4.28L23.5 2.6L17.73 7.23V24.77L23.5 29.4L16 27.72L8.5 29.4L14.27 24.77V7.23Z",Graphite);
                Shape("M14.28 10.6L17.72 8.57V21.4L14.28 23.43Z",shine);
            }else if(theme==Dew){
                Twin("M10 3.56H22M16 4.72V27.28M10 28.44H22",3.11);
                Gem(16,16,3.67);
            }else{
                Twin("M9.45 2.8Q16 9.07 22.55 2.8M16 6.39V25.61M9.45 29.2Q16 22.93 22.55 29.2",1.74);
                GlowLine("M16 10.62Q11.06 16 16 21.38",1.93);
            }
        }
        void ThemeHand(int theme,double pulse)
        {
            if(theme==Night){
                OnDark("M10.56 18.88V4.2L12.8 2L15.02 4.2V12L19.37 10.7L23.7 13.24L27.81 15.66L27.03 22.51L23.83 29.58H12.01L3.06 17.23L5.39 14.56Z",Graphite);
                Line("M15 11.75V15.16M19.37 11.37V15.74M23.65 13.37V16.89",light,1.02);
                Shape("M9.57 20.75L17.78 23.16L25.24 19.57L21.67 26.5H14.02Z",Tint(.38*pulse),ink,1.08);
                Line("M13.52 23.21L16.92 24.72",light,.63+.55*pulse);
            }else if(theme==Dew){
                White("M10.04 16.52V4.99C10.04 .62 15.5 .62 15.5 4.99V12C16.41 9.52 20.13 9.97 20.13 13V13.46Q23.86 10.92 24.65 15.62C31.6 13.67 29.84 29.23 20.05 29.94Q12.85 30.68 9.5 26.51L3.31 18.76C.49 14.66 5.12 12.45 8.54 15.29Z");
                Line("M15.5 11.6V15M20.12 13V15.47M24.61 15.6V17",B("#3C5069"),1.05);
                Gem(18.44,22.5,3.55+.76*pulse);
            }else{
                Twin("M10.46 17.8V4.84C10.46 1.97 15.08 1.97 15.08 4.84V14.35M15.08 11.85Q18 9.36 19.56 12.87V15.36M19.56 13.38Q22.97 11.27 23.95 14.55V16.89M23.95 15.7C31.12 12.18 27.45 25.02 24.08 28.67M10.46 17.8L6.88 15.29C4.25 13.68 1.64 16.36 3.95 18.61Q9.37 24.65 11.83 28.83",1.82);
                GlowLine("M11.84 28.81Q17.62 23.54 24.13 28.66",2.14+.83*pulse);
            }
        }
        void ThemeMarker(int theme,bool location)
        {
            if(theme==Night){
                if(location){
                    OnDark("M24 14.33L18.46 5.17L24 1.71L29.54 5.17Z",Graphite);
                    Dot(24,6.31,2.11,accent);
                }else{
                    OnDark("M18.15 13.93L20.92 9.65H27.08L29.85 13.93Z",Graphite);
                    Dot(24,5.03,3.27,accent,light,1.09);
                }
            }else if(theme==Dew){
                if(location){White("M24 14.88C20.03 11.09 18.09 8.21 18.76 5.57C19.91 -.77 28.09 -.77 29.24 5.57C29.91 8.21 27.97 11.09 24 14.88Z");Gem(24,6,3.04);}
                else {White("M18.4 14.43C18.28 7.61 29.72 7.61 29.6 14.43Z");Gem(24,5.06,3.41);}
            }else{
                if(location){
                    Twin("M24 14.11Q12.51 2.38 24 2.38Q35.49 2.38 24 14.11Z",1.33);
                    Dot(24,6.62,1.68,accent,ink,.85);
                }else{
                    GlowLine("M18.7 13.67Q24 7.37 29.3 13.67",1.86);
                    Dot(24,5.35,3,null,ink,3.97);Dot(24,5.35,3,null,light,1.58);
                }
            }
        }
        void Orbit(int theme,double x,double y,double size,double phase)
        {
            g.PushTransform(new TranslateTransform(x,y));g.PushTransform(new ScaleTransform(size,size));
            g.PushTransform(new RotateTransform(360*phase));
            if(theme==Night){
                for(int i=0;i<3;i++){
                    const string blade="M-12.47 -5.7Q-3.94 -18.83 8.92 -10.42L3.01 -3.67Q.31 -10.36 -12.47 -5.7Z";
                    OnDark(blade,i==0?shine:Graphite);
                    if(i==0)Line("M-5.53 -9.74L5.42 -10.21",Tint(.72),.73);
                    g.PushTransform(new RotateTransform(120));
                }
                g.Pop();g.Pop();g.Pop();
            }else if(theme==Dew){
                for(int i=0;i<8;i++){
                    double a=i*Math.PI/4;
                    double cx=10.65*Math.Sin(a),cy=-10.65*Math.Cos(a);
                    double r=i==0?3.83:1.9+i*.202;
                    if(i==0)Gem(cx,cy,r);else Dot(cx,cy,r,i>4?Tint(.34+.2*(7-i)):snow,ink,1.27);
                }
            }else{
                Twin("M-11.16 6.45A12.9 12.9 0 0 1 8.11 -10.04M11.16 -6.45A12.9 12.9 0 0 1 -8.11 10.04",1.94);
                GlowLine("M-6.98 .58A7 7 0 1 0 4.96 -4.94",2.73);
                Dot(8.13,-10.04,2.51,accent,ink,1.04);
            }
            g.Pop();g.Pop();g.Pop();
        }
        void ThemeDirection(int theme,Role role,double pulse)
        {
            bool move=role==Role.Move,cross=role==Role.Cross;
            double angle=role==Role.Vertical?90:role==Role.DownRight?45:role==Role.DownLeft?-45:0;
            g.PushTransform(new RotateTransform(angle,16,16));
            if(theme==Night){
                string shaft=cross?"M3.2 16H8.47M23.53 16H28.8M16 3.2V8.47M16 23.53V28.8":
                    move?"M5 16H27M16 5V27":"M5 16H27";
                Line(shaft,ink,4.85);Line(shaft,light,3.65);Line(shaft,Graphite,1.69);
                if(!cross){
                    int n=move?4:2;
                    for(int i=0;i<n;i++){
                        g.PushTransform(new RotateTransform(i*360.0/n,16,16));
                        OnDark(move?"M2 16L9 11.45L7.51 16L9 20.55Z":"M2 16L11.69 9.79L8.48 16L11.69 22.21Z",Graphite);
                        g.Pop();
                    }
                }
                g.PushTransform(new ScaleTransform(move?.84+.27*pulse:1,move?.84+.27*pulse:1,16,16));
                Shape("M11.14 16L16 12.61L20.86 16L16 19.39Z",shine,ink,1.31);g.Pop();
            }else if(theme==Dew){
                Twin(cross?"M3.44 16H7.54M24.46 16H28.56M16 3.44V7.54M16 24.46V28.56":
                     move?"M6 16H26M16 6V26":"M5 16H27",2.68);
                if(!cross){
                    int n=move?4:2;
                    for(int i=0;i<n;i++){
                        g.PushTransform(new RotateTransform(i*360.0/n,16,16));
                        White(move?"M2.22 16Q2.22 15.05 6.51 12.2Q9.63 10.24 9.63 16Q9.63 21.76 6.51 19.8Q2.22 16.95 2.22 16Z":
                            "M1.93 16Q1.93 14.68 7.62 10.42Q11.27 7.78 11.27 16Q11.27 24.22 7.62 21.58Q1.93 17.32 1.93 16Z");
                        g.Pop();
                    }
                }
                Gem(16,16,move?3.22+.86*pulse:3.58);
            }else{
                if(cross){
                    Twin("M2.42 16H8.42M23.58 16H29.58M16 2.42V8.42M16 23.58V29.58",1.62);
                    Dot(16,16,7.89,null,ink,3.84);Dot(16,16,7.89,null,light,1.52);
                    GlowLine("M16 8.11A7.89 7.89 0 0 1 23.89 16M16 23.89A7.89 7.89 0 0 1 8.11 16",1.93);
                }else{
                    int n=move?4:2;
                    for(int i=0;i<n;i++){
                        g.PushTransform(new RotateTransform(i*360.0/n,16,16));
                        Twin(move?"M6.91 12.5L2.58 16L6.91 19.5M2.58 16H8.6":"M8.43 9.16L2.61 16L8.43 22.84M2.61 16H10.04",1.87);
                        g.Pop();
                    }
                    double r=move?3.85+.8*pulse:4.08;
                    Dot(16,16,r,null,ink,4.16);Dot(16,16,r,null,accent,1.96);
                }
            }
            g.Pop();
        }
        void ThemeStop(int theme)
        {
            if(theme==Night){
                OnDark("F0 M10.26 2.34H21.74L29.66 10.26V21.74L21.74 29.66H10.26L2.34 21.74V10.26Z M12 7.05H20L24.95 12V20L20 24.95H12L7.05 20V12Z",Graphite);
                Shape("M5.75 7.74L9.08 6.8L25.73 24.25L22.89 25.21Z",accent,ink,1.19);
            }else if(theme==Dew){
                Dot(16,16,11,null,ink,6.44);Dot(16,16,11,null,snow,3.72);
                GlowLine("M8.16 8.16L23.84 23.84",3.34);
                Gem(8.16,8.16,3.41);
            }else{
                Twin("M6.89 10.08A11 11 0 0 0 21.92 25.11M10.08 6.89A11 11 0 0 1 25.11 21.92",2.1);
                GlowLine("M5.8 5.8L26.2 26.2",2.67);
            }
        }
        void ThemeUp(int theme)
        {
            if(theme==Night){
                OnDark("M16 2L29.17 26.32L20.45 22.44L16 29.79L11.55 22.44L2.83 26.32Z",Graphite);
                Shape("M16 10.53L20.35 21.44L16 26.72L11.65 21.44Z",shine,ink,1.17);
            }else if(theme==Dew){
                White("M16 1.97Q18.35 1.97 26.48 12.91C29.82 17.57 25.37 20.36 20.43 17.85V25.34C20.43 31.89 11.57 31.89 11.57 25.34V17.85C6.63 20.36 2.18 17.57 5.52 12.91Q13.65 1.97 16 1.97Z");
                Gem(16,24.65,2.9);
            }else{
                Twin("M16 2.61L28.52 26.66Q16 20.1 3.48 26.66Z",2.09);
                GlowLine("M10.65 28.79Q16 25.43 21.35 28.79",2.06);
            }
        }
        void ThemePen(int theme)
        {
            if(theme==Night){
                OnDark("M2.71 29.29L7.17 17.08L22.59 1.97L30.03 9.41L14.92 24.83Z",Graphite);
                Shape("M6.51 25.49L21.72 7.12L24.88 10.28Z",shine,ink,.77);
            }else if(theme==Dew){
                White("M2.46 29.54L6.14 18.73L21.18 3.69C26.11 -1.24 33.24 5.89 28.31 10.82L13.27 25.86Z");
                Gem(24.14,7.86,3.46);
                Line("M6.49 18.73L13.17 25.51",ink,1.5);
            }else{
                Twin("M2.71 29.29L6.13 19.68L23.41 2.4L29.6 8.59L12.32 25.87Z",1.72);
                GlowLine("M10.12 21.88L21.22 10.78",2.18);
            }
        }
        void ThemeHelp(int theme,double pulse)
        {
            g.PushTransform(new ScaleTransform(.79,.79,2,2));Arrow(theme);g.Pop();
            double k=.93+.07*pulse;
            g.PushTransform(new ScaleTransform(k,k,23.5,23.4));
            Brush mark=c.R*.3+c.G*.58+c.B*.12>133?ink:light;
            switch(theme){
                case Night:
                    OnDark("M17.3 19.5L23.45 15.69L29.78 19.5V26.7L23.45 30.34L17.3 26.7Z",Graphite);
                    mark=accent;
                    break;
                case Dew:
                    Gem(23.51,23.23,7.25);break;
                case Arc:
                    Dot(23.5,23.22,6.54,ink,ink,3.49);
                    Dot(23.5,23.22,6.54,null,light,1.57);
                    mark=accent;break;
                case Kite:
                    Shape("M23.5 14.88L31.13 23.26L23.5 31L15.72 23.26Z",accent,ink,1.49);break;
                case Nib:
                    OnDark("M20.1 16.65H26.7L30.06 20.03V26.42L26.7 29.78H20.1L16.8 26.42V20.03Z",accent);break;
                case Pixel:
                    Block(15,15,16,16,ink);Block(17,17,12,12,accent);
                    Shape("M20 19H26V24H24V25H22V22H24V21H22V22H20Z",mark);
                    Block(22,26,2,2,mark);g.Pop();return;
                default:
                    Shape("M16.34 16.02Q31.55 14.36 30.23 24.18Q29.13 31.63 21.66 29.52Q15 27.86 16.34 16.02Z",accent,ink,1.4);break;
            }
            const string hook="M21.19 21.17C21.34 18.14 26.08 18.41 25.91 21.36C25.65 23.44 23.55 22.67 23.5 24.5";
            if(theme==Arc||theme==Night){
                // White keeps the question mark readable even with a black state colour.
                Line(hook,light,1.91);Dot(23.5,26.89,1.28,accent,light,.64);
                Line("M20.49 17.67L23.47 16.56L26.51 17.67",accent,1.26);
            }else{Line(hook,mark,1.86);Dot(23.5,26.92,1.03,mark);}
            g.Pop();
        }
        bool ThemeRole(int theme,Role role,double phase,double pulse)
        {
            switch(role){
                case Role.Help:ThemeHelp(theme,pulse);break;
                case Role.Text:ThemeText(theme);break;
                case Role.Link:ThemeHand(theme,pulse);break;
                case Role.Pin:case Role.Person:
                    ThemeHand(theme,0);ThemeMarker(theme,role==Role.Pin);break;
                case Role.Busy:Orbit(theme,16,16,1,phase);break;
                case Role.Work:
                    g.PushTransform(new ScaleTransform(.78,.78,2,2));Arrow(theme);g.Pop();
                    Dot(24,24,7.04,ink);Orbit(theme,24,24,.47,phase);break;
                case Role.Cross:case Role.Move:case Role.Horizontal:case Role.Vertical:case Role.DownRight:case Role.DownLeft:
                    ThemeDirection(theme,role,pulse);break;
                case Role.No:ThemeStop(theme);break;
                case Role.Up:ThemeUp(theme);break;
                case Role.Pen:ThemePen(theme);break;
                default:return false;
            }
            return true;
        }
    }
}
