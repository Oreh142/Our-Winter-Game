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
            v.head=Part("Капюшон",v.body,Shape(12,"Капюшон",Hood),Up(.558f));
            v.headgear=new CrewHead(v.head,HeadPart);
        }

        Puppet MakeSeated(Worker p)
        {
            bool tower=p.Seat<=2;
            var v=new Puppet {
                root=Node("Передышка",stage,p.Pos),
                seat=p.Seat, born=frame==1?clock-1:clock,
                phase=(p.Id%73)*.617f
            };
            v.root.localRotation=Quaternion.Euler(0,tower?0:180,0);
            v.body=Part("Плащ",v.root,Shape(422,"Плащ без ранца",m=>Coat(m,false)));
            v.paint=v.body.GetComponent<MeshRenderer>();
            FitHood(v);
            v.armL=Part("Левый рукав",v.body,Shape(423,"Левая рукавица",m=>RestSleeve(m,-1)));
            v.armR=Part("Правый рукав",v.body,Shape(424,"Правая рукавица",m=>RestSleeve(m,1)));
            float deck=tower?.047f:.119f;
            float height=tower?.511f:.600f;
            int first=tower?425:427;
            v.left=Part("Левая нога",v.root,Shape(first,"Левый сапог",m=>RestLeg(m,-1,height-deck)),Up(height));
            v.right=Part("Правая нога",v.root,Shape(first+1,"Правый сапог",m=>RestLeg(m,1,height-deck)),Up(height));
            var disc=Shape(242,"Тень",Disc);
            Part("Полутень",v.root,disc,V(0,height+.004f,0),contact).localScale=V(.36f,1,.225f);
            for(int s=-1;s<=1;s+=2)
                Part("След",v.root,disc,V(.183f*s,deck+.006f,.515f+s*.047f),contact).localScale=V(.124f,1,.184f);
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

        void AnimateSeat(Puppet v,Worker p)
        {
            bool tower=v.seat<=2;
            float age=Mathf.Clamp01((clock-v.born)*3.2f);
            float settle=(1-age)*(1-age);
            float t=clock+v.phase;
            float breath=S(t*2.26f);
            float glance=S(.49f*t)*S(.83f*t);
            float look=Mathf.Clamp(Mathf.DeltaAngle(tower?0:180,p.Yaw),-55,55);
            v.seat=p.Seat;
            if(p.SlideLeft<=0||p.SlideLeft>v.previousSlide+.08f)v.slidePose=p.SlideLeft;
            else v.slidePose=Mathf.MoveTowards(v.slidePose,p.SlideLeft,Time.deltaTime*1.3f);
            v.previousSlide=p.SlideLeft;
            float progress=1-v.slidePose/Farm.SlideDuration;
            bool stuck=p.Seat==p.SlideFrom;
            int side=(tower?1:-1)*(stuck?p.Seat%2==1?1:-1:p.Seat-p.SlideFrom);
            float push=stuck?Farm.PushAmount(progress):0;
            float lift=stuck?push:Mathf.Abs(S(progress*2*Mathf.PI));
            if(p.SlideLeft<=0){lift=push=0;side=0;}
            float swivel=lift*side;
            v.root.localPosition=Farm.SeatPosition(p,v.slidePose)+Up(.047f*lift);
            v.left.localRotation=Quaternion.Euler(lift*6,0,-swivel*13);
            v.right.localRotation=Quaternion.Euler(lift*7,0,swivel*13);
            v.body.localPosition=V(0,(tower?.511f:.600f)+.136f+breath*.004f+.094f*settle,.043f+.059f*settle);
            v.body.localRotation=Quaternion.Euler(3+.71f*breath+12*settle,2.1f*glance,.71f*S(.79f*t));
            v.head.localRotation=Quaternion.Euler(-7+4*S(.84f*t)+Mathf.Clamp(p.Pitch,-32,32)*.43f,
                look*.68f+24*glance,2*S(t));
            v.armL.localRotation=Quaternion.Euler(-2-1.5f*breath-9*settle,0,0);
            v.armR.localRotation=Quaternion.Euler(-1-1.6f*breath-7*settle,0,0);
            v.body.localRotation*=Quaternion.Euler(lift*5,swivel*(stuck?19:9),-swivel*(stuck?14:8));
            v.head.localRotation*=Quaternion.Euler(-5*lift,swivel*28,swivel*8);
            v.armL.localPosition=v.armR.localPosition=Vector3.zero;
            if(push>0){
                // Rotate around the shoulder, so the mitten reaches the neighbour while the coat stays seated.
                Transform arm=side<0?v.armL:v.armR;
                var joint=V(.25f*side,.442f,.016f);
                var resting=V(-.088f*side,-.304f,.353f+side*.019f);
                arm.localRotation=Quaternion.Slerp(arm.localRotation,
                    Quaternion.FromToRotation(resting,V(.408f*side,-.083f,.18f)),push);
                arm.localPosition=joint-arm.localRotation*joint;
            }
        }
    }
}
