# Island Survival VR

A low-poly VR survival island game for Unity 6000 LTS, built entirely from
procedural geometry — no art assets required. Wash up on a randomly generated
island, gather, craft, build, level up, and escape on a raft.

Works **in VR (OpenXR: Quest via Link, Index, Vive, WMR)** and also has a full
**desktop fallback** (WASD + mouse) so you can play/test without a headset.

## The game

- **Survive:** health, hunger, and thirst. Eat berries and coconuts, cook crab
  meat on a campfire, drink from a water collector. Fend off beach crabs.
- **Gather:** pick up driftwood, loose stones, and fiber by hand; chop trees
  and palms with axes; mine boulders with a pickaxe.
- **Progress:** everything grants XP. Leveling up unlocks new recipe tiers:
  - **Lv 1** — Wooden Axe, Rope, Campfire
  - **Lv 2** — Spear, Stone Axe, Stone Pickaxe
  - **Lv 3** — Planks, Shelter (sets your respawn, sleep through the night)
  - **Lv 4** — Water Collector
  - **Lv 5** — deposit 10 Planks + 6 Rope at the raft site (red flag on the
    beach) and **set sail to win**.
- **Day/night cycle:** it gets dark and spooky; campfires light the night, and
  sleeping in a shelter skips to morning.

## Controls

### VR
| Action | Input |
|---|---|
| Move / snap turn | Left stick / right stick |
| Swing tool (chop, mine, fight) | Physically swing your right hand |
| Interact (fires, raft, shelter...) | Right trigger, while pointing at it |
| Menu on left wrist: cycle pages | Y button |
| Menu: navigate / select | Left stick up-down / left trigger |
| Quick-eat best food | X button |
| Place building / cancel | Right trigger / right grip |

### Desktop fallback
WASD move, mouse look, **LMB** swing, **E** interact, **F** quick-eat,
**Tab** cycle menu pages, **arrows + Enter** navigate/select, **Q** cancel
placement, **Esc** release the mouse.

## Setup

1. Open the project with Unity Hub using **Unity 6000.0.x LTS** (let Unity
   regenerate the Library and any default settings on first open).
2. For VR: run **Tools > Island Survival > Enable OpenXR (PC VR)** once (or
   enable OpenXR manually in *Project Settings > XR Plug-in Management* and
   tick your controller's interaction profile).
3. Open `Assets/Scenes/Island.unity` and press Play. No headset? It
   automatically falls back to desktop mode.

## How it's built

There are no scene-authored objects or imported assets: `Bootstrap.cs` builds
the entire game at runtime.

```
Assets/Scripts/
  Core/     Bootstrap (entry point), GameManager, DayNightCycle
  World/    IslandGenerator (procedural terrain + scattering),
            LowPolyPrimitives (flat-shaded runtime meshes), HarvestableNode,
            WorldItem, Structures (campfire/shelter/water), CrabEnemy, RaftSite
  Player/   PlayerRig (VR + desktop rig/locomotion), VRInput, HandController,
            PlayerStats
  Items/    Items (item database), Inventory
  Systems/  CraftingSystem, ProgressionSystem, BuildingSystem (ghost placement)
  UI/       WristHUD (VR wrist menu + desktop overlay), FloatingText
Assets/Editor/ VRSetup (one-click OpenXR configuration)
```

The island terrain is a flat-shaded heightfield (radial falloff x Perlin
noise) split into sand/grass/rock submeshes; trees, rocks, bushes, and enemies
are placed by raycast sampling. VR input reads `UnityEngine.XR.InputDevices`
directly (no XR Interaction Toolkit dependency), desktop input uses the Input
System package.

## Ideas for next steps

Audio (procedural or clips), swimming, weather, more enemy types, tool
durability, save/load, and a proper `Canvas` UI.
