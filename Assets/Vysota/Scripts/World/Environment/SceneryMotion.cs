namespace Vysota
{
    public abstract class SceneryMotion : SceneryPart
    {
        public abstract void Sample(float seconds);
        internal override void Tick(WorldState world,float seconds,float dt,bool host) => Sample(seconds);
    }
}
