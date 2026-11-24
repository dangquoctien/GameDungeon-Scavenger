# Phase 1 — Integrate Undead Survivor Asset Pack into the Existing Player

> Scope guardrail: This plan touches ONLY the Player. No new project, no rebuild, no scene/script deletion. Enemies, Pickups, UI, and Weapons are NOT modified. All existing Player gameplay (movement, input, health, damage, collision, camera follow, tag, layer, events) is preserved.

# Project Overview
- Game Title: Dungeon Cleaner (existing project)
- High-Level Concept: 2D top-down dungeon game where the player fights through dungeon floors.
- Players: Single player
- Inspiration / Reference Games: Soul Knight / Vampire Survivors–style top-down combat
- Tone / Art Direction: Pixel art top-down. Introducing the "Undead Survivor" pixel character (Farmer 0) for the player.
- Target Platform: StandaloneWindows64
- Screen Orientation / Resolution: Landscape (desktop)
- Render Pipeline: Built-in

# Current State (verified by inspection)

**Player object:** `Player_Cleaner404` in `Assets/Scenes/Game.unity`
- Tag: `Player` — Layer: `Default` (0) — must be preserved.
- Prefab source: `Assets/Prefabs/Player/PF_Player.prefab` (this is the prefab we save back to).
- Legacy starter prefab `Assets/Prefabs/Player/PF Player.prefab` exists but is NOT in the scene — leave untouched.

**Components on the Player root (all preserved):**
- `SpriteRenderer` — currently Cainos `TX Player_0`, Sorting Layer `Default`, Order in Layer `10`, material `Sprites-Default`.
- `Rigidbody2D` — Dynamic, Gravity 0, FreezeRotationZ, Continuous, Mass 1. (No change.)
- `CircleCollider2D` — radius `0.45`, offset `(0,0)`, not trigger.
- `Animator` — controller `Assets/Cainos/Pixel Art Top Down - Basic/Animation/AC Player.controller`.
- Scripts (namespace `DungeonCleaner.Player`): `PlayerController`, `PlayerHealth`, `PlayerStats`, `PlayerDash`, `PlayerAimAttack`; plus `DungeonCleaner.Combat.SoulKnightWeapon`.
- Children: `AimPivot` (→ `ElectricBroom`, `SolventSprayer`) and `Shadow`. (Weapons/attacks handled by these — NOT touched.)

**Key script facts:**
- `PlayerController.cs` reads Legacy Input (`Horizontal`/`Vertical` + optional VirtualJoystick), exposes `public Vector2 MoveInput { get; private set; }`, and sets Animator params `Direction` (int 0–3) and `IsMoving` (bool). Movement applied in `FixedUpdate` via `rb.linearVelocity`.
- `PlayerHealth.cs` caches `spriteRenderer = GetComponentInChildren<SpriteRenderer>()` in `Awake()` (resolves to the root player sprite) and calls `Die()` at line 111 when health hits 0. `Die()` currently only tints the sprite and calls `GameManager.TriggerGameOver`.
- Camera: `Assets/Cainos/Pixel Art Top Down - Basic/Script/CameraFollow.cs` on `Main Camera`, `target` = player Transform. Follows by transform position → no change needed.

**The design mismatch driving this plan:** the current `AC Player.controller` is **4-directional** (S/N/E/W via `Direction`). The Undead Survivor **Farmer** sprites are a **single side-view set** with horizontal flip (Vampire-Survivors style). Therefore the new controller is non-directional (Idle/Run/Death) and facing is handled by horizontal sprite flip. `PlayerController` will continue calling `SetInteger("Direction", ...)`; if that parameter is absent in the new controller, Unity ignores the call with no error — so movement/input scripts stay untouched.

# Chosen Approach (confirmed with user)
- **Character:** Farmer 0 — `Assets/Undead Survivor/Sprites/Farmer 0.png` (sliced, 18 PPU, Point filter). Sub-sprites: `Stand 0–3` (idle), `Run 0–5` (walk/run), `Dead 0–1` (death).
- **Animator:** Create a NEW dedicated controller and assign it to the existing single Animator component (no duplicate Animator). Cainos assets left untouched.
- **Facing:** New additive `PlayerSpriteFlip` component (does not modify existing movement scripts).
- **Death:** Wire it — add a `Dead` animator parameter and set it from `PlayerHealth.Die()`.
- **Animations to author:** Idle, Walk/Run, Death only (Attack and Hurt frames do NOT exist in the pack for farmers, so they are intentionally not created).

# Key Assets & Context

**New assets to create**
- `Assets/Animations/Player/Player_Idle.anim` — frames `Stand 0..3`, loop, ~8 fps.
- `Assets/Animations/Player/Player_Run.anim` — frames `Run 0..5`, loop, ~12 fps.
- `Assets/Animations/Player/Player_Death.anim` — frames `Dead 0..1`, no loop, ~6 fps.
- `Assets/Animations/Player/AC_PlayerUndead.controller` — new Animator Controller (details below).
- `Assets/Scripts/Player/PlayerSpriteFlip.cs` — new additive component.

**AC_PlayerUndead.controller layout**
- Parameters: `IsMoving` (Bool, reused — already set by `PlayerController`), `Dead` (Bool).
- Base Layer states:
  - `Idle` (default) → `Run` when `IsMoving == true`; `Run` → `Idle` when `IsMoving == false`.
  - `Any State` → `Death` when `Dead == true` (Death has no exit; can transition, no auto-loop).
- Note: the old `Direction` int is not required; `PlayerController` may still set it harmlessly.

**PlayerSpriteFlip.cs (new, additive) — sketch**
```csharp
using UnityEngine;
namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerSpriteFlip : MonoBehaviour
    {
        [SerializeField] private PlayerController controller; // auto-fetched if null
        private SpriteRenderer sr;
        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (controller == null) controller = GetComponentInParent<PlayerController>();
        }
        private void Update()
        {
            float x = controller != null ? controller.MoveInput.x : 0f;
            if (x > 0.01f) sr.flipX = false;      // faces right (verify default facing at test)
            else if (x < -0.01f) sr.flipX = true; // faces left
        }
    }
}
```
(Facing sign to be confirmed during test — Farmer default facing may be left or right; flip logic inverted if needed.)

**PlayerHealth.cs death wiring — minimal edit (preserves all existing behavior)**
- Add a cached `Animator` (fetched in `Awake()` via `GetComponent<Animator>()`).
- In `Die()` (currently line 111), add: `if (animator != null) animator.SetBool("Dead", true);`
- No other logic in `PlayerHealth` changes (flash, knockback, game-over all preserved).

# Implementation Steps

### Step 1 — Confirm Farmer 0 import slicing
- **Description:** Verify `Assets/Undead Survivor/Sprites/Farmer 0.png` is Sprite Mode = Multiple and already sliced into `Stand 0–3`, `Run 0–5`, `Dead 0–1` (explorer confirmed it is). Confirm sub-sprite names/order for clip authoring. No re-slicing expected.
- **Assigned role:** developer
- **Dependencies:** None
- **Parallelizable:** Yes

### Step 2 — Author the three AnimationClips
- **Description:** Create `Player_Idle.anim`, `Player_Run.anim`, `Player_Death.anim` under `Assets/Animations/Player/` binding the `SpriteRenderer.sprite` curve to the Farmer 0 sub-sprites listed above. Idle/Run loop; Death does not loop.
- **Assigned role:** developer
- **Dependencies:** Step 1
- **Parallelizable:** No

### Step 3 — Create AC_PlayerUndead.controller
- **Description:** Create `Assets/Animations/Player/AC_PlayerUndead.controller` with parameters `IsMoving` (Bool) and `Dead` (Bool); states Idle/Run/Death and transitions as specified above; assign the three clips.
- **Assigned role:** developer
- **Dependencies:** Step 2
- **Parallelizable:** No

### Step 4 — Create the PlayerSpriteFlip component
- **Description:** Add `Assets/Scripts/Player/PlayerSpriteFlip.cs` (namespace `DungeonCleaner.Player`) per the sketch above. Additive only — no existing script modified.
- **Assigned role:** developer
- **Dependencies:** None
- **Parallelizable:** Yes (concurrent with Steps 1–3)

### Step 5 — Wire Death into PlayerHealth
- **Description:** Minimal edit to `Assets/Scripts/Player/PlayerHealth.cs`: cache `Animator` in `Awake()` and call `animator.SetBool("Dead", true)` inside `Die()`. Preserve all existing `Die()` behavior.
- **Assigned role:** developer
- **Dependencies:** Step 3 (parameter name must exist)
- **Parallelizable:** No

### Step 6 — Retarget the existing Player visuals & animator
- **Description:** On the existing `Player_Cleaner404` (edit via prefab `PF_Player.prefab` so it propagates):
  - Set root `SpriteRenderer.sprite` to Farmer 0 `Stand 0` (keep Sorting Layer `Default`, Order `10`, material `Sprites-Default`).
  - Set the existing `Animator.runtimeAnimatorController` to `AC_PlayerUndead.controller` (same single Animator component — not duplicated).
  - Add the `PlayerSpriteFlip` component to the root (same object as the SpriteRenderer `PlayerHealth` resolves to).
  - Leave `AimPivot`, weapons, and `Shadow` in place. `Shadow` keeps its translucent silhouette (optional cosmetic tweak deferred).
- **Assigned role:** developer
- **Dependencies:** Steps 3, 4, 5
- **Parallelizable:** No

### Step 7 — Collision check/adjust (only if needed)
- **Description:** Farmer 0 frame is 18×20 px at 18 PPU ≈ 1.0×1.11 world units; current `CircleCollider2D` r=0.45 (Ø0.9) should still fit. Verify visually; adjust radius/offset ONLY if clearly mismatched. Do NOT change global Physics 2D settings.
- **Assigned role:** developer
- **Dependencies:** Step 6
- **Parallelizable:** No

### Step 8 — Play Mode verification & fixes
- **Description:** Enter Play Mode and run the checklist below. Fix ONLY issues caused by this Player integration.
- **Assigned role:** developer
- **Dependencies:** Step 7
- **Parallelizable:** No

### Step 9 — Save to existing prefab
- **Description:** Apply overrides to `Assets/Prefabs/Player/PF_Player.prefab` (the prefab the scene instance derives from). Do NOT create a duplicate player or prefab.
- **Assigned role:** developer
- **Dependencies:** Step 8
- **Parallelizable:** No

# Verification & Testing
Enter Play Mode and confirm:
- Player appears as Farmer 0 and does not disappear.
- Player moves with existing input (keyboard axes / virtual joystick).
- Sprite flips to face the movement direction (fix flip sign if reversed).
- Idle plays when still; Run plays when moving.
- Player does not fall through the dungeon; collision with walls/obstacles still works.
- Camera still follows the player.
- Health system still works (take damage, flash, shield) and HUD still updates (`PlayerStats` events).
- Damage system still works; on death the Death clip plays and Game Over triggers.
- No NullReferenceException, no missing component/script errors, no missing sprite/asset (pink) errors.

STOP after Player integration is verified and saved. Do NOT proceed to Enemies, Pickups, UI, or Weapons.
