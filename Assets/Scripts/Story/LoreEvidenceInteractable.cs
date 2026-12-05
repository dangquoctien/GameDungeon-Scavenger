using DungeonCleaner.Dungeon;
using DungeonCleaner.Player;
using DungeonCleaner.Systems;
using UnityEngine;

namespace DungeonCleaner.Story
{
    public sealed class LoreEvidenceInteractable : RoomInteractable
    {
        [SerializeField] private string evidenceId;
        [SerializeField] private float revealDistance = 3.4f;

        private SpriteRenderer icon;
        private bool revealed;
        private float pulsePhase;

        public void Configure(string id, DungeonRoom owner, Sprite iconSprite, Color accent)
        {
            evidenceId = id;
            room = owner;
            interactionRadius = 2.4f;
            icon = GetComponent<SpriteRenderer>();
            if (icon == null) icon = gameObject.AddComponent<SpriteRenderer>();
            icon.sprite = iconSprite;
            icon.color = accent;
            icon.sortingOrder = 24;
            gameObject.transform.localScale = Vector3.one * 0.85f;
            revealed = false;
            icon.enabled = false;
        }

        private void Update()
        {
            if (icon == null || revealed) return;
            var player = PlayerStats.Instance;
            if (player == null || Vector2.Distance(player.transform.position, transform.position) > revealDistance) return;
            revealed = true;
            icon.enabled = true;
            CombatVfx.Burst(transform.position, icon.color, 9, 1.8f, 0.08f);
        }

        private void LateUpdate()
        {
            if (!revealed || icon == null) return;
            pulsePhase += Time.unscaledDeltaTime * 2.2f;
            float pulse = 0.82f + Mathf.Sin(pulsePhase) * 0.16f;
            icon.transform.localScale = Vector3.one * pulse;
        }

        public override string Prompt(PlayerStats player)
        {
            var record = LoreCaseFile.Get(evidenceId);
            if (record == null) return string.Empty;
            if (LoreCaseFile.IsFound(evidenceId)) return "HỒ SƠ ĐÃ LƯU • " + record.title;
            if (room != null && !room.isCleared) return "DỌN SẠCH PHÒNG • Có dấu vết cần kiểm tra";
            if (player == null || Vector2.Distance(player.transform.position, transform.position) > interactionRadius)
                return "DẤU VẾT • Tiến lại gần để kiểm tra";
            return "F / CHẠM • Kiểm tra " + record.title;
        }

        public override bool TryInteract(PlayerStats player)
        {
            var record = LoreCaseFile.Get(evidenceId);
            if (record == null || !CanInteract(player)) return false;
            LoreCaseFile.RecordFound(evidenceId);
            LoreJournalUI.OpenEvidence(record);
            if (LoreCaseFile.FloorSetComplete(record.floor) && !LoreCaseFile.CacheClaimed(record.floor))
                LoreDiscoveryDirector.SpawnCache(room, transform.position, record.floor);
            return true;
        }
    }
}
