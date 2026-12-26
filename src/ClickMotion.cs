using System;

namespace Glow
{
    // A wave has its own smooth attack, travel and release. All waves of
    // one button press finish within the user's single duration setting.
    internal struct ClickMotion
    {
        public float Progress,Travel,Radius,Alpha,Half,Glow;
        public int Index;
        public static float Sat(float x){return x<0?0:x>1?1:x;}
        public static float Ease(float x){x=Sat(x);return x*x*(3-2*x);}
        static float TravelAt(float t,float ramp,int pace)
        {
            // u has zero initial velocity and reaches 1 exactly. The power
            // easing then decelerates continuously to zero at the far rim.
            float u=Sat(t*t*(1+ramp)/(t+ramp));
            double power=pace==1?1.58:pace==2?3.58:2.26;
            return (float)(1-Math.Pow(1-u,power));
        }
        internal static ClickMotion Sample(Options o,float ageMs,int count,int index,float z)
        {
            var m=new ClickMotion{Index=index};
            float step=count<=1?0:count==2?.18f:count==3?.151f:.128f;
            float delay=step*index;
            float span=1-delay-.48f*step*(count-index-1);
            float t=Sat((ageMs/o.ClickMs-delay)/span);
            float attack=Math.Min(.15f,Math.Max(.012f,27f/(o.ClickMs*span)));
            float fade=o.ClickFade*.01f;
            float gain=Ease(t/attack)*(1-Ease(1-(1-t)/fade));
            m.Progress=t;
            m.Travel=TravelAt(t,attack*.64f,o.ClickPace);
            m.Alpha=gain*(o.ClickPower*.01f)*(1-.115f*index);
            m.Half=o.ClickWidth*.05f*z*(1-.46f*Ease(t))*(1-index*.075f);
            m.Glow=o.ClickGlow*z*(.84f+.16f*m.Travel);
            float end=o.ClickRadius*(1-.111f*index);
            float start=Math.Min(end*.22f,1.65f+o.ClickWidth*.045f);
            m.Radius=(start+(end-start)*m.Travel)*z;
            return m;
        }
        public static float Reach(Options o,float z)
        {
            // Includes all glows, small particle radii and subpixel fringes.
            return (o.ClickRadius+o.ClickWidth*.12f+o.ClickGlow+2)*z+3;
        }
    }
}
