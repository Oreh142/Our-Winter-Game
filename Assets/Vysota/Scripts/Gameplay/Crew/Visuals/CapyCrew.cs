using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.Dye;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        CapyCrew capyCrew;
        void DrawCapybaras(WorldState world,Worker viewer)
        {
            if(viewer==null||!CapyVisits.Visiting(world))
            {
                capyCrew?.Hide();
                return;
            }
            capyCrew??=new CapyCrew(this);
            capyCrew.Draw(world);
        }

        // One reusable pair per island. Body, head and raft have different pivots.
        sealed class CapyCrew
        {
            readonly Transform root,radio,shade;
            readonly Transform[] rafts=new Transform[2],bodies=new Transform[2],heads=new Transform[2],notes=new Transform[5];
            float visualTime;

            public CapyCrew(FarmArt art)
            {
                root=Node("Capybara express",art.stage);
                shade=Node("Capybara shadows",art.stage);
                for(int s=-1;s<=1;s+=2)
                    art.Footprint(Node("Contact",shade,V(.717f*s,0,0)),.64f);
                var body=art.Shape(2180,"Capybara",Body);
                for(int i=0;i<2;i++)
                {
                    bool headphones=i==0;
                    var raft=art.Shape(2181+i,"Air cushion",m=>Float(m,headphones?Enamel:Vermilion));
                    var face=art.Shape(2183+i,"Snout",m=>Face(m,headphones));
                    rafts[i]=art.Part("Sky tube",root,raft);
                    bodies[i]=art.Part("Guest",rafts[i],body,Up(.105f));
                    heads[i]=art.Part("Head",bodies[i],face,V(0,.465f,.199f));
                }
                radio=art.Part("Radio",root,art.Shape(2185,"Radio",Radio));
                for(int j=0;j<notes.Length;j++)
                    notes[j]=art.Part("Note",root,art.Shape(2186+j%2,"Note",m=>Note(m,j%2==0?Lamp:Pool)));
            }

            static void Float(Weave m,int paint)
            {
                m.Rim(-.101f,.014f,.437f,.448f,Sea,16);
                m.Rim(-.094f,-.059f,.455f,.455f,Pool,16,156);
                for(int i=0;i<24;i++)
                {
                    float a=PI*i/12;
                    m.Rod(Turn(a,.465f),Turn(a+PI/12,.465f),.126f,.126f,i%6<2?Wax:paint,8);
                }
            }

            const int Fur=0xc37d43,Honey=0xe5a65a,Coffee=0x744331;
            static void Body(Weave m)
            {
                m.Oval(V(0,.284f,-.061f),V(.354f,.341f,.453f),Fur,12,8);
                m.Oval(V(0,.234f,.143f),V(.275f,.262f,.281f),Honey,10,6);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Oval(V(.239f*s,.184f,-.25f),V(.139f,.15f,.184f),0xae6433);
                    m.Rod(V(.224f*s,.31f,.113f),V(.205f*s,.096f,.359f),.112f,.075f,Fur,8);
                    m.Oval(V(.205f*s,.066f,.383f),V(.085f,.063f,.121f),Coffee);
                    for(int j=-1;j<2;j++)
                        m.Oval(V(.205f*s+j*.041f,.05f,.472f),V(.021f,.023f,.029f),Tar,5,3);
                }
            }

            static void Face(Weave m,bool headphones)
            {
                m.Oval(V(0,.123f,.014f),V(.33f,.312f,.314f),Fur,12,8);
                m.Oval(V(0,.045f,.168f),V(.303f,.236f,.304f),Fur,12,8);
                m.Oval(V(0,.01f,.343f),V(.244f,.187f,.188f),0x92512c,12,8);
                m.Oval(V(0,-.06f,.404f),V(.194f,.117f,.132f),Coffee,10,6);
                m.Oval(V(0,.055f,.505f),V(.11f,.055f,.04f),0x472b24,10,6);
                m.Box(V(0,-.013f,.536f),V(.014f,.083f,.011f),Tar);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Oval(V(.056f*s,.057f,.54f),V(.023f,.016f,.012f),Ink);
                    m.Rod(V(0,-.049f,.536f),V(.086f*s,-.071f,.52f),.012f,.009f,Tar,5);
                    for(int j=0;j<3;j++)
                    {
                        var pt=V(s*.104f,-.008f-j*.027f,.502f);
                        m.Rod(pt,pt+V(s*(.126f+j*.015f),.027f-j*.017f,-.026f),.006f,.003f,Sand,4);
                    }
                    m.Oval(V(.218f*s,.355f,-.024f),V(.081f,.115f,.07f),Coffee);
                    m.Oval(V(.218f*s,.362f,.018f),V(.056f,.075f,.036f),0xf39a79);
                    var lens=V(.169f*s,.193f,.285f);
                    if(headphones)
                    {
                        m.Rod(lens+V(-.04f,0,.01f),lens+V(.04f,0,-.018f*s),.016f,.015f,Ink);
                        m.Oval(V(.237f*s,.121f,.249f),V(.055f,.025f,.038f),0xe4784e);
                        m.Rod(V(.26f*s,.23f,-.09f),V(.357f*s,.23f,-.09f),.138f,.13f,Ink,10);
                        m.Rod(V(.357f*s,.23f,-.09f),V(.389f*s,.23f,-.09f),.115f,.096f,Enamel,10);
                        m.Rod(V(.39f*s,.23f,-.09f),V(.4f*s,.23f,-.09f),.066f,.064f,Pool,8,120);
                        m.Rod(V(.33f*s,.23f,-.112f),V(.205f*s,.433f,-.093f),.036f,.038f,Ink);
                    }
                    else
                    {
                        m.Box(lens,V(.265f,.157f,.072f),Ink,0,20*s);
                        m.Box(lens+V(.017f*s,0,.025f),V(.213f,.113f,.042f),Sea,0,20*s);
                        m.Box(lens+V(-.025f,.011f,.064f),V(.025f,.082f,.01f),Pool,68,20*s,-31);
                        m.Rod(lens,V(.323f*s,.232f,-.01f),.026f,.024f,Ink);
                    }
                }
                if(headphones)
                    m.Rod(V(-.21f,.43f,-.1f),V(.21f,.43f,-.1f),.039f,.039f,Ink);
                else
                {
                    m.Box(V(0,.223f,.342f),V(.134f,.039f,.028f),Ink);
                    m.Oval(V(0,.488f,.026f),V(.12f,.104f,.114f),Ember,10,6,35);
                    m.Rod(V(0,.579f,.023f),V(.12f,.623f,.023f),.04f,.007f,Leaf);
                    m.Rod(V(0,.57f,.031f),V(-.044f,.63f,.015f),.017f,.01f,Pine);
                }
            }

            static void Radio(Weave m)
            {
                m.Box(Up(.148f),V(.535f,.286f,.19f),Brass);
                m.Box(V(0,.148f,.079f),V(.506f,.254f,.062f),Ink);
                for(int s=-1;s<=1;s+=2)
                {
                    var pt=V(.138f*s,.123f,.109f);
                    m.Rod(pt,pt+V(0,0,.018f),.09f,.095f,Tin,10);
                    m.Rod(pt,pt+V(0,0,.021f),.074f,.074f,Slate,10);
                    m.Rod(pt,pt+V(0,0,.024f),.039f,.039f,Ink,8);
                    m.Box(V(.145f*s,.331f,0),V(.028f,.083f,.03f),Ink);
                }
                m.Box(Up(.374f),V(.319f,.026f,.03f),Ink);
                m.Box(V(0,.242f,.115f),V(.427f,.02f,.018f),Lamp,156);
                m.Rod(V(.222f,.281f,-.06f),V(.356f,.62f,-.06f),.012f,.006f,Tin);
            }
            static void Note(Weave m,int color)
            {
                m.Oval(default,V(.064f,.047f,.034f),color,7,4,181);
                m.Box(V(.043f,.093f,0),V(.03f,.187f,.028f),color,181);
                m.Box(V(.091f,.168f,0),V(.092f,.047f,.028f),color,181,0,-21);
            }

            public void Hide()
            {
                if(root.gameObject.activeSelf)root.gameObject.SetActive(false);
                if(shade.gameObject.activeSelf)shade.gameObject.SetActive(false);
            }

            public void Draw(WorldState w)
            {
                if(!root.gameObject.activeSelf)root.gameObject.SetActive(true);
                float delta=w.CapyClock-visualTime;
                visualTime=Abs(delta)>.32f?w.CapyClock:MoveTowards(visualTime,w.CapyClock,Time.deltaTime*1.35f);
                float t=visualTime;
                float fly=GameRules.Current.World.CapyFlight;
                float away=Clamp01(1-Min(t,CapyVisits.Length-t)/fly);
                var normal=w.CapySpot.normalized;
                float arc=away*away;
                var offset=normal*(arc*arc*52)+Vector3.right*(Sin(away*PI)*arc*5);
                root.position=w.CapySpot+offset+Up(.261f+arc*23+.036f*Sin(2*t));
                root.rotation=Quaternion.LookRotation(-normal)*Quaternion.Euler(-8*away,0,3*away*Sin(t));
                if(shade.gameObject.activeSelf!=(away<.24f))shade.gameObject.SetActive(away<.24f);
                shade.SetPositionAndRotation(w.CapySpot+offset,Quaternion.LookRotation(-normal));
                shade.localScale=Vector3.one*(1-SmoothStep(0,1,away/.24f));
                float beat=t*CapyRadio.Phase;
                for(int i=0;i<2;i++)
                {
                    int side=i*2-1;
                    float phase=beat+i*.77f;
                    rafts[i].localPosition=V(side*(.717f+.045f*Sin(t)),.044f*Sin(phase*.5f),side*.066f);
                    rafts[i].localRotation=Quaternion.Euler(2*Sin(phase),-18*side+9*Sin(t*1.3f),3*Cos(phase*.5f));
                    bodies[i].localRotation=Quaternion.Euler(3*Sin(phase),0,6*Cos(phase*.5f));
                    heads[i].localRotation=Quaternion.Euler(6+11*Sin(phase),13*Cos(phase*.5f),-6*Sin(phase*.5f));
                }
                radio.localPosition=V(0,.045f+.02f*Sin(beat*2),.538f);
                radio.localRotation=Quaternion.Euler(0,0,4*Sin(beat));
                for(int i=0;i<notes.Length;i++)
                {
                    float a=Repeat(t*.52f+i*.2f,1);
                    notes[i].localPosition=V(Sin(i*9.1f+t)*(.12f+.59f*a),.438f+1.34f*a,.452f);
                    notes[i].localRotation=Quaternion.Euler(0,0,24*Sin(t*4+i));
                    notes[i].localScale=Vector3.one*(Sin(PI*a)*.86f);
                }
            }
        }
    }
}
