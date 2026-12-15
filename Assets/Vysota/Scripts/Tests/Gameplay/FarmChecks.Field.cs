using UnityEngine;

namespace Vysota
{
    public static partial class FarmChecks
    {
        internal static Site Plant(WorldState w,Worker p,Tool crop,Vector3 pos)
        {
            var old=p.Pos;
            p.Pos=pos+Vector3.back*1.5f;
            p.HoldItem(ItemId.Hoe);
            var till=Requests.Use(0,Tool.Hoe,pos);
            Check(FarmCommands.Preview(w,p.Id,till),"prepare bed "+pos);
            FarmCommands.Apply(w,p.Id,till);
            var bed=WorldQuery.FindSite(w,w.NextId);
            Check(bed.Kind==SiteKind.Tilled,"prepared bed");
            Act(w,p,Requests.Use(0,crop,pos));
            Check(bed.Kind==SiteKind.Plot&&bed.Crop==crop,"sown bed");
            p.Pos=old;
            return bed;
        }

        static void CheckHarvest()
        {
            var w=Farm.Create(7);
            var a=Farm.Join(w,1,"A");
            var b=Farm.Join(w,2,"B");
            Check(a==Farm.Join(w,1,"A"),"duplicate connection");
            a.HoldItem(ItemId.RyeSeed);
            Check(!FarmCommands.Preview(w,a.Id,Requests.Use(0,Tool.Rye,Vector3.zero)),"requires hoe");
            var bed=Plant(w,a,Tool.Rye,Vector3.zero);
            a.HoldItem(ItemId.WateringCan);b.HoldItem(ItemId.WateringCan);
            var cmd=Requests.Use(bed.Id, default, default);
            Check(FarmCommands.Hint(w,a.Id,cmd).Contains(Loc.Get("Pack.Water")),"first hint");
            Check(FarmCommands.Preview(w,a.Id,cmd)&&a.Water==6&&!bed.Watered,"preview mutation");
            FarmCommands.Apply(w,a.Id,cmd);
            FarmCommands.Apply(w,b.Id,cmd);
            Check(bed.Watered&&a.Water==5&&b.Water==6,"water race");
            Farm.Tick(w,37.5f);
            Check(bed.Growth<1,"rye growing");
            Farm.Tick(w,1);
            Check(bed.Growth==1,"ripening");
            a.HoldItem(ItemId.Sickle);b.HoldItem(ItemId.Sickle);
            FarmCommands.Apply(w,b.Id,cmd);
            FarmCommands.Apply(w,a.Id,cmd);
            Check(b.Pack[ItemId.Rye]==2&&b.Pack[ItemId.RyeSeed]==10&&a.Pack[ItemId.Rye]==0&&WorldQuery.FindSite(w,bed.Id)==bed&&bed.Kind==SiteKind.Tilled,"double harvest");
            var level=Requests.Remove(bed.Id,bed.Pos);
            Check(!FarmCommands.Preview(w,b.Id,level),"level requires hoe");
            a.HoldItem(ItemId.Hoe);
            Act(w,a,level);
            Check(WorldQuery.FindSite(w,bed.Id)==null&&Farm.CanPlace(w,bed.Pos),"restore turf");
            a.Pos=WorldQuery.Well;
            FillCan(w,a);
            Check(a.Water==6,"fill");
            Farm.Leave(w,b.Id);
            Check(w.Workers.Count==1&&WorldQuery.Player(w,b.Id)==null,"disconnect");
        }

        static void CheckMachines()
        {
            var w=Farm.Create(39);
            var p=Farm.Join(w,7,"A");
            void Fabricate(params byte[] steps){
                Vector3 old=p.Pos;
                foreach(byte step in steps){
                    int id=w.Workshop.Home[Production.RecipeTable(step)-1];
                    p.Pos=WorldQuery.FindSite(w,id).Pos+Vector3.back;
                    var cmd=Requests.Produce(id, step);
                    Check(FarmCommands.Preview(w,p.Id,cmd),"manufacture "+step);
                    FarmCommands.Apply(w,p.Id,cmd);
                }
                p.Pos=old;
            }
            Plant(w,p,Tool.Rye,Vector3.zero);
            Fabricate(1,1,1,2,3,4,5);
            Act(w,p,Requests.Use(0, Tool.Sprinkler, new Vector3(0,0,-1.5f)));
            var spr=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            Check(spr!=null && p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0,"sprinkler cost");
            Farm.Tick(w,2.1f);
            Check(!w.Sites.Find(s=>s.Kind==SiteKind.Plot).Watered&&spr.Tank==0,"tank starts empty");
            Act(w,p,Requests.Use(spr.Id, default, default));
            Farm.Tick(w,2.1f);
            Check(w.Sites.TrueForAll(s=>s.Kind!=SiteKind.Plot || s.Watered),"irrigation");
            Act(w,p,Requests.Remove(spr.Id, default));
            Check(p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0&&p.Pack[ItemId.Sprinkler]==1,"return built item");
            var wood=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            var iron=w.Sites.Find(s=>s.Kind==SiteKind.Scrap);
            p.Pos=wood.Pos;
            Act(w,p,Requests.Use(wood.Id, default, default));
            FarmCommands.Apply(w,p.Id,Requests.Use(wood.Id, default, default));
            Check(p.Pack[ItemId.Wood]==3&&WorldQuery.FindSite(w,wood.Id)==null&&w.SupplyReturns.Contains(wood),
                "single harvest removes the stump");
            p.Pos=iron.Pos;
            Act(w,p,Requests.Use(iron.Id, default, default));
            var moreWood=w.Sites.Find(s=>s.Kind==SiteKind.Stump&&s!=wood);
            var moreIron=w.Sites.Find(s=>s.Kind==SiteKind.Scrap&&s!=iron);
            p.Pos=moreWood.Pos;Act(w,p,Requests.Use(moreWood.Id, default, default));
            p.Pos=moreIron.Pos;Act(w,p,Requests.Use(moreIron.Id, default, default));
            Fabricate(1,1,1,1,2,3,3,3,4,4,6);
            int ironBefore=p.Pack[ItemId.Iron];
            p.Pos=Vector3.zero;
            Act(w,p,Requests.Use(0, Tool.Beacon, new Vector3(0,0,-1.5f)));
            w.Beasts.Add(new Beast { Id=++w.NextId, Hp=10, MaxHp=10, Pos=p.Pos });
            Farm.Tick(w,.2f);
            Check(w.Kills==1 && p.Pack[ItemId.Iron]==ironBefore+1,"beacon and loot");
            Farm.Tick(w,60f);
            Check(wood.Cooldown>0&&iron.Cooldown>0,"longer resource rotation");
            Farm.Tick(w,116f);
            Check(w.SupplyReturns.Count==0&&WorldQuery.FindSite(w,wood.Id)==null&&WorldQuery.FindSite(w,iron.Id)==null,
                "resource renewal uses new IDs");
            w.Money=2;
            p.Pack.SetStock(ItemId.Beet,1);
            Act(w,p,Requests.Craft(Tool.Fertilizer));
            var tile=new Vector3(0,0,1.5f);
            Plant(w,p,Tool.Moon,tile);
            var bed=w.Sites.Find(s=>s.Pos==tile);
            Check(bed.Growth==0&&p.Pack[ItemId.Fertilizer]==4,"fertilizer remains in storage");
            p.HoldItem(ItemId.Fertilizer);
            FarmCommands.Apply(w,p.Id,Requests.Use(bed.Id, default, default));
            FarmCommands.Apply(w,p.Id,Requests.Use(bed.Id, default, default));
            Check(bed.Growth==.5f&&p.Pack[ItemId.Fertilizer]==3&&p.Pack[ItemId.MoonSeed]==1,"fertilized sowing");
            Act(w,p,Requests.Remove(bed.Id, default));
            Check(p.Pack[ItemId.MoonSeed]==2,"seed return");
        }

        static void CheckContracts()
        {
            var w=Farm.Create(983);
            var p=Farm.Join(w,22,"A");
            Plant(w,p,Tool.Rye,Vector3.zero);
            Plant(w,p,Tool.Rye,Vector3.left*1.5f);
            Plant(w,p,Tool.Beet,Vector3.right*1.5f);
            Plant(w,p,Tool.Moon,Vector3.right*3);
            for(int day=0;day<2;day++)
            {
                if(day==1)
                {
                    p.Pos=WorldQuery.Well;
                    FillCan(w,p);
                    p.Pos=Vector3.zero;
                    Act(w,p,Requests.Use(0, Tool.Rye, new Vector3(-1.5f,0,0)));
                    Act(w,p,Requests.Use(0, Tool.Beet, new Vector3(1.5f,0,0)));
                    Act(w,p,Requests.Use(0, Tool.Beet, new Vector3(3,0,0)));
                    Act(w,p,Requests.Use(0, Tool.Moon, new Vector3(0,0,0)));
                }
                p.Pos=new Vector3(0,0,-1.5f);
                foreach(var s in w.Sites)
                    if(s.Kind==SiteKind.Plot&&!s.Watered) Act(w,p,Requests.Use(s.Id, default, default));
                Farm.Tick(w,79);
                foreach(var s in w.Sites.ToArray())
                    if(s.Kind==SiteKind.Plot) Act(w,p,Requests.Use(s.Id, default, default));
                Check(FarmCommands.Ready(w,p.Pack),"contract ready");
                p.Pos=WorldQuery.Depot;
                Act(w,p,Requests.Interact(w.DispatchDepot,1,RailwayStation.Send,0));
                Check(w.Orders==day+1 && w.Dispatch>0 && !FarmCommands.Ready(w,p.Pack),"delivery");
                Farm.Tick(w,39.9f);
                Check(w.Beasts.Count==0 && !TrainIncursions.Incoming(w) && TrainIncursions.Alert(w)=="","no early incursion");
                Farm.Tick(w,.2f);
                Check(TrainIncursions.Incoming(w) && TrainIncursions.Alert(w).Contains(Loc.Get("Train.Infected")) && w.Beasts.Count==0,"warning window");
                Farm.Tick(w,8);
                var boss=w.Beasts.Find(b=>WorldQuery.Boss(b.Kind));
                Check(boss!=null&&boss.Kind==(day==0?BeastKind.Bell:BeastKind.Reaper),"boss sequence");
                Check(w.BossOrder==w.Orders && w.Dispatch==0 && w.Beasts.Count==2 && w.Incursion>84,"escort on arrival");
                // A 6 m/s worker closes to melee, then runs clear of the actual warning shape.
                for(int n=0;n<1000 && boss.Hp>0 && p.Hp>0;n++)
                {
                    const float dt=.05f, step=6*dt;
                    var delta=boss.Pos-p.Pos;
                    if(boss.Intent==Intent.Windup)
                    {
                        if(boss.Kind==BeastKind.Bell)
                        {
                            if(delta.magnitude<boss.Radius+.2f) p.Pos-=delta.normalized*step;
                        }
                        else
                        {
                            var axis=(boss.Aim-boss.Pos).normalized;
                            var side=new Vector3(axis.z,0,-axis.x);
                            float offset=Vector3.Dot(side,p.Pos-boss.Pos);
                            if(Mathf.Abs(offset)<boss.Radius+.2f) p.Pos+=side*(offset<0?-step:step);
                        }
                    }
                    else if(delta.magnitude>2.4f) p.Pos=Vector3.MoveTowards(p.Pos,boss.Pos,step);
                    p.Pos=Vector3.ClampMagnitude(p.Pos,28f);
                    if(p.AttackCd<=0 && (p.Pos-boss.Pos).magnitude<WorldQuery.AttackReach-.1f)
                    {
                        Act(w,p,Requests.Attack(boss.Id, default));
                        int hp=boss.Hp;
                        FarmCommands.Apply(w,p.Id,Requests.Attack(boss.Id, default));
                        Check(boss.Hp==hp,"attack cooldown");
                    }
                    Farm.Tick(w,dt);
                }
                Check(w.Bosses==day+1 && boss.Hp==0 && p.Hp>0,"survive boss fight");
                if(day==0)
                {
                    Act(w,p,Requests.Craft(Tool.Sickle));
                    Check(Combat.Power(p.Pack)==27,"personal upgrade");
                }
                Farm.Tick(w,3.2f);
                Check(w.Beasts.Count==0 && w.Incursion==0,"escorts withdraw after leader defeat");
            }
            Check(FarmCommands.Order(w,p.Pack).Length>0 && w.Money>0&&w.Orders==w.Bosses,"continued play");
            p.Hp=15;
            p.Pack.SetStock(ItemId.Rye,2);
            Act(w,p,Requests.Craft(Tool.Bread));
            Check(p.Hp==60 && p.Pack[ItemId.Rye]==0,"bread");
        }
    }
}
