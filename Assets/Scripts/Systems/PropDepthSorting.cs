using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DungeonCleaner.Player;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Restores map props whose SpriteRenderer points at a Sorting Layer that no longer exists in this project
    /// (the imported Cainos prop prefabs all reference a missing layer, so Unity skips them and they are never
    /// drawn), and depth-sorts those props against the player so the character is covered by a pillar, crate,
    /// statue... whenever it walks behind its base.
    /// </summary>
    public sealed class PropDepthSorting : MonoBehaviour
    {
        // Layer used by every PF Props / PF Struct prefab in Assets/Prefabs/Dungeon.
        private const int PropLayer = 20;
        private const int FallbackPlayerOrder = 10;
        private const int ShadowSortingOrder = 1; // above the floor (0), below walls (5) and the props themselves
        private const float FootBias = 0.05f;
        private const float RescanInterval = 1f;

        private static Material spriteMaterial;
        private static Material shadowMaterial;

        private sealed class Prop
        {
            public SpriteRenderer Main;
            public readonly List<SpriteRenderer> Follow = new List<SpriteRenderer>();
            public readonly List<SpriteRenderer> Shadows = new List<SpriteRenderer>();
            public float FootY;
        }

        private readonly List<Prop> props = new List<Prop>();
        private SpriteRenderer playerRenderer;
        private float nextRescan;
        private bool reported;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RegisterHooks()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Spawn();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Spawn();

        private static void Spawn()
        {
            if (FindAnyObjectByType<PropDepthSorting>() != null) return;
            new GameObject("PropDepthSorting").AddComponent<PropDepthSorting>();
        }

        private void Awake() => Rebuild();

        private void LateUpdate()
        {
            if (Time.time >= nextRescan) Rebuild();

            var player = PlayerStats.Instance;
            if (player == null) return;
            if (playerRenderer == null) playerRenderer = player.GetComponent<SpriteRenderer>();

            int playerOrder = playerRenderer != null ? playerRenderer.sortingOrder : FallbackPlayerOrder;
            float playerFootY = playerRenderer != null
                ? playerRenderer.bounds.min.y
                : player.transform.position.y - 0.45f;

            for (int i = 0; i < props.Count; i++)
            {
                var prop = props[i];
                if (prop.Main == null) continue;

                // When the player's feet are above the prop's base the player stands behind it, so the prop draws on top.
                int order = playerFootY > prop.FootY + FootBias ? playerOrder + 1 : playerOrder - 1;
                ApplyOrder(prop, order);
            }
        }

        private static void ApplyOrder(Prop prop, int order)
        {
            if (prop.Main.sortingOrder != order) prop.Main.sortingOrder = order;
            for (int i = 0; i < prop.Follow.Count; i++)
            {
                var renderer = prop.Follow[i];
                if (renderer != null && renderer.sortingOrder != order) renderer.sortingOrder = order;
            }
            for (int i = 0; i < prop.Shadows.Count; i++)
            {
                var renderer = prop.Shadows[i];
                if (renderer != null && renderer.sortingOrder != ShadowSortingOrder) renderer.sortingOrder = ShadowSortingOrder;
            }
        }

        private void Rebuild()
        {
            nextRescan = Time.time + RescanInterval;
            props.Clear();

            var renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude);
            var groups = new Dictionary<Transform, List<SpriteRenderer>>();
            int repaired = 0;
            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;

                Transform root = FindPropRoot(renderer.transform);
                bool isProp = root != null;
                bool isShadow = isProp && IsShadow(renderer);
                if (Normalize(renderer, isShadow)) repaired++;

                if (!isProp) continue;
                if (!groups.TryGetValue(root, out var list))
                {
                    list = new List<SpriteRenderer>();
                    groups.Add(root, list);
                }
                list.Add(renderer);
            }

            foreach (var group in groups)
            {
                var list = group.Value;
                var prop = new Prop();
                foreach (var renderer in list)
                {
                    if (renderer.transform == group.Key) { prop.Main = renderer; break; }
                }
                if (prop.Main == null) prop.Main = list[0];

                foreach (var renderer in list)
                {
                    if (renderer == prop.Main) continue;
                    if (IsShadow(renderer)) prop.Shadows.Add(renderer);
                    else prop.Follow.Add(renderer);
                }

                prop.FootY = prop.Main.bounds.min.y;
                props.Add(prop);
            }

            if (!reported)
            {
                reported = true;
                Debug.Log($"[PropDepthSorting] {props.Count} props tracked, {repaired} sprite renderers repaired (sorting layer / material).");
            }
        }

        /// <summary>
        /// The props were imported from another project: their sorting layer id does not exist here and Unity does
        /// not draw renderers pointing at a missing layer, so force the only layer this project has. The imported
        /// sprite material is also swapped for the built-in sprite shader when it points at the Cainos shadow-mask
        /// shader, because that stencil-based shader is what silently drops the props in this render setup.
        /// </summary>
        private static bool Normalize(SpriteRenderer renderer, bool isShadow)
        {
            bool changed = false;

            if (renderer.sortingLayerID != 0)
            {
                renderer.sortingLayerID = 0; // "Default" is the only sorting layer defined in this project.
                changed = true;
            }

            var material = renderer.sharedMaterial;
            if (material == null || material.shader == null || !material.shader.isSupported ||
                material.shader.name.StartsWith("Cainos/", System.StringComparison.Ordinal))
            {
                if (isShadow)
                {
                    renderer.sharedMaterial = ShadowMaterial();
                    if (renderer.color.a > 0.99f)
                        renderer.color = new Color(0.16f, 0.11f, 0.08f, 0.62f);
                }
                else
                {
                    renderer.sharedMaterial = SpriteMaterial();
                }
                changed = true;
            }

            return changed;
        }

        private static Material SpriteMaterial()
        {
            if (spriteMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                spriteMaterial = shader != null ? new Material(shader) : null;
            }
            return spriteMaterial;
        }

        private static Material ShadowMaterial()
        {
            if (shadowMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                shadowMaterial = shader != null ? new Material(shader) : null;
            }
            return shadowMaterial;
        }

        private static bool IsShadow(SpriteRenderer renderer)
        {
            return renderer.gameObject.name.IndexOf("shadow", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Transform FindPropRoot(Transform transform)
        {
            Transform root = null;
            for (var current = transform; current != null; current = current.parent)
                if (current.gameObject.layer == PropLayer) root = current;
            return root;
        }
    }
}
