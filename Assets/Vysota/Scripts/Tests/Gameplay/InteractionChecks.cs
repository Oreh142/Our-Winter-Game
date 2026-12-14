using System;
using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    internal static class InteractionChecks
    {
        static void Check(bool condition,string error)
        {
            if(!condition)throw new InvalidOperationException("Interaction: "+error);
        }

        public static void Run()
        {
            var w=Farm.Create(937);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"B");
            var well=FarmObject.Nearest<Well>(w,WorldQuery.Well);
            p.Pos=q.Pos=well.Place(w).Frame.Pos;
            p.HoldItem(ItemId.WateringCan);q.HoldItem(ItemId.WateringCan);
            var use=Requests.Interact(well.Id,1,Well.Use,0);
            void Reject(IServerCall call)
            {
                var before=Wire.Encode(w);
                Check(!FarmCommands.Preview(w,p.Id,call),"unexpected preview "+call);
                FarmCommands.Apply(w,p.Id,call);
                Check(before.SequenceEqual(Wire.Encode(w)),"rejection mutated world "+call);
            }
            Reject(Requests.Interact(well.Id,9,Well.Use,0));
            Reject(Requests.Interact(well.Id,1,Well.Use,1));
            w.Visibility=(_,_,_,_,_)=>false;
            Reject(use);
            w.Visibility=null;
            FarmCommands.Apply(w,p.Id,use);
            var stale=FarmObject.Input(p,Well.Turn,90);
            var cancel=FarmObject.Input(p);
            var previous=PosePacket.From(p);
            Check(!FarmCommands.Preview(w,q.Id,use),"competing user");
            FarmCommands.Apply(w,p.Id,cancel);
            FarmCommands.Apply(w,p.Id,use);
            Check(!PosePacket.From(p).Equals(previous),"same slot after re-entry");
            Reject(stale);
            Reject(cancel);
            FarmCommands.Apply(w,p.Id,FarmObject.Input(p,Well.Turn,90));
            Check(p.Depth==90,"current crank");
            Farm.Leave(w,p.Id);
            Check(FarmCommands.Preview(w,q.Id,use),"released on disconnect");
            FarmCommands.Apply(w,q.Id,use);
            q.Hp=0;
            Farm.Tick(w,.05f);
            Check(q.Activity==0&&WellWinch.AtWell(w,well.Id)==null,"released on death");

            var bad=FarmLayout.Standard();
            bad.Objects[0].Bindings.Add(InteractionBinding.At(Well.Use));
            try { bad.Validate();throw new Exception("duplicate action"); }
            catch(InvalidOperationException) {}
            var overlapping=FarmLayout.Standard();
            overlapping.Objects.Add(Well.Place(FarmAnchor.At(Vector3.zero)));
            try { Farm.Create(1,layout:overlapping);throw new Exception("occupied starter plot"); }
            catch(InvalidOperationException) {}
        }

        public static IServerCall Seat(WorldState w,Worker worker,int seat)
        {
            if(seat==0)return FarmObject.Input(worker);
            int index=(seat-1)/2;
            var benches=w.Layout.Slots<Bench>();
            int slot=(seat-1)%2+1;
            return Requests.Interact(index>=benches.Count?0:w.Objects[benches[index]].Id,slot,Bench.Sit,slot);
        }

        public static IServerCall Grab(WorldState w,int slot) =>
            Requests.Interact(w.DispatchDepot,slot+1,RailwayStation.Grab,slot);
    }
}
