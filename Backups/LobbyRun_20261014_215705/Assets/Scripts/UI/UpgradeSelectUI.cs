using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    public class UpgradeSelectUI : MonoBehaviour
    {
        [Header("Card 1")]
        public Text title1;
        public Text corpDesc1;
        public Text effect1;
        public Button button1;

        [Header("Card 2")]
        public Text title2;
        public Text corpDesc2;
        public Text effect2;
        public Button button2;

        [Header("Card 3")]
        public Text title3;
        public Text corpDesc3;
        public Text effect3;
        public Button button3;

        private UpgradeOption[] currentOptions;

        private void Awake()
        {
            // The popup is inactive in the scene; activating it must not hide it again.
            if (button1 != null) button1.onClick.AddListener(() => ChooseOption(0));
            if (button2 != null) button2.onClick.AddListener(() => ChooseOption(1));
            if (button3 != null) button3.onClick.AddListener(() => ChooseOption(2));
        }

        public void ShowUpgradeSelection()
        {
            currentOptions = UpgradeDatabase.GetRandomThree();
            GameManager.Instance?.SetState(GameState.UpgradeSelection);
            gameObject.SetActive(true);

            // Setup Card 1
            if (title1 != null) title1.text = currentOptions[0].title;
            if (corpDesc1 != null) corpDesc1.text = currentOptions[0].corporateDescription;
            if (effect1 != null) effect1.text = currentOptions[0].effectDescription;

            // Setup Card 2
            if (title2 != null) title2.text = currentOptions[1].title;
            if (corpDesc2 != null) corpDesc2.text = currentOptions[1].corporateDescription;
            if (effect2 != null) effect2.text = currentOptions[1].effectDescription;

            // Setup Card 3
            if (title3 != null) title3.text = currentOptions[2].title;
            if (corpDesc3 != null) corpDesc3.text = currentOptions[2].corporateDescription;
            if (effect3 != null) effect3.text = currentOptions[2].effectDescription;
        }

        public void ChooseOption(int index)
        {
            if (currentOptions == null || index < 0 || index >= currentOptions.Length) return;

            PlayerStats player = FindFirstObjectByType<PlayerStats>();
            if (player != null)
            {
                currentOptions[index].applyAction?.Invoke(player);
            }

            SoundManager.Instance?.PlaySound(SoundType.UpgradeSelect);
            gameObject.SetActive(false);
            GameManager.Instance?.SetState(GameState.Playing);
        }
    }
}