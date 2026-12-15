using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.DeskStyle;

namespace Vysota
{
    public sealed partial class OfficePresenter
    {
        static int FishIcon(FishLine line)=>line switch
        {
            FishLine.Glow=>36,FishLine.Frost=>37,FishLine.Gold=>38,FishLine.Ironback=>39,
            FishLine.Whale=>12,_=>11
        };
        void Fish(WorldState w,Worker p)
        {
            var b=w.Works.Find(at);
            if(b==null||b.Kind is not (BuildingKind.Incubator or BuildingKind.Cage)){Missing();return;}
            var lot=w.Fishery.Find(b.Batch);
            bool incubator=b.Kind==BuildingKind.Incubator;
            bool nearby=IslandPlan.Distance(b,p.Pos)<=5.2f&&Abs(p.Pos.y)<=6;
            int feed=w.Trade.Stored(ItemId.Feed)+p.Pack[ItemId.Feed];
            string stock=Loc.Format("FishFarm.Supply",w.Nursery.Roe,feed,p.Water);
            Bottom(lot==null?stock:Loc.Format("FishFarm.Career",
                w.Fishery.Grown,w.Fishery.Delivered,w.Fishery.Adopted));
            if(lot==null&&incubator)
            {
                List(Title(b),Loc.Get("FishFarm.Line"),6);
                for(int j=0;j<6;j++)
                {
                    var l=(FishLine)(j+1);
                    bool open=NurseryCycle.Unlocked(w,l);
                    Row(j,NurseryCycle.Name(l),Loc.Get(j==0&&NurseryCycle.Lesson(w)?"FishFarm.Lesson":
                        open?"FishFarm.CanBreed":"FishFarm.Later"),FishIcon(l),open);
                }
                var line=(FishLine)(selected+1);
                bool tutorial=NurseryCycle.Lesson(w)&&line==FishLine.Spark;
                string info=tutorial?Loc.Get("FishFarm.Offer"):
                    Loc.Get("FishFarm.Recipe");
                Card(Loc.Format("FishFarm.HatchTime",Date(NurseryCycle.Rules.Incubation)),
                    NurseryCycle.Name(line),FishIcon(line),NurseryCycle.Trait(line)+"\n\n"+info,
                    !NurseryCycle.Unlocked(w,line)?NurseryCycle.UnlockHint(line):
                    Loc.Get("FishFarm.Moist"));
                if(nearby)Command(0,Loc.Get("FishFarm.Begin"),NurseryCycle.Request(w,b.Id,BroodAction.Incubate,line),true);
                else Route(0,b.Pos,Title(b));
                Farmyard(1);
                Button(2,Loc.Get("FishFarm.Grind"),()=>Switch(OfficeTab.Mill,0,(int)MillJob.Mash-1));
                Button(3,Loc.Get("FarmUI.Sites"),()=>Switch(OfficeTab.Sites,0,indexes[4]));
                return;
            }
            if(lot==null)
            {
                int count=0;
                foreach(var prop in w.Works.Buildings)if(prop.Kind==BuildingKind.Incubator)count++;
                List(Title(b),Loc.Get("FarmUI.Condition"),count);
                Worksite go=null;
                int k=0;
                foreach(var prop in w.Works.Buildings)if(prop.Kind==BuildingKind.Incubator)
                {
                    if(k==selected)go=prop;
                    Row(k++,Title(prop),Status(w,prop),Icon(prop.Kind),w.Fishery.Find(prop.Batch)?.Stage==LifeStage.Fry);
                }
                Card(Loc.Get("Build.Cage"),NurseryCycle.Stage(0),Icon(b.Kind),
                    Loc.Get("FishFarm.FromEgg"),
                    Loc.Get("FishFarm.Safe"));
                if(go==null)Button(0,Loc.Get("Build.Incubator"),()=>ui.WorkshopScreen.Catalog(ItemId.IncubatorKit),true,p.Activity==0);
                else
                {
                    Button(0,Loc.Get("FarmUI.Open"),()=>Inspect(go),true);
                    Route(1,go.Pos,Title(go));
                }
                Button(2,Loc.Get("Works.Upgrade"),()=>Switch(OfficeTab.Kits,0,System.Array.FindIndex(upgrades,item=>item.type==Kit.AutoFeed)));
                return;
            }
            var stage=lot.Stage;
            Worksite target=null;
            if(stage==LifeStage.Fry)
            {
                int count=0;
                foreach(var prop in w.Works.Buildings)if(prop.Kind==BuildingKind.Cage&&prop.Batch==0)count++;
                List(Loc.Get("FishFarm.Choose"),Loc.Get("FishFarm.Range"),Max(1,count));
                int index=0;
                foreach(var prop in w.Works.Buildings)if(prop.Kind==BuildingKind.Cage&&prop.Batch==0)
                {
                    if(index==selected)target=prop;
                    Row(index++,Title(prop),RoundToInt(Vector3.Distance(b.Pos,prop.Pos))+Loc.Get("Map.Metres"),Icon(prop.Kind));
                }
                if(count==0)Row(0,Loc.Get("FishFarm.NeedCage"),"",Icon(BuildingKind.Cage));
            }
            else
            {
                List(Title(b),Loc.Get("FishFarm.Size"),1);
                Row(0,NurseryCycle.Name(lot.Line),lot.Count.ToString(),FishIcon(lot.Line),true);
            }
            var label=NurseryCycle.Name(lot.Line);
            string text=stage switch
            {
                LifeStage.Eggs=>Loc.Get(lot.Lesson?"FishFarm.FirstWait":"FishFarm.Waiting"),
                LifeStage.Fry=>Loc.Get("FishFarm.Branch"),
                LifeStage.Waiting=>Loc.Get(lot.Lesson?"FishFarm.Supplied":
                    "FishFarm.Nutrition"),
                LifeStage.Rearing=>Loc.Format("FishFarm.Deep",RoundToInt(lot.Winch)),
                LifeStage.Mature=>Loc.Get("FishFarm.Finish"),
                LifeStage.Guided=>Loc.Format("FishFarm.Piloting",lot.Followers,lot.Count,Money(lot.Contract)),
                _=>Loc.Get("FishFarm.Home")
            };
            bool flying=stage==LifeStage.Guided&&lot.Pilot==p.Id;
            Card(label,StageLabel(lot),FishIcon(lot.Line),text,
                stage==LifeStage.Mature?Loc.Get("FishFarm.FlightTip"):
                flying?Loc.Get("FishFarm.RingTip"):NurseryCycle.Trait(lot.Line));
            if(stage is LifeStage.Rearing or LifeStage.Eggs)
                Gauge(Loc.Format("FishFarm.TimeLeft",Date((1-lot.Progress)*NurseryCycle.Duration(w,lot))),lot.Progress);
            else if(lot.InFlight)Gauge(Loc.Format("FishFarm.Together",lot.Followers,lot.Count),(float)lot.Followers/lot.Count);
            void Act(int slot,string title,BroodAction op,bool hot=false)=>Command(slot,title,
                NurseryCycle.Request(w,b.Id,op,lot.Line,op==BroodAction.Transfer?target?.Id??0:0),hot);
            if(flying)
            {
                Button(0,Loc.Get("FishFarm.Continue"),()=>ui.game.Resume(),true);
                Act(1,Loc.Get("FishFarm.BringBack"),BroodAction.Recall);
                return;
            }
            if(!nearby)Route(0,b.Pos,Title(b));
            if(stage==LifeStage.Fry)
            {
                if(target==null)Button(0,Loc.Get("FishFarm.BuildCage"),()=>ui.WorkshopScreen.Catalog(ItemId.CageKit),true,p.Activity==0);
                else if(nearby)Act(0,Several(target)?Loc.Get("FishFarm.Give")+target.Id:Loc.Get("FishFarm.IntoCage"),BroodAction.Transfer,true);
                Act(1,Loc.Get("Trade.Sell")+Money(NurseryCycle.Quote(w,lot,false)),BroodAction.Sell);
            }
            else if(stage==LifeStage.Waiting)
            {
                if(nearby)Act(0,Loc.Get("FishFarm.Down"),BroodAction.Feed,true);
                if(!lot.Lesson&&feed==0)Button(1,Loc.Get("FishFarm.Grind"),()=>Switch(OfficeTab.Mill,0,(int)MillJob.Mash-1));
            }
            else if(stage==LifeStage.Mature)
            {
                if(nearby)Act(0,Loc.Get("FishFarm.Winch")+Money(NurseryCycle.Quote(w,lot,false)),BroodAction.Sell,true);
                Act(1,Loc.Get("FishFarm.Keep"),BroodAction.Adopt);
                Act(2,Loc.Get("FishFarm.Lead")+Money(NurseryCycle.Quote(w,lot,true)),BroodAction.Launch);
            }
            else if(stage==LifeStage.Eggs&&NurseryCycle.Destination(w,b,lot.Species)==null)
                Button(1,Loc.Get("FishFarm.BuildCage"),()=>ui.WorkshopScreen.Catalog(ItemId.CageKit),true,p.Activity==0);
            Button(3,Loc.Get("FarmUI.Sites"),()=>Switch(OfficeTab.Sites,0,indexes[4]));
        }
    }
}
