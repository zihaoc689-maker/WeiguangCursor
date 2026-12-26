using System;
using System.Windows;
using System.Windows.Media;

namespace Glow
{
    // The new families share the 32-unit grid, cursor hotspots and ANI timings
    // with A–D. Keep the state colour in the silhouette, never in an extra badge.
    internal sealed partial class Art
    {
        const int Kite=4,Nib=5,Pixel=6,Leaf=7;
        Brush Tint(double k){return new SolidColorBrush(Mix(c,Colors.White,k));}
        void OnDark(string shape,Brush fill)
        {
            Shape(shape,fill,ink,2.95);
            Line(shape,light,1.3);
        }
        void Block(double x,double y,double w,double h,Brush fill)
        {
            g.DrawRectangle(fill,null,new Rect(x,y,w,h));
        }
        void EditionArrow(int type)
        {
            switch(type){
                case Kite:
                    // Three folded planes meet exactly at the tip.
                    const string paper="M2 2L30 13.35L17.6 17.55L13 30Z";
                    White(paper);
                    Shape("M2 2L17.6 17.55L13 30Z",Grad(Mix(c,Colors.White,.47),c,Mix(c,From("#101B2F"),.15)),ink,1.38);
                    Shape("M2 2L23.25 15.6L17.6 17.55Z",B("#99ABC3"),ink,1.09);
                    Line("M4.93 3.98L26.65 13.03",Brushes.White,.75);
                    if(!small)Line("M5.08 6.6L13 26.55",Tint(.68),.7);
                    break;
                case Nib:
                    var graphite=Grad(From("#10192C"),From("#283750"),From("#101A2B"));
                    OnDark("M2 2L19 5.65L25.3 15.3L15.3 25.3L5.65 19Z",graphite);
                    Line("M2.55 2.55L12.95 12.95",light,small?1.24:1.04);
                    Dot(13.25,13.25,small?3.27:2.83,accent,light,1.08);
                    OnDark("M13.82 25.18L25.18 13.82Q26.02 12.98 26.8 13.76L29.55 16.5Q30.29 17.24 29.5 18.05L18.05 29.5Q17.24 30.29 16.5 29.55L13.76 26.8Q12.98 26.02 13.82 25.18Z",shine);
                    break;
                case Pixel:
                    // Orthogonal steps align to the physical grid at 16 and 32 px.
                    Shape("M2 2H6V4H8V6H10V8H12V10H14V12H16V14H18V16H20V18H22V22H16V24H18V28H20V30H12V28H10V24H8V26H6V28H2Z",ink);
                    Shape("M4 4H6V6H8V8H10V10H12V12H14V14H16V16H18V18H20V20H12V22H8V24H6V26H4Z",light);
                    Shape("M10 20H14V24H16V28H12V24H10Z",accent);
                    Block(10,20,2,2,Tint(.42));
                    break;
                default:
                    const string blade="M2 2C14.3 3.45 29.75 5.95 27.2 21.15C26.9 23.16 25.58 24.39 24.34 24.73C16.06 31.25 3.46 25.67 2 2Z";
                    White(blade);
                    Shape("M5.19 6.53C12.16 12.75 20.77 13.43 24.34 24.73C15.22 31.19 5.41 22.11 5.19 6.53Z",shine,ink,1.38);
                    Line("M11.55 14.7Q18.95 22.72 28.99 29",ink,small?3.08:2.7);
                    Line("M12.13 15.45Q19.49 22.83 28.99 29",light,small?1.32:1.13);
                    Line("M7.15 4.15Q20.92 6.32 23.92 12.41",Brushes.White,1);
                    break;
            }
        }

        void EditionText(int type)
        {
            switch(type){
                case Kite:
                    Twin("M10 2.75L16 5.45L22 2.75M16 5.45V26.55M10 29.25L16 26.55L22 29.25",1.67);
                    Shape("M16 10L19.1 16L16 22L12.9 16Z",shine,ink,1.32);
                    break;
                case Nib:
                    OnDark("M10 3H22V5H18V27H22V29H10V27H14V5H10Z",ink);
                    Line("M16 10.3V21.7",accent,2.83);break;
                case Pixel:
                    Block(9,1,14,5,ink);Block(9,26,14,5,ink);Block(13,5,6,22,ink);
                    Block(10.5,2.5,11,2,light);Block(10.5,27.5,11,2,light);
                    Block(15,4,2,24,light);Block(14,11,4,10,accent);break;
                default:
                    Twin("M10 3Q16 2.85 16 7.08V24.92Q16 29.15 10 29M16 7.08Q16 2.85 22 3M16 24.92Q16 29.15 22 29",1.88);
                    Dot(16,16,2.97,shine,ink,1.27);break;
            }
        }

        void EditionHand(int type,double pulse)
        {
            var colour=Tint(.37*pulse);
            if(type==Pixel){
                Shape("M10 2H16V10H20V12H24V14H28V24H26V28H24V30H10V26H8V24H6V22H4V18H2V14H8V16H10Z",ink);
                Shape("M12 4H14V17H16V12H18V18H20V14H22V19H24V16H26V23H24V25H12V24H10V22H8V20H6V18H4V16H7V18H9V20H12Z",light);
                Block(12,25,11,3.4,colour);Block(14+2*pulse,25,2,3.4,ink);return;
            }
            const string palm="M10.38 17.48V4.65C10.38 .92 15.21 .91 15.21 4.65V12.37C15.21 9.92 19.58 10.08 19.58 12.58V13.78C19.58 11.56 23.86 11.68 23.86 14.12V15.87C24.52 13.88 28.01 14.52 28.01 17.29V20.63Q28.01 25.6 23.93 29.1Q17.4 31.06 11.6 29.11C7.8 25.73 6.15 20.76 3.72 18.24C1 15.43 3.61 12.41 6.38 14.54Z";
            const string fingers="M15.21 11.52V15.49M19.58 13.21V16.17M23.86 15.48V17.22";
            if(type==Nib){
                OnDark(palm,B("#18263B"));Line(fingers,light,1.04);
                Line("M12.47 25.3L24.22 22.69",colour,3.16+.88*pulse);
            }else{
                White(palm);Line(fingers,B("#3A4659"),1.14);
                if(type==Kite){
                    Shape("M9.68 24.65L17.42 26.65L25.69 23.41L24.76 29.69H11.46Z",colour,ink,1.37);
                    Line("M17.38 26.64L19.2 29.05",edge,.92+.77*pulse);
                }else{
                    Shape("M12.05 25.28Q13.69 18.25 23.44 19.38Q22.05 28.59 12.05 25.28Z",colour,ink,1.26);
                    Line("M12.47 25.15L18.7 22.48",light,1.09+.82*pulse);
                }
            }
        }
        void Wheel(int type,double x,double y,double scale,double phase)
        {
            g.PushTransform(new TranslateTransform(x,y));
            g.PushTransform(new ScaleTransform(scale,scale));
            if(type==Pixel){
                int[] xs={0,8,11,8,0,-8,-11,-8},ys={-11,-8,0,8,11,8,0,-8};
                for(int i=0;i<8;i++){
                    double k=(phase*8-i+8)%8;
                    double l=k>.8?Math.Max(.06,1-(k-.8)/3.65):.08+.92*k/.8;
                    Block(xs[i]-3.54,ys[i]-3.54,7.08,7.08,ink);
                    Block(xs[i]-2.35,ys[i]-2.35,4.7,4.7,Tint(1-l));
                }
            }else if(type==Nib){
                Dot(0,0,10.85,null,ink,7.36);
                Dot(0,0,10.85,null,light,5.97);
                Dot(0,0,10.85,null,B("#17243A"),3.94);
                g.PushTransform(new RotateTransform(phase*360));
                Line("M-10.85 0A10.85 10.85 0 0 1 5.43 -9.4",accent,4.28);
                Dot(6.37,-8.74,2.32,light,ink,1.03);
                g.Pop();
            }else{
                g.PushTransform(new RotateTransform(phase*360));
                int n=type==Kite?4:6;
                for(int i=0;i<n;i++){
                    var fill=i==0?shine:i==1?Tint(.5):snow;
                    if(type==Kite)Shape("M.05 -3.17L-8.02 -11.48L1.04 -13.9L6.39 -8.54Z",fill,ink,1.58);
                    else Shape("M-.14 -3.37C-6.3 -7.14 -4.17 -13.03 1.03 -14.03C4.96 -9.86 3.62 -5.22 -.14 -3.37Z",fill,ink,1.46);
                    g.PushTransform(new RotateTransform(360.0/n));
                }
                for(int i=0;i<n;i++)g.Pop();
                g.Pop();
            }
            g.Pop();g.Pop();
        }
        // Caps, crosshairs and centres carry the same family details as the arrow.
        void Emblem(int type,double size)
        {
            g.PushTransform(new TranslateTransform(16,16));
            g.PushTransform(new ScaleTransform(size,size));
            if(type==Pixel){
                Block(-4,-4,8,8,ink);Block(-2.5,-2.5,5,5,accent);
            }else if(type==Kite){
                Shape("M0 -4.72L4.72 0L0 4.72L-4.72 0Z",shine,ink,1.4);
            }else if(type==Nib){
                Dot(0,0,3.4,accent,ink,2.6);Dot(0,0,3.4,null,light,1.17);
            }else Dot(0,0,3.4,shine,ink,1.56);
            g.Pop();g.Pop();
        }
        void Arm(int type,double angle,bool compact=false)
        {
            g.PushTransform(new RotateTransform(angle,16,16));
            if(compact)g.PushTransform(new ScaleTransform(.76,.72,2,16));
            if(type==Kite){
                Shape("M2 16L10 9.94L8.31 16L10 22.06Z",snow,ink,1.62);
                Line("M3.6 16H7.88",B("#61778F"),.84);
            }else if(type==Nib){
                OnDark("M2.66 16L8.41 10.32L9.71 11.87L5.67 16L9.71 20.13L8.41 21.68Z",ink);
            }else if(type==Pixel){
                Shape("M1 14H3V12H5V10H7V8H11V13H9V15H8V17H9V19H11V24H7V22H5V20H3V18H1Z",ink);
                Shape("M3 15H5V13H7V11H9V13H7V15H6V17H7V19H9V21H7V19H5V17H3Z",light);
            }else Twin("M8.6 10.98Q6.96 14.18 2.92 16Q6.96 17.82 8.6 21.02",2.36);
            if(compact)g.Pop();
            g.Pop();
        }
        void PixelCorner()
        {
            Block(3,3,13,6,ink);Block(3,3,6,13,ink);
            Block(5,5,9,2,light);Block(5,5,2,9,light);
            Block(7,7,2,2,light);
        }
        void EditionDirection(int type,Role role,double pulse)
        {
            bool move=role==Role.Move,cross=role==Role.Cross;
            double angle=role==Role.Vertical?90:role==Role.DownRight?45:role==Role.DownLeft?-45:0;
            if(type==Pixel&&(role==Role.DownRight||role==Role.DownLeft)){
                // Rotating a staircase by 45 degrees makes a checkerboard.
                // Draw both diagonal corners on the pixel grid instead.
                if(angle<0)g.PushTransform(new ScaleTransform(-1,1,16,16));
                for(int i=6;i<=24;i+=2)Block(i-2,i-2,6,6,ink);
                for(int i=6;i<=24;i+=2)Block(i,i,3,3,light);
                PixelCorner();g.PushTransform(new RotateTransform(180,16,16));
                PixelCorner();g.Pop();
                Emblem(Pixel,1);
                if(angle<0)g.Pop();
                return;
            }
            g.PushTransform(new RotateTransform(angle,16,16));
            string shaft=cross?"M3 16H9M23 16H29M16 3V9M16 23V29":
                move?"M5 16H27M16 5V27":"M4 16H28";
            if(type==Nib){Line(shaft,ink,5.8);Line(shaft,light,4.38);Line(shaft,ink,2);}
            else if(type==Pixel){
                foreach(int a in new[]{0,90}){
                    if(a==90&&!move&&!cross)break;
                    g.PushTransform(new RotateTransform(a,16,16));
                    if(cross){
                        Block(1,13,9,6,ink);Block(22,13,9,6,ink);
                        Block(3,15,6,2,light);Block(23,15,6,2,light);
                    }else{Block(4,13,24,6,ink);Block(4,15,24,2,light);}
                    g.Pop();
                }
            }else Twin(shaft,1.95);
            if(!cross){
                Arm(type,0,move);Arm(type,180,move);
                if(move){Arm(type,90,true);Arm(type,270,true);}
            }
            Emblem(type,move?.78+.28*pulse:cross?.79:.84);
            g.Pop();
        }
        void EditionUp(int type)
        {
            switch(type){
                case Kite:
                    White("M16 2L28 23L19 19L16 30L13 19L4 23Z");
                    Shape("M16 2L19 19L16 30L13 19Z",shine,ink,1.16);break;
                case Nib:
                    OnDark("M16 2L25 14L19 22H13L7 14Z",ink);
                    Line("M16 3V14",light,1.41);Dot(16,14,2.72,accent,light,1);
                    OnDark("M10 23H22V29H10Z",shine);break;
                case Pixel:
                    Shape("M14 2H18V5H21V8H24V11H27V14H30V19H21V30H11V19H2V14H5V11H8V8H11V5H14Z",ink);
                    Shape("M15 4H17V7H19V10H22V13H25V16H27V17H19V28H13V17H5V16H7V13H10V10H13V7H15Z",light);
                    Block(14,16,4,12,accent);break;
                default:
                    White("M16 2Q34 21 16 26Q-2 21 16 2Z");
                    Shape("M16 6V26Q.84 21 16 6Z",shine,ink,1.32);
                    Twin("M16 15V29",1.32);break;
            }
        }
        bool EditionRole(int type,Role role,double phase,double pulse)
        {
            switch(role){
                case Role.Help:ThemeHelp(type,pulse);break;
                case Role.Text:EditionText(type);break;
                case Role.Link:EditionHand(type,pulse);break;
                case Role.Work:
                    g.PushTransform(new ScaleTransform(.79,.79,2,2));EditionArrow(type);g.Pop();
                    Dot(24,24,7.1,ink);
                    Wheel(type,24,24,.47,phase);break;
                case Role.Busy:Wheel(type,16,16,1,phase);break;
                case Role.Pin:case Role.Person:
                    EditionHand(type,0);
                    if(role==Role.Pin){
                        Shape("M24 15C22.8 13.3 18.5 9 18.5 6A5.5 5.5 0 1 1 29.5 6C29.5 9 25.4 13.3 24 15Z",accent,ink,1.14);
                        Dot(24,6,1.8,light);
                    }else{
                        Dot(24,4.7,3.24,accent,ink,1.15);
                        Shape("M18.5 14C18.5 6.5 29.5 6.5 29.5 14Z",accent,ink,1.15);
                    }
                    break;
                case Role.Move:case Role.Cross:case Role.Horizontal:case Role.Vertical:case Role.DownLeft:case Role.DownRight:
                    EditionDirection(type,role,pulse);break;
                case Role.Up:EditionUp(type);break;
                case Role.No:
                    if(type==Pixel){
                        Shape("F0 M10 2H22V5H27V10H30V22H27V27H22V30H10V27H5V22H2V10H5V5H10Z M12 9H20V12H23V20H20V23H12V20H9V12H12Z",ink);
                        Shape("F0 M10 4H22V7H25V10H28V22H25V25H22V28H10V25H7V22H4V10H7V7H10Z M11 7H21V10H25V22H21V25H11V22H7V10H11Z",accent);
                        for(int i=8;i<=20;i+=3)Block(i-1,i-1,7,7,ink);
                        for(int i=8;i<=20;i+=3)Block(i,i,5,5,accent);
                    }else{
                        Dot(16,16,11.2,null,ink,6.16);
                        Dot(16,16,11.2,null,light,4.59);
                        Line("M8.1 8.1L23.9 23.9",ink,5.87);
                        if(type==Nib)Dot(16,16,11.2,null,ink,2.96);
                        if(type==Kite)Dot(16,16,11.2,null,accent,2.96);
                        Line("M8.1 8.1L23.9 23.9",shine,type==Leaf?3.61:3.06);
                    }
                    break;
                case Role.Pen:
                    if(type==Nib){
                        g.PushTransform(new RotateTransform(-90,16,16));
                        g.PushTransform(new ScaleTransform(.95,.95,16,16));
                        EditionArrow(type);g.Pop();g.Pop();
                    }else if(type==Pixel){
                        Shape("M2 30V21H5V18H8V15H11V12H14V9H17V6H20V3H23V1H26V4H29V7H31V10H28V13H25V16H22V19H19V22H16V25H13V28H10V30Z",ink);
                        Line("M5.5 26.5L22 10",light,4.49);Line("M9 23L24.2 7.8",accent,2.49);
                    }else{
                        White(type==Kite?"M2.6 29.4L9.1 14.16L24 1.7L30 7.7L17.67 22.87Z":"M2.68 29.32Q7.44 3.55 29.28 2.72Q28.35 24.8 2.68 29.32Z");
                        Line("M6.72 25.28L23.25 8.75",ink,4.1);
                        Line("M6.72 25.28L23.25 8.75",shine,2.54);
                    }
                    break;
                // The normal selection role goes through Arrow.
                default:return false;
            }
            return true;
        }
    }
}
