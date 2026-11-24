using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    /// <summary>
    /// A hidden chest that only reveals itself when the player walks nearby.
    /// Used for random chest spawns in Floor 1 and Floor 2.
    /// </summary>
    public sealed class HiddenTreasureChest : MonoBehaviour
    {
        [SerializeField] private float revealDistance = 3.8f;
        private bool isRevealed = false;
        private Renderer[] childRenderers;
        private Canvas[] childCanvases;
        private Collider2D interactionCollider;

        private void Awake()
        {
            childRenderers = GetComponentsInChildren<Renderer>(true);
            childCanvases = GetComponentsInChildren<Canvas>(true);
            interactionCollider = GetComponent<Collider2D>();

            // Initially hide the chest visual elements
            SetVisibility(false);
        }

        private void Update()
        {
            if (isRevealed) return;

            var player = Player.PlayerStats.Instance;
            if (player == null) return;

            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist <= revealDistance)
            {
                Reveal();
            }
        }

        private void SetVisibility(bool visible)
        {
            if (childRenderers != null)
            {
                for (int i = 0; i < childRenderers.Length; i++)
                {
                    if (childRenderers[i] != null) childRenderers[i].enabled = visible;
                }
            }
            if (childCanvases != null)
            {
                for (int i = 0; i < childCanvases.Length; i++)
                {
                    if (childCanvases[i] != null) childCanvases[i].enabled = visible;
                }
            }
            if (interactionCollider != null)
            {
                interactionCollider.enabled = visible;
            }
        }

        public void Reveal()
        {
            if (isRevealed) return;
            isRevealed = true;
            SetVisibility(true);

            // Spawn glint burst effect and play sound
            CombatVfx.Burst(transform.position, new Color(1f, 0.85f, 0.3f, 1f), count: 16, speed: 2.8f, size: 0.12f);
            SoundManager.EnsureExists()?.PlaySound(SoundType.PickupCrystal);
        }
    }
}
