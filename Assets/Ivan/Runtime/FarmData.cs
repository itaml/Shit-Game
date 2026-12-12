using System;
using UnityEngine;

namespace Ivan.Recovery
{
    public enum Item
    {
        Alien,
        Chunk,
        Bag,
        Cow,
        Barrow,
        Cart,
        Television,
        Safe,
        Cell,
        Module,
        Engine,
        Shovel,
        Vacuum,
        Drill,
        Gravity,
        Hand
    }
    [Serializable]
    public class Tuning
    {
        public float voxel = .2f, shovelRadius = .62f, vacuumRadius = .44f, drillRadius = 1.05f,
                     gravityRadius = 1.35f;
        public float shovelDelay = .62f, vacuumDelay = .15f, drillDelay = .34f, gravityDelay = 1;
        public float vacuumCapacity = 12, suction = 85, grabForce = 155, gravityForce = 1300;
        public float hopperCapacity = 24, processingRate = .8f, bagVolume = 3, clearanceRequired = .65f;
        public float rawPerCubicMeter = 1, compressedYield = 2, fossilYield = 3;
        public int televisionPrice = 65, safePrice = 190;
        public int bagPrice = 12, chunkLimit = 44, meshWorkers = 6, colliderBudget = 4, outputLimit = 4;
        public int[] prices = { 100, 250, 400, 600, 800, 1200, 2000 };
    }
    [Serializable]
    public class Command
    {
        public float x, z, yaw, pitch, rotate;
        public bool run, crouch, dig, grab, jump, toss, use;
        public int tool, shop = -1;
    }
    [Serializable]
    public class BodyState
    {
        public int id, kind, owner, tool, stains, splatCount;
        public Vector3 pos;
        public Quaternion rot;
        public float amount, tank, pitch;
        public bool buried, crouch, grazing;
    }
    [Serializable]
    public class Frame
    {
        public BodyState[] bodies;
        public bool outputBlocked;
        public int money, upgrades, bagsSold, tagged, parts, seq, phase, players;
        public double hopper, production;
        public float clearance, launch, ops;
        public long hash;
        public string notice;
    }
    [Serializable]
    public class Replay
    {
        public Cut[] cuts;
    }
    public sealed class FarmBody : MonoBehaviour
    {
        public BodyState data;
        public Rigidbody rb;
        public Command command = new();
        public FarmBody holding;
        public Transform cowHead;
        public float cooldown, lastInput, stunned, holdRange;
        public bool grabDown;
        public float armedUntil;
        public Action<FarmBody, FarmBody, Vector3> onSplat;
        public Transform figure;
        public GameObject[] blotches;
        public int shownStains;
        public float flinch;
        void OnCollisionEnter(Collision hit)
        {
            if (armedUntil <= Time.time || onSplat == null)
                return;
            var target = hit.rigidbody ? hit.rigidbody.GetComponent<FarmBody>() : null;
            if (target && target.data.kind == (int)Item.Hand)
            {
                armedUntil = 0;
                onSplat(this, target, hit.GetContact(0).point);
            }
        }
        void LateUpdate()
        {
            if (!figure)
                return;
            flinch = Mathf.MoveTowards(flinch, 0, Time.deltaTime * 2.7f);
            figure.localRotation =
                Quaternion.Euler(-18 * flinch, 0, 2 * Mathf.Sin(Time.time * 1.7f + data.id));
        }
    }
}
