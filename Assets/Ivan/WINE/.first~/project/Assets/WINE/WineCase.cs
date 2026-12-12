using UnityEngine;
namespace SunpressWinery
{
    // Bottle slots have no individual colliders. Only a loose case needs a physics body.
    public sealed class WineCase : MonoBehaviour
    {
        internal readonly Transform[] slots=new Transform[6];
        internal int count;
        internal Transform sealedLoad;
        internal Rigidbody mass;
        internal BoxCollider shape;
        internal WinePallet pallet;
        internal WineCase below;
        internal bool atBench;
    }
}
