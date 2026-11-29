using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonCleaner.Player
{
    /// <summary>
    /// Gives the main character the miner's pixel-art look: helmet lamp, beard, overalls and pickaxe.
    /// Frames follow the scavenger states (idle, walk, sneak, mining, exhausted). Recruited KOL keep
    /// their own hero art, so the miner is the protagonist instead of another NPC.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(300)]
    public class MinerAppearance : MonoBehaviour
    {
        static Sprite idle, walkA, walkB, sneak, mine, exhausted, portrait, glowSprite;
        static bool spritesLoaded;
        static bool warnedMissing;

        public static Sprite IdleSprite => LoadSprites() ? idle : null;
        public static Sprite Portrait => LoadSprites() ? portrait : null;

        PlayerStats stats;
        CharacterLoadout loadout;
        SpriteRenderer spriteRenderer;
        Animator animator;
        PlayerController controller;
        ScavengerMining mining;
        PlayerHealth health;

        Sprite fallbackSprite;
        Transform lampGlow;
        SpriteRenderer lampRenderer;
        float walkClock;
        bool applied;
        bool cached;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            EnsureOnMainPlayer();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureOnMainPlayer();
        }

        static void EnsureOnMainPlayer()
        {
            var main = PlayerStats.Instance;
            if (main == null || main.isCompanion) return;
            if (main.GetComponent<MinerAppearance>() == null)
                main.gameObject.AddComponent<MinerAppearance>();
        }

        void Awake()
        {
            Cache();
            LoadSprites();
        }

        void Start()
        {
            ApplyNow();
        }

        void Cache()
        {
            if (cached) return;
            cached = true;
            stats = GetComponent<PlayerStats>();
            loadout = GetComponent<CharacterLoadout>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            controller = GetComponent<PlayerController>();
            mining = GetComponent<ScavengerMining>();
            health = GetComponent<PlayerHealth>();
            if (spriteRenderer != null) fallbackSprite = spriteRenderer.sprite;
        }

        static bool LoadSprites()
        {
            if (spritesLoaded) return idle != null;
            spritesLoaded = true;
            idle = Resources.Load<Sprite>("Characters/Miner/Miner_Idle");
            walkA = Resources.Load<Sprite>("Characters/Miner/Miner_WalkA");
            walkB = Resources.Load<Sprite>("Characters/Miner/Miner_WalkB");
            sneak = Resources.Load<Sprite>("Characters/Miner/Miner_Sneak");
            mine = Resources.Load<Sprite>("Characters/Miner/Miner_Mine");
            exhausted = Resources.Load<Sprite>("Characters/Miner/Miner_Exhausted");
            portrait = Resources.Load<Sprite>("Characters/Miner/Miner_Portrait");
            if (idle == null && !warnedMissing)
            {
                warnedMissing = true;
                Debug.LogWarning("[MinerAppearance] Không tải được sprite thợ mỏ trong Resources/Characters/Miner.");
            }
            return idle != null;
        }

        public static bool IsMiner(CharacterDefinition definition)
        {
            if (definition == null) return true;
            return !string.IsNullOrEmpty(definition.characterId) && definition.characterId == "miner";
        }

        void LateUpdate()
        {
            Cache();
            if (stats == null || stats.isCompanion) return;

            bool miner = loadout == null || IsMiner(loadout.character);
            if (!miner)
            {
                if (applied) RestoreHero();
                return;
            }

            ApplyNow();
            AnimateFrame();
            AnimateLamp();
        }

        void ApplyNow()
        {
            if (spriteRenderer == null || !LoadSprites()) return;

            if (!applied)
            {
                if (spriteRenderer.sprite != null) fallbackSprite = spriteRenderer.sprite;
                if (animator != null) animator.enabled = false;
                applied = true;
            }

            if (spriteRenderer.sprite == null) spriteRenderer.sprite = idle;
            EnsureLamp();
        }

        void RestoreHero()
        {
            applied = false;
            if (animator != null) animator.enabled = true;
            if (lampGlow != null) lampGlow.gameObject.SetActive(false);

            var hero = loadout != null ? loadout.character : null;
            if (spriteRenderer != null)
                spriteRenderer.sprite = hero != null && hero.idleSprite != null ? hero.idleSprite : fallbackSprite;
        }

        void AnimateFrame()
        {
            if (spriteRenderer == null) return;

            bool moving = controller != null && controller.MoveInput.sqrMagnitude > 0.04f;
            Sprite frame = idle;

            if (health != null && health.IsDead)
            {
                frame = exhausted;
            }
            else if (mining != null && mining.IsMining)
            {
                frame = mine;
            }
            else if (mining != null && mining.IsExhausted)
            {
                frame = exhausted;
            }
            else if (mining != null && mining.IsSneaking)
            {
                frame = moving ? WalkFrame() : sneak;
            }
            else if (moving)
            {
                frame = WalkFrame();
            }

            if (frame != null) spriteRenderer.sprite = frame;
        }

        Sprite WalkFrame()
        {
            walkClock += Time.deltaTime * 9f;
            return Mathf.Repeat(walkClock, 2f) < 1f ? walkA : walkB;
        }

        void EnsureLamp()
        {
            if (lampGlow != null) return;

            var go = new GameObject("MinerHelmetLamp");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            go.transform.localScale = Vector3.one * 0.75f;
            lampRenderer = go.AddComponent<SpriteRenderer>();
            lampRenderer.sprite = GlowSprite();
            lampRenderer.color = new Color(1f, 0.86f, 0.45f, 0.26f);
            lampRenderer.sortingOrder = (spriteRenderer != null ? spriteRenderer.sortingOrder : 10) + 1;
            lampGlow = go.transform;
        }

        void AnimateLamp()
        {
            if (lampRenderer == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.1f);
            var color = lampRenderer.color;
            color.a = Mathf.Lerp(0.18f, 0.34f, pulse);
            lampRenderer.color = color;
            lampRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 0.82f, pulse);
        }

        static Sprite GlowSprite()
        {
            if (glowSprite != null) return glowSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * 0.9f));
                }
            texture.Apply();
            glowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 32f);
            glowSprite.name = "MinerLampGlow";
            return glowSprite;
        }
    }
}
