using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Ivan.Recovery
{
    // Compiled into the verification player only.
    public sealed partial class RecoveryGame
    {
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("-farmVisual"))
            {
                Port = 49785;
                portText = "49785";
                while (!initialReady)
                    yield return null;
                Host();
                Require(host, "Windowed host");
                yield return new WaitForSecondsRealtime(1.0f);
                var b = players[1];
                b.rb.position = new Vector3(1, 1, -23);
                yield return new WaitForSecondsRealtime(.5f);
                float start = Time.realtimeSinceStartup;
                for (int n = 0; n < 150; n++)
                    yield return null;
                Debug.Log(
                    $"CHECK rendered farm: mean frame {(Time.realtimeSinceStartup-start)*1000/150:F2} ms at {Screen.width}x{Screen.height}");
                string path = args[Array.IndexOf(args, "-farmVisual") + 1];
                ScreenCapture.CaptureScreenshot(path);
                yield return new WaitForSecondsRealtime(1);
                Application.Quit();
                yield break;
            }
            if (!args.Contains("-farmSmoke"))
                yield break;
            Port = 49783;
            portText = Port.ToString();
            bool asHost = args.Contains("-farmHost");
            float deadline = Time.realtimeSinceStartup + 160;
            while (!initialReady)
                yield return null;
            Debug.Log(
                $"CHECK surface ready: chunks={pile.Chunks} volume={pile.Field.Volume:F2} mesh={pile.MeshMs:F3}ms");
            if (asHost)
            {
                Host();
                Require(host, "Listening: " + status);
                var b = players[1];
                var before = pile.Field.Volume;
                Dig(b);
                Require(pile.Field.Volume < before && history.Count == 1,
                        "Shovel strike at spawn produces a cut");
                var chunk = bodies.Values.Last(o => o.data.kind == (int)Item.Chunk);
                Require(chunk.data.amount > 0, "Physical excavation yield");
                var repeat = history[0];
                Require(pile.Field.Apply(repeat, pile.Mark, out _) == 0,
                        "Repeat cut produces zero resources");
                chunk.rb.position = Hopper + Vector3.up * .45f;
                Audit();
                Require(frame.hopper > 0, "Physical hopper deposit");
                float remainder = tune.bagVolume - (float)frame.hopper;
                Chunk(Hopper + Vector3.up * .45f, remainder);
                Audit();
                Require(frame.hopper >= tune.bagVolume - .00001, "Full batch in hopper: " + frame.hopper);
                float bagDeadline = Time.realtimeSinceStartup + 12;
                while (!bodies.Values.Any(o => o.data.kind == (int)Item.Bag) &&
                       Time.realtimeSinceStartup < bagDeadline)
                    yield return null;
                Require(bodies.Values.Any(o => o.data.kind == (int)Item.Bag),
                        "Bag emitted: " + frame.production);
                bodies.Values.First(o => o.data.kind == (int)Item.Bag).rb.position = Sale + Vector3.up * .7f;
                Audit();
                Require(frame.money == tune.bagPrice, "Bag production and physical sale");
                var hand = bodies.Values.First(o => o.data.kind == (int)Item.Hand);
                b.rb.position = hand.rb.position + Vector3.back * 3;
                var ammo = Spawn(Item.Chunk, b.rb.position + new Vector3(.65f, -.5f, .65f), .5f);
                b.command.yaw = 0;
                b.data.pitch = 11;
                b.command.toss = true;
                Physics.SyncTransforms();
                Grab(b);
                ClearEdges(b.command);
                Require(ammo.armedUntil > Time.time, "Quick throw selects nearby ammo");
                float impactDeadline = Time.realtimeSinceStartup + 2;
                while (frame.tagged == 0 && Time.realtimeSinceStartup < impactDeadline)
                    yield return null;
                Require(frame.tagged == 1 && hand.data.stains != 0, "Thrown chunk splashes a farmhand");
                Require(ammo.data.amount == .5f, "Mud trial preserves resources");
                b.rb.position = SurfaceGate + Vector3.up;
                Interact(b);
                Require(b.rb.position.y < -8, "Cargo descent");
                Interact(b);
                Require(b.rb.position.y > 0, "Cargo return");
                var speck = new Vector3(-8, -4, 2);
                for (int n = 0; n < Axes.Length; n++)
                    Excavate(speck + Axes[n] * .8f, .64f, 3, out _);
                Require(!pile.Field.Solid(speck), "Detached six-neighbour fleck swept up");
                Debug.Log("CHECK host waiting for late joiners");
                while (players.Count < 4 && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Require(players.Count == 4, "Four independent players joined");
                float wait = Time.realtimeSinceStartup + 6;
                var frameTimes = new System.Collections.Generic.List<float>();
                while (Time.realtimeSinceStartup < wait)
                {
                    yield return null;
                    frameTimes.Add(Time.unscaledDeltaTime * 1000);
                }
                frameTimes.Sort();
                Debug.Log(
                    $"CHECK four-player profile: {SystemInfo.graphicsDeviceName}, {Screen.width}x{Screen.height}, {frameTimes.Count} frames, mean {frameTimes.Average():F2} ms, p95 {frameTimes[(int)(frameTimes.Count*.95f)]:F2} ms");
                Require(history.Count >= 3, "Remote input excavates host terrain");
                var beforeShop = frame.money;
                frame.money += 10000;
                b.rb.position = Shop + Vector3.back * 2;
                for (int i = 0; i < 7; i++)
                {
                    if (i == 5)
                        continue;
                    b.command.shop = i;
                    Interact(b);
                    Require(Owned(i), "Shop purchase " + Goods[i]);
                }
                ClearEdges(b.command);
                b.rb.position = Hopper + Vector3.back * 2;
                b.data.tank = 2;
                double bin = frame.hopper;
                Interact(b);
                Require(frame.hopper >= bin + 1.99f && b.data.tank == 0, "Vacuum emptying");
                // A level bore at standing eye height must have clear collision after rebuilding.
                var entrance = new Vector3(-7, 1.35f, -16);
                for (int i = 0; i < 8; i++)
                    Excavate(entrance + Vector3.forward * i, 1.55f, 3, out _);
                while (pile.Dirty > 0)
                    yield return null;
                Physics.SyncTransforms();
                Require(!Physics.Raycast(entrance, Vector3.forward, 6.8f),
                        "Walkable collision through a cross-chunk bore");
                b.rb.position = new(12, 1, -8);
                b.command.yaw = -90;
                b.command.pitch = 0;
                b.data.tool = 1;
                b.data.tank = 0;
                Physics.SyncTransforms();
                // Aim from outside the eastern flank, clear of collectibles.
                b.rb.position = new(16, 1.2f, 0);
                Dig(b);
                Require(b.data.tank > 0, "Vacuum extracts into its tank");
                b.rb.position = new(-16, 1.2f, 1);
                b.command.yaw = 90;
                b.data.tool = 2;
                Dig(b);
                Require(b.rb.GetAccumulatedForce().x < 0, "Heavy drill recoils");
                var block = Spawn(Item.Safe, new(22, 1, -17));
                b.rb.position = new(22, 1, -20);
                b.command.yaw = 0;
                b.command.pitch = 8;
                b.command.grab = true;
                b.grabDown = false;
                b.data.tool = 3;
                Physics.SyncTransforms();
                Grab(b);
                Require(b.holding == block, "Gravity gun acquires heavy physics object");
                b.command.toss = true;
                Grab(b);
                Require(!b.holding && block.rb.GetAccumulatedForce().z > 0, "Throw preserves momentum");
                b.command.grab = false;
                ClearEdges(b.command);
                Excavate(vents[0], 1.6f, 3, out _);
                TickWorld();
                Require(ventTimes[0] > 0, "Methane warning precedes impulse");
                while (ventTimes[0] > 0)
                    yield return null;
                Require(ventTimes[0] == -2, "Methane pocket fired once");
                var safe = bodies.Values.First(o => o.data.kind == (int)Item.Safe);
                Excavate(safe.rb.position, 2.4f, 3, out _);
                Audit();
                Require(!safe.data.buried, "Discovery releases to physics");
                foreach (var part in bodies.Values
                             .Where(o => o.data.kind >= (int)Item.Cell && o.data.kind <= (int)Item.Engine)
                             .ToArray())
                {
                    Excavate(part.rb.position, 2.5f, 3, out _);
                    Audit();
                    Require(!part.data.buried, "Released component");
                    part.rb.position = Hull;
                    Audit();
                }
                Require(frame.parts == 7, "Components installed");
                b.rb.position = Shop + Vector3.back * 2;
                b.command.shop = 5;
                Interact(b);
                ClearEdges(b.command);
                Require(Owned(5), "Gravity repair unlocked");
                Excavate(Hull, 5, 3, out _);
                Audit();
                Require(frame.clearance >= tune.clearanceRequired, "Hull clearance");
                b.rb.position = Hull + Vector3.back * 3;
                Interact(b);
                Require(frame.phase == 1, "Activate restored UFO");
                cow.rb.position = Hull + Vector3.up;
                Interact(b);
                Require(frame.phase == 2, "Cow aboard");
                while (frame.phase != 3)
                    yield return null;
                Debug.Log(
                    $"CHECK PASS host seq={history.Count} hash={pile.Field.Fingerprint} players={players.Count} sale={beforeShop}");
                yield return new WaitForSecondsRealtime(4);
            }
            else
            {
                Join();
                while ((!playing || !players.ContainsKey(localId) || applied == 0) &&
                       Time.realtimeSinceStartup < deadline)
                    yield return null;
                Require(localId >= 2 && applied > 0, "Late join replayed excavation");
                float until = Time.realtimeSinceStartup + 3;
                while (Time.realtimeSinceStartup < until)
                {
                    server.Send("I" +
                                JsonUtility.ToJson(new Command { dig = true, yaw = 0, pitch = 0, tool = 0 }));
                    yield return new WaitForSecondsRealtime(.06f);
                }
                if (localId == 2)
                {
                    var mutant = new Cut { x = 700, y = 100, z = -320, radius = 120, power = 3 };
                    pile.Field.Apply(mutant, pile.Mark, out _);
                    Debug.Log("CHECK injected terrain divergence");
                }
                while (frame.phase != 3 && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Require(frame.tagged == 1 && bodies.Values.Any(o => o.data.stains != 0),
                        "Late join retains mud splash");
                Require(frame.phase == 3 && frame.parts == 7 && frame.upgrades == 127, "Shared end state");
                while (
                    (backlog.Count > 0 || pile.Field == null || pile.Field.Fingerprint != (uint)frame.hash) &&
                    Time.realtimeSinceStartup < deadline)
                    yield return null;
                Require(applied == frame.seq && pile.Field.Fingerprint == (uint)frame.hash,
                        "Terrain checksum convergence");
                Debug.Log($"CHECK PASS client={localId} seq={applied} hash={pile.Field.Fingerprint}");
            }
            Application.Quit(0);
        }
        void Require(bool ok, string check)
        {
            if (!ok)
            {
                Debug.LogError("CHECK FAILED " + check);
                Application.Quit(2);
                throw new Exception(check);
            }
            Debug.Log("CHECK " + check);
        }
    }
}
