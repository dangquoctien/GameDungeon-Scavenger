using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using UnityEngine;

namespace DungeonCleaner.Story
{
    public sealed class LoreCacheInteractable : RoomInteractable
    {
        private int floor;
        private SpriteRenderer icon;

        public void Configure(int ownerFloor, DungeonRoom owner, Sprite sprite)
        {
            floor = ownerFloor;
            room = owner;
            interactionRadius = 2.2f;
            icon = gameObject.AddComponent<SpriteRenderer>();
            icon.sprite = sprite;
            icon.color = new Color(1f, 0.78f, 0.22f, 1f);
            icon.sortingOrder = 25;
            transform.localScale = Vector3.one * 1.05f;
        }

        public override string Prompt(PlayerStats player)
        {
            if (LoreCaseFile.CacheClaimed(floor)) return "HỘC HÀNG ĐÃ TRỐNG";
            return room != null && !room.isCleared
                ? "DỌN SẠCH PHÒNG • Hộc hàng vừa lộ ra"
                : "F / CHẠM • Mở hộc hàng giấu kín";
        }

        public override bool TryInteract(PlayerStats player)
        {
            if (player == null || !CanInteract(player) || !LoreCaseFile.ClaimCache(floor)) return false;
            player.AddCoins(12);
            Combat.FloatingText.Create(transform.position + Vector3.up, "CA THƯỞNG BẤT THƯỜNG • +12 TINH THỂ", new Color(1f, 0.78f, 0.22f), 1.2f);
            if (icon != null) icon.color = new Color(0.3f, 0.34f, 0.35f, 0.6f);
            return true;
        }
    }
}
