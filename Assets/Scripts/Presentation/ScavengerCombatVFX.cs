using UnityEngine;
using DungeonCleaner.Enemies;

namespace DungeonCleaner.Presentation
{
    /// <summary>Lightweight, type-specific 2D combat presentation for the DungeonScavenger roster.</summary>
    [DisallowMultipleComponent]
    public sealed class ScavengerCombatVFX : MonoBehaviour
    {
        public enum Style { Auto, Slime, Goblin, Drone, Shade, Golem, Healer, Player }
        public Style style = Style.Auto;
        public float runEmission = 2.5f;
        public float hitEmission = 20f;
        public float deathEmission = 38f;

        ParticleSystem particles;
        ParticleSystem.EmissionModule emission;
        ParticleSystem.MainModule main;
        Rigidbody2D body;
        EnemyBase enemy;
        float previousHealth;
        bool deathPlayed;
        float nextAmbient;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            enemy = GetComponent<EnemyBase>();
            if (style == Style.Auto) style = GuessStyle();
            if (enemy != null) previousHealth = enemy.currentHealth;
            BuildParticles();
        }

        Style GuessStyle()
        {
            string n = gameObject.name.ToLowerInvariant();
            if (n.Contains("slime")) return Style.Slime;
            if (n.Contains("drone")) return Style.Drone;
            if (n.Contains("hound") || n.Contains("goblin")) return Style.Goblin;
            if (n.Contains("kol") || n.Contains("golem") || n.Contains("boss")) return Style.Golem;
            if (n.Contains("shade") || n.Contains("shadow")) return Style.Shade;
            if (n.Contains("mender") || n.Contains("heal")) return Style.Healer;
            return Style.Player;
        }

        Color Tint()
        {
            switch (style)
            {
                case Style.Slime: return new Color(.35f, 1f, .08f, .92f);
                case Style.Goblin: return new Color(1f, .66f, .16f, .95f);
                case Style.Drone: return new Color(1f, .12f, .12f, .95f);
                case Style.Shade: return new Color(.66f, .16f, 1f, .95f);
                case Style.Golem: return new Color(1f, .73f, .12f, .95f);
                case Style.Healer: return new Color(.5f, 1f, .22f, .95f);
                default: return new Color(1f, .28f, .83f, .9f);
            }
        }

        void BuildParticles()
        {
            var child = new GameObject("TypeSpecificVFX");
            child.transform.SetParent(transform, false);
            child.transform.localPosition = Vector3.zero;
            particles = child.AddComponent<ParticleSystem>();
            main = particles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.24f, .65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.25f, 1.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .11f);
            main.startColor = Tint();
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = style == Style.Golem ? .45f : .28f;
            var renderer = child.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 12;
            emission = particles.emission;
            emission.rateOverTime = 0;
            particles.Play();
            nextAmbient = Time.time + Random.Range(.5f, 1.8f);
        }

        void Update()
        {
            if (particles == null) return;
            if (enemy != null)
            {
                if (enemy.currentHealth < previousHealth) Burst(hitEmission);
                previousHealth = enemy.currentHealth;
                if (enemy.IsDead && !deathPlayed)
                {
                    deathPlayed = true;
                    Burst(deathEmission);
                    Destroy(gameObject, .75f);
                    return;
                }
            }
            if (body != null && body.linearVelocity.sqrMagnitude > .5f)
            {
                if (Time.time >= nextAmbient)
                {
                    Burst(runEmission);
                    nextAmbient = Time.time + (style == Style.Drone ? .18f : .42f);
                }
            }
            else if (style == Style.Shade && Time.time >= nextAmbient)
            {
                Burst(2f);
                nextAmbient = Time.time + 1.15f;
            }
        }

        public void PlayAttack()
        {
            Burst(style == Style.Drone ? 10f : 14f);
        }

        void Burst(float amount)
        {
            if (particles == null) return;
            particles.Emit(Mathf.Max(1, Mathf.RoundToInt(amount)));
        }
    }
}