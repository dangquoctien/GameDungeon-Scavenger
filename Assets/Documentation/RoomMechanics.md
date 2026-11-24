# Room traversal and environmental encounters
DoorController now caches references and applies its serialized state in Awake, OnValidate, and SetDoorState. Open doors disable the blocking collider. Closed doors enable a solid collider.
The old entry gates were marked open but still had solid colliders; the previous Awake only cached references. Side wall segments also left only a 1-unit gap for the 0.9-unit player collider. All passage openings are now 3 world units, matching corridor width.
Controls: approach an interactable and press F or the HUD interaction button. Items unlock only after clearing the room and choosing the upgrade.
Pulse traps: rooms 2–8. Blue = safe, amber flashes for 1.1s before red activation (0.65s). Hits each actor once per activation, 1 player damage / 4 enemy damage. Traps shut down after room clear.
Mystery boxes: rooms 1,3,5,7,8, free and single-use. Four equally likely outcomes: +2 health/+30 energy, +12 coins, a weapon (or +10% damage to a duplicate), or a two-slime ambush. The ambush locks doors, uses spawn warnings and safe-distance checks, then opens doors and grants +18 coins/+20 energy. No extra upgrade and no change to normal room progression.
Explosive barrels: rooms 2–8. Shoot to arm a 0.75s warning fuse; radius 2.1, 2 player damage / 12 enemy damage, can chain nearby barrels.
Recovery stations: rooms 3 and 6, once each; spend 10 coins for 2 HP and 30 energy. No charge when both resources are full or coins insufficient.
Mechanics avoid doorways, the central walking route and existing spawn markers. Existing generated artwork and Cainos assets are reused.
Restore point: Backups/RoomMechanics_*.
Physics reference checked: https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Collider2D-isTrigger.html
