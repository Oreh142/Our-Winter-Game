using UnityEngine;

namespace Vysota
{
    // Scene references survive returning to the title. Session objects live under FarmClient.scenery.
    [DisallowMultipleComponent]
    public sealed class FarmScenery : MonoBehaviour
    {
        [Header("Дом и станция")]
        public Collider Well, Depot, LookoutBench, StationBench;
        public Transform Crank, Cord, Pail, Water, Sails;
        [Header("Загоны и стоянка")]
        public Transform SparkYard, WhaleYard, SparkLamp, WhaleLamp;
        public Transform[] Parking;
        [Header("Подвижной состав")]
        public Transform Train, Fan, Beacon, Warning, Siren;
        public Transform[] Smoke;
        [Header("Небо")]
        public Transform Bus;
        public Transform[] Balloons;
        [Header("Лес")]
        public Transform Grove;
        public MeshFilter[] Birches, Spruces;
        public MeshFilter Cut, SproutOK, SproutBlocked;
        [Header("Строительство")]
        public MeshFilter PenLamp, SparkPen, WhalePen, PenOK, PenBlocked;

        public System.Collections.Generic.IEnumerable<Vector3> TreePositions()
        {
            foreach(Transform tree in Grove)
                if(tree.gameObject.activeSelf)yield return tree.position;
        }
    }
}
