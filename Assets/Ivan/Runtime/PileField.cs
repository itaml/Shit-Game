using System;
using UnityEngine;

namespace Ivan.Recovery
{
    [Serializable]
    public struct Cut
    {
        public int seq, x, y, z, radius, power;
        public Vector3 Center => new Vector3(x, y, z) * .01f;
    }

    // One shared lattice is the source of truth for both sides of every chunk seam.
    public sealed class PileField
    {
        public readonly int nx, ny, nz;
        public readonly float step;
        public readonly Vector3 origin;
        readonly sbyte[] samples;
        readonly float[] roof;
        readonly float[] yields;
        public double Volume { get; private set; }
        public uint Fingerprint { get; private set; }
        public PileField(float spacing, float basicYield, float compressedYield, float fossilYield)
        {
            step = spacing;
            yields = new[] { basicYield, basicYield * compressedYield, basicYield * fossilYield };
            nx = nz = 1 + 16 * (int)Math.Ceiling(34 / (16 * step));
            ny = 1 + 16 * (int)Math.Ceiling(23 / (16 * step));
            origin = new Vector3(-(nx - 1) * step / 2, -12, -(nz - 1) * step / 2);
            samples = new sbyte[nx * ny * nz];
            roof = new float[nx * nz];
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    double px = origin.x + x * step, pz = origin.z + z * step;
                    double ripple =
                        .045 * Math.Sin(px * .72 + pz * .25) + .035 * Math.Cos(pz * .8 - px * .17);
                    double r = (px * px + pz * pz) / 225;
                    float top = (float)Math.Max(-.05, 7.8 * (1 - r * r + ripple));
                    double side = 15.1 - Math.Max(Math.Abs(px), Math.Abs(pz));
                    roof[x + nx * z] = top;
                    for (int y = 0; y < ny; y++)
                    {
                        float py = origin.y + y * step;
                        int d = Math.Clamp(
                            (int)Math.Round(Math.Min(side, Math.Min(py + 11.6f, (top - py) * .72f)) / step *
                                            64),
                            -127, 127);
                        if (Math.Abs(px - 13) < 2.05 && Math.Abs(pz + 11) < 2.05 && py > -10.4)
                            d = -127;
                        int i = Index(x, y, z);
                        samples[i] = (sbyte)d;
                        Volume += Fill(d) * step * step * step;
                        if (d != -127)
                            Fingerprint ^= Hash(i, d);
                    }
                }
        }
        static uint Hash(int i, int v)
        {
            unchecked
            {
                uint n = (uint)i * 2654435761u ^ (uint)(v + 128) * 2246822519u;
                n ^= n >> 16;
                return n * 3266489917u;
            }
        }
        static float Fill(int d) => Math.Clamp(.5f + d / 64f, 0, 1);
        int Index(int x, int y, int z) => x + nx * (y + ny * z);
        public int Get(int x, int y, int z) => x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz
                                                   ? -127
                                                   : samples[Index(x, y, z)];
        public Vector3Int Grid(Vector3 p) => Vector3Int.RoundToInt((p - origin) / step);
        public bool Solid(Vector3 p)
        {
            var g = Grid(p);
            return Get(g.x, g.y, g.z) > 0;
        }
        public int Grade(int x, int y, int z)
        {
            float px = origin.x + x * step, pz = origin.z + z * step, py = origin.y + y * step;
            if (py < -5 && px * px + pz * pz < 30)
                return 2;
            return roof[x + nx * z] - py > 3 ? 1 : 0;
        }
        readonly System.Collections.Generic.HashSet<int> visited = new();
        readonly System.Collections.Generic.List<Vector3Int> island = new();
        static readonly Vector3Int[] directions = { Vector3Int.right, Vector3Int.left,    Vector3Int.up,
                                                    Vector3Int.down,  Vector3Int.forward, Vector3Int.back };
        // Only free flecks wholly enclosed by the edited neighbourhood are swept up.
        float SweepFragments(Vector3Int low, Vector3Int high, int power, Action<int, int, int> dirty,
                             ref float removed)
        {
            var lo = Vector3Int.Max(Vector3Int.zero, low - Vector3Int.one * 2);
            var hi = Vector3Int.Min(new Vector3Int(nx - 1, ny - 1, nz - 1), high + Vector3Int.one * 2);
            visited.Clear();
            float payout = 0;
            for (int z = lo.z; z <= hi.z; z++)
                for (int y = lo.y; y <= hi.y; y++)
                    for (int x = lo.x; x <= hi.x; x++)
                    {
                        if (Get(x, y, z) <= 0 || !visited.Add(Index(x, y, z)))
                            continue;
                        island.Clear();
                        island.Add(new(x, y, z));
                        bool free = true;
                        for (int n = 0; n < island.Count; n++)
                        {
                            var p = island[n];
                            if (p.x == lo.x || p.y == lo.y || p.z == lo.z || p.x == hi.x || p.y == hi.y ||
                                p.z == hi.z || power < 2 && Grade(p.x, p.y, p.z) == 2)
                                free = false;
                            foreach (var dir in directions)
                            {
                                var q = p + dir;
                                if (q.x < lo.x || q.y < lo.y || q.z < lo.z || q.x > hi.x || q.y > hi.y ||
                                    q.z > hi.z)
                                    continue;
                                if (Get(q.x, q.y, q.z) > 0 && visited.Add(Index(q.x, q.y, q.z)))
                                    island.Add(q);
                            }
                        }
                        if (!free || island.Count > 32)
                            continue;
                        foreach (var p in island)
                        {
                            int idx = Index(p.x, p.y, p.z), old = samples[idx];
                            samples[idx] = -127;
                            Fingerprint ^= Hash(idx, old);
                            float v = Fill(old) * step * step * step;
                            removed += v;
                            payout += v * yields[Grade(p.x, p.y, p.z)];
                            dirty?.Invoke(p.x, p.y, p.z);
                        }
                    }
            return payout;
        }
        // power 1 = hand/vacuum, 2 = drill, 3 = alien field / gas vent.
        public float Apply(Cut cut, Action<int, int, int> dirty, out float removed)
        {
            Vector3 center = cut.Center;
            float radius = cut.radius * .01f;
            var lo = Grid(center - Vector3.one * (radius + step * 3));
            var hi = Grid(center + Vector3.one * (radius + step * 3));
            float yield = 0;
            removed = 0;
            for (int z = Math.Max(0, lo.z); z <= Math.Min(nz - 1, hi.z); z++)
                for (int y = Math.Max(0, lo.y); y <= Math.Min(ny - 1, hi.y); y++)
                    for (int x = Math.Max(0, lo.x); x <= Math.Min(nx - 1, hi.x); x++)
                    {
                        int i = Index(x, y, z), old = samples[i];
                        if (old == -127)
                            continue;
                        int grade = Grade(x, y, z);
                        if (grade == 2 && cut.power < 2)
                            continue;
                        float r = radius * (grade == 1 && cut.power == 1 ? .65f : 1);
                        float distance = (origin + new Vector3(x, y, z) * step - center).magnitude;
                        int next = Math.Clamp((int)Math.Round((distance - r) / step * 64), -127, 127);
                        if (next >= old)
                            continue;
                        samples[i] = (sbyte)next;
                        if (old != -127)
                            Fingerprint ^= Hash(i, old);
                        if (next != -127)
                            Fingerprint ^= Hash(i, next);
                        float delta = (Fill(old) - Fill(next)) * step * step * step;
                        removed += delta;
                        yield += delta * yields[grade];
                        dirty?.Invoke(x, y, z);
                    }
            if (removed > 0)
                yield += SweepFragments(lo, hi, cut.power, dirty, ref removed);
            Volume -= removed;
            return yield;
        }
    }
}
