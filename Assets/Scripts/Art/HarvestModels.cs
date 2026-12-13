using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        static int CropHue(Tool crop) => crop==Tool.Beet ? Root : crop==Tool.Moon ? Pool : Ochre;

        static void Soil(Weave m,bool wet,Tool crop)
        {
            int dirt=wet?0x382832:0x824736, edge=wet?0x553734:0xa9613e;
            m.Box(Up(.038f),V(1.31f,.105f,1.31f),dirt);
            for(int i=-2;i<=2;i++)
            {
                float x=i*.242f;
                m.Rod(V(x,.06f,-.6f),V(x,.06f,.6f),.118f,.116f,edge,7);
                for(int j=-1;j<=1;j++)
                {
                    float off=Mathf.Sin(55*i+j*13);
                    m.Box(V(x+off*.05f,.168f,j*.386f+off*.08f),V(.065f,.02f,.096f),
                        (i+j)%2==0?dirt:(wet?Slate:Wood),0,off*32);
                }
                if(wet && i!=2)
                    m.Box(V(x+.121f,.116f,0),V(.05f,.009f,1.15f),Enamel,55);
            }
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(V(side*.678f,.095f,0),V(.053f,.14f,1.36f),Wood);
                m.Box(V(0,.082f,side*.678f),V(1.34f,.13f,.055f),Sand);
            }
            var stake=V(-.58f,0,-.56f);
            m.Rod(stake,stake+Up(.45f),.028f,.028f,Wood,4);
            m.Box(stake+Up(.381f),V(.195f,.132f,.025f),Sand);
            m.Box(stake+Up(.38f),V(.147f,.092f,.031f),CropHue(crop),90);
        }

        static void LeafBlade(Weave m,Vector3 p,float angle,float length,float w,int hue,int edge)
        {
            var tip=p+Turn(angle,.76f*length,.51f*length);
            var ridge=p+Turn(angle,.35f*length,.56f*length);
            var side=Turn(angle+Mathf.PI*.5f,w);
            var left=ridge+side-Up(.06f);
            var right=ridge-side-Up(.06f);
            m.Quad(p,left,tip,ridge,hue,0,true);
            m.Quad(p,ridge,tip,right,edge,0,true);
        }

        static void CropModel(Weave m, Tool crop,bool ready)
        {
            var rng=new System.Random(47);
            float R() => (float)rng.NextDouble();
            int count=crop==Tool.Rye?14:5;
            for(int i=0;i<count;i++)
            {
                float a=i*2.4f;
                var p=Turn(a,Mathf.Sqrt((float)i/count)*.517f);
                var t=p+Turn(a,.094f,.63f+.245f*R());
                if(crop==Tool.Rye)
                {
                    m.Rod(p,t,.018f,.012f,ready?Brass:Leaf,3,0,false);
                    LeafBlade(m,p+Up(.17f),a,.29f,.055f,ready?Ochre:Leaf,ready?Brass:Pine);
                    LeafBlade(m,p+Up(.37f),a+3,.32f,.034f,ready?Lamp:Lime,ready?Ochre:Leaf);
                    var spike=Turn(a,.12f,.23f);
                    m.Rod(t,t+spike,.038f,.016f,ready?Ochre:Lime,4,32,false);
                    for(int j=0;j<5;j++)
                    {
                        var s=t+spike*(.15f*j);
                        m.Rod(s,s+Turn(a+(j%2==0?-1.1f:1.1f),.075f,.134f),
                            .029f,0,ready?Lamp:Lime,3,38,false);
                    }
                }
                else if(crop==Tool.Beet)
                {
                    m.Oval(p+Up(.043f),V(.166f,.177f,.166f),ready?Root:Plum,7,4,50);
                    m.Rod(p+Up(.17f),p+Up(.22f),.1f,.061f,ready?0xff7393:Root,7,32);
                    for(int j=0;j<6;j++)
                    {
                        float f=a+1.05f*j;
                        m.Rod(p+Up(.17f),p+Turn(f,.09f,.36f),.026f,.019f,Root,4);
                        LeafBlade(m,p+Turn(f,.079f,.34f),f,.23f+.15f*R(),.089f,j%2==0?Pine:Leaf,j%2==0?Leaf:Lime);
                    }
                }
                else
                {
                    m.Rod(p,t,.027f,.013f,Enamel,5);
                    LeafBlade(m,p+Up(.19f),a,.39f,.082f,Sea,Enamel);
                    LeafBlade(m,p+Up(.35f),a+2.7f,.38f,.066f,Enamel,Pool);
                    m.Oval(t,V(.071f,.102f,.071f),ready?Mist:Enamel,8,5,ready?(byte)255:(byte)42);
                    for(int j=0;j<8;j++)
                    {
                        float f=j*Mathf.PI*.25f;
                        var e=t+Turn(f,.155f,ready?.04f:.19f);
                        var side=Turn(f+1.57f,.074f);
                        m.Quad(t,e+side,e+Turn(f,.048f,.102f),e-side,j%2==0?Mist:Pool,ready?(byte)214:(byte)43,true);
                    }
                    if(ready) m.Oval(t+Up(.234f),V(.032f,.06f,.032f),Mist,5,2,255);
                }
            }
        }

        static void Salvage(Weave m, bool timber, bool spent)
        {
            if(timber)
            {
                for(int j=0;j<7;j++)
                {
                    float a=j*.894f;
                    var v=Turn(a,.26f,.12f);
                    m.Rod(v,Turn(a,.51f,.03f),.116f,.049f,Cord,5);
                }
                m.Rim(-.05f,.26f,.41f,.31f,Cord,9);
                if(spent) { m.Rim(.26f,.267f,.26f,.26f,Wood); return; }
                m.Rim(.21f,.63f,.341f,.296f,Wood,9);
                for(int j=0;j<9;j++)
                {
                    float a=j*.6981f;
                    m.Rod(Turn(a,.32f,.21f),Turn(a,.292f,.57f+.078f*Mathf.Sin(j*5)),.041f,.012f,Cord,4);
                }
                m.Rim(.63f,.64f,.266f,.266f,Sand);
                m.Band(Up(.644f),.18f,.012f,Wood,0,9);
                m.Band(Up(.644f),.09f,.02f,Wood,0,9);
                for(int j=0;j<3;j++)
                {
                    var p=V(.21f,.095f+j*.134f,.34f);
                    m.Rod(p,p+Vector3.right*.58f,.102f,.11f,Wood,7);
                    m.Rod(p+Vector3.right*.58f,p+Vector3.right*.596f,.091f,.09f,Sand);
                }
                m.Box(V(.46f,.27f,.32f),V(.052f,.48f,.26f),Vermilion,55);
                LeafBlade(m,V(-.22f,.41f,0),2.9f,.46f,.089f,Leaf,Lime);
            }
            else
            {
                for(int j=0;j<5;j++)
                    m.Box(Turn(j*1.44f,.25f,.058f+j*.012f),V(.45f,.086f,.21f),j%2==0?Rust:Slate,0,j*29,j*4);
                if(spent) return;
                m.Box(V(-.06f,.35f,0),V(.59f,.5f,.44f),Enamel,0,0,11);
                for(int j=0;j<6;j++)
                    m.Box(V(-.05f-j*.014f,.219f+j*.055f,-.225f),V(.39f,.024f,.034f),Ink,0,0,11);
                m.Rod(V(.34f,.11f,.33f),V(.25f,.76f,.27f),.134f,.124f,Rust,8);
                m.Rod(V(.25f,.72f,.27f),V(.237f,.8f,.264f),.16f,.16f,Iron,8);
                m.Rod(V(.237f,.8f,.264f),V(.236f,.807f,.263f),.094f,.094f,Ink,8);
                m.Box(V(-.28f,.586f,.017f),V(.08f,.66f,.08f),Vermilion,43,0,-26);
                m.Rod(V(-.142f,.88f,.017f),V(-.051f,.99f,.017f),.074f,.054f,Lamp,7,121);
                m.Box(V(.165f,.381f,-.268f),V(.12f,.12f,.052f),Ochre,60);
            }
        }

        static void Machine(Weave m,bool beacon,bool moving)
        {
            if(!moving)
            {
                m.Rim(.013f,.152f,.48f,.441f,Slate,8);
                m.Rim(.15f,.19f,.444f,.42f,Rust,8);
                if(!beacon){
                    // A dark empty barrel, four gauges and a separate rising water surface.
                    m.Rim(.18f,.49f,.313f,.313f,Sea,12);
                    m.Rim(.175f,.217f,.366f,.366f,Brass,12);
                    m.Rim(.474f,.516f,.364f,.364f,Brass,12);
                    for(int i=0;i<4;i++){
                        float a=i*Mathf.PI*.5f;
                        for(int j=0;j<5;j++)
                            m.Box(Turn(a,.356f,.22f+.061f*j),V(.027f,.013f,j%2==0?.133f:.061f),Wax,58,-90*i);
                        m.Rod(Turn(a+.7854f,.343f,.18f),Turn(a+.7854f,.343f,.51f),.026f,.026f,Tin,6);
                    }
                    m.Rod(V(0,.49f,.19f),V(0,.62f,.32f),.074f,.09f,Rust,8);
                    m.Rod(V(0,.62f,.32f),V(0,.65f,.345f),.102f,.102f,Ochre,8);
                }else m.Rim(.176f,.49f,.314f,.299f,Rust,8);
                for(int j=0;j<4;j++)
                {
                    float f=j*1.571f+.785f;
                    m.Rod(Turn(f,.35f,.094f),Turn(f,.188f,.544f),.047f,.035f,Iron,5);
                    if(beacon)m.Box(Turn(f,.277f,.312f),V(.123f,.143f,.123f),Ochre,147);
                }
                m.Rim(.45f,.54f,.32f,.316f,Iron,8);
                m.Rim(.531f,beacon?1.49f:.82f,.11f,.074f,Tin);
                if(beacon)
                {
                    for(int j=0;j<4;j++)
                    {
                        float y=.73f+j*.163f;
                        m.Rim(y,y+.089f,.161f,.154f,Vermilion);
                    }
                    m.Rim(1.43f,1.58f,.18f,.386f,Cord);
                    m.Rim(1.59f,1.95f,.206f,.17f,Ember,10,167);
                    m.Rim(1.94f,2.01f,.354f,.36f,Rust);
                    m.Rim(2,2.19f,.36f,.06f,Slate);
                    m.Rim(2.15f,2.42f,.037f,.012f,Tin,5);
                }
            }
            else if(beacon)
            {
                for(int j=0;j<6;j++)
                    m.Rod(Turn(1.047f*j,.301f,1.555f),Turn(1.047f*j,.271f,1.973f),.027f,.027f,Brass,5);
                m.Rod(V(0,1.756f,0),V(0,1.756f,.36f),.112f,.143f,Lamp,9,255);
                m.Rod(V(0,1.756f,.36f),V(0,1.756f,.391f),.11f,.114f,Wax,9,255);
            }
            else
            {
                m.Rim(.722f,.923f,.144f,.11f,Enamel);
                m.Rim(.909f,.981f,.135f,.064f,Vermilion);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Rod(Up(.84f),V(.33f*s,.56f*s*.16f+.89f,0),.052f,.042f,Brass);
                    m.Box(V(.34f*s,.56f*s*.16f+.89f,0),V(.12f,.091f,.129f),Sea);
                }
            }
        }
    }
}
