using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    internal sealed partial class TractorRig
    {
        // Pools are fixed-size. Dust and tyre marks stay in world space when the
        // tractor spins or when a different player takes the wheel.
        sealed class Puff
        {
            public Transform shape;
            public V velocity;
            public float life, scale, age;
        }
        readonly Puff[] dust=new Puff[34];
        readonly TrailRenderer[] tracks=new TrailRenderer[2];
        Transform effects;
        Material marks, shade;
        Transform shadow;
        int smokeIndex,soilIndex;
        float exhaustAt, dirtAt;
        void PrepareDust(Transform parent)
        {
            effects=new GameObject("Dust and Tracks").transform;
            effects.SetParent(parent,false);
            // Keep the landing point legible while the tyres leave the field.
            shade=new Material(GameConfig.Active.Shaders.FarmWeave){name="Tractor Shadow",renderQueue=2460};
            shade.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            shade.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            shadow=kit.CrewPart(effects,"Shadow",V.zero,mesh=>
            {
                for(int i=0;i<16;i++)
                    mesh.Face(V.zero,Dye.Turn((i+1)*PI/8),Dye.Turn(i*PI/8),Black);
            });
            shadow.GetComponent<MeshRenderer>().sharedMaterial=shade;
            Mesh particle=null;
            for(int i=0;i<dust.Length;i++)
            {
                if(i==0||i==10)
                {
                    particle=null;
                    m.Bulb(V.zero,At(.69f,.555f,.59f),i==0?0x626270:0xb87e43,5,Rough,0);
                }
                var puff=dust[i]=new Puff{shape=kit.Part("Clump",effects,V.zero,particle)};
                particle=puff.shape.GetComponent<MeshFilter>().sharedMesh;
                puff.shape.gameObject.SetActive(false);
            }
            marks=new Material(GameConfig.Active.Shaders.Filament){name="Wheel Mud"};
            for(int i=0;i<2;i++)
            {
                var tr=new GameObject("Tread Mark").transform;
                tr.SetParent(effects,false);
                var strip=tracks[i]=tr.gameObject.AddComponent<TrailRenderer>();
                strip.sharedMaterial=marks;
                strip.emitting=false;
                strip.time=3.65f;
                strip.minVertexDistance=.133f;
                strip.alignment=LineAlignment.TransformZ;
                strip.shadowCastingMode=ShadowCastingMode.Off;
                strip.receiveShadows=false;
                strip.startWidth=.318f;
                strip.endWidth=.25f;
                strip.startColor=new Color(.086f,.041f,.017f,.72f);
                strip.endColor=new Color(.107f,.061f,.03f,0);
            }
        }

        void Emit(bool smoke,V at,V velocity,float size,float seconds)
        {
            int index=smoke?smokeIndex++%10:10+soilIndex++%(dust.Length-10);
            var puff=dust[index];
            puff.shape.gameObject.SetActive(true);
            puff.shape.position=at;
            puff.shape.localScale=V.one*(size*.33f);
            puff.shape.rotation=Quaternion.Euler(index*13,index*47,index*115);
            puff.velocity=velocity;
            puff.life=seconds;
            puff.age=0;
            puff.scale=size;
        }

        void Effects(WorldState w,float dt,bool ground,bool occupied,bool landing,float impact,bool drift)
        {
            var origin=Root.position;
            bool cast=origin.y<7 && CrewActions.FlatGround(w,origin);
            if(shadow.gameObject.activeSelf!=cast) shadow.gameObject.SetActive(cast);
            if(cast)
            {
                float fade=Clamp01(origin.y/7);
                shadow.SetPositionAndRotation(At(origin.x,.024f,origin.z),Root.rotation);
                shadow.localScale=At(1.071f,1,1.766f)*(1-.4f*fade);
                shade.SetFloat("_Opacity",.37f*(1-fade));
            }
            bool sliding=occupied&&ground&&drift&&Abs(speed)>2.3f;
            for(int i=0;i<2;i++)
            {
                var strip=tracks[i];
                V point=Root.TransformPoint(WheelPoint(i));
                point.y=.046f;
                if((strip.transform.position-point).sqrMagnitude>4) strip.Clear();
                strip.transform.SetPositionAndRotation(point,Quaternion.LookRotation(V.up,Root.forward));
                if(strip.emitting!=sliding) strip.emitting=sliding;
            }
            if(occupied && clock>=exhaustAt)
            {
                exhaustAt=clock+.12f-Abs(speed)*.003f;
                Emit(true,cabin.TransformPoint(Stack),V.up*1.02f-Root.forward*.61f,.29f+.013f*Abs(speed),.624f);
            }
            if(ground && (landing||impact>.05f||sliding&&clock>=dirtAt))
            {
                dirtAt=clock+.054f;
                int count=landing||impact>.05f?14:2;
                for(int j=0;j<count;j++)
                {
                    float angle=clock*11+2.4f*j;
                    V at=count>2?WheelPoint(j%4):WheelPoint(j);
                    at.y=.081f;
                    var impulse=At(Sin(angle)*1.69f,1.35f+.67f*Cos(angle*3),Cos(angle)*1.59f);
                    Emit(false,Root.TransformPoint(at),impulse,.281f+.17f*Abs(Cos(angle)),.53f);
                }
            }
            for(int i=0;i<dust.Length;i++)
            {
                var p=dust[i];
                if(p.age>=p.life) continue;
                p.age+=dt;
                if(p.age>=p.life){p.shape.gameObject.SetActive(false);continue;}
                float u=p.age/p.life;
                p.shape.position+=p.velocity*dt;
                if(i>=10) p.velocity.y-=4.4f*dt;
                p.shape.Rotate(44*dt,0,72*dt);
                p.shape.localScale=V.one*(p.scale*(.48f+1.7f*u)*(1-u*u));
            }
        }
    }
}
