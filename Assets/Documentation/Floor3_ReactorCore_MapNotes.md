# Floor 3 — Reactor Core / Corporate Data Center

## Match to the project concept

DungeonCorp has repurposed its reactor and data vault as a dangerous extraction site and KOL broadcast arena. The Scavenger enters from employee check-in, follows one of two service wings, hides behind server banks, and chooses whether to detour for salvage before reaching the reactor.

This keeps the core premise from the project references: a low-paid scavenger, a corporate dungeon, engineered monsters, risky loot, and a satirical workplace tone.

## Unity implementation

- Progression scene: Assets/Scenes/DarkCathedral_Catacombs.unity (retained because RunSession already routes Floor 3 there).
- Runtime map builder: Assets/Scripts/Systems/FloorThreeMapGenerator.cs.
- Layout: 12 encounter rooms including the boss room; rooms are larger than before. The two service routes are linked by an additional cross passage.
- Art source: existing Assets/Resources/Props/CyberCanal sprites and enemy prefabs. No new map art was generated.
- The scene name remains unchanged; the generated world root is Floor3_ReactorCore.

## Route and rooms

Room 0 is the employee checkpoint. Rooms 1–5 form the reactor service wing. Rooms 6–10 form the server vault and salvage route. Room 9 reconnects to room 5, so players can change routes without backtracking. The boss room is adjacent to rooms 5 and 10.

Server pylons sit off the main travel line and have colliders, so they work as cover. Side rooms 6, 8, 9 and 10 carry salvage/cache dressing; rooms 0, 3, 6, 8, 9 and 10 contain harder crystal nodes.

## Enemies and skill effects

- Existing MonsterPack enemies remain assigned across both routes.
- The existing Mutant Hound prefab fills new wolf encounter slots and supplies the Fire Wolf visual.
- The existing Camera Drone prefab guards rooms 2, 6 and 9.
- The Floor 3 boss is now a Fire Wolf. It pauses and paints a red charge line before lunging; its charge leaves short-lived lava patches and a fire impact.
- Camera laser beams show a dim scan line, blink during warning, then sweep while their trigger is active.
- Checkerboard electric plates keep the existing warning and damage behavior, with cyan/yellow pulse timing.

## Reachability

The room graph remains connected from room 0 to boss room 11. Room 11 can be entered through room 5 or room 10; the added 5–9 passage creates a loop between routes. No room is isolated, and existing DungeonRoom door and encounter progression is preserved.

## Preview

Open Floor3_ReactorCore_MapPreview.html in a browser for a clickable route schematic.
