using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// The in-game menu, attached to the left wrist in VR (look at your left hand),
// mirrored to an OnGUI overlay on desktop.
//
// VR:  Y button cycles pages, left stick up/down navigates, left trigger selects,
//      right trigger interacts with what you're pointing at.
// Desktop: Tab cycles pages, arrow keys navigate, Enter selects,
//      E interacts, F quick-eats, LMB swings.
public class WristHUD : MonoBehaviour
{
    enum Page { Status, Craft, Gear, Guide }

    Page page = Page.Status;
    int cursor;
    float navRepeat;
    TextMesh label;

    public static WristHUD Attach(HandController leftHand)
    {
        var go = new GameObject("WristHUD");
        go.transform.SetParent(leftHand.transform, false);
        go.transform.localPosition = new Vector3(0, 0.06f, 0.02f);
        go.transform.localEulerAngles = new Vector3(45f, 0f, 0f);
        return go.AddComponent<WristHUD>();
    }

    void Start()
    {
        var bg = LowPolyPrimitives.Box("Panel", transform, new Vector3(0, 0, 0.002f), Vector3.zero,
            new Vector3(0.26f, 0.20f, 0.002f), LowPolyPrimitives.Mat(new Color(0.08f, 0.09f, 0.12f)));
        bg.transform.localEulerAngles = Vector3.zero;
        label = FloatingText.MakeLabel(transform, "", 0.0032f, 34, Color.white, TextAnchor.UpperLeft);
        label.transform.localPosition = new Vector3(-0.12f, 0.095f, -0.003f);
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;
        HandleInput(gm);
        if (label != null) label.text = BuildText(gm);

        // Billboard toward the eyes in VR so the panel is always readable.
        var rig = PlayerRig.I;
        if (rig != null && rig.VRMode && rig.cam != null)
        {
            transform.rotation = Quaternion.LookRotation(transform.position - rig.cam.transform.position);
        }
    }

    // --- Input ---

    void HandleInput(GameManager gm)
    {
        if (gm.State != GameState.Playing) return;
        var rig = PlayerRig.I;
        bool nextPage, up, down, select, interact, quickEat;

        if (rig.VRMode)
        {
            nextPage = VRInput.Left.SecondaryDown;
            float ly = VRInput.Left.stick.y;
            navRepeat -= Time.deltaTime;
            up = ly > 0.6f && navRepeat <= 0f;
            down = ly < -0.6f && navRepeat <= 0f;
            if (up || down) navRepeat = 0.3f;
            if (Mathf.Abs(ly) < 0.3f) navRepeat = 0f;
            select = VRInput.Left.TriggerDown;
            interact = VRInput.Right.TriggerDown && !gm.building.IsPlacing;
            quickEat = VRInput.Left.PrimaryDown;
        }
        else
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            nextPage = kb.tabKey.wasPressedThisFrame;
            up = kb.upArrowKey.wasPressedThisFrame;
            down = kb.downArrowKey.wasPressedThisFrame;
            select = kb.enterKey.wasPressedThisFrame;
            interact = kb.eKey.wasPressedThisFrame;
            quickEat = kb.fKey.wasPressedThisFrame;
        }

        if (nextPage)
        {
            page = (Page)(((int)page + 1) % 4);
            cursor = 0;
        }
        if (up) cursor--;
        if (down) cursor++;
        if (interact) gm.TryInteract();
        if (quickEat) gm.EatBestFood();

        if (select) Select(gm);
    }

    void Select(GameManager gm)
    {
        if (page == Page.Craft)
        {
            var list = CraftingSystem.Recipes;
            if (list.Count == 0) return;
            cursor = Mathf.Clamp(cursor, 0, list.Count - 1);
            var r = list[cursor];
            if (!CraftingSystem.TryCraft(r))
            {
                FloatingText.Show(CraftingSystem.IsUnlocked(r, gm.progression.Level) ? "Missing materials" : "Locked",
                    transform.position + Vector3.up * 0.15f, new Color(1f, 0.6f, 0.4f));
            }
        }
        else if (page == Page.Gear)
        {
            var entries = GearEntries(gm);
            if (entries.Count == 0) return;
            cursor = Mathf.Clamp(cursor, 0, entries.Count - 1);
            var id = entries[cursor];
            var def = ItemDatabase.Get(id);
            if (def == null) return;
            if (def.kind == ItemKind.Tool)
            {
                gm.player.rightHand.Equip(gm.player.rightHand.Equipped == id ? ItemId.None : id);
            }
            else if (def.kind == ItemKind.Food)
            {
                gm.Consume(id);
            }
        }
    }

    List<ItemId> GearEntries(GameManager gm)
    {
        var list = new List<ItemId>();
        foreach (var kv in gm.inventory.All())
        {
            var def = ItemDatabase.Get(kv.Key);
            if (def != null && (def.kind == ItemKind.Tool || def.kind == ItemKind.Food))
            {
                list.Add(kv.Key);
            }
        }
        list.Sort();
        return list;
    }

    // --- Rendering ---

    string BuildText(GameManager gm)
    {
        var sb = new StringBuilder();

        if (gm.State == GameState.Won)
        {
            sb.AppendLine("== YOU ESCAPED THE ISLAND! ==");
            sb.AppendLine();
            sb.AppendLine($"Final level: {gm.progression.Level}");
            sb.AppendLine($"Total XP: {gm.progression.Xp}");
            sb.AppendLine($"Deaths: {gm.deaths}");
            sb.AppendLine();
            sb.AppendLine("Thanks for playing!");
            return sb.ToString();
        }

        sb.AppendLine($"[{page}]  {gm.day.ClockText()}");
        sb.AppendLine($"HP {Bar(gm.stats.Health)}  Food {Bar(gm.stats.Hunger)}  Water {Bar(gm.stats.Thirst)}");
        sb.AppendLine(gm.progression.ProgressLine());

        var prompt = gm.building.IsPlacing
            ? "PLACING: trigger/click = place, grip/Q = cancel"
            : (gm.CurrentInteractable != null ? "> " + gm.CurrentInteractable.Prompt : "");
        if (!string.IsNullOrEmpty(prompt)) sb.AppendLine(prompt);
        sb.AppendLine("--------------------------");

        switch (page)
        {
            case Page.Status:
            {
                sb.AppendLine($"Equipped: {ItemDatabase.NameOf(gm.player.rightHand.Equipped)}");
                sb.AppendLine("Inventory:");
                int shown = 0;
                foreach (var kv in gm.inventory.All())
                {
                    sb.AppendLine($"  {kv.Value} x {ItemDatabase.NameOf(kv.Key)}");
                    if (++shown >= 9) { sb.AppendLine("  ..."); break; }
                }
                if (shown == 0) sb.AppendLine("  (empty)");
                break;
            }
            case Page.Craft:
            {
                var list = CraftingSystem.Recipes;
                cursor = Mathf.Clamp(cursor, 0, list.Count - 1);
                for (int i = 0; i < list.Count; i++)
                {
                    var r = list[i];
                    bool unlocked = CraftingSystem.IsUnlocked(r, gm.progression.Level);
                    bool can = CraftingSystem.CanCraft(r, gm.inventory, gm.progression.Level);
                    string mark = i == cursor ? "> " : "  ";
                    string status = !unlocked ? $" [Lv{r.level}]" : (can ? " *" : "");
                    sb.AppendLine($"{mark}{ItemDatabase.NameOf(r.result)}{status}");
                    if (i == cursor) sb.AppendLine($"    ({r.CostText()})");
                }
                break;
            }
            case Page.Gear:
            {
                var entries = GearEntries(gm);
                if (entries.Count == 0)
                {
                    sb.AppendLine("  No tools or food yet.");
                    break;
                }
                cursor = Mathf.Clamp(cursor, 0, entries.Count - 1);
                for (int i = 0; i < entries.Count; i++)
                {
                    var id = entries[i];
                    var def = ItemDatabase.Get(id);
                    string mark = i == cursor ? "> " : "  ";
                    string extra = def.kind == ItemKind.Tool
                        ? (gm.player.rightHand.Equipped == id ? " [equipped]" : " [tool]")
                        : " [food]";
                    sb.AppendLine($"{mark}{gm.inventory.Count(id)} x {def.name}{extra}");
                }
                break;
            }
            case Page.Guide:
                sb.AppendLine("GOAL: build a raft, escape!");
                sb.AppendLine("1. Gather driftwood + stones");
                sb.AppendLine("   and fiber (by hand)");
                sb.AppendLine("2. Craft an axe -> chop trees");
                sb.AppendLine("3. Campfire cooks crab meat");
                sb.AppendLine("4. Level up to unlock more");
                sb.AppendLine("5. Lv5: bring planks + rope");
                sb.AppendLine("   to the flag on the beach");
                break;
        }
        return sb.ToString();
    }

    static string Bar(float v)
    {
        return Mathf.RoundToInt(v).ToString();
    }

    // --- Desktop overlay ---

    void OnGUI()
    {
        var gm = GameManager.I;
        var rig = PlayerRig.I;
        if (gm == null || rig == null || rig.VRMode) return;

        GUI.Label(new Rect(14, 10, 480, 800), BuildText(gm));

        if (gm.State == GameState.Playing)
        {
            // crosshair
            GUI.Label(new Rect(Screen.width / 2f - 4, Screen.height / 2f - 10, 20, 20), "+");
            GUI.Label(new Rect(14, Screen.height - 28, 700, 24),
                "WASD move | Mouse look | LMB swing | E interact | F eat | Tab menu | Arrows+Enter select | Esc mouse");
        }
        else
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = 32 };
            GUI.Label(new Rect(Screen.width / 2f - 220, Screen.height / 2f - 40, 600, 60),
                "YOU ESCAPED THE ISLAND!", style);
        }
    }
}
