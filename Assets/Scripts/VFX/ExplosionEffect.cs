using System.Collections;
using UnityEngine;
using Cainos.PixelArtTopDown_Basic;
using DungeonCleaner.Systems;

namespace DungeonCleaner.VFX
{
    /// <summary>
    /// Self-contained high-impact 2D Explosion effect: expands fireball, shockwave blast ring,
    /// sparks, debris particles, screen shake, and thunderous explosion sound.
    /// </summary>
    public class ExplosionEffect : MonoBehaviour
    {
        private static Sprite cachedFireballSprite;
        private static Sprite cachedShockwaveSprite;
        private static Sprite cachedSparkSprite;
        private static Sprite cachedDebrisSprite;
        private static Material cachedSpriteMaterial;

        public static ExplosionEffect Spawn(Vector3 position, float radius = 2.5f)
        {
            var go = new GameObject("FX_Explosion");
            go.transform.position = position;
            var fx = go.AddComponent<ExplosionEffect>();
            fx.radius = radius;
            return fx;
        }

        public float radius = 2.5f;
        public float duration = 0.45f;

        private SpriteRenderer fireballRenderer;
        private SpriteRenderer shockwaveRenderer;
        private ParticleSystem debrisParticles;

        private void Awake()
        {
            if (cachedFireballSprite == null) cachedFireballSprite = Resources.Load<Sprite>("VFX/fx_explosion_fireball");
            if (cachedShockwaveSprite == null) cachedShockwaveSprite = Resources.Load<Sprite>("VFX/fx_shockwave_ring");
            if (cachedSparkSprite == null) cachedSparkSprite = Resources.Load<Sprite>("VFX/fx_spark_bolt");
            if (cachedDebrisSprite == null) cachedDebrisSprite = Resources.Load<Sprite>("VFX/fx_wood_splinter");

            if (cachedSpriteMaterial == null)
            {
                var s = Shader.Find("Sprites/Default");
                if (s != null) cachedSpriteMaterial = new Material(s);
            }
        }

        private void Start()
        {
            // Play Sound
            SoundManager.Instance?.PlaySound(SoundType.Explosion);

            // Screen Shake
            CameraFollow.Shake(0.32f, 0.32f);

            // Setup Fireball
            var fbObj = new GameObject("Fireball");
            fbObj.transform.SetParent(transform, false);
            fireballRenderer = fbObj.AddComponent<SpriteRenderer>();
            fireballRenderer.sprite = cachedFireballSprite;
            fireballRenderer.sortingLayerName = "Default";
            fireballRenderer.sortingOrder = 15;
            if (cachedSpriteMaterial != null) fireballRenderer.sharedMaterial = cachedSpriteMaterial;

            // Setup Shockwave
            var swObj = new GameObject("Shockwave");
            swObj.transform.SetParent(transform, false);
            shockwaveRenderer = swObj.AddComponent<SpriteRenderer>();
            shockwaveRenderer.sprite = cachedShockwaveSprite;
            shockwaveRenderer.sortingLayerName = "Default";
            shockwaveRenderer.sortingOrder = 14;
            if (cachedSpriteMaterial != null) shockwaveRenderer.sharedMaterial = cachedSpriteMaterial;

            // Setup Particles
            var pObj = new GameObject("DebrisParticles");
            pObj.transform.SetParent(transform, false);
            debrisParticles = pObj.AddComponent<ParticleSystem>();
            var psRenderer = pObj.GetComponent<ParticleSystemRenderer>();
            if (cachedSpriteMaterial != null) psRenderer.sharedMaterial = cachedSpriteMaterial;
            psRenderer.sortingLayerName = "Default";
            psRenderer.sortingOrder = 16;

            var main = debrisParticles.main;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.5f, 1f),
                new Color(1f, 0.35f, 0.05f, 1f)
            );
            main.gravityModifier = 0.5f;
            main.loop = false;

            var emission = debrisParticles.emission;
            emission.rateOverTime = 0;

            var shape = debrisParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.4f;

            debrisParticles.Emit(35);

            StartCoroutine(AnimateExplosion());
        }

        private IEnumerator AnimateExplosion()
        {
            float elapsed = 0f;
            float maxFbScale = radius * 2.2f;
            float maxSwScale = radius * 3.4f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Ease out cubic scale
                float scaleT = 1f - Mathf.Pow(1f - t, 3f);

                // Fireball expansion & fade
                if (fireballRenderer != null)
                {
                    float fbScale = Mathf.Lerp(0.3f, maxFbScale, scaleT);
                    fireballRenderer.transform.localScale = Vector3.one * fbScale;
                    float fbAlpha = t < 0.25f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.25f) / 0.75f);
                    fireballRenderer.color = new Color(1f, 1f, 1f, fbAlpha);
                }

                // Shockwave fast expansion & fade
                if (shockwaveRenderer != null)
                {
                    float swScale = Mathf.Lerp(0.5f, maxSwScale, Mathf.Sqrt(t));
                    shockwaveRenderer.transform.localScale = Vector3.one * swScale;
                    float swAlpha = Mathf.Lerp(1f, 0f, t);
                    shockwaveRenderer.color = new Color(1f, 0.85f, 0.5f, swAlpha);
                }

                yield return null;
            }

            Destroy(gameObject, 0.8f);
        }
    }
}
