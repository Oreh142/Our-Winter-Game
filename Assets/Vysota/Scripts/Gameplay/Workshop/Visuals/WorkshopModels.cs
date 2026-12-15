using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.Dye;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        // Each workshop has its own silhouette, painted stripe and moving tool.
        // The same meshes are reused for ghosts, permanent and field workstations.
        static readonly Vector3[] Pivot={default,V(-.08f,1.01f,-.17f),V(.03f,1.39f,-.09f),V(.15f,1.01f,-.08f)};
        static int BenchTone(int type)=>type==1?Ochre:type==2?Pool:Vermilion;
        static string BenchName(int type) => type switch
        {
            1 => "Carpentry Table", 2 => "Metalworking Table", 3 => "Assembly Table", _ => "Workshop"
        };
        Mesh BenchMesh(int type)=>Shape(760+type,BenchName(type),m=>BenchTop(m,type));
        Puppet MakeTable(Site s)
        {
            var v=Entity(BenchName(s.Table),s.Id,s.Pos,V(1.42f,1.74f,.97f));
            v.resource=SiteKind.Workbench;
            v.hit.isTrigger=false;
            v.born=frame>1?clock:clock-2;
            Footprint(v.root,1.04f);
            v.body=Part("Workbench",v.root,BenchMesh(s.Table));
            v.head=Part("Tool Head",v.body,Shape(770+s.Table,"Mechanism",m=>BenchHead(m,s.Table)),Pivot[s.Table]);
            return v;
        }
        void AnimateTable(Puppet v,Site s)
        {
            float f=Clamp01(s.Cooldown/.82f);
            float age=Clamp01((clock-v.born)/.39f);
            v.body.localScale=V(1,1-Pow(1-age,3)*Cos(age*9),1);
            if(s.Cooldown>v.recovery+.12f&&frame>1)
                effects.Flurry(v.root.position+Pivot[s.Table],s.Table==1?Mote.Dirt:Mote.Spark,6,.8f,1.34f);
            v.recovery=s.Cooldown;
            if(s.Table==1)v.head.localPosition=Pivot[1]+Vector3.right*(f*.26f*Sin(21*f));
            if(s.Table==2)v.head.localPosition=Pivot[2]-Up(f*.245f*Abs(Sin(9*f)));
            if(s.Table==3)v.head.localRotation=Quaternion.Euler(0,clock*25+720*(1-f*f),0);
        }
        public void PreviewTable(int type,Vector3 point,bool valid)
        {
            if(!guide)return;
            if(!guide.gameObject.activeSelf)guide.gameObject.SetActive(true);
            if(pumpGuide.activeSelf)pumpGuide.SetActive(false);
            guide.localPosition=WorldQuery.Snap(point);
            var marks=meshes[valid?260:261];
            if(corners.sharedMesh!=marks)corners.sharedMesh=marks;
            if(!outline.gameObject.activeSelf)outline.gameObject.SetActive(true);
            var model=BenchMesh(type);
            if(outline.sharedMesh!=model)outline.sharedMesh=model;
            var paint=valid?accepted:refused;
            if(outlinePaint.sharedMaterial!=paint)outlinePaint.sharedMaterial=paint;
        }
        static void BenchTop(Weave m,int type)
        {
            int accent=BenchTone(type);
            int baseColor=type==1?Wood:type==2?Sea:Slate;
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*.57f;
                for(int end=-1;end<=1;end+=2)
                {
                    float z=end*.33f;
                    m.Box(V(x,.45f,z),V(.123f,.88f,.125f),baseColor);
                    m.Box(V(x,.058f,z),V(.148f,.107f,.16f),Ink);
                    m.Box(V(x,.741f,z),V(.145f,.089f,.148f),accent);
                    m.Rod(V(x,.737f,z),V(x,.737f,z+.081f*end),.026f,.026f,Tin,6);
                }
                m.Box(V(x,.29f,0),V(.092f,.09f,.72f),baseColor);
                m.Box(V(x,1.325f,.352f),V(.056f,.902f,.05f),baseColor);
            }
            m.Box(Up(.284f),V(1.17f,.084f,.633f),type==1?Wood:Slate);
            m.Box(Up(.84f),V(1.35f,.152f,.881f),baseColor);
            m.Box(Up(.919f),V(1.424f,.08f,.966f),type==1?Sand:Tin);
            m.Box(V(0,.835f,-.448f),V(1.31f,.026f,.019f),accent,70);
            m.Box(V(0,1.719f,.356f),V(1.21f,.139f,.109f),baseColor);
            m.Box(V(0,1.71f,.297f),V(.99f,.042f,.032f),accent,210);
            // Enamel number plate on the canopy, legible from either side.
            m.Box(V(0,1.817f,.349f),V(.35f,.23f,.128f),Ink);
            for(int i=0;i<type;i++)
                m.Box(V((i-(type-1)*.5f)*.082f,1.816f,.349f),V(.048f,.15f,.141f),accent,167);
            if(type==1)
            {
                // Oak shaving bench, lower plank rack, hanging squares and a front vise.
                for(int i=0;i<4;i++)
                {
                    m.Box(V(-.05f,.37f+i*.069f,-.025f),V(1.24f-i*.08f,.061f,.41f),i%2==0?Brass:Sand);
                    m.Box(V(-.12f+i*.076f,1.0f+i*.054f,.179f),V(.88f,.053f,.189f),i%2==0?Wood:Brass);
                    m.Box(V(.42f-i*.289f,1.486f,.322f),V(.036f,.346f,.048f),Tin);
                    m.Box(V(.42f-i*.289f,1.56f,.317f),V(.072f,.142f,.074f),i%2==0?Ember:Wood);
                }
                m.Box(V(-.08f,.976f,-.17f),V(1.165f,.054f,.233f),Wood);
                m.Box(V(.39f,.841f,-.512f),V(.254f,.15f,.097f),Rust);
                m.Rod(V(.39f,.8f,-.55f),V(.39f,.8f,-.682f),.058f,.043f,Slate,8);
                m.Rod(V(.282f,.662f,-.68f),V(.498f,.938f,-.68f),.017f,.017f,Tin);
                for(int j=0;j<8;j++)m.Box(V(-.48f+j*.128f,.968f,-.373f),V(.05f,.022f,.012f),Ochre,0,j*31);
            }
            else if(type==2)
            {
                // Turquoise hydraulic press with a rack of sheet blanks and a pressure dial.
                m.Box(V(0,.509f,-.015f),V(.937f,.378f,.56f),Sea);
                for(int j=0;j<3;j++)
                {
                    m.Box(V(0,.39f+j*.119f,-.318f),V(.842f,.099f,.053f),Enamel);
                    m.Box(V(0,.393f+j*.119f,-.352f),V(.18f,.026f,.032f),Tin);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    m.Rod(V(i*.27f,.98f,.065f),V(i*.27f,1.57f,.065f),.068f,.068f,Tin,9);
                    m.Box(V(i*.27f,1.021f,.065f),V(.165f,.13f,.166f),Sea);
                }
                m.Box(V(.03f,1.546f,-.05f),V(.816f,.186f,.436f),Enamel);
                m.Box(V(.03f,1.547f,-.278f),V(.623f,.084f,.028f),Ink);
                for(int i=-3;i<=3;i++)m.Box(V(.03f+i*.081f,1.547f,-.296f),V(.04f,.081f,.011f),Ochre,45,0,-25);
                m.Rod(V(-.47f,1.48f,-.085f),V(-.47f,1.48f,-.173f),.137f,.137f,Sea,12);
                m.Rod(V(-.47f,1.48f,-.172f),V(-.47f,1.48f,-.18f),.105f,.105f,Wax,12,95);
                m.Rod(V(-.47f,1.48f,-.191f),V(-.426f,1.541f,-.191f),.013f,.009f,Rust,5);
                for(int j=0;j<4;j++)m.Box(V(-.493f,.978f+j*.035f,-.089f),V(.29f,.031f,.358f),j%2==0?Iron:Slate,0,j*4);
                m.Box(V(.06f,1.003f,-.089f),V(.485f,.083f,.34f),Slate);
                m.Rod(V(.422f,1.04f,0),V(.536f,1.355f,-.23f),.02f,.02f,Ink);
                m.Oval(V(.536f,1.355f,-.23f),V(.057f,.057f,.057f),Vermilion);
            }
            else
            {
                // Instrument cart with valve spools, oscilloscope and a turning jig.
                m.Box(V(.06f,.453f,.041f),V(.887f,.241f,.451f),Ink);
                for(int i=0;i<4;i++)
                {
                    float x=-.263f+i*.19f;
                    m.Rod(V(x,.47f,-.178f),V(x,.47f,-.3f),.074f,.074f,i%2==0?Vermilion:Brass,9);
                    m.Rod(V(x,.47f,-.3f),V(x,.47f,-.313f),.046f,.046f,Tin,8);
                }
                m.Box(V(-.403f,1.225f,.08f),V(.455f,.49f,.42f),Ink);
                m.Box(V(-.403f,1.284f,-.139f),V(.369f,.269f,.031f),Sea);
                for(int i=0;i<12;i++)m.Box(V(-.544f+i*.025f,1.276f+Sin(i*.91f)*.068f,-.16f),
                    V(.022f,.052f,.01f),Pool,239);
                for(int i=0;i<4;i++)
                    m.Rod(V(-.532f+i*.085f,1.063f,-.13f),V(-.532f+i*.085f,1.063f,-.181f),
                        .023f,.023f,i==0?Vermilion:Sand,7);
                m.Rod(V(.54f,.961f,.21f),V(.54f,1.51f,.21f),.044f,.044f,Iron);
                m.Rod(V(.54f,1.51f,.21f),V(.13f,1.545f,-.023f),.034f,.034f,Tin);
                m.Rod(V(.13f,1.545f,-.023f),V(.13f,1.43f,-.023f),.05f,.121f,Rust,8);
                m.Rod(V(.13f,1.436f,-.023f),V(.13f,1.425f,-.023f),.103f,.103f,Lamp,8,211);
                m.Rod(V(.15f,.953f,-.08f),V(.15f,1.02f,-.08f),.31f,.31f,Ink,12);
            }
        }
        static void BenchHead(Weave m,int type)
        {
            if(type==1)
            {
                m.Box(Up(.066f),V(.348f,.111f,.146f),Brass);
                m.Box(Up(.017f),V(.386f,.032f,.158f),Slate);
                m.Box(Up(.128f),V(.088f,.129f,.138f),Iron,0,0,24);
                m.Oval(V(.117f,.166f,0),V(.048f,.079f,.058f),Cord);
            }
            if(type==2)
            {
                m.Rod(Up(.185f),Up(-.131f),.076f,.076f,Iron,9);
                m.Box(Up(-.126f),V(.382f,.098f,.254f),Sea);
                m.Box(Up(-.177f),V(.364f,.044f,.249f),Tin);
            }
            if(type==3)
            {
                m.Rim(0,.067f,.278f,.264f,Brass,12);
                for(int j=0;j<8;j++)
                    m.Box(Turn(j*PI/4,.251f,.041f),V(.092f,.064f,.063f),Ochre,0,-j*45);
                m.Rim(.064f,.149f,.155f,.135f,Enamel,10);
                m.Rim(.145f,.228f,.081f,.078f,Tin,8);
                m.Box(Up(.19f),V(.293f,.075f,.079f),Vermilion);
            }
        }
    }
}
