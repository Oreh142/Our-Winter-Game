using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        FieldEffectPool effects;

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
            Shape(320+(int)Mote.Spark,"Scale",m=>{
                m.Rod(V(0,0,-.19f),Vector3.zero,0,.017f,Ember,4,252);
                m.Rod(Vector3.zero,V(0,0,.064f),.018f,0,Wax,4,255);
            });
            Shape(320+(int)Mote.Scrap,"Fragment",m=>{
                m.Box(Vector3.zero,V(.129f,.07f,.17f),Slate);
                m.Box(V(0,.036f,.013f),V(.128f,.017f,.063f),Rust,32);
                m.Rim(.041f,.056f,.027f,.027f,Iron,6,71);
            });
            Shape(320+(int)Mote.Chip,"Splinter",m=>m.Box(Vector3.zero,V(.049f,.033f,.147f),Sand));
            Shape(320+(int)Mote.Leaf,"Leaf",m=>{
                m.Quad(V(0,0,-.087f),V(-.042f,0,0),V(0,.038f,.098f),V(.051f,.011f,0),Lime,48,true);
            });
            Shape(320+(int)Mote.Dirt,"Soil",m=>m.Oval(Vector3.zero,V(.049f,.064f,.066f),Wood,5,3));
            Shape(320+(int)Mote.Pollen,"Pollen",m=>m.Oval(Vector3.zero,V(.023f,.061f,.022f),Lamp,4,2,217));
            Shape(320+(int)Mote.Drop,"Splash",m=>m.Oval(Vector3.zero,V(.032f,.044f,.036f),Pool,4,3,181));
            Shape(320+(int)Mote.Steam,"Steam",m=>m.Oval(Vector3.zero,V(.193f,.16f,.195f),Iron,7,4,36));
            Shape(320+(int)Mote.Ion,"Spark",m=>m.Rod(V(0,0,-.22f),Vector3.zero,0,.024f,Pool,4,253));
            Shape(320+(int)Mote.RedRing,"Impact",m=>ShockRing(m,Vermilion));
            Shape(320+(int)Mote.BlueRing,"Discharge",m=>ShockRing(m,Pool));
            Shape(320+(int)Mote.AmberRing,"Pulse",m=>ShockRing(m,Ochre));
            effects=new FieldEffectPool(() => Part("Particle",stage,null), meshes, fabric, contact);
        }

        void Assemble(Site s)
        {
            bool field=s.Kind is SiteKind.Plot or SiteKind.Tilled;
            var pos=s.Pos+Up(.098f);
            effects.Flurry(pos,Mote.Dirt,field?11:6,1.53f,2.1f);
            if(!field)
            {
                effects.Flurry(pos,Mote.Spark,9,2.78f,2.92f);
                effects.Ripple(s.Pos,.923f,Mote.AmberRing,.34f);
            }
        }

        void Collect(Puppet v)
        {
            Vector3 point=v.root.position+Up(.33f);
            if(v.resource is SiteKind.Stump or SiteKind.Scrap)
            {
                bool timber=v.resource==SiteKind.Stump;
                effects.Flurry(point,timber?Mote.Chip:Mote.Scrap,8,1.85f,2.9f);
                effects.Flurry(point+Up(.08f),timber?Mote.Leaf:Mote.Spark,5,2.4f,2.2f);
            }
            else if(v.resource==SiteKind.Plot)
            {
                effects.Flurry(point,Mote.Leaf,8,1.74f,2.71f);
                effects.Flurry(point,Mote.Pollen,9,1.31f,2.22f);
            }
            else if(v.resource!=SiteKind.Tilled)effects.Flurry(point,Mote.Scrap,6,1.74f,2.97f);
            effects.Flurry(point,Mote.Dirt,5,1.25f,1.8f);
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
                    effects.Flurry(source+Up(.36f),Mote.Spark,3,3.4f,2.8f);
                    effects.Flurry(source+Up(.17f),Mote.Steam,2,.39f,.65f);
                }
            }
            if(bell)
            {
                for(int i=0;i<12;i++)
                    effects.Flurry(b.Aim+Turn(i*.5236f,1,.21f),Mote.Dirt,2,3.09f,2.55f);
            }
            effects.Flurry(b.Aim+Up(.2f),arc?Mote.Ion:Mote.Spark,arc?17:11,3.7f,3.4f);
            effects.Ripple(b.Aim,b.Radius,arc?Mote.BlueRing:Mote.RedRing,bell?.57f:.34f);
        }

        void Breakdown(Puppet v)
        {
            bool giant=WorldQuery.Boss(v.kind);
            var p=v.body.position;
            effects.Flurry(p,Mote.Steam,giant?15:6,1.378f,1.574f);
            effects.Flurry(p,Mote.Scrap,giant?23:11,giant?3.99f:2.28f,4.68f);
            effects.Flurry(p,v.kind==BeastKind.Wisp?Mote.Ion:Mote.Spark,giant?33:16,giant?5.67f:4.08f,4.72f);
            effects.Ripple(v.root.position,giant?2.68f:1.11f,Mote.AmberRing,giant?.58f:.36f);
        }
    }
}
