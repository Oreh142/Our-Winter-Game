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
        Vector3 splash;
        readonly Transform[] drops=new Transform[14];
        public void UseTool(FarmCommand cmd,bool pour,Vector3 point)
        {
            attacking=cmd.Action==Verb.Attack;
            Pouring=pour;
            splash=point+Up(.23f);
        }
        void Spray(float t)
        {
            for(int i=0;i<drops.Length;i++){
                if(!drops[i]&&!Pouring)break;
                if(!drops[i]){
                    var mesh=Shape(296,"Вода",m=>m.Oval(Vector3.zero,V(.015f,.024f,.016f),i%3==0?Mist:Pool,5,3));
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
        void AnimateHand(Tool tool,float move,float swing,Worker worker)
        {
            bool show=!HideHands&&worker!=null && worker.Hp>0;
            if(wrist.gameObject.activeSelf!=show) wrist.gameObject.SetActive(show);
            if(!show){if(Pouring){Pouring=false;Spray(0);}return;}
            if(swing<=0){attacking=false;Pouring=false;}
            if(attacking)tool=Tool.Sickle;
            if(heldId!=(Pouring?298:(int)tool)) Equip(tool);
            walking=Mathf.MoveTowards(walking,Mathf.Clamp01(move),Time.deltaTime*4.7f);
            stride+=Time.deltaTime*(7.17f+5.5f*walking);
            float drag=S(clock*1.97f);
            float step=S(stride)*walking;
            float blow=S(Mathf.PI*Mathf.Clamp01((swing-.12f)/.88f));
            float draw=S(Mathf.PI*Mathf.Clamp01(swing/.35f));
            float thrust=blow*blow*blow;
            if(Pouring){
                float tilt=Mathf.Sin(swing*Mathf.PI);
                wrist.localPosition=V(.285f-.033f*tilt,-.13f+.081f*tilt,.37f+.092f*tilt);
                wrist.localRotation=Quaternion.Euler(0,4,41*tilt);
                Spray(swing);return;
            }
            if(drops[0])Spray(0);
            wrist.localPosition=V(.237f+.013f*step+.051f*draw-.276f*thrust,
                -.174f+.0031f*drag-.011f*S(stride*2)*walking+.031f*draw-.019f*thrust,
                .356f-.039f*draw+.092f*thrust);
            wrist.localRotation=Quaternion.Euler(8*thrust+step*3,-28*thrust+draw*12,
                -6+2*drag-2.9f*step+58*thrust-21*draw);
        }

        void Equip(Tool tool)
        {
            heldId=Pouring?298:(int)tool;
            held.sharedMesh=Shape(heldId,"Рукавица",m=>FarmerHand(m,tool,Pouring));
        }

        Puppet MakeWorker(Worker worker)
        {
            var v=new Puppet { root=Node("Бригадир",stage,worker.Pos) };
            v.root.localRotation=Quaternion.Euler(0,worker.Yaw,0);
            Footprint(v.root,.475f);
            v.body=Part("Плащ",v.root,Shape(11,"Плащ",Coat),Up(.765f));
            v.paint=v.body.GetComponent<MeshRenderer>();
            v.head=Part("Капюшон",v.body,Shape(12,"Капюшон",Hood),Up(.558f));
            v.left=Part("Левый сапог",v.root,Shape(13,"Сапог",m=>Limb(m,false)),V(-.119f,.766f,0));
            v.right=Part("Правый сапог",v.root,meshes[13],V(.119f,.766f,0));
            v.armL=Part("Левый рукав",v.body,Shape(14,"Рукав",m=>Limb(m,true)),V(-.286f,.477f,0));
            v.armR=Part("Правый рукав",v.body,Shape(15,"Серп",m=>Limb(m,true,true)),V(.286f,.477f,0));
            return v;
        }

        void AnimateWorker(Puppet v,Worker p)
        {
            bool alive=p.Hp>0;
            if(v.root.gameObject.activeSelf!=alive) v.root.gameObject.SetActive(alive);
            if(!alive) return;
            Follow(v,p.Pos,p.Yaw,4.7f);
            float step=v.pace*S(v.phase);
            float breathing=S(clock*3.134f);
            float attack=S(Mathf.Clamp01(p.AttackCd/.55f)*Mathf.PI);
            v.body.localPosition=Up(.768f+.039f*Mathf.Abs(step)+.012f*breathing);
            v.body.localRotation=Quaternion.Euler(v.pace*6,step*6+attack*22,step*2.7f);
            v.head.localRotation=Quaternion.Euler(Mathf.Clamp(p.Pitch,-54,54)*.69f-5*v.pace,breathing*3,0);
            v.left.localRotation=Quaternion.Euler(step*34,0,0);
            v.right.localRotation=Quaternion.Euler(-step*34,0,0);
            v.armL.localRotation=Quaternion.Euler(-step*32,0,-8);
            v.armR.localRotation=Quaternion.Euler(step*19-18-75*attack,-49*attack,8-13*attack);
            v.paint.sharedMaterial=p.HurtCd>.78f?hitFlash:fabric;
        }

        Puppet MakeBeast(Beast b)
        {
            bool bell=b.Kind==BeastKind.Bell, reaper=b.Kind==BeastKind.Reaper;
            bool wisp=b.Kind==BeastKind.Wisp;
            Vector3 size=bell?V(1.97f,3.39f,1.92f):reaper?V(1.74f,3.94f,1.62f):
                         wisp?V(.86f,1.62f,.88f):V(1.08f,.819f,1.161f);
            var v=Entity(b.Kind.ToString(),b.Id,b.Pos,size,wisp?.32f:0);
            v.root.localRotation=Quaternion.Euler(0,b.Yaw,0);
            Footprint(v.root, (bell || reaper) ? 1.188f : .607f);
            var mesh=b.Kind switch {
                BeastKind.Mite=>Shape(100,"Мандибулы",Larva),
                BeastKind.Wisp=>Shape(101,"Луковица",Bulb),
                BeastKind.Bell=>Shape(102,"Набат",Belfry),
                _=>Shape(103,"Сноп",Sheaf)
            };
            v.body=Part("Панцирь",v.root,mesh);
            v.paint=v.body.GetComponent<MeshRenderer>();
            if(wisp) v.head=Part("Корни",v.body,Shape(110,"Корни",m=>Veil(m,false)));
            else if(reaper)
            {
                v.left=Part("Крыло Л",v.body,Shape(111,"Клешня Л",m=>ScytheArm(m,-1)),V(-.443f,.432f,0));
                v.right=Part("Крыло П",v.body,Shape(112,"Клешня П",m=>ScytheArm(m,1)),V(.443f,.432f,0));
                v.strip=Part("Рывок",v.root,Shape(121,"Рывок",m=>DangerArea(m,true)));
                v.cap=Part("Начало рывка",v.root,Shape(120,"Удар",m=>DangerArea(m,false)));
            }
            else
            {
                int key=bell?115:113;
                v.left=Part("Опора Л",v.root,Shape(key,"Опора Л",m=>Legs(m,bell,-1)));
                v.right=Part("Опора П",v.root,Shape(key+1,"Опора П",m=>Legs(m,bell,1)));
            }
            v.warning=Part("Зона удара",v.root,Shape(120,"Удар",m=>DangerArea(m,false)));
            v.lastHp=b.Hp;
            return v;
        }

        void Telegraph(Puppet v,Beast b)
        {
            bool imminent=b.Intent==Intent.Windup;
            v.warning.gameObject.SetActive(imminent);
            if(v.strip)
            {
                v.cap.gameObject.SetActive(imminent);
                v.strip.gameObject.SetActive(imminent);
            }
            if(imminent)
            {
                // Keep the cue above raised beds and the platform.
                var lift=Up(.194f+.008f*S(clock*18));
                v.warning.position=b.Aim+lift;
                v.warning.localScale=V(b.Radius,1,b.Radius);
                v.warning.rotation=Quaternion.Euler(0,clock*67,0);
                if(v.strip)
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
                Burst(b.Aim+Up(.18f),2);
            }
            v.winding=imminent;
        }

        void AnimateBeast(Puppet v,Beast b)
        {
            Follow(v,b.Pos,b.Yaw,2.3f);
            Telegraph(v,b);
            float idle=clock*2.21f+b.Id*.367f;
            float charge=v.winding?Mathf.Clamp01(1-b.Timer):0;
            v.recovery=Mathf.MoveTowards(v.recovery,0,Time.deltaTime*3.4f);
            float clang=v.recovery;
            float lean=S(v.phase)*v.pace;
            float flash=b.Hurt;
            bool bell=b.Kind==BeastKind.Bell;
            v.paint.sharedMaterial=flash>.086f?hitFlash:fabric;
            if(b.Kind==BeastKind.Wisp)
            {
                v.body.localPosition=Up(1.255f+.143f*S(idle*1.47f)+.307f*charge-.24f*clang);
                v.body.localRotation=Quaternion.Euler(8+7*v.pace-23*charge,6*S(idle*1.14f),7*S(idle));
                v.head.localRotation=Quaternion.Euler(15+15*v.pace,clock*36,9*S(idle));
            }
            else if(b.Kind==BeastKind.Reaper)
            {
                v.body.localPosition=Up(1.93f+.13f*S(idle*1.14f)+.157f*charge-.467f*clang);
                v.body.localRotation=Quaternion.Euler(9*v.pace+29*charge-14*clang,9*S(idle),5*S(idle*.74f)+19*clang);
                v.left.localRotation=Quaternion.Euler(-24-67*charge-14*S(idle),-14+58*clang,-8-18*charge);
                v.right.localRotation=Quaternion.Euler(-21-79*charge+14*S(idle),14-58*clang,8+18*charge);
            }
            else
            {
                float spring=bell?0:Mathf.Sin(Mathf.PI*clang)*.69f;
                float y=bell?1.64f+.038f*S(idle*2)+.598f*charge-.594f*clang:
                    .368f+.028f*S(idle*3)-.141f*charge;
                v.body.localPosition=Up(y+spring+.061f*Mathf.Abs(lean));
                v.body.localRotation=Quaternion.Euler(v.pace*6+charge*10-35*flash,6*S(idle),5*lean+3*S(idle));
                v.left.localPosition=Up(spring+Mathf.Max(lean,0)*.129f);
                v.right.localPosition=Up(spring+Mathf.Max(-lean,0)*.129f);
                v.left.localRotation=Quaternion.Euler(0,lean*14,0);
                v.right.localRotation=Quaternion.Euler(0,-lean*14,0);
            }
            if(v.lastHp>b.Hp) Burst(v.body.position,2);
            v.lastHp=b.Hp;
        }

        // Combined shards use a fixed pool. No GameObjects are allocated per impact.
        readonly Transform[] bursts=new Transform[16];
        readonly MeshFilter[] shardFilters=new MeshFilter[16];
        readonly float[] birth=new float[16];
        int cursor;

        void PopulateBursts()
        {
            for(int j=0;j<3;j++)
            {
                int hue=j==0?Lamp:j==1?Pool:Vermilion;
                Shape(210+j,"Искры",m=>{
                    for(int i=0;i<11;i++)
                    {
                        var from=Turn(i*2.4f,.25f+.14f*Mathf.Cos(i),.19f+.18f*S(i*7.1f));
                        m.Rod(from,from*1.49f,.027f,.002f,i%4==0?Wax:hue,4,186);
                    }
                });
            }
            for(int i=0;i<bursts.Length;i++)
            {
                bursts[i]=Part("Отголосок",stage,null);
                shardFilters[i]=bursts[i].GetComponent<MeshFilter>();
                bursts[i].gameObject.SetActive(false);
            }
        }

        void Burst(Vector3 where,int type)
        {
            int i=cursor++%bursts.Length;
            var root=bursts[i];
            shardFilters[i].sharedMesh=meshes[210+type];
            birth[i]=clock;
            root.position=where;
            root.gameObject.SetActive(true);
        }

        void UpdateBursts()
        {
            for(int i=0;i<bursts.Length;i++)
            {
                var t=bursts[i];
                if(!t.gameObject.activeSelf) continue;
                float age=(clock-birth[i])/.43f;
                if(age>=1) { t.gameObject.SetActive(false); continue; }
                t.localScale=Vector3.one*(.14f+S(Mathf.PI*age)*1.48f)*(1-age*age);
                t.localRotation=Quaternion.Euler(0,i*47+age*34,0);
            }
        }
    }
}