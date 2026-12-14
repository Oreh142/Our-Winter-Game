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
        float equip, handKick;
        int previousHealth;
        Transform swipe;
        Material streak;
        bool assembling, sowing, watered;
        Tool packet;
        readonly Vector3[] grains=new Vector3[7];
        Vector3 splash;
        readonly Transform[] drops=new Transform[14];
        public void UseTool(FarmCommand cmd,bool pour,Vector3 point)
        {
            attacking=cmd.Action==Verb.Attack;
            Pouring=pour;
            watered=false;
            packet=cmd.Tool;
            assembling=!attacking && !pour && (cmd.Tool==Tool.Beacon || cmd.Tool==Tool.Sprinkler);
            sowing=cmd.Action==Verb.Use && !pour && cmd.Tool<=Tool.Moon && cmd.Target==0;
            if(sowing)
            {
                var center=WorldQuery.Snap(cmd.Point);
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
                    var mesh=Shape(i%3==0?295:296,"Вода",m=>m.Oval(Vector3.zero,V(.015f,.024f,.016f),i%3==0?Mist:Pool,5,3,111));
                    drops[i]=Part("Капля",stage,mesh);
                }
                float f=t*2.1f-.4f-i*.059f;
                bool show=Pouring&&f>0&&f<1;
                if(drops[i].gameObject.activeSelf!=show)drops[i].gameObject.SetActive(show);
                if(!show)continue;
                var tip=wrist.TransformPoint(V(-.269f,.064f,.126f));
                drops[i].position=Vector3.Lerp(tip,splash+Turn(2.4f*i,.37f),f)+Up(.86f*f*(1-f));
                drops[i].localScale=Vector3.one*(.5f+f*1.5f);
            }
        }
        readonly Transform[] seeds=new Transform[7];

        void SetupSwipe()
        {
            streak=new Material(skin) {name="Блик",renderQueue=2490};
            streak.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            streak.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            swipe=Part("Взмах",wrist,Shape(290,"След серпа",m=>{
                var center=V(.011f,-.021f,.053f);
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
            swipe.gameObject.SetActive(false);
            var grain=Shape(291,"Зерно",m=>m.Oval(Vector3.zero,V(.017f,.029f,.017f),Ochre,5,3,151));
            for(int j=0;j<seeds.Length;j++)
            {
                seeds[j]=Part("Зёрнышко",stage,grain);
                seeds[j].gameObject.SetActive(false);
            }
        }

        void Scatter(float swing,bool visible)
        {
            for(int j=0;j<seeds.Length;j++)
            {
                float t=(swing-.133f-.034f*j)*1.59f;
                var grain=seeds[j];
                bool show=visible && sowing && t>0 && t<1;
                if(grain.gameObject.activeSelf!=show) grain.gameObject.SetActive(show);
                if(!show)continue;
                grain.position=Vector3.Lerp(wrist.TransformPoint(V(-.045f,.193f,.015f)),grains[j],t)+Up(1.43f*t*(1-t));
                grain.localRotation=Quaternion.Euler(461*t,j*87,171*t);
            }
        }

        void AnimateHand(Tool tool,float move,float swing,Worker worker,int quality)
        {
            bool active=!HideHands && worker!=null && !worker.Tractor && worker.Snag==0 && !RescueLines.Guided(worker) && worker.Hp>0 && !worker.Flying && worker.Seat==0;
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
            if(swing<=0){attacking=false;Pouring=false;assembling=false;sowing=false;}
            if(worker.Hp<previousHealth) handKick=1;
            previousHealth=worker.Hp;
            handKick=Mathf.MoveTowards(handKick,0,Time.deltaTime*4.4f);
            equip=Mathf.MoveTowards(equip,0,Time.deltaTime*6.8f);
            float sweep=Mathf.InverseLerp(.135f,.413f,swing);
            bool slash=attacking && sweep>0 && sweep<1;
            if(swipe.gameObject.activeSelf!=slash) swipe.gameObject.SetActive(slash);
            if(slash) streak.SetFloat("_Opacity",.57f*S(sweep*Mathf.PI));
            if(!sowing) Scatter(0,false);
            if(attacking)tool=Tool.Sickle;
            if(sowing)tool=packet;
            int next=Pouring?298:sowing?383+(int)tool:340+10*Mathf.Clamp(quality,0,WorldQuery.MaxSickle)+(int)tool;
            if(heldId!=next) Equip(tool,next,quality);
            walking=Mathf.MoveTowards(walking,Mathf.Clamp01(move),Time.deltaTime*4.7f);
            stride+=Time.deltaTime*(7.17f+5.5f*walking);
            float drag=S(clock*1.97f);
            float step=S(stride)*walking;
            // Swift downstroke, momentary stop on contact, slower recovery.
            float draw=S(Mathf.PI*Mathf.Clamp01(swing/.211f));
            float strike=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.092f,.297f,swing));
            float back=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.351f,.997f,swing));
            float recoil=S(Mathf.PI*Mathf.InverseLerp(.299f,.529f,swing));
            float thrust=strike*(1-back);
            float sway=.013f*step;
            if(Pouring){
                float tilt=Mathf.Sin(swing*Mathf.PI);
                wrist.localPosition=V(.285f-.033f*tilt,-.13f+.081f*tilt,.37f+.092f*tilt);
                wrist.localRotation=Quaternion.Euler(0,4,41*tilt);
                Spray(swing);return;
            }
            if(drops[0])Spray(0);
            if(sowing)
            {
                float tilt=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.051f,.293f,swing))*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.548f,.97f,swing)));
                wrist.localPosition=V(.247f-.109f*tilt,-.171f+.063f*tilt,.341f+.081f*tilt);
                wrist.localRotation=Quaternion.Euler(23*tilt,6,108*tilt+5*S(swing*27)*tilt);
                Scatter(swing,true);
                return;
            }
            float reach=attacking?.314f:assembling?.107f:.239f;
            float twist=attacking?69:assembling?12:47;
            float down=assembling?34:attacking?10:17;
            float settle=handKick*handKick;
            wrist.localPosition=V(.237f+sway+.058f*draw-reach*thrust+.036f*recoil,
                -.174f+.0031f*drag-.011f*S(stride*2)*walking+.056f*draw-.017f*thrust
                    -.119f*equip-.063f*settle+.013f*recoil,
                .356f-.037f*draw+.121f*thrust-.046f*recoil-.035f*settle);
            wrist.localRotation=Quaternion.Euler(down*thrust+step*3-12*recoil-19*draw+13*settle,
                -25*thrust+draw*13-7*equip,-6+2*drag-2.9f*step+twist*thrust-26*draw-9*recoil-18*settle);
        }

        void Equip(Tool tool,int next,int quality)
        {
            if(heldId>=0 && !attacking && !Pouring && !sowing) equip=1;
            heldId=next;
            held.sharedMesh=Shape(heldId,"Рукавица",m=>FarmerHand(m,tool,Pouring,sowing,quality));
        }

        Puppet MakeWorker(Worker worker)
        {
            if(OnRail(worker)) return MakeHanging(worker);
            if(worker.Seat>0) return MakeSeated(worker);
            var v=new Puppet { root=Node("Бригадир",stage,worker.Pos) };
            v.root.localRotation=Quaternion.Euler(0,worker.Yaw,0);
            Footprint(v.root,.475f);
            v.body=Part("Плащ",v.root,Shape(11,"Плащ",Coat),Up(.765f));
            v.paint=v.body.GetComponent<MeshRenderer>();
            FitHood(v);
            v.left=Part("Левый сапог",v.root,Shape(13,"Сапог",m=>Limb(m,false)),V(-.119f,.766f,0));
            v.right=Part("Правый сапог",v.root,meshes[13],V(.119f,.766f,0));
            v.armL=Part("Левый рукав",v.body,Shape(14,"Рукав",m=>Limb(m,true)),V(-.286f,.477f,0));
            v.armR=Part("Правый рукав",v.body,Shape(15,"Серп",m=>Limb(m,true,true)),V(.286f,.477f,0));
            return v;
        }

        void AnimateWorker(Puppet v,Worker p,WorldState w)
        {
            bool alive=p.Hp>0 && !p.Tractor && !p.Flying && p.FallTime<2.8f;
            if(v.root.gameObject.activeSelf!=alive) v.root.gameObject.SetActive(alive);
            if(!alive) return;
            v.headgear.SetFan(p.Fan,p.Speaking);
            v.headgear.Tick(clock+(p.Id%31)*.31f);
            v.paint.sharedMaterial=p.HurtCd>.78f?hitFlash:fabric;
            if(v.rail!=null){AnimateRail(v,p);return;}
            if(v.seat!=0){AnimateSeat(v,p,w);return;}
            Follow(v,p.Pos,p.Yaw,4.7f);
            float step=v.pace*S(v.phase);
            float breathing=S(clock*3.134f);
            float attack=S(Mathf.Clamp01(p.AttackCd/.55f)*Mathf.PI);
            v.body.localPosition=Up(.768f+.039f*Mathf.Abs(step)+.012f*breathing);
            v.body.localRotation=Quaternion.Euler(v.pace*6,step*6+attack*22,step*2.7f);
            v.head.localRotation=Quaternion.Euler(Mathf.Clamp(p.Pitch,-54,54)*.69f-5*v.pace,breathing*3,0);
            if(p.HookedBy!=0||p.DropSpeed>0){
                float kick=S(clock*12);
                v.left.localRotation=Quaternion.Euler(32*kick,0,0);
                v.right.localRotation=Quaternion.Euler(-32*kick,0,0);
                v.armL.localRotation=Quaternion.Euler(-108-18*kick,0,-26);
                v.armR.localRotation=Quaternion.Euler(-146+18*kick,0,26);
                return;
            }
            v.left.localRotation=Quaternion.Euler(step*34,0,0);
            v.right.localRotation=Quaternion.Euler(-step*34,0,0);
            v.armL.localRotation=Quaternion.Euler(-step*32,0,-8);
            v.armR.localRotation=Quaternion.Euler(step*19-18-75*attack,-49*attack,8-13*attack);
        }

        Puppet MakeBeast(Beast b)
        {
            if(b.Kind==BeastKind.Leviathan)
            {
                var walker=MakeLeviathan(b);
                AddTelegraph(walker);
                return walker;
            }
            bool bell=b.Kind==BeastKind.Bell, reaper=b.Kind==BeastKind.Reaper;
            bool wisp=b.Kind==BeastKind.Wisp;
            Vector3 size=bell?V(1.97f,3.39f,1.92f):reaper?V(1.74f,3.94f,1.62f):
                         wisp?V(.86f,1.62f,.88f):V(1.08f,.819f,1.161f);
            var v=Entity(b.Kind.ToString(),b.Id,b.Pos,size,wisp?.32f:0);
            v.root.localRotation=Quaternion.Euler(0,b.Yaw,0);
            Footprint(v.root, (bell || reaper) ? 1.188f : .607f);
            var mesh=b.Kind switch {
                BeastKind.Mite=>Shape(100,"Клещевой привод",Crawler),
                BeastKind.Wisp=>Shape(101,"Катушка",Induction),
                BeastKind.Bell=>Shape(102,"Набат",Belfry),
                _=>Shape(103,"Молотилка",Harvester)
            };
            v.body=Part("Панцирь",v.root,mesh);
            v.paint=v.body.GetComponent<MeshRenderer>();
            v.kind=b.Kind;
            if(wisp)
            {
                v.head=Part("Электроды",v.body,Shape(110,"Кабели",m=>Veil(m,false)));
                v.rotorL=Part("Винт",v.body,Shape(123,"Крыльчатка",Impeller),Up(.402f));
                v.bolt=Part("Разряд",v.root,Shape(124,"Разряд",Arc));
                v.bolt.gameObject.SetActive(false);
            }
            else if(reaper)
            {
                v.left=Part("Крыло Л",v.body,Shape(111,"Плечо Л",m=>UpperArm(m,-1)),V(-.443f,.432f,0));
                v.right=Part("Крыло П",v.body,Shape(112,"Плечо П",m=>UpperArm(m,1)),V(.443f,.432f,0));
                v.armL=Part("Рычаг Л",v.left,Shape(126,"Локоть Л",m=>Forearm(m,-1)),Elbow(-1));
                v.armR=Part("Рычаг П",v.right,Shape(127,"Локоть П",m=>Forearm(m,1)),Elbow(1));
                var disk=Shape(128,"Маховик",FlyWheel);
                v.rotorL=Part("Диск Л",v.armL,disk,Arbor(-1)-Up(.192f));
                v.rotorR=Part("Диск П",v.armR,disk,Arbor(1)-Up(.192f));
                v.strip=Part("Рывок",v.root,Shape(121,"Рывок",m=>DangerArea(m,true)));
                v.cap=Part("Начало рывка",v.root,Shape(120,"Удар",m=>DangerArea(m,false)));
            }
            else
            {
                int key=bell?115:113;
                v.left=Part("Опора Л",v.root,Shape(key,"Опора Л",m=>Legs(m,bell,-1)));
                v.right=Part("Опора П",v.root,Shape(key+1,"Опора П",m=>Legs(m,bell,1)));
            }
            if(bell)
            {
                v.rotorL=Part("Контргруз",v.body,Shape(128,"Маховик",FlyWheel),Up(1.035f));
                v.rotorL.localScale=Vector3.one*.887f;
            }
            if(b.Kind==BeastKind.Mite)
            {
                v.armL=Part("Захват Л",v.body,Shape(129,"Захват Л",m=>ClampJaw(m,-1)),V(-.183f,-.08f,.26f));
                v.armR=Part("Захват П",v.body,Shape(130,"Захват П",m=>ClampJaw(m,1)),V(.183f,-.08f,.26f));
            }
            Vector3 lens=bell?V(0,.486f,.784f):reaper?V(0,1.011f,.443f):wisp?V(0,.006f,.418f):V(0,.078f,.415f);
            v.sensor=Part("Зрачок",v.body,Shape(131,"Лампа",m=>m.Oval(Vector3.zero,V(1,1,.655f),Wax,8,4,250)),lens);
            AddTelegraph(v);
            v.lastHp=b.Hp;
            return v;
        }

        void AddTelegraph(Puppet v)
        {
            v.focus=Part("Отсчёт",v.root,Shape(132,"Отсчёт",m=>m.Band(Vector3.zero,1,.044f,Lamp,234,32,true)));
            v.warning=Part("Зона удара",v.root,Shape(120,"Удар",m=>DangerArea(m,false)));
        }

        void Telegraph(Puppet v,Beast b)
        {
            bool imminent=b.Intent==Intent.Windup;
            if(imminent && !v.winding)
            {
                v.windStart=b.Pos;
                v.wait=Mathf.Max(.055f,b.Timer);
            }
            v.focus.gameObject.SetActive(imminent);
            v.warning.gameObject.SetActive(imminent);
            bool corridor=v.strip && (v.walker==null || (b.Aim-b.Pos).sqrMagnitude>.1f);
            if(v.strip)
            {
                v.cap.gameObject.SetActive(imminent && corridor);
                v.strip.gameObject.SetActive(imminent && corridor);
            }
            if(imminent)
            {
                // Keep the cue above raised beds and the platform.
                var lift=Up(.194f+.008f*S(clock*18));
                v.focus.position=b.Aim+lift+Up(.028f);
                float radius=b.Radius*Mathf.Lerp(.08f,1,Mathf.Clamp01(b.Timer/v.wait));
                v.focus.localScale=V(radius,1,radius);
                v.focus.rotation=Quaternion.Euler(0,-clock*142,0);
                v.warning.position=b.Aim+lift;
                v.warning.localScale=V(b.Radius,1,b.Radius);
                v.warning.rotation=Quaternion.Euler(0,clock*67,0);
                if(corridor)
                {
                    var delta=b.Aim-b.Pos;
                    v.cap.position=b.Pos+lift;
                    v.cap.localScale=v.warning.localScale;
                    v.strip.position=b.Pos+lift;
                    v.strip.localScale=V(b.Radius,1,delta.magnitude);
                    if(delta.sqrMagnitude>.0001f) v.strip.rotation=Quaternion.LookRotation(delta);
                }
            }
            if(v.winding && b.Intent==Intent.Recover)
            {
                v.recovery=1;
                if(v.walker!=null) LeviathanImpact(v,b);
                else Impact(v,b);
            }
            v.winding=imminent;
        }

        void AnimateBeast(Puppet v,Beast b)
        {
            if(v.walker!=null) FollowLeviathan(v,b);
            else Follow(v,b.Pos,b.Yaw,2.3f);
            Telegraph(v,b);
            if(v.walker!=null) { AnimateLeviathan(v,b); return; }
            float dt=Mathf.Min(.1f,Time.deltaTime);
            float idle=clock*2.21f+b.Id*.367f;
            float charge=v.winding ? 1-Mathf.Clamp01(b.Timer/Mathf.Max(.05f,v.wait)) : 0;
            v.recovery=Mathf.MoveTowards(v.recovery,0,dt*3.4f);
            float clang=v.recovery;
            float lean=S(v.phase)*v.pace;
            bool bell=b.Kind==BeastKind.Bell;
            bool giant=WorldQuery.Boss(b.Kind);
            if(v.lastHp>b.Hp)
            {
                v.impulse=1;
                var source=v.sensor.position;
                effects.Flurry(source,Mote.Spark,giant?11:7,3.1f,2.9f);
                effects.Flurry(source,Mote.Scrap,giant?5:3,1.81f,2.07f);
            }
            v.lastHp=b.Hp;
            v.impulse=Mathf.MoveTowards(v.impulse,0,dt*5.6f);
            float flinch=v.impulse*v.impulse;
            v.paint.sharedMaterial=flinch>.37f?hitFlash:fabric;
            float glow=(giant?.072f:.036f)*(1+charge*2.7f+.27f*S(idle*5+charge*23));
            v.sensor.localScale=V(glow,glow,glow);
            float revs=b.Kind==BeastKind.Wisp?610:bell?42:193;
            v.angular=Mathf.Repeat(v.angular+dt*revs*(1+v.pace*.52f+charge*2.7f+clang*1.47f),360);

            if(b.Kind==BeastKind.Wisp)
            {
                v.body.localPosition=Up(1.255f+.143f*S(idle*1.47f)+.407f*charge-.24f*clang);
                v.body.localRotation=Quaternion.Euler(8+7*v.pace+18*charge-11*flinch,6*S(idle*1.14f),7*S(idle)+12*flinch);
                v.head.localRotation=Quaternion.Euler(15+15*v.pace,clock*36,9*S(idle));
                v.rotorL.localRotation=Quaternion.Euler(0,v.angular,0);
                bool discharging=clang>.21f || charge>.79f;
                if(v.bolt.gameObject.activeSelf!=discharging) v.bolt.gameObject.SetActive(discharging);
                if(discharging)
                {
                    Vector3 from=v.sensor.position;
                    Vector3 delta=b.Aim+Up(.18f)-from;
                    v.bolt.position=from;
                    v.bolt.rotation=Quaternion.LookRotation(delta)*Quaternion.Euler(0,0,47*Mathf.Floor(clock*24));
                    float size=clang>0?1.4f*clang:.39f;
                    v.bolt.localScale=V(size,size,delta.magnitude);
                }
            }
            else if(b.Kind==BeastKind.Reaper)
            {
                v.body.localPosition=Up(1.928f+.115f*S(idle*1.14f)-.22f*charge-.237f*clang);
                v.body.localRotation=Quaternion.Euler(9*v.pace+23*charge-14*flinch,9*S(idle)+30*clang,5*S(idle*.74f)+11*clang);
                v.left.localRotation=Quaternion.Euler(-18-39*charge-11*S(idle),-14+68*clang,-8-27*charge);
                v.right.localRotation=Quaternion.Euler(-14-47*charge+11*S(idle),14-68*clang,8+27*charge);
                float folding=13+13*S(idle*1.19f)-29*charge+19*clang;
                v.armL.localRotation=Quaternion.Euler(folding,16*charge-42*clang,0);
                v.armR.localRotation=Quaternion.Euler(24-folding-38*charge,-16*charge+42*clang,0);
                v.rotorL.localRotation=Quaternion.Euler(16-23*charge,v.angular,-21+33*clang);
                v.rotorR.localRotation=Quaternion.Euler(16-23*charge,-v.angular,21-33*clang);
            }
            else
            {
                float spring=bell?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01((charge-.384f)*1.62f))*.699f;
                float y=bell?1.64f+.038f*S(idle*2)+.543f*charge-.686f*clang:
                    .368f+.028f*S(idle*3)-.109f*charge-.143f*clang;
                v.body.localPosition=Up(y+spring+.061f*Mathf.Abs(lean));
                v.body.localRotation=Quaternion.Euler(v.pace*6+charge*10-14*flinch,6*S(idle),5*lean+3*S(idle));
                v.left.localPosition=Up(spring+Mathf.Max(lean,0)*.129f);
                v.right.localPosition=Up(spring+Mathf.Max(-lean,0)*.129f);
                v.left.localRotation=Quaternion.Euler(0,lean*14,0);
                v.right.localRotation=Quaternion.Euler(0,-lean*14,0);
                if(bell)
                {
                    v.rotorL.localRotation=Quaternion.Euler(0,v.angular,0);
                    v.left.localScale=v.right.localScale=V(1,1+.114f*charge-.267f*clang,1);
                }
                else
                {
                    float clamp=24*charge-29*clang+5*S(idle*7);
                    v.armL.localRotation=Quaternion.Euler(-5*clamp*.14f,-clamp,0);
                    v.armR.localRotation=Quaternion.Euler(-5*clamp*.14f,clamp,0);
                }
            }
            v.adjust-=dt;
            if(v.adjust<=0)
            {
                v.adjust=(giant?.26f:.48f)/(1+charge*3);
                if(b.Kind==BeastKind.Wisp)
                {
                    if(charge>0) effects.Flurry(v.sensor.position,Mote.Ion,3,1.2f,.87f);
                }
                else
                {
                    var vent=bell?V(-.29f,1.88f,-.25f):giant?V(.433f,1.34f,-.25f):V(-.22f,.47f,-.38f);
                    if(S(idle*5)>0) vent.x*=-1;
                    effects.Flurry(v.body.TransformPoint(vent),Mote.Steam,giant?2:1,.27f,giant?1.22f:.68f);
                }
            }
        }
    }
}
