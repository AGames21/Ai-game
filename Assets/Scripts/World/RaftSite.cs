using System.Collections.Generic;
using UnityEngine;

// The escape raft build site: deposit planks and rope, then set sail to win.
public class RaftSite : MonoBehaviour, IInteractable
{
    public const int RequiredLevel = 5;

    static readonly (ItemId id, int n)[] Required = { (ItemId.Plank, 10), (ItemId.Rope, 6) };

    readonly Dictionary<ItemId, int> deposited = new Dictionary<ItemId, int>();
    readonly List<GameObject> deckPlanks = new List<GameObject>();
    GameObject mast;

    public static RaftSite Create(Vector3 pos)
    {
        var root = new GameObject("RaftSite");
        root.transform.position = pos;
        // Face the raft out to sea (away from island center)
        Vector3 seaward = pos;
        seaward.y = 0;
        if (seaward.sqrMagnitude > 0.01f)
        {
            root.transform.rotation = Quaternion.LookRotation(seaward.normalized);
        }

        var woodMat = LowPolyPrimitives.Mat(new Color(0.5f, 0.36f, 0.2f));

        // Two base logs always visible so the site is findable
        LowPolyPrimitives.MeshGO("Log1", LowPolyPrimitives.Tube(0.12f, 0.12f, 3f, 6), woodMat,
            root.transform, new Vector3(-0.9f, 0.1f, -1.5f), new Vector3(90, 0, 0), Vector3.one);
        LowPolyPrimitives.MeshGO("Log2", LowPolyPrimitives.Tube(0.12f, 0.12f, 3f, 6), woodMat,
            root.transform, new Vector3(0.9f, 0.1f, -1.5f), new Vector3(90, 0, 0), Vector3.one);

        // Marker flag
        var poleMat = LowPolyPrimitives.Mat(new Color(0.4f, 0.3f, 0.2f));
        LowPolyPrimitives.MeshGO("FlagPole", LowPolyPrimitives.Tube(0.03f, 0.02f, 2.6f, 5), poleMat,
            root.transform, new Vector3(-1.6f, 0, -1.6f), Vector3.zero, Vector3.one);
        LowPolyPrimitives.Box("Flag", root.transform, new Vector3(-1.35f, 2.35f, -1.6f), Vector3.zero,
            new Vector3(0.5f, 0.3f, 0.02f), LowPolyPrimitives.Mat(new Color(0.9f, 0.25f, 0.2f)));

        var site = root.AddComponent<RaftSite>();

        // Deck planks appear as materials are deposited
        var plankMat = LowPolyPrimitives.Mat(new Color(0.75f, 0.58f, 0.35f));
        for (int i = 0; i < 8; i++)
        {
            var plank = LowPolyPrimitives.Box("Deck" + i, root.transform,
                new Vector3(0, 0.24f, -2.6f + i * 0.32f), Vector3.zero,
                new Vector3(2.2f, 0.06f, 0.3f), plankMat);
            plank.SetActive(false);
            site.deckPlanks.Add(plank);
        }

        var mastMat = LowPolyPrimitives.Mat(new Color(0.55f, 0.42f, 0.26f));
        site.mast = new GameObject("Mast");
        site.mast.transform.SetParent(root.transform, false);
        site.mast.transform.localPosition = new Vector3(0, 0.25f, -1.5f);
        LowPolyPrimitives.MeshGO("Pole", LowPolyPrimitives.Tube(0.06f, 0.04f, 2.8f, 6), mastMat,
            site.mast.transform, Vector3.zero, Vector3.zero, Vector3.one);
        LowPolyPrimitives.Box("Sail", site.mast.transform, new Vector3(0, 1.9f, 0.02f), Vector3.zero,
            new Vector3(1.6f, 1.2f, 0.03f), LowPolyPrimitives.Mat(new Color(0.92f, 0.9f, 0.82f)));
        site.mast.SetActive(false);

        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.6f, -1.5f);
        col.size = new Vector3(3.5f, 1.4f, 3.5f);

        return site;
    }

    int DepositedCount(ItemId id) => deposited.TryGetValue(id, out var c) ? c : 0;

    public bool IsComplete
    {
        get
        {
            foreach (var (id, n) in Required)
            {
                if (DepositedCount(id) < n) return false;
            }
            return true;
        }
    }

    public string Prompt
    {
        get
        {
            var gm = GameManager.I;
            if (IsComplete) return "Raft complete! SET SAIL to escape";
            if (gm.progression.Level < RequiredLevel)
            {
                return $"Escape raft (requires Level {RequiredLevel})";
            }
            var parts = new List<string>();
            foreach (var (id, n) in Required)
            {
                parts.Add($"{DepositedCount(id)}/{n} {ItemDatabase.NameOf(id)}");
            }
            return "Raft: deposit materials (" + string.Join(", ", parts) + ")";
        }
    }

    public void Interact()
    {
        var gm = GameManager.I;
        if (IsComplete)
        {
            gm.Win();
            return;
        }
        if (gm.progression.Level < RequiredLevel)
        {
            FloatingText.Show($"Reach Level {RequiredLevel} first!", transform.position + Vector3.up * 2f, new Color(1f, 0.6f, 0.3f));
            return;
        }

        int depositedNow = 0;
        foreach (var (id, need) in Required)
        {
            int missing = need - DepositedCount(id);
            while (missing > 0 && gm.inventory.Remove(id))
            {
                deposited[id] = DepositedCount(id) + 1;
                missing--;
                depositedNow++;
                gm.progression.AddXp(2);
            }
        }

        if (depositedNow > 0)
        {
            FloatingText.Show($"Deposited {depositedNow} materials", transform.position + Vector3.up * 2f, new Color(0.7f, 1f, 0.7f));
            UpdateVisual();
        }
        else
        {
            FloatingText.Show("Bring planks and rope", transform.position + Vector3.up * 2f, new Color(1f, 0.8f, 0.4f));
        }
    }

    void UpdateVisual()
    {
        int total = 0, need = 0;
        foreach (var (id, n) in Required) { total += DepositedCount(id); need += n; }
        float t = need > 0 ? (float)total / need : 0f;
        int planksVisible = Mathf.RoundToInt(t * deckPlanks.Count);
        for (int i = 0; i < deckPlanks.Count; i++) deckPlanks[i].SetActive(i < planksVisible);
        mast.SetActive(IsComplete);
    }
}
