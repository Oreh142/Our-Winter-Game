using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.Dye;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        Transform coach,doorA,doorB,busStep,escort;
        Puppet detainee;
        readonly System.Collections.Generic.List<Puppet> waiting=new();
        Guard firstGuard,secondGuard;
        Transform leftHand,rightHand,ties;
        int lastRun;
        float routeClock;

        void DrawBus(WorldState world,Worker listener)
        {
            if(world.BusRuns.Count>1||waiting.Count>0)WaitingGuests(world);
            var run=BusTrip.Active(world);
            if(run==null)
            {
                SkyRotors();
                if(lastRun==0)return;
                coach.gameObject.SetActive(false);
                if(escort)escort.gameObject.SetActive(false);
                level.Sound?.BusEngine(100,0);
                lastRun=0;
                return;
            }
            if(!coach)
            {
                coach=Part("Route 17",stage,Shape(1700,"Cabin",BusCabin.Build));
                var leaf=Shape(1701,"Sliding door",BusCabin.Door);
                doorA=Part("Front leaf",coach,leaf);
                doorB=Part("Back leaf",coach,leaf);
                busStep=Part("Steps",coach,Shape(1702,"Steps",BusCabin.Steps));
            }
            if(!coach.gameObject.activeSelf)coach.gameObject.SetActive(true);
            var previous=routeClock;
            routeClock=level.One<BusMotion>().Clock;
            var route=run.Vehicle(routeClock);
            coach.SetPositionAndRotation(route.position,route.rotation);
            float open=run.Door(routeClock);
            doorA.localPosition=V(1.44f+open*.107f,0,.31f+open*.628f);
            doorB.localPosition=V(doorA.localPosition.x,0,-doorA.localPosition.z);
            busStep.localPosition=V(.68f+open*.74f,0,0);
            bool crossed(float t)=>lastRun==run.Id&&previous<t&&routeClock>=t;
            float distance=listener==null?100:(listener.Pos-route.position).magnitude;
            float throttle=FlightRotors(run,routeClock);
            level.Sound?.BusEngine(distance,throttle);
            if(distance<18)
            {
                if(crossed(run.Landing)||crossed(run.Close))level.Sound?.Creak();
                if(crossed(run.Takeoff)||run.Pickup&&crossed(run.Landing+3.23f))level.Sound?.Grab();
            }
            if(run.Pickup)CollectPassenger(run);
            else if(escort&&escort.gameObject.activeSelf)escort.gameObject.SetActive(false);
            lastRun=run.Id;
        }

        static float EscortPhase(float t,float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,t));

        // A queued pickup still has a visible guest at its stop. Reuse the rigs
        // across visits and only allocate when two trips actually overlap.
        void WaitingGuests(WorldState w)
        {
            int n=0;
            for(int i=1;i<w.BusRuns.Count;i++)
            {
                var run=w.BusRuns[i];
                if(!run.Pickup)continue;
                if(n==waiting.Count)
                {
                    var rig=new Puppet{root=Node("Waiting guest",stage)};
                    rig.worker=new WorkerRig(this,rig);
                    Footprint(rig.root,.46f);
                    waiting.Add(rig);
                }
                var v=waiting[n++];
                if(!v.root.gameObject.activeSelf)v.root.gameObject.SetActive(true);
                float side=(n%2==0?-1:1)*(2.1f+(n-1)/2*.94f);
                v.root.SetPositionAndRotation(run.Stop+BusPier.Rotation*V(side,0,1.67f),Quaternion.Euler(0,run.Facing,0));
                v.headgear.SetFan(run.Fan);
                v.worker.Transit(0,0,clock,0);
            }
            for(;n<waiting.Count;n++)
                if(waiting[n].root.gameObject.activeSelf)waiting[n].root.gameObject.SetActive(false);
        }

        void CollectPassenger(BusTrip run)
        {
            if(!escort)
            {
                escort=Node("Escort",stage);
                firstGuard=new Guard(this,escort);
                secondGuard=new Guard(this,escort);
                detainee=new Puppet{root=Node("Departing guest",escort)};
                detainee.worker=new WorkerRig(this,detainee);
                Footprint(detainee.root,.46f);
                leftHand=detainee.worker.Wrist(false);
                rightHand=detainee.worker.Wrist(true);
                ties=Part("Wrist binding",escort,Shape(1703,"Restraints",m=>
                {
                    m.Rim(0,1,.026f,.026f,Brass);
                    m.Rim(-.08f,.12f,.085f,.085f,Ink);
                    m.Rim(.88f,1.08f,.085f,.085f,Ink);
                    m.Rim(.055f,.11f,.088f,.088f,Tin);
                    m.Rim(.89f,.945f,.088f,.088f,Tin);
                }));
            }
            if(!escort.gameObject.activeSelf)escort.gameObject.SetActive(true);
            float t=routeClock-run.Landing;
            float turn=EscortPhase(t,2.32f,3.01f),bound=EscortPhase(t,2.52f,3.41f);
            float walk=EscortPhase(t,3.81f,4.12f)*(1-EscortPhase(t,6.19f,6.67f));
            float across=Clamp01((t-3.89f)/2.46f);
            float x=Lerp(BusTrip.StopX,-.87f,across);
            float sit=EscortPhase(t,6.27f,6.75f);
            // Until the bus docks the guest stands still at the marked pickup point.
            var root=detainee.root;
            var pos=V(x,BusTrip.StepHeight(x),0);
            root.position=t<0?run.Stop:coach.TransformPoint(pos);
            root.rotation=(t<0?run.Heading:coach.rotation)*Quaternion.Euler(0,LerpAngle(run.Facing-run.Yaw,-90,turn)+180*sit,0);
            detainee.headgear.SetFan(run.Fan);
            detainee.worker.Transit(sit,walk,t,bound);
            ties.gameObject.SetActive(bound>.48f);
            if(ties.gameObject.activeSelf)Link(ties,leftHand.position,rightHand.position);
            firstGuard.Move(coach,t,1,root,rightHand);
            secondGuard.Move(coach,t,-1,root,leftHand);
        }

        static void Link(Transform part,Vector3 a,Vector3 b)
        {
            part.SetPositionAndRotation(a,Quaternion.FromToRotation(Vector3.up,b-a));
            part.localScale=V(1,Max(.001f,(b-a).magnitude),1);
        }

        // Rigid segments meet at the animated joints. Both guards reach for the
        // actual hand transforms, so the grip follows the moving worker rig.
        sealed class Guard
        {
            readonly Transform root,body;
            readonly Transform[] shoes=new Transform[2];
            readonly Transform[] arms=new Transform[2],forearms=new Transform[2],legs=new Transform[2],boots=new Transform[2];
            const int Olive=0x59613d,Shadow=0x313e31,Khaki=0x939060,Pad=0x29312a;

            public Guard(FarmArt art,Transform parent)
            {
                root=Node("Guard",parent);
                art.Footprint(root,.426f);
                body=art.Part("Field jacket",root,art.Shape(1710,"Uniform",Uniform));
                for(int j=0;j<2;j++)
                {
                    arms[j]=art.Part("Sleeve",parent,art.Shape(1711,"Sleeve",m=>
                    {
                        m.Rim(0,1,.115f,.087f,Olive);
                        m.Rim(.2f,.43f,.117f,.112f,Shadow);
                        m.Rim(.44f,.53f,.113f,.11f,Khaki);
                    }));
                    forearms[j]=art.Part("Glove",parent,art.Shape(1712,"Glove",m=>
                    {
                        m.Rim(0,1,.092f,.066f,Olive);
                        m.Rim(.56f,1.04f,.088f,.072f,Ink);
                        m.Oval(Up(1),V(.078f,.225f,.081f),Pad);
                    }));
                    legs[j]=art.Part("Trousers",parent,art.Shape(1713,"Trousers",m=>
                    {
                        m.Rim(0,1,.131f,.105f,Olive);
                        m.Rim(.21f,.54f,.137f,.13f,Shadow);
                        m.Rim(.74f,1.05f,.121f,.113f,Pad);
                    }));
                    shoes[j]=art.Part("Soles",root,art.Shape(1715,"Soles",m=>
                    {
                        m.Box(V(0,0,.048f),V(.181f,.121f,.299f),Ink);
                        m.Box(V(0,-.046f,.052f),V(.193f,.05f,.314f),0x171721);
                    }));
                    boots[j]=art.Part("Boots",parent,art.Shape(1714,"Boots",m=>
                    {
                        m.Rim(0,.11f,.111f,.12f,Ink);
                        m.Rim(.11f,.72f,.116f,.089f,Pad);
                        m.Rim(.72f,1,.09f,.083f,Ink);
                    }));
                }
            }

            static void Uniform(Weave m)
            {
                m.Rim(-.096f,.5f,.269f,.294f,Olive);
                m.Rim(.45f,.568f,.297f,.184f,Shadow);
                m.Box(V(0,.299f,0),V(.51f,.41f,.535f),Pad);
                m.Box(V(0,.416f,.28f),V(.32f,.108f,.032f),Khaki);
                m.Rim(-.017f,.078f,.288f,.291f,Cord);
                m.Box(V(0,.027f,.29f),V(.116f,.083f,.021f),Brass);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(V(s*.187f,.348f,.254f),V(.071f,.36f,.07f),Olive);
                    m.Box(V(s*.13f,.179f,.285f),V(.218f,.161f,.104f),Shadow);
                    m.Box(V(s*.13f,.221f,.344f),V(.19f,.06f,.034f),Olive);
                    m.Box(V(s*.28f,.474f,0),V(.103f,.047f,.26f),Khaki);
                    m.Box(V(s*.28f,.504f,0),V(.073f,.019f,.093f),RedPatch);
                }
                m.Box(V(0,.28f,-.308f),V(.457f,.42f,.18f),Shadow);
                m.Box(V(0,.402f,-.405f),V(.462f,.096f,.043f),Olive);
                m.Oval(V(0,.722f,.028f),V(.191f,.242f,.196f),Ink,10);
                m.Box(V(0,.738f,.191f),V(.317f,.11f,.088f),0x152231);
                m.Box(V(0,.769f,.239f),V(.271f,.026f,.019f),Tin,32);
                m.Rim(.798f,.941f,.254f,.214f,Olive,12);
                m.Rim(.941f,1.004f,.214f,.13f,Shadow,12);
                m.Rim(.787f,.836f,.266f,.263f,Pad,12);
                m.Box(V(0,.887f,.234f),V(.083f,.079f,.021f),RedPatch,44,0,45);
                m.Rod(V(-.17f,.414f,-.337f),V(-.26f,.86f,-.391f),.018f,.011f,Ink);
            }
            const int RedPatch=0xca4028;

            public void Move(Transform coach,float t,int sign,Transform target,Transform wrist)
            {
                float delay=sign>0?0:.47f;
                float outTime=InverseLerp(.32f+delay,2.11f+delay,t);
                float backTime=InverseLerp(sign>0?3.53f:4.41f,sign>0?5.38f:7.12f,t);
                float progress=outTime-backTime;
                float x=Lerp(.02f,4.54f,progress);
                float outside=EscortPhase(progress,.35f,.88f);
                float z=sign*(outside*.68f+(1-EscortPhase(progress,0,.33f))*1.006f);
                float approach=EscortPhase(t,1.68f+delay,2.3f+delay);
                float returnHome=EscortPhase(t,sign>0?3.42f:3.8f,sign>0?3.86f:4.42f);
                float yaw=Lerp(90,90*sign+90,approach);
                yaw=LerpAngle(yaw,-90,returnHome);
                float grasp=EscortPhase(t,2.42f,2.99f)*(1-EscortPhase(backTime,0,.115f));
                var feet=coach.TransformPoint(V(x,BusTrip.StepHeight(x),z));
                root.SetPositionAndRotation(feet,coach.rotation*Quaternion.Euler(0,yaw,0));
                float walk=Clamp01(Min(progress,1-progress)*8);
                float cycle=(t-delay)*10.7f;
                body.localPosition=Up(.876f-.102f*grasp-.039f*walk*Abs(Sin(cycle)));
                body.localRotation=Quaternion.Euler(7*walk+22*grasp,0,0);
                for(int j=0;j<2;j++)
                {
                    int side=j==0?-1:1;
                    float swing=side*walk*Sin(cycle);
                    var hip=body.TransformPoint(V(side*.138f,0,0));
                    var boot=root.TransformPoint(V(side*.152f,.071f+walk*.132f*Max(0,side*Cos(cycle)),.315f*swing));
                    shoes[j].position=boot;
                    var knee=(hip+boot)*.5f+root.forward*(.106f+.088f*grasp);
                    Link(legs[j],hip,knee);
                    Link(boots[j],knee,boot);
                    var shoulder=body.TransformPoint(V(side*.298f,.426f,0));
                    var hand=root.TransformPoint(V(side*.333f,.856f,.15f-.245f*swing));
                    var hold=Vector3.Lerp(wrist.position,target.position+target.up*1.218f,.27f);
                    hand=Vector3.Lerp(hand,hold,grasp*(side==sign?.95f:.75f));
                    hand=shoulder+Vector3.ClampMagnitude(hand-shoulder,.696f);
                    var elbow=(hand+shoulder)*.5f-root.forward*.139f+root.right*(side*.073f);
                    Link(arms[j],shoulder,elbow);
                    Link(forearms[j],elbow,hand);
                }
            }
        }
    }
}
