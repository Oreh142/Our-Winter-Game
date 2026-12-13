using System;
using Vysota.Net;

namespace Vysota
{
    public static class TuningChecks
    {
        static void Test(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Tuning: "+reason);
        }

        public static void Run()
        {
            var w=Farm.Create(1034);
            var owner=Farm.Join(w,881,"Лада");
            var friend=Farm.Join(w,882,"Гость");
            w.Cars.Add(new ParkedCar{Pos=Farm.Parking(2)});
            var style=w.Cars[0].Style;
            Test(style!=null&&style.Installed==0&&style.Collection==0,"default");
            w.Money=219;
            var cab=CarParts.Command(1,CarParts.Roof,2);
            Farm.Apply(w,owner.Id,cab);
            Test(w.Money==219&&!style.Owns(cab.Count),"insufficient funds");
            w.Money=8200;
            Test(Farm.Preview(w,owner.Id,cab)&&style.Installed==0&&w.Money==8200,"preview must be read-only");
            Farm.Apply(w,owner.Id,cab);
            Farm.Apply(w,friend.Id,cab);
            Test(w.Money==7980&&style.Current(CarParts.Roof)==2,"concurrent selection charged twice");
            Test(!w.Cars[1].Style.Owns(cab.Count)&&w.Cars[1].Style.Installed==0,"shared unlock across cars");
            for(int g=0;g<CarParts.Menu.Length;g++)
            {
                var options=CarParts.Menu[g];
                Test(options.Length<=8&&options[0].Price==0,"catalog");
                for(int index=1;index<options.Length;index++)
                {
                    var command=CarParts.Command(1,g,index);
                    int price=options[index].Price;
                    Test(price>=20&&price<=220,"pricing");
                    int before=w.Money;
                    int cost=style.Owns(command.Count)?0:price;
                    uint installed=style.TryOn(command.Count);
                    Farm.Apply(w,owner.Id,command);
                    Test(style.Installed==installed&&style.Current(g)==index&&style.Owns(command.Count),"selection");
                    Test(before-cost==w.Money,"price");
                    Farm.Apply(w,friend.Id,CarParts.Command(1,g,0));
                    Farm.Apply(w,owner.Id,command);
                    Test(style.Installed==installed&&w.Money==before-cost,"restore");
                }
            }
            int balance=w.Money;
            uint key=style.Installed;
            foreach(var bad in new[]{new FarmCommand{Action=Verb.Tune,Target=1,Count=255},
                CarParts.Command(1,CarParts.Roof,6),CarParts.Command(3,0,1),CarParts.Command(0,1,1)})
            {
                Test(!Farm.Preview(w,friend.Id,bad),"invalid slot or id");
                Farm.Apply(w,friend.Id,bad);
                Test(key==style.Installed&&w.Money==balance,"invalid purchase");
            }
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Test(copy.Cars[0].Style.Installed==key&&copy.Cars[0].Style.Collection==style.Collection,"snapshot");
            Test(copy.Cars[1].Style.Installed==0&&copy.Cars[1].Style.Collection==0,"second car");
            copy.Money=0;
            Farm.Apply(copy,friend.Id,CarParts.Command(1,CarParts.Paint,1));
            Test(copy.Cars[0].Style.Current(CarParts.Paint)==1&&copy.Money==0,"re-equip from empty wallet");
#if UNITY_EDITOR
            UnityEngine.Debug.Log("Tuning selection, unlocks, pricing, invalid commands and snapshot round-trip passed");
#endif
        }
    }
}
