using UnityEngine;

namespace DungeonCleaner.Systems
{
    public static class CombatVfx
    {
        public static void Burst(Vector3 position, Color color, int count = 7, float speed = 2.2f, float size = 0.08f)
        {
            var go = new GameObject("CombatParticleBurst");
            go.transform.position = position;
            var particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.04f;

            particles.Emit(Mathf.Max(1, count));
            particles.Play();
            Object.Destroy(go, 0.5f);
        }
    }
}
