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
            internal IEnumerator Supplies()
            {
                Start();
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                var first=w.Sites.Where(FieldSupplies.Resource).ToArray();
                int high=w.NextId;
                foreach(var kind in new[]{SiteKind.Stump,SiteKind.Scrap})
                {
                    var site=first.First(s=>s.Kind==kind);
                    var worker=site.Pos+V.back*2.25f;
                    Stand(worker,0,28);
                    yield return wait;
                    bool wood=kind==SiteKind.Stump;
                    var item=wood?ItemId.Wood:ItemId.Iron;
                    int amount=p.Pack[item];
                    foreach(var step in Tap(Key.Digit2))yield return step;
                    foreach(var step in AimAt(site.Pos+V.up*.38f))yield return step;
                    Shot(kind+"-before");
                    var model=c.scenery.GetComponentsInChildren<BoxCollider>().FirstOrDefault(t=>
                        t.name==kind.ToString()&&V.Distance(t.transform.position,site.Pos)<.1f);
                    Check(model&&c.level.Target(model).Id==site.Id,"live target "+kind);
                    if(wood)
                    {
                        foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                    }
                    else foreach(var step in Tap(Key.E))yield return step;
                    yield return wait;
                    Shot(kind+"-after");
                    Check(!model&&WorldQuery.FindSite(w,site.Id)==null&&p.Pack[item]>amount,"harvest and collider cleanup "+kind);
                    Check(Farm.CanPlace(w,site.Pos),"vacant tile "+kind);
                    foreach(var step in Tap(Key.Digit4))yield return step;
                    foreach(var step in AimAt(site.Pos))yield return step;
                    foreach(var step in ClickAt(mouse.position.ReadValue()))yield return step;
                    Shot(kind+"-tilled");
                    Check(w.Sites.Any(s=>s.Pos==site.Pos&&s.Kind==SiteKind.Tilled),"till here "+kind);
                }
                Check(w.SupplyReturns.Count==2,"two pending");
                c.Save();
                foreach(var s in w.SupplyReturns)s.Cooldown=.18f;
                yield return wait;yield return wait;
                var fresh=w.Sites.Where(s=>s.Id>high&&FieldSupplies.Resource(s)).ToArray();
                Check(fresh.Length==2&&fresh.All(t=>first.All(s=>t.Pos!=s.Pos)),"relocated pair");
                foreach(var s in fresh)
                {
                    Stand(s.Pos+V.back*2.25f,0,29);
                    yield return wait;
                    Check(c.scenery.GetComponentsInChildren<BoxCollider>().Any(t=>c.level.Target(t).Id==s.Id),"new collider");
                    Shot(s.Kind+"-new");
                }
                c.End(false);yield return null;
            }
        }
    }
}
#endif
