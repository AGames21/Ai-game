# Ai-game

A minimal top-down 2D game prototype built for Unity 6000 LTS.

## What it is

You control a blue square and must collect all 5 yellow collectibles
scattered around the arena while avoiding the red enemy, which patrols
back and forth. Touch the enemy and it's game over; collect everything
and you win.

- **Move:** WASD or Arrow Keys
- **Restart:** R (after winning or losing)

## Project structure

```
Assets/
  Scenes/SampleScene.unity   - the only scene, open this to play
  Scripts/
    PlayerController.cs      - player movement, clamped to the arena bounds
    EnemyPatrol.cs            - enemy back-and-forth patrol + player-catch check
    Collectible.cs             - pickup logic
    GameManager.cs              - score tracking, win/lose state, on-screen UI (OnGUI)
  Sprites/Square.png          - single sprite reused (tinted) for player/enemy/collectibles
ProjectSettings/               - Unity project settings (version pinned to 6000.0.35f1)
Packages/manifest.json         - package dependencies
```

## Opening the project

1. Install Unity Hub and Unity **6000.0.x LTS**.
2. In Unity Hub, choose "Add" and select this repository's root folder.
3. Open the project, then open `Assets/Scenes/SampleScene.unity`.
4. Press Play.

Unity will regenerate any missing default `ProjectSettings/*.asset` files
(with standard defaults) the first time the project is opened — this is
expected and does not affect the game.

## Extending it

This is intentionally a minimal prototype. Natural next steps: add
sprites/art, sound effects, multiple levels, a main menu, or swap the
`OnGUI` HUD for a proper `Canvas`-based UI.
