using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Vysota
{
    sealed class SkyFleet : IDisposable
    {
        readonly Transform parent;
        readonly Material filament;
        readonly SkyFish[] fish=new SkyFish[Farm.SchoolSize+1];
        readonly Dictionary<ulong,Car> fleet=new();
        readonly List<ulong> removed=new();
        readonly SkyMotor parked;
        readonly BoxCollider bay;
        bool night;
        float clock;
        sealed class Car
        {
            public SkyMotor Hull;
            public SkyMount Mount;
            public MountKind Kind;
            public Transform Root=>Mount?.Root??Hull.Root;
            public LineRenderer Rod, Line;
            public float Bank, Speed;
            public void Remove()
            {
                if(Rod)Object.Destroy(Rod.gameObject);
                if(Line)Object.Destroy(Line.gameObject);
                Hull?.Dispose();Mount?.Dispose();
            }
        }
        public SkyFleet(Transform root)
        {
            parent=root;
            parked=new SkyMotor(root);
            parked.Root.position=Farm.AirPad;
            bay=parked.Root.gameObject.AddComponent<BoxCollider>();
            bay.center=Vector3.up*.81f;bay.size=new Vector3(1.95f,1.58f,4.15f);
            filament=new Material(Resources.Load<Shader>("Filament"));
        }
        public bool Bay(Collider collider)=>collider&&collider==bay;
        LineRenderer Thread(string name,int points,float width,float tip,Color color)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            var l=go.AddComponent<LineRenderer>();
            l.useWorldSpace=true;l.positionCount=points;
            l.startColor=l.endColor=color;
            l.startWidth=width;l.endWidth=tip;
            l.numCornerVertices=1;l.sharedMaterial=filament;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
            return l;
        }
        static Vector3 HookPoint(Worker p,Vector3 source)
        {
            var side=Quaternion.Euler(0,p.Yaw,0)*new Vector3(2,1.25f,4);
            return Vector3.Lerp(source,p.Pos+side,p.Pull*.86f);
        }
        void Rig(Car car,Worker p,WorldState w)
        {
            Transform t=car.Hull.Root;
            Vector3 grip=t.TransformPoint(1.03f,1.09f,.23f);
            Vector3 tip=t.TransformPoint(2.29f,3.1f-.73f*p.Tension,2.12f);
            car.Rod.startColor=new Color(.65f,.22f,.04f);
            for(int j=0;j<=6;j++){
                float k=j/6f;
                car.Rod.SetPosition(j,Vector3.Lerp(grip,tip,k)+Vector3.up*(k*(1-k)*(.4f+1.44f*p.Tension)));
            }
            car.Line.enabled=p.Hook!=0;
            if(!car.Line.enabled)return;
            var target=HookPoint(p,Farm.FishAt(w,p.Hook));
            float sag=p.Reeling?.12f:.8f;
            Color tint=p.Tension>.71f?new Color(1,.19f,.04f):p.Bite<=0?new Color(.39f,1,.83f):new Color(1,.84f,.45f);
            car.Line.startColor=car.Line.endColor=tint;
            for(int j=0;j<=16;j++){
                float k=j/16f;
                car.Line.SetPosition(j,Vector3.Lerp(tip,target,k)-Vector3.up*(4*k*(1-k)*(sag+.055f*Sin(k*20+clock*22))));
            }
        }
        public void Tick(WorldState w,Worker me,float dt,float bank,float speed)
        {
            if(parked.Root.gameObject.activeSelf==me.Flying)parked.Root.gameObject.SetActive(!me.Flying);
            if(!me.Flying)parked.Tick(Time.time,0,false);
            float now=w.Time+(w.Day-1)*Farm.DayLength;
            clock=Abs(clock-now)>1?now:Lerp(clock+dt,now,dt*6);
            removed.Clear();
            foreach(var k in fleet.Keys)if(Farm.Player(w,k)?.Flying!=true)removed.Add(k);
            foreach(var k in removed){fleet[k].Remove();fleet.Remove(k);}
            foreach(var p in w.Workers)
            {
                if(!p.Flying)continue;
                if(!fleet.TryGetValue(p.Id,out var c)||c.Kind!=p.Ride){
                    c?.Remove();
                    c=Farm.Riding(p)?new Car{Kind=p.Ride,Mount=new SkyMount(parent,p.Ride==MountKind.Whale)}:
                        new Car{Hull=new SkyMotor(parent),Rod=Thread("Удилище",7,.087f,.031f,new Color(1,.79f,.35f)),
                        Line=Thread("Леска",17,.047f,.081f,Color.white)};
                    c.Root.position=p.Pos;c.Root.rotation=Quaternion.Euler(0,p.Yaw,0);
                    fleet[p.Id]=c;
                }
                Transform tr=c.Root;
                bool own=p.Id==me.Id;
                float a=1-Exp(-dt*13);
                c.Bank=Lerp(c.Bank,own?bank:Clamp(DeltaAngle(p.Yaw,tr.eulerAngles.y),-13,13),a);
                c.Speed=Lerp(c.Speed,own?speed:Min(16,(p.Pos-tr.position).magnitude*8),a);
                var goal=p.Pos+Vector3.up*(Sin(clock*2.9f)*.087f);
                tr.position=own?goal:Vector3.Lerp(tr.position,goal,a);
                tr.rotation=Quaternion.Euler(c.Speed*.26f+Sin(clock*2)*1.4f,
                    own?p.Yaw:LerpAngle(tr.eulerAngles.y,p.Yaw,a),c.Bank+Sin(clock*1.7f)*1.8f);
                if(c.Mount!=null){
                    float pitch=Farm.Rising(p)?-10:Clamp(p.Pitch*.29f,-12,13)*Clamp01(c.Speed/6f);
                    tr.rotation=Quaternion.Euler(pitch+Sin(clock*2)*1.8f,tr.eulerAngles.y,c.Bank*1.45f);
                    c.Mount.Tick(clock,c.Speed);
                }else{
                    c.Hull.Tick(clock,c.Speed,true);
                    Rig(c,p,w);
                }
            }
            bool show=w.Phase==Phase.Night;
            if(!night&&!show)return;
            night=show;
            for(int i=1;i<fish.Length;i++){
                bool visible=Farm.InSky(w,i);
                if(fish[i]==null&&visible)fish[i]=new SkyFish(parent,Farm.Giant(i),i%3);
                var f=fish[i];if(f==null)continue;
                if(f.Root.gameObject.activeSelf!=visible)f.Root.gameObject.SetActive(visible);
                if(!visible)continue;
                var fisher=Farm.Angler(w,i);
                float lag=clock-now;
                var pos=Farm.FishAt(w,i,lag);
                var forward=Farm.FishAt(w,i,lag+.16f)-pos;
                if(fisher!=null)pos=HookPoint(fisher,pos);
                f.Root.SetPositionAndRotation(pos,Quaternion.LookRotation(forward)*Quaternion.Euler(0,0,7*Sin(clock+i)));
                f.Tick(clock,fisher!=null&&fisher.Bite<=0);
            }
        }
        public void Dispose()
        {
            foreach(var f in fish)f?.Dispose();
            foreach(var c in fleet.Values)c.Remove();
            parked.Dispose();Object.Destroy(filament);
        }
    }
}
