using UnityEngine;

namespace Vysota
{
    using static Dye;
    public sealed partial class FarmArt
    {
        Transform HeadPart(Transform owner,string name,Vector3 point,System.Action<Weave> build)
            => Part(name,owner,Shape(build==CrewHead.Rotor?421:420,name,build),point);

        void FitHood(Puppet v)
        {
            v.head=Part("Hood",v.body,Shape(12,"Hood",Hood),Up(.558f));
            v.headgear=new CrewHead(v.head,HeadPart);
        }

        Puppet MakeSeated(Worker p,WorldState w)
        {
            var spot=w.Layout.Seat(p.Seat);
            bool tower=spot.Lookout;
            var v=new Puppet {
                root=Node("Rest",stage,p.Pos),
                seat=p.Seat, born=frame==1?clock-1:clock,
                phase=(p.Id%73)*.617f
            };
            v.root.localRotation=Quaternion.Euler(0,spot.Yaw,0);
            v.body=Part("Coat",v.root,Shape(422,"Coat Without Pack",m=>Coat(m,false)));
            v.paint=v.body.GetComponent<MeshRenderer>();
            FitHood(v);
            v.armL=Part("Left Sleeve",v.body,Shape(423,"Left Mitten",m=>RestSleeve(m,-1)));
            v.armR=Part("Right Sleeve",v.body,Shape(424,"Right Mitten",m=>RestSleeve(m,1)));
            v.protest=Part("Grumble",v.root,Shape(782,"Grumble",ProtestMark));
            v.protest.gameObject.SetActive(false);
            float deck=tower?.047f:.119f;
            float height=tower?.511f:.600f;
            int first=tower?425:427;
            v.left=Part("Left Leg",v.root,Shape(first,"Left Boot",m=>RestLeg(m,-1,height-deck)),Up(height));
            v.right=Part("Right Leg",v.root,Shape(first+1,"Right Boot",m=>RestLeg(m,1,height-deck)),Up(height));
            var disc=Shape(242,"Shadow",Disc);
            Part("Penumbra",v.root,disc,V(0,height+.004f,0),contact).localScale=V(.36f,1,.225f);
            for(int s=-1;s<=1;s+=2)
                Part("Trail",v.root,disc,V(.183f*s,deck+.006f,.515f+s*.047f),contact).localScale=V(.124f,1,.184f);
            return v;
        }

        static void RestLeg(Weave m,int s,float drop)
        {
            var hip=V(s*.111f,.107f,.063f);
            var knee=V(s*.175f,.105f,.421f+s*.029f);
            var foot=V(s*.183f,.086f-drop,.438f+s*.047f);
            Vector3 At(float t)=>Vector3.Lerp(knee,foot,t);
            m.Rod(hip,knee,.123f,.099f,Sea,8);
            m.Oval(knee,V(.099f,.097f,.104f),Sea,8,5);
            m.Rod(knee,At(.42f),.092f,.081f,Sea,8);
            m.Rod(At(.246f),foot,.107f,.077f,Ink,8);
            m.Rod(At(.235f),At(.343f),.112f,.112f,Tar,8);
            m.Box(At(.297f)+V(.109f*s,0,0),V(.022f,.034f,.046f),Brass);
            m.Box(foot+V(0,-.008f,.067f),V(.178f,.133f,.289f),Ink,0,5*s);
            m.Box(foot+V(0,-.066f,.069f),V(.187f,.04f,.299f),Tar,0,5*s);
            m.Box(foot+V(.018f*s,.035f,.134f),V(.151f,.051f,.118f),Ink,0,5*s);
        }

        static void RestSleeve(Weave m,int s)
        {
            var shoulder=V(.25f*s,.442f,.016f);
            var elbow=V(.314f*s,.198f,.138f);
            var palm=V(.162f*s,.138f,.369f+s*.019f);
            m.Oval(shoulder,V(.118f,.115f,.116f),Ochre);
            m.Rod(shoulder,elbow,.114f,.089f,Ochre,8);
            m.Rod(Vector3.Lerp(shoulder,elbow,.32f),Vector3.Lerp(shoulder,elbow,.54f),.111f,.107f,Sand,8);
            m.Oval(elbow,V(.1f,.098f,.096f),Brass);
            m.Rod(elbow,palm,.095f,.072f,Brass,8);
            m.Rod(Vector3.Lerp(elbow,palm,.63f),Vector3.Lerp(elbow,palm,.83f),.087f,.081f,Sea,8);
            m.Oval(palm,V(.077f,.062f,.081f),Cord);
            for(int i=0;i<4;i++)
            {
                var at=palm+V(s*(i-2)*.031f,0,.049f);
                m.Rod(at,at+V(-s*.014f,-.041f,.053f),.021f,.017f,Wood,5);
            }
            m.Oval(palm+V(-s*.064f,-.007f,.013f),V(.028f,.032f,.057f),Wood,6,4);
        }

        // A small enamel comic stress mark at the temple, in world space for photographs.
        static void ProtestMark(Weave m)
        {
            for(int k=0;k<4;k++){
                var q=Quaternion.Euler(0,0,k*90);
                var a=q*V(.021f,.093f,0);
                var b=q*V(.045f,.045f,0);
                var c=q*V(.093f,.021f,0);
                m.Rod(a,b,.015f,.022f,Vermilion,5,245);
                m.Rod(b,c,.022f,.015f,Vermilion,5,245);
            }
        }

        static void Gesture(Transform arm,int side,Vector3 direction,float amount){
            var shoulder=V(.25f*side,.442f,.016f);
            var resting=V(-.088f*side,-.304f,.353f+side*.019f);
            arm.localRotation=Quaternion.Slerp(arm.localRotation,Quaternion.FromToRotation(resting,direction),amount);
            arm.localPosition=shoulder-arm.localRotation*shoulder;
        }

        void AnimateSeat(Puppet v,Worker p,WorldState w)
        {
            var spot=w.Layout.Seat(p.Seat);
            bool tower=spot.Lookout;
            float age=Mathf.Clamp01((clock-v.born)*3.2f);
            float settle=(1-age)*(1-age);
            float t=clock+v.phase;
            float breath=S(t*2.26f);
            float glance=S(.49f*t)*S(.83f*t);
            float look=Mathf.Clamp(Mathf.DeltaAngle(spot.Yaw,p.Yaw),-55,55);
            v.seat=p.Seat;
            if(p.SlideLeft<=0||p.SlideLeft>v.previousSlide+.08f)v.slidePose=p.SlideLeft;
            else v.slidePose=Mathf.MoveTowards(v.slidePose,p.SlideLeft,Time.deltaTime*1.3f);
            v.previousSlide=p.SlideLeft;
            bool stuck=p.Seat==p.SlideFrom;
            float progress=1-v.slidePose/(stuck?BenchSeats.BumpDuration:BenchSeats.SlideDuration);
            int side=(tower?1:-1)*(stuck?p.Seat%2==1?1:-1:p.Seat-p.SlideFrom);
            float push=stuck?BenchSeats.PushAmount(progress):0;
            float lift=stuck?Mathf.Abs(push):Mathf.Abs(S(progress*2*Mathf.PI));
            if(p.SlideLeft<=0){lift=push=0;side=0;}
            float swivel=(stuck?push:lift)*side;
            v.root.localPosition=BenchSeats.SeatPosition(w,p,v.slidePose)+Up(.047f*lift);
            v.left.localRotation=Quaternion.Euler(lift*6,0,-swivel*13);
            v.right.localRotation=Quaternion.Euler(lift*7,0,swivel*13);
            v.body.localPosition=V(0,(tower?.511f:.600f)+.136f+breath*.004f+.094f*settle,.043f+.059f*settle);
            v.body.localRotation=Quaternion.Euler(3+.71f*breath+12*settle,2.1f*glance,.71f*S(.79f*t));
            v.head.localRotation=Quaternion.Euler(-7+4*S(.84f*t)+Mathf.Clamp(p.Pitch,-32,32)*.43f,
                look*.68f+24*glance,2*S(t));
            v.armL.localRotation=Quaternion.Euler(-2-1.5f*breath-9*settle,0,0);
            v.armR.localRotation=Quaternion.Euler(-1-1.6f*breath-7*settle,0,0);
            v.body.localRotation*=Quaternion.Euler(lift*5,swivel*(stuck?-18:9),-swivel*(stuck?18:8));
            v.head.localRotation*=Quaternion.Euler(-5*lift,swivel*(stuck?34:28),swivel*8);
            v.armL.localPosition=v.armR.localPosition=Vector3.zero;
            if(push>0){
                // Tuck the near elbow in. The shoulder, not the hand, makes contact.
                Gesture(side>0?v.armR:v.armL,side,V(-.14f*side,-.22f,.38f),push);
                Gesture(side>0?v.armL:v.armR,-side,V(-.23f*side,-.34f,.21f),push);
            }
            var instigator=BenchSeats.BumpingNeighbour(w,p);
            float since=instigator!=null?BenchSeats.BumpDuration*(1-BenchSeats.ContactAt)-instigator.SlideLeft:-1;
            if(since<0){
                if(v.protest.gameObject.activeSelf)v.protest.gameObject.SetActive(false);
                return;
            }
            // Flinch away, turn to the culprit, throw up the mittens, shake the head twice.
            int toward=(tower?1:-1)*(p.Seat%2==1?1:-1);
            float jolt=Mathf.Sin(Mathf.Clamp01(since/.31f)*Mathf.PI);
            float protest=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.32f,since))*
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(.74f,1.04f,since));
            float shake=S((since-.22f)*22);
            v.body.localPosition+=V(-toward*jolt*.051f,.055f*jolt+.02f*protest,.045f*protest);
            v.body.localRotation*=Quaternion.Euler(-13*jolt+8*protest,toward*protest*27,toward*(17*jolt-6*protest));
            v.head.localRotation=Quaternion.Slerp(v.head.localRotation,
                Quaternion.Euler(7+6*shake,30*toward+shake*17,-11*toward),protest);
            v.right.localRotation*=Quaternion.Euler(-17*jolt-9*protest*(1+shake),0,0);
            v.left.localRotation*=Quaternion.Euler(-13*jolt-7*protest*(1-shake),0,0);
            for(int s=-1;s<=1;s+=2){
                float up=(s==toward?.23f:.09f)+.085f*s*shake;
                Gesture(s>0?v.armR:v.armL,s,V(s*.25f,up,.32f),Mathf.Clamp01(.55f*jolt+protest));
            }
            bool mark=protest>.025f;
            if(v.protest.gameObject.activeSelf!=mark)v.protest.gameObject.SetActive(mark);
            if(mark){
                v.protest.localPosition=V(-toward*.328f,(tower?1.77f:1.86f)+.044f*shake,.24f);
                v.protest.localScale=Vector3.one*(protest*(1.29f+.18f*shake));
                v.protest.localRotation=Quaternion.Euler(0,0,12*shake);
            }
        }
    }
}
