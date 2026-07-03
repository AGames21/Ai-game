using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Runtime builders for flat-shaded low-poly meshes and shared materials.
public static class LowPolyPrimitives
{
    static readonly Dictionary<Color, Material> matCache = new Dictionary<Color, Material>();

    public static Material Mat(Color c)
    {
        if (matCache.TryGetValue(c, out var m)) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", 0.12f);
        m.SetFloat("_Metallic", 0f);
        matCache[c] = m;
        return m;
    }

    public static Material EmissiveMat(Color c, Color emission)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", 0.1f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        return m;
    }

    public static Material TransparentMat(Color c)
    {
        var m = new Material(Shader.Find("Standard"));
        m.SetFloat("_Mode", 3f);
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        m.color = c;
        return m;
    }

    // --- Triangle-soup mesh builder (flat shading via per-face vertices) ---

    public class Builder
    {
        public readonly List<Vector3> verts = new List<Vector3>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            verts.Add(a); verts.Add(b); verts.Add(c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(a, b, c);
            Tri(a, c, d);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            var idx = new int[verts.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            mesh.SetTriangles(idx, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // Cylinder/cone. rTop = 0 gives a cone.
    public static Mesh Tube(float rBottom, float rTop, float height, int sides, string name = "Tube")
    {
        var b = new Builder();
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides;
            float a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 b0 = new Vector3(Mathf.Cos(a0) * rBottom, 0, Mathf.Sin(a0) * rBottom);
            Vector3 b1 = new Vector3(Mathf.Cos(a1) * rBottom, 0, Mathf.Sin(a1) * rBottom);
            Vector3 t0 = new Vector3(Mathf.Cos(a0) * rTop, height, Mathf.Sin(a0) * rTop);
            Vector3 t1 = new Vector3(Mathf.Cos(a1) * rTop, height, Mathf.Sin(a1) * rTop);
            if (rTop > 0.001f) b.Quad(b0, t0, t1, b1);
            else b.Tri(b0, new Vector3(0, height, 0), b1);
            // bottom cap
            if (rBottom > 0.001f) b.Tri(b1, Vector3.zero, b0);
            // top cap
            if (rTop > 0.001f) b.Tri(t0, new Vector3(0, height, 0), t1);
        }
        return b.Build(name);
    }

    // Jittered icosahedron: rocks, canopies, boulders.
    static readonly Vector3[] icoVerts;
    static readonly int[] icoTris;

    static LowPolyPrimitives()
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        icoVerts = new[]
        {
            new Vector3(-1,  t, 0), new Vector3(1,  t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1,  t), new Vector3(0, 1,  t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3( t, 0, -1), new Vector3( t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        for (int i = 0; i < icoVerts.Length; i++) icoVerts[i] = icoVerts[i].normalized;
        icoTris = new[]
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
    }

    public static Mesh Blob(int seed, float radius, Vector3 stretch, float jitter = 0.25f, string name = "Blob")
    {
        var rng = new System.Random(seed);
        var jittered = new Vector3[icoVerts.Length];
        for (int i = 0; i < icoVerts.Length; i++)
        {
            float r = radius * (1f + ((float)rng.NextDouble() * 2f - 1f) * jitter);
            var v = icoVerts[i] * r;
            jittered[i] = Vector3.Scale(v, stretch);
        }
        var b = new Builder();
        for (int i = 0; i < icoTris.Length; i += 3)
        {
            b.Tri(jittered[icoTris[i]], jittered[icoTris[i + 1]], jittered[icoTris[i + 2]]);
        }
        return b.Build(name);
    }

    // --- GameObject helpers ---

    public static GameObject MeshGO(string name, Mesh mesh, Material mat, Transform parent,
        Vector3 localPos, Vector3 localEuler, Vector3 localScale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localEulerAngles = localEuler;
        go.transform.localScale = localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 localEuler,
        Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localEulerAngles = localEuler;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public static void SetMaterialRecursive(GameObject go, Material mat)
    {
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = new Material[mr.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            mr.sharedMaterials = mats;
        }
    }

    // --- Composite visual builders ---

    public static GameObject BuildTree(Transform parent, Vector3 pos, int seed)
    {
        var rng = new System.Random(seed);
        var root = new GameObject("Tree");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        float h = 2.6f + (float)rng.NextDouble() * 1.4f;
        var trunkMat = Mat(new Color(0.42f, 0.28f, 0.15f));
        MeshGO("Trunk", Tube(0.22f, 0.15f, h, 6), trunkMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);
        var leafMat = Mat(new Color(0.18f + (float)rng.NextDouble() * 0.1f, 0.5f + (float)rng.NextDouble() * 0.15f, 0.2f));
        MeshGO("Canopy", Blob(seed + 1, 1.3f, new Vector3(1f, 0.85f, 1f), 0.3f), leafMat,
            root.transform, new Vector3(0, h + 0.6f, 0), Vector3.zero, Vector3.one);
        var col = root.AddComponent<CapsuleCollider>();
        col.height = h + 1.5f;
        col.radius = 0.35f;
        col.center = new Vector3(0, (h + 1.5f) * 0.5f, 0);
        return root;
    }

    public static GameObject BuildPalm(Transform parent, Vector3 pos, int seed)
    {
        var rng = new System.Random(seed);
        var root = new GameObject("Palm");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        float h = 3.5f + (float)rng.NextDouble() * 1.2f;
        var trunkMat = Mat(new Color(0.55f, 0.42f, 0.26f));
        var trunk = MeshGO("Trunk", Tube(0.18f, 0.12f, h, 6), trunkMat, root.transform, Vector3.zero, Vector3.zero, Vector3.one);
        trunk.transform.localEulerAngles = new Vector3((float)rng.NextDouble() * 10f - 5f, 0, (float)rng.NextDouble() * 10f - 5f);
        var frondMat = Mat(new Color(0.25f, 0.6f, 0.25f));
        int fronds = 5 + rng.Next(3);
        for (int i = 0; i < fronds; i++)
        {
            float yaw = i * 360f / fronds + (float)rng.NextDouble() * 20f;
            MeshGO("Frond", Tube(0.35f, 0f, 1.8f, 4), frondMat, root.transform,
                new Vector3(0, h, 0), new Vector3(115f, yaw, 0), new Vector3(0.5f, 1f, 1.2f));
        }
        var col = root.AddComponent<CapsuleCollider>();
        col.height = h + 1f;
        col.radius = 0.3f;
        col.center = new Vector3(0, (h + 1f) * 0.5f, 0);
        return root;
    }

    public static GameObject BuildRock(Transform parent, Vector3 pos, int seed, float radius)
    {
        var root = new GameObject("Rock");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        var mat = Mat(new Color(0.5f, 0.5f, 0.54f));
        MeshGO("RockMesh", Blob(seed, radius, new Vector3(1f, 0.7f, 1f), 0.35f), mat,
            root.transform, new Vector3(0, radius * 0.3f, 0), new Vector3(0, seed % 360, 0), Vector3.one);
        var col = root.AddComponent<SphereCollider>();
        col.radius = radius * 0.9f;
        col.center = new Vector3(0, radius * 0.3f, 0);
        return root;
    }

    public static GameObject BuildBush(Transform parent, Vector3 pos, int seed, Color leaf, bool berries)
    {
        var root = new GameObject(berries ? "BerryBush" : "FiberBush");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        MeshGO("Leaves", Blob(seed, 0.55f, new Vector3(1f, 0.7f, 1f), 0.3f), Mat(leaf),
            root.transform, new Vector3(0, 0.3f, 0), Vector3.zero, Vector3.one);
        if (berries)
        {
            var berryMat = Mat(new Color(0.8f, 0.15f, 0.35f));
            var rng = new System.Random(seed);
            for (int i = 0; i < 5; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                MeshGO("Berry", Blob(seed + i + 2, 0.07f, Vector3.one, 0.2f), berryMat, root.transform,
                    new Vector3(Mathf.Cos(a) * 0.4f, 0.35f + (float)rng.NextDouble() * 0.25f, Mathf.Sin(a) * 0.4f),
                    Vector3.zero, Vector3.one);
            }
        }
        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.6f;
        col.center = new Vector3(0, 0.35f, 0);
        return root;
    }

    public static GameObject BuildPile(Transform parent, Vector3 pos, int seed, bool sticks)
    {
        var root = new GameObject(sticks ? "StickPile" : "StonePile");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        var rng = new System.Random(seed);
        if (sticks)
        {
            var mat = Mat(new Color(0.5f, 0.36f, 0.2f));
            for (int i = 0; i < 3; i++)
            {
                MeshGO("Stick", Tube(0.04f, 0.03f, 0.7f, 5), mat, root.transform,
                    new Vector3((float)rng.NextDouble() * 0.3f - 0.15f, 0.03f, (float)rng.NextDouble() * 0.3f - 0.15f),
                    new Vector3(88f, (float)rng.NextDouble() * 360f, 0), Vector3.one);
            }
        }
        else
        {
            var mat = Mat(new Color(0.56f, 0.56f, 0.6f));
            for (int i = 0; i < 3; i++)
            {
                MeshGO("Pebble", Blob(seed + i, 0.14f, new Vector3(1f, 0.7f, 1f), 0.3f), mat, root.transform,
                    new Vector3((float)rng.NextDouble() * 0.35f - 0.17f, 0.06f, (float)rng.NextDouble() * 0.35f - 0.17f),
                    Vector3.zero, Vector3.one);
            }
        }
        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.45f;
        col.center = new Vector3(0, 0.15f, 0);
        return root;
    }

    public static GameObject BuildItemVisual(ItemId id, Transform parent)
    {
        var def = ItemDatabase.Get(id);
        var color = def != null ? def.color : Color.white;
        var root = new GameObject("ItemVisual");
        root.transform.SetParent(parent, false);
        switch (id)
        {
            case ItemId.Wood:
                MeshGO("V", Tube(0.06f, 0.05f, 0.5f, 5), Mat(color), root.transform,
                    new Vector3(0, 0.05f, 0), new Vector3(90, 0, 0), Vector3.one);
                break;
            case ItemId.Plank:
                Box("V", root.transform, new Vector3(0, 0.04f, 0), Vector3.zero, new Vector3(0.5f, 0.06f, 0.18f), Mat(color));
                break;
            case ItemId.Rope:
                MeshGO("V", Tube(0.1f, 0.1f, 0.08f, 8), Mat(color), root.transform, Vector3.zero, Vector3.zero, Vector3.one);
                break;
            case ItemId.Stone:
                MeshGO("V", Blob(id.GetHashCode(), 0.12f, Vector3.one, 0.3f), Mat(color), root.transform,
                    new Vector3(0, 0.1f, 0), Vector3.zero, Vector3.one);
                break;
            default:
                MeshGO("V", Blob(id.GetHashCode(), 0.11f, Vector3.one, 0.2f), Mat(color), root.transform,
                    new Vector3(0, 0.1f, 0), Vector3.zero, Vector3.one);
                break;
        }
        return root;
    }

    public static GameObject BuildToolVisual(ItemId id, Transform parent)
    {
        var root = new GameObject("Tool_" + id);
        root.transform.SetParent(parent, false);
        var woodMat = Mat(new Color(0.55f, 0.4f, 0.22f));
        var stoneMat = Mat(new Color(0.55f, 0.55f, 0.6f));
        switch (id)
        {
            case ItemId.WoodenAxe:
            case ItemId.StoneAxe:
            {
                var head = id == ItemId.WoodenAxe ? Mat(new Color(0.45f, 0.32f, 0.18f)) : stoneMat;
                MeshGO("Handle", Tube(0.02f, 0.018f, 0.45f, 6), woodMat, root.transform, Vector3.zero, new Vector3(90, 0, 0), Vector3.one);
                Box("Head", root.transform, new Vector3(0.05f, 0, 0.42f), Vector3.zero, new Vector3(0.14f, 0.03f, 0.1f), head);
                break;
            }
            case ItemId.StonePickaxe:
                MeshGO("Handle", Tube(0.02f, 0.018f, 0.45f, 6), woodMat, root.transform, Vector3.zero, new Vector3(90, 0, 0), Vector3.one);
                MeshGO("Pick1", Tube(0.03f, 0f, 0.16f, 5), stoneMat, root.transform, new Vector3(0, 0, 0.42f), new Vector3(0, 0, -90), Vector3.one);
                MeshGO("Pick2", Tube(0.03f, 0f, 0.16f, 5), stoneMat, root.transform, new Vector3(0, 0, 0.42f), new Vector3(0, 0, 90), Vector3.one);
                break;
            case ItemId.Spear:
                MeshGO("Shaft", Tube(0.016f, 0.014f, 1.1f, 6), woodMat, root.transform, new Vector3(0, 0, -0.3f), new Vector3(90, 0, 0), Vector3.one);
                MeshGO("Tip", Tube(0.035f, 0f, 0.15f, 5), stoneMat, root.transform, new Vector3(0, 0, 0.8f), new Vector3(90, 0, 0), Vector3.one);
                break;
        }
        return root;
    }
}
