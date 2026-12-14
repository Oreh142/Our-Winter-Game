#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator TankTest()
        {
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            var w=session.World;var p=session.Me;
            w.Time=68;w.Day=8;
            session.Me.Pack.SetStock(ItemId.Sprinkler,1);
            var at=Vector3.back*1.5f;
            StandAt(Vector3.back*3.9f,0,27);
            Select(Tool.Sprinkler);
            session.Do(new FarmCommand{Tool=Tool.Sprinkler,Point=at});
            var pump=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            if(pump==null){Debug.LogError("QA no pump");Application.Quit(56);yield break;}
            yield return Snap("130-empty",1.2f);
            bool dry=pump.Tank==0&&!w.Sites[2].Watered;
            Select(Tool.WateringCan);
            yield return Tap(Key.E);
            yield return Until(()=>p.Water==0,"transfer water");
            yield return Snap("131-irrigate",.89f);
            yield return Snap("132-idle",1.23f);
            bool ok=dry&&pump.Tank==3&&w.Sites.TrueForAll(s=>s.Kind!=SiteKind.Plot||s.Watered);
            Debug.Log($"QA tank success={ok} empty={dry} tank={pump.Tank} can={p.Water}");
            End(false);Application.Quit(ok?0:57);
        }
    }
}
#endif
