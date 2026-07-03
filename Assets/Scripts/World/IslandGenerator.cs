using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Builds the whole island at runtime: terrain mesh, water, and resource nodes.
public static class IslandGenerator
{
    public const float Size = 220f;          // world units, island fits inside
    public const int Cells = 80;             // grid resolution
    public const float MaxHeight = 13f;
    public const float SeaFloor = -5f;

    public static Collider TerrainCollider { get; private set; }
    public static Vector3 SpawnPoint { get; private set; }
    public static Vector3 RaftSitePos { get; private set; }

    static int seed;
    static System.Random rng;

    public static void Generate(int worldSeed)
    {
        seed = worldSeed;
        rng = new System.Random(seed);

        var world = new GameObject("Island");

        BuildTerrain(world.transform);
        BuildWater(world.transform);
        PickLandmarks();
        ScatterResources(world.transform);
    }

    // --- Height field ---

    public static float HeightAt(float x, float z)
    {
        float half = Size * 0.5f;
        float nx = x / half;
        float nz = z / half;
        float d = Mathf.Sqrt(nx * nx + nz * nz);          // 0 center -> 1 edge
        float falloff = Mathf.Clamp01(1f - d * d * 1.15f); // island shape
        float n = Mathf.PerlinNoise(x * 0.018f + seed * 0.13f, z * 0.018f + seed * 0.29f);
        n += 0.4f * Mathf.PerlinNoise(x * 0.05f + seed * 0.51f, z * 0.05f + seed * 0.77f);
        n /= 1.4f;
        return Mathf.Lerp(SeaFloor, MaxHeight * (0.35f + 0.65f * n), falloff);
    }

    static void BuildTerrain(Transform parent)
    {
        float half = Size * 0.5f;
        float cell = Size / Cells;
        int n = Cells + 1;
        var heights = new float[n, n];
        for (int iz = 0; iz < n; iz++)
            for (int ix = 0; ix < n; ix++)
                heights[ix, iz] = HeightAt(ix * cell - half, iz * cell - half);

        var verts = new List<Vector3>();
        var sand = new List<int>();
        var grass = new List<int>();
        var rock = new List<int>();

        void AddTri(Vector3 a, Vector3 b, Vector3 c)
        {
            float avgH = (a.y + b.y + c.y) / 3f;
            var normal = Vector3.Cross(b - a, c - a).normalized;
            float steep = 1f - Mathf.Abs(normal.y);
            List<int> bucket = avgH < 1.1f ? sand : (steep > 0.45f || avgH > 8.5f ? rock : grass);
            int i0 = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            bucket.Add(i0); bucket.Add(i0 + 1); bucket.Add(i0 + 2);
        }

        for (int iz = 0; iz < Cells; iz++)
        {
            for (int ix = 0; ix < Cells; ix++)
            {
                float x0 = ix * cell - half, x1 = x0 + cell;
                float z0 = iz * cell - half, z1 = z0 + cell;
                var p00 = new Vector3(x0, heights[ix, iz], z0);
                var p10 = new Vector3(x1, heights[ix + 1, iz], z0);
                var p01 = new Vector3(x0, heights[ix, iz + 1], z1);
                var p11 = new Vector3(x1, heights[ix + 1, iz + 1], z1);
                // Alternate the diagonal for a less uniform look
                if ((ix + iz) % 2 == 0)
                {
                    AddTri(p00, p01, p11);
                    AddTri(p00, p11, p10);
                }
                else
                {
                    AddTri(p00, p01, p10);
                    AddTri(p10, p01, p11);
                }
            }
        }

        var mesh = new Mesh { name = "IslandTerrain", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.subMeshCount = 3;
        mesh.SetTriangles(sand, 0);
        mesh.SetTriangles(grass, 1);
        mesh.SetTriangles(rock, 2);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Terrain");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[]
        {
            LowPolyPrimitives.Mat(new Color(0.9f, 0.83f, 0.6f)),   // sand
            LowPolyPrimitives.Mat(new Color(0.36f, 0.62f, 0.28f)), // grass
            LowPolyPrimitives.Mat(new Color(0.52f, 0.5f, 0.5f)),   // rock
        };
        var mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;
        TerrainCollider = mc;
    }

    static void BuildWater(Transform parent)
    {
        float ext = Size * 1.6f;
        var b = new LowPolyPrimitives.Builder();
        b.Quad(new Vector3(-ext, 0, -ext), new Vector3(-ext, 0, ext), new Vector3(ext, 0, ext), new Vector3(ext, 0, -ext));
        var mesh = b.Build("Water");
        var mat = LowPolyPrimitives.TransparentMat(new Color(0.15f, 0.45f, 0.65f, 0.82f));
        var go = LowPolyPrimitives.MeshGO("Water", mesh, mat, parent, new Vector3(0, 0f, 0), Vector3.zero, Vector3.one);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // --- Placement helpers ---

    public static bool SampleGround(float x, float z, out Vector3 pos, out float slope)
    {
        pos = Vector3.zero;
        slope = 1f;
        if (TerrainCollider == null) return false;
        var ray = new Ray(new Vector3(x, 60f, z), Vector3.down);
        if (TerrainCollider.Raycast(ray, out var hit, 120f))
        {
            pos = hit.point;
            slope = 1f - hit.normal.y;
            return true;
        }
        return false;
    }

    static bool RandomGround(float minH, float maxH, float maxSlope, out Vector3 pos)
    {
        for (int tries = 0; tries < 40; tries++)
        {
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Sqrt((float)rng.NextDouble()) * Size * 0.48f;
            if (SampleGround(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, out pos, out float slope)
                && pos.y >= minH && pos.y <= maxH && slope <= maxSlope)
            {
                return true;
            }
        }
        pos = Vector3.zero;
        return false;
    }

    static void PickLandmarks()
    {
        // Spawn on a beach; raft site on another stretch of beach.
        SpawnPoint = new Vector3(0, 2, 0);
        for (int i = 0; i < 60; i++)
        {
            if (RandomGround(0.35f, 0.9f, 0.25f, out var p)) { SpawnPoint = p + Vector3.up * 0.5f; break; }
        }
        RaftSitePos = SpawnPoint + new Vector3(6, 0, 6);
        for (int i = 0; i < 80; i++)
        {
            if (RandomGround(0.3f, 0.8f, 0.2f, out var p) && Vector3.Distance(p, SpawnPoint) > 25f)
            {
                RaftSitePos = p;
                break;
            }
        }
    }

    // --- Resources ---

    static void ScatterResources(Transform parent)
    {
        var res = new GameObject("Resources").transform;
        res.SetParent(parent, false);

        // Trees (inland grass)
        for (int i = 0; i < 70; i++)
        {
            if (!RandomGround(1.6f, 9f, 0.4f, out var p)) continue;
            var tree = LowPolyPrimitives.BuildTree(res, p, rng.Next());
            var node = tree.AddComponent<HarvestableNode>();
            node.Setup("Tree", 4, ToolClass.Axe, 1, 10, 180f,
                new[] { (ItemId.Wood, 3) });
        }

        // Palms (near beach)
        for (int i = 0; i < 30; i++)
        {
            if (!RandomGround(0.5f, 2.2f, 0.35f, out var p)) continue;
            var palm = LowPolyPrimitives.BuildPalm(res, p, rng.Next());
            var node = palm.AddComponent<HarvestableNode>();
            node.Setup("Palm", 4, ToolClass.Axe, 1, 10, 200f,
                new[] { (ItemId.Wood, 2), (ItemId.Coconut, 1) });
        }

        // Boulders (need pickaxe)
        for (int i = 0; i < 35; i++)
        {
            if (!RandomGround(1.2f, 11f, 0.55f, out var p)) continue;
            var rock = LowPolyPrimitives.BuildRock(res, p, rng.Next(), 0.8f + (float)rng.NextDouble() * 0.6f);
            var node = rock.AddComponent<HarvestableNode>();
            node.Setup("Boulder", 5, ToolClass.Pickaxe, 1, 12, 160f,
                new[] { (ItemId.Stone, 3) });
        }

        // Fiber bushes (hand)
        for (int i = 0; i < 45; i++)
        {
            if (!RandomGround(1.2f, 8f, 0.4f, out var p)) continue;
            var bush = LowPolyPrimitives.BuildBush(res, p, rng.Next(), new Color(0.45f, 0.62f, 0.25f), false);
            var node = bush.AddComponent<HarvestableNode>();
            node.Setup("Fiber Bush", 2, ToolClass.None, 0, 4, 70f,
                new[] { (ItemId.Fiber, 2) });
        }

        // Berry bushes (hand)
        for (int i = 0; i < 32; i++)
        {
            if (!RandomGround(1.2f, 7f, 0.4f, out var p)) continue;
            var bush = LowPolyPrimitives.BuildBush(res, p, rng.Next(), new Color(0.2f, 0.5f, 0.22f), true);
            var node = bush.AddComponent<HarvestableNode>();
            node.Setup("Berry Bush", 2, ToolClass.None, 0, 4, 80f,
                new[] { (ItemId.Berry, 2) });
        }

        // Beach stick piles (starter wood, hand)
        for (int i = 0; i < 34; i++)
        {
            if (!RandomGround(0.3f, 1.4f, 0.35f, out var p)) continue;
            var pile = LowPolyPrimitives.BuildPile(res, p, rng.Next(), true);
            var node = pile.AddComponent<HarvestableNode>();
            node.Setup("Driftwood", 1, ToolClass.None, 0, 3, 50f,
                new[] { (ItemId.Wood, 1) });
        }

        // Beach stone piles (starter stone, hand)
        for (int i = 0; i < 34; i++)
        {
            if (!RandomGround(0.3f, 1.4f, 0.35f, out var p)) continue;
            var pile = LowPolyPrimitives.BuildPile(res, p, rng.Next(), false);
            var node = pile.AddComponent<HarvestableNode>();
            node.Setup("Loose Stones", 1, ToolClass.None, 0, 3, 50f,
                new[] { (ItemId.Stone, 1) });
        }
    }
}
