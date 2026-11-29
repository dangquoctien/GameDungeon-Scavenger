using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    public enum CrystalTier { Blue, Red, Gold }

    /// <summary>
    /// Mỏ khoáng năng lượng đặt trong phòng. Ba cấp xanh, đỏ, vàng:
    /// cấp càng cao thì càng cứng, nhả càng nhiều tinh thể và mỗi nhát đào gây ồn càng lớn.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnergyCrystalNode : MonoBehaviour
    {
        public static readonly List<EnergyCrystalNode> Active = new List<EnergyCrystalNode>();

        [Header("Cấp khoáng sản")]
        public CrystalTier tier = CrystalTier.Blue;

        [Tooltip("Bật để lấy thông số mặc định của cấp đã chọn thay vì số nhập tay bên dưới.")]
        public bool useTierDefaults = true;

        [Header("Thông số đào")]
        [Tooltip("Số nhát cần đào để vỡ mỏ.")]
        public int hitsToBreak = 4;
        [Tooltip("Số tinh thể nhận được khi vỡ.")]
        public int crystalYield = 3;
        [Tooltip("Mức ồn cộng thêm cho mỗi nhát đào.")]
        public float noisePerHit = 0.05f;

        [Header("Hệ số theo tầng")]
        [Tooltip("Nhân số nhát cần đào. Tầng 3 đặt 2 để mỏ dai gấp đôi.")]
        public float hitsMultiplier = 1f;
        [Tooltip("Nhân số tinh thể nhận được khi vỡ.")]
        public float yieldMultiplier = 1f;

        [Header("Hình ảnh")]
        public SpriteRenderer crystalRenderer;
        public Sprite blueSprite;
        public Sprite redSprite;
        public Sprite goldSprite;

        [Tooltip("Vị trí đặt thanh ồn dọc, tính từ tâm mỏ.")]
        public Vector3 noiseBarOffset = new Vector3(0.95f, 0.35f, 0f);

        [Tooltip("Biến thể hình mỏ, do bộ rải mỏ gán để mỗi mỏ có hình hơi khác nhau.")]
        public int artVariant;

        [Header("Va chạm")]
        [Tooltip("Bật để mỏ là vật cản: nhân vật không đi xuyên qua được, phải đứng lại đào.")]
        public bool blocksMovement = true;
        [Tooltip("Kích thước hộp va chạm của mỏ, tính theo đơn vị world.")]
        public Vector2 blockerSize = new Vector2(1.2f, 0.55f);
        [Tooltip("Độ lệch tâm hộp va chạm so với gốc mỏ (gốc nằm ở chân đá).")]
        public Vector2 blockerOffset = new Vector2(0f, 0.27f);

        Collider2D blocker;
        SpriteRenderer glowRenderer;
        Vector3 baseScale;
        float glowPhase;
        Coroutine punchRoutine;
        int hitsTaken;
        bool depleted;

        public bool Depleted => depleted;
        public float Progress01 => hitsToBreak <= 0 ? 0f : Mathf.Clamp01((float)hitsTaken / hitsToBreak);
        public Vector3 NoiseBarPosition => transform.position + noiseBarOffset;

        public static Color ColorFor(CrystalTier value)
        {
            switch (value)
            {
                case CrystalTier.Red: return new Color(1f, 0.32f, 0.28f);
                case CrystalTier.Gold: return new Color(1f, 0.84f, 0.2f);
                default: return new Color(0.32f, 0.78f, 1f);
            }
        }

        void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        void OnDisable()
        {
            Active.Remove(this);
        }

        void Awake()
        {
            baseScale = transform.localScale;
            if (crystalRenderer == null) crystalRenderer = GetComponentInChildren<SpriteRenderer>();
            EnsureBlocker();
            ApplyTierDefaults();
            Tint();
            EnsureGlow();
        }

        void Update()
        {
            if (depleted || glowRenderer == null) return;
            glowPhase += Time.deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(glowPhase * 1.6f + transform.position.x * 0.7f);
            var color = glowRenderer.color;
            color.a = Mathf.Lerp(0.10f, 0.19f, pulse);
            glowRenderer.color = color;
            glowRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.08f, pulse);
        }

        /// <summary>Đổi cấp mỏ và áp lại thông số, dùng khi mỏ được sinh bằng code.</summary>
        public void ConfigureTier(CrystalTier value)
        {
            tier = value;
            ApplyTierDefaults();
            Tint();
            EnsureGlow();
        }

        void ApplyTierDefaults()
        {
            if (!useTierDefaults) return;
            switch (tier)
            {
                case CrystalTier.Red:
                    hitsToBreak = 6; crystalYield = 6; noisePerHit = 0.075f; break;
                case CrystalTier.Gold:
                    hitsToBreak = 8; crystalYield = 12; noisePerHit = 0.1f; break;
                default:
                    hitsToBreak = 4; crystalYield = 3; noisePerHit = 0.05f; break;
            }

            hitsToBreak = Mathf.Max(1, Mathf.RoundToInt(hitsToBreak * Mathf.Max(0.1f, hitsMultiplier)));
            crystalYield = Mathf.Max(1, Mathf.RoundToInt(crystalYield * Mathf.Max(0.1f, yieldMultiplier)));
        }

        void Tint()
        {
            if (crystalRenderer == null) return;
            var sprite = tier == CrystalTier.Red ? redSprite : tier == CrystalTier.Gold ? goldSprite : blueSprite;
            if (sprite != null)
            {
                crystalRenderer.sprite = sprite;
                crystalRenderer.color = Color.white;
            }
            else
            {
                crystalRenderer.sprite = CrystalOreArt.Build(tier, artVariant, false);
                crystalRenderer.color = Color.white;
            }
        }

        /// <summary>
        /// Bảo đảm mỏ có va chạm rắn để chặn đường. Mỏ dựng bằng code trước đây chỉ có
        /// SpriteRenderer nên nhân vật đi xuyên qua như một tấm ảnh.
        /// </summary>
        void EnsureBlocker()
        {
            if (!blocksMovement) return;

            var existing = GetComponents<Collider2D>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] == null || existing[i].isTrigger) continue;
                blocker = existing[i];
                return;
            }

            var box = gameObject.AddComponent<BoxCollider2D>();
            box.size = blockerSize;
            box.offset = blockerOffset;
            blocker = box;
        }

        void EnsureGlow()
        {
            if (glowRenderer == null)
            {
                var glowObject = new GameObject("CrystalGlow");
                glowObject.transform.SetParent(transform, false);
                glowObject.transform.localPosition = new Vector3(0f, 0.62f, 0f);
                glowObject.transform.localScale = Vector3.one;
                glowRenderer = glowObject.AddComponent<SpriteRenderer>();
                glowRenderer.sortingOrder = 2;
                glowRenderer.color = new Color(1f, 1f, 1f, 0.16f);
            }
            if (glowRenderer.sprite == null || glowRenderer.sprite.name != "glow_" + tier)
                glowRenderer.sprite = CrystalOreArt.BuildGlow(tier);
            glowRenderer.enabled = !depleted;
        }

        /// <summary>
        /// Một nhát đào. Trả về true nếu mỏ vỡ trong nhát này.
        /// </summary>
        public bool Hit(PlayerStats miner, float noiseScale = 1f)
        {
            if (depleted) return false;

            hitsTaken++;
            NoiseMeter.Add(noisePerHit * Mathf.Max(0.1f, noiseScale), transform.position);
            SoundManager.Instance?.PlaySound(SoundType.MiningHit);
            CombatVfx.Burst(transform.position, ColorFor(tier), 5, 1.1f, 0.09f);

            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(Punch());

            if (hitsTaken == Mathf.Max(1, hitsToBreak / 2) && crystalRenderer != null)
                crystalRenderer.sprite = CrystalOreArt.Build(tier, artVariant, true);

            if (hitsTaken < hitsToBreak) return false;

            Break(miner);
            return true;
        }

        void Break(PlayerStats miner)
        {
            depleted = true;
            SoundManager.Instance?.PlaySound(SoundType.MiningBreak);
            CombatVfx.Burst(transform.position, ColorFor(tier), 16, 2f, 0.18f);
            if (miner != null)
            {
                miner.AddCrystals(crystalYield);
                FloatingText.Create(transform.position + Vector3.up * 0.6f, $"+{crystalYield} CRYSTALS", ColorFor(tier));
            }
            if (punchRoutine != null) { StopCoroutine(punchRoutine); punchRoutine = null; }
            transform.localScale = baseScale;
            if (crystalRenderer != null)
            {
                crystalRenderer.sprite = CrystalOreArt.BuildRubble(tier, artVariant);
                crystalRenderer.color = Color.white;
            }
            if (glowRenderer != null) glowRenderer.enabled = false;
            if (blocker != null) blocker.enabled = false;
            else
            {
                var col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
            }
            enabled = false;
        }

        IEnumerator Punch()
        {
            const float duration = 0.12f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = 1f + 0.08f * Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
                transform.localScale = baseScale * k;
                yield return null;
            }
            transform.localScale = baseScale;
            punchRoutine = null;
        }
    }
}
