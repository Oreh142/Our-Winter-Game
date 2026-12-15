using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        // The FBX bones have different roll angles. Apply each gesture in the
        // model's rest axes, then let the animated parent carry its children.
        sealed partial class WorkerRig
        {
            readonly struct Joint
            {
                internal readonly Transform bone;
                readonly Quaternion modelToParent, rest;

                public Joint(Transform model, Transform bone)
                {
                    this.bone=bone;
                    modelToParent=Quaternion.Inverse(bone.parent.rotation)*model.rotation;
                    rest=Quaternion.Inverse(model.rotation)*bone.rotation;
                }

                public void Pose(float x,float y=0,float z=0) => Pose(Quaternion.Euler(x,y,z));
                public void Pose(Quaternion rotation) => bone.localRotation=modelToParent*rotation*rest;
            }

            readonly Joint spine, head, upperL, upperR, elbowL, elbowR, thighL, thighR, kneeL, kneeR, footL, footR;
            readonly Transform model,wristL,wristR;
            readonly Renderer coat;
            readonly WorkerCarry carry;
            readonly MaterialPropertyBlock flash=new MaterialPropertyBlock();
            bool hurt;

            public WorkerRig(FarmArt art,Puppet v)
            {
                model=Object.Instantiate(art.workerModel,v.root,false).transform;
                var pelvis=model.Find("Worker/Root/Pelvis");
                var chest=pelvis.Find("Spine/Chest");
                var neck=chest.Find("Neck/Head");
                var left=chest.Find("Clavicle.L/UpperArm.L");
                var right=chest.Find("Clavicle.R/UpperArm.R");
                spine=new Joint(model,pelvis.Find("Spine"));
                head=new Joint(model,neck);
                upperL=new Joint(model,left);
                upperR=new Joint(model,right);
                elbowL=new Joint(model,left.Find("Forearm.L"));
                elbowR=new Joint(model,right.Find("Forearm.R"));
                thighL=new Joint(model,pelvis.Find("Thigh.L"));
                thighR=new Joint(model,pelvis.Find("Thigh.R"));
                kneeL=new Joint(model,pelvis.Find("Thigh.L/Shin.L"));
                kneeR=new Joint(model,pelvis.Find("Thigh.R/Shin.R"));
                footL=new Joint(model,pelvis.Find("Thigh.L/Shin.L/Foot.L"));
                footR=new Joint(model,pelvis.Find("Thigh.R/Shin.R/Foot.R"));
                coat=model.Find("Oilskin").GetComponent<Renderer>();
                var socket=Node("Fan",model,Up(1.325f));
                socket.SetParent(neck,true);
                v.headgear=new CrewHead(socket,art.HeadPart,model.Find("Hood").GetComponent<Renderer>());
                wristL=left.Find("Forearm.L/Hand.L");
                wristR=right.Find("Forearm.R/Hand.R");
                owner=art;
                carry=new WorkerCarry(art,model,wristR.Find("Grip.R"));
            }

            public Transform Wrist(bool right)=>right?wristR:wristL;

            // Solve each two-bone chain in world space. The wrist target stays
            // below the pack and the pole keeps the elbows outside the coat.
            void Restrain(Transform upper,Transform elbow,Transform hand,int side,float amount)
            {
                Reach(upper,elbow,hand,V(.081f*side,.873f,-.326f),V(side,0,-.75f),amount);
            }

            void Reach(Transform upper,Transform elbow,Transform hand,Vector3 wrist,Vector3 bend,float amount)
            {
                var target=model.TransformPoint(wrist);
                var axis=target-upper.position;
                float a=Vector3.Distance(upper.position,elbow.position);
                float b=Vector3.Distance(elbow.position,hand.position);
                float span=Mathf.Clamp(axis.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
                axis.Normalize();
                float along=(span*span+a*a-b*b)/(2*span);
                var pole=Vector3.ProjectOnPlane(model.rotation*bend,axis).normalized;
                var mid=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
                var reach=Quaternion.FromToRotation(elbow.position-upper.position,mid)*upper.rotation;
                upper.rotation=Quaternion.Slerp(upper.rotation,reach,amount);
                var curl=Quaternion.FromToRotation(hand.position-elbow.position,axis*span-mid)*elbow.rotation;
                elbow.rotation=Quaternion.Slerp(elbow.rotation,curl,amount);
            }

            public void Transit(float sit,float walk,float time,float bound,float look=0)
            {
                ResetSigns();
                carry.Equip(ItemId.None);
                float step=walk*S(time*10);
                model.localPosition=Up(-.39f*sit-.035f*Mathf.Abs(step));
                spine.Pose(5*sit+15*bound+4*walk,step*5,0);
                head.Pose(3*sit+13*bound,Mathf.Clamp(look,-65,65),0);
                thighL.Pose(-87*sit+28*step);thighR.Pose(-87*sit-28*step);
                kneeL.Pose(92*sit+Mathf.Max(0,28*step));kneeR.Pose(92*sit+Mathf.Max(0,-28*step));
                footL.Pose(-5*sit-9*step);footR.Pose(-5*sit+9*step);
                upperL.Pose(Mathf.Lerp(-24*step-21*sit,-34,bound),-18*bound,-4+18*bound);
                upperR.Pose(Mathf.Lerp(24*step-21*sit,-34,bound),18*bound,4-18*bound);
                elbowL.Pose(-14-43*sit);elbowR.Pose(-14-43*sit);
                if(bound>0)
                {
                    Restrain(upperL.bone,elbowL.bone,wristL,-1,bound);
                    Restrain(upperR.bone,elbowR.bone,wristR,1,bound);
                }
            }

            public void Damage(bool active)
            {
                if(hurt==active)return;
                hurt=active;
                flash.SetFloat("_Flash",active?.81f:0);
                coat.SetPropertyBlock(flash);
            }

            public void Walk(Puppet v, Worker p, float clock)
            {
                bool posing=CrewEmotes.Playing(p);
                if(!posing)ResetSigns();
                carry.Equip(posing?ItemId.None:p.Pack.Held.Id);
                float step=v.pace*S(v.phase), breath=S(clock*3.134f);
                float attack=S(Mathf.Clamp01(p.AttackCd/.55f)*Mathf.PI);
                model.localPosition=Up(-.052f*Mathf.Abs(step));
                spine.Pose(v.pace*5+breath,step*6+attack*22,step*2);
                head.Pose(Mathf.Clamp(p.Pitch,-54,54)*.69f-5*v.pace,breath*3,0);
                if(p.HookedBy!=0 || p.DropSpeed>0)
                {
                    float kick=S(clock*12);
                    thighL.Pose(28*kick); thighR.Pose(-28*kick);
                    kneeL.Pose(17); kneeR.Pose(17);
                    footL.Pose(0); footR.Pose(0);
                    upperL.Pose(-108-18*kick,0,-26); upperR.Pose(-146+18*kick,0,26);
                    elbowL.Pose(-12); elbowR.Pose(-12);
                    return;
                }
                thighL.Pose(24*step); thighR.Pose(-24*step);
                float bend=v.pace*(7+10*Mathf.Abs(Mathf.Cos(v.phase)));
                kneeL.Pose(bend+Mathf.Max(0,9*step)); kneeR.Pose(bend+Mathf.Max(0,-9*step));
                footL.Pose(-9*step); footR.Pose(9*step);
                upperL.Pose(-24*step,0,-3);
                elbowL.Pose(-12*v.pace);
                if(posing||p.Pack.Held.Empty)
                {
                    upperR.Pose(18*step-10-72*attack,-38*attack,4-12*attack);
                    elbowR.Pose(-17-13*attack);
                }
                else
                {
                    upperR.Pose(WorkerCarry.Shoulder(step,attack));
                    elbowR.Pose(WorkerCarry.Elbow(attack));
                }
                if(posing)Perform(p);
            }
        }
    }
}
