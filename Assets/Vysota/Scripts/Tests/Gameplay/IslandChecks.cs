using System;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class IslandChecks
    {
        static void Require(bool pass,string reason)
        {
            if(!pass)throw new InvalidOperationException("Island: "+reason);
        }

        [UnityEditor.MenuItem("Vysota/Check home island")]
        public static void Run()
        {
            var w=Farm.Create(1978);
            var p=Farm.Join(w,1,"A");
            w.Money=10000;
            var before=Wire.Encode(w);
            V[] retired={new(-81,0,-10.5f),new(81,0,-10.5f),new(-45,0,69),new(45,0,69),new(-40.5f,0,-76.5f),new(40.5f,0,-76.5f)};
            Require(IslandPlots.IslandAt(V.zero)==0&&IslandPlots.IslandAt(V.right*32)==0&&IslandPlots.IslandAt(V.right*IslandPlots.Radius)<0,"rim");
            for(int i=0;i<retired.Length;i++)
            {
                var pos=retired[i];
                Require(IslandPlots.IslandAt(pos)<0&&!Farm.CanPlace(w,pos)&&!CrewActions.FlatGround(w,pos),"sky");
                var cmd=Requests.BuyIsland(i+1);
                Require(!FarmCommands.Preview(w,p.Id,cmd),"retired deed");
                FarmCommands.Apply(w,p.Id,cmd);
                Require(before.SequenceEqual(Wire.Encode(w)),"rejected purchase changed state");
                var pilot=new Worker{Pos=pos+V.down*12};
                pilot.Enter(1,1,1,Access.Flying);
                V velocity=V.up*10;
                FlightSpace.Move(w,pilot,null,ref velocity,1.5f);
                Require(pilot.Pos.y>2.9f,"invisible floor");
            }
            Require(FlightSpace.CameraOutside(V.down*31,V.up).y< -18,"home underside");
        }
    }
}
