using System;

namespace Vysota
{
    [Serializable]
    public struct TrickReward
    {
        public int Id;
        public string Label;
        public int Points, Progress;
    }
}
