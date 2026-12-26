using System;
using System.Text;

namespace Glow
{
    internal sealed class RoleStyle
    {
        // -1/zero mean "use the scene". A disabled override retains its values.
        public bool Enabled=true;
        public int Family=-1, Pixels, Period, Motion;
        internal RoleStyle Clone(){return (RoleStyle)MemberwiseClone();}
        internal void Normalize()
        {
            Family=Look.Bound(Family,-1,Names.Shape.Length-1);
            Pixels=Pixels<1?0:Look.Bound(Pixels,16,96);
            Period=Period<1?0:Look.Bound(Period,400,2400);
            Motion=Look.Bound(Motion,0,2);
        }
    }

    internal struct CursorSpec
    {
        internal int Family,Size,Period;
        internal bool Animated;
        internal Asset Create(Role role,string color)
        {
            return Codec.Create(Family,Size,color,role,Animated,Period);
        }
        internal void Append(StringBuilder b)
        {
            b.Append('/').Append(Family).Append('.').Append(Size).Append('.').Append(Animated?Period:0);
        }
    }
    internal partial class Look
    {
        public bool Mixed;
        public RoleStyle[] Mix;
        internal static RoleStyle[] CloneMix(RoleStyle[] source)
        {
            if(source==null)return null;
            var copy=new RoleStyle[Roles.SystemRoles.Length];
            for(int j=0;j<Math.Min(copy.Length,source.Length);j++)copy[j]=source[j]?.Clone();
            return copy;
        }
        internal RoleStyle Slot(Role role,bool create=false)
        {
            int i=(int)role;
            if(i<0||i>=Roles.SystemRoles.Length)return null;
            if(Mix==null||Mix.Length<=i){
                if(!create)return null;
                Mix=CloneMix(Mix)??new RoleStyle[Roles.SystemRoles.Length];
            }
            if(Mix[i]==null&&create)Mix[i]=new RoleStyle();
            return Mix[i];
        }
        internal RoleStyle Override(Role role)
        {
            var m=Mixed?Slot(role):null;
            return m!=null&&m.Enabled?m:null;
        }
        internal CursorSpec Resolve(Role role,float zoom=1,bool motion=true)
        {
            var m=Override(role);
            int logical=m!=null&&m.Pixels>0?m.Pixels:Size;
            int cycle=m!=null&&m.Period>0?m.Period:Cycle;
            bool animate=m==null||m.Motion==0?Animations:m.Motion==2;
            return new CursorSpec{
                Family=m!=null&&m.Family>=0?m.Family:Shape,
                Size=Bound((int)Math.Round(logical*(DpiScale?zoom:1)),16,224),
                Animated=motion&&animate&&Roles.Frames(role,true)>1,Period=cycle
            };
        }
        internal string MixKey()
        {
            if(!Mixed||Mix==null)return "";
            var key=new StringBuilder(64);
            for(int i=0;i<Mix.Length;i++){
                var slot=Mix[i];if(slot==null||!slot.Enabled)continue;
                key.Append(':').Append(i);
                Resolve((Role)i).Append(key);
            }
            return key.ToString();
        }
        internal void NormalizeMix()
        {
            if(Mix==null)return;
            if(Mix.Length!=Roles.SystemRoles.Length)Mix=CloneMix(Mix);
            foreach(var s in Mix)s?.Normalize();
        }
    }
}
