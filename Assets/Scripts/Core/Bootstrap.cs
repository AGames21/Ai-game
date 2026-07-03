using UnityEngine;

// Scene entry point: everything in the game is built from here at runtime.
public class Bootstrap : MonoBehaviour
{
    public int worldSeed = 1337;
    public bool randomSeed = true;

    void Start()
    {
        int seed = randomSeed ? Random.Range(1, 999999) : worldSeed;

        var gm = GameManager.Create();
        gm.day = DayNightCycle.Create();

        IslandGenerator.Generate(seed);

        gm.respawnPoint = IslandGenerator.SpawnPoint;
        gm.player = PlayerRig.Create(IslandGenerator.SpawnPoint);
        WristHUD.Attach(gm.player.leftHand);

        gm.raftSite = RaftSite.Create(IslandGenerator.RaftSitePos);

        // Starter crabs scattered around the beaches
        for (int i = 0; i < 8; i++)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                float r = Random.Range(0.3f, 0.48f) * IslandGenerator.Size;
                if (IslandGenerator.SampleGround(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, out var p, out float slope)
                    && p.y > 0.2f && p.y < 3f && slope < 0.4f
                    && Vector3.Distance(p, IslandGenerator.SpawnPoint) > 15f)
                {
                    CrabEnemy.Spawn(p + Vector3.up * 0.05f);
                    break;
                }
            }
        }

        // A few starter items right next to spawn so the first minute teaches pickups
        WorldItem.Spawn(ItemId.Wood, 1, IslandGenerator.SpawnPoint + new Vector3(1.2f, 0.5f, 0.6f));
        WorldItem.Spawn(ItemId.Fiber, 1, IslandGenerator.SpawnPoint + new Vector3(-0.8f, 0.5f, 1.1f));
        WorldItem.Spawn(ItemId.Berry, 1, IslandGenerator.SpawnPoint + new Vector3(0.4f, 0.5f, -1.2f));
    }
}
