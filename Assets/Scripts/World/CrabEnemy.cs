using UnityEngine;

// Beach crab: wanders, chases the player when close, pinches. Drops meat.
public class CrabEnemy : MonoBehaviour
{
    float hp = 40f;
    Vector3 wanderTarget;
    float retargetTimer;
    float attackCooldown;
    float flashTimer;
    MeshRenderer[] renderers;
    Color[] baseColors;

    const float AggroRange = 7f;
    const float AttackRange = 1.5f;
    const float WanderSpeed = 1.1f;
    const float ChaseSpeed = 2.6f;

    public static CrabEnemy Spawn(Vector3 pos)
    {
        var root = new GameObject("Crab");
        root.transform.position = pos;

        var bodyMat = LowPolyPrimitives.Mat(new Color(0.85f, 0.35f, 0.2f));
        LowPolyPrimitives.MeshGO("Body", LowPolyPrimitives.Blob(Random.Range(0, 9999), 0.28f, new Vector3(1.3f, 0.55f, 1f), 0.2f),
            bodyMat, root.transform, new Vector3(0, 0.2f, 0), Vector3.zero, Vector3.one);
        LowPolyPrimitives.Box("ClawL", root.transform, new Vector3(-0.32f, 0.18f, 0.25f), new Vector3(0, -20, 0),
            new Vector3(0.16f, 0.1f, 0.24f), bodyMat);
        LowPolyPrimitives.Box("ClawR", root.transform, new Vector3(0.32f, 0.18f, 0.25f), new Vector3(0, 20, 0),
            new Vector3(0.16f, 0.1f, 0.24f), bodyMat);
        var legMat = LowPolyPrimitives.Mat(new Color(0.7f, 0.28f, 0.16f));
        for (int i = 0; i < 3; i++)
        {
            float z = -0.15f + i * 0.15f;
            LowPolyPrimitives.MeshGO("LegL", LowPolyPrimitives.Tube(0.02f, 0.015f, 0.3f, 4), legMat,
                root.transform, new Vector3(-0.25f, 0.18f, z), new Vector3(0, 0, 115f), Vector3.one);
            LowPolyPrimitives.MeshGO("LegR", LowPolyPrimitives.Tube(0.02f, 0.015f, 0.3f, 4), legMat,
                root.transform, new Vector3(0.25f, 0.18f, z), new Vector3(0, 0, -115f), Vector3.one);
        }

        var crab = root.AddComponent<CrabEnemy>();
        var col = root.AddComponent<SphereCollider>();
        col.radius = 0.4f;
        col.center = new Vector3(0, 0.2f, 0);

        crab.renderers = root.GetComponentsInChildren<MeshRenderer>();
        crab.baseColors = new Color[crab.renderers.Length];
        for (int i = 0; i < crab.renderers.Length; i++)
        {
            crab.baseColors[i] = crab.renderers[i].sharedMaterial.color;
        }
        crab.wanderTarget = pos;
        return crab;
    }

    public void TakeHit(float damage, Vector3 from)
    {
        hp -= damage;
        flashTimer = 0.15f;
        FloatingText.Show($"-{Mathf.RoundToInt(damage)}", transform.position + Vector3.up * 0.7f, new Color(1f, 0.4f, 0.4f));
        if (hp <= 0f) Die();
    }

    void Die()
    {
        var gm = GameManager.I;
        WorldItem.Spawn(ItemId.RawMeat, 1, transform.position + Vector3.up * 0.4f);
        WorldItem.Spawn(ItemId.RawMeat, 1, transform.position + Vector3.up * 0.6f);
        if (gm != null)
        {
            gm.progression.AddXp(20);
            FloatingText.Show("+20 XP", transform.position + Vector3.up, new Color(0.6f, 0.9f, 1f));
            Vector3 pos = transform.position;
            gm.RunAfter(75f, () => TrySpawnReplacement(pos));
        }
        Destroy(gameObject);
    }

    static void TrySpawnReplacement(Vector3 near)
    {
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;
        Vector2 off = Random.insideUnitCircle * 15f;
        if (IslandGenerator.SampleGround(near.x + off.x, near.z + off.y, out var p, out float slope)
            && p.y > 0.2f && slope < 0.5f)
        {
            Spawn(p + Vector3.up * 0.05f);
        }
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.player == null || gm.State != GameState.Playing) return;

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].material.color = flashTimer > 0f ? Color.white : baseColors[i];
                }
            }
        }

        Vector3 playerPos = gm.player.transform.position;
        float dist = Vector3.Distance(transform.position, playerPos);

        Vector3 target;
        float speed;
        if (dist < AggroRange)
        {
            target = playerPos;
            speed = ChaseSpeed;
        }
        else
        {
            retargetTimer -= Time.deltaTime;
            if (retargetTimer <= 0f)
            {
                retargetTimer = Random.Range(3f, 7f);
                Vector2 off = Random.insideUnitCircle * 8f;
                wanderTarget = transform.position + new Vector3(off.x, 0, off.y);
            }
            target = wanderTarget;
            speed = WanderSpeed;
        }

        Vector3 to = target - transform.position;
        to.y = 0;
        if (to.magnitude > 0.3f)
        {
            Vector3 step = to.normalized * speed * Time.deltaTime;
            Vector3 next = transform.position + step;
            if (IslandGenerator.SampleGround(next.x, next.z, out var ground, out float slope)
                && ground.y > 0.1f && slope < 0.6f)
            {
                transform.position = new Vector3(next.x, ground.y + 0.02f, next.z);
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(to.normalized), 6f * Time.deltaTime);
            }
        }

        if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;
        if (dist < AttackRange && attackCooldown <= 0f)
        {
            attackCooldown = 1.5f;
            gm.stats.Damage(8f, "crab");
            FloatingText.Show("Pinched! -8", playerPos + Vector3.up * 1.2f, new Color(1f, 0.3f, 0.3f));
        }
    }
}
