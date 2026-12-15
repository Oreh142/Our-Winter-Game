using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Vysota
{
    /// <summary>Local mix. World event edges come from simulation snapshots, so a late join
    /// does not replay the last departure or warning. Direct feedback comes from local input.</summary>
    public sealed class FarmSound : IDisposable
    {
        const int VoiceCount=12;
        readonly AudioSource[] voices=new AudioSource[VoiceCount];
        readonly float[] gains=new float[VoiceCount];
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        readonly HashSet<int> ripe=new HashSet<int>();
        readonly System.Random variance=new System.Random();
        static readonly string[] Steps={"Step0","Step1","Step2"};

        GameObject group;
        AudioSource song,day,night,pulse,engine,rail,ballast,shuttle;
        AudioClip motor,wheels,buzz,horn;
        AudioSource visitors,turbine;
        bool blowing;
        float islandMix;
        int lastHorn;
        float lost,fallTime;
        bool warningSignal,approach,leviathan,rider;
        float tripLeft;
        float music=.65f, sound=.8f, nightMix, bossMix, stride, fade, swingWait, burstWait;
        int seed, orders, kills, bosses, hp, step, highWater, previousDay, voice;
        bool playing, warned;
        int lastStorm, lastWave;
        Phase phase;
        ulong worker;

        public void Build(GameObject root)
        {
            Dispose();
            group=new GameObject("Radio");
            group.transform.SetParent(root.transform,false);
            foreach(var clip in GameConfig.Active.Audio.Clips)
                if(clip) clips.Add(clip.name,clip);
            for(int i=0;i<voices.Length;i++) voices[i]=Bus("Channel "+i);
            // Signals and Pressure share a tempo and a common downbeat. Their lengths
            // divide evenly, so intensity can change at any time without restarting the music.
            engine=Bus("Carburetor");
            const int rate=24000;
            // Two detuned reeds, with a short attack and a softer release.
            var notes=new float[rate*4/10];
            for(int i=0;i<notes.Length;i++)
            {
                float t=(float)i/rate;
                float phase=2*Mathf.PI*(t-.0008f*(1-Mathf.Exp(-t*40)));
                float Reed(float a)=>Mathf.Sin(a)+.4f*Mathf.Sin(2*a)+.24f*Mathf.Sin(3*a)+.14f*Mathf.Sin(5*a);
                float envelope=Mathf.Clamp01(t*120)*Mathf.Clamp01((.4f-t)*12);
                notes[i]=.26f*envelope*(Reed(405*phase)+Reed(512*phase));
            }
            horn=AudioClip.Create("Car horn",notes.Length,1,rate,false);
            horn.SetData(notes,0);
            clips.Add(horn.name,horn);
            // Seamless brush motor with a beating harmonic and filtered air.
            turbine=Bus("Cyclone");
            var air=new float[rate];
            var noise=new System.Random(761);
            float low=0;
            for(int i=0;i<rate;i++)
            {
                float t=2*Mathf.PI*i/rate;
                low=Mathf.Lerp(low,(float)noise.NextDouble()*2-1,.39f);
                air[i]=low*.55f+.19f*Mathf.Sin(86*t)+.09f*Mathf.Sin(257*t+.72f*Mathf.Sin(6*t));
            }
            turbine.clip=AudioClip.Create("Suction",rate,1,rate,false);
            turbine.clip.SetData(air,0);
            turbine.loop=true;turbine.volume=0;turbine.Play();
            float[] motorPcm=new float[rate*2];
            var random=new System.Random(1948);
            for(int i=0;i<motorPcm.Length;i++){
                float t=i/(float)rate, cycle=t*2*Mathf.PI;
                float beat=.62f+.26f*Mathf.Sin(26*cycle)+.12f*Mathf.Cos(cycle*4.5f);
                float tone=Mathf.Sin(49*cycle+.44f*Mathf.Sin(2*cycle))+.38f*Mathf.Sin(98*cycle)+.19f*Mathf.Sin(147*cycle);
                float rust=(float)(random.NextDouble()-.5)*(.1f+.35f*Mathf.Pow(Mathf.Abs(Mathf.Sin(14*cycle)),16));
                motorPcm[i]=.51f*beat*tone+rust;
            }
            motor=AudioClip.Create("Rotors",motorPcm.Length,1,rate,false);
            motor.SetData(motorPcm,0);engine.clip=motor;engine.loop=true;engine.Play();
            shuttle=Bus("Route 17 engine");
            shuttle.clip=motor;shuttle.loop=true;shuttle.Play();
            rail=Bus("Freight Line");
            var rumble=new float[rate*2];
            for(int i=0;i<rumble.Length;i++){
                float t=i/(float)rate, tau=t*6.2831853f;
                float joint=Mathf.Repeat(t,.5f);
                float rattle=Mathf.Exp(-35*joint)+Mathf.Exp(-42*Mathf.Repeat(joint-.142f,.5f));
                float rustle=(float)(random.NextDouble()-.5);
                float axle=Mathf.Sin(tau*51)+.33f*Mathf.Sin(tau*103)+.23f*Mathf.Sin(tau*153);
                rumble[i]=.19f*axle+.061f*rustle+rattle*(.45f*rustle+.36f*Mathf.Sin(tau*193));
            }
            wheels=AudioClip.Create("Rail Joints",rumble.Length,1,rate,false);
            wheels.SetData(rumble,0);rail.clip=wheels;rail.loop=true;rail.Play();
            ballast=Bus("Throttle");
            var hum=new float[rate*2];
            for(int i=0;i<hum.Length;i++){
                float cycle=2*Mathf.PI*i/rate;
                float flutter=.86f+.14f*Mathf.Sin(cycle*2.5f);
                float hiss=(float)(random.NextDouble()-.5)*(.028f+.21f*Mathf.Pow(Mathf.Abs(Mathf.Sin(cycle*50)),14));
                hum[i]=flutter*(.12f*Mathf.Sin(cycle*50)+.29f*Mathf.Sin(cycle*100)+
                    .14f*Mathf.Sin(cycle*201)+.046f*Mathf.Cos(cycle*401)+hiss);
            }
            buzz=AudioClip.Create("Lamps",hum.Length,1,rate,false);
            buzz.SetData(hum,0);ballast.clip=buzz;ballast.loop=true;ballast.volume=0;ballast.Play();
            visitors=Bus("Floating radio");
            visitors.clip=CapyRadio.Loop();
            visitors.loop=true;
            song=Loop("Signals");
            day=Loop("FieldAir");
            night=Loop("NightAir");
            pulse=Loop("Pressure");
            double start=AudioSettings.dspTime+.28;
            foreach(var source in new[]{song,day,night,pulse})
                if(source.clip) source.PlayScheduled(start);
        }

        AudioSource Bus(string name)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(group.transform,false);
            var source=obj.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            source.volume=0;
            source.dopplerLevel=0;
            return source;
        }

        AudioSource Loop(string name)
        {
            var source=Bus(name);
            if(clips.TryGetValue(name,out var clip)) source.clip=clip;
            else Debug.LogWarning("Missing sound in AudioConfig - "+name);
            source.loop=true;
            source.priority=48;
            return source;
        }

        public void Volume(float music01,float sound01)
        {
            music=Mathf.Clamp01(music01);
            sound=Mathf.Clamp01(sound01);
            if(!group) return;
            for(int i=0;i<VoiceCount;i++) voices[i].volume=gains[i]*sound;
            Mix();
        }

        void Mix()
        {
            float field=fade*(1-lost);
            visitors.volume=music*field*islandMix*.61f;
            song.volume=music*field*(1-islandMix*.94f)*Mathf.Lerp(playing?GameConfig.Active.Audio.FieldMusic:GameConfig.Active.Audio.MenuMusic,GameConfig.Active.Audio.BossMusic,bossMix);
            pulse.volume=music*field*GameConfig.Active.Audio.BossPulse*bossMix;
            float wind=sound*field*(playing?.112f:.066f);
            day.volume=wind*Mathf.Sqrt(1-nightMix);
            night.volume=wind*Mathf.Sqrt(nightMix);
        }

        float RandomRange(float a,float b) => Mathf.Lerp(a,b,(float)variance.NextDouble());

        void Play(string name,float gain,float pitch=1,float pan=0)
        {
            if(lost>.94f || !group || sound<=0 || !clips.TryGetValue(name,out var clip) || !clip) return;
            int i=voice;
            for(int k=0;k<VoiceCount;k++)
            {
                i=(voice+k)%VoiceCount;
                if(!voices[i].isPlaying) break;
                if(k==VoiceCount-1) i=voice;
            }
            voice=(i+1)%VoiceCount;
            var source=voices[i];
            source.Stop();
            source.clip=clip;
            source.pitch=pitch;
            source.panStereo=Mathf.Clamp(pan,-.9f,.9f);
            source.volume=(gains[i]=gain)*sound;
            source.Play();
        }

        public void Motor(bool active,float speed,bool winding)
        {
            engine.volume=Mathf.MoveTowards(engine.volume,active?sound*(.136f+.004f*speed):0,Time.deltaTime*.44f);
            engine.pitch=Mathf.Lerp(engine.pitch,.83f+speed*.036f+(winding?.14f:0),Time.deltaTime*6);
        }
        public void BusEngine(float distance,float throttle)
        {
            float near=Mathf.Clamp01(1-distance/58);
            shuttle.volume=sound*near*(.13f+.22f*throttle);
            shuttle.pitch=.64f+.47f*throttle;
        }
        public void Train(Vector3 locomotive,float speed,Worker p,Quaternion rotation)
        {
            float x=Mathf.Clamp((Quaternion.Inverse(rotation)*(p.Pos-locomotive)).x,-34,6);
            Vector3 nearest=locomotive+rotation*new Vector3(x,1,0)-p.Pos;
            float distance=nearest.magnitude;
            float closeness=Mathf.Clamp01(1-distance/68);
            float velocity=Mathf.Clamp01(speed/18);
            rail.pitch=.58f+velocity*1.05f;
            rail.panStereo=Mathf.Clamp(Vector3.Dot(Quaternion.Euler(0,p.Yaw,0)*Vector3.right,nearest.normalized),-.74f,.74f);
            rail.volume=Mathf.MoveTowards(rail.volume,(1-lost)*sound*closeness*(.068f+velocity*.39f),Time.deltaTime*.9f);
        }
        public void Creak()=>Play("Step1",.31f,RandomRange(.48f,.65f));
        public void Water()=>Play("Refill",.61f,.85f);
        public void Grab()=>Play("Build",.45f,1.14f);
        public void Bite(){Play("Click",.41f,1.58f);Play("Gather",.47f,1.32f);}
        public void Catch(){Play("Refill",.43f,1.32f);Play("Craft",.37f,1.17f);}
        public void Cast()=>Play("Swing",.29f,.73f);
        public void Click() => Play("Click",.24f,RandomRange(.94f,1.08f));

        public void Action(IServerCall command,SiteKind? site,bool success)
        {
            if(command is AttackRequest)
            {
                if(swingWait>0) return;
                swingWait=.23f;
                Play("Swing",.30f,RandomRange(.89f,1.1f),.12f);
                if(success) Play("Impact",.51f,RandomRange(.89f,1.08f));
                return;
            }
            if(!success)
            {
                if(burstWait<=0) Play("Click",.18f,.63f);
                burstWait=.22f;
                return;
            }
            float pitch=RandomRange(.93f,1.07f);
            if(command is RemoveRequest) Play("Build",.31f,.76f);
            else if(command is CraftRequest) Play("Craft",.41f,pitch);
            else if(site==SiteKind.Sprinkler) Play("Pour",.44f,.91f*pitch);
            else if(site==SiteKind.Plot) Play(command is UseRequest plot && ripe.Contains(plot.siteId)?"Gather":"Pour",.42f,pitch);
            else if(site==SiteKind.Stump) Play("Build",.36f,.88f*pitch);
            else if(site==SiteKind.Scrap) Play("Gather",.43f,.75f*pitch);
            else if(command is UseRequest build && build.tool is Tool.Sprinkler or Tool.Beacon) Play("Build",.45f,pitch);
            else Play("Sow",.46f,pitch);
        }

        public void Tick(WorldState w, Worker p, float walk01)
        {
            if(!group) return;
            float dt=Mathf.Min(.15f,Time.unscaledDeltaTime);
            fade=Mathf.MoveTowards(fade,1,dt*1.8f);
            swingWait-=dt;
            burstWait-=dt;
            bool active=w!=null && p!=null;
            float t=p?.FallTime??0;
            if(t>0&&fallTime==0)Play("Swing",.42f,.68f);
            if(t>=2.81f&&fallTime<2.81f)Play("Impact",.65f,.44f);
            fallTime=t;
            lost=t>0?Mathf.InverseLerp(2.27f,3.24f,t):Mathf.MoveTowards(lost,0,dt*1.8f);
            ballast.volume=sound*.29f*Mathf.InverseLerp(3.8f,5.36f,t)*(1-Mathf.InverseLerp(TrainRiders.ReturnTime-.68f,TrainRiders.ReturnTime,t));
            bool same=active && playing && seed==w.Seed && worker==p.Id;
            playing=active;
            bool boss=false, windup=false;
            float dusk=0,pressure=0;
            bool exhaust=false;
            ripe.Clear();
            if(active)
            {
                if(!same)lastHorn=0;
                foreach(var call in w.Horns)
                {
                    if(call.Id<=lastHorn)continue;
                    lastHorn=call.Id;
                    if(!same||call.Age(w)>.55f)continue;
                    Vector3 offset=call.Origin-p.Pos;
                    float gain=.83f*Mathf.Clamp01(1-offset.magnitude/48);
                    if(gain>0)Play(horn.name,gain,1,Vector3.Dot(offset,Quaternion.Euler(0,p.Yaw,0)*Vector3.right)/18);
                }
                dusk=Mathf.InverseLerp(WorldQuery.SunsetAt,WorldQuery.NightAt,w.Time)*
                    (1-Mathf.InverseLerp(WorldQuery.DayLength-16,WorldQuery.DayLength,w.Time));
                foreach(var s in w.Sites)
                    if(s.Kind==SiteKind.Plot && s.Growth>=1) ripe.Add(s.Id);
                bool arrived=false;
                foreach(var b in w.Beasts)
                {
                    if(WorldQuery.Boss(b.Kind))
                    {
                        boss=true;
                        windup|=b.Intent==Intent.Windup;
                        if(b.Kind==BeastKind.Vacuum&&b.Intent==Intent.Windup)
                        {
                            float charge=VacuumCombat.Charge(b);
                            exhaust=VacuumCombat.Warning(b)<=0;
                            pressure=(.28f+.6f*charge)*Mathf.InverseLerp(26,5,(b.Pos-p.Pos).magnitude);
                            turbine.pitch=.64f+.78f*charge+.12f*VacuumCombat.Phase(b);
                            if(same&&exhaust&&!blowing)Play("Swing",pressure*.77f,.56f);
                        }
                        if(b.Storm!=null) StormAudio(b.Storm,same);
                    }
                    if(b.Id>highWater) arrived=true;
                }
                if(same)
                {
                    if(w.Orders>orders) Play("Depart",.50f);
                    if(p.Hp<hp) Play("Hurt",.54f,p.Hp==0?.69f:1);
                    if(w.Bosses>bosses || w.Day>previousDay) Play("Clear",.49f);
                    else if(w.Kills>kills) Play("Gather",.26f,.77f);
                    if(TrainIncursions.Incoming(w)&&!warningSignal)Play("Warning",.62f,.83f);
                    if(!approach&&w.Dispatch>0&&w.Dispatch<=TrainIncursions.ApproachTime)
                        Play("Depart",.44f,.75f,-.46f);
                    if(tripLeft>0&&w.Dispatch<=0)Play("Build",.64f,.52f);
                    if(SkyFishing.Riding(p)&&!rider)Play("Gather",.5f,p.Ride==MountKind.Whale?.46f:1.25f);
                    if(arrived) Play(boss?"Warning":"Intruder",boss?.57f:.39f,boss?.84f:1);
                    if(windup && !warned) Play("Intruder",.30f,1.23f);
                    if(p.Hp>0 && walk01>.03f)
                    {
                        float pace=Mathf.Clamp01(walk01);
                        stride+=dt*Mathf.Lerp(1.28f,3.08f,pace);
                        if(stride>=1)
                        {
                            stride-=1;
                            step=(step+1+variance.Next(2))%Steps.Length;
                            Play(Steps[step],.121f+pace*.124f,RandomRange(.87f,1.09f),RandomRange(-.12f,.12f));
                        }
                    }
                    else stride=.46f;
                }
                seed=w.Seed;
                worker=p.Id;
                previousDay=w.Day;
                orders=w.Orders;
                kills=w.Kills;
                bosses=w.Bosses;
                phase=w.Phase;
                highWater=w.NextId;
                hp=p.Hp;
                warned=windup;
                warningSignal=TrainIncursions.Incoming(w);
                approach=w.Dispatch>0&&w.Dispatch<=TrainIncursions.ApproachTime;
                rider=SkyFishing.Riding(p);tripLeft=w.Dispatch;
                boss|=warningSignal||w.Incursion>0;
                bool heavy=w.Beasts.Exists(x=>x.Kind==BeastKind.Leviathan);
                if(same&&heavy&&!leviathan)Play("Intruder",.67f,.41f);
                leviathan=heavy;
            }
            blowing=exhaust;
            turbine.volume=Mathf.MoveTowards(turbine.volume,pressure*sound,dt*4);
            if(!active)rail.volume=0;
            float nearby=0;
            if(active&&!boss&&CapyVisits.Visiting(w))
            {
                float approachTime=Mathf.Min(w.CapyClock,CapyVisits.Length-w.CapyClock);
                float flight=GameRules.Current.World.CapyFlight;
                var delta=w.CapySpot-p.Pos;
                nearby=Mathf.InverseLerp(13,3,delta.magnitude)*Mathf.InverseLerp(.52f*flight,flight,approachTime);
                visitors.panStereo=Mathf.Clamp(Vector3.Dot(delta,Quaternion.Euler(0,p.Yaw,0)*Vector3.right)*.09f,-.55f,.55f);
            }
            islandMix=active?Mathf.MoveTowards(islandMix,nearby,dt*1.35f):0;
            if(islandMix>0&&!visitors.isPlaying)
            {
                visitors.time=Mathf.Repeat(w.CapyClock,visitors.clip.length);
                visitors.Play();
            }
            if(islandMix==0&&visitors.isPlaying)visitors.Stop();
            nightMix=Mathf.MoveTowards(nightMix,dusk,dt*.42f);
            bossMix=Mathf.MoveTowards(bossMix,boss?1:0,dt*(boss?.69f:.34f));
            Mix();
        }

        void StormAudio(LeviathanStorm s,bool same)
        {
            int wave=StormCombat.StormFired(s);
            if(same && s.Active)
            {
                if(lastStorm!=s.Serial && wave==0)Play("Intruder",.35f,.65f+.125f*s.Phase);
                if(wave>lastWave && s.Serial==lastStorm)
                {
                    Play("Swing",.54f,.56f+.13f*wave);
                    Play("Impact",.28f,.58f+.08f*s.Phase);
                }
            }
            lastStorm=s.Serial;
            lastWave=wave;
        }

        public void Dispose()
        {
            if(group)
            {
                group.SetActive(false);
                Object.Destroy(group);
            }
            islandMix=0;
            if(visitors&&visitors.clip)Object.Destroy(visitors.clip);
            if(motor)Object.Destroy(motor);
            if(wheels)Object.Destroy(wheels);
            if(buzz)Object.Destroy(buzz);
            if(horn)Object.Destroy(horn);
            if(turbine&&turbine.clip)Object.Destroy(turbine.clip);
            group=null;
            playing=false;
            fade=bossMix=nightMix=swingWait=burstWait=0;
            clips.Clear();
            ripe.Clear();
        }
    }
}
