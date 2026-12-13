using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        enum Mote { Spark, Scrap, Chip, Leaf, Dirt, Pollen, Drop, Steam, Ion, RedRing, BlueRing, AmberRing }

        // Cosmetic debris is local to each screen. A single fixed pool handles
        // both quick hits and the collapse of a whole machine.
        sealed class Fleck
        {
            public Transform tr;
            public MeshFilter shape;
            public MeshRenderer paint;
            public Mote type;
            public float duration, birth, size, gravity, twist;
            public Vector3 velocity, origin;
        }

        readonly Fleck[] pool=new Fleck[144];
        int poolHead;
        uint noise=982701;
        float RandomUnit()
        {
            noise=unchecked(noise*1664525u+1013904223u);
            return (noise>>8)*(1f/16777216f);
        }

        static void Arc(Weave m)
        {
            var p=Vector3.zero;
            for(int j=1;j<=10;j++)
            {
                var q=j==10 ? Vector3.forward : V(.105f*S(j*4.02f),.065f*S(j*1.921f),j*.1f);
                m.Rod(p,q,.019f,.014f,j%3==1?Mist:Pool,4,250,false);
                if(j%3==1 && j<10)
                {
                    var elbow=q+V(S(j)*.153f,.101f,.06f);
                    m.Rod(q,elbow,.012f,.008f,Pool,4,222,false);
                    m.Rod(elbow,elbow+V(-.068f,.153f,.095f),.008f,0,Mist,4,244,false);
                }
                p=q;
            }
        }

        static void ShockRing(Weave m,int color)
        {
            m.Band(Vector3.zero,1,.036f,color,251);
            m.Band(Up(.017f),.95f,.069f,Wax,215,24,true);
            for(int j=0;j<18;j++)
            {
                float a=j*.349066f;
                m.Face(Turn(a,.994f),Turn(a+.158f,1),Turn(a+.087f,.984f,.119f+.176f*S(j*j)*S(j*j)),color,224,true);
            }
        }

        void PrepareEffects()
        {
            Shape(320+(int)Mote.Spark,"Окалина",m=>{
                m.Rod(V(0,0,-.19f),Vector3.zero,0,.017f,Ember,4,252);
                m.Rod(Vector3.zero,V(0,0,.064f),.018f,0,Wax,4,255);
            });
            Shape(320+(int)Mote.Scrap,"Обломок",m=>{
                m.Box(Vector3.zero,V(.129f,.07f,.17f),Slate);
                m.Box(V(0,.036f,.013f),V(.128f,.017f,.063f),Rust,32);
                m.Rim(.041f,.056f,.027f,.027f,Iron,6,71);
            });
            Shape(320+(int)Mote.Chip,"Щепка",m=>m.Box(Vector3.zero,V(.049f,.033f,.147f),Sand));
            Shape(320+(int)Mote.Leaf,"Лист",m=>{
                m.Quad(V(0,0,-.087f),V(-.042f,0,0),V(0,.038f,.098f),V(.051f,.011f,0),Lime,48,true);
            });
            Shape(320+(int)Mote.Dirt,"Грунт",m=>m.Oval(Vector3.zero,V(.049f,.064f,.066f),Wood,5,3));
            Shape(320+(int)Mote.Pollen,"Пыльца",m=>m.Oval(Vector3.zero,V(.023f,.061f,.022f),Lamp,4,2,217));
            Shape(320+(int)Mote.Drop,"Брызги",m=>m.Oval(Vector3.zero,V(.032f,.044f,.036f),Pool,4,3,181));
            Shape(320+(int)Mote.Steam,"Пар",m=>m.Oval(Vector3.zero,V(.193f,.16f,.195f),Iron,7,4,36));
            Shape(320+(int)Mote.Ion,"Искра",m=>m.Rod(V(0,0,-.22f),Vector3.zero,0,.024f,Pool,4,253));
            Shape(320+(int)Mote.RedRing,"Удар",m=>ShockRing(m,Vermilion));
            Shape(320+(int)Mote.BlueRing,"Разряд",m=>ShockRing(m,Pool));
            Shape(320+(int)Mote.AmberRing,"Пульс",m=>ShockRing(m,Ochre));
            for(int i=0;i<pool.Length;i++)
            {
                var tr=Part("Частица",stage,null);
                pool[i]=new Fleck{tr=tr,shape=tr.GetComponent<MeshFilter>(),paint=tr.GetComponent<MeshRenderer>()};
                tr.gameObject.SetActive(false);
            }
        }

        Fleck Obtain(Vector3 position,Mote type,float duration,float size)
        {
            var f=pool[poolHead];
            poolHead=(poolHead+1)%pool.Length;
            f.shape.sharedMesh=meshes[320+(int)type];
            f.paint.sharedMaterial=type==Mote.Steam?contact:fabric;
            f.tr.gameObject.SetActive(true);
            f.origin=position;
            f.type=type;
            f.duration=duration;
            f.birth=clock;
            f.size=size;
            f.twist=RandomUnit()*360;
            return f;
        }

        void Flurry(Vector3 where,Mote type,int number,float spread,float up)
        {
            bool floaty=type==Mote.Steam || type==Mote.Pollen || type==Mote.Leaf;
            bool spark=type==Mote.Spark || type==Mote.Ion;
            float f0=RandomUnit()*6.28f;
            for(int i=0;i<number;i++)
            {
                float a=f0+i*2.399f;
                float size=(.64f+RandomUnit()*.92f);
                var f=Obtain(where,type,(spark?.24f:floaty?.66f:.55f)*(.76f+.49f*RandomUnit()),size);
                f.velocity=Turn(a,spread*(.47f+.83f*RandomUnit()),up*(.26f+RandomUnit()));
                f.gravity=type==Mote.Steam?-.326f:floaty?2.51f:9.1f;
            }
        }

        void Ripple(Vector3 point,float radius,Mote type,float duration)
        {
            Obtain(point+Up(.223f),type,duration,radius);
        }

        void UpdateEffects()
        {
            foreach(var f in pool)
            {
                Transform t=f.tr;
                if(!t.gameObject.activeSelf) continue;
                float age=clock-f.birth;
                float p=age/f.duration;
                if(p>=1) {t.gameObject.SetActive(false);continue;}
                if((int)f.type>=(int)Mote.RedRing)
                {
                    float r=f.size*(.133f+.867f*(1-(1-p)*(1-p)));
                    t.position=f.origin-Up(Mathf.Pow(p,7)*.256f);
                    t.localScale=V(r,1.41f*(1-p),r);
                    t.localRotation=Quaternion.Euler(0,f.twist+27*p,0);
                    continue;
                }
                Vector3 pos=f.origin+age*f.velocity-Up(.5f*age*age*f.gravity);
                if(pos.y<.027f)
                {
                    // A single damped bounce, with no physics synchronisation.
                    pos.y=.027f+Mathf.Abs(pos.y-.027f)*(1-p)*.33f;
                }
                t.position=pos;
                float scale=f.size*(1-p*p);
                if(f.type==Mote.Steam) scale*=.48f+.93f*S(p*Mathf.PI);
                t.localScale=Vector3.one*scale;
                t.localRotation=f.type==Mote.Ion||f.type==Mote.Spark?
                    Quaternion.LookRotation(f.velocity-Up(f.gravity*age)):
                    Quaternion.Euler(203*p,f.twist+p*182,41+p*f.twist);
            }
        }

        void Assemble(Site s)
        {
            bool field=s.Kind==SiteKind.Plot;
            var pos=s.Pos+Up(.098f);
            Flurry(pos,Mote.Dirt,field?11:6,1.53f,2.1f);
            if(!field)
            {
                Flurry(pos,Mote.Spark,9,2.78f,2.92f);
                Ripple(s.Pos,.923f,Mote.AmberRing,.34f);
            }
        }

        void Collect(Puppet v)
        {
            Vector3 point=v.root.position+Up(.33f);
            if(v.resource==SiteKind.Plot)
            {
                Flurry(point,Mote.Leaf,8,1.74f,2.71f);
                Flurry(point,Mote.Pollen,9,1.31f,2.22f);
            }
            else Flurry(point,Mote.Scrap,6,1.74f,2.97f);
            Flurry(point,Mote.Dirt,5,1.25f,1.8f);
        }

        void Impact(Puppet v,Beast b)
        {
            bool arc=b.Kind==BeastKind.Wisp;
            bool bell=b.Kind==BeastKind.Bell;
            bool dash=b.Kind==BeastKind.Reaper;
            if(dash)
            {
                for(int j=0;j<=7;j++)
                {
                    var source=Vector3.Lerp(v.windStart,b.Aim,j/7f);
                    Flurry(source+Up(.36f),Mote.Spark,3,3.4f,2.8f);
                    Flurry(source+Up(.17f),Mote.Steam,2,.39f,.65f);
                }
            }
            if(bell)
            {
                for(int i=0;i<12;i++)
                    Flurry(b.Aim+Turn(i*.5236f,1,.21f),Mote.Dirt,2,3.09f,2.55f);
            }
            Flurry(b.Aim+Up(.2f),arc?Mote.Ion:Mote.Spark,arc?17:11,3.7f,3.4f);
            Ripple(b.Aim,b.Radius,arc?Mote.BlueRing:Mote.RedRing,bell?.57f:.34f);
        }

        void Breakdown(Puppet v)
        {
            bool giant=Farm.Boss(v.kind);
            var p=v.body.position;
            Flurry(p,Mote.Steam,giant?15:6,1.378f,1.574f);
            Flurry(p,Mote.Scrap,giant?23:11,giant?3.99f:2.28f,4.68f);
            Flurry(p,v.kind==BeastKind.Wisp?Mote.Ion:Mote.Spark,giant?33:16,giant?5.67f:4.08f,4.72f);
            Ripple(v.root.position,giant?2.68f:1.11f,Mote.AmberRing,giant?.58f:.36f);
        }
    }
}
