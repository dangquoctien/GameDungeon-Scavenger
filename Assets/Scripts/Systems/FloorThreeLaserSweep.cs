using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DungeonCleaner.Enemies;
using DungeonCleaner.Player;

namespace DungeonCleaner.Systems
{
    /// <summary>Telegraphed red scan beam used by DungeonCorp security cameras on Floor 3.</summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(LineRenderer))]
    public sealed class FloorThreeLaserSweep : MonoBehaviour
    {
        public float beamLength = 15f;
        public float warningTime = 0.95f;
        public float activeTime = 0.78f;
        public float idleTime = 1.9f;
        public float damage = 1.25f;
        public float sweepAngle = 38f;

        BoxCollider2D beamCollider;
        LineRenderer beam;
        readonly HashSet<Component> hitThisPulse = new HashSet<Component>();
        float baseAngle;
        bool active;

        void Awake()
        {
            beamCollider = GetComponent<BoxCollider2D>();
            beam = GetComponent<LineRenderer>();
            ConfigureVisuals();
        }

        public void Configure(float length, float angle)
        {
            beamLength = Mathf.Max(4f, length);
            baseAngle = angle;
            transform.rotation = Quaternion.Euler(0f, 0f, baseAngle);
            ConfigureVisuals();
        }

        void Start()
        {
            StartCoroutine(BeamCycle());
        }

        void ConfigureVisuals()
        {
            if (beamCollider == null) beamCollider = GetComponent<BoxCollider2D>();
            if (beam == null) beam = GetComponent<LineRenderer>();
            if (beamCollider != null)
            {
                beamCollider.isTrigger = true;
                beamCollider.size = new Vector2(beamLength, 0.28f);
                beamCollider.offset = Vector2.zero;
            }

            if (beam == null) return;
            beam.useWorldSpace = false;
            beam.positionCount = 2;
            beam.SetPosition(0, new Vector3(-beamLength * 0.5f, 0f, 0f));
            beam.SetPosition(1, new Vector3(beamLength * 0.5f, 0f, 0f));
            beam.startWidth = 0.11f;
            beam.endWidth = 0.055f;
            beam.numCapVertices = 2;
            beam.sortingOrder = 25;
            beam.startColor = new Color(1f, 0.18f, 0.12f, 0.12f);
            beam.endColor = new Color(1f, 0.25f, 0.12f, 0.06f);
            if (beam.sharedMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null) beam.sharedMaterial = new Material(shader);
            }
        }

        IEnumerator BeamCycle()
        {
            while (true)
            {
                active = false;
                hitThisPulse.Clear();
                transform.rotation = Quaternion.Euler(0f, 0f, baseAngle);
                SetBeamColor(new Color(1f, 0.12f, 0.08f, 0.1f));
                yield return new WaitForSeconds(idleTime);

                float elapsed = 0f;
                while (elapsed < warningTime)
                {
                    float blink = Mathf.PingPong(elapsed * 7f, 1f);
                    SetBeamColor(Color.Lerp(new Color(1f, 0.12f, 0.08f, 0.16f), new Color(1f, 0.18f, 0.08f, 0.85f), blink));
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                active = true;
                hitThisPulse.Clear();
                elapsed = 0f;
                while (elapsed < activeTime)
                {
                    float sweep = Mathf.Sin((elapsed / Mathf.Max(0.01f, activeTime)) * Mathf.PI) * sweepAngle;
                    transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + sweep);
                    SetBeamColor(new Color(1f, 0.035f, 0.025f, 0.95f));
                    elapsed += Time.deltaTime;
                    yield return null;
                }

                active = false;
                transform.rotation = Quaternion.Euler(0f, 0f, baseAngle);
                SetBeamColor(new Color(1f, 0.12f, 0.08f, 0.1f));
            }
        }

        void SetBeamColor(Color color)
        {
            if (beam == null) return;
            beam.startColor = color;
            beam.endColor = new Color(color.r, color.g, color.b, color.a * 0.45f);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!active || other == null) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                var health = player.GetComponent<PlayerHealth>();
                if (health != null && !health.IsDead && hitThisPulse.Add(health))
                    health.TakeDamage(damage, Vector2.zero);
                return;
            }

            var enemy = other.GetComponentInParent<EnemyBase>();
            if (enemy != null && !enemy.IsDead && hitThisPulse.Add(enemy))
                enemy.TakeDamage(damage * 2f, Vector2.zero);
        }

        void OnDestroy()
        {
            if (beam != null && beam.sharedMaterial != null && beam.sharedMaterial.name.Contains("(Instance)"))
                Destroy(beam.sharedMaterial);
        }
    }
}