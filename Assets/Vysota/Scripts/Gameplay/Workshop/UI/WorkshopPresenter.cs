using System.Collections.Generic;
using UnityEngine;
using static Vysota.DeskStyle;

namespace Vysota
{
    public sealed class WorkshopPresenter
    {
        readonly StationUI owner;
        readonly List<int> recipes=new();
        readonly Stack<int> path=new();
        readonly int[] remembered=new int[4];
        WorkshopView view;
        internal int activeTable;
        int station,selected,first;
        float workRefresh;
        Worker Player=>owner.game.Play.Me;
        WorldState World=>owner.game.Play.World;
        internal WorkshopPresenter(StationUI owner)=>this.owner=owner;

        public void ToggleWorkshop()
        {
            if(owner.InWorkshop)owner.game.Resume();
            else if(owner.page==StationUI.Page.None||owner.page==StationUI.Page.Recipes)Catalog();
        }

        public void Catalog(ItemId item=ItemId.None)
        {
            int code=Find(item);
            int type=code>0?Production.RecipeTable(code):3;
            Open(type,code);
        }
        public void OpenTable(int id)=>Open(WorldQuery.FindSite(World,id)?.Table??3,0);
        int Find(ItemId item)
        {
            if(item!=ItemId.None)
                for(int id=1;id<=Production.RecipeCount;id++)if(Production.Recipe(id).Output==item)return id;
            return 0;
        }
        void Open(int type,int code)
        {
            owner.Sheet(StationUI.Page.Workshop,Loc.Get("Simple.Catalog"));
            view=(WorkshopView)owner.view;
            path.Clear();
            for(int i=0;i<view.Stations.Length;i++)
            {
                int n=i+1;
                owner.BindButton(view.Stations[i],Production.TableName(n),()=>{path.Clear();Select(n);});
            }
            for(int i=0;i<view.Recipes.Length;i++)
            {
                int n=i;
                owner.BindButton(view.Recipes[i],"",()=>{path.Clear();Choose(recipes[first+n]);});
            }
            for(int i=0;i<view.Ingredients.Length;i++)
            {
                int n=i;
                owner.BindButton(view.Ingredients[i],"",()=>Component(n));
            }
            owner.BindButton(view.Back,"",()=>Choose(path.Count>0?path.Pop():recipes[first-view.Recipes.Length]));
            owner.BindButton(view.Next,">",()=>Choose(recipes[first+view.Recipes.Length]));
            owner.BindButton(view.Create,"",()=>Make());
            owner.BindButton(view.Take,"",()=>Take());
            Select(type,code);
        }

        void Component(int index)
        {
            var inputs=GameRules.Current.Production.Cost(selected);
            if(index>=inputs.Length||path.Count>=6)return;
            int code=Find(inputs[index].Id);
            if(code==0)return;
            path.Push(selected);Choose(code);
        }
        void Choose(int code)=>Select(Production.RecipeTable(code),code);
        void Select(int type,int code=0)
        {
            station=type;
            recipes.Clear();
            for(int i=1;i<=Production.RecipeCount;i++)if(Production.RecipeTable(i)==type)recipes.Add(i);
            if(code==0)code=remembered[type];
            int index=Mathf.Max(0,recipes.IndexOf(code));
            selected=remembered[type]=recipes[index];
            first=index/view.Recipes.Length*view.Recipes.Length;
            Refresh();
        }
        Site Nearest()
        {
            Site result=null;
            float best=float.MaxValue;
            var p=Player;
            foreach(var s in World.Sites)
            {
                if(s.Kind!=SiteKind.Workbench||s.Table!=station)continue;
                var dist=(s.Pos-p.Pos).sqrMagnitude;
                if(dist>=best)continue;
                best=dist;result=s;
            }
            return result;
        }
        static int Stamp(ItemId id)=>id==ItemId.None?24:Items.Get(id).Icon;
        bool Available(Site bench)=>bench!=null&&FarmCommands.Preview(World,Player.Id,Requests.Use(bench.Id,Tool.Empty,default));
        void Make()
        {
            var at=Nearest();
            if(at==null)return;
            if(!Available(at)){owner.Office.Track(at.Pos,Production.TableName(station));return;}
            var cmd=Requests.Produce(at.Id,(byte)selected);
            var result=FarmCommands.Evaluate(World,Player.Id,cmd);
            if(result.Allowed)owner.game.Play.Do(cmd);else owner.Toast(result.Hint);
            Refresh();
        }
        void Take()
        {
            int cell=Player.Pack.Find(Production.Recipe(selected).Output);
            if(cell<0)return;
            owner.game.SelectCell(cell);
            owner.game.Resume();
        }
        public void WorkshopTick(WorldState w)
        {
            if(owner.InWorkshop&&view&&Player!=null&&Time.unscaledTime>=workRefresh)Refresh();
        }
        void Refresh()
        {
            var w=World;
            var bag=Player.Pack;
            var at=Nearest();
            bool here=Available(at);
            activeTable=here?at.Id:0;
            workRefresh=Time.unscaledTime+.18f;
            var recipe=Production.Recipe(selected);
            var item=recipe.Output;
            var kind=IslandPlan.Kind(item);
            int stock=item==ItemId.None?w.Workshop.Rank:bag[item];
            view.Wallet.text=Money(w.Money);
            for(int j=0;j<view.Stations.Length;j++)
                view.Stations[j].image.color=j==station-1?Active:Neutral;
            for(int j=0;j<view.Recipes.Length;j++)
            {
                var button=view.Recipes[j];
                int i=first+j;
                button.gameObject.SetActive(i<recipes.Count);
                if(i>=recipes.Count)continue;
                int code=recipes[i];
                var output=Production.Recipe(code).Output;
                int n=output==ItemId.None?w.Workshop.Rank:bag[output];
                button.image.color=code==selected?Chosen:Neutral;
                view.Products[j].sprite=owner.Stamp(Stamp(output));
                view.Labels[j].text=Production.Recipe(code).Label;
                view.Labels[j].color=code==selected?StationUI.Amber:StationUI.Paper;
                view.Counts[j].text=n>0?n.ToString():"";
            }
            int slots=view.Recipes.Length;
            bool pages=recipes.Count>slots;
            view.Back.gameObject.SetActive(path.Count>0||first>0);
            if(view.Back.gameObject.activeSelf)Caption(view.Back,path.Count>0?Loc.Get("Simple.Back"):"<",Head);
            view.Next.gameObject.SetActive(first+slots<recipes.Count);
            view.Page.text=pages?Loc.Format("FarmUI.Pages",first/slots+1,(recipes.Count+slots-1)/slots):"";
            view.Icon.sprite=owner.Stamp(Stamp(item));
            view.Name.text=Production.WorkProduct(selected);
            view.Description.text=kind!=0?IslandPlan.Description(kind):item switch
            {
                ItemId.Hoe=>Loc.Get("Hoe.How"),
                ItemId.None=>Loc.Get("Simple.Network"),
                ItemId.Boards=>Loc.Get("Simple.Boards"),
                ItemId.Frame=>Loc.Get("Simple.Frame"),
                ItemId.Plate=>Loc.Get("Simple.Plate"),
                _=>Loc.Get("Simple.Drive")
            };
            view.Stock.text=item==ItemId.None?Loc.Format("Simple.Rank",stock):Loc.Format("Simple.Own",stock);
            var inputs=GameRules.Current.Production.Cost(selected);
            int price=recipe.RankPrice*(w.Workshop.Rank+1);
            bool missing=false;
            for(int j=0;j<view.Ingredients.Length;j++)
            {
                var button=view.Ingredients[j];
                bool money=j==inputs.Length&&price>0;
                button.gameObject.SetActive(j<inputs.Length||money);
                if(j>=inputs.Length&&!money)continue;
                var id=money?ItemId.None:inputs[j].Id;
                var have=money?w.Money:bag[id];
                var need=money?price:inputs[j].Count;
                missing|=have<need;
                bool canOpen=Find(id)>0;
                button.image.color=canOpen?Head:Alt;
                button.interactable=canOpen;
                view.Components[j].sprite=owner.Stamp(money?15:Stamp(id));
                view.Resources[j].text=(money?Loc.Get("Workshop.Rubles"):Loc.Item(id))+(canOpen?"  >":"");
                view.Amounts[j].text=have+Loc.Get("Simple.Of")+need;
                view.Amounts[j].color=have<need?StationUI.Amber:StationUI.Sky;
            }
            bool usable=item==ItemId.Hoe||kind!=0;
            bool take=stock>0&&usable&&Player.Activity==0&&!Player.Flying;
            view.Take.gameObject.SetActive(take);
            if(take)Caption(view.Take,Loc.Get("Simple.Hold"),Active);
            var decision=FarmCommands.Evaluate(w,Player.Id,Requests.Produce(activeTable,(byte)selected));
            bool route=!here&&at!=null;
            Caption(view.Create,route?Loc.Get("Simple.Find"):Loc.Get("Workshop.Craft"),
                !take&&!route?Active:Head,route||decision.Allowed);
            view.Hint.text=route?Production.TableName(station)+"    "+Distance(Player,at.Pos):
                decision.Allowed?take?Loc.Get("Simple.Set"):"":
                missing?Loc.Get("Simple.Short"):decision.Hint;
        }
    }
}
