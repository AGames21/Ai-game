using System.Collections.Generic;
using UnityEngine;

public class Recipe
{
    public ItemId result;
    public int count = 1;
    public (ItemId id, int n)[] cost;
    public int level = 1;
    public int xp;

    public string CostText()
    {
        var parts = new List<string>();
        foreach (var (id, n) in cost) parts.Add($"{n} {ItemDatabase.NameOf(id)}");
        return string.Join(", ", parts);
    }
}

public static class CraftingSystem
{
    public static readonly List<Recipe> Recipes = new List<Recipe>
    {
        new Recipe { result = ItemId.WoodenAxe, cost = new[] { (ItemId.Wood, 3), (ItemId.Fiber, 2) }, level = 1, xp = 15 },
        new Recipe { result = ItemId.Rope, cost = new[] { (ItemId.Fiber, 3) }, level = 1, xp = 5 },
        new Recipe { result = ItemId.Campfire, cost = new[] { (ItemId.Stone, 4), (ItemId.Wood, 3) }, level = 1, xp = 20 },
        new Recipe { result = ItemId.Spear, cost = new[] { (ItemId.Wood, 2), (ItemId.Stone, 1), (ItemId.Rope, 1) }, level = 2, xp = 20 },
        new Recipe { result = ItemId.StonePickaxe, cost = new[] { (ItemId.Wood, 2), (ItemId.Stone, 3), (ItemId.Rope, 1) }, level = 2, xp = 25 },
        new Recipe { result = ItemId.StoneAxe, cost = new[] { (ItemId.Wood, 2), (ItemId.Stone, 3), (ItemId.Rope, 1) }, level = 2, xp = 25 },
        new Recipe { result = ItemId.Plank, count = 1, cost = new[] { (ItemId.Wood, 2) }, level = 3, xp = 8 },
        new Recipe { result = ItemId.Shelter, cost = new[] { (ItemId.Wood, 8), (ItemId.Rope, 4), (ItemId.Plank, 2) }, level = 3, xp = 60 },
        new Recipe { result = ItemId.WaterCollector, cost = new[] { (ItemId.Plank, 4), (ItemId.Rope, 2), (ItemId.Stone, 2) }, level = 4, xp = 40 },
    };

    public static bool IsUnlocked(Recipe r, int level)
    {
        return level >= r.level;
    }

    public static bool CanCraft(Recipe r, Inventory inv, int level)
    {
        if (!IsUnlocked(r, level)) return false;
        foreach (var (id, n) in r.cost)
        {
            if (!inv.Has(id, n)) return false;
        }
        return true;
    }

    // Returns true on success. Buildables enter placement mode instead of the inventory.
    public static bool TryCraft(Recipe r)
    {
        var gm = GameManager.I;
        if (gm == null || !CanCraft(r, gm.inventory, gm.progression.Level)) return false;

        var def = ItemDatabase.Get(r.result);
        if (def != null && def.kind == ItemKind.Buildable && gm.building.IsPlacing)
        {
            return false; // finish placing the current structure first
        }

        foreach (var (id, n) in r.cost) gm.inventory.Remove(id, n);
        gm.progression.AddXp(r.xp);

        if (def != null && def.kind == ItemKind.Buildable)
        {
            gm.building.Begin(r.result, r);
        }
        else
        {
            gm.inventory.Add(r.result, r.count);
            // Auto-equip a first tool so new players aren't stuck punching trees.
            if (def != null && def.kind == ItemKind.Tool && gm.player != null &&
                gm.player.rightHand != null && gm.player.rightHand.Equipped == ItemId.None)
            {
                gm.player.rightHand.Equip(r.result);
            }
        }
        return true;
    }

    public static void Refund(Recipe r)
    {
        var gm = GameManager.I;
        if (gm == null || r == null) return;
        foreach (var (id, n) in r.cost) gm.inventory.Add(id, n);
    }
}
