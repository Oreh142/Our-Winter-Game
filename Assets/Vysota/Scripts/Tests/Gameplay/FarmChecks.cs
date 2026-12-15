using System;
using UnityEngine;

namespace Vysota
{
    // Does not require a live scene. Invoke in the editor or with -executeMethod Vysota.FarmChecks.Run.
    public static partial class FarmChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check farm simulation")]
#endif
        public static void Run()
        {
            CheckSeed();
            CheckHarvest();
            CheckMachines();
            CheckContracts();
            CheckNight();
            CheckBossAttacks();
            CheckPack();
            CheckOverflow();
            CheckFlight();
            CheckFishing();
            CheckRoutes();
            CheckTimetable();
            CheckIncursion();
            CheckLeviathan();
            CheckTaming();
            CheckBenches();
            CheckCars();
            CheckHandover();
            CheckParking();
#if UNITY_EDITOR
            Debug.Log("Vysota farm simulation passed (19 groups)");
#endif
        }

        static void Check(bool ok,string reason)
        {
            if(!ok) throw new InvalidOperationException("Farm: "+reason);
        }

        static void CheckSeed()
        {
            for(int i=0;i<100;i++)
            {
                var a=Farm.Create(i);
                var b=Farm.Create(i);
                Check(a.Sites.Count==b.Sites.Count,"generation count");
                for(int j=0;j<a.Sites.Count;j++)
                {
                    var s=a.Sites[j];
                    Check(s.Pos==b.Sites[j].Pos && s.Kind==b.Sites[j].Kind,"seed reproducibility");
                    Check(s.Id==j+1,"ids");
                    for(int k=0;k<j;k++) Check((s.Pos-a.Sites[k].Pos).sqrMagnitude>=2,"sites overlap");
                }
                Check(!Farm.CanPlace(a,WorldQuery.Well)&&!Farm.CanPlace(a,new Vector3(8,0,3)),"overlap");
                Check(Farm.CanPlace(a,new Vector3(-40,0,2)) && !Farm.CanPlace(a,new Vector3(-IslandPlots.Radius,0,2)),"expanded field edge");
                Check(!Farm.CanPlace(a,SkyFishing.AirPad),"parking spot occupied");
                Check(!Farm.CanPlace(a,TractorActions.TractorHome),"tractor reserve");
                Check(Farm.CanPlace(a,new Vector3(4.49f,0,-8)),"free site");
            }
        }

        static string Act(WorldState w,Worker p,IServerCall cmd)
        {
            if(cmd is AttackRequest)p.HoldItem(ItemId.Sickle);
            if(cmd is UseRequest use)
            {
                int target=use.siteId;
                var t=use.tool;
                var site=WorldQuery.FindSite(w,target);
                if(site==null)p.HoldItem(t<=Tool.Moon?PackInventory.Seed((int)t):Production.Machine(t));
                else if(site.Kind==SiteKind.Stump)p.HoldItem(ItemId.Axe);
                else if(site.Kind==SiteKind.Plot&&site.Growth>=1)p.HoldItem(ItemId.Sickle);
                else if(site.Kind is SiteKind.Plot or SiteKind.Sprinkler)p.HoldItem(ItemId.WateringCan);
            }
            Check(FarmCommands.Preview(w,p.Id,cmd),cmd+" "+FarmCommands.Hint(w,p.Id,cmd));
            return FarmCommands.Apply(w,p.Id,cmd);
        }

        static void FillCan(WorldState w,Worker p){
            p.HoldItem(ItemId.WateringCan);
            Act(w,p,Requests.Interact(FarmObject.Nearest<Well>(w,p.Pos).Id,1,Well.Use,0));
            Check(p.WellId>0,"engaged winch");
            for(int i=0;i<8;i++)Act(w,p,FarmObject.Input(p,Well.Turn,90));
            Check(p.FullBucket,"submerged");
            for(int i=0;i<8;i++)Act(w,p,FarmObject.Input(p,Well.Turn,-90));
            Check(p.WellId==0&&p.Water==6,"can refilled");
        }
    }
}
