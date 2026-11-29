using UnityEngine;
using UnityEngine.UI;
using DungeonCleaner.Systems;
using DungeonCleaner.Player;

namespace DungeonCleaner.UI
{
    public class UpgradeSelectUI : MonoBehaviour
    {
        [Header("Option 1 UI")]
        public Text title1;
        public Text corpDesc1;
        public Text effect1;

        [Header("Option 2 UI")]
        public Text title2;
        public Text corpDesc2;
        public Text effect2;

        [Header("Option 3 UI")]
        public Text title3;
        public Text corpDesc3;
        public Text effect3;

        [Header("Buttons & Icons")]
        public Button button1;
        public Button button2;
        public Button button3;
        public Image[] icons;
        public Sprite[] iconSprites;

        private UpgradeOption[] currentOptions;
        private bool pending;

        public bool HasPendingChoice => pending;
        public UpgradeOption[] CurrentOptions => currentOptions;

        private void Awake()
        {
            if (button1 != null) button1.onClick.AddListener(() => ChooseOption(0));
            if (button2 != null) button2.onClick.AddListener(() => ChooseOption(1));
            if (button3 != null) button3.onClick.AddListener(() => ChooseOption(2));
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) ChooseOption(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) ChooseOption(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) ChooseOption(2);
        }

        public void ShowUpgradeSelection()
        {
            if (pending) return;
            bool miner = RunSession.Character != null && MinerAppearance.IsMiner(RunSession.Character);
            currentOptions = UpgradeDatabase.GetRandomThree(miner);
            if (currentOptions == null || currentOptions.Length == 0) return;

            pending = true;
            gameObject.SetActive(true);

            GameManager.Instance?.SetState(GameState.UpgradeSelection);
            SoundManager.Instance?.PlaySound(SoundType.UpgradeSelect);

            var titles = new[] { title1, title2, title3 };
            var descs = new[] { corpDesc1, corpDesc2, corpDesc3 };
            var effects = new[] { effect1, effect2, effect3 };
            var buttons = new[] { button1, button2, button3 };

            for (int i = 0; i < 3; i++)
            {
                if (buttons[i] != null)
                {
                    buttons[i].gameObject.SetActive(i < currentOptions.Length);
                }

                if (i >= currentOptions.Length) continue;

                var o = currentOptions[i];
                if (titles[i] != null) titles[i].text = o.title;
                if (descs[i] != null) descs[i].text = o.corporateDescription;
                if (effects[i] != null)
                {
                    effects[i].text = o.effectDescription + $"\n\nRank {UpgradeDatabase.Count(o.id) + 1} / {o.maxStacks}";
                }

                if (icons != null && i < icons.Length && icons[i] != null && iconSprites != null && o.iconIndex < iconSprites.Length)
                {
                    icons[i].sprite = iconSprites[o.iconIndex];
                }
            }
        }

        public void ChooseOption(int index)
        {
            if (!pending || currentOptions == null || index < 0 || index >= currentOptions.Length) return;

            pending = false;
            var player = FindAnyObjectByType<PlayerStats>();
            UpgradeDatabase.Apply(currentOptions[index], player);

            SoundManager.Instance?.PlaySound(SoundType.TerminalBeep);
            gameObject.SetActive(false);

            GameManager.Instance?.SetState(GameState.Playing);
        }
    }
}
