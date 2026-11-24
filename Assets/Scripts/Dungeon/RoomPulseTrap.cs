using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Player;
using DungeonCleaner.Enemies;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// Electro-pulse hazard trap. Cycles through Safe (idle hum), Warning (blinking hazard ring + sparks),
    /// and Active (high-voltage electric discharge burst, lightning arcs, and shock damage).
    /// </summary>
    public class RoomPulseTrap : MonoBehaviour
    {
        [Header("Trap Settings")]
        public DungeonRoom room;
        public SpriteRenderer visual;
        public float radius = 1.15f;
        public float safeDuration = 2.4f;
        public float warningDuration = 1.1f;
        public float activeDuration = 0.75f;
        public float phaseOffset;

        public enum TrapPhase { Safe, Warning, Active }
        public TrapPhase Phase { get; private set; }

        private readonly HashSet<Component> hit = new HashSet<Component>();
        private float timer;
        private bool running;

        // Visual components
        private SpriteRenderer warningRingRenderer;
        private ParticleSystem sparkParticles;
        private LineRenderer[] arcLines;
        private Transform coreGlow;
        private float arcTimer;

        private static Sprite cachedPlateSprite;
        private static Sprite cachedRingSprite;
        private static Sprite cachedSparkSprite;
        private static Material cachedParticleMaterial;

        private void Awake()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            timer = phaseOffset;
            InitializeVisuals();
        }

        private void InitializeVisuals()
        {
            if (cachedPlateSprite == null) cachedPlateSprite = Resources.Load<Sprite>("Dungeon/Traps/trap_electric_plate");
            if (cachedRingSprite == null) cachedRingSprite = Resources.Load<Sprite>("Dungeon/Traps/trap_warning_ring");
            if (cachedSparkSprite == null) cachedSparkSprite = Resources.Load<Sprite>("VFX/fx_spark_bolt");

            // Setup base plate
            if (visual != null)
            {
                if (cachedPlateSprite != null && (visual.sprite == null || visual.sprite.name.Contains("Portal")))
                {
                    visual.sprite = cachedPlateSprite;
                    visual.size = new Vector2(radius * 1.8f, radius * 1.8f);
                }
                visual.sortingLayerName = "Default";
                visual.sortingOrder = -1;
            }

            // Setup warning ring child
            var ringObj = transform.Find("WarningRing");
            if (ringObj == null)
            {
                var go = new GameObject("WarningRing");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
                float scale = (radius * 2f) / (cachedRingSprite != null ? cachedRingSprite.bounds.size.x : 2f);
                go.transform.localScale = Vector3.one * scale;
                warningRingRenderer = go.AddComponent<SpriteRenderer>();
                warningRingRenderer.sprite = cachedRingSprite;
                warningRingRenderer.sortingLayerName = "Default";
                warningRingRenderer.sortingOrder = 0;
                warningRingRenderer.color = new Color(1f, 0.6f, 0.1f, 0f);
            }
            else warningRingRenderer = ringObj.GetComponent<SpriteRenderer>();

            // Setup Spark Particle System
            var pObj = transform.Find("SparkParticles");
            if (pObj == null)
            {
                var go = new GameObject("SparkParticles");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.zero;
                sparkParticles = go.AddComponent<ParticleSystem>();
                var psRenderer = go.GetComponent<ParticleSystemRenderer>();
                
                if (cachedParticleMaterial == null)
                {
                    var shader = Shader.Find("Sprites/Default");
                    if (shader != null) cachedParticleMaterial = new Material(shader);
                }
                if (cachedParticleMaterial != null) psRenderer.sharedMaterial = cachedParticleMaterial;
                psRenderer.sortingLayerName = "Default";
                psRenderer.sortingOrder = 2;

                var main = sparkParticles.main;
                main.playOnAwake = false;
                main.startLifetime = 0.25f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.32f);
                main.startColor = new Color(0.2f, 0.85f, 1f, 1f);
                main.loop = false;

                var emission = sparkParticles.emission;
                emission.rateOverTime = 0;

                var shape = sparkParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = radius * 0.75f;
            }
            else sparkParticles = pObj.GetComponent<ParticleSystem>();

            // Setup Electric Arcs
            if (arcLines == null || arcLines.Length == 0)
            {
                arcLines = new LineRenderer[3];
                for (int i = 0; i < arcLines.Length; i++)
                {
                    var lineObj = new GameObject("ArcLine_" + i);
                    lineObj.transform.SetParent(transform, false);
                    var lr = lineObj.AddComponent<LineRenderer>();
                    lr.positionCount = 4;
                    lr.startWidth = 0.06f;
                    lr.endWidth = 0.02f;
                    lr.useWorldSpace = true;
                    lr.sortingLayerName = "Default";
                    lr.sortingOrder = 3;
                    if (cachedParticleMaterial != null) lr.sharedMaterial = cachedParticleMaterial;
                    lr.startColor = new Color(0.6f, 0.95f, 1f, 1f);
                    lr.endColor = new Color(0.1f, 0.5f, 1f, 0f);
                    lr.enabled = false;
                    arcLines[i] = lr;
                }
            }
        }

        private void Update()
        {
            bool enabledNow = room != null && room.isPlayerInside && !room.isCleared;
            if (!enabledNow)
            {
                running = false;
                Phase = TrapPhase.Safe;
                timer = phaseOffset;
                hit.Clear();
                DisableArcs();
                Paint();
                return;
            }

            if (!running)
            {
                running = true;
                Phase = TrapPhase.Safe;
            }

            timer += Time.deltaTime;
            float duration = Phase == TrapPhase.Safe ? safeDuration : Phase == TrapPhase.Warning ? warningDuration : activeDuration;

            if (timer >= duration)
            {
                timer = 0f;
                var nextPhase = (TrapPhase)(((int)Phase + 1) % 3);
                SetPhase(nextPhase);
            }

            AnimatePhase();
            Paint();
        }

        private void SetPhase(TrapPhase newPhase)
        {
            Phase = newPhase;
            hit.Clear();

            if (Phase == TrapPhase.Active)
            {
                SoundManager.Instance?.PlaySound(SoundType.ElectricShock);
                if (sparkParticles != null) sparkParticles.Emit(25);
            }
            else if (Phase == TrapPhase.Safe)
            {
                DisableArcs();
            }
        }

        private void AnimatePhase()
        {
            if (Phase == TrapPhase.Warning)
            {
                if (warningRingRenderer != null)
                {
                    float flash = 0.45f + 0.45f * Mathf.Sin(Time.time * 24f);
                    warningRingRenderer.color = new Color(1f, 0.65f, 0.1f, flash);
                }

                // Random small warning sparks
                if (sparkParticles != null && Random.value < 0.15f)
                {
                    sparkParticles.Emit(1);
                }
                DisableArcs();
            }
            else if (Phase == TrapPhase.Active)
            {
                if (warningRingRenderer != null)
                {
                    warningRingRenderer.color = new Color(0.2f, 0.9f, 1f, 0.85f);
                }

                // Update discharge lightning arcs
                arcTimer += Time.deltaTime;
                if (arcTimer >= 0.05f)
                {
                    arcTimer = 0f;
                    UpdateDischargeArcs();
                }
            }
            else // Safe
            {
                if (warningRingRenderer != null)
                {
                    warningRingRenderer.color = new Color(0.2f, 0.6f, 0.8f, 0f);
                }
                DisableArcs();
            }
        }

        private void UpdateDischargeArcs()
        {
            if (arcLines == null) return;
            Vector3 center = transform.position;

            for (int i = 0; i < arcLines.Length; i++)
            {
                var lr = arcLines[i];
                if (lr == null) continue;
                lr.enabled = true;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(radius * 0.4f, radius);
                Vector3 end = center + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f);
                Vector3 mid1 = Vector3.Lerp(center, end, 0.33f) + (Vector3)(Random.insideUnitCircle * 0.2f);
                Vector3 mid2 = Vector3.Lerp(center, end, 0.66f) + (Vector3)(Random.insideUnitCircle * 0.2f);

                lr.SetPosition(0, center);
                lr.SetPosition(1, mid1);
                lr.SetPosition(2, mid2);
                lr.SetPosition(3, end);
            }
        }

        private void DisableArcs()
        {
            if (arcLines == null) return;
            for (int i = 0; i < arcLines.Length; i++)
            {
                if (arcLines[i] != null) arcLines[i].enabled = false;
            }
        }

        private void Paint()
        {
            if (visual == null) return;
            switch (Phase)
            {
                case TrapPhase.Safe:
                    visual.color = new Color(0.7f, 0.85f, 1f, 0.9f);
                    break;
                case TrapPhase.Warning:
                    visual.color = Color.Lerp(new Color(1f, 0.7f, 0.2f, 1f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 20f));
                    break;
                case TrapPhase.Active:
                    visual.color = new Color(0.85f, 0.95f, 1f, 1f);
                    break;
            }
        }

        private void FixedUpdate()
        {
            if (!running || Phase != TrapPhase.Active) return;

            var colliders = Physics2D.OverlapCircleAll(transform.position, radius);
            for (int i = 0; i < colliders.Length; i++)
            {
                var c = colliders[i];
                var p = c.GetComponentInParent<PlayerHealth>();
                var e = c.GetComponentInParent<EnemyBase>();

                if (p != null && hit.Add(p))
                {
                    p.TakeDamage(1, Vector2.zero);
                    ZapVictim(p.transform.position);
                }
                else if (e != null && !e.IsDead && hit.Add(e))
                {
                    e.TakeDamage(5, Vector2.zero);
                    ZapVictim(e.transform.position);
                }
            }
        }

        private void ZapVictim(Vector3 victimPos)
        {
            SoundManager.Instance?.PlaySound(SoundType.ElectricShock);
            FloatingText.Create(victimPos + Vector3.up * 0.4f, "SỐC ĐIỆN!", new Color(0.3f, 0.9f, 1f));
            if (sparkParticles != null) sparkParticles.Emit(12);

            // Lightning zap line directly to victim
            if (arcLines != null && arcLines.Length > 0 && arcLines[0] != null)
            {
                var lr = arcLines[0];
                lr.enabled = true;
                lr.SetPosition(0, transform.position);
                Vector3 mid = Vector3.Lerp(transform.position, victimPos, 0.5f) + (Vector3)(Random.insideUnitCircle * 0.25f);
                lr.SetPosition(1, mid);
                lr.SetPosition(2, mid);
                lr.SetPosition(3, victimPos);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
