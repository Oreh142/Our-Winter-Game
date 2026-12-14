using System;

namespace Vysota
{
    // One bit per purchased part and one three-bit selector per fitting.
    // IDs are saved and sent over the wire. Append options within a group,
    // never reorder the existing ones. Option zero is always free to restore.
    [Serializable]
    public sealed class CarStyle
    {
        public ulong Collection;
        public uint Installed;
        public bool Owns(int id)=>CarParts.Valid(id)&&((id&7)==0||(Collection&(1UL<<id))!=0);
        public int Current(int group)=>CarParts.Choice(Installed,group);
        public uint TryOn(int id)
        {
            if(!CarParts.Valid(id))return Installed;
            int shift=3*(id>>3);
            return Installed&~(7u<<shift)|(uint)(id&7)<<shift;
        }
    }

    public static class CarParts
    {
        public const int Paint=0,Roof=1,Trim=2,Neon=3,Spoiler=4,Lights=5,Rims=6,Decal=7;
        public static readonly string[] Types={"Покраска","Крыша","Обвес","Неон","Спойлер","Фары","Диски","Полосы"};
        public static FittingRules Menu => GameRules.Current.Fittings;
        public static bool Valid(int id)=>(uint)id<64 && (id&7)<Menu[id>>3].Count;
        public static int Choice(uint bits,int group)
        {
            int value=(int)(bits>>(group*3))&7;
            return value<Menu[group].Count?value:0;
        }
        public static FarmCommand Command(int slot,int group,int choice)=>
            new(){Action=Verb.Tune,Target=slot,Count=(byte)(group*8+choice)};
    }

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
