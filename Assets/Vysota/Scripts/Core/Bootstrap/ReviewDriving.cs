#if VYSOTA_QA && !UNITY_EDITOR
using System.Collections;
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
            readonly bool recordSteering=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-steering-clip")>=0;
            int clipFrame;
            IEnumerable Steering(string title,Transform cabin,Worker driver)
            {
                var wheel=cabin.Find("Steering Wheel");
                var gloves=wheel.Find("Driving gloves");
                var jacket=cabin.Find(driver.Tractor?"Operator":"Driver");
                var neutral=wheel.localRotation;
                int prior=Time.captureFramerate;
                Time.captureFramerate=24;
                try
                {
                    foreach(int sign in new[]{0,-1,1,0})
                    {
                        if(driver==p)
                        {
                            if(sign==0)Press();
                            else if(recordSteering)Press(Key.W,sign<0?Key.A:Key.D);
                            else Press(sign<0?Key.A:Key.D);
                        }
                        int frames=sign==0?(driver.Steering==0?9:21):sign<0?24:32;
                        for(int i=0;i<frames;i++)
                        {
                            if(recordSteering&&driver==p&&sign!=0&&i==(driver.Tractor?7:11))Press(sign<0?Key.A:Key.D);
                            if(driver!=p)driver.SteeringAngle=Mathf.MoveTowards(driver.SteeringAngle,
                                sign*GameRules.Current.Transport.CarParkedSteer,GameRules.Current.Transport.SteeringRate/24f);
                            yield return null;
                            Check(gloves.gameObject.activeInHierarchy&&c.visual.View==VehicleView.Seat,title+" visible gloves");
                            int arms=0;
                            foreach(Transform arm in jacket)
                            {
                                if(arm.name!="Forearm")continue;
                                int side=arms++==0?-1:1;
                                var end=arm.TransformPoint(V.forward*(driver.Tractor?.34f:.266f));
                                V grip=gloves.InverseTransformPoint(end);
                                Check(grip.x*side>0&&Mathf.Abs(grip.z+.007f)<.001f&&
                                    Mathf.Abs(new Vector2(grip.x,grip.y).magnitude-(driver.Tractor?.198f:.157f))<.001f,
                                    title+" wrist follows rim");
                            }
                            Check(arms==2,title+" both arms");
                            if(recordSteering)c.visual.SavePhoto(System.IO.Path.Combine(path,$"steer-{clipFrame++:D4}.png"));
                        }
                        float angle=V.SignedAngle(neutral*V.up,wheel.localRotation*V.up,neutral*V.forward);
                        Check(sign==0?Mathf.Abs(angle)<1:angle*sign<-25,title+" angle "+angle+" for "+sign);
                        if(sign!=0)Shot(title+(sign<0?"-left":"-right"));
                    }
                }
                finally{Time.captureFramerate=prior;}
            }

            internal IEnumerator VehicleViews()
            {
                Start();
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                yield return wait;
                var hud=ui.Canvas.GetComponentInChildren<HUDView>(true);
                void Frame(string title,VehicleView mode)
                {
                    Check(c.visual.View==mode,title+" view");
                    var text=p.Tractor?hud.Command:hud.FlightKeys;
                    if(p.Tractor||p.Flying)
                    {
                        Check(text.isActiveAndEnabled&&text.text.Contains(c.Binding(Control.ChangeView)),title+" camera prompt "+text.text);
                        Check(!text.isTextOverflowing&&!text.isTextTruncated,title+" readable controls");
                    }
                    Shot(title);
                }

                var car=w.Cars[0];
                car.Pos=new V(0,0,-19);car.Yaw=0;
                Stand(car.Pos+V.left*2.3f,90,10);yield return wait;
                foreach(var step in Tap(Key.V))yield return step;
                Check(c.visual.View==VehicleView.Chase&&!p.Flying,"walking ignores V");
                Act(Requests.Flight(1,default));yield return wait;
                Frame("01-road",VehicleView.Chase);
                Press(Key.V);yield return wait;
                var motor=c.FlightControls.fleet.Motor(1);
                Check(!motor.DriverHead.gameObject.activeSelf,"own head out of sight");
                Frame("02-driver",VehicleView.Seat);
                Press();yield return null;
                foreach(var step in Steering("02-driver",motor.CabinFrame,p))yield return step;
                var heading=p.Yaw;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=new Vector2(.95f,0)});
                yield return wait;
                PadUp();yield return null;
                Check(Mathf.Abs(Mathf.DeltaAngle(heading,c.cam.transform.eulerAngles.y))>12&&
                    Mathf.Abs(Mathf.DeltaAngle(heading,p.Yaw))<1,"look without steering");
                Shot("02-look");
                Press(Key.W);yield return wait;
                Check(p.Pos.z>car.Pos.z||c.FlightControls.AirSpeed>0,"road motion");
                Frame("03-moving",VehicleView.Seat);
                Press();yield return null;
                foreach(var step in Tap(Key.V))yield return step;
                Check(motor.DriverHead.gameObject.activeSelf,"driver visible again");
                Frame("04-hood",VehicleView.Hood);
                foreach(var step in Tap(Key.V))yield return step;
                Frame("05-back",VehicleView.Chase);
                Pad(GamepadButton.RightStick);yield return null;PadUp();yield return wait;
                Frame("06-stick",VehicleView.Seat);
                Press(Key.Space);yield return new WaitForSecondsRealtime(.88f);Press();yield return wait;
                Check(p.Pos.y>0,"airborne");
                Frame("07-flight",VehicleView.Seat);
                foreach(var step in Tap(Key.V))yield return step;
                Frame("08-air-hood",VehicleView.Hood);
                Press(Key.LeftCtrl);
                for(float t=0;t<5&&p.Pos.y>.01f;t+=Time.deltaTime)yield return null;
                Press();yield return wait;
                Check(CrewActions.Grounded(w,p),"landed");
                foreach(var step in Tap(Key.V))yield return step;
                foreach(var step in Tap(Key.V))yield return step;
                Act(Requests.Flight(0,default));yield return wait;
                Check(!p.Flying&&c.visual.View==VehicleView.Chase&&motor.DriverHead.gameObject.activeSelf,"driver exit");
                var gloves=motor.CabinFrame.Find("Steering Wheel/Driving gloves");
                Check(!gloves.gameObject.activeInHierarchy,"empty car");
                Stand(car.Pos+V.right*2.3f,270,10);yield return wait;
                Act(Requests.Passenger(1));yield return wait;
                foreach(var step in Tap(Key.V))yield return step;
                Check(p.Passenger&&c.visual.View==VehicleView.Seat,"passenger can look out while waiting");
                Check(!motor.PassengerHead.gameObject.activeSelf,"hide local passenger");
                var pilot=Farm.Join(w,741,"Pilot");
                pilot.Pos=car.Pos+V.left*2.3f;
                FarmCommands.Apply(w,pilot.Id,Requests.Flight(1,default));
                yield return wait;
                Check(pilot.Flying&&!pilot.Passenger&&motor.DriverHead.gameObject.activeInHierarchy,"driver stays visible");
                Check(motor.CabinFrame.InverseTransformPoint(c.cam.transform.position).x>0,"right front seat");
                Frame("08-passenger",VehicleView.Seat);
                float course=pilot.Yaw;
                Check(gloves==motor.CabinFrame.Find("Steering Wheel/Driving gloves"),"reuse steering hands");
                c.visual.LookAround(new Vector2(-53,-10),0,false);
                yield return wait;
                foreach(var step in Steering("08-passenger",motor.CabinFrame,pilot))yield return step;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.left});
                for(float t=0;t<2&&Mathf.Abs(Mathf.DeltaAngle(course,c.cam.transform.eulerAngles.y))<77;t+=Time.deltaTime)
                    yield return null;
                PadUp();yield return null;
                Check(Mathf.Abs(Mathf.DeltaAngle(course,c.cam.transform.eulerAngles.y))>60&&
                    Mathf.Approximately(course,pilot.Yaw),"look at driver without steering");
                Frame("08-driver-side",VehicleView.Seat);
                foreach(var step in Tap(Key.V))yield return step;
                Check(motor.PassengerHead.gameObject.activeSelf,"passenger restored");
                Frame("08-passenger-out",VehicleView.Chase);
                pilot.Pos+=V.up*5;pilot.Yaw+=35;
                yield return wait;
                Pad(GamepadButton.RightStick);yield return null;PadUp();yield return wait;
                Frame("08-passenger-air",VehicleView.Seat);
                Check(c.cam.transform.position.y>5&&Mathf.Abs(Mathf.DeltaAngle(pilot.Yaw,c.cam.transform.eulerAngles.y))<2,
                    "passenger follows pilot in flight");
                foreach(var step in Tap(Key.V))yield return step;
                Check(c.visual.View==VehicleView.Chase,"no hood for flying passenger");
                pilot.Pos-=V.up*5;
                yield return wait;
                foreach(var step in Tap(Key.V))yield return step;
                Act(Requests.Flight(0,default));yield return wait;
                Check(!p.Passenger&&!p.Flying&&c.visual.View==VehicleView.Chase,"passenger exit");
                Farm.Leave(w,pilot.Id);
                yield return wait;

                a.Equipment|=FarmWorks.TractorKey|FarmWorks.CartKey|(1<<(int)Implement.Header);
                var start=new V(0,0,-31);
                w.Tractor.Pos=start;w.Tractor.Yaw=0;
                a.CartAt=start+V.back*4;
                Stand(start+V.left*3,90,12);yield return wait;
                Act(Requests.Tractor(default));yield return wait;
                Check(p.Tractor,"board tractor");
                Frame("09-tractor",VehicleView.Chase);
                foreach(var step in Tap(Key.G))yield return step;
                Check(ui.Managing,"machine menu");
                foreach(var step in Tap(Key.V))yield return step;
                Check(c.visual.View==VehicleView.Chase,"no switching through UI");
                c.Resume();yield return wait;
                a.Tool=Implement.Header;
                a.Bin[0]=4;
                yield return wait;
                foreach(var step in Tap(Key.V))yield return step;
                Frame("10-tractor-seat",VehicleView.Seat);
                var tractorCab=GameObject.Find("Tractor 54/Center of Mass/Chassis/Hood and Cab").transform;
                Check(a.BinCount==4,"V does not tip the bin");
                string Prompt()=>hud.Command.text;
                bool Keys()=>Prompt().Contains(c.Binding(Control.Jump))&&Prompt().Contains(c.Binding(Control.Sprint))&&
                    Prompt().Contains(c.Binding(Control.Secondary));
                Check(Keys()&&Prompt().Contains(c.Binding(Control.Unload)),"raised header controls "+Prompt());
                foreach(var step in Tap(Key.U))yield return step;
                Check(a.BinCount==0&&a.CartCount==4&&c.visual.View==VehicleView.Seat,"tip with U");
                if(recordSteering)yield return new WaitForSecondsRealtime(3);
                foreach(var step in Steering("10-tractor",tractorCab,p))yield return step;
                foreach(var step in Tap(Key.R))yield return step;
                Check(a.Lowered&&!Keys()&&Prompt().Contains(c.Binding(Control.Secondary)),"working controls");
                Frame("11-working",VehicleView.Seat);
                foreach(var step in Tap(Key.V))yield return step;
                Frame("12-tractor-hood",VehicleView.Hood);
                foreach(var step in Tap(Key.R))yield return step;
                Check(!a.Lowered&&Keys(),"lift restores stunts");
                foreach(var step in Tap(Key.V))yield return step;
                Frame("13-chase",VehicleView.Chase);
                Pad(GamepadButton.RightStick);yield return null;PadUp();yield return wait;
                Frame("14-stick",VehicleView.Seat);
                c.Save();
                Press(Key.W,Key.LeftShift);yield return wait;
                float boosted=c.TractorSpeed;
                Check(boosted>0,"acceleration");
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));
                yield return new WaitForSecondsRealtime(.18f);
                Check(c.TractorSpeed<boosted,"handbrake overrides throttle");
                InputSystem.QueueStateEvent(mouse,new MouseState());
                yield return wait;
                Press(Key.W,Key.Space);yield return null;yield return null;
                Check(c.TractorControls.gearbox.Flying,"jump with raised header");
                Press();yield return new WaitForSecondsRealtime(1.7f);
                Check(!c.TractorControls.gearbox.Flying&&c.visual.View==VehicleView.Seat,"landed in seat");
                Frame("15-after-jump",VehicleView.Seat);
                Act(Requests.Tractor(default));yield return wait;
                Check(!p.Tractor&&c.visual.View==VehicleView.Chase,"tractor exit");
                Check(!tractorCab.Find("Steering Wheel/Driving gloves").gameObject.activeInHierarchy,"empty tractor");
                Shot("16-foot");
                c.End(false);
                yield return null;
            }
        }
    }
}
#endif
