# Project Overview
- **Game Title:** Dungeon Cleaner
- **High-Level Concept:** A 2D top-down dungeon crawler where the player battles waves of bio-mutant undead enemies across interconnected rooms, clearing rooms and fighting bosses.
- **Players:** Single-player top-down action.
- **Inspiration / Reference Games:** Soul Knight, Vampire Survivors, Enter the Gungeon.
- **Tone / Art Direction:** Retro pixel-art top-down aesthetic integrating the Undead Survivor pack assets with clean lighting and responsive feedback.
- **Target Platform:** StandaloneWindows64 (PC).
- **Screen Orientation / Resolution:** Landscape 1920x1080.
- **Render Pipeline:** Built-in 2D Render Pipeline.

---

# Game Mechanics

## Core Gameplay Loop
The player navigates through dungeon rooms. Entering an uncleared room locks the doors and triggers waves of bio-mutant enemies spawned across the room. The player uses weapons (melee broom, ranged solvent sprayer) to attack enemies while dodging enemy contact damage, charges, strafing bullet fire, and hazard sprays. Defeated enemies drop blood waste, crystals, and health/energy pickups. Once all enemies are cleared, doors unlock and upgrade rewards are presented.

## Controls and Input Methods
- **Movement:** WASD / Arrow Keys / Virtual Joystick (moves player).
- **Aim & Attack:** Mouse cursor or keyboard keys (J/K/U), Left Click (Primary Melee), Right Click (Secondary Ranged), Space (Dash).
- **Enemy Movement & Combat:** Enemies track the player automatically based on their specialized behaviors:
  - **BioSlime (Enemy 0):** Direct relentless pursuit.
  - **MutantHound (Enemy 2):** Distance-based fast charging with telegraph windup.
  - **CameraDrone (Enemy 4):** Floating strafe/kiting and aimed bullet projectiles.
  - **KOLTankAI (Enemy 1):** Random wandering hazard tank firing 360-degree bullet bursts.
  - **CMSBoss (Enemy 3):** 3-Phase boss with minion summoning, laser sweeping, and bullet spirals.

---

# UI
- **Health / Shield / Energy HUD:** Remains unchanged at top-left.
- **Room Wave Notifications & Floating Combat Text:** Displays wave banners and dynamic damage/crit popups.
- **Upgrade Selection & Game Over / Victory Screens:** Unchanged and triggers cleanly upon boss defeat or room clearing.

---

# Key Asset & Context

### 1. Existing Enemy Architecture (Preserved)
- `Assets/Scripts/Enemies/EnemyBase.cs`: Core abstract base class implementing `IDamageable`. Handles health, taking damage, knockback, damage flashing, blood/crystal loot drops, contact damage on player, and death cleanup.
- `Assets/Scripts/Enemies/BioSlime.cs`: Melee chaser subclass.
- `Assets/Scripts/Enemies/CameraDrone.cs`: Ranged strafing/shooting subclass.
- `Assets/Scripts/Enemies/MutantHound.cs`: Charging hound subclass.
- `Assets/Scripts/Enemies/KOLTankAI.cs`: Wandering tank hazard subclass.
- `Assets/Scripts/Enemies/CMSBoss.cs`: 3-Phase Boss subclass.
- `Assets/Scripts/Dungeon/DungeonRoom.cs`: Room wave spawner managing enemy instantiation, wave tracking, door locking, and clear conditions.

### 2. Discovered Undead Survivor Enemy Assets
- **Sprite Sheets** (`Assets/Undead Survivor/Sprites/`): 18 PPU, Point filter, sliced 18x18 sub-sprites.
  - `Enemy 0.png`: Walker/Zombie (`Run 0..3`, `Hit`, `Dead`)
  - `Enemy 1.png`: Runner/Skeleton (`Run 0..5`, `Hit`, `Dead`)
  - `Enemy 2.png`: Armored/Beast (`Run 0..5`, `Hit`, `Dead`)
  - `Enemy 3.png`: Heavy Brute Demon (`Run 0..5`, `Hit`, `Dead`)
  - `Enemy 4.png`: Flying Bat/Ghost (`Run 0..1`, `Hit`, `Dead`)
  - `Props.png`: `Shadow` sub-sprite
- **Existing Pack Animation Controllers & Clips** (`Assets/Undead Survivor/Animations/Enemy/`):
  - Base Controller: `AcEnemy 0.controller` (Parameters: `Hit` Trigger, `Dead` Bool)
  - Overrides: `AcEnemy 1.overrideController`, `AcEnemy 2.overrideController`, `AcEnemy 3.overrideController`, `AcEnemy 4.overrideController`
  - Clips: `RunEnemy 0..4.anim`, `HitEnemy 0..4.anim`, `DeadEnemy 0..4.anim`

### 3. Visual & Archetype Mapping (User Confirmed)
1. **BioSlime** ➔ `Enemy 0.png` (`AcEnemy 0.controller`)
2. **MutantHound** ➔ `Enemy 2.png` (`AcEnemy 2.overrideController`)
3. **CameraDrone** ➔ `Enemy 4.png` (`AcEnemy 4.overrideController`)
4. **KOLTankAI** ➔ `Enemy 1.png` (`AcEnemy 1.overrideController`)
5. **CMSBoss** ➔ `Enemy 3.png` (`AcEnemy 3.overrideController`, Scale 2.2x)

### 4. New Enemy Prefabs to Create
- `Assets/Prefabs/Enemies/PF_Enemy_BioSlime.prefab`
- `Assets/Prefabs/Enemies/PF_Enemy_CameraDrone.prefab`
- `Assets/Prefabs/Enemies/PF_Enemy_MutantHound.prefab`
- `Assets/Prefabs/Enemies/PF_Enemy_KOLTank.prefab`
- `Assets/Prefabs/Enemies/PF_Enemy_CMSBoss.prefab`

---

# Implementation Steps

### Step 1 — Add Animator & Sprite Flipping Hooks to `EnemyBase.cs`
- **Description:** Update `EnemyBase.cs` to support the Undead Survivor animation and visual flow:
  - Cache `Animator animator = GetComponent<Animator>();` in `Awake()`.
  - In `TakeDamage()`: Trigger the hit animation if animator is present: `if (animator != null) animator.SetTrigger("Hit");`.
  - In `Die()`:
    - Set `animator.SetBool("Dead", true)` if animator is present.
    - Disable the `Collider2D` immediately so dead enemies don't block player or deal contact damage during death animation.
    - Zero out `rb.linearVelocity`.
    - Spawn loot immediately, then delay `Destroy(gameObject, 0.4f)` to let the death animation frame render cleanly before object deletion.
  - Add horizontal sprite flipping in `FixedUpdate` (or `LateUpdate`) based on horizontal velocity: `if (rb.linearVelocity.x > 0.05f) sr.flipX = false; else if (rb.linearVelocity.x < -0.05f) sr.flipX = true;`.
- **Assigned role:** developer
- **Dependencies:** None
- **Parallelizable:** Yes

### Step 2 — Create the 5 Standard Enemy Prefabs
- **Description:** Create the 5 dedicated enemy prefabs under `Assets/Prefabs/Enemies/`:
  1. `PF_Enemy_BioSlime.prefab`: Tag `Enemy`, Layer `Default`, `SpriteRenderer` (Sprite: `Enemy 0 Run 0`, Order: 10, Material: `Sprites-Default`), `Animator` (`AcEnemy 0.controller`), `CircleCollider2D` (Radius: 0.4f), `Rigidbody2D` (Dynamic, Gravity: 0, FreezeRotationZ, Continuous), `BioSlime` component, child `Shadow` (`SpriteRenderer` Order: 0, LocalPos: `(0, -0.45, 0)`).
  2. `PF_Enemy_CameraDrone.prefab`: Tag `Enemy`, Layer `Default`, `SpriteRenderer` (Sprite: `Enemy 4 Run 0`, Order: 10), `Animator` (`AcEnemy 4.overrideController`), `CircleCollider2D` (Radius: 0.4f), `Rigidbody2D`, `CameraDrone` component, child `Shadow`.
  3. `PF_Enemy_MutantHound.prefab`: Tag `Enemy`, Layer `Default`, `SpriteRenderer` (Sprite: `Enemy 2 Run 0`, Order: 10), `Animator` (`AcEnemy 2.overrideController`), `CircleCollider2D` (Radius: 0.45f), `Rigidbody2D`, `MutantHound` component, child `Shadow`.
  4. `PF_Enemy_KOLTank.prefab`: Tag `Enemy`, Layer `Default`, `SpriteRenderer` (Sprite: `Enemy 1 Run 0`, Order: 10), `Animator` (`AcEnemy 1.overrideController`), `CircleCollider2D` (Radius: 0.45f), `Rigidbody2D`, `KOLTankAI` component, child `Shadow`.
  5. `PF_Enemy_CMSBoss.prefab`: Tag `Enemy`, Layer `Default`, Transform Scale `(2.2, 2.2, 1)`, `SpriteRenderer` (Sprite: `Enemy 3 Run 0`, Order: 20), `Animator` (`AcEnemy 3.overrideController`), `CircleCollider2D` (Radius: 0.6f), `Rigidbody2D`, `CMSBoss` component, child `Shadow` (Scale: `(2.2, 2.2, 1)`).
- **Assigned role:** developer
- **Dependencies:** Step 1
- **Parallelizable:** No

### Step 3 — Update `DungeonRoom.cs` and `CMSBoss.cs` Spawning Logic
- **Description:** 
  - In `DungeonRoom.cs`:
    - Update `SpawnEnemiesForWave()` to instantiate the corresponding prefab (`slimePrefab`, `dronePrefab`, `houndPrefab`, `kolPrefab`, `bossPrefab`) if assigned, while retaining clean fallback logic.
  - In `CMSBoss.cs`:
    - Update `SummonMinionsRoutine()` to instantiate `slimeMinionPrefab` when assigned instead of raw primitives.
- **Assigned role:** developer
- **Dependencies:** Step 2
- **Parallelizable:** No

### Step 4 — Wire Enemy Prefabs to Scene Dungeon Rooms & Boss
- **Description:** In `Assets/Scenes/Game.unity`, locate all `DungeonRoom` instances (`DungeonRoom_1` through `DungeonRoom_5_Boss`) and assign the 5 created enemy prefabs into their respective fields (`slimePrefab`, `dronePrefab`, `houndPrefab`, `kolPrefab`, `bossPrefab`). Assign `PF_Enemy_BioSlime` to `CMSBoss.slimeMinionPrefab` on the boss prefab. Save the scene.
- **Assigned role:** developer
- **Dependencies:** Step 3
- **Parallelizable:** No

### Step 5 — Play Mode Verification & Collision / Gameplay Testing
- **Description:** Enter Play Mode and verify:
  1. Room entry triggers door locking and wave spawning.
  2. Spawned enemies instantiate with correct Undead Survivor visuals and `Shadow` sprites.
  3. `Run` animations loop properly.
  4. Enemy AI behaviors (BioSlime chase, Hound charge, Drone strafe/shoot, KOL Tank spray, CMS Boss phases/laser) function identically to original gameplay.
  5. Weapons hit enemies, triggering `FloatingText`, sound, damage flash, and `Hit` animation trigger.
  6. Enemy contact damage and knockback hit the player properly.
  7. Enemy death triggers `Dead` animation, drops loot, and removes the enemy after 0.4s.
  8. Room clear unlocks doors and opens the upgrade UI cleanly.
  9. Boss defeat drops `SecretUSB` and triggers Victory screen.
  10. No NullReferenceExceptions or missing script/material errors.
- **Assigned role:** developer
- **Dependencies:** Step 4
- **Parallelizable:** No

---

# Verification & Testing

### Automated & Play Mode Checklist:
1. **Spawn Check:** In Play Mode, step player into `DungeonRoom_1`. Verify wave spawns instances of `PF_Enemy_BioSlime` / other prefabs tagged `Enemy`.
2. **Visual Check:** Verify sprites are from `Assets/Undead Survivor/Sprites/Enemy X.png`, not pink, with order in layer 10 and shadows underneath.
3. **Animation Check:** Verify running animation plays while moving, `Hit` trigger plays when struck, and `Dead` animation plays on death.
4. **Flipping Check:** Verify enemies flip `flipX` based on movement direction towards/away from player.
5. **Combat & Health Check:** Verify player attacks deal damage, health drops, FloatingText appears, and loot/crystals/waste spawn on death.
6. **Room Progression Check:** Verify all enemies in wave being defeated advances wave counter or clears the room, opening doors.
7. **Boss Check:** Verify `DungeonRoom_5_Boss` spawns `PF_Enemy_CMSBoss`, laser sweep and minion summons function, and death triggers Victory.
8. **Console Cleanliness:** No errors or warnings from enemy integration.
