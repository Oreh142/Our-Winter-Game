namespace Vysota
{
    public static class VehicleTuning
    {
        public static string Tune(WorldState w,Worker p,int slot,int group,int choice,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0)return Loc.Get("Tuning.WaitReturn");
            bool tractor=slot==CarParts.Tractor;
            if(tractor&&!w.Works.HasTractor)return Loc.Get("TractorShop.First");
            if(tractor&&!Machinery.Servicing(w,p))return Loc.Get("Tuning.Parked");
            if(!tractor&&(slot<1||slot>w.Cars.Count))return Loc.Get("Car.NotFound");
            if((uint)group>=8||(uint)choice>=8)return Loc.Get("Tuning.Missing");
            int id=group*8+choice;
            if(!CarParts.Valid(id))return Loc.Get("Tuning.Missing");
            var style=tractor?w.Works.Livery:w.Cars[slot-1].Style;
            if(style.Current(group)==choice)return Loc.Get("Tuning.AlreadyInstalled");
            var part=CarParts.Menu[group][choice];
            int cost=style.Owns(id)?0:part.Price;
            if(cost>w.Money)return Loc.Get("Tuning.Short")+(cost-w.Money)+Loc.Get("Units.Rubles");
            ok=true;
            if(!act)return cost==0?Loc.Get("Pack.Place"):Loc.Get("Tuning.Buy")+cost+Loc.Get("Units.Rubles");
            w.Money-=cost;
            if(choice!=0)style.Collection|=1UL<<id;
            style.Installed=style.TryOn(id);
            if(tractor)return Loc.Get("Hud.Tractor")+CarParts.Label(id,true);
            return Loc.Get("Car.Number")+slot+"    "+part.Name;
        }

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult Tune(RpcContext ctx, int slot, int group, int choice)
        {
            string message = Tune(ctx.World, ctx.Player, slot, group, choice, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
