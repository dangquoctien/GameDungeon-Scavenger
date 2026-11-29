using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Player;
using DungeonCleaner.Dungeon;
using DungeonCleaner.Systems;

namespace DungeonCleaner.UI
{
    public class RoomInteractionUI : MonoBehaviour
    {
        public GameObject panel;
        public Text prompt;
        public Button button;

        private PlayerStats player;
        private UnityEngine.Object nearest;

        private void Start()
        {
            player = PlayerStats.Instance;
            if (button != null)
            {
                button.onClick.AddListener(Interact);
            }
        }

        private void Update()
        {
            if (player == null)
            {
                return;
            }

            nearest = null;
            float best = float.PositiveInfinity;

            if (!SettingsOverlay.IsOpen && GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                // LV3 (DarkCathedral_Catacombs) builds DungeonRoom at runtime instead of
                // RoomInteractable scene objects, so Active is empty and the UI panel
                // would stay hidden. Fall back to the room list and pick the nearest.
                if (RoomInteractable.Active.Count > 0)
                {
                    foreach (var item in RoomInteractable.Active)
                    {
                        if (item == null) continue;

                        float d = Vector2.Distance(player.transform.position, item.transform.position);
                        if (d <= item.interactionRadius && d < best)
                        {
                            nearest = item;
                            best = d;
                        }
                    }
                }
                else
                {
                    // LV3 builds DungeonRoom at runtime; fallback: nearest room (no
                    // RoomInteractable instances in the scene), uses a generous pickup
                    // distance so room context shows even without an interact object.
                    float fallbackRadius = 12f;
                    foreach (var room in DungeonRoom.ActiveRooms)
                    {
                        if (room == null) continue;

                        float d = Vector2.Distance(player.transform.position, room.transform.position);
                        if (d <= fallbackRadius && d < best)
                        {
                            nearest = room;
                            best = d;
                        }
                    }
                }
            }

            // Chỉ hiện panel và cho phép tương tác khi tìm thấy RoomInteractable (rương, trạm hồi phục, shop...)
            if (nearest is not RoomInteractable interactable)
            {
                if (panel != null) panel.SetActive(false);
                return;
            }

            if (panel != null)
            {
                panel.SetActive(true);
            }

            if (prompt != null)
            {
                prompt.text = interactable.Prompt(player);
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                Interact();
            }
        }

        public void Interact()
        {
            if (nearest is RoomInteractable interactable)
            {
                interactable.TryInteract(player);
                return;
            }

            // LV3 builds DungeonRoom as the room context; interact via the player on F.
            // (RoomInteractionUI already handles F in Update.)
            if (nearest != null)
            {
                Debug.Log("[RoomInteractionUI] Room context is DungeonRoom at LV3; Interact handled by F key.");
            }
        }
    }
}
