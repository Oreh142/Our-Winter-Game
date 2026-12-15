using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        const int Cobalt=0x1560db, SkyBlue=0x249dff, EdgeBlue=0x69d8ff, Navy=0x103169, Glass=0x081420;

        // Octagonal corner bevels and stepped enamel lips, like the train's cab.
        static void VacuumShell(Weave m)
        {
            Vector3 Corner(int i,float inset,float height)
            {
                float x=1.46f-inset,z=1.2f-inset;
                return (i&7) switch
                {
                    0=>V(x,height,z-.2f), 1=>V(x-.2f,height,z),
                    2=>V(-x+.2f,height,z), 3=>V(-x,height,z-.2f),
                    4=>V(-x,height,-z+.2f), 5=>V(-x+.2f,height,-z),
                    6=>V(x-.2f,height,-z), _=>V(x,height,-z+.2f)
                };
            }
            float last=.17f,bottom=1;
            void Course(float height,float inset,int color,byte glow=0)
            {
                for(int i=0;i<8;i++)
                    m.Quad(Corner(i,last,bottom),Corner(i,inset,height),
                        Corner(i+1,inset,height),Corner(i+1,last,bottom),color,glow);
                bottom=height;last=inset;
            }
            Course(1.12f,0,Navy);
            Course(1.29f,0,Cobalt);
            Course(1.33f,.016f,SkyBlue);
            Course(1.38f,.025f,Navy);
            Course(2.32f,.025f,Glass);
            Course(2.36f,0,0x122640);
            Course(2.6f,0,Cobalt);
            Course(2.72f,.08f,SkyBlue);
            Course(2.76f,.18f,EdgeBlue);
            for(int i=0;i<8;i++)m.Face(Up(bottom),Corner(i+1,last,bottom),Corner(i,last,bottom),SkyBlue);
            m.Box(Up(.7f),V(2.2f,.81f,2.29f),Navy);
            m.Box(V(0,.79f,1.16f),V(2.2f,.5f,.12f),Ink);
            m.Box(V(0,.81f,-1.17f),V(2.22f,.41f,.12f),Ink);
            m.Box(V(0,1.85f,-1.2f),V(1.61f,.88f,.12f),Slate);
            for(int i=-3;i<=3;i++)
                m.Box(V(0,1.85f+i*.104f,-1.27f),V(1.49f,.068f,.08f),Glass);
            for(int s=-1;s<=1;s+=2)
            {
                // Lamp recess, bumper, three mudguards and a brass grab rail.
                m.Box(V(s*.835f,.79f,1.24f),V(.41f,.34f,.15f),Slate);
                m.Box(V(s*.835f,.79f,1.33f),V(.29f,.235f,.06f),Wax,244);
                m.Box(V(s*.835f,.79f,-1.25f),V(.37f,.18f,.08f),Vermilion,226);
                m.Box(V(s*1.215f,.94f,0),V(.7f,.145f,2.8f),Cobalt);
                for(int j=-1;j<=1;j++)
                {
                    m.Box(V(s*1.39f,1.035f,j*.92f),V(.39f,.092f,.83f),SkyBlue);
                    m.Box(V(s*1.565f,.962f,j*.92f),V(.055f,.095f,.83f),EdgeBlue);
                }
                m.Rod(V(.67f*s,.57f,1.33f),V(.59f*s,1.22f,1.28f),.046f,.054f,Iron);
                m.Rod(V(1.06f*s,2.8f,-.59f),V(1.06f*s,2.8f,.59f),.055f,.055f,Brass);
                for(int j=-1;j<=1;j+=2)
                    m.Box(V(1.06f*s,2.785f,.54f*j),V(.17f,.13f,.18f),Navy);
                for(int i=0;i<3;i++)
                    m.Box(V((.7f+i*.18f)*s,1.206f,1.21f),V(.082f,.142f,.028f),Lamp,140,0,26*s);

                // Port and starboard cotton emblems on the wraparound black display.
                for(int j=0;j<3;j++)
                {
                    float z=-.71f+.14f*j;
                    m.Box(V(1.448f*s,1.65f+.16f*j,z),V(.04f,.056f,.55f),Pool,170);
                }
                for(int j=-1;j<=1;j++)
                    m.Rod(V(1.43f*s,1.8f,.36f+j*.235f),V(1.47f*s,1.8f,.36f+j*.235f),
                        .16f,.16f,Wax,8,204);
                m.Rod(V(1.43f*s,1.953f,.36f),V(1.47f*s,1.953f,.36f),.22f,.22f,Wax,9,204);
                m.Rod(V(s*.622f,1.85f,1.168f),V(s*.622f,1.85f,1.204f),.447f,.447f,0x203653,16);
                m.Rod(V(s*.622f,1.85f,1.205f),V(s*.622f,1.85f,1.22f),.407f,.407f,Glass,16);
            }
            m.Rim(2.755f,2.84f,.81f,.74f,Navy,14);
            m.Rim(2.84f,2.86f,.65f,.65f,Glass,14);
        }

        static void VacuumWheel(Weave m)
        {
            Vector3 X(float x)=>Vector3.right*x;
            m.Rod(X(-.25f),X(.25f),.429f,.429f,Glass,12);
            for(int j=0;j<12;j++)
            {
                float a=j*Mathf.PI/6;
                var y=V(0,Mathf.Sin(a),Mathf.Cos(a))*.446f;
                m.Rod(y-X(.253f),y+X(.253f),.037f,.037f,Ink,4);
            }
            for(int s=-1;s<=1;s+=2)
            {
                m.Rod(X(.25f*s),X(.277f*s),.31f,.27f,Slate,10);
                m.Rod(X(.277f*s),X(.30f*s),.203f,.19f,Navy,10);
                m.Rod(X(.3f*s),X(.32f*s),.106f,.096f,Ochre);
                m.Box(V(.289f*s,.214f,0),V(.052f,.078f,.067f),Tin);
            }
        }

        static void VacuumNozzle(Weave m)
        {
            Vector3 end=V(0,-.46f,.77f);
            m.Rod(Vector3.zero,end,.283f,.306f,Navy,10);
            for(int i=0;i<6;i++)
                m.Rod(end*(i/7f),end*((i+.58f)/7),.32f,.32f,i==0?Brass:i==5?SkyBlue:Cobalt,10);
            m.Box(end,V(2.81f,.28f,.58f),Cobalt);
            m.Box(end+Up(.158f),V(2.7f,.064f,.55f),SkyBlue);
            m.Box(end+V(0,.054f,.306f),V(2.84f,.07f,.08f),EdgeBlue);
            m.Box(end+V(0,-.133f,.24f),V(2.74f,.204f,.17f),Ink);
            for(int j=-10;j<=10;j++)
                m.Box(end+V(j*.126f,-.17f,.337f),V(.067f,.123f,.036f),j%3==0?Brass:Slate);
            for(int s=-1;s<=1;s+=2)
                m.Box(end+V(s*1.37f,0,0),V(.17f,.36f,.66f),Navy);
        }

        static void VacuumFace(Weave m,int state)
        {
            int color=state==1?0xfffbe4:state==2?Lamp:state==3?0xff6038:Mist;
            for(int s=-1;s<=1;s+=2)
            {
                var center=V(.622f*s,0,0);
                if(state==4)
                {
                    for(int j=-1;j<=1;j+=2)
                        m.Box(center,V(.734f,.116f,.044f),color,247,0,j*45);
                    continue;
                }
                // Cut the illuminated disc with an increasingly angry eyelid.
                Vector3 Eye(int j)
                {
                    float a=j*Mathf.PI/8, x=.34f*Mathf.Cos(a);
                    float y=Mathf.Min(.34f*Mathf.Sin(a),.26f-.086f*state+x*s*(state-1)*.28f);
                    return center+V(x,y,0);
                }
                for(int j=0;j<16;j++)m.Face(center-Up(.13f),Eye(j),Eye(j+1),color,247,true);
            }
        }

        static void VacuumFan(Weave m)
        {
            for(int j=0;j<8;j++)
            {
                float a=j*Mathf.PI/4;
                m.Quad(Turn(a,.2f),Turn(a+.42f,.61f),Turn(a+.86f,.61f),Turn(a+.41f,.2f),Tin,38,true);
            }
            m.Rim(-.012f,.091f,.238f,.202f,Brass,10);
            m.Rim(.091f,.19f,.171f,.15f,Ember,10,230);
        }
    }
}
