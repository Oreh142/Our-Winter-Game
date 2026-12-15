#if VYSOTA_QA && !UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            Worksite Make(BuildingKind kind,float x,float z,int turn=0)
            {
                SelectKit(kind);
                Stand(new V(x,0,z)+Vector3.forward*5f);
                Act(Construction.Plan(w,kind,new V(x,0,z),turn));
                return a.Find(w.NextId);
            }

            internal IEnumerator Nursery()
            {
                Start();yield return wait;
                w.Money=1600;
                board.Stock[(int)ItemId.Wood]=40;board.Stock[(int)ItemId.Iron]=25;
                board.Hold=true;
                Stand(Freight.Warehouse(w)+V.back*3);yield return wait;
                for(int i=0;i<3;i++)Act(Requests.UpgradePlatform(i));
                board.Dwell=.09f;yield return wait;
                c.session.Tick(w.Dispatch+.7f);
                yield return wait;
                Check(board.Engine==3&&Freight.Standing(w),"high capacity");
                Panorama("30-train",new V(3,12,45),new V(5,1,20),67);
                Panorama("31-dock",new V(-5,4.8f,6),new V(2,1.9f,17));
                w.Orders=w.BossOrder=1;
                Stand(TractorActions.TractorHome+V.left*2.85f);
                Act(Machinery.Request(w,MachineAction.Buy,0));
                Act(Machinery.Request(w,MachineAction.Buy,(int)Implement.Header));
                Act(Machinery.Request(w,MachineAction.Buy,Machinery.Cart));
                Act(Machinery.Request(w,MachineAction.Select,(int)Implement.Header));
                for(int i=-1;i<=1;i++)
                {
                    var pos=new V(i*1.5f,0,-36);
                    Stand(pos+V.back*2);c.SelectCell(p.Pack.Find(ItemId.Hoe));
                    Act(Requests.Use(0,Tool.Hoe,pos));
                    var bed=WorldQuery.FindSite(w,w.NextId);
                    c.SelectCell(p.Pack.Find(ItemId.RyeSeed));
                    Act(Requests.Use(bed.Id,Tool.Rye,pos));bed.Growth=1;
                }
                var eggs=Make(BuildingKind.Incubator,0,-49.5f);
                var cage=Make(BuildingKind.Cage,0,-58.5f);
                Make(BuildingKind.Sprinkler,0,-43.5f);
                var mill=Make(BuildingKind.Mill,19.5f,-45);
                Make(BuildingKind.Barn,-13.5f,-45);
                Make(BuildingKind.Shed,-22.5f,-39);
                Make(BuildingKind.Fence,-6,-46.5f);
                yield return wait;
                Panorama("32-village",new V(17,24,-69),new V(-3,0,-43),54);
                Stand(eggs.Pos+V.back*4,0,13);yield return wait;
                Shot("33-incubator");
                Press(Key.F);yield return null;Press();yield return wait;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Fish,"open nursery");Shot("34-eggs");
                Button(office.Rows[4]);yield return null;Shot("35-line");
                Button(office.Rows[0]);Button(office.Tasks[0]);yield return wait;
                Check(eggs.Batch!=0&&a.Starter,"lesson");
                var lot=w.Fishery.Find(eggs.Batch);
                c.session.Tick(42);yield return wait;Shot("36-hatch");
                c.session.Tick(49);yield return wait;Shot("37-choice");
                Check(lot.Stage==LifeStage.Fry,"hatch time");
                Button(office.Tasks[0]);yield return wait;
                Check(eggs.Batch==0&&cage.Batch==lot.Id,"transfer");
                c.Resume();
                Stand(cage.Pos+V.right*4,270,12);yield return wait;Shot("38-cage");
                Press(Key.F);yield return null;Press();yield return wait;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Fish,"open cage");Shot("39-feed");
                Button(office.Tasks[0]);yield return wait;
                c.session.Tick(104);yield return wait;Shot("40-growing");
                Check(lot.Winch>10&&lot.Stage==LifeStage.Rearing,"winch down");
                c.Resume();yield return wait;
                Panorama("41-net",new V(-8,-6,-79),lot.Center+V.up*1.6f,47);
                c.session.Tick(113);yield return wait;
                Check(lot.Stage==LifeStage.Mature&&lot.Winch==0,"winch up");
                Panorama("42-fish",new V(-8,5,-70),new V(0,1,-64),57);
                Press(Key.F);yield return null;Press();yield return wait;Shot("43-mature");
                Button(office.Tasks[1]);yield return wait;
                Check(w.Fishery.Adopted==1&&cage.Batch==0,"adopt");
                c.Resume();
                Stand(mill.Pos+V.back*4);yield return wait;
                board.Stock[(int)ItemId.Rye]=4;board.Stock[(int)ItemId.Beet]=2;
                Press(Key.F);yield return null;Press();yield return wait;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Mill,"open mill");
                Button(office.Rows[5]);yield return null;Button(office.Tasks[0]);yield return wait;
                c.session.Tick(5);yield return wait;Shot("44-grinding");
                c.session.Tick(10);yield return wait;
                Check(board.Stored(ItemId.Feed)==2,"feed");
                c.Resume();yield return wait;
                Panorama("45-mill",mill.Pos+new V(8,5,-10),mill.Pos+V.up*3,46);

                // Align the tractor for a fresh pass. All steering and header input
                // during the actual pass goes through the player's normal controls.
                var start=new V(-13.5f,0,-36);
                w.Tractor.Pos=start;w.Tractor.Yaw=90;
                Stand(start+V.back*3,0,12);yield return wait;
                Act(Requests.Tractor(default));yield return wait;
                Check(p.Tractor,"tractor");
                Check(a.Tool==Implement.Header,"installed at garage");
                Press(Key.R);yield return null;Press();yield return wait;
                Check(a.Lowered,"lower");
                Shot("46-align");
                Press(Key.W);
                for(float time=0;time<10&&p.Pos.x<7.8f;time+=Time.deltaTime)
                {
                    if(time>=4&&time-Time.deltaTime<4)
                    {
                        Shot("47-driving");
                        Panorama("48-side",p.Pos+new V(5,3,-4),p.Pos+new V(.8f,.68f,0),53);
                    }
                    yield return null;
                }
                Press();yield return wait;
                Shot("49-turned");
                Check(a.BinCount==6&&w.Sites.Count(s=>s.Kind==SiteKind.Tilled)==3,"one full row, bin "+a.BinCount);
                a.CartAt=p.Pos+V.back*4;
                yield return wait;
                Press(Key.U);yield return null;Press();yield return wait;
                Check(a.BinCount==0&&a.CartCount==6,"tip cart "+a.CartCount+" bin "+a.BinCount+" warehouse "+board.Stored(ItemId.Rye));
                Panorama("50-unload",p.Pos+new V(6,4,-9),p.Pos+new V(0,1,-2),46);
                Press(Key.T);yield return null;Press();yield return wait;
                Check(a.Puller==0,"hitch blocked outside garage");
                Press(Key.R);yield return null;Press();yield return wait;
                Press(Key.G);yield return null;Press();yield return wait;
                Check(!a.Lowered&&a.Tool==Implement.Header&&ui.Managing,"cannot fit in field");
                Button(office.Rows[(int)Implement.Drill]);yield return wait;
                Check(!office.Tasks[0].interactable,"no roadside fitting");
                Shot("51-garage");
                c.Resume();yield return wait;
                w.Tractor.Pos=p.Pos=TractorActions.TractorHome;
                w.Tractor.Yaw=p.Yaw=180;
                a.CartAt=p.Pos+V.forward*4.5f;
                yield return wait;
                Act(Machinery.Request(w,MachineAction.Select,0));
                Press(Key.T);yield return null;Press();yield return wait;
                Check(a.Puller==p.Id,"tow in garage");
                Press(Key.T);yield return null;Press();yield return wait;
                Check(a.Puller==0,"release");
                c.End(false);
                yield return null;
            }
        }
    }
}
#endif
