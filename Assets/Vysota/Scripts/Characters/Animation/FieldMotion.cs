using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        static float S(float value) => Mathf.Sin(value);

        static void Follow(Puppet v,Vector3 target,float yaw,float speed)
        {
            var t=v.root;
            float dt=Mathf.Min(Time.deltaTime,.1f);
            var old=t.localPosition;
            t.localPosition=(target-old).sqrMagnitude>100 ? target :
                Vector3.SmoothDamp(old,target,ref v.velocity,.085f,240f,dt);
            float distance=(old-t.localPosition).magnitude;
            float fraction=dt>0?Mathf.Clamp01(distance/(dt*speed)):0;
            v.pace=Mathf.MoveTowards(v.pace,fraction,dt*6);
            v.phase+=Mathf.Min(distance,speed*dt)*3.8f;
            t.localRotation=Quaternion.Slerp(t.localRotation,Quaternion.Euler(0,yaw,0),1-Mathf.Exp(-22*dt));
        }

        public bool HideHands;
        public bool Pouring {get;private set;}
        bool attacking;
        float handTime, handKick;
        int previousHealth;
        Transform swipe;
        Material streak;
        bool sowing, watered;
        readonly Vector3[] grains=new Vector3[7];
        Vector3 splash;
        readonly Transform[] drops=new Transform[14];
        public void UseTool(IServerCall cmd,bool pour,Vector3 point,bool accepted)
        {
            attacking=cmd is AttackRequest;
            // A missed swing keeps its arc but has a lighter impact.
            hand.ImpactStrength=attacking && !accepted ? .12f/.61f : 1f;
            Pouring=pour;
            watered=false;
            sowing=accepted && cmd is UseRequest use && !pour && use.tool<=Tool.Moon && use.siteId!=0;
            if(sowing)
            {
                var center=point;
                for(int i=0;i<grains.Length;i++) grains[i]=center+Turn(i*2.4f,.189f+.047f*i,.145f);
            }
            splash=point+Up(.23f);
        }
        void Spray(float t)
        {
            if(Pouring && !watered && t>.57f)
            {
                effects.Flurry(splash,Mote.Drop,9,1.29f,1.36f);
                watered=true;
            }
            for(int i=0;i<drops.Length;i++){
                if(!drops[i]&&!Pouring)break;
                if(!drops[i]){
                    var mesh=Shape(i%3==0?295:296,"Water",m=>m.Oval(Vector3.zero,V(.015f,.024f,.016f),i%3==0?Mist:Pool,5,3,111));
                    drops[i]=Part("Droplet",stage,mesh);
                }
                float f=(t-.32f-i*.023f)/.35f;
                bool show=Pouring&&f>0&&f<1;
                if(drops[i].gameObject.activeSelf!=show)drops[i].gameObject.SetActive(show);
                if(!show)continue;
                var tip=hand.Spout.position;
                drops[i].position=Vector3.Lerp(tip,splash+Turn(2.4f*i,.37f),f)+Up(.86f*f*(1-f));
                drops[i].localScale=Vector3.one*(.5f+f*1.5f);
            }
        }
        readonly Transform[] seeds=new Transform[7];

        void SetupSwipe()
        {
            streak=new Material(skin) {name="Glint",renderQueue=2490};
            streak.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            streak.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            swipe=Part("Swing",hand.Edge,Shape(290,"Sickle Trail",m=>{
                var center=V(.201f,-.102f,.011f);
                Vector3 P(float t,float width)
                {
                    float a=(133f-89f*t)*Mathf.Deg2Rad;
                    float r=.31f-width*(1-t);
                    return center+V(Mathf.Cos(a)*r,Mathf.Sin(a)*r,t*.089f);
                }
                for(int i=0;i<12;i++)
                {
                    float a=i/12f,b=(i+1)/12f;
                    m.Quad(P(a,0),P(a,.007f),P(b,.007f),P(b,0),Wax,240,true);
                    m.Quad(P(a,.011f),P(a,.034f),P(b,.034f),P(b,.011f),Tin,155,true);
                }
            }),default,streak);
            swipe.localRotation=Quaternion.Inverse(hand.Edge.rotation)*wrist.rotation;
            swipe.gameObject.SetActive(false);
            var grain=Shape(291,"Grain",m=>m.Oval(Vector3.zero,V(.017f,.029f,.017f),Ochre,5,3,151));
            for(int j=0;j<seeds.Length;j++)
            {
                seeds[j]=Part("Seed",stage,grain);
                seeds[j].gameObject.SetActive(false);
            }
        }

        void Scatter(float swing,bool visible)
        {
            for(int j=0;j<seeds.Length;j++)
            {
                float t=(swing-.34f-.031f*j)/.45f;
                var grain=seeds[j];
                bool show=visible && sowing && t>0 && t<1;
                if(grain.gameObject.activeSelf!=show) grain.gameObject.SetActive(show);
                if(!show)continue;
                grain.position=Vector3.Lerp(hand.SeedLip.position,grains[j],t)+Up(1.43f*t*(1-t));
                grain.localRotation=Quaternion.Euler(461*t,j*87,171*t);
            }
        }

        void AnimateHand(float move,float swing,Worker worker)
        {
            bool active=!HideHands && worker!=null && !CrewEmotes.Playing(worker) && !worker.OnBus && !worker.Tractor && worker.Snag==0 && !RescueLines.Guided(worker) && worker.Hp>0 && !worker.Flying && worker.Seat==0;
            bool riding=active && OnRail(worker);
            AnimateRailView(riding?worker:null);
            bool show=active && !riding;
            if(wrist.gameObject.activeSelf!=show) wrist.gameObject.SetActive(show);
            if(!show)
            {
                if(drops[0]){Pouring=false;Spray(0);}
                Scatter(0,false);
                previousHealth=0;
                return;
            }
            if(swing<=0){attacking=false;Pouring=false;sowing=false;}
            if(worker.Hp<previousHealth)handKick=1;
            previousHealth=worker.Hp;
            handKick=Mathf.MoveTowards(handKick,0,Time.deltaTime*4.4f);
            handTime=swing;
            hand.Equip(worker.Pack.Held,attacking,swing);
            walking=Mathf.MoveTowards(walking,Mathf.Clamp01(move),Time.deltaTime*4.7f);
            stride+=Time.deltaTime*(7.17f+5.5f*walking);
            float drag=S(clock*1.97f);
            float step=S(stride)*walking;
            float settle=handKick*handKick;
            // Blender animates the arm relative to this camera-space origin.
            wrist.localPosition=V(.30f+.013f*step,-.165f+.0031f*drag-.011f*S(stride*2)*walking-.063f*settle,
                .435f-.035f*settle);
            wrist.localRotation=Quaternion.Euler(step*3+13*settle,0,1.3f*drag-2.9f*step-18*settle);
        }

        Puppet MakeWorker(Worker worker,WorldState w)
        {
            if(OnRail(worker)) return MakeHanging(worker);
            if(worker.Seat>0) return MakeSeated(worker,w);
            var v=new Puppet { root=Node("Foreman",stage,worker.Pos),born=clock };
            int seat=BenchSeats.DisplacedFrom(w,worker);
            if(seat!=0)
            {
                v.windStart=w.Layout.Seat(seat).Point(seat);
                v.impulse=1;
            }
            v.root.localRotation=Quaternion.Euler(0,worker.Yaw,0);
            Footprint(v.root,.475f);
            v.worker=new WorkerRig(this,v);
            return v;
        }

        void AnimateWorker(Puppet v,Worker p,WorldState w)
        {
            bool alive=p.Hp>0 && !p.Tractor && !p.Flying && p.FallTime<2.8f;
            if(v.root.gameObject.activeSelf!=alive) v.root.gameObject.SetActive(alive);
            if(!alive) return;
            v.headgear.SetFan(p.Fan,p.Speaking);
            v.headgear.Tick(clock+(p.Id%31)*.31f);
            if(v.worker!=null) v.worker.Damage(p.HurtCd>.78f);
            else v.paint.sharedMaterial=p.HurtCd>.78f?hitFlash:fabric;
            if(v.rail!=null){AnimateRail(v,p);return;}
            if(v.seat!=0){AnimateSeat(v,p,w);return;}
            if(p.OnBus)
            {
                var ride=BusTrip.Active(w).Rider(p,routeClock);
                v.root.SetPositionAndRotation(ride.Position,ride.Rotation);
                v.worker.Transit(ride.Sit,ride.Walk,routeClock,0,Mathf.DeltaAngle(ride.Rotation.eulerAngles.y,p.Yaw));
                return;
            }
            if(v.impulse>0)
            {
                float u=Mathf.Clamp01((clock-v.born)/.4f);
                float lift=Mathf.Sin(Mathf.PI*u);
                v.root.localPosition=Vector3.Lerp(v.windStart,p.Pos,u)+Vector3.up*(.34f*lift);
                v.root.localRotation=Quaternion.Euler(-17*lift,p.Yaw,12*lift);
                v.worker.Transit(1-Mathf.Clamp01(u*2),lift,clock,0);
                if(u>=1)v.impulse=0;
                return;
            }
            Follow(v,p.Pos,p.Yaw,4.7f);
            v.worker.Walk(v,p,clock);
        }
    }
}
