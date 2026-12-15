using UnityEngine;

namespace Vysota
{
    public sealed class StationView : MechanicView<RailwayStation>
    {
        public FreightTrainView Train;
        public RailMotion Motion { get; private set; }
        public FarmAnchor Frame { get; private set; }
        protected override MechanicPlacement Placement() => RailwayStation.Place(Anchor);

        protected override void CheckParts()
        {
            Local(Train,nameof(Train));
            Train.Validate();
        }
        protected override void Bound(WorldState world)
        {
            Frame=Anchor;
            Motion=new RailMotion();
        }
        protected override void Draw(RailwayStation state,MechanicFrame frame)
        {
            var world=frame.World;
            bool active=world.DispatchDepot==ObjectId;
            Motion.Tick(world.Trade.Departures,active?world.Dispatch:0,frame.Delta,frame.Host);
            // Riders and handrails follow the same interpolated train clock between snapshots.
            if(!frame.Host)foreach(var rider in world.Workers)
            {
                if(rider.RailDepot!=ObjectId)continue;
                if(rider.FallTime==0)rider.Pos=RailTrajectory.Place(Frame,TrainRiders.Footboard(Motion.Position.x,rider.RailSeat));
                else
                {
                    rider.FallTime=Mathf.Max(.001f,Motion.Elapsed-TrainRiders.ReleaseAt(rider.RailSeat));
                    rider.Pos=RailTrajectory.Place(Frame,TrainRiders.FallingBody(Mathf.Min(rider.FallTime,3.2f),rider.RailSeat));
                }
            }
            Train.transform.position=RailTrajectory.Place(Frame,Motion.Position);
            var local=WorldQuery.Player(world,frame.Level.LocalId);
            if(local!=null&&ObjectId==(local.RailDepot!=0?local.RailDepot:world.DispatchDepot))
                frame.Level.Sound?.Train(Train.transform.position,Motion.Speed,local,Frame.Rotation);
            bool visible=Motion.Elapsed<RailTrajectory.Turn-.05f||
                Motion.Elapsed>WorldQuery.TrainDuration-RailTrajectory.Turn+.05f;
            if(Train.gameObject.activeSelf!=visible)Train.gameObject.SetActive(visible);
            if(visible)Train.FreightDetails(frame.Seconds,Motion.Speed,active&&(world.Incursion>0||TrainIncursions.Incoming(world)||
                world.Trade.RaidTrip&&Motion.Elapsed<RailTrajectory.Turn));
        }
        protected override void Released() => Motion=null;
    }
}
