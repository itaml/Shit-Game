using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ivan.Recovery
{
    [Serializable]
    public class Effect
    {
        public Vector3 p;
        public int owner;
        public float amount;
        public bool gas;
    }
    public sealed partial class RecoveryGame
    {
        AudioSource audioOut;
        AudioClip thump, hiss;
        ParticleSystem flecks;
        string lastFx = "", lastNetworkNotice = "";
        float fxAt;
        int shownTool = -1;
        void PrepareAudio()
        {
            audioOut = eye.gameObject.AddComponent<AudioSource>();
            thump = Sound("Shovel impact", .12f, 85);
            hiss = Sound("Methane hiss", .65f, 620);
            var go = new GameObject("Local debris");
            go.transform.SetParent(transform);
            flecks = go.AddComponent<ParticleSystem>();
            flecks.Stop();
            var main = flecks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = 180;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1;
            var emission = flecks.emission;
            emission.enabled = false;
            flecks.GetComponent<ParticleSystemRenderer>().sharedMaterial = FarmArt.Paint(FarmArt.Soil);
        }
        static AudioClip Sound(string name, float length, float tone)
        {
            int n = (int)(22050 * length);
            var samples = new float[n];
            var random = new System.Random(13);
            for (int i = 0; i < n; i++)
                samples[i] = (float)((.45 * Math.Sin(i * tone * 2 * Math.PI / 22050) +
                                      .55 * (random.NextDouble() * 2 - 1)) *
                                     Math.Exp(-5.0 * i / n));
            var clip = AudioClip.Create(name, n, 1, 22050, false);
            clip.SetData(samples, 0);
            return clip;
        }
        void Emit(Vector3 p, int owner, float amount, bool gas)
        {
            var fx = new Effect { p = p, owner = owner, amount = amount, gas = gas };
            Feedback(fx);
            if (peers.Count > 0)
                Broadcast("E" + JsonUtility.ToJson(fx));
        }
        void Feedback(Effect fx)
        {
            for (int i = 0; i < (fx.gas ? 30 : 8); i++)
            {
                var par = new ParticleSystem.EmitParams {
                    position = fx.p,
                    velocity = UnityEngine.Random.insideUnitSphere * 2.7f + Vector3.up * 1.6f,
                    startLifetime = UnityEngine.Random.Range(.25f, .65f),
                    startSize = UnityEngine.Random.Range(.05f, fx.gas ? .32f : .14f),
                    startColor = fx.gas ? Color.yellow : FarmArt.Soil
                };
                flecks.Emit(par, 1);
            }
            audioOut.PlayOneShot(fx.gas ? hiss : thump,
                                 Mathf.Clamp01(1 - Vector3.Distance(eye.transform.position, fx.p) / 22) *
                                     .45f);
            if (fx.owner == localId)
            {
                kick = 1;
                lastFx = $"Excavated {fx.amount:F2} m³";
                fxAt = Time.time + 1.1f;
            }
        }
        void ReadControls(FarmBody me)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null)
                return;
            if (kb.f3Key.wasPressedThisFrame)
                debug = !debug;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (shopOpen)
                    shopOpen = false;
                else
                    menu = !menu;
                Lock(!menu && !shopOpen);
            }
            bool atShop = Near(me.transform.position, Shop, 4);
            if (shopOpen && !atShop)
            {
                shopOpen = false;
                Lock(!menu);
            }
            if (!menu && kb.eKey.wasPressedThisFrame && atShop)
            {
                shopOpen = !shopOpen;
                Lock(!shopOpen);
            }
            bool active = !menu && !shopOpen && frame.phase < 2;
            if (active)
            {
                Vector2 look = mouse.delta.ReadValue() * .12f;
                yaw = Mathf.Repeat(yaw + look.x, 360);
                pitch = Mathf.Clamp(pitch - look.y, -87, 87);
                if (kb.digit1Key.wasPressedThisFrame)
                    input.tool = 0;
                if (kb.digit2Key.wasPressedThisFrame && Available(1))
                    input.tool = 1;
                if (kb.digit3Key.wasPressedThisFrame && Available(2))
                    input.tool = 2;
                if (kb.digit4Key.wasPressedThisFrame && Available(3))
                    input.tool = 3;
            }
            input.yaw = yaw;
            input.pitch = pitch;
            input.x = active ? (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0) : 0;
            input.z = active ? (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0) : 0;
            input.rotate = active ? (kb.rKey.isPressed ? 1 : 0) - (kb.qKey.isPressed ? 1 : 0) : 0;
            input.run = active && kb.leftShiftKey.isPressed;
            input.crouch = active && kb.leftCtrlKey.isPressed;
            input.grab = active && mouse.rightButton.isPressed;
            input.dig = active && mouse.leftButton.isPressed && !input.grab;
            input.jump |= active && kb.spaceKey.wasPressedThisFrame;
            input.toss |=
                active && (kb.fKey.wasPressedThisFrame || input.grab && mouse.leftButton.wasPressedThisFrame);
            input.use |= active && !atShop && kb.eKey.wasPressedThisFrame;
            if (host)
            {
                var c = me.command;
                c.yaw = yaw;
                c.pitch = pitch;
                c.x = input.x;
                c.z = input.z;
                c.rotate = input.rotate;
                c.tool = input.tool;
                c.grab = input.grab;
                c.dig = input.dig;
                c.jump |= input.jump;
                c.toss |= input.toss;
                c.use |= input.use;
                c.crouch = input.crouch;
                c.run = input.run;
                if (input.shop >= 0)
                    c.shop = input.shop;
                ClearEdges(input);
            }
        }
        void LateUpdate()
        {
            if (!playing || !players.TryGetValue(localId, out var me))
                return;
            if (frame.phase >= 2)
            {
                eye.transform.position = new Vector3(13, 5, -17);
                eye.transform.LookAt(ufo.position);
                toolView.gameObject.SetActive(false);
                return;
            }
            eye.transform.SetPositionAndRotation(me.transform.position +
                                                     Vector3.up * (me.data.crouch ? .18f : .55f),
                                                 Quaternion.Euler(pitch, yaw, 0));
            toolView.gameObject.SetActive(true);
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * 6);
            toolView.localPosition = new(.27f, -.26f, .58f - kick * .13f);
            toolView.localRotation = Quaternion.Euler(-14 + kick * 24, 0, -12);
            if (shownTool != me.data.tool)
            {
                for (int i = 0; i < toolView.childCount; i++)
                    toolView.GetChild(i).gameObject.SetActive(i == me.data.tool);
                shownTool = me.data.tool;
            }
        }
        string Assignment(FarmBody me)
        {
            if (frame.bagsSold < 3)
                return $"First contract   {frame.bagsSold}/3 bags   •   unlock survey scanner";

            FarmBody nearest = null;
            float best = float.MaxValue;
            foreach (var body in bodies.Values)
            {
                if (body.data.kind < (int)Item.Cell || body.data.kind > (int)Item.Engine)
                    continue;
                float distance = Vector3.Distance(me.transform.position, body.transform.position);
                if (distance < best)
                {
                    best = distance;
                    nearest = body;
                }
            }
            if (nearest == null)
                return Owned(6) ? "Winch ready • clear hull and board" : "Save for the extraction winch";
            var offset =
                me.transform.InverseTransformDirection(nearest.transform.position - me.transform.position);
            string bearing = Mathf.Abs(offset.x) > Mathf.Abs(offset.z) ? (offset.x < 0 ? "left" : "right")
                                                                       : (offset.z > 0 ? "ahead" : "behind");
            return $"Signal • {(Item)nearest.data.kind}  {best:F0} m {bearing}   /   depth {Mathf.Max(0,-nearest.transform.position.y):F0} m";
        }
        void OnGUI()
        {
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Clamp(Screen.height / 800f, .72f, 1.8f));
            float w = Screen.width / GUI.matrix.m00, h = Screen.height / GUI.matrix.m11;
            if (!playing)
            {
                GUILayout.BeginArea(new Rect(w / 2 - 185, h / 2 - 155, 370, 310), GUI.skin.box);
                GUILayout.Label("ALIEN MANURE RECOVERY");
                GUILayout.Label("Farm shift  /  1–4 aliens");
                GUILayout.Space(9);
                GUILayout.BeginHorizontal();
                GUILayout.Label("TCP port", GUILayout.Width(65));
                portText = GUILayout.TextField(portText, 5);
                GUILayout.EndHorizontal();
                bool valid = int.TryParse(portText, out int port) && port > 0 && port <= 65535;
                if (valid)
                    Port = port;
                bool ready = valid && initialReady && connecting == null && server == null;
                GUI.enabled = ready;
                if (GUILayout.Button("Start shift  •  host / solo", GUILayout.Height(32)))
                    Host();
                GUILayout.Label($"Host address  •  TCP {Port}");
                address = GUILayout.TextField(address);
                if (GUILayout.Button("Join shift", GUILayout.Height(32)))
                    Join();
                GUI.enabled = true;
                GUILayout.Label(status);
                GUILayout.EndArea();
                return;
            }
            if (!players.TryGetValue(localId, out var me))
            {
                GUI.Box(new Rect(w / 2 - 100, h / 2, 200, 40), "Joining crew…");
                return;
            }
            if (!host && frame.notice != lastNetworkNotice)
            {
                lastNetworkNotice = message = frame.notice;
                noticeAt = Time.time + 3;
            }
            GUILayout.BeginArea(new Rect(12, 12, 360, 264), GUI.skin.box);
            GUI.contentColor = new Color(1, .82f, .47f);
            GUILayout.Label($"RECOVERY CREW     {frame.players}/4       ${frame.money}");
            GUI.contentColor = Color.white;
            GUILayout.Label(Assignment(me));
            int next = 0;
            while (next < Goods.Length && (Owned(next) || (next == 5 && (frame.parts & 2) == 0)))
                next++;
            if (next < Goods.Length)
                GUILayout.Label(
                    $"Workshop • {Goods[next]}    ${Mathf.Min(frame.money,tune.prices[next])}/${tune.prices[next]}");
            GUILayout.Label($"Mud trials   {frame.tagged}/3 farmhands     •     +$10 each");
            GUILayout.Label(
                $"{ToolNames[me.data.tool]}     Tank {me.data.tank:F1} / {tune.vacuumCapacity:F0}");
            GUILayout.Label($"Processor  {frame.hopper:F1} / {Capacity:F0} raw");
            GUILayout.Label(
                frame.outputBlocked
                    ? "Output full • move bags to sales"
                    : $"Bag  {100*frame.production/tune.bagVolume:F0}%     Farmer pays ${tune.bagPrice}");
            GUILayout.Label($"Hull clearance  {frame.clearance:P0} / {tune.clearanceRequired:P0}");
            GUILayout.Label($"Cell {Check(1)}   Module {Check(2)}   Engine {Check(4)}");
            GUILayout.Label(frame.phase == 0   ? (Owned(6) ? "Winch ready • activate hull [E]"
                                                           : "Recover parts and buy the winch")
                            : frame.phase == 1 ? "Bring cow aboard • launch [E]"
                                               : "Departing Earth");
            GUILayout.EndArea();
            if (frame.phase >= 2)
            {
                GUI.Box(new Rect(w / 2 - 180, h / 2 - 30, 360, 60),
                        frame.phase == 3 ? "SHIFT COMPLETE  •  Cow abducted" : "Extraction in progress");
                return;
            }
            GUI.Label(new Rect(w / 2 - 5, h / 2 - 10, 20, 20), "+");
            string prompt = Near(me.transform.position, Shop, 4) ? "[E] Equipment counter"
                            : Near(me.transform.position, Hopper, 3.8f)
                                ? "[E] Empty vacuum  •  Drop chunks into opening"
                            : Near(me.transform.position, Hull, 5) ? "[E] Saucer controls"
                                                                   : "";
            if (Near(me.transform.position, SurfaceGate, 2.7f) || Near(me.transform.position, DeepGate, 2.7f))
                prompt = "[E] Cargo shuttle • take held load";
            if (Physics.Raycast(eye.transform.position, eye.transform.forward, out var target, 4.7f) &&
                target.rigidbody && target.rigidbody.TryGetComponent<FarmBody>(out var item))
                prompt += (prompt.Length > 0 ? "   " : "") +
                          (item.data.kind == (int)Item.Hand    ? "Mud trial target"
                           : item.data.kind == (int)Item.Chunk ? "[F] Lob   [RMB] Carry"
                                                               : "[RMB] " + (Item)item.data.kind) +
                          (item.data.amount > 0 ? $"  {item.data.amount:F1} units" : "");
            GUI.Label(new Rect(w / 2 - 170, h / 2 + 24, 430, 28), prompt);
            if (Time.time < noticeAt)
                GUI.Box(new Rect(w / 2 - 180, 20, 360, 28), message);
            if (Time.time < fxAt)
                GUI.Label(new Rect(w / 2 - 66, h / 2 + 52, 180, 28), lastFx);
            if (shopOpen)
            {
                GUILayout.BeginArea(new Rect(w / 2 - 165, h / 2 - 174, 330, 348), GUI.skin.box);
                GUILayout.Label($"Equipment counter    Team ${frame.money}");
                for (int i = 0; i < Goods.Length; i++)
                {
                    GUI.enabled =
                        !Owned(i) && frame.money >= tune.prices[i] && (i != 5 || (frame.parts & 2) != 0);
                    if (GUILayout.Button(Goods[i] + (Owned(i) ? "    Owned" : $"    ${tune.prices[i]}"),
                                         GUILayout.Height(30)))
                        input.shop = i;
                }
                GUI.enabled = true;
                if (GUILayout.Button("Close"))
                {
                    shopOpen = false;
                    Lock(true);
                }
                GUILayout.EndArea();
            }
            if (menu)
            {
                GUILayout.BeginArea(new Rect(w / 2 - 200, h / 2 - 110, 400, 220), GUI.skin.box);
                GUILayout.Label("FIELD CONTROLS");
                GUILayout.Label("WASD move   Shift sprint   Space jump   Ctrl crouch");
                GUILayout.Label("LMB excavate   Hold RMB to grab   LMB to throw");
                GUILayout.Label("Q / R rotate   1–4 equip   E interact   F3 diagnostics");
                GUILayout.Label("Sell bags on the yellow pad. Deliver alien parts to the hull.");
                if (GUILayout.Button("Resume shift"))
                {
                    menu = false;
                    Lock(true);
                }
                GUILayout.EndArea();
            }
            if (debug)
                GUI.Box(
                    new Rect(w - 240, 12, 228, 152),
                    $"FIELD DIAGNOSTICS\n{1/Mathf.Max(.001f,frameTime):F0} FPS   {frameTime*1000:F1} ms\nChunks {pile.Chunks}   Dirty / pending {pile.Dirty}\nMesh {pile.MeshMs:F2} ms   Collider {pile.ColliderMs:F2} ms\nBodies {bodies.Count}   Crew {frame.players}\nCuts/s {frame.ops:F0}   Seq {(host?history.Count:applied)}\nRemaining {pile.Field?.Volume:F1} m³");
            GUI.Label(new Rect(12, h - 32, 760, 28),
                      "LMB dig  •  RMB hold  •  Aim + F lob nearby chunk  •  LMB while holding throws  •  " +
                      "E interact  •  Esc controls");
        }
        string Check(int bit) => (frame.parts & bit) != 0 ? "✓" : "–";
    }
}
