using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        Puppet MakeBeast(Beast b)
        {
            if(b.Kind==BeastKind.Vacuum)return MakeVacuum(b);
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
                BeastKind.Mite=>Shape(100,"Pincer Drive",Crawler),
                BeastKind.Wisp=>Shape(101,"Coil",Induction),
                BeastKind.Bell=>Shape(102,"Alarm Bell",Belfry),
                _=>Shape(103,"Thresher",Harvester)
            };
            v.body=Part("Shell",v.root,mesh);
            v.paint=v.body.GetComponent<MeshRenderer>();
            v.kind=b.Kind;
            if(wisp)
            {
                v.head=Part("Electrodes",v.body,Shape(110,"Cables",m=>Veil(m,false)));
                v.rotorL=Part("Propeller",v.body,Shape(123,"Impeller",Impeller),Up(.402f));
                v.bolt=Part("Discharge",v.root,Shape(124,"Discharge",Arc));
                v.bolt.gameObject.SetActive(false);
            }
            else if(reaper)
            {
                v.left=Part("Left Wing",v.body,Shape(111,"Left Shoulder",m=>UpperArm(m,-1)),V(-.443f,.432f,0));
                v.right=Part("Right Wing",v.body,Shape(112,"Right Shoulder",m=>UpperArm(m,1)),V(.443f,.432f,0));
                v.armL=Part("Left Lever",v.left,Shape(126,"Left Elbow",m=>Forearm(m,-1)),Elbow(-1));
                v.armR=Part("Right Lever",v.right,Shape(127,"Right Elbow",m=>Forearm(m,1)),Elbow(1));
                var disk=Shape(128,"Flywheel",FlyWheel);
                v.rotorL=Part("Left Disc",v.armL,disk,Arbor(-1)-Up(.192f));
                v.rotorR=Part("Right Disc",v.armR,disk,Arbor(1)-Up(.192f));
                v.strip=Part("Dash",v.root,Shape(121,"Dash",m=>DangerArea(m,true)));
                v.cap=Part("Dash Start",v.root,Shape(120,"Impact",m=>DangerArea(m,false)));
            }
            else
            {
                int key=bell?115:113;
                v.left=Part("Left Support",v.root,Shape(key,"Left Support",m=>Legs(m,bell,-1)));
                v.right=Part("Right Support",v.root,Shape(key+1,"Right Support",m=>Legs(m,bell,1)));
            }
            if(bell)
            {
                v.rotorL=Part("Counterweight",v.body,Shape(128,"Flywheel",FlyWheel),Up(1.035f));
                v.rotorL.localScale=Vector3.one*.887f;
            }
            if(b.Kind==BeastKind.Mite)
            {
                v.armL=Part("Left Claw",v.body,Shape(129,"Left Claw",m=>ClampJaw(m,-1)),V(-.183f,-.08f,.26f));
                v.armR=Part("Right Claw",v.body,Shape(130,"Right Claw",m=>ClampJaw(m,1)),V(.183f,-.08f,.26f));
            }
            Vector3 lens=bell?V(0,.486f,.784f):reaper?V(0,1.011f,.443f):wisp?V(0,.006f,.418f):V(0,.078f,.415f);
            v.sensor=Part("Pupil",v.body,Shape(131,"Lamp",m=>m.Oval(Vector3.zero,V(1,1,.655f),Wax,8,4,250)),lens);
            AddTelegraph(v);
            v.lastHp=b.Hp;
            return v;
        }

        void AddTelegraph(Puppet v)
        {
            v.focus=Part("Countdown",v.root,Shape(132,"Countdown",m=>m.Band(Vector3.zero,1,.044f,Lamp,234,32,true)));
            v.warning=Part("Impact Area",v.root,Shape(120,"Impact",m=>DangerArea(m,false)));
        }

        void Telegraph(Puppet v,Beast b)
        {
            bool raiding=b.Intent is Intent.Ravage or Intent.Plunder;
            bool imminent=(v.vacuum==null&&b.Intent==Intent.Windup)||(raiding&&b.Timer>0);
            if(imminent && !v.winding)
            {
                v.windStart=b.Pos;
                v.wait=Mathf.Max(.055f,b.Timer);
            }
            v.focus.gameObject.SetActive(imminent);
            v.warning.gameObject.SetActive(imminent);
            bool corridor=!raiding && v.strip && (v.walker==null || (b.Aim-b.Pos).sqrMagnitude>.1f);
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
            if(v.winding&&!imminent&&b.Intent is Intent.Plunder or Intent.Withdraw)
            {
                v.recovery=1;
                effects.Flurry(v.warning.position,Mote.Scrap,9,2.5f,2.1f);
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
            v.boarding=b.Intent==Intent.Board;
            if(v.boarding)
            {
                v.root.localPosition=b.Pos;
                v.velocity=Vector3.zero;
            }
            if(b.Loot!=0&&!v.loot)
            {
                // A strapped crate rides on the outer shoulder of the escaping machine.
                v.loot=Part("Stolen cargo",v.body,Shape(2871,"Salvage",m=>
                {
                    m.Box(Vector3.zero,V(.46f,.43f,.41f),Wood);
                    for(int i=-1;i<=1;i++)
                        m.Box(Up(.134f*i),V(.49f,.111f,.436f),Ochre);
                    for(int s=-1;s<=1;s+=2)
                        m.Box(V(s*.148f,0,0),V(.05f,.468f,.449f),Tar);
                    m.Box(V(0,0,-.235f),V(.198f,.164f,.029f),Wax);
                    m.Box(V(0,0,-.258f),V(.063f,.111f,.023f),Vermilion);
                }),b.Kind switch
                {
                    BeastKind.Vacuum=>V(.91f,2.94f,-.56f),
                    BeastKind.Leviathan=>V(1.18f,.78f,-1.41f),
                    BeastKind.Bell=>V(.62f,.62f,-.706f),
                    BeastKind.Reaper=>V(.52f,.74f,-.54f),
                    _=>V(.18f,.24f,-.409f)
                });
                if(WorldQuery.Boss(b.Kind))v.loot.localScale=Vector3.one*1.46f;
            }
            Telegraph(v,b);
            if(v.vacuum!=null){AnimateVacuum(v,b);return;}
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
