using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        public static void Raid()
        {
            var w=Farm.Create(720);
            var p=Farm.Join(w,11,"Host","solo");
            p.Pos=new V(0,0,-43);
            w.Orders=1;
            w.Dispatch=.1f;
            w.Trade.Stock[(int)ItemId.Wood]=3;
            int wood=p.Pack[ItemId.Wood];
            var left=new Site{Id=++w.NextId,Kind=SiteKind.Plot,Pos=new V(-7.5f,0,6)};
            var right=new Site{Id=++w.NextId,Kind=SiteKind.Plot,Pos=new V(1.5f,0,6)};
            w.Sites.Add(left);w.Sites.Add(right);
            left.Watered=true;right.Growth=1;
            Farm.Tick(w,2);
            Check(w.Beasts.Count==2&&w.Beasts.All(x=>x.Intent==Intent.Ravage)&&
                w.Beasts[0].RaidTarget!=w.Beasts[1].RaidTarget,"distinct crop targets");
            RoundTrip(w,"crop raid");
            var interrupted=Wire.Decode<WorldState>(Wire.Encode(w));
            var raider=interrupted.Beasts[0];
            for(int i=0;i<70&&raider.Intent!=Intent.Plunder;i++)Farm.Tick(interrupted,.1f);
            Check(raider.Intent==Intent.Plunder,"machine now wants stock");
            interrupted.Workers[0].Pos=raider.Pos+V.right;
            Farm.Tick(interrupted,.1f);
            interrupted.Workers[0].Pos=p.Pos;
            var spare=new Site{Id=++interrupted.NextId,Kind=SiteKind.Plot,Pos=new V(-6,0,6)};
            interrupted.Sites.Add(spare);
            Farm.Tick(interrupted,10);
            Check(spare.Kind==SiteKind.Plot,"cannot trample a second crop after interruption");
            var intercepted=Wire.Decode<WorldState>(Wire.Encode(w));
            var first=intercepted.Beasts[0];
            intercepted.Workers[0].Pos=first.Pos+V.back;
            Farm.Tick(intercepted,.1f);
            Check(first.Intent!=Intent.Ravage&&first.RaidTarget==0,"player interrupts destruction");
            var screened=Wire.Decode<WorldState>(Wire.Encode(w));
            screened.Beasts[0].Pos=new V(3,0,4);
            screened.Workers[0].Pos=new V(14,0,4);
            Farm.Tick(screened,.06f);
            Check(screened.Beasts[0].Intent==Intent.Ravage,"house blocks sight");
            for(int i=0;i<180&&!w.Beasts.Any(x=>x.Loot>0);i++)Farm.Tick(w,.1f);
            Check(left.Kind==SiteKind.Tilled&&!left.Watered&&right.Kind==SiteKind.Tilled&&
                right.Growth==0&&w.Trade.Stored(ItemId.Wood)<3,"crops lost but beds kept");
            var thief=w.Beasts.First(x=>x.Loot>0);
            Check(thief.Intent==Intent.Withdraw&&p.Pack[ItemId.Wood]==wood,"shared goods only");
            RoundTrip(w,"loot carried");
            var saved=Wire.Decode<WorldState>(Wire.Encode(w));
            var target=WorldQuery.FindBeast(saved,thief.Id);
            int balance=saved.Trade.Stored(ItemId.Wood);
            target.Hp=1;
            var defender=saved.Workers[0];
            defender.Pos=target.Pos+V.right;
            Hold(saved,defender,ItemId.Sickle);
            Act(saved,defender,Requests.Attack(target.Id,default));
            Check(saved.Trade.Stored(ItemId.Wood)==balance+1,"interception refunds goods");
            bool climbed=false;
            for(int i=0;i<300&&w.Incursion>0;i++)
            {
                Farm.Tick(w,.1f);
                climbed|=w.Beasts.Any(x=>x.Intent==Intent.Board&&x.Pos.y>.35f);
            }
            Check(climbed&&w.Beasts.Count==0&&w.Dispatch>0&&w.Trade.RaidTrip&&w.Trade.EmptyTrip&&
                w.Trade.Stored(ItemId.Wood)==1&&w.Trade.LastPay==0&&w.Orders==1,"board then depart without freight");
            RoundTrip(w,"infected departure");
            Farm.Tick(w,w.Dispatch+.1f);
            Check(w.Beasts.Count==0&&Freight.Standing(w)&&!w.Trade.RaidTrip,"no second incursion");
            w.Orders=2;w.Dispatch=.05f;
            w.Trade.Stock[(int)ItemId.Wood]=0;w.Money=1;
            Farm.Tick(w,27);
            Check(w.Trade.RaidTrip&&w.Money==0,"cash bounded by balance");
            Debug.Log("Vysota Raid passed | sight, crop loss, loot, interruption, boarding, return");
        }
    }
}
