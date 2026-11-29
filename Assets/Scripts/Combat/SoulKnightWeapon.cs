using System;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Combat
{
    // Keep the original numeric values so existing serialized inventories remain valid.
    public enum WeaponType { Pistol, Sword, Shotgun, Lollipop, Blowpipe, Bomber, BowPlus, Broom }

    [Serializable]
    public class WeaponData
    {
        public string weaponName = "Bad Pistol";
        public WeaponType type;
        public float damage = 4f, energyCost = 1f, attackRate = 0.22f;
        public float range = 14f, projectileSpeed = 18f;
        public Color bulletColor = new Color(1f, 0.85f, 0.2f);
        public Sprite weaponSprite;
        public string rarity;
        public int grade, accuracy, forgingIronstone, forgingTimber, forgingGems;
        public float criticalChance;
        public float maxChargeTime = 1.5f, chargedDamage = 25f, chargedCriticalChance = 0.75f;
        public float spreadDegrees, sustainedAttackRate = 0.2857f;
        public WeaponData Copy() { return (WeaponData)MemberwiseClone(); }
    }

    public class SoulKnightWeapon : MonoBehaviour
    {
        public List<WeaponData> inventory = new List<WeaponData>();
        public int currentWeaponIndex;
        public Transform aimPivot;
        public SpriteRenderer weaponSpriteRenderer;
        public Transform firePoint;
        public WeaponData CurrentWeapon => inventory != null && currentWeaponIndex >= 0 &&
            currentWeaponIndex < inventory.Count ? inventory[currentWeaponIndex] : null;
        public event Action<WeaponData> OnWeaponChanged;
        public bool IsCharging { get; private set; }
        public float ChargeProgress => CurrentWeapon == null ? 0f : Mathf.Clamp01(chargeTime / Mathf.Max(0.01f, CurrentWeapon.maxChargeTime));
        public float MovementMultiplier => IsCharging && CurrentWeapon != null && CurrentWeapon.type == WeaponType.BowPlus ? 0.9f : 1f;
        public Vector2 AimDirection => aimPivot != null ? (Vector2)aimPivot.right : Vector2.right;

        private PlayerStats stats;
        private PlayerHealth health;
        private CharacterSkill skill;
        private Camera mainCamera;
        private bool externalAim;
        private Vector2 externalAimDirection = Vector2.right;
        private GameObject prototypePrefab, pistolPrefab, shotgunPrefab;
        private float nextAttackTime, chargeTime, recoil, slash;
        private bool mobileHeld, wasHeld;
        private int sustainedShots;
        private Vector3 visualRest;
        private int firingCopy;
        private SpriteRenderer secondWeapon;
        private readonly Collider2D[] meleeHits = new Collider2D[32];
        private readonly HashSet<EnemyBase> meleeSeen = new HashSet<EnemyBase>();
        private const float BasicMeleeRange = 1.25f;
        private const float BasicMeleeCooldown = 0.42f;
        private static Sprite basicMeleeSlashSprite;

        private bool IsMainUnarmed => stats != null && !stats.isCompanion;

        private void Awake()
        {
            stats = GetComponentInParent<PlayerStats>();
            health = GetComponentInParent<PlayerHealth>();
            skill = GetComponentInParent<CharacterSkill>();
            mainCamera = Camera.main;
            if (inventory == null || inventory.Count == 0)
                inventory = new List<WeaponData> {
                    new WeaponData { weaponName="Bad Pistol", type=WeaponType.Pistol },
                    new WeaponData { weaponName="Knight's Broadsword",type=WeaponType.Sword,damage=8,energyCost=0,attackRate=0.35f,range=1.2f }
                };
            while (inventory.Count > 2) inventory.RemoveAt(inventory.Count - 1);
            currentWeaponIndex = Mathf.Clamp(currentWeaponIndex, 0, inventory.Count - 1);
            if (aimPivot == null) { aimPivot = new GameObject("WeaponAimPivot").transform; aimPivot.SetParent(transform, false); }
            if (weaponSpriteRenderer == null) {
                var go = new GameObject("WeaponVisual"); go.transform.SetParent(aimPivot, false);
                go.transform.localPosition = new Vector3(0.55f,-0.05f,0);
                weaponSpriteRenderer = go.AddComponent<SpriteRenderer>(); weaponSpriteRenderer.sortingOrder = 15;
            }
            if (firePoint == null) { firePoint = new GameObject("FirePoint").transform; firePoint.SetParent(aimPivot, false); firePoint.localPosition=new Vector3(0.85f,0,0); }
            visualRest = weaponSpriteRenderer.transform.localPosition;
            prototypePrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Prototype");
            pistolPrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Pistol");
            shotgunPrefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Shotgun");
        }

        private void Start() { UpdateWeaponVisual(); }
        private bool CanAttack
        {
            get
            {
                if (health != null && health.IsDead) return false;
                if (UI.SettingsOverlay.IsOpen) return false;
                if (DungeonCleaner.Systems.LobbyController.UpgradePanelOpen) return false;
                if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return false;
                return true;
            }
        }

        private void Update()
        {
            if (IsMainUnarmed || !CanAttack) { ResetTrigger(); return; }
            UpdateAimRotation();
            bool playerControlled = CompanionControlManager.IsPlayerControlled(GetComponent<PlayerController>());
            if (playerControlled)
            {
                float wheel = Input.GetAxis("Mouse ScrollWheel");
                if (Input.GetKeyDown(KeyCode.Q) || wheel > 0.05f) SwitchWeapon();
                else if (wheel < -0.05f && inventory.Count > 1)
                    SelectWeaponIndex((currentWeaponIndex + inventory.Count - 1) % inventory.Count);
            }
            bool isOverUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            bool held = mobileHeld || (playerControlled && ((Input.GetMouseButton(0) && !isOverUI) || Input.GetKey(KeyCode.J) ||
                (UI.VirtualJoystick.AimJoystick != null && UI.VirtualJoystick.AimJoystick.InputVector.sqrMagnitude > 0.2f)));
            ProcessTrigger(held);
        }

        public void SetAttackHeld(bool held) { mobileHeld = held; }
        public void SetPlayerInputEnabled(bool enabled)
        {
            ResetTrigger();
        }
        public void SetExternalAimDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.001f) return;
            externalAimDirection = direction.normalized;
            externalAim = true;
        }
        public void ClearExternalAimDirection() { externalAim = false; }
        private void ProcessTrigger(bool held)
        {
            var w = CurrentWeapon;
            if (w == null) return;
            bool charged = w.type == WeaponType.BowPlus || w.type == WeaponType.Blowpipe;
            bool nearEnemy = HasEnemyInBasicMeleeRange();
            bool outOfEnergy = stats != null && w.energyCost > 0f && stats.currentEnergy < w.energyCost;
            bool useBasicMelee = w.type != WeaponType.Sword && nearEnemy && (held || outOfEnergy);
            if (useBasicMelee)
            {
                IsCharging = false;
                chargeTime = 0f;
                TryBasicMelee();
                wasHeld = false;
            }
            else if (charged) {
                if (held) { IsCharging = true; chargeTime += Time.deltaTime; }
                else if (wasHeld) { FireAttack(chargeTime / Mathf.Max(0.01f,w.maxChargeTime)); IsCharging=false; chargeTime=0; }
            } else if (held) TryAttack();
            if (!held) sustainedShots=0;
            wasHeld=held;
        }
        private void ResetTrigger() { IsCharging=false; chargeTime=0; wasHeld=false; mobileHeld=false; sustainedShots=0; }

        private void LateUpdate()
        {
            if (weaponSpriteRenderer == null) return;
            if (IsMainUnarmed)
            {
                weaponSpriteRenderer.enabled = false;
                if (secondWeapon != null) secondWeapon.enabled = false;
                return;
            }
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 6f);
            slash = Mathf.MoveTowards(slash, 0f, Time.deltaTime * 6f);
            weaponSpriteRenderer.transform.localPosition = visualRest - Vector3.right * (recoil * 0.15f);
            weaponSpriteRenderer.transform.localRotation = Quaternion.Euler(0,0,Mathf.Sin(slash * Mathf.PI * 2f)*65f);
            if (secondWeapon != null) {
                secondWeapon.enabled=skill != null && skill.DualWieldActive;
                secondWeapon.sprite=weaponSpriteRenderer.sprite;
                secondWeapon.flipY=weaponSpriteRenderer.flipY;
            }
        }
        private void UpdateAimRotation()
        {
            Vector2 direction=AimDirection;
            if (externalAim && externalAimDirection.sqrMagnitude > 0.05f)
                direction = externalAimDirection;
            else if (UI.VirtualJoystick.AimJoystick != null && UI.VirtualJoystick.AimJoystick.InputVector.sqrMagnitude > 0.05f)
                direction=UI.VirtualJoystick.AimJoystick.InputVector.normalized;
            else if (!Application.isMobilePlatform) {
                if (mainCamera == null) mainCamera=Camera.main;
                if (mainCamera != null) {
                    Vector2 delta=mainCamera.ScreenToWorldPoint(Input.mousePosition)-transform.position;
                    if(delta.sqrMagnitude>0.01f) direction=delta.normalized;
                }
            }
            aimPivot.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            weaponSpriteRenderer.flipY=direction.x<0;
        }

        public void SwitchWeapon() { if (inventory != null && inventory.Count > 1) SelectWeaponIndex((currentWeaponIndex+1)%inventory.Count); }
        public void SelectWeaponIndex(int index)
        {
            if (inventory == null || index < 0 || index >= inventory.Count) return;
            if (index != currentWeaponIndex) skill?.CancelDualWield();
            currentWeaponIndex=index; ResetTrigger(); UpdateWeaponVisual();
        }
        public bool EquipWeapon(WeaponDefinition definition)
        {
            if (definition == null) return false;
            int existing = inventory != null ? inventory.FindIndex(w => w != null && w.weaponName == definition.data.weaponName) : -1;
            if (existing >= 0) { SelectWeaponIndex(existing); return true; }
            var data = definition.CreateRuntimeData();
            RunSession.ApplyWeaponUpgrades(data);
            return EquipWeapon(data);
        }

        public bool EquipWeaponPickup(WeaponDefinition definition)
        {
            if (definition == null) return false;
            var data = definition.CreateRuntimeData();
            RunSession.ApplyWeaponUpgrades(data);
            return EquipWeapon(data);
        }

        public bool EquipWeapon(WeaponData incoming)
        {
            if (incoming == null) return false;
            if (inventory == null) inventory = new List<WeaponData>();
            while (inventory.Count > 2) inventory.RemoveAt(inventory.Count - 1);

            var data = incoming.Copy();
            int existingIndex = inventory.FindIndex(w => w != null && w.weaponName == data.weaponName);
            if (existingIndex >= 0)
            {
                // Duplicate drops improve the weapon already carried instead of filling a slot.
                inventory[existingIndex].damage = Mathf.Max(inventory[existingIndex].damage, data.damage) * 1.1f;
                inventory[existingIndex].chargedDamage = Mathf.Max(inventory[existingIndex].chargedDamage, data.chargedDamage) * 1.1f;
                SelectWeaponIndex(existingIndex);
                return true;
            }

            if (inventory.Count < 2)
            {
                inventory.Add(data);
                SelectWeaponIndex(inventory.Count - 1);
                return true;
            }

            // Two-slot loadout: swap the currently selected weapon and drop it beside the player.
            int replaceIndex = Mathf.Clamp(currentWeaponIndex, 0, inventory.Count - 1);
            DropWeapon(inventory[replaceIndex]);
            inventory[replaceIndex] = data;
            SelectWeaponIndex(replaceIndex);
            return true;
        }

        private void DropWeapon(WeaponData data)
        {
            if (data == null) return;
            var go = new GameObject("DroppedWeapon_" + data.weaponName);
            Vector2 away = AimDirection.sqrMagnitude > 0.01f ? AimDirection : Vector2.right;
            go.transform.position = transform.position + (Vector3)(away * 0.9f + UnityEngine.Random.insideUnitCircle * 0.2f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = data.weaponSprite != null ? data.weaponSprite : weaponSpriteRenderer?.sprite;
            sr.color = data.weaponSprite != null ? Color.white : data.bulletColor;
            sr.sortingOrder = 12;
            go.AddComponent<CircleCollider2D>().isTrigger = true;
            var pickup = go.AddComponent<WeaponPickup>();
            pickup.runtimeData = data.Copy();
            Destroy(go, 30f);
        }
        public void RefreshPersistentUpgrades(WeaponDefinition definition)
        {
            if (definition == null || inventory == null) return;
            int index = inventory.FindIndex(w => w != null && w.weaponName == definition.data.weaponName);
            if (index < 0) return;
            var upgraded = definition.CreateRuntimeData();
            RunSession.ApplyWeaponUpgrades(upgraded);
            inventory[index] = upgraded;
            if (currentWeaponIndex == index) UpdateWeaponVisual();
        }

        public void UpdateWeaponVisual()
        {
            if (IsMainUnarmed)
            {
                if (weaponSpriteRenderer != null)
                {
                    weaponSpriteRenderer.sprite = null;
                    weaponSpriteRenderer.enabled = false;
                }
                if (secondWeapon != null) secondWeapon.enabled = false;
                return;
            }
            var w=CurrentWeapon;
            if(w == null) return;
            if(weaponSpriteRenderer != null) {
                weaponSpriteRenderer.enabled = true;
                if(w.weaponSprite != null) weaponSpriteRenderer.sprite=w.weaponSprite;
                weaponSpriteRenderer.color=w.weaponSprite != null ? Color.white : w.bulletColor;
            }
            OnWeaponChanged?.Invoke(w);
        }
        private bool HasEnemyInBasicMeleeRange()
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, BasicMeleeRange, meleeHits);
            for (int i = 0; i < count; i++)
            {
                var enemy = meleeHits[i] != null ? meleeHits[i].GetComponentInParent<EnemyBase>() : null;
                if (enemy != null && !enemy.IsDead) return true;
            }
            return false;
        }

        private bool TryBasicMelee()
        {
            if (Time.time < nextAttackTime) return false;
            nextAttackTime = Time.time + BasicMeleeCooldown;
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, BasicMeleeRange, meleeHits);
            bool hitAny = false;
            meleeSeen.Clear();
            Vector2 direction = AimDirection;
            for (int i = 0; i < count; i++)
            {
                var enemy = meleeHits[i] != null ? meleeHits[i].GetComponentInParent<EnemyBase>() : null;
                if (enemy == null || enemy.IsDead || !meleeSeen.Add(enemy)) continue;
                Vector2 toEnemy = (Vector2)(enemy.transform.position - transform.position);
                if (toEnemy.sqrMagnitude > 0.01f && Vector2.Dot(direction, toEnemy.normalized) < -0.25f) continue;
                enemy.TakeDamage((stats != null ? stats.meleeDamage : 4f) * (stats != null ? stats.damageMultiplier : 1f), direction * 4f);
                hitAny = true;
                if (enemy.IsDead) skill?.NotifyKill();
            }
            if (hitAny)
            {
                ShowBasicMeleeSlash(direction);
                slash = 1f;
                SoundManager.Instance?.PlaySound(SoundType.BroomSwing);
                CameraImpulse.HitStop(0.025f);
                CameraImpulse.Shake(0.08f, 0.08f);
            }
            return hitAny;
        }

        public bool TryAttack() { return FireAttack(0f); }

        private bool FireAttack(float charge)
        {
            var w=CurrentWeapon;
            if (!CanAttack || w==null || Time.time < nextAttackTime) return false;
            if(skill != null && skill.TryConsumeAssassinSlash(AimDirection)) { nextAttackTime=Time.time+0.15f; return true; }
            float interval=w.type==WeaponType.Bomber ? Mathf.Lerp(w.attackRate,w.sustainedAttackRate,Mathf.Clamp01(sustainedShots/6f)) : w.attackRate;
            nextAttackTime=Time.time+Mathf.Max(0.03f,interval/Mathf.Max(0.1f,stats != null ? stats.attackSpeedMultiplier : 1f));
            int copies=skill != null && skill.DualWieldActive ? 2 : 1;
            bool fired=false;
            for(firingCopy=0;firingCopy<copies;firingCopy++) {
                if(stats != null && w.energyCost>0 && !stats.ConsumeEnergy(w.energyCost)) break;
                fired=true;
                FireOne(w,AimDirection,charge);
            }
            firingCopy=0;
            if(!fired) return false;
            sustainedShots++;
            recoil=1f;
            SoundManager.Instance?.PlaySound(w.type==WeaponType.Sword ? SoundType.BroomSwing : SoundType.SolventShoot);
            if(copies==2 && secondWeapon==null) {
                var go=new GameObject("DualWieldVisual");go.transform.SetParent(aimPivot,false);
                go.transform.localPosition=visualRest+Vector3.up*0.3f;
                secondWeapon=go.AddComponent<SpriteRenderer>();secondWeapon.sortingOrder=weaponSpriteRenderer.sortingOrder;
            }
            return true;
        }

        private Vector3 Muzzle => (firePoint != null ? firePoint.position : transform.position+(Vector3)AimDirection*0.6f) +
            (skill != null && skill.DualWieldActive ? aimPivot.up*(firingCopy==0 ? -0.12f : 0.12f) : Vector3.zero);

        private void FireOne(WeaponData w, Vector2 direction, float charge)
        {
            switch(w.type) {
                case WeaponType.Sword: SwingSword(w,direction); break;
                case WeaponType.Lollipop:
                    var lp=Resources.Load<GameObject>("Projectiles/PF_Projectile_Lollipop");
                    if(lp!=null) {
                        var obj=Instantiate(lp,Muzzle,Quaternion.identity);
                        var rank=GetComponent<LollipopRank>(); if(rank==null) rank=gameObject.AddComponent<LollipopRank>();
                        obj.GetComponent<LollipopProjectile>()?.Launch(Rotate(direction,UnityEngine.Random.Range(-3f,3f)),rank,GetComponent<Collider2D>());
                    } break;
                case WeaponType.Shotgun:
                    for(int i=-1;i<=1;i++) ShootLegacy(w,Rotate(direction,i*12f),shotgunPrefab);
                    break;
                case WeaponType.Blowpipe:
                    ShootPrototype(w,Spread(direction,w.spreadDegrees),charge);
                    break;
                case WeaponType.BowPlus:
                    ShootPrototype(w,direction,charge);
                    break;
                case WeaponType.Broom:
                    ShootPrototype(w,Spread(direction,w.spreadDegrees),0);
                    break;
                case WeaponType.Bomber:
                    ShootPrototype(w,Spread(direction,w.spreadDegrees),0);
                    if(sustainedShots>=6)
                        for(int i=0;i<3;i++) ShootPrototype(w,Rotate(direction,UnityEngine.Random.Range(-112.5f,112.5f)),0,true);
                    break;
                default: ShootLegacy(w,direction,pistolPrefab);break;
            }
        }
        private static Vector2 Rotate(Vector2 d,float degrees) { float r=degrees*Mathf.Deg2Rad;return new Vector2(d.x*Mathf.Cos(r)-d.y*Mathf.Sin(r),d.x*Mathf.Sin(r)+d.y*Mathf.Cos(r)); }
        private static Vector2 Spread(Vector2 d,float angle) { return Rotate(d,UnityEngine.Random.Range(-angle*0.5f,angle*0.5f)); }
        private bool Critical(float chance) { return UnityEngine.Random.value<Mathf.Clamp01(chance+(stats != null ? stats.critChance : 0)); }
        private float ScaleDamage(float damage,bool critical) { return damage*(stats != null ? stats.damageMultiplier : 1)*(critical ? (stats != null ? stats.critMultiplier : 2):1); }

        private void ShootLegacy(WeaponData w,Vector2 direction,GameObject prefab)
        {
            if(prefab==null) return;
            var go=Instantiate(prefab,Muzzle,Quaternion.identity);
            var p=go.GetComponent<Projectile>(); if(p==null) { Destroy(go);return; }
            p.speed=Mathf.Max(0.1f,w.projectileSpeed);p.lifetime=w.range/p.speed;
            IgnoreOwner(go.GetComponent<Collider2D>());
            var sr=go.GetComponent<SpriteRenderer>();if(sr != null) sr.color=w.bulletColor;
            bool critical=Critical(w.criticalChance);
            p.Initialize(direction,ScaleDamage(w.damage,critical),true,critical,false);
        }

        private void ShootPrototype(WeaponData w,Vector2 direction,float charge,bool missile=false)
        {
            if(prototypePrefab==null) return;
            var go=Instantiate(prototypePrefab,Muzzle,Quaternion.identity);
            var p=go.GetComponent<PrototypeProjectile>();
            IgnoreOwner(go.GetComponent<Collider2D>());
            bool perfect=w.type==WeaponType.Blowpipe && charge>=0.85f && charge<=1.05f;
            float baseDamage=missile?3f:(w.type==WeaponType.BowPlus ? Mathf.Lerp(w.damage,w.chargedDamage,Mathf.Clamp01(charge)) : perfect ? w.chargedDamage : w.damage);
            float chance=missile?0f:(w.type==WeaponType.BowPlus ? Mathf.Lerp(w.criticalChance,w.chargedCriticalChance,Mathf.Clamp01(charge)) : w.criticalChance);
            bool critical=!missile && Critical(chance);
            bool poison=w.type==WeaponType.Blowpipe && critical;
            // Elemental poison bullets use their base hit damage; their critical applies poison.
            float damage=ScaleDamage(baseDamage,critical && w.type!=WeaponType.Blowpipe);
            Color color=w.type==WeaponType.Broom ? Color.HSVToRGB(UnityEngine.Random.value,0.8f,1f) : missile?new Color(1,0.4f,0.1f):w.bulletColor;
            p.Launch(direction,damage,missile?10f:w.projectileSpeed,w.range,critical,poison,
                w.type==WeaponType.Broom,missile,perfect,color,this);
            if(w.type==WeaponType.BowPlus) go.transform.localScale*=Mathf.Lerp(0.7f,1.5f,charge);
        }

        private void IgnoreOwner(Collider2D projectileCollider)
        {
            if(projectileCollider==null) return;
            foreach(var owner in GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(projectileCollider,owner);
        }

        private void SwingSword(WeaponData w,Vector2 direction)
        {
            var seen=new HashSet<IDamageable>();
            foreach(var hit in Physics2D.OverlapCircleAll(transform.position+(Vector3)direction*0.8f,w.range)) {
                var p=hit.GetComponent<Projectile>();
                if(p != null && !p.isPlayerProjectile) { Destroy(p.gameObject);continue; }
                var target=hit.GetComponentInParent<IDamageable>();
                if(target==null || target is PlayerHealth || target.IsDead || !seen.Add(target)) continue;
                bool critical=Critical(w.criticalChance);
                target.TakeDamage(ScaleDamage(w.damage,critical),direction*6f,critical);
                if(target.IsDead) skill?.NotifyKill();
            }
            slash=1f;
            if (seen.Count > 0) {
                ShowBasicMeleeSlash(direction);
                CameraImpulse.HitStop(0.035f);
                CameraImpulse.Shake(0.12f, 0.12f);
            }
        }
        private void ShowBasicMeleeSlash(Vector2 direction)
        {
            if (basicMeleeSlashSprite == null)
                basicMeleeSlashSprite = Resources.Load<Sprite>("Combat/BasicMeleeSlash");
            if (basicMeleeSlashSprite == null) return;

            direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var effect = new GameObject("BasicMeleeSlashFX");
            effect.transform.position = transform.position + (Vector3)(direction * 0.72f) + Vector3.up * 0.12f;
            effect.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            effect.transform.localScale = Vector3.one * 0.56f;
            var renderer = effect.AddComponent<SpriteRenderer>();
            renderer.sprite = basicMeleeSlashSprite;
            renderer.sortingOrder = 30;
            Destroy(effect, 0.16f);
        }

        public void NotifyKill() { skill?.NotifyKill(); }
        private void OnDisable() { ResetTrigger(); }
    }
}
