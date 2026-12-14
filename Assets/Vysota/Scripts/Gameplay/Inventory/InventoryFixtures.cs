#if UNITY_EDITOR || VYSOTA_QA
using System;

namespace Vysota
{
    public static class InventoryFixtures
    {
        public static void HoldItem(this Worker player, ItemId item)
        {
            var bag=player.Pack;
            int index=bag.Find(item);
            if(index<0)throw new InvalidOperationException("Missing item "+item);
            var cmd=PackInventory.QuickSelect(bag,index);
            bool ok=cmd.Invoke(new RpcContext(null,player,false,default)).Allowed;
            if(!ok||bag.Held.Id!=item)throw new InvalidOperationException("Failed to equip "+item);
        }

        public static void SetStock(this IInventory bag, ItemId item, int count)
        {
            int delta = count - bag[item];
            if (delta > 0 && !bag.TryAdd(item,delta) || delta < 0 && !bag.TryRemove(item,-delta))
                throw new InvalidOperationException("Inventory setup failed for " + item);
        }
        public static void SetCrops(this IInventory bag, int rye, int beet, int moon)
        {
            bag.SetStock(ItemId.Rye,rye);
            bag.SetStock(ItemId.Beet,beet);
            bag.SetStock(ItemId.Moon,moon);
        }
    }
}
#endif
