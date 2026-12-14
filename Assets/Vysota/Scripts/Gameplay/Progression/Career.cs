using System;

namespace Vysota
{
    [Serializable]
    public sealed class Career
    {
        public int XP, Level, Contracts, FreightCredit;
        public int[] Skills=new int[5], Ledgers=new int[5], Orders=new int[5], Completed=new int[5];
    }
}
