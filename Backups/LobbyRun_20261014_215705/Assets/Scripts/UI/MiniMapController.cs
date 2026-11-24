using UnityEngine;
using UnityEngine.UI;

namespace DungeonCleaner.UI
{
    public class MiniMapController : MonoBehaviour
    {
        public Transform playerTransform;
        public RectTransform playerIcon;
        public float mapScale = 4f;

        private void Update()
        {
            if (playerTransform == null)
            {
                var p = FindFirstObjectByType<Player.PlayerController>();
                if (p != null) playerTransform = p.transform;
            }

            if (playerTransform != null && playerIcon != null)
            {
                playerIcon.anchoredPosition = new Vector2(playerTransform.position.x * mapScale, playerTransform.position.y * mapScale);
            }
        }
    }
}