using UnityEngine;

namespace Ivan.Recovery
{
    public static class FarmPeople
    {
        static Mesh swirl;
        static readonly Color chocolate = new(.43f, .20f, .085f);
        public static void Coil(FarmBody body)
        {
            if (!swirl)
            {
                const int rings = 26, sides = 32;
                var vertices = new Vector3[(rings + 1) * sides];
                var triangles = new int[rings * sides * 6];
                int t = 0;
                for (int j = 0; j <= rings; j++)
                {
                    float f = j / (float)rings;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i * 2 * Mathf.PI / sides;
                        float ridge = 1 + .14f * Mathf.Cos(f * 5.7f * Mathf.PI - a);
                        float r = .41f * Mathf.Pow(1 - f, .62f) * ridge * Mathf.Clamp01(f * 18 + .02f);
                        vertices[j * sides + i] =
                            new(Mathf.Cos(a) * r + .13f * f * f * f, -.28f + .70f * f, Mathf.Sin(a) * r);
                        if (j == rings)
                            continue;
                        int k = j * sides + i, h = j * sides + (i + 1) % sides;
                        triangles[t++] = k;
                        triangles[t++] = k + sides;
                        triangles[t++] = h;
                        triangles[t++] = h;
                        triangles[t++] = k + sides;
                        triangles[t++] = h + sides;
                    }
                }
                swirl = new Mesh { name = "Soft serve spiral", vertices = vertices, triangles = triangles };
                swirl.RecalculateNormals();
                swirl.RecalculateBounds();
            }
            var root = body.transform;
            body.gameObject.AddComponent<MeshFilter>().sharedMesh = swirl;
            body.gameObject.AddComponent<MeshRenderer>().sharedMaterial = FarmArt.Paint(chocolate);
            body.gameObject.AddComponent<SphereCollider>().radius = .30f;
            for (int side = -1; side <= 1; side += 2)
            {
                FarmArt.Part(root, "Eye", PrimitiveType.Sphere, new(side * .10f, .014f, -.265f),
                             new(.145f, .16f, .12f), Color.white);
                FarmArt.Part(root, "Pupil", PrimitiveType.Sphere, new(side * .10f, .015f, -.319f),
                             new(.063f, .077f, .036f), Color.black);
            }
            for (int i = -2; i <= 2; i++)
                FarmArt.Part(root, "Grin", PrimitiveType.Sphere,
                             new(i * .034f, -.103f + i * i * .008f, -.322f), new(.052f, .033f, .035f),
                             Color.white);
        }

        public static void Build(FarmBody body)
        {
            var capsule = body.gameObject.AddComponent<CapsuleCollider>();
            capsule.height = 1.94f;
            capsule.radius = .38f;
            var t = new GameObject("Farmhand").transform;
            t.SetParent(body.transform, false);
            body.figure = t;
            var skin = new Color(.89f, .63f, .44f);
            var jacket = body.transform.position.x > 0    ? new Color(.25f, .62f, .60f)
                         : body.transform.position.x < -8 ? new Color(.63f, .36f, .51f)
                                                          : new Color(.88f, .40f, .13f);
            FarmArt.Box(t, "Jacket", new(0, .09f, 0), new(.63f, .66f, .36f), jacket, false);
            FarmArt.Part(t, "Face", PrimitiveType.Sphere, new(0, .62f, 0), new(.46f, .48f, .44f), skin);
            FarmArt.Part(t, "Cap", PrimitiveType.Cylinder, new(0, .84f, -.03f), new(.53f, .07f, .59f),
                         FarmArt.Metal);
            foreach (int s in new[] { -1, 1 })
            {
                FarmArt.Box(t, "Overalls", new(s * .155f, -.56f, 0), new(.25f, .68f, .27f), FarmArt.Metal,
                            false);
                FarmArt.Box(t, "Boot", new(s * .155f, -.87f, -.045f), new(.26f, .16f, .37f), FarmArt.Soil,
                            false);
                FarmArt.Part(t, "Sleeve", PrimitiveType.Capsule, new(s * .39f, .08f, 0),
                             new(.20f, .27f, .20f), jacket);
                FarmArt.Part(t, "Hand", PrimitiveType.Sphere, new(s * .39f, -.19f, 0), Vector3.one * .19f,
                             skin);
                FarmArt.Part(t, "Eye", PrimitiveType.Sphere, new(s * .10f, .64f, -.20f), Vector3.one * .055f,
                             Color.black);
            }
            body.blotches = new GameObject[16];
            for (int i = 0; i < 16; i++)
            {
                float a = i % 8 * Mathf.PI / 4;
                bool head = i >= 8;
                var p =
                    new Vector3(Mathf.Sin(a) * (head ? .20f : .30f), head ? .60f : .08f + Mathf.Sin(a) * .09f,
                                Mathf.Cos(a) * (head ? .21f : .19f));
                var patch =
                    FarmArt.Part(t, "Mud splash", PrimitiveType.Sphere, p, new(.26f, .24f, .105f), chocolate);
                patch.transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, i * 41);
                body.blotches[i] = patch;
                patch.SetActive(false);
            }
        }
        public static void Dress(FarmBody b)
        {
            if (b.shownStains == b.data.stains)
                return;
            b.shownStains = b.data.stains;
            b.flinch = 1;
            for (int i = 0; i < b.blotches.Length; i++)
                b.blotches[i].SetActive((b.data.stains & (1 << i)) != 0);
        }
    }
}
