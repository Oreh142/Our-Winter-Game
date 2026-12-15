#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using VContainer;
using Vysota.Net;

namespace Vysota
{
    // Review build only. Run two processes with -reviewRpc host|guest 127.0.0.1:port.
    public sealed partial class FarmGame
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ReviewRpc()
        {
            var args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"-reviewRpc");
            if (index<0 || index+2>=args.Length) return;
            var game=FindAnyObjectByType<FarmGame>();
            bool host=args[index+1]=="host";
            game.StartCoroutine(game.RunReview("RPC",host ? game.HostReview(args[index+2]) : game.client.GuestReview(args[index+2])));
        }

        IEnumerator RunReview(string label,IEnumerator scenario,float timeout=80)
        {
            float deadline=Time.realtimeSinceStartup+timeout;
            while (true)
            {
                try
                {
                    if (Time.realtimeSinceStartup>deadline) throw new TimeoutException(label+" review");
                    if (!scenario.MoveNext()) break;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    if(client.Play!=null)client.End(false);
                    Application.Quit(1);
                    yield break;
                }
                yield return scenario.Current;
            }
            Debug.Log(label+" REVIEW PASS");
            Application.Quit();
        }

        IEnumerator HostReview(string address)
        {
            using var scope=Session.Build(Mode.Socket,client.Identity);
            var server=scope.Resolve<Session>();
            server.Start(true,address,client.CreateFarm(941));
            Debug.Log("RPC REVIEW LISTENING");
            bool watered=false, atWell=false, cancelled=false;
            while (true)
            {
                // Deliberately pump in bursts while the other process keeps rendering.
                server.Tick(.08f);
                if (server.Failure!=null) throw new Exception(server.Failure);
                if (server.World.Workers.Count>1)
                {
                    var guest=server.World.Workers[1];
                    watered |= WorldQuery.Nearest(server.World,SiteKind.Plot,Vector3.zero)?.Watered==true && guest.Water==WorldQuery.WaterCapacity-1;
                    atWell |= watered && guest.WellId!=0;
                    cancelled |= atWell && guest.WellId==0;
                }
                else if (cancelled && server.World.Absent.Count==1) break;
                yield return new WaitForSecondsRealtime(.08f);
            }
            Debug.Log("RPC host observed watering, well cancellation, guest cleanup");
        }
    }

    public sealed partial class FarmClient
    {
        internal IEnumerator GuestReview(string address)
        {
            Mode=Mode.Socket;
            root=Session.Build(Mode,Identity);
            session=root.Resolve<Session>();
            session.Feedback=text=>ui.Toast(text);
            session.Start(false,address,profile:Guid.NewGuid().ToString("N"));
            ui.Wait();
            while(loaded==null||session.Me.OnBus) yield return null;
            session.Me.Pos=Vector3.back*2;
            Teleport(session.Me);
            Select(Tool.Hoe);
            while(session.Me.Pack.Held.Id!=ItemId.Hoe)yield return null;
            Perform(Requests.Use(0,Tool.Hoe,Vector3.zero));
            while(WorldQuery.Nearest(session.World,SiteKind.Tilled,Vector3.zero)==null)yield return null;
            var soil=WorldQuery.Nearest(session.World,SiteKind.Tilled,Vector3.zero);
            Select(Tool.Rye);
            while(session.Me.Pack.Held.Id!=ItemId.RyeSeed)yield return null;
            Perform(Requests.Use(soil.Id,Tool.Rye,soil.Pos));
            while(WorldQuery.Nearest(session.World,SiteKind.Plot,Vector3.zero)==null)yield return null;
            Select(Tool.WateringCan);
            while(session.Me.Pack.Held.Id!=ItemId.WateringCan) yield return null;
            var bed=WorldQuery.Nearest(session.World,SiteKind.Plot,Vector3.zero);
            session.Me.Pos=bed.Pos-Vector3.forward*2;
            Teleport(session.Me);
            var water=Requests.Use(bed.Id,Tool.WateringCan,bed.Pos);
            var check=FarmCommands.Evaluate(session.World,session.LocalId,water);
            if(!check.Allowed || !check.Hint.Contains(Loc.Get("Pack.Water"))) throw new Exception("Water preview: "+check.Hint);
            Perform(water);
            if(!art.Pouring || swing<=0) throw new Exception("Water animation did not start");
            while(!WorldQuery.FindSite(session.World,bed.Id).Watered || swing>0) yield return null;
            if(art.Pouring) throw new Exception("Stuck watering animation");
            for(int i=0;i<2;i++)
            {
                var well=FarmObject.Nearest<Well>(session.World,session.Me.Pos);
                session.Me.Pos=well.Place(session.World).Frame.Pos-Vector3.forward*2;
                Teleport(session.Me);
                session.Do(Requests.Interact(well.Id,1,Well.Use,0));
                while(Interactions.Mode is not WellMode) yield return null;
                session.Do(FarmObject.Input(session.Me,Well.Turn,60));
                session.Do(FarmObject.Input(session.Me));
                while(Interactions.Mode is WellMode) yield return null;
            }
            Debug.Log("RPC guest observed hint, animation, watering, repeated well entry and cancellation");
            End(false);
            if(session!=null || loaded!=null) throw new Exception("Review session leaked");
        }
    }
}
#endif
