using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    internal enum VehicleView { Chase, Seat, Hood }

    sealed partial class Visuals
    {
        internal VehicleView View { get; private set; }
        internal bool OnboardView=>View!=VehicleView.Chase;
        (int car,bool passenger,bool tractor) seat;
        Vector2 glance;
        float lookHold;
        Transform hiddenOccupantPart;

        // A passenger can inherit the wheel in mid-air. A seat change always
        // starts a new cycle, even if the vehicle itself has not changed.
        internal void UpdateVehicleView(Worker rider,bool change)
        {
            var next=(car:rider?.Flying==true?rider.Car:0,passenger:rider?.Passenger==true,tractor:rider?.Tractor==true);
            if(next==seat&&(!change||(!next.tractor&&next.car<=0)))return;
            HideOccupantPart(null);
            View=next!=seat?VehicleView.Chase:View switch
            {
                VehicleView.Chase=>VehicleView.Seat,
                VehicleView.Seat when !next.passenger=>VehicleView.Hood,
                _=>VehicleView.Chase
            };
            seat=next;
            glance=Vector2.zero;
            lookHold=0;
        }

        void HideOccupantPart(Transform part)
        {
            if(hiddenOccupantPart==part)return;
            if(hiddenOccupantPart)hiddenOccupantPart.gameObject.SetActive(true);
            hiddenOccupantPart=part;
            if(part)part.gameObject.SetActive(false);
        }

        // Ground vehicles can look around without steering. In flight, horizontal
        // input still turns the car, so ease out any remaining sideways glance.
        internal void LookAround(Vector2 delta,float dt,bool moving,bool flying=false)
        {
            float limit=View==VehicleView.Seat?109:85;
            if(flying)glance.x=MoveTowards(glance.x,0,dt*250);
            else
            {
                glance.x=Clamp(glance.x+delta.x,-limit,limit);
                lookHold=Abs(delta.x)>.01f?.78f:Max(0,lookHold-dt);
                if(moving&&lookHold<=0)glance.x=Lerp(glance.x,0,1-Exp(-dt*4));
            }
            glance.y=Clamp(glance.y-delta.y,-42,47);
        }

        internal void MountedCamera(Transform frame,Transform part)
        {
            var config=GameConfig.Active.Camera;
            bool inside=View==VehicleView.Seat;
            HideOccupantPart(inside?part:null);
            bool tractor=seat.tractor;
            var point=tractor?(inside?config.TractorSeat:config.TractorHood):
                              (inside?config.CarSeat:config.CarHood);
            if(seat.passenger)point.x=-point.x;
            float pitch=tractor?config.TractorSight:config.CarSight;
            var rotation=frame.rotation*Quaternion.Euler(pitch+glance.y,glance.x,0);
            camera.transform.SetPositionAndRotation(frame.TransformPoint(point),rotation);
            camera.fieldOfView=inside?(tractor?config.TractorDriverFov:config.DriverFov):config.HoodFov;
        }
    }
}
