using UnityEngine;

// A dropped item in the world; falls, settles, then can be picked up by walking near it.
public class WorldItem : MonoBehaviour
{
    public ItemId itemId;
    public int count = 1;

    float settleTimer = 2.5f;
    Rigidbody rb;

    public static WorldItem Spawn(ItemId id, int count, Vector3 pos)
    {
        var go = new GameObject("Item_" + id);
        go.transform.position = pos;
        var wi = go.AddComponent<WorldItem>();
        wi.itemId = id;
        wi.count = count;

        LowPolyPrimitives.BuildItemVisual(id, go.transform);

        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.14f;
        col.center = new Vector3(0, 0.1f, 0);

        wi.rb = go.AddComponent<Rigidbody>();
        wi.rb.mass = 0.5f;
        wi.rb.linearVelocity = new Vector3(Random.Range(-1f, 1f), 2f, Random.Range(-1f, 1f));
        return wi;
    }

    void Update()
    {
        if (rb != null && !rb.isKinematic)
        {
            settleTimer -= Time.deltaTime;
            if (settleTimer <= 0f || rb.linearVelocity.sqrMagnitude < 0.01f)
            {
                rb.isKinematic = true;
            }
        }

        var gm = GameManager.I;
        if (gm == null || gm.player == null) return;

        // Sank below the world safety net
        if (transform.position.y < -20f) { Destroy(gameObject); return; }

        float dist = PickupDistance(gm);
        if (dist < 1.1f)
        {
            gm.inventory.Add(itemId, count);
            gm.progression.AddXp(1);
            FloatingText.Show($"+{count} {ItemDatabase.NameOf(itemId)}", transform.position + Vector3.up * 0.4f,
                new Color(0.85f, 1f, 0.85f));
            Destroy(gameObject);
        }
    }

    float PickupDistance(GameManager gm)
    {
        var p = gm.player;
        float d = Vector3.Distance(transform.position, p.transform.position + Vector3.up * 0.5f);
        if (p.leftHand != null) d = Mathf.Min(d, Vector3.Distance(transform.position, p.leftHand.transform.position));
        if (p.rightHand != null) d = Mathf.Min(d, Vector3.Distance(transform.position, p.rightHand.transform.position));
        return d;
    }
}
