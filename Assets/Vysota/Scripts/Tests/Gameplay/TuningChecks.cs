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
            var owner=Farm.Join(w,881,"Lada");
            var friend=Farm.Join(w,882,"Guest");
            w.Cars.Add(new ParkedCar{Pos=CrewActions.Parking(2)});
            var style=w.Cars[0].Style;
            Test(style!=null&&style.Installed==0&&style.Collection==0,"default");
            w.Money=219;
            var cab=CarParts.Command(1,CarParts.Roof,2);
            FarmCommands.Apply(w,owner.Id,cab);
            Test(w.Money==219&&!style.Owns(cab.group*8+cab.choice),"insufficient funds");
            w.Money=8200;
            Test(FarmCommands.Preview(w,owner.Id,cab)&&style.Installed==0&&w.Money==8200,"preview must be read-only");
            FarmCommands.Apply(w,owner.Id,cab);
            FarmCommands.Apply(w,friend.Id,cab);
            Test(w.Money==7980&&style.Current(CarParts.Roof)==2,"concurrent selection charged twice");
            Test(!w.Cars[1].Style.Owns(cab.group*8+cab.choice)&&w.Cars[1].Style.Installed==0,"shared unlock across cars");
            for(int g=0;g<CarParts.Menu.Count;g++)
            {
                var options=CarParts.Menu[g];
                Test(options.Count<=8&&options[0].Price==0,"catalog");
                for(int index=1;index<options.Count;index++)
                {
                    var command=CarParts.Command(1,g,index);
                    int price=options[index].Price;
                    Test(price>=20&&price<=220,"pricing");
                    int before=w.Money;
                    int cost=style.Owns(command.group*8+command.choice)?0:price;
                    uint installed=style.TryOn(command.group*8+command.choice);
                    FarmCommands.Apply(w,owner.Id,command);
                    Test(style.Installed==installed&&style.Current(g)==index&&style.Owns(command.group*8+command.choice),"selection");
                    Test(before-cost==w.Money,"price");
                    FarmCommands.Apply(w,friend.Id,CarParts.Command(1,g,0));
                    FarmCommands.Apply(w,owner.Id,command);
                    Test(style.Installed==installed&&w.Money==before-cost,"restore");
                }
            }
            int balance=w.Money;
            uint key=style.Installed;
            foreach(var bad in new[]{Requests.Tune(1, 31, 7),
                CarParts.Command(1,CarParts.Roof,6),CarParts.Command(3,0,1),CarParts.Command(0,1,1)})
            {
                Test(!FarmCommands.Preview(w,friend.Id,bad),"invalid slot or id");
                FarmCommands.Apply(w,friend.Id,bad);
                Test(key==style.Installed&&w.Money==balance,"invalid purchase");
            }
            var paint=CarParts.Command(CarParts.Tractor,CarParts.Paint,3);
            Test(!FarmCommands.Preview(w,owner.Id,paint),"cannot paint before purchase");
            w.Works.Equipment=FarmWorks.TractorKey;
            w.Tractor.Pos=TractorActions.TractorHome;
            Test(!FarmCommands.Preview(w,owner.Id,paint),"must be at garage");
            owner.Pos=w.Tractor.Pos+UnityEngine.Vector3.left*3;
            w.Money=0;
            Test(!FarmCommands.Preview(w,owner.Id,paint),"cannot borrow a car unlock");
            w.Money=8200;
            for(int group=0;group<8;group++)
            {
                var choice=CarParts.Command(CarParts.Tractor,group,1);
                Test(FarmCommands.Preview(w,owner.Id,choice)&&w.Works.Livery.Current(group)==0,"preview only");
                int cash=w.Money;
                FarmCommands.Apply(w,owner.Id,choice);
                FarmCommands.Apply(w,owner.Id,CarParts.Command(CarParts.Tractor,group,0));
                FarmCommands.Apply(w,owner.Id,choice);
                Test(w.Money==cash-CarParts.Menu[group][1].Price&&w.Works.Livery.Current(group)==1&&
                    style.Installed==key,"independent tractor refit");
            }
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Test(copy.Works.Livery.Collection==w.Works.Livery.Collection&&
                copy.Works.Livery.Installed==w.Works.Livery.Installed,"tractor snapshot");
            Test(copy.Cars[0].Style.Installed==key&&copy.Cars[0].Style.Collection==style.Collection,"snapshot");
            Test(copy.Cars[1].Style.Installed==0&&copy.Cars[1].Style.Collection==0,"second car");
            copy.Money=0;
            FarmCommands.Apply(copy,friend.Id,CarParts.Command(1,CarParts.Paint,1));
            Test(copy.Cars[0].Style.Current(CarParts.Paint)==1&&copy.Money==0,"re-equip from empty wallet");
#if UNITY_EDITOR
            UnityEngine.Debug.Log("Tuning selection, unlocks, pricing, invalid commands and snapshot round-trip passed");
#endif
        }
    }
}
