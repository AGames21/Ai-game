using UnityEngine;

// A tree/rock/bush that can be hit for resources, depletes, and respawns.
public class HarvestableNode : MonoBehaviour
{
    public string displayName;
    public int maxHp;
    public ToolClass requiredClass;
    public int requiredTier;
    public int xpOnDeplete;
    public float respawnSeconds;
    public (ItemId id, int n)[] drops;

    int hp;
    float punchT;
    Vector3 baseScale;

    public void Setup(string name, int hitPoints, ToolClass toolClass, int tier, int xp,
        float respawn, (ItemId, int)[] dropTable)
    {
        displayName = name;
        maxHp = hitPoints;
        hp = hitPoints;
        requiredClass = toolClass;
        requiredTier = tier;
        xpOnDeplete = xp;
        respawnSeconds = respawn;
        drops = dropTable;
        baseScale = transform.localScale;
    }

    public void Hit(ToolClass toolClass, int tier, int power, Vector3 hitFrom)
    {
        if (hp <= 0) return;

        if (requiredClass != ToolClass.None && (toolClass != requiredClass || tier < requiredTier))
        {
            string toolName = requiredClass == ToolClass.Axe ? "an axe" : "a pickaxe";
            FloatingText.Show($"Need {toolName}", transform.position + Vector3.up * 1.4f, new Color(1f, 0.5f, 0.3f));
            return;
        }

        hp -= Mathf.Max(1, power);
        punchT = 0.25f;
        FloatingText.Show("*", transform.position + Vector3.up * 1.2f, Color.white);

        if (hp <= 0) Deplete(hitFrom);
    }

    void Deplete(Vector3 hitFrom)
    {
        var gm = GameManager.I;
        foreach (var (id, n) in drops)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 scatter = new Vector3(Random.Range(-0.7f, 0.7f), 0.9f, Random.Range(-0.7f, 0.7f));
                WorldItem.Spawn(id, 1, transform.position + scatter);
            }
        }
        if (gm != null)
        {
            gm.progression.AddXp(xpOnDeplete);
            FloatingText.Show($"+{xpOnDeplete} XP", transform.position + Vector3.up * 1.6f, new Color(0.6f, 0.9f, 1f));
            gm.RunAfter(respawnSeconds, () => { if (this != null) Respawn(); });
        }
        gameObject.SetActive(false);
    }

    void Respawn()
    {
        hp = maxHp;
        transform.localScale = baseScale;
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (punchT > 0f)
        {
            punchT -= Time.deltaTime;
            float s = 1f + Mathf.Sin(punchT * 40f) * 0.06f * (punchT / 0.25f);
            transform.localScale = baseScale * s;
            if (punchT <= 0f) transform.localScale = baseScale;
        }
    }
}
