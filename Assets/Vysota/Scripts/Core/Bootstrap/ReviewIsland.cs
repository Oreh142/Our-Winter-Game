#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            internal IEnumerator Escort()
            {
                Start();yield return wait;
                w.Orders=w.BossOrder=1;w.Time=31;
                var h=Make(BuildingKind.Incubator,0,-49.5f);
                var cage=Make(BuildingKind.Cage,-7.5f,-58.5f);
                Stand(h.Pos+V.right*3);
                Act(NurseryCycle.Request(w,h.Id,BroodAction.Incubate));
                c.session.Tick(91);
                Act(NurseryCycle.Request(w,h.Id,BroodAction.Transfer,FishLine.Spark,cage.Id));
                Stand(cage.Pos+V.right*3.75f);
                Act(NurseryCycle.Request(w,cage.Id,BroodAction.Feed));
                c.session.Tick(216);
                Check(p.Hp>0&&w.Fishery.Find(cage.Batch).Stage==LifeStage.Mature,"grown");
                w.Time=131;
                p.Pack.TryAdd(ItemId.Spark);
                Act(Requests.Tame((int)MountKind.Spark));
                p.Pack.TryAdd(ItemId.Moon);
                int initial=p.Pack[ItemId.Moon];
                Stand(cage.Pos+V.left*3.9f,0,11);yield return wait;
                Act(Requests.Mount((int)MountKind.Spark));yield return wait;
                Check(p.Flying,"pilot");
                Press(Key.F);yield return null;Press();yield return wait;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Fish,"winch on foot");
                Shot("60-ready");
                Button(office.Tasks[2]);yield return wait;
                Check(w.Fishery.For(p.Id)!=null,"guided");
                Shot("61-recall");
                Button(office.Tasks[1]);yield return wait;
                c.session.Tick(2);yield return wait;
                Check(w.Fishery.Find(cage.Batch).Stage==LifeStage.Mature,"return");
                Button(office.Tasks[2]);yield return wait;
                Check(w.Fishery.For(p.Id)!=null&&p.Pack[ItemId.Moon]==initial-1,"lamp once");
                int money=w.Money,price=w.Fishery.For(p.Id).Contract;
                Button(office.Tasks[0]);yield return wait;
                Press(Key.Space);
                while(p.Pos.y<10.1f)yield return null;
                Press();yield return wait;
                Shot("62-launch");
                V goal=SchoolFlight.Ring(w);
                p.Yaw=Mathf.Atan2(goal.x-p.Pos.x,goal.z-p.Pos.z)*Mathf.Rad2Deg;
                Press(Key.W);
                bool middle=false;
                for(float time=0;time<14&&p.Pos.z<goal.z-1.03f;time+=Time.deltaTime)
                {
                    if(!middle&&p.Pos.z> -25)
                    {
                        middle=true;
                        var batch=w.Fishery.For(p.Id);
                        Check(batch!=null,"all following");
                        Shot("63-flight");
                        Panorama("64-school",batch.Center+new V(7,3,3),batch.Center+V.back*.83f,48);
                    }
                    yield return null;
                }
                Press();yield return wait;
                Shot("65-arrival");
                for(float time=0;time<4&&cage.Batch!=0;time+=Time.deltaTime)yield return null;
                Check(w.Fishery.Delivered==1&&cage.Batch==0&&w.Money==money+price,"payment");
                Shot("66-payment");
                Check(!ui.Managing,"exit");
                c.End(false);yield return null;
            }

            void SelectKit(BuildingKind kind)
            {
                var id=IslandPlan.Item(kind);
                if(p.Pack[id]==0)Check(p.Pack.TryAdd(id),"fixture for "+id);
                c.SelectCell(p.Pack.Find(id));
            }
            IEnumerator HoldSecondary(float length=1.15f)
            {
                InputSystem.QueueStateEvent(mouse,new MouseState{position=mouse.position.ReadValue()}.WithButton(MouseButton.Right,true));
                yield return new WaitForSecondsRealtime(length);
                Pointer(mouse.position.ReadValue());yield return wait;
            }
            internal IEnumerator WildGarden()
            {
                Start();yield return wait;
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                w.Time=121;
                yield return wait;
                V Patch(int i)=>Meadow.Point(w.Seed,i);
                // Look for flowers on a clear approach in the expanded ring.
                int cluster=Enumerable.Range(0,Meadow.Count)
                    .Where(i=>Meadow.At(w,i)==Cover.Flowers&&Patch(i).magnitude is >34 and <51&&Patch(i).z< -23)
                    .OrderByDescending(i=>w.Sites.Min(s=>V.Distance(s.Pos,Patch(i)))).First();
                V at=Patch(cluster);
                Stand(at+V.back*3.4f,0,23);yield return wait;
                Shot("20-flowers");
                Panorama("21-garden",at+new V(1,.96f,-1.45f),at+V.up*.39f,57);
                Panorama("22-summer",new V(9,21,-51),new V(0,0,-24),59);
                var car=w.Cars[0];
                car.Pos=at+V.back*5;car.Yaw=0;
                Stand(car.Pos+V.left*2.3f,90,10);yield return wait;
                Act(Requests.Flight(1,default));yield return wait;
                Check(p.Flying,"drive");
                Press(Key.W);
                for(float t=0;t<6&&p.Pos.z<at.z+1.55f;t+=Time.deltaTime)yield return null;
                Press();yield return wait;
                Shot("23-car");
                Panorama("24-tracks",at+new V(1,.96f,-1.45f),at+V.up*.39f,57);
                Check(Meadow.At(w,cluster)==Cover.Grass,"ground driving crushes flowers "+at+" height "+p.Pos.y);
                c.End(false);yield return null;
            }

            void SupplyRecipe(int code)
            {
                foreach(var part in GameRules.Current.Production.Cost(code))
                {
                    int needed=part.Count-p.Pack[part.Id];
                    if(needed>0)Check(p.Pack.TryAdd(part.Id,needed),"supply "+part.Id);
                }
            }
            // Use real slots, recipe actions, the ground ray, and a sustained secondary
            // press. Only the materials and the walk between test pads are supplied.
            internal IEnumerator Furnish()
            {
                Start();yield return wait;
                int count=0;
                foreach(BuildingKind kind in Enum.GetValues(typeof(BuildingKind)))
                {
                    var item=IslandPlan.Item(kind);
                    if(item==ItemId.None)continue;
                    var code=Enumerable.Range(1,Production.RecipeCount).Single(i=>Production.Recipe(i).Output==item);
                    int table=Production.RecipeTable(code);
                    Stand(WorldQuery.FindSite(w,w.Workshop.Home[table-1]).Pos+V.back*2,0,14);
                    SupplyRecipe(code);yield return wait;
                    ui.WorkshopScreen.Catalog(item);yield return wait;
                    Check(shop.Name.text==Loc.Item(item),"recipe name "+item+" "+shop.Name.text);
                    foreach(var step in ClickAt(Point(shop.Create)))yield return step;
                    Check(p.Pack[item]==1,"recipe "+item);
                    foreach(var step in ClickAt(Point(shop.Take)))yield return step;
                    Check(p.Pack.Held.Id==item&&!ui.Blocked,"carry "+item);
                    bool edge=kind==BuildingKind.Cage;
                    V at=V.back*(edge?58.5f:39);
                    float offset=IslandPlan.IsPen(kind)?5.45f:kind<=BuildingKind.Shed?5.15f:3.25f;
                    Stand(at+(edge?V.forward:V.back)*offset,edge?180:0,18);yield return wait;
                    foreach(var step in AimAt(at))yield return step;
                    Shot("kit-"+item);
                    foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                    var target=PlanTarget.At(w,at);
                    if(!target.Valid)Shot("miss-"+item);
                    Check(target.Kind==kind&&p.Pack[item]==0,"set down "+item+" as "+target.Kind);
                    Check(p.Pack.Held.Id==ItemId.Sickle,"restore after "+item+" held "+p.Pack.Held.Id);
                    float height=IslandPlan.IsPen(kind)?.4f:kind<=BuildingKind.Shed?.82f:.5f;
                    foreach(var step in AimAt(at+V.up*height))yield return step;
                    Shot("place-"+item);
                    yield return HoldSecondary();
                    if(p.Pack[item]!=1)Shot("held-"+item);
                    Check(p.Pack[item]==1&&!PlanTarget.Find(w,target.Id).Valid,"pack up "+item);
                    count++;
                }
                Check(count==13,"full construction catalog");
                Debug.Log("FURNISH returned "+count+" items");
                c.End(false);yield return null;
            }
            internal IEnumerator Sprinkler()
            {
                Start();yield return wait;
                var at=V.back*39;var soil=at+V.left*1.5f;
                Stand(at+V.back*3.4f,0,23);yield return wait;
                foreach(var step in Tap(Key.Digit4))yield return step;
                foreach(var step in AimAt(soil))yield return step;
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                foreach(var step in Tap(Key.Digit5))yield return step;
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                var crop=w.Sites.Single(s=>s.Kind==SiteKind.Plot&&s.Pos==soil);
                Check(!crop.Watered,"dry");
                SelectKit(BuildingKind.Sprinkler);yield return wait;
                foreach(var step in AimAt(at))yield return step;
                Shot("25-tank");
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                var machine=w.Sites.Single(s=>s.Kind==SiteKind.Sprinkler&&s.Pos==at);
                Check(machine.Tank==0,"new tank");
                foreach(var step in Tap(Key.Digit3))yield return step;
                foreach(var step in AimAt(at+V.up*.58f))yield return step;
                int water=p.Water;
                Shot("26-pour");
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                Check(p.Water==0,"empty can");
                float deadline=Time.unscaledTime+7;
                while(!crop.Watered&&Time.unscaledTime<deadline)yield return null;
                Check(crop.Watered&&machine.Tank==water-1,"one spray");
                Shot("27-irrigation");yield return wait;
                Shot("28-drain");
                yield return HoldSecondary();
                Check(p.Pack[ItemId.Sprinkler]==1&&!w.Sites.Contains(machine),"return sprinkler");
                foreach(var step in Tap(Key.Digit4))yield return step;
                foreach(var step in AimAt(soil+V.up*.15f))yield return step;
                int seeds=p.Pack[ItemId.RyeSeed];
                Shot("29-recover");
                yield return HoldSecondary();
                Check(!w.Sites.Contains(crop)&&p.Pack[ItemId.RyeSeed]==seeds+1,"restore planted ground and refund seed");
                c.End(false);yield return null;
            }
            internal IEnumerator Layout()
            {
                Start();yield return wait;
                var center=new V(0,0,-40.5f);
                Stand(center+V.back*3.2f,0,27);yield return wait;
                foreach(var step in Tap(Key.Digit4))yield return step;
                foreach(var step in AimAt(center))yield return step;
                Shot("70-dig");
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                Check(w.Sites.Any(s=>s.Kind==SiteKind.Tilled&&s.Pos==center),"single bed");
                Shot("71-level");
                yield return HoldSecondary(.11f);
                Check(w.Sites.Any(s=>s.Kind==SiteKind.Tilled&&s.Pos==center),"short press");
                yield return HoldSecondary();
                Check(!w.Sites.Any(s=>s.Pos==center),"level");
                Stand(center+V.back*5.65f,0,17);yield return wait;
                SelectKit(BuildingKind.Shed);yield return wait;
                foreach(var step in AimAt(center))yield return step;
                Shot("72-shed");
                foreach(var step in Tap(Key.R))yield return step;
                Shot("73-rotate");
                yield return HoldSecondary(.08f);
                Check(p.Pack.Held.Id==ItemId.Hoe&&p.Pack[ItemId.ShedKit]==1&&a.Buildings.Count==0,"cancel");
                SelectKit(BuildingKind.Shed);yield return wait;
                foreach(var step in AimAt(center))yield return step;
                foreach(var step in Tap(Key.R))yield return step;
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                if(!a.Buildings.Any())Shot("73-miss");
                var hut=a.Buildings.Single();
                Check(hut.Pos==center&&hut.Turn==1&&p.Pack[ItemId.ShedKit]==0,"install");
                Shot("74-built");
                foreach(var step in Tap(Key.F))yield return step;
                foreach(var step in ClickAt(Point(office.Tabs[(int)OfficeTab.Machines])))yield return step;
                Check(ui.Office.Current==OfficeTab.Machines&&office.Tasks[1].interactable,"garage route");
                foreach(var step in ClickAt(Point(office.Tasks[1])))yield return step;
                Check(!ui.Blocked&&ui.Office.Destination==Machinery.Door(hut),"closest garage door");
                Shot("74-route");
                ui.Office.ResetRoute();
                foreach(var step in AimAt(center+V.up*1.24f))yield return step;
                Shot("75-return");
                yield return HoldSecondary();
                Check(a.Buildings.Count==0&&p.Pack[ItemId.ShedKit]==1,"pack");
                // Camera never enters a planning state, even during consecutive placements.
                Stand(new V(0,0,-60),180,18);yield return wait;
                SelectKit(BuildingKind.Shed);yield return wait;
                Shot("76-edge");
                foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                Check(p.Pack[ItemId.ShedKit]==1&&a.Buildings.Count==0,"edge");
                yield return HoldSecondary(.08f);
                Stand(new V(0,0,-42),0,3);yield return wait;
                Shot("77-meadow");
                foreach(var step in AimAt(FarmArt.ObserverPosition(2,0)))yield return step;
                Shot("78-eye");
                c.End(false);yield return null;
            }
        }
    }
}
#endif
