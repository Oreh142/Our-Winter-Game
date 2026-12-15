using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class BenchMode : InteractionMode
    {
        float photoYaw,photoPitch,photoDistance,seatLock,previousContact;
        public override bool Inventory => true;
        public override void Enter(FarmClient client,Worker p)
        {
            client.art.HideHands=false;
            seatLock=Time.unscaledTime+.29f;
            previousContact=0;
            photoYaw=client.Play.World.Layout.Seat(p.Seat).Yaw+180;
            photoPitch=6;photoDistance=3.22f;
        }
        public override void Input(FarmClient client,Worker p,float dt,bool play)
        {
            if(!play)return;
            var pusher=p.Bumped!=0?p:BenchSeats.BumpingNeighbour(client.session.World,p);
            float current=pusher?.SlideLeft??0;
            float contact=BenchSeats.BumpDuration*(1-BenchSeats.ContactAt);
            if(previousContact>contact&&current<=contact&&current>0){client.sound.Grab();client.sound.Creak();}
            previousContact=current;
            var look=client.LookDelta(256,Time.deltaTime);
            photoYaw=Repeat(photoYaw+look.x,360);
            photoPitch=Clamp(photoPitch-look.y,-9,62);
            float wheel=client.Inputs.Vector(Control.Scroll).y;
            int zoom=(client.Inputs.Pressed(Control.NextSlot)?1:0)-(client.Inputs.Pressed(Control.PreviousSlot)?1:0);
            if(Abs(wheel)>.01f)zoom=(int)Sign(wheel);
            photoDistance=Clamp(photoDistance-zoom*.28f,1.56f,6.4f);
            int side=(client.Inputs.Pressed(Control.Right)?1:0)-(client.Inputs.Pressed(Control.Left)?1:0);
            if(side!=0&&Time.unscaledTime>=seatLock&&p.SlideLeft<=0){
                // Follow screen left/right, even if the photo camera orbits behind the bench.
                if(Vector3.Dot(client.cam.transform.right,client.session.World.Layout.Seat(p.Seat).Axis)<0)side=-side;
                client.session.Do(FarmObject.Input(p,Bench.Slide,side));
                seatLock=Time.unscaledTime+.18f;
            }
            if(Time.unscaledTime>=seatLock&&client.Inputs.Pressed(Control.Interact)){
                seatLock=Time.unscaledTime+.32f;
                client.session.Do(FarmObject.Input(p));
            }
            if(p.Seat!=0&&client.Inputs.Pressed(Control.Primary))client.CrewControls.Photograph();
        }
        public override void Exit(FarmClient client,Worker p)
        {
            if(p==null||BenchSeats.DisplacedFrom(client.Play.World,p)==0)return;
            client.sound.Creak();
            client.visual.Impulse(.44f);
        }
        public override void Draw(FarmClient client,Worker p) =>
            client.visual.Portrait(client.Play.World.Layout.Seat(p.Seat),photoYaw,photoPitch,photoDistance);
        public override string Hint(FarmClient client,Worker p) => "";
    }
}
