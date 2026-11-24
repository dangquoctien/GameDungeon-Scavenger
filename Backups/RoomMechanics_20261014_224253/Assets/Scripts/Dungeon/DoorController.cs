using UnityEngine;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Dungeon
{
    public class DoorController : MonoBehaviour
    {
        public bool isOpen = true;
        public SpriteRenderer doorSprite;
        public Collider2D doorCollider;
        public Color openColor = new Color(0f, 1f, 0.5f, 0.4f);
        public Color closedColor = new Color(1f, 0.1f, 0.1f, 0.9f);

        private void Awake()
        {
            if (doorSprite == null) doorSprite = GetComponent<SpriteRenderer>();
            if (doorCollider == null) doorCollider = GetComponent<Collider2D>();
        }

        public void SetDoorState(bool open)
        {
            isOpen = open;
            if (doorCollider != null)
            {
                doorCollider.isTrigger = open; // When open, player can pass through
            }

            if (doorSprite != null)
            {
                doorSprite.color = open ? openColor : closedColor;
            }

            SoundManager.Instance?.PlaySound(open ? SoundType.DoorOpen : SoundType.DoorClose);
        }
    }
}