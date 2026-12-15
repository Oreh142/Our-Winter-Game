using System.Linq;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        static void CraftAndPlace()
        {
            var w=Farmstead(out var p,out var q);
            foreach(BuildingKind kind in System.Enum.GetValues(typeof(BuildingKind)))
            {
                var item=IslandPlan.Item(kind);
                if(kind is BuildingKind.Field or BuildingKind.Pipe){Check(item==0,"retired");continue;}
                var code=Enumerable.Range(1,Production.RecipeCount).Single(i=>Production.Recipe(i).Output==item);
                var recipe=Production.Recipe(code);
                var table=WorldQuery.FindSite(w,w.Workshop.Home[recipe.Station-1]);
                p.Pos=table.Pos+V.back*2;
                foreach(var part in GameRules.Current.Production.Cost(code))p.Pack.SetStock(part.Id,part.Count);
                int balance=w.Money;
                var make=Requests.Produce(table.Id,(byte)code);
                Act(w,p,make);Act(w,p,make,false);
                Check(p.Pack[item]==1&&balance==w.Money,"craft "+item);
                Hold(w,p,item);
                var pos=new V(0,0,kind==BuildingKind.Cage?-58.5f:-39);
                var plan=Construction.Plan(w,kind,pos,0);
                Act(w,p,plan,false);
                p.Pos=pos+V.right*5;
                Act(w,p,plan);
                var b=PlanTarget.At(w,pos);
                Check(b.Valid&&b.Kind==kind&&p.Pack[item]==0,"ownership "+item);
                Act(w,p,plan,false);
                RoundTrip(w,"place "+kind);
                var take=Construction.Take(b);
                Act(w,q,take,false);
                if(kind==BuildingKind.SparkHome)
                {
                    w.Tamed=1;
                    w.Nursery.Sparks=FishBreeding.PetCapacity(w,MountKind.Spark)-1;
                    Act(w,p,take,false);
                    w.Nursery.Sparks=0;
                }
                Act(w,p,take);Act(w,p,take,false);
                Check(p.Pack[item]==1&&!PlanTarget.Find(w,b.Id).Valid,"return "+item);
                p.Pack.TryRemove(item);
            }
        }

        static void Relocate()
        {
            var w=Farmstead(out var p,out var q);
            p.Pos=new V(5,0,-39);
            q.Pos=p.Pos+V.back;
            foreach(int home in w.Workshop.Home)
                Act(w,p,Requests.Rebuild(home,default,0,w.Works.LayoutRevision,true),false);
            Build(w,p,BuildingKind.Sprinkler,0,-39);
            var s=PlanTarget.Find(w,w.NextId);
            s.Site.Tank=6;
            var take=Construction.Take(s);
            Act(w,q,take);Act(w,p,take,false);
            Hold(w,q,ItemId.Sprinkler);
            Act(w,q,Construction.Plan(w,BuildingKind.Sprinkler,new V(3,0,-39),0));
            Check(w.Sites.Last().Tank==0&&!PlanTarget.Find(w,s.Id).Valid,"no water duplication");
            var trees=w.Sites.Where(s=>s.Kind==SiteKind.Tree&&s.Pos.magnitude>33).ToArray();
            Check(trees.Length>50,"outer trees");
            var tree=trees.First(t=>t.Pos.magnitude<53);
            var pos=WorldQuery.Snap(tree.Pos);
            p.Pos=pos+V.right*(pos.x>0?-4:4);
            p.Pack.SetStock(ItemId.MillKit,1);Hold(w,p,ItemId.MillKit);
            var place=Construction.Plan(w,BuildingKind.Mill,pos,0);
            Check(IslandPlan.ClearsTrees(w,pos,IslandPlan.Half(BuildingKind.Mill)),"clearing preview");
            w.Visibility=(_,_,_,_,_)=>false;
            Act(w,p,place,false);
            Check(w.Sites.Contains(tree),"blocked construction preserves tree");
            w.Visibility=(_,type,id,_,_)=>type==typeof(Site)&&id==tree.Id;
            Act(w,p,place);
            w.Visibility=(_,_,_,_,_)=>false;
            Act(w,p,Construction.Take(PlanTarget.Find(w,w.NextId)),false);
            w.Visibility=null;
            Check(!w.Sites.Contains(tree),"tree clearance");
            Farm.Tick(w,260);
            for(int i=0;i<Meadow.Count;i++)
                if(IslandPlan.Touch(pos,IslandPlan.Half(BuildingKind.Mill),Meadow.Point(w.Seed,i),Meadow.Spread))
                    Check(Meadow.At(w,i)==Cover.Bare,"no indoor plants");
        }

        static void Meadows()
        {
            var w=Farmstead(out var p,out var q);
            var alternate=Farmstead(out _,out _);
            int grass=0,flowers=0,bushes=0;
            int flower=-1,other=-1,air=-1;
            for(int i=0;i<Meadow.Count;i++)
            {
                var cover=Meadow.At(w,i);
                Check(cover==Meadow.At(alternate,i),"reproducible meadow");
                var at=Meadow.Point(w.Seed,i);
                if(cover==Cover.Bare||at.magnitude<=32)continue;
                Check(at.magnitude<IslandPlots.Radius-1,"grounded cover");
                if(cover==Cover.Grass)grass++;
                if(cover==Cover.Bush)bushes++;
                if(cover!=Cover.Flowers)continue;
                flowers++;
                if(at.magnitude>56)continue;
                if(flower==-1)flower=i;
                else if(other==-1)other=i;
                else if(air==-1)air=i;
            }
            Check(grass>85&&flowers>45&&bushes>7&&air!=-1,"expanded meadow coverage");
            p.Pos=w.Cars[0].Pos;
            Act(w,p,Requests.Flight(1,default));
            var over=Meadow.Point(w.Seed,air)+V.up*6;
            p.Pos=over+V.left*2;Farm.Tick(w,.04f);
            p.Pos=over+V.right*2;Farm.Tick(w,.04f);
            Check(Meadow.At(w,air)==Cover.Flowers,"airborne car");
            var atFlower=Meadow.Point(w.Seed,flower);
            p.Pos=atFlower+V.left*2;Farm.Tick(w,.04f);
            p.Pos=atFlower+V.right*2;Farm.Tick(w,.04f);
            Check(Meadow.At(w,flower)==Cover.Grass,"car wheel track");
            q.Pos=TractorActions.TractorHome+V.left*3;
            Act(w,q,Machinery.Request(w,MachineAction.Buy,0));Act(w,q,Requests.Tractor(default));
            var tractor=Meadow.Point(w.Seed,other);
            q.Pos=tractor+V.back*2;Farm.Tick(w,.04f);
            q.Pos=tractor+V.forward*2;Farm.Tick(w,.04f);
            Check(Meadow.At(w,other)==Cover.Grass,"tractor wheel track");
            RoundTrip(w,"wheel tracks");
            w=Farmstead(out p,out q);
            var begin=Enumerable.Range(0,Meadow.Count).Select(i=>Meadow.At(w,i)).ToArray();
            var used=Enumerable.Range(0,Meadow.Count).First(i=>begin[i]==Cover.Flowers&&
                Meadow.Point(w.Seed,i).magnitude is >36 and <53&&Farm.CanPlace(w,WorldQuery.Snap(Meadow.Point(w.Seed,i))));
            var point=WorldQuery.Snap(Meadow.Point(w.Seed,used));
            p.Pos=point+V.left*2;Hold(w,p,ItemId.Hoe);
            Act(w,p,Requests.Use(0,Tool.Hoe,point));
            var bed=w.NextId;
            Check(Meadow.At(w,used)==Cover.Bare,"hoe clears greenery");
            bool newBush=false,newFlowers=false;
            for(int t=0;t<32;t++)
            {
                Farm.Tick(w,IslandPlan.Rules.BloomSeconds);
                Check(Meadow.At(w,used)==Cover.Bare,"no growth on prepared soil");
                for(int i=0;i<Meadow.Count;i++)
                {
                    if(begin[i]!=Cover.Grass)continue;
                    newFlowers|=Meadow.At(w,i)==Cover.Flowers;
                    newBush|=Meadow.At(w,i)==Cover.Bush;
                }
            }
            Check(newFlowers&&newBush,"flower and bush succession");
            p.Pos=point+V.left*2;
            Act(w,p,Requests.Remove(bed,point));
            p.Pos=V.zero;
            Farm.Tick(w,IslandPlan.Rules.BloomSeconds*9);
            Check(Meadow.At(w,used)!=Cover.Bare,"grass returns after levelling across daybreak");
            RoundTrip(w,"regrown meadow");
        }

        static void GarageDelivery()
        {
            var w=Farmstead(out var p,out var q);
            V site=V.back*60;
            p.Pos=site+V.right*5;
            p.Pack.SetStock(ItemId.ShedKit,1);
            Hold(w,p,ItemId.ShedKit);
            // The walls fit either way but only one door faces firm ground.
            Act(w,p,Construction.Plan(w,BuildingKind.Shed,site,0),false);
            V pad=Machinery.Door(site,2);
            var tree=new Site{Id=++w.NextId,Kind=SiteKind.Tree,Pos=pad};
            w.Sites.Add(tree);
            int funds=w.Money;
            Act(w,p,Construction.Plan(w,BuildingKind.Shed,site,2));
            Check(!w.Sites.Contains(tree)&&!Farm.CanPlace(w,pad),"garage approach reserved");
            Check(Machinery.NearestGarage(w,pad+V.forward*14)==pad&&
                Machinery.NearestGarage(w,V.zero)==TractorActions.TractorHome,"garage direction by distance");
            p.Pack.SetStock(ItemId.FenceKit,1);
            Hold(w,p,ItemId.FenceKit);
            p.Pos=pad+V.right*3;
            Act(w,p,Construction.Plan(w,BuildingKind.Fence,pad,0),false);
            var order=Machinery.Request(w,MachineAction.Buy,Machinery.Tractor);
            q.Pos=pad;
            Act(w,p,order,false);
            p.Pos=pad;q.Pos=pad+V.left*3;
            Act(w,p,order,false);
            Check(w.Money==funds&&!w.Works.HasTractor,"no delivery on top of worker");
            p.Pos=pad+V.right*3;
            Act(w,p,order);
            Check(w.Tractor.Pos==pad&&w.Money==funds-Machinery.Cost(Machinery.Tractor),"driveway delivery");
            RoundTrip(w,"garage delivery");
        }

        static void Coupling()
        {
            var w=Farmstead(out var p,out var guest);
            var yard=Build(w,guest,BuildingKind.Shed,24,-36,3);
            p.Pos=TractorActions.TractorHome+V.left*3;
            Act(w,p,Machinery.Request(w,MachineAction.Buy,Machinery.Tractor));
            Act(w,p,Machinery.Request(w,MachineAction.Buy,(int)Implement.Drill));
            p.Pos=w.Tractor.Pos;
            Act(w,p,Requests.Tractor(default));
            var latch=Machinery.Request(w,MachineAction.CoupleDrill,yard.Id);
            Act(w,p,latch,false);
            p.Pos=yard.World(V.back*4.5f);
            p.Yaw=180;
            Act(w,p,latch,false);
            p.Yaw=90;p.Pos=yard.World(new V(2,0,-4.5f));
            Act(w,p,latch,false);
            p.Pos=yard.World(V.back*4.5f);
            Farm.Tick(w,.1f);
            Act(w,guest,latch,false);
            Act(w,p,latch);
            Act(w,p,latch,false);
            Check(w.Works.Tool==Implement.Drill&&!w.Works.Lowered,"couple at rotated shed");
        }
        static void Barn()
        {
            var w=Farmstead(out var p,out var guest);
            var barn=Build(w,p,BuildingKind.Barn,18,-39,1);
            guest.Pos=barn.Pos+V.right*4;
            var board=w.Trade;
            guest.Pack.TryAdd(ItemId.Beet,3);
            Act(w,guest,Market.Request(w,CounterAction.Deposit,ItemId.Beet,1));
            Act(w,guest,Requests.LoadOrder(board.Revision,false));
            Check(board.Stored(ItemId.Beet)==2&&guest.Pack[ItemId.Beet]==1,"barn reserve");
            Act(w,guest,Market.Request(w,CounterAction.Withdraw,ItemId.Beet,2));
            Act(w,guest,Market.Request(w,CounterAction.BuyToStore,ItemId.Rye,1),false);
            Act(w,guest,Requests.LoadOrder(board.Revision,true),false);
            Act(w,guest,Requests.UpgradePlatform(0),false);
            Act(w,p,Requests.Rebuild(barn.Id,default,0,barn.Revision,true));
            Act(w,guest,Market.Request(w,CounterAction.Deposit,ItemId.Beet,1),false);
            Check(board.Stored(ItemId.Beet)==0&&guest.Pack[ItemId.Beet]==3&&board.BarnSlots==0,"no ghost storage");
        }
        static void ReservedWheat()
        {
            var w=Farmstead(out var p,out var q);
            var t=w.Trade;
            int need=FarmCommands.Required(w,Tool.Rye);
            t.Stock[(int)ItemId.Rye]=need+2;
            Act(w,p,Market.Request(w,CounterAction.SellStored,ItemId.Rye,3),false);
            Act(w,p,Market.Request(w,CounterAction.SellStored,ItemId.Rye,2));
            Check(t.Stored(ItemId.Rye)==need,"only surplus");
            Act(w,q,Market.Request(w,CounterAction.SellStored,ItemId.Rye,1),false);
            Act(w,p,Requests.SetAutoLoad(false));
            Act(w,q,Market.Request(w,CounterAction.SellStored,ItemId.Rye,1));
            Check(t.Stored(ItemId.Rye)==need-1,"intentional sale with loading off");
        }
    }
}
