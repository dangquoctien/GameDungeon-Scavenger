# Characters and Weapons
Choose Dungeon Cleaner > Character > Knight / Rogue / Witch / Assassin in Unity, then press Play.
The menu changes the existing scene actor, keeping camera and HUD references. Save the scene to retain the selection.
WASD / arrows: move. Mouse: aim. Left click or J: shoot. Hold and RELEASE for Bow Plus and Blowpipe.
Space: dash. E or the Skill button: character skill. Q / mouse wheel: switch weapons.
All four selected weapons are included in each test loadout in a different starting order.

Prefabs: Assets/Prefabs/Characters.
Character data: Assets/ScriptableObjects/Characters.
Weapon data: Assets/ScriptableObjects/Weapons.
Weapon pickup prefabs: Assets/Prefabs/Weapons/Loadouts (walk into a pickup to equip it).
Create custom data through Create > Dungeon Cleaner > Character or Weapon.
Existing weapon enum IDs (Pistol, Sword, Shotgun, Lollipop) were preserved.
Characters and the four selected weapons now use generated pixel-art sprites; see GeneratedSprites.md.

## Prototype scope
First skills only: Knight Dual Wield, Rogue Dodge, Witch Lightning Strike, Assassin Dark Blade.
Base character health/shield/energy and main weapon damage/energy follow the cited wiki.
World-unit speeds, projectile range/speed, Blowpipe charge timing, burn chance and VFX are prototype tuning.
Advanced upgrades, passives, mentor bonuses, evolutions and exact frame-by-frame original behavior are not included.
Knight kill extension is supported. Assassin direct weapon and status kills can reset Dark Blade up to four times.
Bow Plus charges over 1.5 seconds; Blowpipe's provisional perfect window is 85–105% of its configurable charge duration.
Broom is a ranged piercing weapon, not a melee sweeping attack.
Rigidbody2D interpolation and a single FixedUpdate movement writer prevent dash/normal movement contention.
Idle/run transitions have zero exit time; follow camera runs in LateUpdate.
There is no new in-game character selection screen; use the Unity menu before a run.

## References
Gameplay data adapted from Soul Knight Wiki; artwork is from existing project assets.
https://soul-knight.fandom.com/wiki/Characters
https://soul-knight.fandom.com/wiki/Knight
https://soul-knight.fandom.com/wiki/Rogue
https://soul-knight.fandom.com/wiki/Witch
https://soul-knight.fandom.com/wiki/Assassin
https://soul-knight.fandom.com/wiki/Blowpipe
https://soul-knight.fandom.com/wiki/Bomber
https://soul-knight.fandom.com/wiki/Bow_Plus
https://soul-knight.fandom.com/wiki/Broom
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody2D-interpolation.html
https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.LateUpdate.html
