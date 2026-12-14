using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class IslandChecks
    {
        static void Require(bool pass,string reason)
        {
            if(!pass)throw new InvalidOperationException("Islands: "+reason);
        }
        static FarmCommand Buy(int id)=>new FarmCommand{Action=Verb.BuyIsland,Target=id};

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check island purchases")]
#endif
        public static void Run()
        {
            var w=Farm.Create(1978);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            Require(IslandPlots.IslandAt(V.zero)==0&&IslandPlots.Owned(w,0)&&!IslandPlots.Owned(w,-1),"home");
            Require(IslandPlots.IslandAt(new V(float.NaN,0,0))==-1,"finite");
            Require(!FarmCommands.Preview(w,p.Id,Buy(0))&&!FarmCommands.Preview(w,p.Id,Buy(7)),"invalid deed");
            Require(!FarmCommands.Preview(w,p.Id,Buy(1))&&w.Islands==0,"credit");
            w.Money=0;
            for(int i=1;i<=IslandPlots.IslandCount;i++)w.Money+=IslandPlots.IslandPrice(i);
            var other=Farm.Create(w.Seed);
            Farm.Join(other,3,"В");
            other.Money=w.Money;
            for(int i=IslandPlots.IslandCount;i>=1;i--)FarmCommands.Apply(other,3,Buy(i));
            for(int id=1;id<=IslandPlots.IslandCount;id++)
            {
                V c=IslandPlots.IslandCenter(id);
                float radius=IslandPlots.IslandRadius(id);
                Require(c==WorldQuery.Snap(c)&&IslandPlots.IslandAt(c)==id,"grid "+id);
                Require(c.magnitude>=75&&c.magnitude<=95&&Mathf.Abs(c.z-20.7f)>radius+5,"railway "+id);
                Require(c.magnitude+radius+10<IslandPlots.FlightLimit,"turnaround");
                Require(IslandPlots.IslandAt(c+V.right*radius)==-1,"rim");
                Require(!Farm.CanPlace(w,c)&&!IslandPlots.Owned(w,id),"closed "+id);
                int sites=w.Sites.Count,cash=w.Money;
                Require(FarmCommands.Preview(w,p.Id,Buy(id))&&w.Sites.Count==sites&&cash==w.Money,"preview");
                FarmCommands.Apply(w,p.Id,Buy(id));
                int total=w.Sites.Count;
                Require(IslandPlots.Owned(w,id)&&w.Money==cash-IslandPlots.IslandPrice(id),"payment");
                FarmCommands.Apply(w,q.Id,Buy(id));
                Require(w.Sites.Count==total&&w.Money==cash-IslandPlots.IslandPrice(id),"duplicate");
                Require(Farm.CanPlace(w,c)&&!Farm.CanPlace(w,IslandPlots.IslandWell(id))&&
                    !Farm.CanPlace(w,IslandPlots.IslandPad(id))&&!Farm.CanPlace(w,IslandPlots.IslandBay(id)),"reservations");
                Require(CrewActions.FlatGround(IslandPlots.IslandPad(id))&&CrewActions.FlatGround(IslandPlots.IslandBay(id)),"parking");
                int wells=0,wood=0,iron=0;
                for(int j=sites;j<total;j++)
                {
                    var s=w.Sites[j];
                    Require(IslandPlots.IslandAt(s.Pos)==id&&s.Id==j+1,"site location");
                    Require(other.Sites.Exists(t=>t.Pos==s.Pos&&t.Kind==s.Kind),"purchase order");
                    for(int k=sites;k<j;k++)Require((w.Sites[k].Pos-s.Pos).sqrMagnitude>4,"overlap");
                    if(s.Kind==SiteKind.Well)wells++;
                    if(s.Kind==SiteKind.Stump)wood++;
                    if(s.Kind==SiteKind.Scrap)iron++;
                }
                Require(wells==1&&wood>=2&&iron>=2&&(id!=4||wood==8)&&(id!=5||iron==8),"resources");
                var crop=id<=3?(Tool)(id-1):Tool.Rye;
                p.Pos=c+V.back*2;
                p.HoldItem(PackInventory.Seed((int)crop));
                var cmd=new FarmCommand{Action=Verb.Use,Tool=crop,Point=c};
                Require(FarmCommands.Preview(w,p.Id,cmd),"plant");
                FarmCommands.Apply(w,p.Id,cmd);
                var bed=w.Sites.Find(s=>s.Kind==SiteKind.Plot&&s.Pos==c);
                Require(bed!=null&&!Farm.CanPlace(w,c)&&IslandPlots.IslandRate(w,bed)>1,"field");
                p.HoldItem(ItemId.WateringCan);
                FarmCommands.Apply(w,p.Id,new FarmCommand{Action=Verb.Use,Target=bed.Id});
                Farm.Tick(w,1);
                Require(bed.Watered&&bed.Growth>1/Farm.GrowTime(crop),"growth");
                var camera=FlightSpace.CameraOutside(c+V.down*31,c+V.up);
                Require(camera.y< -radius*.6f,"underground camera");
                var pilot=new Worker{Pos=c+V.down*30,Flying=true};
                V v=V.up*20;
                FlightSpace.Move(w,pilot,null,ref v,1.5f);
                Require(pilot.Pos.y< -radius*.6f,"clipping from below");
            }
            Require(w.Islands==63&&other.Money==w.Money,"shared deeds");
#if UNITY_EDITOR
            Debug.Log("Vysota island economy and terrain checks passed");
#endif
        }
    }
}
