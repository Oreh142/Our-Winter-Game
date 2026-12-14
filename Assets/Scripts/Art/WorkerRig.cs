using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        // The FBX bones have different roll angles. Apply each gesture in the
        // model's rest axes, then let the animated parent carry its children.
        sealed class WorkerRig
        {
            readonly struct Joint
            {
                readonly Transform bone;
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
            readonly Transform model;
            readonly Renderer coat;
            readonly MeshFilter heldMesh;
            readonly HandRig props;
            readonly SpriteRenderer carried;
            ItemId shown=ItemId.None;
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
                var socket=Node("Ветерок",model,Up(1.325f));
                socket.SetParent(neck,true);
                v.headgear=new CrewHead(socket,art.HeadPart,model.Find("Hood").GetComponent<Renderer>());
                var grip=right.Find("Forearm.R/Hand.R/Grip.R");
                var tool=Object.Instantiate(Resources.Load<GameObject>("Field/HandTool"),grip,false).transform;
                tool.rotation=model.rotation*Quaternion.Euler(38,138,4)*tool.localRotation;
                props=art.hand;
                heldMesh=tool.GetComponent<MeshFilter>();
                tool.gameObject.SetActive(false);
                carried=CarriedSprite(grip);
                carried.transform.rotation=model.rotation*Quaternion.Euler(0,40,20);
                carried.transform.localPosition=new Vector3(0,.1f,0);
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
                var held=p.Pack.Held.Id;
                if(shown!=held)
                {
                    shown=held;
                    var mesh=props.PropMesh(held);
                    heldMesh.sharedMesh=mesh;
                    heldMesh.gameObject.SetActive(mesh!=null);
                    bool visible=held!=ItemId.None&&!mesh;
                    if(visible)SetSprite(carried,held,.27f);
                    carried.gameObject.SetActive(visible);
                }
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
                upperR.Pose(18*step-10-72*attack,-38*attack,4-12*attack);
                elbowL.Pose(-12*v.pace); elbowR.Pose(-17-13*attack);
            }
        }
    }
}
