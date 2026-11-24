using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Combat
{
    public enum WeaponType
    {
        Pistol,
        Sword,
        Shotgun,
        Lollipop
    }

    [System.Serializable]
    public class WeaponData
    {
        public string weaponName = "Bad Pistol";
        public WeaponType type = WeaponType.Pistol;
        public float damage = 4f;
        public float energyCost = 1f;
        public float attackRate = 0.22f;
        public float range = 14f;
        public float projectileSpeed = 16f;
        public Color bulletColor = new Color(1f, 0.85f, 0.2f, 1f);
        public Sprite weaponSprite;
        public string rarity;
        public int grade;
        public float criticalChance;
        public int accuracy;
        public int forgingIronstone;
        public int forgingTimber;
        public int forgingGems;
    }

    public class SoulKnightWeapon : MonoBehaviour
    {
        [Header("Weapon Inventory")]
        public List<WeaponData> inventory = new List<WeaponData>();
        public int currentWeaponIndex = 0;

        [Header("Visuals & Aim")]
        public Transform aimPivot;
        public SpriteRenderer weaponSpriteRenderer;
        public Transform firePoint;

        public WeaponData CurrentWeapon => (inventory != null && inventory.Count > currentWeaponIndex) ? inventory[currentWeaponIndex] : null;

        public event Action<WeaponData> OnWeaponChanged;

        private PlayerStats stats;
        private Camera mainCamera;
        private float lastAttackTime = -10f;

        private void Awake()
        {
            stats = GetComponentInParent<PlayerStats>();
            mainCamera = Camera.main;

            if (inventory == null || inventory.Count == 0)
            {
                inventory = new List<WeaponData>
                {
                    new WeaponData
                    {
                        weaponName = "Bad Pistol",
                        type = WeaponType.Pistol,
                        damage = 4f,
                        energyCost = 1f,
                        attackRate = 0.22f,
                        projectileSpeed = 18f,
                        bulletColor = new Color(1f, 0.85f, 0.2f, 1f)
                    },
                    new WeaponData
                    {
                        weaponName = "Knight's Broadsword",
                        type = WeaponType.Sword,
                        damage = 8f,
                        energyCost = 0f,
                        attackRate = 0.35f,
                        range = 2.2f,
                        bulletColor = new Color(0.3f, 0.8f, 1f, 1f)
                    },
                    new WeaponData
                    {
                        weaponName = "Shotgun M1",
                        type = WeaponType.Shotgun,
                        damage = 3.5f,
                        energyCost = 3f,
                        attackRate = 0.45f,
                        projectileSpeed = 16f,
                        bulletColor = new Color(1f, 0.4f, 0.1f, 1f)
                    }
                };
            }

            SetupVisualComponents();
        }

        private void Start()
        {
            UpdateWeaponVisual();
        }

        private void SetupVisualComponents()
        {
            if (aimPivot == null)
            {
                var pivotGo = new GameObject("WeaponAimPivot");
                pivotGo.transform.SetParent(transform);
                pivotGo.transform.localPosition = Vector3.zero;
                aimPivot = pivotGo.transform;
            }

            if (weaponSpriteRenderer == null)
            {
                var weaponGo = new GameObject("WeaponVisual");
                weaponGo.transform.SetParent(aimPivot);
                weaponGo.transform.localPosition = new Vector3(0.55f, -0.05f, 0f);
                weaponSpriteRenderer = weaponGo.AddComponent<SpriteRenderer>();
                weaponSpriteRenderer.sortingOrder = 15;
            }

            if (firePoint == null)
            {
                var fpGo = new GameObject("FirePoint");
                fpGo.transform.SetParent(aimPivot);
                fpGo.transform.localPosition = new Vector3(0.85f, 0f, 0f);
                firePoint = fpGo.transform;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            UpdateAimRotation();

            // Switch weapon: Q or scroll wheel
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetAxis("Mouse ScrollWheel") > 0.05f)
            {
                SwitchWeapon();
            }

            // Attack: Left Click or J
            if (Input.GetMouseButton(0) || Input.GetKey(KeyCode.J))
            {
                TryAttack();
            }
        }

        private void UpdateAimRotation()
        {
            if (aimPivot == null) return;

            Vector2 aimDir = Vector2.right;

            if (UI.VirtualJoystick.AimJoystick != null && UI.VirtualJoystick.AimJoystick.InputVector.sqrMagnitude > 0.05f)
            {
                aimDir = UI.VirtualJoystick.AimJoystick.InputVector.normalized;
            }
            else
            {
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
                    Vector2 diff = mousePos - transform.position;
                    if (diff.sqrMagnitude > 0.01f)
                    {
                        aimDir = diff.normalized;
                    }
                }
            }

            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            aimPivot.rotation = Quaternion.Euler(0, 0, angle);

            // Flip weapon sprite vertically if aiming to the left
            if (weaponSpriteRenderer != null)
            {
                weaponSpriteRenderer.flipY = (aimDir.x < 0);
            }
        }

        public void SwitchWeapon()
        {
            if (inventory == null || inventory.Count <= 1) return;

            currentWeaponIndex = (currentWeaponIndex + 1) % inventory.Count;
            UpdateWeaponVisual();
            SoundManager.Instance?.PlaySound(SoundType.UpgradeSelect);
        }

        public void SelectWeaponIndex(int index)
        {
            if (inventory != null && index >= 0 && index < inventory.Count)
            {
                currentWeaponIndex = index;
                UpdateWeaponVisual();
            }
        }

        public void UpdateWeaponVisual()
        {
            var weapon = CurrentWeapon;
            if (weapon == null) return;

            OnWeaponChanged?.Invoke(weapon);

            if (weaponSpriteRenderer != null)
            {
                if (weapon.weaponSprite != null)
                {
                    weaponSpriteRenderer.sprite = weapon.weaponSprite;
                    weaponSpriteRenderer.color = Color.white;
                }
                else
                {
                    switch (weapon.type)
                    {
                        case WeaponType.Pistol:
                            weaponSpriteRenderer.color = new Color(0.9f, 0.8f, 0.3f);
                            break;
                        case WeaponType.Sword:
                            weaponSpriteRenderer.color = new Color(0.4f, 0.7f, 1f);
                            break;
                        case WeaponType.Shotgun:
                            weaponSpriteRenderer.color = new Color(1f, 0.4f, 0.2f);
                            break;
                    }
                }
            }
        }

        public bool TryAttack()
        {
            var weapon = CurrentWeapon;
            if (weapon == null) return false;

            if (Time.time < lastAttackTime + weapon.attackRate) return false;

            if (weapon.energyCost > 0f)
            {
                if (stats != null && !stats.ConsumeEnergy(weapon.energyCost))
                {
                    FloatingText.Create(transform.position + Vector3.up * 0.6f, "NO ENERGY!", Color.cyan, 0.7f);
                    SoundManager.Instance?.PlaySound(SoundType.TerminalBeep);
                    return false;
                }
            }

            lastAttackTime = Time.time;
            Vector2 dir = aimPivot != null ? (Vector2)aimPivot.right : Vector2.right;

            switch (weapon.type)
            {
                case WeaponType.Pistol:
                    ShootPistol(weapon, dir);
                    break;
                case WeaponType.Sword:
                    SwingSword(weapon, dir);
                    break;
                case WeaponType.Shotgun:
                    ShootShotgun(weapon, dir);
                    break;
                case WeaponType.Lollipop:
                    ShootLollipop(dir);
                    break;
            }

            StartCoroutine(WeaponRecoilRoutine());
            return true;
        }

        private void ShootLollipop(Vector2 direction)
        {
            var prefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Lollipop");
            if (prefab == null) return;
            Vector3 spawn = firePoint != null ? firePoint.position : transform.position + (Vector3)direction * 0.6f;
            var projectile = Instantiate(prefab, spawn, Quaternion.identity);
            var rank = GetComponent<LollipopRank>();
            if (rank == null) rank = gameObject.AddComponent<LollipopRank>();
            float spread = UnityEngine.Random.Range(-3f, 3f) * Mathf.Deg2Rad;
            Vector2 inaccurateDirection = new Vector2(direction.x * Mathf.Cos(spread) - direction.y * Mathf.Sin(spread), direction.x * Mathf.Sin(spread) + direction.y * Mathf.Cos(spread));
            projectile.GetComponent<LollipopProjectile>()?.Launch(inaccurateDirection, rank, GetComponent<Collider2D>());
            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);
        }

        private void ShootPistol(WeaponData weapon, Vector2 direction)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + (Vector3)direction * 0.5f;
            GameObject prefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Pistol");
            GameObject projObj;

            if (prefab != null)
            {
                projObj = Instantiate(prefab, spawnPos, Quaternion.identity);
            }
            else
            {
                projObj = new GameObject("PlayerBullet_Pistol");
                projObj.transform.position = spawnPos;

                var sr = projObj.AddComponent<SpriteRenderer>();
                sr.color = weapon.bulletColor;
                sr.sortingOrder = 20;

                var col = projObj.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.2f;

                var rb = projObj.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                projObj.AddComponent<Projectile>();
            }

            var p = projObj.GetComponent<Projectile>();
            if (p != null)
            {
                p.speed = weapon.projectileSpeed;
                p.Initialize(direction, weapon.damage, true, false, false);
            }

            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);
        }

        private void ShootShotgun(WeaponData weapon, Vector2 direction)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position + (Vector3)direction * 0.5f;
            float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float[] spreadAngles = new float[] { -12f, 0f, 12f };
            GameObject prefab = Resources.Load<GameObject>("Projectiles/PF_Projectile_Shotgun");

            foreach (float spread in spreadAngles)
            {
                float ang = (baseAngle + spread) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));

                GameObject projObj;
                if (prefab != null)
                {
                    projObj = Instantiate(prefab, spawnPos, Quaternion.identity);
                }
                else
                {
                    projObj = new GameObject("PlayerBullet_Shotgun");
                    projObj.transform.position = spawnPos;

                    var sr = projObj.AddComponent<SpriteRenderer>();
                    sr.color = weapon.bulletColor;
                    sr.sortingOrder = 20;

                    var col = projObj.AddComponent<CircleCollider2D>();
                    col.isTrigger = true;
                    col.radius = 0.2f;

                    var rb = projObj.AddComponent<Rigidbody2D>();
                    rb.gravityScale = 0f;
                    projObj.AddComponent<Projectile>();
                }

                var p = projObj.GetComponent<Projectile>();
                if (p != null)
                {
                    p.speed = weapon.projectileSpeed;
                    p.Initialize(dir, weapon.damage, true, false, false);
                }
            }

            SoundManager.Instance?.PlaySound(SoundType.SolventShoot);
        }

        private void SwingSword(WeaponData weapon, Vector2 direction)
        {
            Vector3 center = transform.position + (Vector3)direction * 1.2f;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, weapon.range);

            foreach (var hit in hits)
            {
                if (hit == null || hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

                var proj = hit.GetComponent<Projectile>();
                if (proj != null && !proj.isPlayerProjectile)
                {
                    FloatingText.Create(proj.transform.position, "PARRIED!", Color.yellow, 0.8f);
                    Destroy(proj.gameObject);
                    continue;
                }

                var damageable = hit.GetComponent<IDamageable>() ?? hit.GetComponentInParent<IDamageable>();
                if (damageable != null && !(damageable is PlayerHealth))
                {
                    bool isCrit = UnityEngine.Random.value < (stats != null ? stats.critChance : 0.15f);
                    float dmg = weapon.damage * (isCrit ? 2.0f : 1.0f);
                    Vector2 knockback = direction * 6f;
                    damageable.TakeDamage(dmg, knockback, isCrit);
                }
            }

            SoundManager.Instance?.PlaySound(SoundType.BroomSwing);
            StartCoroutine(SwordSlashVisualRoutine());
        }

        private IEnumerator SwordSlashVisualRoutine()
        {
            if (weaponSpriteRenderer != null)
            {
                weaponSpriteRenderer.transform.localRotation = Quaternion.Euler(0, 0, 45);
                yield return new WaitForSeconds(0.08f);
                weaponSpriteRenderer.transform.localRotation = Quaternion.Euler(0, 0, -45);
                yield return new WaitForSeconds(0.08f);
                weaponSpriteRenderer.transform.localRotation = Quaternion.identity;
            }
        }

        private IEnumerator WeaponRecoilRoutine()
        {
            if (weaponSpriteRenderer != null)
            {
                Vector3 orig = new Vector3(0.55f, -0.05f, 0f);
                weaponSpriteRenderer.transform.localPosition = orig - new Vector3(0.15f, 0f, 0f);
                yield return new WaitForSeconds(0.05f);
                weaponSpriteRenderer.transform.localPosition = orig;
            }
        }
    }
}