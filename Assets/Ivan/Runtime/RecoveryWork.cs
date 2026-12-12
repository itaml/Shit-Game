using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ivan.Recovery
{
    public sealed partial class RecoveryGame
    {
        static readonly string[] Goods = { "Wheelbarrow",     "Vacuum gun", "Processor upgrade",
                                           "Heavy drill",     "Motor cart", "Gravity gun repair",
                                           "Extraction winch" };
        static readonly string[] ToolNames = { "Shovel", "Vacuum", "Heavy drill", "Gravity gun" };
        readonly Vector3[] vents = { new(-3, 2, -11), new(4, 4, -7), new(-5, -6, 4) };
        readonly float[] ventTimes = { -1, -1, -1 };
        static readonly Vector3[] Axes = { Vector3.right, Vector3.left,    Vector3.up,
                                           Vector3.down,  Vector3.forward, Vector3.back };
        readonly Collider[] hits = new Collider[96];
        FarmBody cow;
        float auditAt, cowAt, dungAt;
        Vector3 cowTarget;
        bool Owned(int index) => (frame.upgrades & (1 << index)) != 0;
        bool Available(int tool) =>
            tool == 0 || tool == 1 && Owned(1) || tool == 2 && Owned(3) || tool == 3 && Owned(5);
        void SeedWorld()
        {
            cow = Spawn(Item.Cow, new(8, 1.3f, -19));
            dungAt = Time.time + 70;
            Spawn(Item.Hand, new(-2, .95f, -20));
            Spawn(Item.Hand, new(7, .95f, -16));
            Spawn(Item.Hand, new(-12, .95f, -22));
            for (int i = 0; i < 3; i++)
                Spawn(Item.Chunk, new(-1.5f + i * .65f, .4f, -17.6f), .42f);
            Spawn(Item.Shovel, new(2, .8f, -17));
            Spawn(Item.Television, new(-5, 1.8f, -12), buried: true);
            Spawn(Item.Safe, new(8, -3, -7), buried: true);
            Spawn(Item.Cell, new(3, 2, -10), buried: true);
            Spawn(Item.Module, new(-5, -2.5f, -6), buried: true);
            Spawn(Item.Engine, new(2, -8, 4), buried: true);
        }
        void Splat(FarmBody chunk, FarmBody hand, Vector3 point)
        {
            Vector3 local = hand.transform.InverseTransformPoint(point);
            int side = (Mathf.RoundToInt(Mathf.Atan2(local.x, local.z) * 4 / Mathf.PI) + 8) % 8;
            int row = local.y > .36f ? 8 : 0;
            bool first = hand.data.stains == 0;
            hand.data.stains |= (1 << (row + side)) | (1 << (row + (side + 1) % 8));
            FarmPeople.Dress(hand);
            Emit(point, 0, 0, false);
            hand.data.splatCount++;
            hand.flinch = 1;
            if (first)
            {
                frame.tagged++;
                frame.money += 10;
            }
            Say(first ? $"Field trial  {frame.tagged}/3   +$10" : "Direct hit!");
        }
        void Say(string s)
        {
            frame.notice = s;
            message = s;
            noticeAt = Time.time + 3;
        }
        static bool Near(Vector3 a, Vector3 b, float r) => (a - b).sqrMagnitude < r * r;
        Vector3 Eye(FarmBody b) => b.rb.position + Vector3.up * (b.data.crouch ? .18f : .55f);
        Quaternion Aim(FarmBody b) => Quaternion.Euler(b.data.pitch, b.command.yaw, 0);
        bool Sight(FarmBody b, float range, out RaycastHit hit)
        {
            var dir = Aim(b) * Vector3.forward;
            return Physics.Raycast(Eye(b), dir, out hit, range, Physics.DefaultRaycastLayers,
                                   QueryTriggerInteraction.Ignore);
        }
        void FixedUpdate()
        {
            if (!host || !playing || frame.phase >= 2)
                return;
            foreach (var b in players.Values)
            {
                if (b.data.owner != localId && Time.unscaledTime - b.lastInput > .4f)
                    b.command =
                        new Command { yaw = b.command.yaw, pitch = b.command.pitch, tool = b.data.tool };
                DrivePlayer(b);
            }
            if (cow && Time.time % 12 < 7 && !Near(cow.rb.position, cowTarget, 1))
            {
                Vector3 dir = Vector3.ProjectOnPlane(cowTarget - cow.rb.position, Vector3.up).normalized;
                cow.rb.MoveRotation(Quaternion.RotateTowards(cow.rb.rotation, Quaternion.LookRotation(dir),
                                                             Time.fixedDeltaTime * 75));
                cow.rb.AddForce(dir * 48);
                cow.rb.linearDamping = 1.6f;
            }
        }
        void DrivePlayer(FarmBody b)
        {
            var c = b.command;
            c.yaw = Mathf.Repeat(c.yaw, 360);
            b.data.pitch = Mathf.Clamp(c.pitch, -87, 87);
            b.data.tool = Available(c.tool) ? c.tool : 0;
            b.rb.MoveRotation(Quaternion.Euler(0, c.yaw, 0));
            var capsule = b.GetComponent<CapsuleCollider>();
            if (c.crouch || !Physics.Raycast(b.rb.position + Vector3.up * .5f, Vector3.up, .44f))
            {
                b.data.crouch = c.crouch;
                capsule.height = c.crouch ? 1.12f : 1.78f;
                capsule.center = c.crouch ? Vector3.down * .33f : Vector3.zero;
            }
            Vector3 wish = Quaternion.Euler(0, c.yaw, 0) *
                           Vector3.ClampMagnitude(new Vector3(c.x, 0, c.z), 1) *
                           (b.data.crouch ? 2
                            : c.run       ? 7
                                          : 4.7f);
            Vector3 flat = Vector3.ProjectOnPlane(b.rb.linearVelocity, Vector3.up);
            b.rb.AddForce(Vector3.ClampMagnitude(wish - flat, Time.fixedDeltaTime * 24),
                          ForceMode.VelocityChange);
            if (c.jump && Physics.Raycast(b.rb.position, Vector3.down, .99f))
                b.rb.AddForce(Vector3.up * 5.7f, ForceMode.VelocityChange);
            if (Time.time >= b.stunned)
            {
                Grab(b);
                if (c.dig && Time.time >= b.cooldown)
                    Dig(b);
            }
            if (c.use || c.shop >= 0)
                Interact(b);
            ClearEdges(c);
        }
        FarmBody NearbyAmmo(FarmBody player)
        {
            FarmBody best = null;
            float nearest = 3f;
            foreach (var candidate in bodies.Values)
            {
                if (candidate.data.kind != (int)Item.Chunk)
                    continue;
                Vector3 ray = candidate.rb.position - Eye(player);
                if (ray.magnitude >= nearest)
                    continue;
                bool taken = false;
                foreach (var other in players.Values)
                    if (other.holding == candidate)
                        taken = true;
                if (taken ||
                    !Physics.Raycast(Eye(player), ray.normalized, out var hit, ray.magnitude + .3f) ||
                    hit.rigidbody != candidate.rb)
                    continue;
                best = candidate;
                nearest = ray.magnitude;
            }
            return best;
        }
        void Grab(FarmBody b)
        {
            var c = b.command;
            bool gravity = b.data.tool == 3;
            if (c.grab && !b.grabDown && Sight(b, gravity ? 10 : 4.7f, out var hit))
            {
                var target = hit.rigidbody ? hit.rigidbody.GetComponent<FarmBody>() : null;
                if (target && target != b && target.data.kind != (int)Item.Hand && !target.data.buried)
                {
                    b.holding = target;
                    b.holdRange = Mathf.Clamp(hit.distance, 1.6f, gravity ? 7 : 3.2f);
                }
            }
            b.grabDown = c.grab;
            if (!c.grab)
                b.holding = null;
            if (c.toss && !b.holding)
                b.holding = NearbyAmmo(b);
            if (!b.holding)
                return;
            var held = b.holding;
            var dir = Aim(b) * Vector3.forward;
            if (c.toss)
            {
                if (held.data.kind == (int)Item.Chunk)
                {
                    held.armedUntil = Time.time + 3;
                    float speed = gravity ? 19 : 13;
                    var aimPoint = Eye(b) + dir * 15;
                    if (Sight(b, 20, out var targetHit) && targetHit.rigidbody != held.rb)
                        aimPoint = targetHit.point;
                    Vector3 deltaToAim = aimPoint - held.rb.worldCenterOfMass;
                    float travel = Mathf.Clamp(deltaToAim.magnitude / speed, .08f, 1.25f);
                    Vector3 velocity = deltaToAim.normalized * speed - Physics.gravity * (travel * .5f);
                    held.rb.AddForce(velocity - held.rb.linearVelocity, ForceMode.VelocityChange);
                    held.rb.AddTorque(b.transform.right * 6, ForceMode.VelocityChange);
                }
                else
                    held.rb.AddForce(dir * (gravity ? 140 : 64), ForceMode.Impulse);
                b.holding = null;
                return;
            }
            Vector3 delta = Eye(b) + dir * b.holdRange - held.rb.worldCenterOfMass;
            if (delta.sqrMagnitude > 100)
            {
                b.holding = null;
                return;
            }
            Vector3 force =
                (delta * 30 - (held.rb.linearVelocity - b.rb.linearVelocity) * 6 - Physics.gravity) *
                held.rb.mass;
            held.rb.AddForce(Vector3.ClampMagnitude(force, gravity ? tune.gravityForce : tune.grabForce));
            held.rb.AddTorque(Vector3.up * Mathf.Clamp(c.rotate, -1, 1) * 18);
            if (held.data.kind == (int)Item.Cart)
                held.rb.AddForce(Vector3.ProjectOnPlane(dir, Vector3.up) * c.z * 240);
        }
        float Excavate(Vector3 pos, float radius, int power, out float volume)
        {
            var c = new Cut { seq = history.Count + 1,
                              x = Mathf.RoundToInt(pos.x * 100),
                              y = Mathf.RoundToInt(pos.y * 100),
                              z = Mathf.RoundToInt(pos.z * 100),
                              radius = Mathf.RoundToInt(radius * 100),
                              power = power };
            uint before = pile.Field.Fingerprint;
            float amount = pile.Field.Apply(c, pile.Mark, out volume);
            if (before != pile.Field.Fingerprint)
            {
                history.Add(c);
                recentCuts++;
            }
            return amount;
        }
        void Dig(FarmBody b)
        {
            int tool = b.data.tool;
            var dir = Aim(b) * Vector3.forward;
            b.cooldown = Time.time + (tool switch {
                             1 => tune.vacuumDelay,
                             2 => tune.drillDelay,
                             3 => tune.gravityDelay,
                             _ => tune.shovelDelay
                         });
            if (tool == 1)
            {
                int n = Physics.OverlapSphereNonAlloc(Eye(b) + dir * 2.7f, 2.4f, hits);
                for (int i = 0; i < n; i++)
                    if (hits[i].attachedRigidbody is Rigidbody rb && rb != b.rb && rb.mass <= 12)
                        rb.AddForce((Eye(b) - rb.position).normalized * tune.suction * tune.vacuumDelay,
                                    ForceMode.Impulse);
                if (b.data.tank >= tune.vacuumCapacity - .001f)
                    return;
            }
            float reach = tool == 3 ? 8 : 4.6f;
            bool direct = Sight(b, reach, out var hit);
            if (!direct || !hit.collider.GetComponentInParent<PileSurface>())
            {
                // A glancing shovel swing can catch a thin spike alongside the ray.
                if (!Physics.SphereCast(Eye(b), .23f, dir, out var edge, direct ? hit.distance : reach) ||
                    !edge.collider.GetComponentInParent<PileSurface>())
                    return;
                hit = edge;
            }
            float r = tool switch {
                1 => tune.vacuumRadius,
                2 => tune.drillRadius,
                3 => tune.gravityRadius,
                _ => tune.shovelRadius
            };
            var p = hit.point + dir * .09f;
            float amount = Excavate(p, r, tool == 2 ? 2 : tool == 3 ? 3 : 1, out float volume);
            if (amount <= .00001f)
            {
                Say("Hard seam • try the drill");
                return;
            }
            if (tool == 1)
            {
                float stored = Mathf.Min(amount, tune.vacuumCapacity - b.data.tank);
                b.data.tank += stored;
                amount -= stored;
            }
            if (amount > 0)
                Chunk(hit.point + hit.normal * .46f, amount);
            if (tool == 2)
                b.rb.AddForce(-dir * 2.4f, ForceMode.VelocityChange);
            Emit(hit.point, b.data.owner, volume, false);
        }
        static void SizeChunk(FarmBody b)
        {
            b.rb.mass = Mathf.Clamp(1 + b.data.amount, 1, 24);
            b.transform.localScale = Vector3.one * Mathf.Clamp(Mathf.Pow(b.data.amount, 1f / 3), .55f, 2.25f);
        }
        void Chunk(Vector3 pos, float amount)
        {
            FarmBody nearest = null;
            float best = float.MaxValue;
            int count = 0;
            foreach (var b in bodies.Values)
                if (b.data.kind == (int)Item.Chunk)
                {
                    count++;
                    float d = (b.rb.position - pos).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        nearest = b;
                    }
                }
            if (count >= tune.chunkLimit && nearest)
            {
                if (best < 4 || count == 1)
                {
                    nearest.data.amount += amount;
                    SizeChunk(nearest);
                    return;
                }
                // Consolidate the closest existing pair so the new dig still pays out at the tool.
                FarmBody keep = null, recycle = null;
                float closest = float.MaxValue;
                foreach (var first in bodies.Values)
                    if (first.data.kind == (int)Item.Chunk)
                        foreach (var second in bodies.Values)
                            if (second.data.kind == (int)Item.Chunk && second.data.id > first.data.id)
                            {
                                float separation = (first.rb.position - second.rb.position).sqrMagnitude;
                                if (separation < closest)
                                {
                                    closest = separation;
                                    keep = first;
                                    recycle = second;
                                }
                            }
                keep.data.amount += recycle.data.amount;
                SizeChunk(keep);
                Remove(recycle);
            }
            Spawn(Item.Chunk, pos, amount);
        }
        void Interact(FarmBody b)
        {
            var p = b.rb.position;
            if (b.command.shop >= 0)
            {
                int i = b.command.shop;
                if (i >= Goods.Length || !Near(p, Shop, 4) || Owned(i))
                    return;
                if (i == 5 && (frame.parts & 2) == 0)
                {
                    Say("Deliver the gravity module to the saucer first");
                    return;
                }
                if (frame.money < tune.prices[i])
                {
                    Say("Insufficient team funds");
                    return;
                }
                frame.money -= tune.prices[i];
                frame.upgrades |= 1 << i;
                Item? equipment = i switch {
                    0 => Item.Barrow,
                    1 => Item.Vacuum,
                    3 => Item.Drill,
                    4 => Item.Cart,
                    5 => Item.Gravity,
                    _ => (Item?)null
                };
                if (equipment.HasValue)
                    Spawn(equipment.Value, Shop + new Vector3(3, .8f, 1));
                Say("Delivered " + Goods[i]);
                return;
            }
            if (Near(p, Hopper, 3.8f))
            {
                float a = Mathf.Min(b.data.tank, (float)Math.Max(0, Capacity - frame.hopper));
                b.data.tank -= a;
                frame.hopper += a;
                Say(a > 0 ? $"Emptied {a:F1} raw units" : "Drop raw chunks into the hopper");
                return;
            }
            if (Near(p, SurfaceGate, 2.7f) || Near(p, DeepGate, 2.7f))
            {
                Vector3 to = p.y < -4 ? SurfaceGate : DeepGate;
                b.rb.position = to + Vector3.up * 1.1f;
                b.rb.linearVelocity = Vector3.zero;
                if (b.holding)
                {
                    b.holding.rb.position = to + Vector3.up * 1.45f + Vector3.forward;
                    b.holding.rb.linearVelocity = Vector3.zero;
                }
                Say(to.y < 0 ? "Core landing • depth 10 m" : "Surface landing");
                return;
            }
            if (Near(p, Hull, 5))
            {
                if (frame.phase == 0 && frame.parts == 7 && frame.clearance >= tune.clearanceRequired &&
                    Owned(6))
                {
                    frame.phase = 1;
                    Say("Saucer online • bring the cow aboard");
                }
                else if (frame.phase == 1 && Near(cow.rb.position, Hull + Vector3.up, 3.5f))
                {
                    frame.phase = 2;
                    cow.rb.isKinematic = true;
                    Say("Cow secured • launching");
                }
                else
                    Say("Check the recovery manifest");
                return;
            }
            if (Sight(b, 3.4f, out var hit) && hit.rigidbody)
            {
                var item = hit.rigidbody.GetComponent<FarmBody>();
                if (item && item.data.kind >= (int)Item.Shovel && item.data.kind <= (int)Item.Gravity)
                {
                    int tool = item.data.kind - (int)Item.Shovel;
                    if (!Available(tool))
                        return;
                    b.command.tool = b.data.tool = tool;
                    if (b.data.owner == localId)
                        input.tool = tool;
                    else if (peers.TryGetValue(b.data.owner, out var peer))
                        peer.Send("T" + tool);
                    Say("Equipped " + ToolNames[tool]);
                }
            }
        }
        float Capacity => tune.hopperCapacity * (Owned(2) ? 2 : 1);
        static void PoseCow(FarmBody body)
        {
            float drop = body.data.grazing ? .59f + .05f * Mathf.Sin(Time.time * 4) : 0;
            body.cowHead.localPosition = new Vector3(0, .38f - drop, 1);
            body.cowHead.localRotation = Quaternion.Euler(drop * 60, 0, 0);
        }
        void TickWorld()
        {
            if (frame.phase >= 2)
            {
                if (frame.phase == 2)
                {
                    frame.launch = Mathf.MoveTowards(frame.launch, 25, Time.deltaTime * 6);
                    ufo.position = Hull + Vector3.up * frame.launch;
                    cow.transform.position = ufo.position + Vector3.up * 1.7f;
                    if (frame.launch >= 25)
                    {
                        frame.phase = 3;
                        Lock(false);
                    }
                }
                return;
            }
            if (Time.time >= rateAt)
            {
                frame.ops = recentCuts;
                recentCuts = 0;
                rateAt = Time.time + 1;
            }
            cow.data.grazing = Time.time % 12 >= 7;
            PoseCow(cow);
            if (Time.time >= cowAt)
            {
                cowAt = Time.time + 12;
                cowTarget =
                    new Vector3(UnityEngine.Random.Range(-9, 12), 1, UnityEngine.Random.Range(-25, -17));
            }
            if (Time.time > dungAt)
            {
                dungAt = Time.time + 75;
                Chunk(cow.rb.position - cow.transform.forward * 1.5f, .5f);
            }
            if (Time.time >= auditAt)
            {
                auditAt = Time.time + .2f;
                Audit();
            }
            int atOutput = 0;
            foreach (var b in bodies.Values)
                if (b.data.kind == (int)Item.Bag && Near(b.rb.position, Output, 2.2f))
                    atOutput++;
            frame.outputBlocked = atOutput >= tune.outputLimit;
            if (!frame.outputBlocked)
            {
                double processed = Math.Min(
                    frame.hopper, Math.Min(tune.processingRate * (Owned(2) ? 2.5f : 1) * Time.deltaTime,
                                           tune.bagVolume - frame.production));
                frame.hopper -= processed;
                frame.production += processed;
                if (frame.production >= tune.bagVolume - .00001f)
                {
                    Spawn(Item.Bag, Output + new Vector3(UnityEngine.Random.Range(-.65f, .65f), 1, 0),
                          tune.bagVolume);
                    frame.production = 0;
                }
            }
            for (int i = 0; i < vents.Length; i++)
            {
                if (ventTimes[i] == -1 && !pile.Field.Solid(vents[i]))
                {
                    ventTimes[i] = Time.time + .85f;
                    Emit(vents[i], 0, 0, true);
                    Say("Hiss! Methane venting");
                }
                if (ventTimes[i] > 0 && Time.time >= ventTimes[i])
                {
                    ventTimes[i] = -2;
                    float a = Excavate(vents[i], 1.7f, 3, out _);
                    if (a > 0)
                        Chunk(vents[i], a);
                    foreach (var b in bodies.Values)
                        if (!b.data.buried && Near(b.rb.position, vents[i], 6))
                        {
                            b.rb.AddExplosionForce(b.rb.mass * 11, vents[i], 6, 1, ForceMode.Impulse);
                            b.stunned = Time.time + .7f;
                        }
                    Emit(vents[i], 0, 0, true);
                }
            }
        }
        readonly List<FarmBody> auditBodies = new();
        void Audit()
        {
            int clear = 0;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                if (!pile.Field.Solid(
                        Hull + new Vector3(Mathf.Cos(a) * 3.2f, i % 2 == 0 ? 0 : 1, Mathf.Sin(a) * 3.2f)))
                    clear++;
            }
            frame.clearance = clear / 24f;
            auditBodies.Clear();
            auditBodies.AddRange(bodies.Values);
            foreach (var b in auditBodies)
            {
                Vector3 p = b.rb.position;
                var kind = (Item)b.data.kind;
                if (p.y < -14 || Mathf.Abs(p.x) > 38 || Mathf.Abs(p.z) > 38)
                {
                    b.rb.position = new(2, 2, -19);
                    if (!b.rb.isKinematic)
                        b.rb.linearVelocity = Vector3.zero;
                    continue;
                }
                if (b.data.buried)
                {
                    int open = 0;
                    foreach (var dir in Axes)
                        if (!pile.Field.Solid(p + dir * .48f))
                            open++;
                    if (open >= 4 && !pile.Field.Solid(p))
                    {
                        b.data.buried = false;
                        b.rb.isKinematic = false;
                        Say("Unearthed " + kind);
                    }
                    continue;
                }
                if (kind == Item.Chunk && Mathf.Abs(p.x - Hopper.x) < 1.2f &&
                    Mathf.Abs(p.z - Hopper.z) < 1.2f && p.y > Hopper.y - .1f && p.y < Hopper.y + .95f)
                {
                    float a = Mathf.Min(b.data.amount, (float)Math.Max(0, Capacity - frame.hopper));
                    frame.hopper += a;
                    b.data.amount -= a;
                    if (b.data.amount <= .00001f)
                        Remove(b);
                    else if (a > 0)
                        SizeChunk(b);
                }
                if ((kind == Item.Bag || kind == Item.Safe || kind == Item.Television) &&
                    Mathf.Abs(p.x - Sale.x) < 2 && Mathf.Abs(p.z - Sale.z) < 2 && p.y < 2)
                {
                    int sale = kind == Item.Bag    ? tune.bagPrice
                               : kind == Item.Safe ? tune.safePrice
                                                   : tune.televisionPrice;
                    frame.money += sale;
                    if (kind == Item.Bag && ++frame.bagsSold == 3)
                        frame.money += 25;
                    Say(frame.bagsSold == 3 && kind == Item.Bag ? "Contract filled  +$25  •  scanner online"
                                                                : $"Farmer bought {kind}  +${sale}");
                    Remove(b);
                }
                if (kind >= Item.Cell && kind <= Item.Engine && Near(p, Hull, 3.9f))
                {
                    frame.parts |= 1 << (kind - Item.Cell);
                    frame.money += 90;
                    Say("Installed " + kind + "   +$90 recovery grant");
                    Remove(b);
                }
            }
        }
    }
}
