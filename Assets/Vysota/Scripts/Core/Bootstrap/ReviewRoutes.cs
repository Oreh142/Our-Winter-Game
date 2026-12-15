#if VYSOTA_QA && !UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            internal IEnumerator Routes()
            {
                Start();
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                yield return wait;
                Check(BusPier.Walkable(p.Pos)&&c.body.isGrounded,"feet on the pier");
                Shot("01-arrived");
                Stand(BusPier.Stop,90,13);
                Press(Key.W);yield return new WaitForSecondsRealtime(2.3f);Press();yield return wait;
                Check(p.Pos.x>BusPier.Rim.x+1&&p.Pos.x<BusPier.Rim.x+16,"walk off the pier");
                var guest=Farm.Join(w,741,"Traveller","pier-review");
                BusTrip.Arrive(w,guest);
                var trip=BusTrip.Active(w);
                c.session.Tick(trip.Landing+.6f);yield return wait;
                var rim=BusPier.Rim;
                Panorama("02-dock",rim+new V(11,7,-10),rim+new V(-4,1,0),52);
                c.session.Tick(1.75f);yield return wait;
                Panorama("03-steps",rim+new V(3,2.2f,5),rim+new V(-5,1.22f,0),54);
                c.session.Tick(.9f);
                Check(!guest.OnBus&&BusPier.Walkable(guest.Pos),"arrival stop");
                BusTrip.Depart(w,guest);Farm.Leave(w,guest.Id);
                c.session.Tick(trip.Duration-trip.Elapsed+.1f);
                var pickup=BusTrip.Active(w);
                Check(pickup.Pickup&&pickup.Stop==trip.Stop,"pickup stop");
                c.session.Tick(pickup.Landing+2.96f);yield return wait;
                Panorama("04-escort",rim+new V(-1,2.14f,3),pickup.Stop+V.up*1.06f,53);
                c.session.Tick(15);yield return wait;
                Check(BusTrip.Active(w)==null,"pier clear");
                Panorama("05-pier",rim+new V(-13,6,-9),rim+new V(-2,1,0),55);

                var bench=w.Layout.Seat(1);
                var visitor=Farm.Join(w,742,"Bench","bench-review");
                Stand(bench.Exit(1),bench.Yaw+180,20);
                visitor.Pos=bench.Exit(2);
                yield return wait;
                int benchId=w.Objects[w.Layout.Slots<Bench>()[0]].Id;
                Act(Requests.Interact(benchId,1,Bench.Sit,1));
                FarmCommands.Apply(w,visitor.Id,Requests.Interact(benchId,2,Bench.Sit,2));
                yield return wait;
                Check(visitor.Seat==2&&p.Seat==1,"two bench occupants");
                Shot("05-seated");
                while(Meadow.Hash(w.Seed,w.Nudges)%4!=0)w.Nudges++;
                Act(FarmObject.Input(p,Bench.Slide,1));
                for(float t=0;t<1&&visitor.Seat!=0;t+=Time.deltaTime)yield return null;
                Check(visitor.Seat==0,"contact releases neighbour");
                yield return new WaitForSecondsRealtime(.16f);
                Shot("05-contact");
                yield return wait;
                Check(visitor.Pos==bench.Exit(2)&&p.Seat==1,"stumble and land");
                Shot("05-stand");
                yield return new WaitForSecondsRealtime(1);
                FarmCommands.Apply(w,visitor.Id,Requests.Interact(benchId,2,Bench.Sit,2));
                while(Meadow.Hash(w.Seed,w.Nudges)%4!=0)w.Nudges++;
                FarmCommands.Apply(w,visitor.Id,FarmObject.Input(visitor,Bench.Slide,-1));
                yield return new WaitForSecondsRealtime(.97f);
                Check(p.Seat==0&&c.body.enabled&&c.Interactions.Mode==null,"local bench exit");
                Farm.Leave(w,visitor.Id);
                var at=new V(0,0,-42);
                V eye=at+new V(4.3f,6.6f,-6);
                Stand(at+V.left*8,90);yield return wait;
                Panorama("06-grass",eye,at,59);
                for(int i=0;i<7;i++)
                {
                    for(int j=0;j<=36;j++)
                    {
                        float x=(j-18)*.45f*(i%2==0?1:-1);
                        Stand(at+new V(x,0,Mathf.Sin(x*.52f)*1.24f),90);
                        c.session.Tick(.09f);
                    }
                    yield return null;
                }
                yield return wait;
                Check(Trails.Worn(w,at),"well used path");
                Panorama("07-path",eye,at,59);
                w.Day=1;yield return wait;
                Panorama("08-snow",eye,at,59);
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                var car=w.Cars[0];
                car.Pos=new V(0,0,-30);car.Yaw=0;
                Stand(car.Pos+V.left*2.3f,90);yield return wait;
                Act(Requests.Flight(1,default));yield return wait;
                Shot("09-wheel");
                Press(Key.H);yield return null;yield return null;
                Check(w.Horns.Count==1,"keyboard H");
                var source=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
                    .FirstOrDefault(s=>s.clip&&s.clip.name=="Car horn");
                Check(source&&source.volume>0,"horn audio routed");
                var samples=new float[source.clip.samples];
                Check(source.clip.GetData(samples,0)&&samples.Max()>.2f&&samples.Min()<-.2f,"audible clip");
                using(var data=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(path,"horn.f32"))))
                    foreach(float sample in samples)data.Write(sample);
                yield return new WaitForSecondsRealtime(1.23f);
                Check(w.Horns.Count==1,"one honk per press");Press();
                c.session.Tick(5);yield return wait;
                Pad(GamepadButton.LeftStick);yield return null;yield return null;
                Check(w.Horns.Count==1,"left stick press");PadUp();
                yield return wait;Shot("10-pad");
                c.session.Tick(5);
                for(int n=0;n<9;n++)
                {
                    for(int step=0;step<=28;step++)
                    {
                        float z=(n%2==0?1:-1)*(step-14)*.55f;
                        p.Pos=new V(0,0,-28+z);
                        c.session.Tick(.08f);
                    }
                    yield return null;
                }
                p.Pos=new V(0,0,-29);
                yield return wait;
                Panorama("10-road",new V(3.7f,9.7f,-36),new V(0,0,-29),57);
                w.Time=WorldQuery.NightAt+2;
                p.Pos=new V(0,16,-6);yield return wait;
                V above=new V(4,28,-14);
                Panorama("11-school",above,new V(4,15,12),75);
                Press(Key.H);yield return null;yield return null;Press();
                Check(w.Horns.Count==1&&w.Horns[0].Frightened!=0,"wild shoal startled");
                yield return new WaitForSecondsRealtime(.89f);
                Panorama("12-scatter",above,new V(4,15,12),75);
                c.End(false);
                yield return null;
            }
        }
    }
}
#endif
