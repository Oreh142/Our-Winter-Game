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
            internal IEnumerator Ploughing()
            {
                Start();
                w.Money=670;
                Stand(TractorActions.TractorHome+V.left*3,90,8);
                yield return wait;
                foreach(var step in Tap(Key.F))yield return step;
                Check(ui.Managing&&ui.Office.Current==OfficeTab.Machines,"open workshop");
                var bay=office.Bay;
                var image=bay.Photo.texture;
                var display=GameObject.Find("Tractor display");
                Check(image&&display&&!display.GetComponentInChildren<Collider>(true),"private garage model");
                var turn=display.transform.parent;
                var camera=GameObject.Find("Workshop Camera").GetComponent<Camera>();
                void Framed()
                {
                    foreach(var part in turn.GetComponentsInChildren<MeshRenderer>())
                    {
                        if(part.transform==turn)continue;
                        var b=part.bounds;
                        for(int i=0;i<8;i++)
                        {
                            var corner=new V((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                            var point=camera.WorldToViewportPoint(corner);
                            Check(point.x>0&&point.x<1&&point.y>0&&point.y<1&&point.z>0&&point.z<camera.farClipPlane,
                                "cropped part "+part.name+" at "+point);
                        }
                    }
                }
                Framed();
                Shot("01-tractor");
                int before=w.Money;
                int plough=(int)Implement.Plough;
                foreach(var step in ClickAt(Point(bay.Rows[plough])))yield return step;
                yield return wait;
                Check(!bay.Tasks[0].interactable&&w.Money==before&&!a.HasTractor,"tractor required");
                Shot("02-locked");
                Button(bay.Rows[0]);yield return wait;
                foreach(var step in ClickAt(Point(bay.Tasks[0])))yield return step;
                Check(a.HasTractor&&a.Tool==Implement.None,"bare purchase");
                int funds=w.Money;
                foreach(var step in ClickAt(Point(bay.Rows[plough])))yield return step;
                yield return wait;
                Check(a.Tool==Implement.None&&!a.Owns(Implement.Plough)&&w.Money==funds,"preview only");
                Shot("03-plough");
                Button(bay.Compare);yield return wait;
                Shot("04-compare");
                var ploughMesh=display.transform.Find("Display implements/Farm implements/Attachment 6");
                Check(ploughMesh&&!ploughMesh.gameObject.activeInHierarchy&&w.Money==funds,"compare bare "+
                    ploughMesh?.gameObject.activeInHierarchy+" money "+w.Money+" expected "+funds+" state "+bay.Mode.text);
                Button(bay.Compare);yield return wait;yield return wait;
                float initial=turn.eulerAngles.y;
                Button(bay.Right);yield return wait;
                Check(Mathf.Abs(Mathf.DeltaAngle(initial,turn.eulerAngles.y))>28,"turn button");
                Button(bay.Rotate);yield return wait;
                initial=turn.eulerAngles.y;yield return wait;
                Check(Mathf.Abs(Mathf.DeltaAngle(initial,turn.eulerAngles.y))>4,"turntable");
                var middle=Point(bay.Photo);
                Pointer(middle);yield return null;Pointer(middle,true);yield return null;
                initial=turn.eulerAngles.y;
                for(int j=1;j<=8;j++){Pointer(middle+Vector2.right*(j*18),true);yield return null;}
                Pointer(middle+Vector2.right*144);yield return wait;
                Check(Mathf.Abs(Mathf.DeltaAngle(initial,turn.eulerAngles.y))>19,"drag");
                Shot("05-turn");
                foreach(var step in ClickAt(Point(bay.Tasks[0])))yield return step;
                Check(a.Owns(Implement.Plough)&&a.Tool==Implement.None&&w.Money==funds-Machinery.Cost(plough),"plough bought");
                Shot("06-bought");
                Button(bay.Tasks[0]);
                yield return new WaitForSecondsRealtime(.14f);
                var fitting=display.transform.Find("Display implements/Farm implements");
                V start=fitting.localPosition;
                Shot("07-coupling");
                yield return wait;yield return wait;
                Check(a.Tool==Implement.Plough&&w.Money==funds-Machinery.Cost(plough)&&
                    V.Distance(start,fitting.localPosition)>.15f&&fitting.localPosition.z< -2,"mounted after coupling");
                Shot("08-fitted");
                foreach(int n in new[]{1,2,3,4,5})
                {
                    Button(bay.Rows[n]);
                    yield return new WaitForSecondsRealtime(.96f);
                    Check(a.Tool==Implement.Plough&&bay.Photo.texture==image,"reuse and preview "+n);
                    Framed();
                    Shot("09-tool-"+n);
                }
                Button(bay.Upgrades);yield return wait;
                Check(display&&image&&office.Bay.Photo.texture==image&&ui.Office.Current==OfficeTab.Kits,"shared bay for upgrades");
                yield return wait;
                Shot("10-upgrades");
                Button(office.Bay.Compare);yield return wait;
                Check(!display.transform.Find("Display implements/Farm implements/Attachment 6/Folding crossbar").gameObject.activeInHierarchy,
                    "narrow comparison");
                Button(office.Bay.Compare);yield return wait;
                Check(a.Width==1&&display.transform.Find("Display implements/Farm implements/Attachment 6/Folding crossbar").gameObject.activeInHierarchy,
                    "wide preview only");
                for(int i=1;i<6;i++)
                {
                    Button(office.Rows[i]);yield return wait;yield return wait;
                    Framed();
                    Shot("10-upgrades-"+i);
                    if(i==2)
                    {
                        var intake=display.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="High torque intake");
                        Check(!a.Installed(Kit.Motor)&&intake.gameObject.activeInHierarchy,"intake preview only");
                        Button(bay.Compare);yield return wait;
                        Check(!intake.gameObject.activeInHierarchy,"stock engine");
                        Button(bay.Compare);yield return wait;
                        int cash=w.Money;
                        Button(office.Tasks[0]);yield return wait;
                        Check(a.Installed(Kit.Motor)&&intake.gameObject.activeInHierarchy&&
                            w.Money==cash-Machinery.Price(Kit.Motor),"engine installed");
                    }
                    if(i==3)
                    {
                        for(int j=0;j<8;j++)
                        {
                            Button(bay.Right);yield return wait;
                            Framed();
                        }
                    }
                }
                Button(office.Rows[0]);yield return wait;
                Button(office.Tasks[1]);yield return wait;
                Check(office.Bay.Photo.texture&&ui.Office.Current==OfficeTab.Machines,"return to preview");
                Button(office.Tabs[0]);yield return wait;
                Check(!display&&!image&&!GameObject.Find("Tractor display"),"release on tab");
                Shot("11-orders");
                Button(office.Tabs[3]);yield return wait;
                foreach(var step in Tap(Key.Escape))yield return step;
                Check(!ui.Managing&&!GameObject.Find("Tractor display"),"escape");
                Check(GameObject.Find("High torque intake"),"engine visible in game");
                // Pick an actual open lane in this forest seed, leaving a runout for
                // braking and space beside the first row for the double pass.
                bool Clear(V head)
                {
                    for(int x=-2;x<16;x++)
                    for(int y=0;y<3;y++)
                    {
                        var at=head+new V(x,0,-y)*WorldQuery.Grid;
                        if(!Farm.CanPlace(w,at)||!FlightSpace.Road(w,at,90,null))return false;
                    }
                    return true;
                }
                var lane=(from z in Enumerable.Range(-34,69).OrderBy(z=>Mathf.Abs(z+24))
                          where Mathf.Abs(z)>12
                          from x in Enumerable.Range(-29,45).OrderBy(x=>Mathf.Abs(x+7))
                          let point=new V(x,0,z)*WorldQuery.Grid
                          where Clear(point) select point).First();
                Debug.Log("PLOUGH route "+lane);
                IEnumerable Drive(V begin,Implement tool,string label,float stop)
                {
                    w.Tractor.Pos=begin;w.Tractor.Yaw=90;
                    Stand(begin+V.back*3,0,12);yield return wait;
                    Act(Requests.Tractor(default));yield return wait;
                    Check(p.Tractor&&a.Tool==tool,"tractor ready "+label);
                    Shot(label+"-guide");
                    foreach(var step in Tap(Key.R))yield return step;
                    Check(a.Lowered,"lower "+label);
                    Press(Key.W);
                    bool side=false;
                    for(float t=0;t<14&&p.Pos.x<stop;t+=Time.deltaTime)
                    {
                        if(!side&&p.Pos.x>lane.x+10.5f)
                        {
                            side=true;
                            Shot(label+"-driving");
                            Panorama(label+"-side",p.Pos+new V(-5,3,-4),p.Pos+new V(-1,.8f,0),50);
                        }
                        yield return null;
                    }
                    Press();yield return wait;
                    Check(p.Pos.x>=stop-.1f,"drive "+label);
                    foreach(var step in Tap(Key.R))yield return step;
                    Check(!a.Lowered,"raise "+label);
                    Shot(label+"-end");
                    Panorama(label+"-result",p.Pos+new V(6,7,-8),p.Pos+new V(-7,.1f,0),53);
                }
                foreach(var step in Drive(lane,Implement.Plough,"12-row",lane.x+16.5f))yield return step;
                var beds=w.Sites.Where(x=>x.Kind==SiteKind.Tilled).OrderBy(s=>s.Pos.x).ToArray();
                Debug.Log("PLOUGH beds "+string.Join(" ",beds.Select(s=>s.Pos.ToString())));
                Check(beds.Length>=10&&beds.All(b=>Mathf.Abs(b.Pos.z-lane.z)<.01f)&&
                    beds.Select((b,i)=>Mathf.Abs(b.Pos.x-beds[0].Pos.x-i*WorldQuery.Grid)<.01f).All(good=>good),"one continuous row "+beds.Length);
                foreach(var step in Tap(Key.G))yield return step;
                Button(office.Bay.Rows[1]);yield return wait;
                Check(!office.Tasks[0].interactable,"no field purchase");
                Shot("13-away");
                c.Resume();yield return wait;
                Act(Requests.Tractor(default));yield return wait;
                void Garage()
                {
                    w.Tractor.Pos=TractorActions.TractorHome;w.Tractor.Yaw=180;
                    Stand(w.Tractor.Pos+V.left*3,90,8);
                }
                Garage();yield return wait;
                foreach(var step in Tap(Key.F))yield return step;
                Button(office.Rows[1]);yield return wait;
                Button(office.Tasks[0]);yield return wait;
                Button(office.Tasks[0]);yield return wait;
                p.Pack.SetStock(ItemId.RyeSeed,19);yield return wait;
                Button(office.Tasks[2]);yield return wait;
                Check(a.Tool==Implement.Drill&&a.Seed[0]>=beds.Length,"drill fitted");
                Shot("14-drill");
                c.Resume();yield return wait;
                foreach(var step in Drive(lane+V.left*1.5f,Implement.Drill,"15-sow",lane.x+19.5f))yield return step;
                Check(beds.All(b=>b.Kind==SiteKind.Plot),"sow ploughed row");
                Act(Requests.Tractor(default));yield return wait;
                Garage();yield return wait;
                foreach(var step in Tap(Key.F))yield return step;
                Button(office.Bay.Upgrades);
                Button(office.Rows[0]);yield return wait;
                Button(office.Tasks[0]);yield return wait;
                Button(office.Tasks[1]);yield return wait;
                Button(office.Rows[plough]);yield return wait;
                Button(office.Tasks[0]);yield return wait;yield return wait;
                Check(a.Tool==Implement.Plough&&a.Width==2,"double shares");
                Shot("16-wide");
                c.Resume();yield return wait;
                foreach(var step in Drive(lane+V.back*2.25f,Implement.Plough,"17-wide",lane.x+16.5f))yield return step;
                int left=w.Sites.Count(s=>s.Kind==SiteKind.Tilled&&Mathf.Abs(s.Pos.z-lane.z+1.5f)<.01f);
                int right=w.Sites.Count(s=>s.Kind==SiteKind.Tilled&&Mathf.Abs(s.Pos.z-lane.z+3f)<.01f);
                Check(left>=9&&right>=9&&beds.All(b=>b.Kind==SiteKind.Plot),"double pass and crop "+left+" "+right);
                Debug.Log("PLOUGH passed "+beds.Length+" sown, "+left+" and "+right+" ploughed");
                c.End(true);yield return wait;
                Check(!GameObject.Find("Workshop Camera"),"camera released");
                c.OpenSlot(Mode.Solo,1);yield return wait;
                Check(a.Tool==Implement.Plough&&a.Width==2&&a.Owns(Implement.Plough)&&a.Installed(Kit.Motor)&&
                    w.Sites.Count(s=>s.Kind==SiteKind.Tilled)==left+right&&
                    beds.All(b=>WorldQuery.FindSite(w,b.Id)?.Kind==SiteKind.Plot),"reload tractor and every furrow");
                c.End(false);
                yield return null;
            }
        }
    }
}
#endif
