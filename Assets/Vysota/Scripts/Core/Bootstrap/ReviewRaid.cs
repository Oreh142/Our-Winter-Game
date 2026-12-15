#if VYSOTA_QA && !UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            internal IEnumerator FarmAttack()
            {
                Start();
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                w.Money=1900;
                Stand(TractorActions.TractorHome+V.left*3,90,8);
                yield return wait;
                foreach(var step in Tap(Key.F))yield return step;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Machines,"garage");
                Button(office.Bay.Tasks[0]);yield return wait;
                Check(a.HasTractor,"purchase tractor");
                Shot("01-shop");
                Button(office.Bay.Tasks[2]);yield return wait;
                var tune=ui.TuningScreen;
                Check(ui.page==StationUI.Page.Tuning&&GameObject.Find("Tractor display"),"open tractor display");
                Shot("02-stock");
                int money=w.Money;
                Button(tune.styleOptions[3]);yield return wait;
                Check(w.Money==money&&a.Livery.Installed==0,"preview only");
                Shot("03-try");
                Button(tune.compareButton);yield return wait;
                Check(!tune.fitButton.interactable&&a.Livery.Installed==0,"compare");
                ui.Back();yield return wait;
                Check(ui.Managing&&a.Livery.Installed==0&&w.Money==money,"cancel");
                Button(office.Bay.Tasks[2]);yield return wait;
                int[] look={3,1,3,1,3,3,2,3};
                for(int i=0;i<look.Length;i++)
                {
                    Button(tune.styleGroups[i]);yield return wait;
                    Button(tune.styleOptions[look[i]]);yield return wait;
                    Button(tune.fitButton);yield return wait;
                    Check(a.Livery.Current(i)==look[i],"tractor group "+i);
                    Shot("04-fit"+i);
                }
                Check(w.Cars[0].Style.Installed==0,"car independent");
                Button(tune.styleGroups[0]);yield return wait;
                Shot("05-style");
                ui.Back();yield return wait;
                Shot("06-bay");
                c.Resume();yield return wait;
                Check(!GameObject.Find("Tractor display"),"preview cleanup");
                var pos=w.Tractor.Pos;
                Panorama("07-tractor",pos+new V(-3.9f,2.62f,-4.35f),pos+V.up*1.28f,43);
                Stand(new V(0,0,-44));yield return wait;
                var bed=new Site{Id=++w.NextId,Kind=SiteKind.Plot,Pos=new V(-7.5f,0,6),Growth=1,Crop=Tool.Rye};
                w.Sites.Add(bed);
                w.Sites.Add(new Site{Id=++w.NextId,Kind=SiteKind.Plot,Pos=new V(1.5f,0,6),Growth=.89f,Crop=Tool.Beet});
                board.Stock[(int)ItemId.Wood]=4;
                w.Orders=1;w.Dispatch=.1f;
                c.session.Tick(3.29f);
                yield return wait;
                var boss=w.Beasts.First(x=>x.Kind==BeastKind.Bell);
                Check(boss.Intent==Intent.Ravage&&boss.RaidTarget==bed.Id,"bed target");
                Panorama("08-raid",bed.Pos+new V(-4,3.1f,-5.8f),bed.Pos+new V(0,1.16f,.65f),48);
                for(float t=0;t<13&&boss.Intent!=Intent.Plunder;t+=Time.deltaTime)yield return null;
                Check(bed.Kind==SiteKind.Tilled,"soil preserved");
                for(float t=0;t<9&&boss.Timer<=0;t+=Time.deltaTime)yield return null;
                Check(boss.Intent==Intent.Plunder,"warehouse");
                V depot=Freight.Warehouse(w);
                Panorama("09-steal",depot+new V(-3,3.55f,-7.2f),depot+new V(0,1,-1),49);
                for(float t=0;t<6&&boss.Loot==0;t+=Time.deltaTime)yield return null;
                Check(boss.Loot==(int)ItemId.Wood,"loot");
                yield return new WaitForSecondsRealtime(.56f);
                Panorama("10-crate",boss.Pos+new V(3,2.65f,-5.6f),boss.Pos+V.up*1.5f,48);
                for(float t=0;t<9&&boss.Intent!=Intent.Board;t+=Time.deltaTime)yield return null;
                Check(boss.Intent==Intent.Board,"climb");
                yield return new WaitForSecondsRealtime(.42f);
                Panorama("11-board",new V(-5,4.8f,10),new V(-10,1.65f,19),49);
                yield return new WaitForSecondsRealtime(4.32f);
                Check(w.Dispatch>0&&board.RaidTrip&&w.Beasts.Count==0,"train departed");
                var train=c.level.All<StationView>()[0];
                Check(train.Train.GetComponentsInChildren<Transform>().Count(t=>t.name=="Stolen cargo")==2,"cargo on moving train");
                var flat=train.Train.transform.TransformPoint(FarmRaid.Place(0));
                Panorama("12-leaving",flat+new V(-4.3f,3.75f,-9.8f),flat+V.right*1.6f,47);
                c.session.Tick(w.Dispatch+.14f);yield return wait;
                Check(!board.RaidTrip&&!train.Train.GetComponentsInChildren<Transform>().Any(t=>t.name=="Stolen cargo"),"clean return");
                w.Orders=3;w.BossOrder=2;w.Dispatch=.1f;board.EmptyTrip=false;
                c.session.Tick(14.6f);yield return wait;
                Check(w.Dispatch>0&&board.RaidTrip&&board.Passenger(0)==13,"leviathan on flatcar");
                flat=train.Train.transform.TransformPoint(FarmRaid.Place(0));
                Panorama("13-giant",flat+new V(-4.8f,5.8f,-13),flat+V.up*1.21f,56);
                c.End(false);yield return null;
            }
        }
    }
}
#endif
