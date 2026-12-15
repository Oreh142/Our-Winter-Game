using System;
using UnityEngine;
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
        readonly SteeringRig column;
        readonly Transform hinge, chassis, cabin, driver, coat, hood, light, exhaust, intake;
        readonly Transform[] wheels=new Transform[4], straps=new Transform[4];
        readonly CrewHead head;
        readonly BoxCollider collider;
        public Transform Root=>kit.Root;
        internal Transform CabinFrame=>cabin;
        internal Transform DriverCoat=>coat;
        float clock, speed, slip, steer, frontAngle, pitch, bounce, rear, front, sway, towed;
        bool first=true, attached, planted;
        V priorCar, lag;

        readonly FarmLevel level;
        public TractorRig(FarmLevel level):this(level.Root,level) { }

        internal TractorRig(Transform parent,FarmLevel level=null)
        {
            this.level=level;
            kit=new SkyMotorParts(parent,"Tractor 54");
            if(level!=null)
            {
                collider=Root.gameObject.AddComponent<BoxCollider>();
                level.Register<TractorState>(collider,1);
                collider.center=At(0,1.106f,0);
                collider.size=At(2.014f,2.171f,3.34f);
            }
            hinge=new GameObject("Center of Mass").transform;
            hinge.SetParent(Root,false);
            hinge.localPosition=V.up*1.1f;
            chassis=new GameObject("Chassis").transform;
            chassis.SetParent(hinge,false);
            chassis.localPosition=V.down*1.1f;
            Bonnet();
            Cab();
            cabin=kit.Part("Hood and Cab",chassis,V.zero);
            column=new SteeringRig(kit,cabin,true);
            for(int i=0;i<4;i++)
            {
                Wheel(i<2,i%2==0?-1:1);
                wheels[i]=kit.Part("Wheel",chassis,WheelPoint(i));
            }
            kit.Round(V.zero,V.up*.172f,.099f,.086f,Orange,10,.53f);
            kit.Round(V.up*.172f,V.up*.19f,.086f,.073f,Hot,10,.79f);
            m.Box(At(0,.09f,.082f),At(.086f,.131f,.049f),Lamp,Grain,1);
            m.Box(At(0,.09f,-.083f),At(.086f,.131f,.046f),Oxide);
            light=kit.Part("Beacon Light",cabin,LightPos);
            m.Box(V.forward*.047f,At(.114f,.016f,.138f),Steel);
            exhaust=kit.Part("Exhaust Cap",cabin,Stack+At(0,.012f,-.049f));
            Intake();
            intake=kit.Part("High torque intake",cabin,V.zero);
            intake.gameObject.SetActive(false);
            if(level==null)return;
            driver=kit.CrewPart(cabin,"Operator",At(0,1.199f,-.803f),Rider);
            // Keep the arms on the steering wheel when the seat camera hides the collar and head.
            coat=kit.CrewPart(driver,"Coat",V.zero,Coat);
            hood=kit.CrewPart(coat,"Hood",V.up*.569f,FarmArt.FlightHood);
            head=new CrewHead(hood,kit.CrewPart);
            driver.gameObject.SetActive(false);
            // One unit of braided strap along local +Y, shared by all four corners.
            m.Box(V.up*.5f,At(.041f,1,.041f),Rubber);
            for(int j=0;j<8;j++)
                m.Box(V.up*(.053f+j*.127f),At(.044f,.063f,.044f),Orange,Grain,.39f);
            Mesh webbing=null;
            for(int i=0;i<4;i++)
            {
                straps[i]=kit.Part("Sling",Root,V.zero,webbing);
                webbing=straps[i].GetComponent<MeshFilter>().sharedMesh;
                straps[i].gameObject.SetActive(false);
            }
            PrepareDust(parent);
        }

        internal void Motor(bool fitted)
        {
            if(intake.gameObject.activeSelf!=fitted)intake.gameObject.SetActive(fitted);
        }

        public void Tick(WorldState w,Worker me,TractorDrive input,Transform tow,float dt,float vibration)
        {
            SkyMotorParts.SyncLight();
            dt=Clamp(dt,0,.12f);
            clock+=dt;
            Style(w.Works.Livery.Installed);
            Motor(w.Works.Installed(Kit.Motor));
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
            float turn=worker?.SteeringAngle??0;
            frontAngle=snap||worker==null||dt<=0?turn:Lerp(frontAngle,turn,mix);
            steer=own?input.Steer:Clamp(frontAngle/TractorDrive.FrontLock,-1,1);
            pitch=own?worker.Pitch:LerpAngle(pitch,worker?.Pitch??0,mix);
            bool ground=pos.y<.086f&&!carrying;
            bool landing=ground&&!planted&&!first;
            planted=ground;
            if(landing) bounce=1;
            else bounce=MoveTowards(bounce,0,dt*4.8f);
            float drive=Clamp01(Abs(speed)/15);
            float rumble=worker==null?0:.01f*Sin(clock*33)+drive*.015f*Sin(clock*18);
            // A vibration that reads well from outside is harsh inside the cab.
            rumble*=vibration;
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
            column.Pose(frontAngle,worker==null?null:driver);
            light.localRotation=Quaternion.Euler(0,clock*(worker==null?35:390+drive*253),0);
            exhaust.localRotation=Quaternion.Euler(worker==null?0:-14-18*drive-11*Sin(clock*29),0,0);
            rear=Repeat(rear+dt*speed*Rad2Deg/.651f,360);
            front=Repeat(front+dt*speed*Rad2Deg/.403f,360);
            for(int i=0;i<4;i++)
            {
                wheels[i].localRotation=Quaternion.Euler(0,i<2?0:frontAngle,0)*
                    Quaternion.AngleAxis(i<2?rear:front,V.right);
            }
            if(carrying) Bind(tow);
            Effects(w,dt,ground,worker!=null,landing,own?input.Impact:0,own?input.Sliding:Abs(slip)>19);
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

        public void Dispose()
        {
            if(effects) Object.Destroy(effects.gameObject);
            if(marks) Object.Destroy(marks);
            if(shade) Object.Destroy(shade);
            level?.Unregister(collider);
            kit.Dispose();
        }
    }
}
