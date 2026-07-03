using System.Collections.Generic;
using UnityEngine;

public enum ItemId
{
    None,
    Wood,
    Stone,
    Fiber,
    Berry,
    Coconut,
    RawMeat,
    CookedMeat,
    Plank,
    Rope,
    WoodenAxe,
    StoneAxe,
    StonePickaxe,
    Spear,
    Campfire,
    Shelter,
    WaterCollector,
}

public enum ItemKind { Resource, Food, Tool, Buildable }

public enum ToolClass { None, Axe, Pickaxe, Weapon }

public class ItemDef
{
    public ItemId id;
    public string name;
    public ItemKind kind;

    // Food
    public float hunger;
    public float thirst;
    public float health;

    // Tool
    public ToolClass toolClass;
    public int toolTier;
    public int harvestPower;
    public float damage;

    public Color color = Color.white;
}

public static class ItemDatabase
{
    static readonly Dictionary<ItemId, ItemDef> defs = new Dictionary<ItemId, ItemDef>();

    static void Add(ItemDef d) { defs[d.id] = d; }

    static ItemDatabase()
    {
        Add(new ItemDef { id = ItemId.Wood, name = "Wood", kind = ItemKind.Resource, color = new Color(0.55f, 0.38f, 0.2f) });
        Add(new ItemDef { id = ItemId.Stone, name = "Stone", kind = ItemKind.Resource, color = new Color(0.55f, 0.55f, 0.58f) });
        Add(new ItemDef { id = ItemId.Fiber, name = "Fiber", kind = ItemKind.Resource, color = new Color(0.6f, 0.75f, 0.3f) });
        Add(new ItemDef { id = ItemId.Plank, name = "Plank", kind = ItemKind.Resource, color = new Color(0.75f, 0.58f, 0.35f) });
        Add(new ItemDef { id = ItemId.Rope, name = "Rope", kind = ItemKind.Resource, color = new Color(0.8f, 0.72f, 0.5f) });

        Add(new ItemDef { id = ItemId.Berry, name = "Berry", kind = ItemKind.Food, hunger = 10, thirst = 3, color = new Color(0.75f, 0.15f, 0.35f) });
        Add(new ItemDef { id = ItemId.Coconut, name = "Coconut", kind = ItemKind.Food, hunger = 8, thirst = 18, color = new Color(0.45f, 0.3f, 0.15f) });
        Add(new ItemDef { id = ItemId.RawMeat, name = "Raw Meat", kind = ItemKind.Food, hunger = 6, health = -4, color = new Color(0.85f, 0.4f, 0.4f) });
        Add(new ItemDef { id = ItemId.CookedMeat, name = "Cooked Meat", kind = ItemKind.Food, hunger = 35, health = 8, color = new Color(0.6f, 0.35f, 0.2f) });

        Add(new ItemDef { id = ItemId.WoodenAxe, name = "Wooden Axe", kind = ItemKind.Tool, toolClass = ToolClass.Axe, toolTier = 1, harvestPower = 1, damage = 8, color = new Color(0.6f, 0.45f, 0.25f) });
        Add(new ItemDef { id = ItemId.StoneAxe, name = "Stone Axe", kind = ItemKind.Tool, toolClass = ToolClass.Axe, toolTier = 2, harvestPower = 2, damage = 12, color = new Color(0.5f, 0.5f, 0.55f) });
        Add(new ItemDef { id = ItemId.StonePickaxe, name = "Stone Pickaxe", kind = ItemKind.Tool, toolClass = ToolClass.Pickaxe, toolTier = 2, harvestPower = 2, damage = 10, color = new Color(0.5f, 0.5f, 0.55f) });
        Add(new ItemDef { id = ItemId.Spear, name = "Spear", kind = ItemKind.Tool, toolClass = ToolClass.Weapon, toolTier = 1, harvestPower = 0, damage = 22, color = new Color(0.6f, 0.45f, 0.25f) });

        Add(new ItemDef { id = ItemId.Campfire, name = "Campfire", kind = ItemKind.Buildable, color = new Color(0.9f, 0.5f, 0.2f) });
        Add(new ItemDef { id = ItemId.Shelter, name = "Shelter", kind = ItemKind.Buildable, color = new Color(0.7f, 0.55f, 0.3f) });
        Add(new ItemDef { id = ItemId.WaterCollector, name = "Water Collector", kind = ItemKind.Buildable, color = new Color(0.3f, 0.55f, 0.8f) });
    }

    public static ItemDef Get(ItemId id)
    {
        return defs.TryGetValue(id, out var d) ? d : null;
    }

    public static string NameOf(ItemId id)
    {
        var d = Get(id);
        return d != null ? d.name : id.ToString();
    }
}
