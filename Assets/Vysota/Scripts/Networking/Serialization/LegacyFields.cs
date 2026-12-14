using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Vysota.Net
{
    // V0C wrote public fields in ordinal order. Missing later fields keep their model initializer.
    internal static class LegacyFields
    {
        public static IEnumerable<FieldInfo> For(Type type)
        {
            string key = type.GetCustomAttribute<ReplicatedEntityAttribute>()?.Key ?? type.Name;
            string names = key switch
            {
                "Beast" => "Aim Hp Hurt Id Intent Kind MaxHp Pos Radius Storm Timer Yaw",
                "CarStyle" => "Collection Installed",
                "Career" => "Completed Contracts FreightCredit Ledgers Level Orders Skills XP",
                "FishPen" => "Id Kind Pos",
                "Hatchery" => "Pens Progress Rank Roe Sparks Whales",
                "LeviathanStorm" => "Active Clock Open Pending Phase Serial Spent",
                "ParkedCar" => "Auto BaseIsland Goal Phase Pos Style Yaw",
                "Site" => "Cooldown Crop Cuts Growth Id Kind Pos Table Tank Watered",
                "TractorState" => "Best Combo ComboTime Links Multiplier Pos Progress Score TowCar Trick Yaw",
                "Worker" => "AttackCd Bite Bumped Car Depth DropSpeed FallTime Fan Flying FullBucket Grace Hook HookedBy Hp HurtCd Id Landed LineTime Name Pack Passenger Pitch Pos Pull RailSeat Reeling Respawn Ride Seat SlideFrom SlideLeft Snag Speaking Struggles Tension Tractor Water WellId Yaw",
                "Workshop" => "Home Rank",
                "WorldState" => "Beasts BossOrder Bosses Career Cars Caught Day Dispatch Incursion Islands Kills Money NextId Notice NoticeId Nursery Orders Phase Seed Sites Tamed Time Tractor Wave Workers Workshop",
                _ => throw new InvalidDataException("Нет старой схемы " + key)
            };
            var fields = Wire.Fields(type).ToDictionary(Wire.Name, StringComparer.Ordinal);
            return names.Split(' ').Select(n => fields[n]);
        }
    }
}
