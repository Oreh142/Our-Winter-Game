using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        public static void Vibe()
        {
            var w=Farm.Create(161);
            var p=Farm.Join(w,1,"Host","home");
            for(int i=-1;i<=CrewEmotes.Count+1;i++)
            {
                var request=Requests.PerformEmote(i);
                var before=Wire.Encode(w);
                bool valid=i>=0&&i<=CrewEmotes.Count;
                Check(FarmCommands.Preview(w,p.Id,request)==valid&&before.SequenceEqual(Wire.Encode(w)),"preview emote "+i);
                FarmCommands.Apply(w,p.Id,request);
                if(!valid){Check(before.SequenceEqual(Wire.Encode(w)),"refused emote");continue;}
                Check(p.Emote==i&&p.EmoteTime==0,"emote applied "+i);
                p.Pos+=Vector3.right*.5f;
                Farm.Tick(w,.2f);
                Check(p.Emote==(i>4?0:i),"footwork "+i);
            }
            FarmCommands.Apply(w,p.Id,Requests.PerformEmote(5));
            Farm.Tick(w,1);
            Check(p.Emote==5&&p.EmoteTime>.9f,"dance holds");
            Farm.Tick(w,GameRules.Current.World.DanceSeconds);
            Check(p.Emote==0,"dance timeout");
            FarmCommands.Apply(w,p.Id,Requests.PerformEmote(3));
            p.Enter(1,1,1,Access.Tractor);
            Check(p.Emote==0&&!FarmCommands.Preview(w,p.Id,Requests.PerformEmote(6)),"seat interrupts");
            p.Exit();
            var rules=GameRules.Current.World;
            w.CapyClock=rules.CapyFirst-.25f;
            Farm.Tick(w,.2f);
            Check(!CapyVisits.Visiting(w),"wait for guests");
            Farm.Tick(w,.6f);
            Check(CapyVisits.Visiting(w)&&Meadow.ClearGround(w,w.CapySpot),"safe landing");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(copy.CapyClock==w.CapyClock&&copy.CapySpot==w.CapySpot,"visitors in snapshot");
            var path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),System.Guid.NewGuid()+".vys");
            try
            {
                Act(w,p,Requests.PerformEmote(3));
                FarmSave.Save(w,path);
                var saved=FarmSave.Load(path);
                Check(saved.CapySpot==w.CapySpot&&saved.CapyClock==w.CapyClock,"visit in save");
                CrewActions.ResetCrew(saved);
                Check(saved.Workers.All(q=>q.Emote==0)&&CapyVisits.Visiting(saved),"restore visit, reset pose");
            }
            finally{System.IO.File.Delete(path);}
            Farm.Tick(w,CapyVisits.Length);
            Check(!CapyVisits.Visiting(w),"fly away");
            Farm.Tick(w,rules.CapyFirst-w.CapyClock+.5f);
            Check(CapyVisits.Visiting(w),"next visit");
        }
    }
}
