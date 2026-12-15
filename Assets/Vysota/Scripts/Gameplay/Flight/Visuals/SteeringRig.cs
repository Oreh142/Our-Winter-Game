using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Vysota
{
    // Both cameras see the same column and driver. Grips are in the rotating
    // rim's space, while the elbows are solved in the moving jacket's space.
    internal sealed class SteeringRig
    {
        internal static readonly V CarHub=new(-.338f,.984f,.527f);
        internal static readonly V TractorHub=new(0,1.509f,-.278f);
        readonly SkyMotorParts kit;
        readonly Transform wheel;
        readonly Quaternion tilt;
        readonly bool tractor;
        readonly float radius;
        Transform gloves;
        Arm left,right;

        public SteeringRig(SkyMotorParts kit,Transform cabin,bool tractor)
        {
            this.kit=kit;
            this.tractor=tractor;
            radius=tractor?.198f:.157f;
            tilt=Quaternion.AngleAxis(tractor?59:27.5f,V.right);
            const int black=0x191b21, steel=0x606363;
            var mesh=kit.Draw;
            float width=tractor?.033f:.023f;
            V Rim(float a)=>new(radius*Cos(a),radius*Sin(a),0);
            for(int i=0;i<20;i++)
                mesh.Beam(Rim(PI*(i-.055f)/10),Rim(PI*(i+1.055f)/10),width,black);
            // A short index band remains visible above the spokes in the seat view.
            mesh.Box(V.up*radius,new V(.028f,width+.004f,width+.004f),0xffb347);
            mesh.Beam(V.left*radius,V.right*radius,.042f,steel);
            mesh.Box(V.zero,tractor?new V(.095f,.071f,.084f):new V(.117f,.069f,.052f),tractor?0x732e24:black);
            mesh.Box(V.back*(tractor?.045f:.031f),new V(.035f,.045f,.014f),tractor?0xe7d8ab:0xec3521);
            wheel=kit.Part("Steering Wheel",cabin,tractor?TractorHub:CarHub);
            wheel.localRotation=tilt;
        }

        // Grip a little above nine and three so the lower wrist clears the lap.
        const float GripAngle=20*Deg2Rad;
        V Grip(int side)=>new(side*radius*Cos(GripAngle),radius*Sin(GripAngle),-.007f);

        void Hands(Weave mesh)
        {
            float scale=tractor?1.23f:1;
            for(int s=-1;s<=1;s+=2)
            {
                var palm=Grip(s);
                mesh.Oval(palm,new V(.056f,.065f,.053f)*scale,Dye.Cord,8,5);
                mesh.Oval(palm+new V(-s*.042f,.016f,-.025f)*scale,new V(.028f,.036f,.035f)*scale,Dye.Wood,7,4);
            }
        }

        public void Pose(float steering,Transform driver)
        {
            if(!driver&&(!gloves||!gloves.gameObject.activeSelf))return;
            var config=GameConfig.Active.Camera;
            float full=tractor?TractorDrive.FrontLock:GameRules.Current.Transport.CarParkedSteer;
            float angle=Clamp(steering/full,-1,1)*(tractor?config.TractorSteeringLock:config.CarSteeringLock);
            wheel.localRotation=tilt*Quaternion.AngleAxis(-angle,V.forward);
            if(!driver)
            {
                gloves.gameObject.SetActive(false);
                return;
            }
            if(!gloves)
            {
                gloves=kit.CrewPart(wheel,"Driving gloves",V.zero,Hands);
                left=new Arm(kit,driver,-1,tractor);
                right=new Arm(kit,driver,1,tractor);
            }
            else if(!gloves.gameObject.activeSelf)gloves.gameObject.SetActive(true);
            var toDriver=driver.worldToLocalMatrix*wheel.localToWorldMatrix;
            left.Reach(toDriver.MultiplyPoint3x4(Grip(-1)));
            right.Reach(toDriver.MultiplyPoint3x4(Grip(1)));
        }

        sealed class Arm
        {
            readonly Transform sleeve,cuff;
            readonly V shoulder,bend;
            readonly float upper,lower;

            public Arm(SkyMotorParts kit,Transform driver,int side,bool tractor)
            {
                shoulder=tractor?new V(side*.254f,.439f,0):new V(side*.203f,-.017f,.018f);
                bend=new V(side*.47f,-1,-.19f);
                upper=tractor?.315f:.216f;
                lower=tractor?.34f:.266f;
                float size=tractor?1.23f:1;
                sleeve=kit.CrewPart(driver,"Upper sleeve",shoulder,mesh=>
                {
                    V end=V.forward*upper;
                    mesh.Oval(V.zero,new V(.088f,.094f,.092f)*size,Dye.Ochre,8,5,55);
                    mesh.Rod(V.zero,end,.09f*size,.071f*size,Dye.Ochre,8,38);
                    mesh.Rod(end*.31f,end*.53f,.09f*size,.084f*size,Dye.Sand,8);
                });
                cuff=kit.CrewPart(driver,"Forearm",V.zero,mesh=>
                {
                    V end=V.forward*lower;
                    mesh.Oval(V.zero,V.one*(.08f*size),Dye.Brass,8,5);
                    mesh.Rod(V.zero,end,.08f*size,.053f*size,Dye.Brass,8,39);
                    mesh.Rod(end*.6f,end*.81f,.069f*size,.065f*size,Dye.Sea,8);
                });
            }

            public void Reach(V target)
            {
                V delta=target-shoulder;
                float distance=Max(delta.magnitude,.001f);
                V axis=delta/distance;
                // Two-link IK with an outward pole. Allow a little sleeve stretch
                // when the operator leans away from the far grip.
                float along=(distance*distance+upper*upper-lower*lower)/(2*distance);
                // Ease the last part of extension so the elbow never snaps straight.
                float edge=upper*.93f;
                float reach=along<edge?along:upper-(upper-edge)*Exp((edge-along)/(upper-edge));
                float height=Sqrt(Max(.0001f,upper*upper-reach*reach));
                V elbow=shoulder+axis*along+V.ProjectOnPlane(bend,axis).normalized*height;
                Align(sleeve,elbow-shoulder,upper);
                cuff.localPosition=elbow;
                Align(cuff,target-elbow,lower);
            }

            static void Align(Transform part,V axis,float length)
            {
                part.localRotation=Quaternion.FromToRotation(V.forward,axis);
                part.localScale=new V(1,1,axis.magnitude/length);
            }
        }
    }
}
