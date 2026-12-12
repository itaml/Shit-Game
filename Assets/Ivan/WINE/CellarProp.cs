using UnityEngine;

namespace SunpressWinery
{
    internal enum PropKind { Basket, Grape, Bottle }

    // Only loose objects run physics. Harvested and pressed fruit remain lightweight meshes.
    public sealed class CellarProp : MonoBehaviour
    {
        internal float attractAfter;
        internal PropKind kind;
        internal Rigidbody mass;
        internal Sunpress cellar;
        internal int grapes=1;
        internal bool loose, thrown;
        internal Vector3 last;
        void FixedUpdate()
        {
            if(loose && cellar) cellar.TrackFlight(this);
            last=transform.position;
        }
        void OnCollisionEnter(Collision hit)
        {
            if(loose && cellar) cellar.Impact(this,hit);
        }
    }
}
