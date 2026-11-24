using UnityEngine;

namespace DungeonCleaner.Player
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerSpriteFlip : MonoBehaviour
    {
        [SerializeField] private PlayerController controller;

        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (controller == null)
                controller = GetComponentInParent<PlayerController>();
        }

        private void Update()
        {
            if (controller == null)
                return;

            float x = controller.MoveInput.x;

            if (x > 0.01f)
                spriteRenderer.flipX = false;
            else if (x < -0.01f)
                spriteRenderer.flipX = true;
            // else: leave unchanged — keep last facing direction
        }
    }
}
