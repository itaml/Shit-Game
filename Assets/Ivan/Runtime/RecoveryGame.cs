using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ivan.Recovery
{
    public sealed partial class RecoveryGame : MonoBehaviour
    {
        public static readonly Vector3 Hopper = new(-5, 1.15f, -18), Output = new(-8, 1.2f, -18),
                                       Sale = new(-14, .12f, -18), Shop = new(5, .7f, -19),
                                       Hull = new(0, -8.5f, 0);
        public static readonly Vector3 SurfaceGate = new(13, 0, -17), DeepGate = new(13, -10, -11);
        int Port = 47771;
        string portText = "47771";
        readonly FarmLink link = new();
        readonly Dictionary<int, FarmLink.Peer> peers = new();
        readonly Dictionary<int, FarmBody> bodies = new(), players = new();
        readonly List<Cut> history = new();
        readonly Stack<FarmBody> chunkPool = new();
        readonly Queue<Cut> backlog = new();
        readonly Frame frame = new();
        readonly Command input = new();
        Tuning tune;
        PileSurface pile;
        Camera eye;
        Transform ufo, toolView;
        FarmLink.Peer server;
        Task<FarmLink.Peer> connecting;
        int localId, nextId, applied;
        bool host, playing, resync, debug, shopOpen, menu = true, initialReady;
        string address = "127.0.0.1", status = "Preparing the farm", message = "";
        float sendAt, noticeAt, yaw, pitch, kick, frameTime, rateAt;
        int recentCuts;
        Material[] soils;
        void Awake()
        {
            Application.runInBackground = true;
            tune = JsonUtility.FromJson<Tuning>(Resources.Load<TextAsset>("RecoveryTuning").text);
            soils = new[] { FarmArt.Paint(FarmArt.Soil), FarmArt.Paint(new(.23f, .105f, .057f)),
                            FarmArt.Paint(new(.15f, .12f, .10f)) };
            foreach (var soil in soils)
                soil.SetFloat("_Variation", .12f);
            StartPile();
            FarmArt.Farm(transform);
            ufo = new GameObject("Buried saucer").transform;
            ufo.SetParent(transform);
            ufo.position = Hull;
            FarmArt.Part(ufo, "Hull", PrimitiveType.Sphere, Vector3.zero, new(6, 1.4f, 6), FarmArt.Metal,
                         true);
            FarmArt.Part(ufo, "Canopy", PrimitiveType.Sphere, Vector3.up * .62f, new(2.6f, 1.25f, 2.6f),
                         Color.cyan, true);
            eye = new GameObject("Recovery camera").AddComponent<Camera>();
            eye.gameObject.AddComponent<AudioListener>();
            eye.nearClipPlane = .055f;
            eye.farClipPlane = 170;
            eye.backgroundColor = new(.57f, .74f, .85f);
            eye.clearFlags = CameraClearFlags.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new(.76f, .79f, .69f);
            RenderSettings.fogDensity = .012f;
            eye.transform.position = new(12, 9, -26);
            eye.transform.LookAt(new Vector3(0, 4, 0));
            toolView = new GameObject("Hand tool").transform;
            toolView.SetParent(eye.transform, false);
            for (int i = 0; i < ToolNames.Length; i++)
            {
                var model = new GameObject(ToolNames[i]);
                model.transform.SetParent(toolView, false);
                FarmArt.Tool(model.transform, i, false);
                model.SetActive(i == 0);
            }
            toolView.gameObject.SetActive(false);
            PrepareAudio();
        }
        void StartPile()
        {
            if (pile)
            {
                pile.gameObject.SetActive(false);
                Destroy(pile.gameObject);
            }
            var go = new GameObject("Volumetric manure");
            go.transform.SetParent(transform);
            pile = go.AddComponent<PileSurface>();
            pile.Begin(tune, soils);
        }
        void Update()
        {
            frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, .05f);
            if (!initialReady && pile.Field != null && pile.Dirty == 0)
            {
                initialReady = true;
                status = "Ready";
            }
            if (connecting != null && connecting.IsCompleted)
            {
                try
                {
                    server = connecting.GetAwaiter().GetResult();
                    playing = true;
                    status = "Synchronizing";
                }
                catch (Exception e)
                {
                    status = e.Message;
                }
                connecting = null;
            }
            if (!playing)
                return;
            NetworkTick();
            if (!playing)
                return;
            if (host)
                TickWorld();
            else
            {
                if (pile.Field != null)
                    for (int i = 0; i < 32 && backlog.Count > 0; i++)
                        ApplyRemote(backlog.Dequeue());
                foreach (var b in bodies.Values)
                {
                    float blend = 1 - Mathf.Exp(-22 * Time.deltaTime);
                    b.transform.SetPositionAndRotation(
                        Vector3.Lerp(b.transform.position, b.data.pos, blend),
                        Quaternion.Slerp(b.transform.rotation, b.data.rot, blend));
                }
                ufo.position = Hull + Vector3.up * frame.launch;
            }
            if (players.TryGetValue(localId, out var me))
                ReadControls(me);
            if (Time.unscaledTime >= sendAt)
            {
                sendAt = Time.unscaledTime + .05f;
                if (host)
                    BroadcastFrame();
                else if (localId != 0)
                {
                    server.Send("I" + JsonUtility.ToJson(input));
                    ClearEdges(input);
                }
            }
        }
        void Host()
        {
            try
            {
                link.Listen(Port);
            }
            catch (Exception e)
            {
                status = e.Message;
                return;
            }
            host = playing = true;
            localId = 1;
            menu = false;
            SpawnPlayer(1);
            SeedWorld();
            Lock(true);
        }
        void Join()
        {
            connecting = FarmLink.Join(address.Trim(), Port);
            status = "Connecting";
        }
        void Lock(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }
        FarmBody Spawn(Item kind, Vector3 p, float amount = 0, bool buried = false, int owner = 0, int id = 0)
        {
            FarmBody b;
            if (kind == Item.Chunk && chunkPool.Count > 0)
            {
                b = chunkPool.Pop();
                b.transform.SetPositionAndRotation(p, Quaternion.identity);
                b.gameObject.SetActive(true);
                if (!b.rb.isKinematic)
                {
                    b.rb.linearVelocity = Vector3.zero;
                    b.rb.angularVelocity = Vector3.zero;
                }
                b.rb.position = p;
                b.rb.rotation = Quaternion.identity;
            }
            else
            {
                var spawned = new GameObject(kind.ToString());
                spawned.transform.SetParent(transform);
                spawned.transform.position = p;
                b = spawned.AddComponent<FarmBody>();
                FarmArt.Body(b, kind);
                b.rb = spawned.AddComponent<Rigidbody>();
            }
            var go = b.gameObject;
            b.data = new BodyState { id = id == 0 ? ++nextId : id,
                                     kind = (int)kind,
                                     pos = p,
                                     rot = Quaternion.identity,
                                     amount = amount,
                                     buried = buried,
                                     owner = owner };
            b.rb.mass = kind switch { Item.Alien => 8,
                                      Item.Cow => 37,
                                      Item.Safe => 30,
                                      Item.Engine => 23,
                                      Item.Cart => 19,
                                      Item.Barrow => 10,
                                      Item.Chunk => Mathf.Clamp(1 + amount, 1, 18),
                                      _ => 3 };
            b.rb.isKinematic = !host || buried || kind == Item.Hand;
            b.armedUntil = 0;
            if (host && kind == Item.Chunk)
                b.onSplat = Splat;
            b.rb.interpolation = host ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            b.rb.collisionDetectionMode = host && !buried ? CollisionDetectionMode.ContinuousSpeculative
                                                          : CollisionDetectionMode.Discrete;
            if (kind == Item.Cow)
                b.rb.constraints =
                    RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            if (kind == Item.Alien)
                b.rb.constraints = RigidbodyConstraints.FreezeRotation;
            if (kind == Item.Chunk)
                SizeChunk(b);
            bodies.Add(b.data.id, b);
            if (kind == Item.Alien)
            {
                players[owner] = b;
                if (owner == localId)
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                        r.enabled = false;
            }
            return b;
        }
        void SpawnPlayer(int id) => Spawn(Item.Alien, new((id - 1) * 1.1f, 1.1f, -16), owner: id);
        void Remove(FarmBody b)
        {
            if (b.data.kind == (int)Item.Alien)
                players.Remove(b.data.owner);
            bodies.Remove(b.data.id);
            b.gameObject.SetActive(false);
            foreach (var p in players.Values)
                if (p.holding == b)
                    p.holding = null;
            if (b.data.kind == (int)Item.Chunk && chunkPool.Count < tune.chunkLimit)
                chunkPool.Push(b);
            else
                Destroy(b.gameObject);
        }
        void NetworkTick()
        {
            if (host)
            {
                var incoming = link.Accept();
                if (incoming != null)
                {
                    int id = 2;
                    while (peers.ContainsKey(id))
                        id++;
                    if (id > 4)
                        incoming.Dispose();
                    else
                    {
                        peers[id] = incoming;
                        SpawnPlayer(id);
                        incoming.Send("W" + id);
                        incoming.Send("G" + JsonUtility.ToJson(tune));
                        ReplayTo(id, incoming);
                    }
                }
                for (int id = 2; id <= 4; id++)
                    if (peers.TryGetValue(id, out var peer))
                    {
                        if (peer.Closed)
                        {
                            var leaving = players[id];
                            if (leaving.data.tank > 0)
                                Chunk(leaving.rb.position, leaving.data.tank);
                            Remove(leaving);
                            peers.Remove(id);
                            continue;
                        }
                        for (int n = 0; n < 12 && peer.Receive(out string msg); n++)
                        {
                            if (msg == "R")
                            {
                                if (Time.unscaledTime >= replayAt[id])
                                {
                                    ReplayTo(id, peer);
                                    replayAt[id] = Time.unscaledTime + 2;
                                }
                            }
                            else if (msg.Length < 1000 && msg.StartsWith("I"))
                            {
                                try
                                {
                                    var c = JsonUtility.FromJson<Command>(msg.Substring(1));
                                    AcceptInput(players[id], c);
                                }
                                catch (ArgumentException)
                                {
                                }
                            }
                        }
                    }
            }
            else
            {
                if (server.Closed)
                {
                    playing = false;
                    menu = true;
                    status = "Host disconnected. Reopen this scene to start a new shift.";
                    Lock(false);
                    return;
                }
                for (int n = 0; n < 100 && server.Receive(out string msg); n++)
                {
                    string json = msg.Substring(1);
                    switch (msg[0])
                    {
                    case 'G':
                        float oldSpacing = tune.voxel;
                        tune = JsonUtility.FromJson<Tuning>(json);
                        if (oldSpacing != tune.voxel)
                            StartPile();
                        break;
                    case 'T':
                        input.tool = int.Parse(json);
                        break;
                    case 'W':
                        localId = int.Parse(json);
                        menu = false;
                        Lock(true);
                        break;
                    case 'Z':
                        if (applied > 0 || resync)
                            StartPile();
                        applied = 0;
                        backlog.Clear();
                        resync = false;
                        break;
                    case 'C':
                        foreach (var c in JsonUtility.FromJson<Replay>(json).cuts)
                            backlog.Enqueue(c);
                        break;
                    case 'F':
                        JsonUtility.FromJsonOverwrite(json, frame);
                        ApplyFrame();
                        break;
                    case 'E':
                        var fx = JsonUtility.FromJson<Effect>(json);
                        Feedback(fx);
                        break;
                    }
                }
                if (resync && Time.unscaledTime >= retryReplayAt)
                    RequestReplay();
                if (backlog.Count == 0 && pile.Field != null && frame.bodies != null &&
                    applied == frame.seq && (uint)frame.hash != pile.Field.Fingerprint)
                    RequestReplay();
            }
        }
        float retryReplayAt;
        readonly float[] replayAt = new float[5];
        void RequestReplay()
        {
            if (!resync || Time.unscaledTime >= retryReplayAt)
            {
                resync = true;
                retryReplayAt = Time.unscaledTime + 2.25f;
                server.Send("R");
            }
        }
        readonly int[] sentCuts = new int[5];
        void ReplayTo(int id, FarmLink.Peer peer)
        {
            peer.Send("Z");
            sentCuts[id] = 0;
            SendCuts(id, peer);
        }
        void SendCuts(int id, FarmLink.Peer peer)
        {
            for (int i = sentCuts[id]; i < history.Count; i += 128)
                peer.Send("C" + JsonUtility.ToJson(new Replay {
                    cuts = history.GetRange(i, Math.Min(128, history.Count - i)).ToArray()
                }));
            sentCuts[id] = history.Count;
        }
        void ApplyRemote(Cut c)
        {
            if (resync)
                return;
            if (c.seq != applied + 1)
            {
                RequestReplay();
                return;
            }
            pile.Field.Apply(c, pile.Mark, out _);
            applied = c.seq;
        }
        void Broadcast(string msg)
        {
            foreach (var peer in peers.Values)
                peer.Send(msg);
        }
        void BroadcastFrame()
        {
            frame.players = players.Count;
            frame.seq = history.Count;
            frame.hash = pile.Field.Fingerprint;
            if (peers.Count == 0)
                return;
            if (frame.bodies == null || frame.bodies.Length != bodies.Count)
                frame.bodies = new BodyState[bodies.Count];
            int index = 0;
            foreach (var body in bodies.Values)
            {
                body.data.pos = body.rb.position;
                body.data.rot = body.rb.rotation;
                frame.bodies[index++] = body.data;
            }
            string snapshot = "F" + JsonUtility.ToJson(frame);
            foreach (var pair in peers)
            {
                SendCuts(pair.Key, pair.Value);
                pair.Value.Send(snapshot);
            }
        }
        readonly HashSet<int> live = new();
        readonly List<FarmBody> missing = new();
        void ApplyFrame()
        {
            live.Clear();
            foreach (var d in frame.bodies)
            {
                live.Add(d.id);
                if (!bodies.TryGetValue(d.id, out var b))
                    b = Spawn((Item)d.kind, d.pos, d.amount, d.buried, d.owner, d.id);
                bool resize = d.kind == (int)Item.Chunk && b.data.amount != d.amount;
                if (d.splatCount != b.data.splatCount)
                    b.flinch = 1;
                b.data = d;
                if (d.kind == (int)Item.Hand)
                    FarmPeople.Dress(b);
                if (b.cowHead)
                    PoseCow(b);
                if (resize)
                    SizeChunk(b);
            }
            missing.Clear();
            foreach (var b in bodies.Values)
                if (!live.Contains(b.data.id))
                    missing.Add(b);
            foreach (var b in missing)
                Remove(b);
        }
        static void AcceptInput(FarmBody b, Command c)
        {
            if (c == null || !float.IsFinite(c.x + c.z + c.yaw + c.pitch + c.rotate))
                return;
            var old = b.command;
            c.jump |= old.jump;
            c.use |= old.use;
            c.toss |= old.toss;
            if (c.shop < 0)
                c.shop = old.shop;
            b.command = c;
            b.lastInput = Time.unscaledTime;
        }
        static void ClearEdges(Command c)
        {
            c.jump = c.use = c.toss = false;
            c.shop = -1;
        }
        void OnDestroy()
        {
            server?.Dispose();
            foreach (var peer in peers.Values)
                peer.Dispose();
            link.Dispose();
            if (connecting != null)
                _ = connecting.ContinueWith(t =>
                                            {
                                                if (t.Status == TaskStatus.RanToCompletion)
                                                    t.Result.Dispose();
                                            });
            Lock(false);
        }
    }
}
