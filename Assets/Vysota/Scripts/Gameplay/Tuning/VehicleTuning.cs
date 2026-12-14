namespace Vysota
{
    public static class VehicleTuning
    {
        public static string Tune(WorldState w,Worker p,int slot,int group,int choice,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0)return "Дождитесь возвращения";
            if(slot<1||slot>w.Cars.Count)return "Машина не найдена";
            if((uint)group>=8||(uint)choice>=8)return "Деталь не найдена";
            int id=group*8+choice;
            if(!CarParts.Valid(id))return "Деталь не найдена";
            var car=w.Cars[slot-1];
            var style=car.Style??new CarStyle();
            if(style.Current(group)==choice)return "Уже установлено";
            var part=CarParts.Menu[group][choice];
            int cost=style.Owns(id)?0:part.Price;
            if(cost>w.Money)return "Не хватает "+(cost-w.Money)+" руб.";
            ok=true;
            if(!act)return cost==0?"Установить":"Купить за "+cost+" руб.";
            w.Money-=cost;
            if(choice!=0)style.Collection|=1UL<<id;
            style.Installed=style.TryOn(id);
            car.Style=style;
            return "Машина №"+slot+"   •   "+part.Name;
        }

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult Tune(RpcContext ctx, int slot, int group, int choice)
        {
            string message = Tune(ctx.World, ctx.Player, slot, group, choice, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
