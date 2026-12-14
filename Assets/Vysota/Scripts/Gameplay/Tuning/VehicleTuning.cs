namespace Vysota
{
    public static class VehicleTuning
    {
        public static string Tune(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0)return "Дождитесь возвращения";
            if(cmd.Target<1||cmd.Target>w.Cars.Count)return "Машина не найдена";
            int id=cmd.Count,group=id>>3,choice=id&7;
            if(cmd.Action!=Verb.Tune||!CarParts.Valid(id))return "Деталь не найдена";
            var car=w.Cars[cmd.Target-1];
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
            return "Машина №"+cmd.Target+"   •   "+part.Name;
        }
    }
}
