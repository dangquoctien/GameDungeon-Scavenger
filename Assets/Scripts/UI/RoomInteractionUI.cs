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
        private RoomInteractable nearest;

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
                var activeList = RoomInteractable.Active;
                for (int i = 0; i < activeList.Count; i++)
                {
                    var item = activeList[i];
                    if (item == null) continue;

                    float d = Vector2.Distance(player.transform.position, item.transform.position);
                    if (d <= item.interactionRadius && d < best)
                    {
                        nearest = item;
                        best = d;
                    }
                }
            }

            if (panel != null)
            {
                panel.SetActive(nearest != null);
            }

            if (nearest == null) return;

            if (prompt != null)
            {
                prompt.text = nearest.Prompt(player);
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                Interact();
            }
        }

        public void Interact()
        {
            if (nearest != null && player != null)
            {
                nearest.TryInteract(player);
            }
        }
    }
}
