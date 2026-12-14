using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        sealed class RailRig
        {
            public Transform root, arms, legs;
            public readonly RailSide[] sides={new RailSide(-1),new RailSide(1)};
        }

        RailRig railView;
        Camera railCamera;
        static bool OnRail(Worker p)=>p.RailSeat!=0 || p.FallTime>0;
        static float Ramp(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        RailRig MakeRailRig(Transform parent,bool firstPerson)
        {
            var rig=new RailRig {root=Node(firstPerson?"Fall":"At Rail",parent)};
            rig.arms=Node("Grip",rig.root);
            rig.legs=Node("Boots",rig.root);
            foreach(var limb in rig.sides)
            {
                int s=limb.sign, key=s<0?434:436;
                limb.closed=Shape(key,"Grip",m=>Grasp(m,s,false));
                limb.open=Shape(key+1,"Open Palm",m=>Grasp(m,s,true));
                limb.glove=Part("Mitten",rig.arms,limb.closed);
                limb.hand=limb.glove.GetComponent<MeshFilter>();
                limb.sleeve=Part("Shoulder",rig.arms,Shape(430,"Shoulder",HangingShoulder));
                limb.cuff=Part("Forearm",rig.arms,Shape(431,"Forearm",HangingCuff));
                var mat=firstPerson?skin:fabric;
                limb.thigh=Part("Trousers",rig.legs,Shape(432,"Trousers",HangingThigh),default,mat);
                limb.shin=Part("Boot Shaft",rig.legs,Shape(433,"Boot Shaft",HangingShin),default,mat);
                limb.boot=Part("Boot",rig.legs,Shape(s<0?438:439,"Boot",m=>Shoe(m,s)),default,mat);
            }
            return rig;
        }

        Puppet MakeHanging(Worker p)
        {
            var v=new Puppet {
                root=Node("On Footboard",stage,p.Pos),
                phase=(p.Id%53)*.803f
            };
            v.rail=MakeRailRig(v.root,false);
            v.body=Part("Coat",v.rail.root,Shape(11,"Coat",Coat));
            v.paint=v.body.GetComponent<MeshRenderer>();
            FitHood(v);
            return v;
        }

        static void Span(Transform bone,Vector3 from,Vector3 to,bool arm,float length)
        {
            Vector3 d=to-from;
            bone.localPosition=from;
            bone.localRotation=Quaternion.FromToRotation(arm?Vector3.up:Vector3.down,d);
            bone.localScale=V(1,d.magnitude/length,1);
        }

        static void PlaceLeg(RailSide side,Vector3 hip,Vector3 knee,Vector3 foot,Quaternion shoe)
        {
            Span(side.thigh,hip,knee,false,.374f);
            Span(side.shin,knee,foot,false,.344f);
            side.boot.localPosition=foot;
            side.boot.localRotation=shoe;
        }

        static void Reach(RailSide side,Vector3 shoulder,Vector3 bar,float letGo,float wave)
        {
            int s=side.sign;
            var palm=bar+letGo*V(s*(.253f+.066f*wave),-.184f+.092f*wave,-.185f);
            var turn=Quaternion.Euler(-27*letGo,-s*17*letGo,-s*42*letGo);
            var wrist=palm+turn*V(0,-.038f,-.065f);
            Vector3 delta=wrist-shoulder;
            var bend=Vector3.ProjectOnPlane(V(s*.91f,-.47f,-.7f),delta).normalized;
            float arc=Sqrt(Max(.001f,.30f*.30f-delta.sqrMagnitude*.25f));
            var elbow=(shoulder+wrist)*.5f+bend*arc;
            Span(side.sleeve,shoulder,elbow,true,.30f);
            Span(side.cuff,elbow,wrist,true,.30f);
            side.glove.localPosition=palm;
            side.glove.localRotation=turn;
            bool open=letGo>.09f;
            if(open!=side.released)
            {
                side.hand.sharedMesh=open?side.open:side.closed;
                side.released=open;
            }
        }

        static Vector3 Handrail(int sign)=>V(sign*.401f,1.64f,.32f);

        void AnimateRail(Puppet v,Worker p)
        {
            var rig=v.rail;
            float fall=p.FallTime;
            float t=clock+v.phase;
            float slip=Ramp(0,.68f,fall);
            float spin=Ramp(1.38f,2.84f,fall);
            float swing=S(3.87f*t)+.19f*S(11.19f*t);
            // Match the train's rendered position exactly. Only the joints lag behind it.
            v.root.localPosition=p.Pos;
            v.root.localRotation=Quaternion.Euler(0,p.Yaw,0);
            const float pivot=.86f;
            rig.root.localPosition=Up(pivot);
            rig.root.localRotation=Quaternion.Euler(11*slip-61*spin,15*slip+74*spin,-14*slip-73*spin);
            v.body.localPosition=V(.029f*swing-.027f,.731f-pivot+.017f*S(t*4.1f),-.034f-.027f*S(t*2.7f));
            v.body.localRotation=Quaternion.Euler(4+S(3*t)*2,2*swing,2.7f*swing);
            v.head.localRotation=Quaternion.Euler(-10+4*S(t*2.3f)+31*slip,28+15*S(1.9f*t),-5*swing);
            foreach(var side in rig.sides)
            {
                int s=side.sign;
                float wave=S(t*4.6f+s*1.57f+fall*3);
                Vector3 AtBody(Vector3 offset)=>v.body.localPosition+v.body.localRotation*offset;
                var shoulder=AtBody(V(.254f*s,.451f,.014f));
                Reach(side,shoulder,Handrail(s)-Up(pivot),Ramp(s<0?0:.072f,.33f,fall),wave);
                var hip=AtBody(V(.127f*s,-.008f,.007f));
                var knee=hip+V(s*.048f-.036f,-.34f+.059f*slip*wave,.095f+.076f*wave);
                var ankle=knee+V(-.092f+.056f*swing,-.291f+.047f*wave,-.143f-.1f*slip);
                PlaceLeg(side,hip,knee,ankle,Quaternion.Euler(12+8*wave+11*slip,9*s,8*swing));
            }
        }

        void AnimateRailView(Worker p)
        {
            if(p==null || p.FallTime>=2.8f)
            {
                if(railView!=null && railView.root.gameObject.activeSelf) railView.root.gameObject.SetActive(false);
                return;
            }
            railView??=MakeRailRig(railCamera.transform,true);
            var rig=railView;
            if(!rig.root.gameObject.activeSelf) rig.root.gameObject.SetActive(true);
            float fall=p.FallTime;
            bool holding=fall<.265f, kicking=fall>.08f;
            if(rig.arms.gameObject.activeSelf!=holding) rig.arms.gameObject.SetActive(holding);
            if(rig.legs.gameObject.activeSelf!=kicking) rig.legs.gameObject.SetActive(kicking);
            if(holding)
            {
                float drop=Ramp(0,.265f,fall);
                // Hands stay on the real rail even when looking sideways. The released
                // grip drops below the near edge of the picture as the camera pitches.
                rig.arms.SetPositionAndRotation(p.Pos-railCamera.transform.up*(1.29f*drop),Quaternion.identity);
                foreach(var side in rig.sides)
                {
                    int s=side.sign;
                    // Extend the sleeve past the bottom of the near-field view.
                    // The eyes sit aft of the grip so the elbow clears the centre.
                    var shoulder=V(.221f*s-.143f,.985f+.016f*S(clock*4.21f),.065f);
                    Reach(side,shoulder,Handrail(s),Ramp(0,.149f,fall),S(clock*3.5f));
                }
            }
            if(!kicking) return;
            float halfHeight=Tan(railCamera.fieldOfView*Deg2Rad*.5f);
            float roll=Ramp(1.52f,2.35f,fall);
            rig.legs.localRotation=Quaternion.Euler(0,0,-5+13*roll+4*S(fall*5));
            foreach(var side in rig.sides)
            {
                int s=side.sign;
                float phase=fall*6.3f+s*1.43f;
                float kick=S(phase);
                float early=s>0?Ramp(.11f,.48f,fall)*(1-Ramp(1.17f,1.69f,fall)):0;
                float late=Ramp(s<0?1.64f:1.78f,s<0?2.01f:2.14f,fall)*(1-Ramp(2.6f,2.81f,fall));
                float lift=early+late;
                float depth=1.027f+.06f*Cos(phase);
                float height=-1.63f+(.91f+.121f*kick)*early+(1.14f+.138f*kick)*late;
                var heel=V(s*(.251f+.071f*late)+.097f*S(3.63f*fall)+.043f*kick,
                    depth*halfHeight*height,depth);
                var knee=V(s*.192f+.057f*kick,heel.y-.172f+.091f*lift+.06f*Cos(phase),depth-.347f);
                var hip=V(s*.146f,-.769f-(1-lift)*.78f,.267f);
                var toe=Quaternion.Euler(-67+14*kick,11*s+6*Cos(phase),8*s+11*S(fall*4));
                PlaceLeg(side,hip,knee,heel,toe);
            }
        }
    }
}
