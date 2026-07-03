using UnityEngine;

public interface IInteractable
{
    string Prompt { get; }
    void Interact();
}

// Placeable structure builders + behaviors: campfire (cooking), shelter
// (respawn point + sleep), water collector (drinking).
public static class StructureBuilder
{
    public static GameObject Build(ItemId id, Vector3 pos, float yaw)
    {
        GameObject go = null;
        switch (id)
        {
            case ItemId.Campfire: go = Campfire.Build(pos); break;
            case ItemId.Shelter: go = Shelter.Build(pos, yaw); break;
            case ItemId.WaterCollector: go = WaterCollector.Build(pos); break;
        }
        return go;
    }

    // Ghost preview for placement mode (visual only, no colliders/behaviors).
    public static GameObject BuildGhost(ItemId id)
    {
        var go = Build(id, Vector3.zero, 0);
        if (go == null) return null;
        // DestroyImmediate: a deferred Destroy would let behaviors like
        // Shelter.Start run once (e.g. setting the respawn point from a ghost).
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(mb);
        foreach (var col in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
        foreach (var light in go.GetComponentsInChildren<Light>()) Object.DestroyImmediate(light);
        LowPolyPrimitives.SetMaterialRecursive(go, LowPolyPrimitives.TransparentMat(new Color(0.4f, 1f, 0.5f, 0.4f)));
        return go;
    }
}

public class Campfire : MonoBehaviour, IInteractable
{
    float fuel;
    float cookTimer;
    Light fireLight;
    GameObject flame;

    public static GameObject Build(Vector3 pos)
    {
        var root = new GameObject("Campfire");
        root.transform.position = pos;
        var stoneMat = LowPolyPrimitives.Mat(new Color(0.5f, 0.5f, 0.54f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2f / 6f;
            LowPolyPrimitives.MeshGO("Stone", LowPolyPrimitives.Blob(100 + i, 0.14f, new Vector3(1, 0.8f, 1), 0.3f),
                stoneMat, root.transform, new Vector3(Mathf.Cos(a) * 0.45f, 0.06f, Mathf.Sin(a) * 0.45f),
                Vector3.zero, Vector3.one);
        }
        var woodMat = LowPolyPrimitives.Mat(new Color(0.45f, 0.3f, 0.16f));
        for (int i = 0; i < 3; i++)
        {
            LowPolyPrimitives.MeshGO("Log", LowPolyPrimitives.Tube(0.05f, 0.04f, 0.5f, 5), woodMat,
                root.transform, new Vector3(0, 0.08f, 0), new Vector3(70f, i * 120f, 0), Vector3.one);
        }

        var fire = root.AddComponent<Campfire>();

        var flameMat = LowPolyPrimitives.EmissiveMat(new Color(1f, 0.55f, 0.15f), new Color(1.4f, 0.6f, 0.1f));
        fire.flame = LowPolyPrimitives.MeshGO("Flame", LowPolyPrimitives.Tube(0.16f, 0f, 0.45f, 6), flameMat,
            root.transform, new Vector3(0, 0.12f, 0), Vector3.zero, Vector3.one);
        fire.flame.SetActive(false);

        var lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0, 0.6f, 0);
        fire.fireLight = lightGo.AddComponent<Light>();
        fire.fireLight.type = LightType.Point;
        fire.fireLight.color = new Color(1f, 0.62f, 0.25f);
        fire.fireLight.range = 12f;
        fire.fireLight.intensity = 0f;

        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.7f;
        col.center = new Vector3(0, 0.3f, 0);

        return root;
    }

    public bool Burning => fuel > 0f;

    public string Prompt
    {
        get
        {
            var gm = GameManager.I;
            if (!Burning)
            {
                return gm.inventory.Has(ItemId.Wood) ? "Campfire: add wood to light" : "Campfire: needs wood";
            }
            string s = $"Campfire burning ({Mathf.CeilToInt(fuel)}s)";
            if (gm.inventory.Has(ItemId.RawMeat)) s += " - cooking...";
            else if (gm.inventory.Has(ItemId.Wood)) s += " - add wood";
            return s;
        }
    }

    public void Interact()
    {
        var gm = GameManager.I;
        if (gm.inventory.Remove(ItemId.Wood))
        {
            bool wasLit = Burning;
            fuel += 75f;
            FloatingText.Show(wasLit ? "+Fuel" : "Fire lit!", transform.position + Vector3.up, new Color(1f, 0.7f, 0.3f));
            if (!wasLit) gm.progression.AddXp(5);
        }
    }

    void Update()
    {
        if (Burning)
        {
            fuel -= Time.deltaTime;
            float flicker = 1f + Mathf.Sin(Time.time * 9f) * 0.15f + Mathf.Sin(Time.time * 23f) * 0.08f;
            fireLight.intensity = 1.6f * flicker;
            flame.SetActive(true);
            flame.transform.localScale = new Vector3(flicker, 1f + (flicker - 1f) * 2f, flicker);

            // Auto-cook raw meat while the player is nearby
            var gm = GameManager.I;
            if (gm != null && gm.player != null
                && Vector3.Distance(gm.player.transform.position, transform.position) < 4f
                && gm.inventory.Has(ItemId.RawMeat))
            {
                cookTimer += Time.deltaTime;
                if (cookTimer >= 6f)
                {
                    cookTimer = 0f;
                    gm.inventory.Remove(ItemId.RawMeat);
                    gm.inventory.Add(ItemId.CookedMeat);
                    gm.progression.AddXp(8);
                    FloatingText.Show("Cooked meat!", transform.position + Vector3.up, new Color(1f, 0.85f, 0.5f));
                }
            }
            else
            {
                cookTimer = 0f;
            }
        }
        else
        {
            fireLight.intensity = 0f;
            flame.SetActive(false);
        }
    }
}

public class Shelter : MonoBehaviour, IInteractable
{
    public static GameObject Build(Vector3 pos, float yaw)
    {
        var root = new GameObject("Shelter");
        root.transform.position = pos;
        root.transform.eulerAngles = new Vector3(0, yaw, 0);

        var woodMat = LowPolyPrimitives.Mat(new Color(0.55f, 0.4f, 0.22f));
        var leafMat = LowPolyPrimitives.Mat(new Color(0.55f, 0.6f, 0.3f));

        // A-frame lean-to
        LowPolyPrimitives.Box("RoofL", root.transform, new Vector3(-0.75f, 0.85f, 0), new Vector3(0, 0, 50f),
            new Vector3(0.06f, 2.2f, 2.2f), leafMat);
        LowPolyPrimitives.Box("RoofR", root.transform, new Vector3(0.75f, 0.85f, 0), new Vector3(0, 0, -50f),
            new Vector3(0.06f, 2.2f, 2.2f), leafMat);
        LowPolyPrimitives.MeshGO("Ridge", LowPolyPrimitives.Tube(0.06f, 0.06f, 2.4f, 5), woodMat,
            root.transform, new Vector3(0, 1.55f, -1.2f), new Vector3(90, 0, 0), Vector3.one);
        for (int i = 0; i < 2; i++)
        {
            float z = i == 0 ? -1.0f : 1.0f;
            LowPolyPrimitives.MeshGO("PoleL", LowPolyPrimitives.Tube(0.05f, 0.04f, 1.7f, 5), woodMat,
                root.transform, new Vector3(-0.7f, 0, z), new Vector3(0, 0, -28f), Vector3.one);
            LowPolyPrimitives.MeshGO("PoleR", LowPolyPrimitives.Tube(0.05f, 0.04f, 1.7f, 5), woodMat,
                root.transform, new Vector3(0.7f, 0, z), new Vector3(0, 0, 28f), Vector3.one);
        }

        root.AddComponent<Shelter>();
        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.8f, 0);
        col.size = new Vector3(2f, 1.6f, 2.4f);
        col.isTrigger = false;

        return root;
    }

    public string Prompt
    {
        get
        {
            var gm = GameManager.I;
            if (gm.day.IsNight) return "Shelter: sleep until morning";
            return "Shelter (respawn point set here)";
        }
    }

    void Start()
    {
        if (GameManager.I != null)
        {
            GameManager.I.respawnPoint = transform.position + transform.forward * 1.6f + Vector3.up * 0.3f;
        }
    }

    public void Interact()
    {
        var gm = GameManager.I;
        gm.respawnPoint = transform.position + transform.forward * 1.6f + Vector3.up * 0.3f;
        if (gm.day.IsNight)
        {
            gm.day.SkipToMorning();
            gm.stats.Health = Mathf.Min(PlayerStats.Max, gm.stats.Health + 25f);
            FloatingText.Show("Slept until morning", transform.position + Vector3.up * 1.8f, new Color(0.7f, 0.8f, 1f));
        }
        else
        {
            FloatingText.Show("Respawn point set", transform.position + Vector3.up * 1.8f, new Color(0.7f, 1f, 0.7f));
        }
    }
}

public class WaterCollector : MonoBehaviour, IInteractable
{
    float stored; // 0..100

    public static GameObject Build(Vector3 pos)
    {
        var root = new GameObject("WaterCollector");
        root.transform.position = pos;

        var woodMat = LowPolyPrimitives.Mat(new Color(0.6f, 0.45f, 0.28f));
        LowPolyPrimitives.MeshGO("Barrel", LowPolyPrimitives.Tube(0.35f, 0.4f, 0.7f, 8), woodMat,
            root.transform, Vector3.zero, Vector3.zero, Vector3.one);
        var waterMat = LowPolyPrimitives.TransparentMat(new Color(0.25f, 0.55f, 0.8f, 0.85f));
        LowPolyPrimitives.MeshGO("WaterTop", LowPolyPrimitives.Tube(0.34f, 0.34f, 0.03f, 8), waterMat,
            root.transform, new Vector3(0, 0.66f, 0), Vector3.zero, Vector3.one);

        root.AddComponent<WaterCollector>();
        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.6f;
        col.center = new Vector3(0, 0.4f, 0);

        return root;
    }

    public string Prompt => stored >= 25f
        ? $"Water Collector ({Mathf.FloorToInt(stored)}%): drink"
        : $"Water Collector ({Mathf.FloorToInt(stored)}%): filling...";

    public void Interact()
    {
        if (stored < 25f) return;
        stored -= 25f;
        GameManager.I.stats.DrinkWater(32f);
        FloatingText.Show("Refreshing!", transform.position + Vector3.up, new Color(0.5f, 0.8f, 1f));
    }

    void Update()
    {
        stored = Mathf.Min(100f, stored + Time.deltaTime * (100f / 90f)); // full in ~90s
    }
}
