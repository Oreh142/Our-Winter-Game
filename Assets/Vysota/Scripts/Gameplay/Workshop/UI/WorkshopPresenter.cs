using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class WorkshopPresenter
    {
        readonly StationUI owner;
        internal WorkshopPresenter(StationUI owner) => this.owner = owner;

        internal int activeTable;
        float workRefresh;
        Text workStatus,workHint,workWallet,workLevel,workFee;
        readonly Text[] workTotals = new Text[7];
        Text[] workFactors;
        internal Button[] makePart;
        internal readonly Button[] buildBench=new Button[4],deploy=new Button[2];
        static readonly ItemId[] supplies={ItemId.Wood,ItemId.Iron,ItemId.Boards,ItemId.Frame,ItemId.Plate,ItemId.Drive,ItemId.Moon};

        public void ToggleWorkshop()
        {
            if(owner.page==StationUI.Page.Workshop)owner.game.Resume();
            else if(owner.page==StationUI.Page.None||owner.page==StationUI.Page.Recipes)OpenTable(0);
        }

        internal void OpenTable(int id)
        {
            activeTable=id;
            workRefresh=0;
            int current=WorldQuery.FindSite(owner.game.Play.World,id)?.Table??0;
            owner.Sheet(StationUI.Page.Workshop,Loc.Get("Workshop.Title"));
            var view = (WorkshopView)owner.view;
            workStatus = view.WorkStatus;
            workWallet = view.WorkWallet;
            for (int i = 0; i < supplies.Length; i++)
            {
                view.Supplies[i].text = Loc.Item(supplies[i]);
                workTotals[i] = view.WorkTotals[i];
            }
            for (int i = 0; i < view.Stations.Length; i++)
            {
                int station = i + 1;
                view.StationNumbers[i].text = station.ToString();
                view.StationNames[i].text = Production.TableName(station);
                buildBench[station] = view.BuildBenches[i];
                owner.BindButton(buildBench[station],Loc.Get("Workshop.PlaceTable"), () => owner.game.StartTable(station));
            }
            workFactors = new Text[Production.RecipeCount + 1];
            makePart = new Button[workFactors.Length];
            for (int i = 1; i < workFactors.Length; i++)
            {
                int code = i;
                var recipe = Production.Recipe(code);
                var row = Object.Instantiate(view.RecipeRow,view.RecipeLists[recipe.Station-1],false).GetComponent<RecipeRowView>();
                row.Product.text = Production.WorkProduct(code);
                row.Icon.sprite = owner.Stamp(recipe.Product==RecipeProduct.NetworkUpgrade?2:Items.Get(recipe.Output).Icon);
                workFactors[code] = row.Cost;
                makePart[code] = row.Create;
                owner.BindButton(row.Create, current == recipe.Station ? Loc.Get("Workshop.Craft") : Loc.Get("Workshop.GoToTable"), () => Produce(code));
            }
            workFee=((WorkshopView)owner.view).WorkFee;

            workHint=((WorkshopView)owner.view).WorkHint;
            workLevel=((WorkshopView)owner.view).WorkLevel;
            for(int i=0;i<2;i++)
            {
                Tool selected=i==0?Tool.Sprinkler:Tool.Beacon;
                deploy[i]=owner.BindButton(((WorkshopView)owner.view).Deploy[i],"",()=>{
                    owner.game.Select(selected);owner.game.Resume();
                });
            }
            WorkshopTick(owner.game.Play.World);
        }
        void Produce(int code)
        {
            owner.game.Play.Do(Requests.Produce(activeTable, (byte)code));
            workRefresh=0;
        }
        static string NextStage(IInventoryView bag)
        {
            if(bag[ItemId.Sprinkler]+bag[ItemId.Beacon]>0)return Loc.Get("Workshop.PickDevice");
            if(bag[ItemId.Frame]==0)return Loc.Get("Workshop.CarpentryHelp");
            if(bag[ItemId.Drive]>0)return Loc.Get("Workshop.AssemblyHelp");
            return Loc.Get("Workshop.MetalworkHelp");
        }
        public void WorkshopTick(WorldState w)
        {
            if(owner.page!=StationUI.Page.Workshop||owner.game.Play?.Me==null||!workStatus||Time.unscaledTime<workRefresh)return;
            workRefresh=Time.unscaledTime+.1f;
            var p=owner.game.Play.Me;
            var a=w.Workshop;
            IInventoryView bag=p.Pack;
            var table=WorldQuery.FindSite(w,activeTable);
            bool open=table!=null&&FarmCommands.Preview(w,p.Id,Requests.Use(activeTable, default, default));
            workStatus.text=open?Loc.Get("Workshop.Working")+Production.TableName(table.Table):
                activeTable==0?Loc.Get("Workshop.Recipes"):Loc.Get("Workshop.Unavailable");
            workWallet.text=w.Money+Loc.Get("Units.Rubles");
            for(int i=0;i<supplies.Length;i++)
                workTotals[i].text=bag[supplies[i]].ToString();
            for(int code=1;code<makePart.Length;code++)
            {
                bool here=open&&table.Table==Production.RecipeTable(code);
                bool craft=here&&FarmCommands.Preview(w,p.Id,Requests.Produce(activeTable, (byte)code));
                HudPresenter.EnableRecipe(makePart[code],craft);
                workFactors[code].text=Production.WorkCost(w,code);
                workFactors[code].color=craft?StationUI.Sky:here?StationUI.Amber:StationUI.Muted;
            }
            var rules = GameRules.Current.Production;
            bool canBuild=bag[ItemId.Wood]>=rules.TableWood&&bag[ItemId.Iron]>=rules.TableIron&&!p.Flying&&!p.Tractor&&p.Seat==0&&p.Hp>0;
            for(int n=1;n<=3;n++)HudPresenter.EnableRecipe(buildBench[n],canBuild);
            for(int i=0;i<2;i++)
            {
                int stock=i==0?bag[ItemId.Sprinkler]:bag[ItemId.Beacon];
                deploy[i].GetComponentInChildren<Text>().text=(i==0?Loc.Get("Workshop.Sprinkler"):Loc.Get("Workshop.Beacon"))+"   ×"+stock;
                HudPresenter.EnableRecipe(deploy[i],stock>0&&!p.Flying&&!p.Tractor&&p.Seat==0);
            }
            workFee.text=Loc.Format("Workshop.Fee", rules.TableWood, rules.TableIron);
            workHint.text=NextStage(bag);
            workLevel.text=Loc.Format("Workshop.Level", a.Rank, rules.MachineLimit, GameRules.Current.Progression.MasteryReach);
        }
    }
}
