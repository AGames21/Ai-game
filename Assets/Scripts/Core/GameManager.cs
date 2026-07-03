using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameState { Playing, Won }

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    public GameState State { get; private set; } = GameState.Playing;

    public Inventory inventory;
    public PlayerStats stats;
    public ProgressionSystem progression;
    public BuildingSystem building;
    public DayNightCycle day;
    public PlayerRig player;
    public RaftSite raftSite;

    public Vector3 respawnPoint;
    public int deaths;

    public IInteractable CurrentInteractable { get; private set; }

    public static GameManager Create()
    {
        var go = new GameObject("Game");
        return go.AddComponent<GameManager>();
    }

    void Awake()
    {
        I = this;
        inventory = new Inventory();
        stats = new PlayerStats();
        progression = new ProgressionSystem();
        building = gameObject.AddComponent<BuildingSystem>();

        stats.Died += OnPlayerDied;
        progression.LevelUp += level =>
        {
            if (player != null)
            {
                FloatingText.Show($"LEVEL UP!  Level {level}",
                    player.cam.transform.position + player.cam.transform.forward * 1.5f,
                    new Color(1f, 0.9f, 0.3f));
            }
        };
    }

    void Update()
    {
        if (State != GameState.Playing || player == null) return;

        stats.Tick(Time.deltaTime);
        UpdateInteractable();
    }

    void UpdateInteractable()
    {
        CurrentInteractable = null;
        var ray = player.AimRay();
        if (Physics.Raycast(ray, out var hit, 3.2f))
        {
            CurrentInteractable = hit.collider.GetComponentInParent<IInteractable>();
        }
    }

    public void TryInteract()
    {
        if (State != GameState.Playing || building.IsPlacing) return;
        CurrentInteractable?.Interact();
    }

    // Quick-eat: consume the best available food.
    public void EatBestFood()
    {
        ItemId best = ItemId.None;
        float bestScore = 0f;
        foreach (var kv in inventory.All())
        {
            var def = ItemDatabase.Get(kv.Key);
            if (def == null || def.kind != ItemKind.Food) continue;
            float score = def.hunger + def.thirst + def.health;
            if (score > bestScore) { bestScore = score; best = kv.Key; }
        }
        if (best != ItemId.None) Consume(best);
    }

    public void Consume(ItemId id)
    {
        var def = ItemDatabase.Get(id);
        if (def == null || def.kind != ItemKind.Food || !inventory.Remove(id)) return;
        stats.Eat(def);
        FloatingText.Show($"Ate {def.name}",
            player.cam.transform.position + player.cam.transform.forward * 1.2f + Vector3.down * 0.2f,
            new Color(0.8f, 1f, 0.8f));
    }

    void OnPlayerDied()
    {
        deaths++;
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        FloatingText.Show("You blacked out...",
            player.cam.transform.position + player.cam.transform.forward * 1.5f,
            new Color(1f, 0.3f, 0.3f));
        yield return new WaitForSeconds(2.5f);
        player.TeleportTo(respawnPoint + Vector3.up * 0.5f);
        stats.ReviveAfterRespawn();
    }

    public void Win()
    {
        if (State == GameState.Won) return;
        State = GameState.Won;
        Cursor.lockState = CursorLockMode.None;
        StartCoroutine(SailAway());
    }

    IEnumerator SailAway()
    {
        // Drift the raft (with the player standing on the beach watching) out to sea.
        Transform raft = raftSite != null ? raftSite.transform : null;
        float t = 0f;
        while (t < 6f)
        {
            t += Time.deltaTime;
            if (raft != null)
            {
                raft.position += raft.forward * 2.2f * Time.deltaTime;
                raft.position = new Vector3(raft.position.x, Mathf.Sin(Time.time * 1.5f) * 0.1f + 0.1f, raft.position.z);
            }
            yield return null;
        }
    }

    // Utility: run an action after a delay (survives the caller being deactivated).
    public void RunAfter(float seconds, Action action)
    {
        StartCoroutine(RunAfterRoutine(seconds, action));
    }

    IEnumerator RunAfterRoutine(float seconds, Action action)
    {
        yield return new WaitForSeconds(seconds);
        action?.Invoke();
    }
}
