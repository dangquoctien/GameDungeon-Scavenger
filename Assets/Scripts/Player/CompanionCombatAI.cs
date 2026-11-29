using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    /// <summary>
    /// Follows the main player independently in squad formation, avoids synchronizing or mirroring movement,
    /// targets nearby enemies, attacks, and activates character skills.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(SoulKnightWeapon), typeof(CharacterSkill))]
    public sealed class CompanionCombatAI : MonoBehaviour
    {
        [Header("Follow & Formation")]
        [SerializeField] private float stopDistance = 1.8f;
        [SerializeField] private float resumeFollowDistance = 2.6f;
        [SerializeField] private float sprintDistance = 5.5f;
        [SerializeField] private float leashDistance = 14f;
        [SerializeField] private float turnSmoothing = 7f;

        [Header("Combat Settings")]
        [SerializeField] private float targetRadius = 14f;

        private PlayerController controller;
        private SoulKnightWeapon weapon;
        private CharacterSkill skill;
        private PlayerHealth health;
        private bool chargedAttackHeld;
        private float chargedAttackElapsed;

        private bool isFollowingMovement;
        private Vector2 currentMoveInput;
        private CompanionQuirk quirk;

        private void Awake()
        {
            controller = GetComponent<PlayerController>();
            weapon = GetComponent<SoulKnightWeapon>();
            skill = GetComponent<CharacterSkill>();
            health = GetComponent<PlayerHealth>();
        }

        private void Update()
        {
            if (controller == null || weapon == null || skill == null ||
                (health != null && health.IsDead) ||
                (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) ||
                Time.timeScale <= 0f)
            {
                StopActions();
                return;
            }

            Transform anchor = CompanionControlManager.Instance != null
                ? CompanionControlManager.Instance.GetAIAnchor(controller)
                : (PlayerStats.Instance != null ? PlayerStats.Instance.transform : null);
            if (anchor == null || anchor == transform)
            {
                StopActions();
                return;
            }

            // Thói xấu riêng của NPC: đang làm màu / trốn việc / họp / đổ lỗi thì bỏ chiến đấu và đi theo kiểu đó.
            if (quirk == null) quirk = GetComponent<CompanionQuirk>();
            if (quirk != null && quirk.IsBusy)
            {
                RunQuirk(anchor);
                return;
            }

            EnemyBase target = FindTarget(anchor.position);
            if (target == null)
            {
                Follow(anchor);
                SetAutoAttack(false);
                return;
            }

            Vector2 delta = target.transform.position - transform.position;
            float distance = delta.magnitude;
            Vector2 direction = distance > 0.01f ? delta / distance : Vector2.right;
            float range = GetPreferredRange();

            Vector2 desiredCombatMove = distance > range * 0.85f ? direction : (distance < range * 0.4f ? -direction * 0.6f : Vector2.zero);
            currentMoveInput = Vector2.MoveTowards(currentMoveInput, desiredCombatMove, Time.deltaTime * turnSmoothing);
            controller.SetMovementInput(currentMoveInput);

            weapon.SetExternalAimDirection(direction);
            SetAutoAttack(distance <= Mathf.Max(range + 1f, 2f));
            TryUseSkill(distance);
        }

        private void RunQuirk(Transform anchor)
        {
            if (controller == null) return;

            chargedAttackHeld = false;
            chargedAttackElapsed = 0f;
            weapon?.SetAttackHeld(false);

            Vector2 myPos = transform.position;
            switch (quirk.Kind)
            {
                case CompanionQuirkKind.TronViec:
                {
                    // Lảng ra chỗ khác "uống cà phê", người chơi muốn có nó thì phải đi theo.
                    Vector2 toSpot = quirk.MoveTarget - myPos;
                    if (toSpot.magnitude > 0.35f)
                    {
                        Vector2 dir = toSpot / toSpot.magnitude;
                        controller.SetMovementInput(dir * 0.85f);
                        weapon?.SetExternalAimDirection(dir);
                    }
                    else
                    {
                        controller.SetMovementInput(Vector2.zero);
                    }
                    break;
                }
                case CompanionQuirkKind.DoLoi:
                {
                    // Né trách nhiệm: lùi khỏi quái, không có quái thì núp sau nhân vật chính.
                    EnemyBase threat = FindTarget(myPos);
                    Vector2 away = threat != null
                        ? (myPos - (Vector2)threat.transform.position).normalized
                        : (anchor != null ? ((Vector2)anchor.position - myPos).normalized : Vector2.down);
                    controller.SetMovementInput(away * 0.95f);
                    if (away.sqrMagnitude > 0.01f) weapon?.SetExternalAimDirection(away);
                    break;
                }
                default:
                {
                    // Làm màu / họp: đứng yên tạo dáng, không đánh, không đi theo.
                    controller.SetMovementInput(Vector2.zero);
                    if (anchor != null)
                    {
                        Vector2 face = (Vector2)anchor.position - myPos;
                        if (face.sqrMagnitude > 0.01f) weapon?.SetExternalAimDirection(face.normalized);
                    }
                    break;
                }
            }
        }

        private EnemyBase FindTarget(Vector2 playerPosition)
        {
            EnemyBase best = null;
            float bestDistance = targetRadius * targetRadius;
            var enemies = EnemyBase.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || enemy.IsDead ||
                    (enemy.transform.position - (Vector3)playerPosition).sqrMagnitude > targetRadius * targetRadius)
                    continue;
                float d = (enemy.transform.position - transform.position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = enemy; }
            }
            return best;
        }

        private float GetPreferredRange()
        {
            var current = weapon.CurrentWeapon;
            if (current == null || current.type == WeaponType.Sword) return 1.3f;
            return Mathf.Clamp(current.range * 0.55f, 2.2f, 6.5f);
        }

        private void SetAutoAttack(bool shouldAttack)
        {
            var current = weapon != null ? weapon.CurrentWeapon : null;
            bool charged = current != null &&
                (current.type == WeaponType.BowPlus || current.type == WeaponType.Blowpipe);
            if (!charged)
            {
                chargedAttackHeld = false;
                chargedAttackElapsed = 0f;
                weapon?.SetAttackHeld(shouldAttack);
                return;
            }

            if (!shouldAttack)
            {
                weapon.SetAttackHeld(false);
                chargedAttackHeld = false;
                chargedAttackElapsed = 0f;
                return;
            }

            if (!chargedAttackHeld)
            {
                chargedAttackHeld = true;
                chargedAttackElapsed = 0f;
            }
            chargedAttackElapsed += Time.deltaTime;
            float chargeTime = Mathf.Max(0.25f, current.maxChargeTime);
            weapon.SetAttackHeld(chargedAttackElapsed < chargeTime);
            if (chargedAttackElapsed >= chargeTime + 0.12f)
            {
                chargedAttackHeld = false;
                chargedAttackElapsed = 0f;
            }
        }

        private void TryUseSkill(float distance)
        {
            if (skill.CooldownRemaining > 0f || skill.ActiveRemaining > 0f) return;
            bool use = false;
            switch (skill.archetype)
            {
                case CharacterArchetype.Knight: use = distance <= 3f; break;
                case CharacterArchetype.Rogue: use = distance >= 2f && distance <= 8f; break;
                case CharacterArchetype.Witch: use = distance <= 10f; break;
                case CharacterArchetype.Assassin: use = distance <= 2.5f; break;
            }
            if (use) skill.TryActivate();
        }

        private Vector2 GetFormationOffset(Transform anchor)
        {
            int index = 0;
            if (CompanionControlManager.Instance != null)
            {
                index = CompanionControlManager.Instance.GetCompanionIndex(controller);
                if (index < 0) index = 0;
            }

            Vector2 anchorFacing = Vector2.down;
            var anchorController = anchor.GetComponent<PlayerController>();
            if (anchorController != null && anchorController.FacingDirection.sqrMagnitude > 0.01f)
            {
                anchorFacing = anchorController.FacingDirection.normalized;
            }

            Vector2 side = new Vector2(-anchorFacing.y, anchorFacing.x);
            switch (index % 3)
            {
                case 0: // Rear left flank
                    return -anchorFacing * 2.0f - side * 1.5f;
                case 1: // Rear right flank
                    return -anchorFacing * 2.0f + side * 1.5f;
                default: // Center rear trailing
                    return -anchorFacing * 3.0f;
            }
        }

        private void Follow(Transform anchor)
        {
            if (anchor == null) { StopActions(); return; }

            Vector2 myPos = transform.position;
            Vector2 anchorPos = anchor.position;
            float distToAnchor = Vector2.Distance(myPos, anchorPos);

            // Teleport catch-up if leash broke (e.g. room portal, elevator)
            if (distToAnchor > leashDistance)
            {
                transform.position = anchorPos + (myPos - anchorPos).normalized * 2.5f;
                currentMoveInput = Vector2.zero;
                controller.SetMovementInput(Vector2.zero);
                return;
            }

            Vector2 targetFormationPos = anchorPos + GetFormationOffset(anchor);
            Vector2 toFormation = targetFormationPos - myPos;
            float distToFormation = toFormation.magnitude;

            // Hysteresis: start moving if out of range, stop once in position
            if (!isFollowingMovement)
            {
                if (distToFormation > resumeFollowDistance || distToAnchor > resumeFollowDistance + 0.6f)
                    isFollowingMovement = true;
            }
            else
            {
                if (distToFormation <= stopDistance && distToAnchor <= resumeFollowDistance)
                    isFollowingMovement = false;
            }

            if (!isFollowingMovement)
            {
                currentMoveInput = Vector2.MoveTowards(currentMoveInput, Vector2.zero, Time.deltaTime * turnSmoothing);
                controller.SetMovementInput(currentMoveInput);

                Vector2 idleAim = (anchorPos - myPos).normalized;
                if (idleAim.sqrMagnitude > 0.01f) weapon.SetExternalAimDirection(idleAim);
                return;
            }

            Vector2 moveDir = distToFormation > 0.05f ? toFormation / distToFormation : (anchorPos - myPos).normalized;

            // Speed scaling: sprint when falling behind, smooth ease near slot
            float speed = 1f;
            if (distToAnchor > sprintDistance) speed = 1.35f;
            else if (distToFormation < stopDistance + 0.8f) speed = Mathf.Clamp(distToFormation / (stopDistance + 0.8f), 0.45f, 1f);

            Vector2 desiredMove = moveDir * speed;
            currentMoveInput = Vector2.MoveTowards(currentMoveInput, desiredMove, Time.deltaTime * turnSmoothing);

            controller.SetMovementInput(currentMoveInput);
            if (currentMoveInput.sqrMagnitude > 0.01f)
            {
                weapon.SetExternalAimDirection(currentMoveInput.normalized);
            }
        }

        private void StopActions()
        {
            isFollowingMovement = false;
            currentMoveInput = Vector2.zero;
            if (controller != null) controller.SetMovementInput(Vector2.zero);
            if (weapon != null) SetAutoAttack(false);
        }

        private void OnDisable() { StopActions(); }
    }
}
