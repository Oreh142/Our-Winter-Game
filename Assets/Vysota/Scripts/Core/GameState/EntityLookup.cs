namespace Vysota
{
    internal static partial class EntityLookup
    {
        public static T Find<T>(WorldState world, ulong key) where T : class
        {
            if (world == null || key == 0) return null;
            // Garage slots are persistent even when their driver disconnects.
            if (typeof(T) == typeof(ParkedCar))
                return key <= (ulong)world.Cars.Count ? world.Cars[(int)key - 1] as T : null;
            return FindById<T>(world,key);
        }
    }
}
