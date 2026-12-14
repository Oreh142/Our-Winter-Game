#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator TuningTest()
        {
            yield return new WaitForSecondsRealtime(.52f);
            Begin(Mode.Solo,true,false);
            var w=session.World;
            w.Time=42;
            w.Money=1200;
            var style=w.Cars[0].Style;
            yield return new WaitForSecondsRealtime(.38f);
            yield return Tap(Key.H);
            yield return new WaitForSecondsRealtime(.29f);
            ui.PressControl(nameof(GarageView.TuneCar));
            yield return new WaitForSecondsRealtime(.25f);
            ui.PressTuning("Fitting1");
            yield return Snap("101-paint",.55f);
            if(style.Installed!=0||w.Money!=1200)Debug.LogError("QA preview changed car or wallet");
            ui.PressTuning("Fit");
            yield return new WaitForSecondsRealtime(.33f);
            ui.PressTuning("Group2");
            yield return null;
            ui.PressTuning("Fitting1");
            yield return Snap("102-cardboard",.44f);
            ui.PressTuning("Fit");
            yield return new WaitForSecondsRealtime(.32f);

            IEnumerator EquipTuning(int group,int index)
            {
                ui.PressTuning("Group"+group);
                yield return null;
                ui.PressTuning("Fitting"+index);
                yield return null;
                int was=w.Money;
                int code=group*8+index;
                int price=style.Owns(code)?0:CarParts.Menu[group][index].Price;
                ui.PressTuning("Fit");
                yield return new WaitForSecondsRealtime(.24f);
                if(w.Money!=was-price||style.Current(group)!=index)Debug.LogError("QA tuning transaction "+code);
            }
            yield return EquipTuning(CarParts.Trim,0);
            yield return EquipTuning(CarParts.Roof,2);
            yield return EquipTuning(CarParts.Rims,2);
            yield return EquipTuning(CarParts.Spoiler,2);
            yield return EquipTuning(CarParts.Lights,4);
            yield return EquipTuning(CarParts.Decal,3);
            yield return EquipTuning(CarParts.Neon,1);
            yield return Snap("103-tuned",.51f);
            ui.PressTuning("BackGarage");
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.H);
            var car=w.Cars[0];
            var q=Quaternion.Euler(0,car.Yaw,0);
            art.HideHands=true;
            StandAt(car.Pos+q*new Vector3(-3.38f,0,-3.48f),car.Yaw+44,9);
            w.Time=WorldQuery.NightAt+1;
            w.Phase=Phase.Night;w.Wave=1;
            yield return Snap("104-night",.67f);
            bool passed=style.Owns(17)&&style.Current(CarParts.Roof)==2&&style.Current(CarParts.Neon)==1&&w.Money<1200;
            Debug.Log("QA tuning complete installed="+style.Installed+" money="+w.Money);
            End(false);
            Application.Quit(passed?0:18);
        }
    }
}
#endif
