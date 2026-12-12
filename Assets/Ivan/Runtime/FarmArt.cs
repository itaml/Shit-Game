using System.Collections.Generic;
using UnityEngine;

namespace Ivan.Recovery
{
    public static class FarmArt
    {
        static readonly Dictionary<Color, Material> palette = new();
        public static readonly Color Soil = new(.31f, .16f, .075f), Metal = new(.25f, .40f, .47f),
                                     Alien = new(.46f, .83f, .32f), Gold = new(1, .72f, .19f);
        public static Material Paint(Color c)
        {
            if (palette.TryGetValue(c, out var m) && m)
                return m;
            var shader = Resources.Load<Shader>("RecoverySurface");
            m = new Material(shader) { color = c };
            palette[c] = m;
            return m;
        }
        public static GameObject Part(Transform parent, string label, PrimitiveType shape, Vector3 p,
                                      Vector3 size, Color c, bool collision = false)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = label;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Paint(c);
            if (!collision)
            {
                var col = go.GetComponent<Collider>();
                col.enabled = false;
                Object.Destroy(col);
            }
            return go;
        }
        public static GameObject Box(Transform root, string label, Vector3 p, Vector3 size, Color c,
                                     bool solid = true) => Part(root, label, PrimitiveType.Cube, p, size, c,
                                                                solid);
        public static void Sign(Transform root, string title, Vector3 at)
        {
            var go = new GameObject(title);
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            var text = go.AddComponent<TextMesh>();
            text.text = title;
            text.anchor = TextAnchor.MiddleCenter;
            text.fontSize = 64;
            text.characterSize = .027f;
            text.color = Color.white;
        }
        public static void Farm(Transform root)
        {
            var turf = new Color(.36f, .51f, .25f);
            foreach (int sign in new[] { -1, 1 })
            {
                Box(root, "Earth bank", new(sign * 26.5f, -6, 0), new(23, 11.9f, 76), turf);
                Box(root, "Earth bank", new(0, -6, sign * 26.5f), new(30, 11.9f, 23), turf);
            }
            Box(root, "Quarry bed", new(0, -12.1f, 0), new(32, 1, 32), Metal);
            foreach (var at in new[] { RecoveryGame.SurfaceGate, RecoveryGame.DeepGate })
            {
                Box(root, "Cargo pad", at - Vector3.up * .12f, new(3, .24f, 3), Gold);
                Sign(root, "CARGO  /  E", at + Vector3.up * 1.9f);
            }

            for (int i = -34; i <= 34; i += 4)
                for (int side = 0; side < 4; side++)
                {
                    var r = Quaternion.Euler(0, 90 * side, 0);
                    Box(root, "Post", r * new Vector3(i, .8f, 35), new(.25f, 1.7f, .25f), Soil);
                    Box(root, "Rail", r * new Vector3(i + 1.5f, .9f, 35), new(4, .22f, .2f), Soil)
                        .transform.rotation = r;
                }
            House(root, new(-23, 0, 9), new(8, 5, 7), new(.6f, .22f, .15f), "Barn");
            House(root, new(21, 0, 8), new(7, 4, 6), new(.88f, .76f, .52f), "Farmhouse");
            Sign(root, "MUD TRIALS", new(-2, 2.4f, -20));
            var p = RecoveryGame.Hopper;
            Box(root, "Processor", p + Vector3.down * .55f, new(2.4f, 1.1f, 2.4f), Metal);
            foreach (int s in new[] { -1, 1 })
            {
                Box(root, "Hopper rim", p + new Vector3(s * 1.25f, .23f, 0), new(.15f, .5f, 2.6f), Gold);
                Box(root, "Hopper rim", p + new Vector3(0, .23f, s * 1.25f), new(2.6f, .5f, .15f), Gold);
            }
            Sign(root, "RAW IN", p + new Vector3(0, 1.65f, 0));
            Box(root, "Bag conveyor", RecoveryGame.Output - Vector3.up * .8f, new(3, .5f, 3), Metal);
            Box(root, "Sell platform", RecoveryGame.Sale, new(4, .22f, 4), Gold);
            Sign(root, "FARMER  /  SALES", RecoveryGame.Sale + Vector3.up * 3);
            var farmer = RecoveryGame.Sale + Vector3.forward * 2.7f;
            Part(root, "Farmer", PrimitiveType.Capsule, farmer + Vector3.up, new(1, 1, 1), new(.3f, .4f, .7f),
                 true);
            Part(root, "Face", PrimitiveType.Sphere, farmer + Vector3.up * 2, new(.8f, .8f, .8f),
                 new(.82f, .62f, .42f));
            Part(root, "Hat", PrimitiveType.Cylinder, farmer + Vector3.up * 2.4f, new(1.3f, .1f, 1.3f), Gold);
            Box(root, "Parts counter", RecoveryGame.Shop, new(3, 1.2f, 1.2f), Metal);
            Sign(root, "EQUIPMENT", RecoveryGame.Shop + Vector3.up * 2);
        }
        static void House(Transform root, Vector3 p, Vector3 size, Color c, string name)
        {
            Box(root, name, p + Vector3.up * size.y / 2, size, c);
            Box(root, "Roof", p + Vector3.up * (size.y + .2f), new(size.x + 1, .5f, size.z + 1), Soil);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(root, "Lit window", p + new Vector3(side * size.x * .30f, 2, -size.z / 2 - .05f),
                    new(1.25f, 1.08f, .1f), new(.99f, .79f, .42f), false);
                Box(root, "Mullion", p + new Vector3(side * size.x * .30f, 2, -size.z / 2 - .12f),
                    new(.085f, 1.14f, .07f), Soil, false);
            }
            Box(root, "Door", p + new Vector3(0, 1.4f, -size.z / 2), new(2, 2.8f, .25f), Metal);
        }
        public static void Tool(Transform t, int tool, bool solid)
        {
            Box(t, "Grip", new(0, 0, -.12f), new(.09f, .09f, .54f), Soil, solid);
            switch (tool)
            {
            case 0:
                Box(t, "Spade", new(0, 0, .24f), new(.27f, .055f, .32f), Metal, solid);
                break;
            case 1:
                Part(t, "Canister", PrimitiveType.Sphere, Vector3.zero, new(.32f, .27f, .42f), Gold, solid);
                Box(t, "Nozzle", new(0, 0, .28f), new(.32f, .14f, .29f), Metal, solid);
                break;
            case 2:
                Box(t, "Motor", Vector3.zero, new(.30f, .27f, .36f), Gold, solid);
                for (int i = 0; i < 4; i++)
                    Part(t, "Auger", PrimitiveType.Sphere, new(0, 0, .20f + .075f * i),
                         new(.26f - .048f * i, .26f - .048f * i, .13f), Metal, solid);
                break;
            default:
                Part(t, "Emitter", PrimitiveType.Sphere, new(0, 0, .13f), new(.27f, .27f, .32f), Color.cyan,
                     solid);
                for (int side = -1; side <= 1; side += 2)
                    Box(t, "Fork", new(.15f * side, 0, .26f), new(.065f, .08f, .36f), Metal, solid);
                break;
            }
        }
        public static void Body(FarmBody body, Item kind)
        {
            var t = body.transform;
            if (kind == Item.Alien)
            {
                var col = body.gameObject.AddComponent<CapsuleCollider>();
                col.radius = .36f;
                col.height = 1.78f;
                Part(t, "Suit", PrimitiveType.Capsule, Vector3.down * .15f, new(.65f, .7f, .65f), Metal);
                Part(t, "Head", PrimitiveType.Sphere, Vector3.up * .52f, new(.9f, .8f, .72f), Alien);
                for (int s = -1; s <= 1; s += 2)
                    Part(t, "Eye", PrimitiveType.Sphere, new(.23f * s, .54f, .29f), new(.22f, .28f, .12f),
                         Color.black);
            }
            else if (kind == Item.Barrow || kind == Item.Cart)
            {
                float width = kind == Item.Cart ? 2.3f : 1.55f;
                Box(t, "Bed", Vector3.zero, new(width, .18f, 2.3f), Metal);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(t, "Side", new(s * width / 2, .27f, 0), new(.13f, .64f, 2.4f), Metal);
                    Box(t, "End", new(0, .20f, s * 1.12f), new(width, .50f, .15f), Metal);
                    for (int j = -1; j <= 1; j += 2)
                        Part(t, "Wheel", PrimitiveType.Sphere, new(s * width / 2, -.25f, j * .8f),
                             new(.45f, .68f, .68f), Color.black, true);
                }
            }
            else if (kind == Item.Cow)
            {
                Part(t, "Cow", PrimitiveType.Sphere, Vector3.zero, new(1.25f, 1.3f, 2.1f), Color.white, true);
                body.cowHead = Box(t, "Head", new(0, .38f, 1.0f), new(.78f, .8f, .8f), Soil, false).transform;
                for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                        Box(t, "Hoof", new(i * .41f, -.57f, j * .67f), new(.22f, .7f, .23f), Color.black);
            }
            else if (kind == Item.Hand)
                FarmPeople.Build(body);
            else if (kind == Item.Chunk)
                FarmPeople.Coil(body);
            else if (kind >= Item.Shovel)
                Tool(t, kind - Item.Shovel, true);
            else
            {
                var size =
                    kind switch { Item.Bag => new Vector3(.65f, .5f, .9f), Item.Safe => Vector3.one * 1.15f,
                                  Item.Television => new Vector3(.95f, .8f, .6f),
                                  Item.Engine => new Vector3(1, .82f, 1.15f),
                                  _ => Vector3.one * .64f };
                var color = kind switch { Item.Chunk => Soil,
                                          Item.Bag => new Color(.82f, .77f, .53f),
                                          Item.Cell => Color.cyan,
                                          Item.Module => Color.magenta,
                                          Item.Engine => Gold,
                                          _ => Metal };
                Part(t, kind.ToString(),
                     kind == Item.Chunk || kind == Item.Module ? PrimitiveType.Sphere : PrimitiveType.Cube,
                     Vector3.zero, size, color, true);
                if (kind == Item.Television)
                    Box(t, "Screen", new(0, 0, .31f), new(.76f, .58f, .05f), Color.black, false);
            }
        }
    }
}
