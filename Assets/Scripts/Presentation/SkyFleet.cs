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
        readonly SkyFish[] fish=new SkyFish[SkyFishing.SchoolSize+1];
        readonly Dictionary<ulong,Car> mounts=new();
        readonly List<ulong> removed=new();
        readonly List<Car> garage=new();
        readonly Dictionary<ulong,Tackle> handLines=new();
        public Camera Eyes;
        bool night;
        float clock;
        sealed class Tackle
        {
            public LineRenderer Rod, Line;
            public void Remove()
            {
                if(Rod)Object.Destroy(Rod.gameObject);
                if(Line)Object.Destroy(Line.gameObject);
            }
        }
        sealed class Car
        {
            public SkyMotor Hull;
            public SkyMount Mount;
            public MountKind Kind;
            public Transform Root=>Mount?.Root??Hull.Root;
            public BoxCollider Bay;
            public Tackle Left,Right;
            public float Bank, Speed, Steer, Roll;
            public void Remove()
            {
                Left?.Remove();Right?.Remove();
                Hull?.Dispose();Mount?.Dispose();
            }
        }
        public SkyFleet(Transform root)
        {
            parent=root;
            filament=new Material(Resources.Load<Shader>("Filament"));
        }
        public int Bay(Collider collider)
        {
            if(collider)for(int i=0;i<garage.Count;i++)if(collider==garage[i].Bay)return i+1;
            return 0;
        }
        public Transform Vehicle(int slot)=>slot>0&&slot<=garage.Count?garage[slot-1].Root:null;
        public float Speed(int slot)=>slot>0&&slot<=garage.Count?garage[slot-1].Speed:0;
        Car AddCar(ParkedCar saved)
        {
            var c=MakeCar(saved);
            c.Root.SetPositionAndRotation(saved.Pos,Quaternion.Euler(0,saved.Yaw,0));
            garage.Add(c);
            return c;
        }
        Car MakeCar(ParkedCar saved)
        {
            var c=new Car{Hull=new SkyMotor(parent,saved.Style?.Installed??0)};
            c.Bay=c.Root.gameObject.AddComponent<BoxCollider>();
            c.Bay.center=Vector3.up*.81f;c.Bay.size=new Vector3(1.95f,1.58f,4.15f);
            return c;
        }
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
            var side=Quaternion.Euler(0,p.Yaw,0)*new Vector3(p.Passenger?2:-2,1.25f,4);
            return Vector3.Lerp(source,p.Pos+side,p.Pull*.86f);
        }
        void Rig(ref Tackle car,Transform t,Worker p,WorldState w,int side)
        {
            bool visible=p!=null&&(p.Hook!=0||p.Snag!=0||p.Flying&&Abs(p.Pos.y)>1&&w.Phase==Phase.Night);
            if(!visible){
                if(car?.Rod!=null){car.Rod.enabled=false;car.Line.enabled=false;}
                return;
            }
            car??=new Tackle{Rod=Thread("Удилище",7,.087f,.031f,new Color(1,.79f,.35f)),Line=Thread("Леска",17,.047f,.081f,Color.white)};
            car.Rod.enabled=true;
            bool foot=!p.Flying;
            float saddle=SkyFishing.Riding(p)?(p.Ride==MountKind.Whale?1.1f:.43f):0;
            Vector3 grip=t.TransformPoint(side*(foot?.25f:saddle>0?.39f:1.03f),1.09f+saddle,.23f);
            Vector3 tip=t.TransformPoint(side*(foot?.84f:2.29f),3.1f+saddle-.73f*p.Tension,2.12f);
            if(foot){
                grip=p.Pos+Quaternion.Euler(0,p.Yaw,0)*new Vector3(.28f,1.15f,.4f);
                tip=grip+Quaternion.Euler(p.Pitch,p.Yaw,0)*new Vector3(.06f,.96f,1.65f);
                if(Eyes&&Eyes.transform.position.y>p.Pos.y&&(Eyes.transform.position-p.Pos).sqrMagnitude<3.8f){
                    grip=Eyes.transform.TransformPoint(.25f,-.35f,.38f);
                    tip=Eyes.transform.TransformPoint(.52f,.46f,1.56f);
                }
            }
            car.Rod.startColor=new Color(.65f,.22f,.04f);
            for(int j=0;j<=6;j++){
                float k=j/6f;
                car.Rod.SetPosition(j,Vector3.Lerp(grip,tip,k)+Vector3.up*(k*(1-k)*(.4f+1.44f*p.Tension)));
            }
            var targetWorker=p.Snag==0?null:WorldQuery.Player(w,p.Snag);
            car.Line.enabled=p.Hook!=0||targetWorker!=null;
            if(!car.Line.enabled)return;
            car.Line.startWidth=targetWorker!=null?.022f:.047f;
            car.Line.endWidth=targetWorker!=null?.024f:.081f;
            var target=targetWorker!=null?targetWorker.Pos+Vector3.up*1.23f:HookPoint(p,SkyFishing.FishAt(w,p.Hook));
            float sag=p.Reeling?.12f:.8f;
            Color tint=p.Tension>.71f?new Color(1,.19f,.04f):p.Bite<=0?new Color(.39f,1,.83f):new Color(1,.84f,.45f);
            car.Line.startColor=car.Line.endColor=tint;
            for(int j=0;j<=16;j++){
                float k=j/16f;
                car.Line.SetPosition(j,Vector3.Lerp(tip,target,k)-Vector3.up*(4*k*(1-k)*(sag+.055f*Sin(k*20+clock*22))));
            }
        }
        public static Vector3 MountPosition(Worker p)
        {
            // Pos.y measures clearance at touchdown, not the centre of the belly.
            return p.Pos+Vector3.up*(p.Ride==MountKind.Whale?1.52f:.67f);
        }
        public void Tick(WorldState w,Worker me,float dt,float bank,float speed,float steer=0)
        {
            float now=w.Time+(w.Day-1)*WorldQuery.DayLength;
            clock=Abs(clock-now)>1?now:Lerp(clock+dt,now,dt*6);
            float a=1-Exp(-dt*14);
            for(int i=0;i<w.Cars.Count;i++){
                var saved=w.Cars[i];
                var driver=CrewActions.Driver(w,i+1);
                var passenger=CrewActions.Passenger(w,i+1);
                var c=i<garage.Count?garage[i]:AddCar(saved);
                // Compare value keys. Snapshot installation replaces the style
                // object even when the installed fittings have not changed.
                if(c.Hull.Fittings!=(saved.Style?.Installed??0))
                {
                    var replacement=MakeCar(saved);
                    replacement.Root.SetPositionAndRotation(c.Root.position,c.Root.rotation);
                    replacement.Speed=c.Speed;replacement.Bank=c.Bank;
                    replacement.Roll=c.Roll;replacement.Steer=c.Steer;
                    replacement.Left=c.Left;replacement.Right=c.Right;
                    c.Hull.Dispose();
                    garage[i]=c=replacement;
                }
                Transform tr=c.Root;
                bool own=driver!=null&&driver==me;
                var goal=driver?.Pos??saved.Pos;
                float yaw=driver?.Yaw??saved.Yaw;
                float lift=Clamp01(Abs(goal.y)*1.6f);
                c.Bank=Lerp(c.Bank,own?bank:Clamp(DeltaAngle(yaw,tr.eulerAngles.y),-13,13),a);
                c.Speed=Lerp(c.Speed,own?speed:Min(24,(goal-tr.position).magnitude*10),a);
                var pos=goal+Vector3.up*(lift*Sin(clock*2.9f)*.087f);
                float signed=driver!=null&&Vector3.Dot(goal-tr.position,tr.forward)<-.00001f?-1:1;
                float rolling=own?speed*signed:Clamp(Vector3.Dot(goal-tr.position,tr.forward)*12,-8,16);
                c.Roll=Lerp(c.Roll,driver==null?0:rolling,a);
                float turn=own?steer:Clamp(DeltaAngle(tr.eulerAngles.y,yaw)*16,-33,33)*Sign(c.Roll);
                c.Steer=Lerp(c.Steer,driver==null||lift>.1f?0:turn,a);
                bool snap=own||driver==null&&!saved.Auto||(goal-tr.position).sqrMagnitude>225;
                tr.position=snap?pos:Vector3.Lerp(tr.position,pos,a);
                tr.rotation=Quaternion.Euler((c.Speed*.26f+Sin(clock*2)*1.4f)*lift,
                    snap?yaw:LerpAngle(tr.eulerAngles.y,yaw,a),(c.Bank+Sin(clock*1.7f)*1.8f)*lift);
                c.Bay.enabled=lift<.9f&&!saved.Auto;
                c.Hull.SetCrew(driver,passenger);
                c.Hull.Tick(clock,lift>.1f?c.Speed:c.Roll,lift>.1f,c.Steer);
                Rig(ref c.Left,tr,driver,w,-1);
                Rig(ref c.Right,tr,passenger,w,1);
            }
            removed.Clear();
            foreach(var pair in handLines){
                var owner=WorldQuery.Player(w,pair.Key);
                if(owner==null||owner.Flying||owner.Snag==0){pair.Value.Remove();removed.Add(pair.Key);}
            }
            foreach(var key in removed)handLines.Remove(key);
            foreach(var p in w.Workers)if(!p.Flying&&p.Snag!=0){
                handLines.TryGetValue(p.Id,out var tackle);
                Rig(ref tackle,parent,p,w,1);handLines[p.Id]=tackle;
            }
            removed.Clear();
            foreach(var k in mounts.Keys){
                var owner=WorldQuery.Player(w,k);
                if(owner==null||!SkyFishing.Riding(owner))removed.Add(k);
            }
            foreach(var k in removed){mounts[k].Remove();mounts.Remove(k);}
            foreach(var p in w.Workers)
            {
                if(!SkyFishing.Riding(p))continue;
                if(!mounts.TryGetValue(p.Id,out var c)||c.Kind!=p.Ride){
                    c?.Remove();
                    c=new Car{Kind=p.Ride,Mount=new SkyMount(parent,p.Ride==MountKind.Whale)};
                    c.Root.position=MountPosition(p);c.Root.rotation=Quaternion.Euler(0,p.Yaw,0);
                    mounts[p.Id]=c;
                }
                Transform tr=c.Root;
                bool own=p.Id==me.Id;
                c.Bank=Lerp(c.Bank,own?bank:Clamp(DeltaAngle(p.Yaw,tr.eulerAngles.y),-13,13),a);
                var goal=MountPosition(p)+Vector3.up*(Sin(clock*2.9f)*.087f);
                c.Speed=Lerp(c.Speed,own?speed:Min(23,(goal-tr.position).magnitude*8),a);
                tr.position=own?goal:Vector3.Lerp(tr.position,goal,a);
                float clearance=Clamp01(Abs(p.Pos.y)/2f);
                float pitch=Clamp(p.Pitch*.29f,-12,13)*Clamp01(c.Speed/6f)*clearance;
                tr.rotation=Quaternion.Euler(pitch+Sin(clock*2)*1.8f,own?p.Yaw:LerpAngle(tr.eulerAngles.y,p.Yaw,a),c.Bank*(.28f+1.17f*clearance));
                c.Mount.SetFan(p.Fan,p.Speaking);
                c.Mount.Tick(clock,c.Speed);
                Rig(ref c.Right,tr,p,w,1);
            }
            bool show=w.Phase==Phase.Night;
            if(!night&&!show)return;
            night=show;
            for(int i=1;i<fish.Length;i++){
                bool visible=SkyFishing.InSky(w,i);
                if(fish[i]==null&&visible)fish[i]=new SkyFish(parent,SkyFishing.Giant(i),i%3);
                var f=fish[i];if(f==null)continue;
                if(f.Root.gameObject.activeSelf!=visible)f.Root.gameObject.SetActive(visible);
                if(!visible)continue;
                var fisher=SkyFishing.Angler(w,i);
                float lag=clock-now;
                var pos=SkyFishing.FishAt(w,i,lag);
                var forward=SkyFishing.FishAt(w,i,lag+.16f)-pos;
                if(fisher!=null)pos=HookPoint(fisher,pos);
                f.Root.SetPositionAndRotation(pos,Quaternion.LookRotation(forward)*Quaternion.Euler(0,0,7*Sin(clock+i)));
                f.Tick(clock,fisher!=null&&fisher.Bite<=0);
            }
        }
        public void Dispose()
        {
            foreach(var line in handLines.Values)line.Remove();handLines.Clear();
            foreach(var f in fish)f?.Dispose();
            foreach(var c in mounts.Values)c.Remove();
            foreach(var c in garage)c.Remove();
            Object.Destroy(filament);
        }
    }
}
