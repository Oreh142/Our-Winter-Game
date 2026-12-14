using UnityEngine;

namespace Vysota
{
    public sealed class PenGroupView : SceneryPart
    {
        public MeshFilter PenLamp,SparkPen,WhalePen,PenOK,PenBlocked;
        internal FishPens Pens { get; private set; }
        internal override void Collect(FarmLayout layout)
        {
            Require(PenLamp,nameof(PenLamp));
            Require(SparkPen,nameof(SparkPen));
            Require(WhalePen,nameof(WhalePen));
            Require(PenOK,nameof(PenOK));
            Require(PenBlocked,nameof(PenBlocked));
        }
        internal override void Bind(FarmLevel level,WorldState world) => Pens=new FishPens(this,level);
        internal override void Tick(WorldState w,float seconds,float dt,bool host) => Pens.Tick(w,dt);
        internal override void Dispose()
        {
            Pens?.Dispose();
            Pens=null;
        }
    }
}
