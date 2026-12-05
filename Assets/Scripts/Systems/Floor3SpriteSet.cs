using UnityEngine;

namespace DungeonCleaner.Systems
{
    /// <summary>
    /// Tham chiếu tường minh tới sprite sàn/tường dùng cho tầng 3.
    /// Tránh dò theo tên object trong scene (dễ vỡ khi đổi tên).
    /// </summary>
    [CreateAssetMenu(menuName = "DungeonCleaner/Floor3 Sprite Set")]
    public class Floor3SpriteSet : ScriptableObject
    {
        public Sprite floorSprite;
        public Sprite wallSprite;

        [Header("Level 3 corporate prototypes")]
        public GameObject fireWolfPrefab;
        public GameObject securityDronePrefab;
    }
}