using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    /// <summary>Two-metre sky perch or an eleven-metre leviathan. The pivot bisects the fish.</summary>
    public sealed class SkyFish : IDisposable
    {
        readonly SkyMotorParts kit;
        CountryMesh m=>kit.Draw;
        public Transform Root=>kit.Root;
        readonly Transform body, tail, fan, port, starboard, glow;
        internal Transform MountBody=>body;
        internal V HarnessPoint(int section,float angle,float pad)=>Point(section,angle,pad);
        readonly bool big;
        readonly int type, dark, flank, pale, light, accent;
        readonly float offset;
        const int Ink=0x142432;
        const int Sections=12;
        // Profiles run from the mouth to the last vertebra before the articulated tail.
        static readonly float[] z={.984f,.919f,.786f,.54f,.389f,.21f,.008f,-.171f,-.342f,-.528f};
        static readonly float[] width={.042f,.121f,.177f,.228f,.24f,.237f,.211f,.16f,.10f,.059f};
        static readonly float[] depth={.022f,.082f,.151f,.233f,.254f,.27f,.227f,.172f,.109f,.074f};
        static readonly float[] lift={-.039f,-.03f,-.005f,.017f,.021f,.012f,.003f,-.008f,-.021f,-.016f};
        float W(int i)=>width[i]*(big?1.33f:type==2?.86f:1);
        float H(int i)=>depth[i]*(big?1.18f:type==1?.86f:type==2?1.21f:1);
        V Point(int i,float angle,float bias=0)
            =>At((W(i)+bias)*Sin(angle),lift[i]+(H(i)+bias)*Cos(angle),z[i]);

        public SkyFish(Transform parent,bool big,int variant) : this(parent,big,variant,false) {}

        internal SkyFish(Transform parent,bool big,int variant,bool ridden)
        {
            this.big=big;
            type=(int)((uint)variant%3);
            offset=Repeat(variant*2.39996f,2*PI);
            if(big)
            {
                dark=0x283451; flank=0x466074; pale=0xbac6b6;
                light=type==1?0xffcf73:0x93f8eb;
                accent=type==1?0xd7703a:0x4aada5;
            }
            else if(type==0)
            {
                dark=0x354456; flank=0x427c87; pale=0xebe2be; light=0x71fbee; accent=0xf89539;
            }
            else if(type==1)
            {
                dark=0x603643; flank=0xbc5737; pale=0xf6c571; light=0xffec91; accent=0xf58438;
            }
            else
            {
                dark=0x3f3259; flank=0x6c5589; pale=0xcba498; light=0xff9e8b; accent=0x69bbcc;
            }
            kit=new SkyMotorParts(parent,big?"Кит-звездочёт":"Воздушный окунь");
            Hull();
            Face();
            Ridge(ridden);
            body=kit.Part("Чешуя",Root,V.zero);
            body.localScale=V.one*(big?5.5f:1);
            TailStock();
            tail=kit.Part("Стебель хвоста",body,At(0,lift[9],z[9]));
            Caudal();
            fan=kit.Part("Лопасти",tail,At(0,0,-.168f));
            Fin(-1);
            port=kit.Part("Левый плавник",body,At(-W(4)*.88f,-.051f,z[4]));
            Fin(1);
            starboard=kit.Part("Правый плавник",body,At(W(4)*.88f,-.051f,z[4]));
            Beacon();
            glow=kit.Part("Маяк",body,At(0,H(3)+lift[3]-.032f,z[3]));
            Tick(0,false);
        }

        void Hull()
        {
            float step=PI*2/Sections;
            for(int j=0;j<Sections;j++)
            {
                float a=j*step, b=(j+1)*step;
                float up=Cos(a+step*.5f);
                int baseColor=up>.64f?dark:up>-.32f?flank:pale;
                for(int i=0;i<z.Length-1;i++)
                {
                    int color=baseColor;
                    if(i>=3 && up>.15f && up<.69f && ((i+j)%2==0)) color=dark;
                    if(i==1 && up<-.70f) color=accent;
                    m.Face(Point(i,a),Point(i,b),Point(i+1,b),Point(i+1,a),color,Leaf,
                        up<-.33f?.24f:.065f);
                }
                m.Triangle(At(0,lift[0],z[0]),Point(0,b),Point(0,a),Ink);
                m.Triangle(At(0,lift[9],z[9]),Point(9,a),Point(9,b),dark);
            }
            // Traced lateral lines and dotted navigation marks. The glyphs follow individual facets.
            for(int s=-1;s<=1;s+=2)
            {
                // A pilot approaching from above sees the paired luminous shoulder markings.
                // Follow both slopes of each individual hull facet, leaving gaps between scales.
                for(int i=2;i<8;i++)
                {
                    V crest=Point(i,s*.53f,.005f);
                    V low=Point(i,s*1.025f,.005f);
                    V nextCrest=Point(i+1,s*.53f,.005f);
                    V nextLow=Point(i+1,s*1.025f,.005f);
                    V start=V.Lerp(crest,nextCrest,.14f);
                    V tip=V.Lerp(low,nextLow,.73f);
                    V bend=V.Lerp(V.Lerp(crest,nextCrest,.16f),V.Lerp(low,nextLow,.60f),.58f);
                    V outwards=At(s*.002f,.003f,0);
                    V lip=V.back*(i<6?.017f:.012f)+outwards;
                    m.Face(start,bend,bend+lip,start+lip,light,Grain,.91f);
                    m.Triangle(bend,bend+lip,tip,light,Grain,0,.78f);
                    if(big || i%2==1)
                    {
                        V spark=V.Lerp(Point(i,s*.348f,.006f),Point(i+1,s*.348f,.006f),.57f);
                        float span=big?.019f:.014f;
                        m.Face(spark+V.left*span,spark+V.back*span*1.74f,
                            spark+V.right*span,spark+V.forward*span*1.74f,light,Grain,.94f);
                    }
                }
                for(int i=3;i<9;i++)
                {
                    float a=s*(PI*.5f+.136f*Sin(i*1.7f));
                    float b=s*(PI*.5f+.136f*Sin((i+1)*1.7f));
                    V start=Point(i,a,.004f), end=Point(i+1,b,.004f);
                    float span=i==3?.025f:.0125f;
                    m.Face(start+V.up*span,end+V.up*span,end-V.up*span,start-V.up*span,light,Grain,.96f);
                    V diamond=Point(i,s*PI/3,.003f);
                    float r=(big?.028f:.023f)*(1-.052f*(i-3));
                    m.Face(diamond+V.up*r,diamond+V.back*r*1.86f+V.right*(s*.009f),
                        diamond-V.up*r,diamond+V.forward*r*1.86f+V.right*(s*.009f),light,Grain,1);
                    if(big)
                    {
                        for(int j=0;j<3;j++)
                        {
                            float t=(j+1)*.25f;
                            float u=s*(.5f*PI+.28f+.11f*Sin((i+t)*4));
                            V spark=V.Lerp(Point(i,u,.005f),Point(i+1,u,.005f),t);
                            m.Box(spark,V.one*(j==1?.021f:.012f),light,Grain,.92f);
                        }
                    }
                }
                // Ribbed bronze gill covers.
                for(int k=0;k<3;k++)
                {
                    float f=.14f+.18f*k;
                    for(int i=0;i<3;i++)
                    {
                        float a=s*(.96f+i*.37f),b=s*(.96f+(i+1)*.37f);
                        V u=V.Lerp(Point(3,a,.005f),Point(4,a,.005f),f);
                        V v=V.Lerp(Point(3,b,.005f),Point(4,b,.005f),f);
                        m.Face(u,v,v+V.back*.012f,u+V.back*.012f,k==2?accent:dark,Grain,.34f);
                    }
                }
            }
        }

        void Face()
        {
            for(int s=-1;s<=1;s+=2)
            {
                float r=big?.065f:.059f;
                V p=At(s*W(2)*1.045f,.033f,.756f);
                V n=At(.78f*s,.23f,.49f).normalized;
                kit.Round(p-n*.039f,p+n*.012f,r*1.47f,r*1.38f,dark,10,.04f);
                kit.Round(p+n*.012f,p+n*.027f,r*1.27f,r*1.14f,light,10,1);
                kit.Round(p+n*.027f,p+n*.038f,r*.86f,r*.75f,0x121424,9);
                V twinkle=p+n*.046f+At(.005f*s,.015f,.012f);
                m.Box(twinkle,V.one*.022f,0xfffae5,Grain,1);
                m.Beam(p+At(-s*.027f,.076f,.062f),p+At(s*.035f,.082f,-.105f),.023f,dark);
                V lip=At(s*W(1)*.94f,-.069f,.918f);
                m.Beam(At(0,-.047f,1),lip,.016f,Ink);
                m.Beam(lip,At(s*W(2)*.97f,-.075f,.791f),.013f,Ink);
                if(!big && type!=1) continue;
                // Long sense filaments with luminous termini.
                V a=lip;
                for(int i=1;i<=6;i++)
                {
                    float t=i/6f;
                    V b=lip+At(s*(.15f*Sin(t*PI)+.198f*t),-.259f*t-.07f*Sin(t*PI),
                        -t*t*(big?.56f:.32f));
                    m.Beam(a,b,.011f*(1-.41f*t),accent);
                    a=b;
                }
                m.Box(a,V.one*.036f,light,Grain,1);
            }
        }

        void Ridge(bool ridden)
        {
            // Under a saddle the sail folds back behind the girth, clear of the rider.
            int first=ridden?6:3;
            int last=big&&!ridden?7:8;
            for(int i=first;i<last;i++)
            {
                V a=Point(i,0),b=Point(i+1,0);
                float h=big?.161f:type==2?.238f:.145f;
                float crest=i==first?.016f:h*(1-(i-4)*.181f);
                float next=i==last-1?.018f:h*(1-(i-3)*.181f);
                V tip=a+At(0,crest,-crest*.82f);
                V end=b+At(0,next,-next*.82f);
                m.Face(a,tip,end,b,i%2==1?accent:flank,Leaf,.22f);
                m.Face(tip,end,end-V.up*.016f,tip-V.up*.016f,light,Grain,.97f);
                m.Beam(a,tip,.009f,dark);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V a=Point(5,s*2.43f),b=Point(7,s*2.43f);
                V tip=b+At(s*.116f,-.135f,-.106f);
                m.Triangle(a,tip,b,accent,Leaf,0,.29f);
                m.Face(a,tip,tip+V.up*.013f,a+V.up*.015f,light,Grain,.85f);
            }
        }

        void TailStock()
        {
            for(int i=0;i<10;i++)
            {
                float a=i*PI/5,b=(i+1)*PI/5;
                V start=At(W(9)*Sin(a),H(9)*Cos(a),.034f);
                V next=At(W(9)*Sin(b),H(9)*Cos(b),.034f);
                V end=At(.041f*Sin(a),.056f*Cos(a),-.192f);
                V endB=At(.041f*Sin(b),.056f*Cos(b),-.192f);
                m.Face(start,next,endB,end,Cos(a)>.05f?dark:flank,Leaf,.18f);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V a=At(s*W(9)*1.05f,0,.032f);
                V b=At(s*.045f,.016f,-.18f);
                m.Face(a,b,b-V.up*.026f,a-V.up*.026f,light,Grain,.94f);
            }
        }

        void Caudal()
        {
            // The large fish's horizontal flukes heave, the river species' forked tails sweep.
            V span=big?V.right:V.up;
            V thick=big?V.up:V.right;
            for(int s=-1;s<=1;s+=2)
            {
                V tip=span*(s*(big?.374f:.249f))+V.back*.306f;
                V hull=span*(s*.116f)+V.back*.113f;
                V notch=V.back*.141f;
                V edge=span*(s*(big?.287f:.177f))+V.back*.269f;
                V a=V.forward*.026f+span*(s*.032f);
                for(int side=-1;side<=1;side+=2)
                {
                    V b=a+thick*(side*.034f);
                    V c=hull+thick*(side*.022f);
                    m.Triangle(b,c,notch,flank,Leaf,0,.19f);
                    m.Triangle(c,edge,notch,accent,Leaf,0,.26f);
                    m.Triangle(c,tip,edge,dark,Leaf,0,.17f);
                }
                m.Face(a-thick*.034f,hull-thick*.022f,hull+thick*.022f,a+thick*.034f,dark);
                m.Triangle(hull-thick*.022f,tip,hull+thick*.022f,dark);
                m.Face(notch,edge,edge+V.forward*.018f,notch+V.forward*.015f,light,Grain,1);
                m.Face(edge,tip,tip+V.forward*.014f,edge+V.forward*.018f,light,Grain,.94f);
                for(int j=1;j<=3;j++)
                {
                    V q=V.Lerp(notch,edge,j*.24f);
                    m.Beam(hull,q,.008f,flank);
                }
                if(!big) continue;
                // Small comet-like luminous wake broken up into beads behind each fluke.
                for(int j=0;j<6;j++)
                {
                    float t=j/6f;
                    V pin=tip+At(s*t*.088f,.038f*Sin(4*t),-.058f-.414f*t);
                    float h=.018f-.012f*t;
                    m.Face(pin+V.right*h,pin+V.back*h*2,pin-V.right*h,pin+V.forward*h*2,light,Grain,.8f-.52f*t);
                    m.Face(pin+V.up*h,pin+V.back*h*2,pin-V.up*h,pin+V.forward*h*2,light,Grain,.8f-.52f*t);
                }
            }
        }

        void Fin(int s)
        {
            V leading=At(s*(big?.354f:.123f),-.019f,-.058f);
            V tip=At(s*(big?.89f:.271f),big?-.053f:-.076f,big?-.49f:-.27f);
            V trailing=At(s*(big?.38f:.136f),-.015f,big?-.355f:-.24f);
            V rear=At(0,-.041f,-.149f);
            V middle=(trailing+leading)*.5f+V.up*.033f;
            m.Face(V.zero,leading,middle,rear,flank,Leaf,.19f);
            m.Triangle(leading,tip,middle,accent,Leaf,0,.39f);
            m.Face(middle,tip,trailing,rear,flank,Leaf,.22f);
            m.Face(leading,tip,tip+V.forward*.019f,leading+V.forward*.019f,light,Grain,.94f);
            m.Face(tip,trailing,trailing+V.forward*.013f,tip+V.forward*.013f,light,Grain,.82f);
            for(int i=0;i<4;i++)
            {
                V p=V.Lerp(trailing,tip,i*.24f);
                m.Beam(middle,p,.008f,accent);
            }
        }

        void Beacon()
        {
            V tip=At(0,big?.227f:.13f,big?.329f:.175f);
            V corner=At(0,tip.y+.057f,tip.z*.44f);
            m.Beam(V.zero,corner,.013f,dark);
            m.Beam(corner,tip,.011f,accent);
            float r=big?.047f:.036f;
            m.Ring(tip-V.up*r,tip,r*.36f,r,7,light,Grain,false,0,1);
            m.Ring(tip,tip+V.up*r,r,r*.31f,7,light,Grain,true,0,1);
        }

        public void Tick(float time,bool hooked)
        {
            if(!Root) return;
            SkyMotorParts.SyncLight();
            float pace=big?1.86f:3.91f;
            float wave=time*pace+offset;
            float kick=hooked?Sin(time*11.6f+offset):0;
            float pitch=Sin(wave*.75f)*2.5f+kick*6;
            float sway=Sin(wave)*3.8f+kick*8;
            float flex=Sin(wave-.93f)*21+kick*20;
            float twist=Sin(wave-1.63f)*24+kick*17;
            body.localPosition=V.up*(Sin(wave*.71f)*(big?.142f:.043f)+kick*(big?.094f:.029f));
            body.localRotation=Quaternion.Euler(pitch,sway,Sin(wave*.56f)*6+kick*13);
            tail.localRotation=big?Quaternion.Euler(flex*.76f,sway,0):Quaternion.Euler(0,flex,0);
            fan.localRotation=big?Quaternion.Euler(twist*.68f,0,0):Quaternion.Euler(0,twist,0);
            float flap=Cos(wave*1.28f)*17+kick*23;
            port.localRotation=Quaternion.Euler(-pitch,-sway,-flap);
            starboard.localRotation=Quaternion.Euler(-pitch,sway,flap);
            glow.localRotation=Quaternion.Euler(Sin(wave*1.6f)*9,0,kick*22+Sin(wave)*11);
            glow.localScale=V.one*(1+.06f*Sin(3*wave)+(hooked?.37f:0));
        }

        public void Dispose()=>kit.Dispose();
    }
}
