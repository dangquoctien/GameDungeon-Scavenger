# Black Reliquary — Dark Cathedral Catacombs

## Scene

- Unity scene: `Assets/Scenes/DarkCathedral_Catacombs.unity`
- Render pipeline: Built-in, matching this project
- View: high oblique orthographic top-down overview
- Layout: nine irregular chambers connected as a broken loop, with a north burial walk and two lower crypt branches

## Story and route

DungeonCorp has acquired an old cathedral and repurposed its burial levels as an ore operation and livestream arena. The Scavenger enters under employee number **#4471**. Corporate checkpoint signage, a contract kiosk, a KPI display, a HAZMAT hiding drum, shipping crate and worker tracks mark the company controlled approach. A live KOL staging mark in the nave frames the cathedral as entertainment. The green extraction arch in the cemetery is the return point for the shift.

1. **Sable Grotto** — shift-in marker, coal seam, gold ore, rare crystal, slime and shadow spawn pockets.
2. **Drowned Vestibule** — sunken water channel, checkpoint and HAZMAT hide spot; the route opens into the nave.
3. **Grand Nave** — high rib vaults, columns, apse altar, stained glass and KOL broadcast station.
4. **Maintenance Crypt** — tombs, damaged service rail and DS-300 drone habitat.
5. **Black Mirror Vestry** — reactive black mirrors, stone warden and DS-088 ambush pocket.
6. **Graveyard Cloister** — graves, dead yew, reactive grass/statue, DS-047 goblins and extraction gate.
7. **Ossuary** — bone niches, low ribs and goblin hiding places.
8. **Reliquary Pit** — raised dais, sealed caskets and DS-200 golem encounter.
9. **Sarcophagus Gallery** — narrow lower crypt branch linking the drowned approach to the reliquary.

## Runtime status

This is an environment blockout intended for replacing with production meshes and connecting to the game systems. Enemy shapes are visual encounter proxies; they have no combat AI, damage or loot logic. Spawn, resource and extraction points are placed as visible map markers, not connected to a session manager. Reactive grass, mirror panels and statue heads have proximity behavior and expect a 3D character collider/Rigidbody in the scene. There is no player controller in this scene.

The overview camera can inspect the rooms: press **1–9** to fly to the correspondingly numbered room and **0** to return to the whole-map view.

## Rebuild

Use **Dungeon Scavenger > Build Dark Cathedral Map** in the Unity menu. The builder recreates only the `DarkCathedral_World` root in this scene.
