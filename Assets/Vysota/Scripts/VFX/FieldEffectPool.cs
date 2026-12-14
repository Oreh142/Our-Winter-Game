using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    using static Dye;

    internal enum Mote { Spark, Scrap, Chip, Leaf, Dirt, Pollen, Drop, Steam, Ion, RedRing, BlueRing, AmberRing }

    internal sealed class FieldEffectPool
    {
        readonly IReadOnlyDictionary<int,Mesh> meshes;
        readonly Material fabric, contact;
        public float Clock { get; set; }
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

        public FieldEffectPool(Func<Transform> create, IReadOnlyDictionary<int,Mesh> meshes, Material fabric, Material contact)
        {
            this.meshes=meshes;
            this.fabric=fabric;
            this.contact=contact;
            for(int i=0;i<pool.Length;i++)
            {
                var tr=create();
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
            f.birth=Clock;
            f.size=size;
            f.twist=RandomUnit()*360;
            return f;
        }

        public void Flurry(Vector3 where,Mote type,int number,float spread,float up)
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

        public void Ripple(Vector3 point,float radius,Mote type,float duration)
        {
            Obtain(point+Up(.223f),type,duration,radius);
        }

        public void Tick()
        {
            foreach(var f in pool)
            {
                Transform t=f.tr;
                if(!t.gameObject.activeSelf) continue;
                float age=Clock-f.birth;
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
                if(f.type==Mote.Steam) scale*=.48f+.93f*Mathf.Sin(p*Mathf.PI);
                t.localScale=Vector3.one*scale;
                t.localRotation=f.type==Mote.Ion||f.type==Mote.Spark?
                    Quaternion.LookRotation(f.velocity-Up(f.gravity*age)):
                    Quaternion.Euler(203*p,f.twist+p*182,41+p*f.twist);
            }
        }

    }
}
