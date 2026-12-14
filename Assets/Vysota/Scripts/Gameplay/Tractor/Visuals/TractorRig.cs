using System;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    internal sealed partial class TractorRig : IDisposable
    {
        static readonly V Stack=At(-.311f,2.341f,.497f);
        static readonly V LightPos=At(.425f,2.508f,-1.201f);
        readonly SkyMotorParts kit;
        readonly Transform hinge, chassis, cabin, driver, hood, light, exhaust;
        readonly Transform[] wheels=new Transform[4], straps=new Transform[4];
        readonly CrewHead head;
        readonly BoxCollider collider;
        public Transform Root=>kit.Root;
        float clock, speed, slip, steer, pitch, bounce, rear, front, sway, towed;
        bool first=true, attached, planted;
        V priorCar, lag;

        public TractorRig(Transform parent)
        {
            kit=new SkyMotorParts(parent,"Трактор • 54");
            collider=Root.gameObject.AddComponent<BoxCollider>();
            collider.center=At(0,1.106f,0);
            collider.size=At(2.014f,2.171f,3.34f);
            hinge=new GameObject("Центр тяжести").transform;
            hinge.SetParent(Root,false);
            hinge.localPosition=V.up*1.1f;
            chassis=new GameObject("Ходовая часть").transform;
            chassis.SetParent(hinge,false);
            chassis.localPosition=V.down*1.1f;
            Bonnet();
            Cab();
            cabin=kit.Part("Капот и кабина",chassis,V.zero);
            for(int i=0;i<4;i++)
            {
                Wheel(i<2,i%2==0?-1:1);
                wheels[i]=kit.Part("Колесо",chassis,WheelPoint(i));
            }
            driver=kit.CrewPart(cabin,"Механизатор",At(0,1.199f,-.803f),Rider);
            hood=kit.CrewPart(driver,"Капюшон",V.up*.569f,FarmArt.FlightHood);
            head=new CrewHead(hood,kit.CrewPart);
            driver.gameObject.SetActive(false);
            kit.Round(V.zero,V.up*.172f,.099f,.086f,Orange,10,.53f);
            kit.Round(V.up*.172f,V.up*.19f,.086f,.073f,Hot,10,.79f);
            m.Box(At(0,.09f,.082f),At(.086f,.131f,.049f),Lamp,Grain,1);
            m.Box(At(0,.09f,-.083f),At(.086f,.131f,.046f),Oxide);
            light=kit.Part("Мигалка",cabin,LightPos);
            m.Box(V.forward*.047f,At(.114f,.016f,.138f),Steel);
            exhaust=kit.Part("Крышка глушителя",cabin,Stack+At(0,.012f,-.049f));
            // One unit of braided strap along local +Y, shared by all four corners.
            m.Box(V.up*.5f,At(.041f,1,.041f),Rubber);
            for(int j=0;j<8;j++)
                m.Box(V.up*(.053f+j*.127f),At(.044f,.063f,.044f),Orange,Grain,.39f);
            Mesh webbing=null;
            for(int i=0;i<4;i++)
            {
                straps[i]=kit.Part("Стропа",Root,V.zero,webbing);
                webbing=straps[i].GetComponent<MeshFilter>().sharedMesh;
                straps[i].gameObject.SetActive(false);
            }
            PrepareDust(parent);
        }

        public void Tick(WorldState w,Worker me,TractorDrive input,Transform tow,float dt)
        {
            SkyMotorParts.SyncLight();
            dt=Clamp(dt,0,.12f);
            clock+=dt;
            var t=w.Tractor;
            var worker=TractorActions.TractorDriver(w);
            bool own=worker!=null&&worker==me&&input!=null;
            bool carrying=tow && t.TowCar>0;
            float mix=1-Exp(-dt*15);
            var before=Root.position;
            float yaw=worker?.Yaw??t.Yaw;
            V goal=worker?.Pos??t.Pos;
            if(carrying)
            {
                yaw=tow.eulerAngles.y;
                goal=TractorActions.TractorLoad(tow.position,yaw);
                if(!attached){lag=V.zero;priorCar=tow.position;}
                var move=priorCar-tow.position;
                if(move.sqrMagnitude>16) lag=V.zero;
                else lag=V.ClampMagnitude(lag+At(move.x,0,move.z)*.33f,1.35f);
                lag*=Exp(-dt*3.85f);
                priorCar=tow.position;
                towed=SmoothStep(0,1,InverseLerp(2.45f,5.35f,tow.position.y));
                sway=Sin(clock*3.54f)*towed;
                goal+=lag*towed+tow.right*(.244f*sway);
                yaw+=5.6f*sway;
            }
            else {sway=towed=0;}
            if(carrying!=attached)
            {
                attached=carrying;
                for(int i=0;i<4;i++) straps[i].gameObject.SetActive(carrying);
                if(!carrying)bounce=.87f;
            }
            if(collider.enabled!=(t.TowCar==0)) collider.enabled=t.TowCar==0;
            bool snap=first||own||(before-goal).sqrMagnitude>144;
            var pos=snap?goal:V.Lerp(before,goal,carrying?1-Exp(-dt*19):mix);
            if(!snap && worker==null && !carrying && (pos-goal).sqrMagnitude<.0001f)pos=goal;
            var motion=dt<.00001f||first?V.zero:(pos-before)/dt;
            float heading=snap?yaw:LerpAngle(Root.eulerAngles.y,yaw,mix);
            Root.SetPositionAndRotation(pos,Quaternion.Euler(0,heading,0));
            var vel=Root.InverseTransformDirection(motion);
            float estimate=worker==null&&!carrying?0:Clamp(vel.z,-8,17);
            speed=own?input.Speed:Lerp(speed,estimate,1-Exp(-dt*8));
            float skid=Abs(vel.z)>.7f?Clamp(Atan2(-vel.x,Abs(vel.z))*Rad2Deg,-50,50):0;
            slip=own?input.Slip:Lerp(slip,worker!=null?skid:0,mix);
            steer=own?input.Steer:Lerp(steer,Clamp(slip/24,-1,1),mix);
            pitch=own?worker.Pitch:LerpAngle(pitch,worker?.Pitch??0,mix);
            bool ground=pos.y<.086f&&!carrying;
            bool landing=ground&&!planted&&!first;
            planted=ground;
            if(landing) bounce=1;
            else bounce=MoveTowards(bounce,0,dt*4.8f);
            float drive=Clamp01(Abs(speed)/15);
            float rumble=worker==null?0:.01f*Sin(clock*33)+drive*.015f*Sin(clock*18);
            float tilt=slip*.11f+drive*steer*2.14f;
            hinge.localRotation=Quaternion.Euler(pitch+3*towed*Sin(clock*2.51f),0,sway*6.69f);
            cabin.localPosition=V.up*(rumble-.123f*Sin(PI*bounce));
            cabin.localRotation=Quaternion.Euler(rumble*97,0,tilt+rumble*42);
            if(driver.gameObject.activeSelf!=(worker!=null)) driver.gameObject.SetActive(worker!=null);
            if(worker!=null)
            {
                head.SetFan(worker.Fan,worker.Speaking);
                head.Tick(clock);
                hood.localRotation=Quaternion.Euler(-3+Sin(clock*3.46f)*4,-slip*.48f+steer*12,-tilt);
                driver.localRotation=Quaternion.Euler(4+3*Sin(clock*6.2f)*drive,steer*4,-tilt*.87f);
            }
            light.localRotation=Quaternion.Euler(0,clock*(worker==null?35:390+drive*253),0);
            exhaust.localRotation=Quaternion.Euler(worker==null?0:-14-18*drive-11*Sin(clock*29),0,0);
            rear=Repeat(rear+dt*speed*Rad2Deg/.651f,360);
            front=Repeat(front+dt*speed*Rad2Deg/.403f,360);
            for(int i=0;i<4;i++)
            {
                wheels[i].localRotation=Quaternion.Euler(0,i<2?0:steer*31-slip*.81f,0)*
                    Quaternion.AngleAxis(i<2?rear:front,V.right);
            }
            if(carrying) Bind(tow);
            Effects(dt,ground,worker!=null,landing,own?input.Impact:0,own?input.Sliding:Abs(slip)>19);
            first=false;
        }

        void Bind(Transform tow)
        {
            for(int i=0;i<4;i++)
            {
                int side=i%2==0?-1:1;
                bool nose=i<2;
                var a=tow.TransformPoint(V.Lerp(At(.521f*side,.41f,-2.013f),
                    At(.624f*side,.283f,nose?1.377f:-1.384f),towed));
                var b=cabin.TransformPoint(V.Lerp(At(.549f*side,.602f,1.672f),
                    At(.57f*side,nose?1.44f:2.38f,nose?1.387f:-1.267f),towed));
                bool visible=nose||towed>.1f;
                var strap=straps[i];
                if(visible!=strap.gameObject.activeSelf)strap.gameObject.SetActive(visible);
                if(!visible)continue;
                var delta=b-a;
                strap.SetPositionAndRotation(a,Quaternion.FromToRotation(V.up,delta));
                strap.localScale=At(1,delta.magnitude,1);
            }
        }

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
            effects=new GameObject("Пыль и следы").transform;
            effects.SetParent(parent,false);
            // Keep the landing point legible while the tyres leave the field.
            shade=new Material(GameConfig.Active.Shaders.FarmWeave){name="Тень под трактором",renderQueue=2460};
            shade.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            shade.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            shadow=kit.CrewPart(effects,"Тень",V.zero,mesh=>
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
                var puff=dust[i]=new Puff{shape=kit.Part("Клубок",effects,V.zero,particle)};
                particle=puff.shape.GetComponent<MeshFilter>().sharedMesh;
                puff.shape.gameObject.SetActive(false);
            }
            marks=new Material(GameConfig.Active.Shaders.Filament){name="Грязь с колёс"};
            for(int i=0;i<2;i++)
            {
                var tr=new GameObject("След протектора").transform;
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

        void Effects(float dt,bool ground,bool occupied,bool landing,float impact,bool drift)
        {
            var origin=Root.position;
            bool cast=origin.y<7 && CrewActions.FlatGround(origin);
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

        public void Dispose()
        {
            if(effects) Object.Destroy(effects.gameObject);
            if(marks) Object.Destroy(marks);
            if(shade) Object.Destroy(shade);
            kit.Dispose();
        }
    }
}
