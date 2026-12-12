using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Watch = System.Diagnostics.Stopwatch;

namespace Ivan.Recovery
{
    // Surface nets: one interpolated vertex per crossing cell; each primal edge
    // owns one quad. A one-cell halo supplies matching vertices across chunks.
    public sealed class PileSurface : MonoBehaviour
    {
        const int N = 16, S = 18;
        sealed class Work
        {
            public Vector3Int key;
            public readonly sbyte[] samples = new sbyte[S * S * S];
            public readonly int[] ids = new int[17 * 17 * 17];
            public readonly List<Vector3> pos = new(), normals = new();
            public readonly List<int>[] faces = { new(), new(), new() };
            public double ms;
        }
        public PileField Field { get; private set; }
        Task<PileField> initializing;
        readonly Queue<Vector3Int> queue = new();
        readonly HashSet<Vector3Int> queued = new();
        readonly Dictionary<Vector3Int, MeshFilter> filters = new();
        readonly HashSet<Vector3Int> inFlight = new();
        readonly Queue<MeshFilter> cooking = new();
        readonly List<(Task task, Work work)> running = new();
        readonly Stack<Work> pool = new();
        Material[] materials;
        public int Chunks => filters.Count;
        public int Dirty => queue.Count + running.Count + cooking.Count;
        public double MeshMs, ColliderMs;
        int workers, colliderBudget;
        public void Begin(Tuning tune, Material[] mats)
        {
            materials = mats;
            workers = Math.Clamp(tune.meshWorkers, 1, 16);
            colliderBudget = Math.Max(1, tune.colliderBudget);
            initializing =
                Task.Run(() => new PileField(Mathf.Clamp(tune.voxel, .1f, .5f), tune.rawPerCubicMeter,
                                             tune.compressedYield, tune.fossilYield));
        }
        public void Mark(int x, int y, int z)
        {
            // A sample contributes to cells on either side and to adjacent edge owners.
            for (int k = Math.Max(0, (z - 1) / N); k <= Math.Min((Field.nz - 2) / N, (z + 1) / N); k++)
                for (int j = Math.Max(0, (y - 1) / N); j <= Math.Min((Field.ny - 2) / N, (y + 1) / N); j++)
                    for (int i = Math.Max(0, (x - 1) / N); i <= Math.Min((Field.nx - 2) / N, (x + 1) / N);
                         i++)
                        Enqueue(new Vector3Int(i, j, k));
        }
        void Enqueue(Vector3Int key)
        {
            if (queued.Add(key))
                queue.Enqueue(key);
        }
        void Update()
        {
            if (Field == null)
            {
                if (initializing == null || !initializing.IsCompleted)
                    return;
                Field = initializing.GetAwaiter().GetResult();
                for (int z = 0; z < (Field.nz - 1) / N; z++)
                    for (int y = 0; y < (Field.ny - 1) / N; y++)
                        for (int x = 0; x < (Field.nx - 1) / N; x++)
                            Enqueue(new Vector3Int(x, y, z));
            }
            for (int i = running.Count - 1; i >= 0; i--)
            {
                var job = running[i];
                if (!job.task.IsCompleted)
                    continue;
                job.task.GetAwaiter().GetResult();
                inFlight.Remove(job.work.key);
                Install(job.work);
                pool.Push(job.work);
                running.RemoveAt(i);
            }
            for (int i = 0; i < colliderBudget && cooking.Count > 0; i++)
            {
                var filter = cooking.Dequeue();
                var watch = Watch.StartNew();
                var collider = filter.GetComponent<MeshCollider>();
                var old = collider.sharedMesh;
                collider.sharedMesh = filter.sharedMesh.vertexCount > 0 ? filter.sharedMesh : null;
                if (old && old != filter.sharedMesh)
                    Destroy(old);
                ColliderMs = watch.Elapsed.TotalMilliseconds;
            }
            int candidates = queue.Count;
            while (running.Count < workers && candidates-- > 0)
            {
                var key = queue.Dequeue();
                if (!inFlight.Add(key))
                {
                    queue.Enqueue(key);
                    continue;
                }
                var w = pool.Count > 0 ? pool.Pop() : new Work();
                w.key = key;
                queued.Remove(w.key);
                Vector3Int start = w.key * N - Vector3Int.one;
                for (int z = 0; z < S; z++)
                    for (int y = 0; y < S; y++)
                        for (int x = 0; x < S; x++)
                            w.samples[x + S * (y + S * z)] =
                                (sbyte)Field.Get(start.x + x, start.y + y, start.z + z);
                running.Add((Task.Run(() => Build(w, start)), w));
            }
        }
        static readonly int[] corners = { 0, 1, S, S + 1, S * S, S * S + 1, S * S + S, S * S + S + 1 };
        void Build(Work w, Vector3Int start)
        {
            var watch = Watch.StartNew();
            w.pos.Clear();
            w.normals.Clear();
            foreach (var f in w.faces)
                f.Clear();
            for (int z = 0; z <= N; z++)
                for (int y = 0; y <= N; y++)
                    for (int x = 0; x <= N; x++)
                    {
                        int a = x + S * (y + S * z), id = x + 17 * (y + 17 * z), mask = 0;
                        for (int c = 0; c < 8; c++)
                            if (w.samples[a + corners[c]] > 0)
                                mask |= 1 << c;
                        if (mask == 0 || mask == 255)
                            continue;
                        int count = 0;
                        Vector3 vertex = Vector3.zero, normal = Vector3.zero;
                        for (int c = 0; c < 8; c++)
                            for (int axis = 0; axis < 3; axis++)
                            {
                                int bit = 1 << axis;
                                if ((c & bit) != 0)
                                    continue;
                                int d = w.samples[a + corners[c]], e = w.samples[a + corners[c | bit]];
                                normal[axis] += d - e;
                                if ((d > 0) == (e > 0))
                                    continue;
                                Vector3 p = new Vector3(c & 1, (c >> 1) & 1, c >> 2);
                                p[axis] += (float)d / (d - e);
                                vertex += p;
                                count++;
                            }
                        Vector3Int g = start + new Vector3Int(x, y, z);
                        int v = w.pos.Count;
                        w.ids[id] = v;
                        w.pos.Add(Field.origin + ((Vector3)g + vertex / count) * Field.step);
                        w.normals.Add(normal.normalized);
                        if (x * y * z == 0)
                            continue;
                        int grade = Field.Grade(g.x, g.y, g.z);
                        for (int axis = 0; axis < 3; axis++)
                        {
                            if (((mask & 1) != 0) == ((mask & (1 << (1 << axis))) != 0))
                                continue;
                            int u = axis == 0   ? 17
                                    : axis == 1 ? 289
                                                : 1,
                                t = axis == 0   ? 289
                                    : axis == 1 ? 1
                                                : 17;
                            int b = w.ids[id - u], c = w.ids[id - u - t], d = w.ids[id - t];
                            if ((mask & 1) == 0)
                                (b, d) = (d, b);
                            var f = w.faces[grade];
                            Triangle(w, f, v, b, c);
                            Triangle(w, f, v, c, d);
                        }
                    }
            if (w.faces[0].Count + w.faces[1].Count + w.faces[2].Count == 0)
            {
                w.pos.Clear();
                w.normals.Clear();
            }
            w.ms = watch.Elapsed.TotalMilliseconds;
        }
        static void Triangle(Work w, List<int> indices, int a, int b, int c)
        {
            if (Vector3.Cross(w.pos[b] - w.pos[a], w.pos[c] - w.pos[a]).sqrMagnitude < 1e-14f)
                return;
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
        void Install(Work w)
        {
            MeshMs = w.ms;
            if (!filters.TryGetValue(w.key, out var filter))
            {
                if (w.pos.Count == 0)
                    return;
                var go = new GameObject("Manure surface");
                go.transform.SetParent(transform, false);
                filter = go.AddComponent<MeshFilter>();
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                go.AddComponent<MeshCollider>();
                filters.Add(w.key, filter);
            }
            var previous = filter.sharedMesh;
            var mesh = new Mesh { name = "Excavated manure", subMeshCount = 3 };
            mesh.SetVertices(w.pos);
            mesh.SetNormals(w.normals);
            for (int i = 0; i < 3; i++)
                mesh.SetTriangles(w.faces[i], i, false);
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
            if (previous && previous != filter.GetComponent<MeshCollider>().sharedMesh)
                Destroy(previous);
            if (!cooking.Contains(filter))
                cooking.Enqueue(filter);
        }
        void OnDestroy()
        {
            foreach (var filter in filters.Values)
                if (filter && filter.sharedMesh)
                    Destroy(filter.sharedMesh);
        }
    }
}
