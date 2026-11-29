using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DungeonCleaner.Combat;

namespace DungeonCleaner.Player
{
    /// <summary>Routes player input to one actor and lets the squad companions run AI.</summary>
    public sealed class CompanionControlManager : MonoBehaviour
    {
        public static CompanionControlManager Instance { get; private set; }
        public static bool IsPlayerControlled(PlayerController controller)
        {
            if (controller == null) return false;
            var stats = controller.GetComponent<PlayerStats>();
            if (stats != null && stats.isCompanion)
            {
                return Instance != null && Instance.controlledController == controller;
            }
            return Instance == null || Instance.IsControlled(controller);
        }

        public int GetCompanionIndex(PlayerController controller)
        {
            if (controller == null) return -1;
            return companions.IndexOf(controller);
        }

        private PlayerController mainController;
        private readonly List<PlayerController> companions = new List<PlayerController>();
        private PlayerController controlledController;
        private CompanionCombatAI mainAI;
        private SoulKnightWeapon mainWeapon;
        private Button dashButton;
        private UnityAction dashAction;
        private Cainos.PixelArtTopDown_Basic.CameraFollow cameraFollow;
        private GameObject buttonCanvas;
        private Text buttonText;

        public bool HasCompanion => companions.Count > 0;
        public int CompanionCount => companions.Count;
        public PlayerController ControlledController => controlledController;
        public SoulKnightWeapon ControlledWeapon => controlledController != null ? controlledController.GetComponent<SoulKnightWeapon>() : null;
        public CharacterSkill ControlledSkill => controlledController != null ? controlledController.GetComponent<CharacterSkill>() : null;
        public PlayerDash ControlledDash => controlledController != null ? controlledController.GetComponent<PlayerDash>() : null;

        private void Awake()
        {
            Instance = this;
            mainController = GetComponent<PlayerController>();
            controlledController = mainController;
            mainWeapon = GetComponent<SoulKnightWeapon>();
        }

        public bool RegisterCompanion(GameObject companion)
        {
            if (companion == null || mainController == null) return false;
            var controller = companion.GetComponent<PlayerController>();
            if (controller == null || controller == mainController || companions.Contains(controller)) return false;

            companions.Add(controller);
            DungeonCleaner.Systems.CompanionRoster.Ensure().Register(companion, 0);
            DungeonCleaner.UI.CompanionAlertMarker.Ensure(companion);
            CompanionQuirk.Ensure(companion);

            var companionWeapon = companion.GetComponent<SoulKnightWeapon>();
            var companionAI = companion.GetComponent<CompanionCombatAI>();
            if (companionAI == null) companionAI = companion.AddComponent<CompanionCombatAI>();
            
            if (mainAI == null) mainAI = mainController.GetComponent<CompanionCombatAI>();
            if (mainAI == null) mainAI = mainController.gameObject.AddComponent<CompanionCombatAI>();

            if (mainWeapon == null) mainWeapon = mainController.GetComponent<SoulKnightWeapon>();
            mainController.ClearMovementInput();
            controller.ClearMovementInput();
            
            mainWeapon?.SetPlayerInputEnabled(controlledController == mainController);
            companionWeapon?.SetPlayerInputEnabled(false);
            companionWeapon?.ClearExternalAimDirection();

            companionAI.enabled = true;
            mainAI.enabled = controlledController != mainController;

            FindCameraFollow();
            SetCameraTarget(controlledController != null ? controlledController.transform : mainController.transform);
            CreateSwitchButton();
            RefreshButtonLabel();
            return true;
        }

        private bool IsControlled(PlayerController controller)
        {
            return controller == null || controlledController == null || controller == controlledController;
        }

        public Transform GetAIAnchor(PlayerController aiActor)
        {
            if (controlledController != null && controlledController != aiActor)
                return controlledController.transform;
            if (mainController != null && mainController != aiActor)
                return mainController.transform;
            for (int i = 0; i < companions.Count; i++)
            {
                if (companions[i] != null && companions[i] != aiActor)
                    return companions[i].transform;
            }
            return null;
        }

        public void ToggleControl()
        {
            var roster = GetAllLivingControllers();
            if (roster.Count <= 1) return;

            int currentIndex = roster.IndexOf(controlledController);
            int nextIndex = (currentIndex + 1) % roster.Count;
            SetControlledActor(roster[nextIndex]);
        }

        public List<PlayerController> GetAllLivingMembers()
        {
            return GetAllLivingControllers();
        }

        private List<PlayerController> GetAllLivingControllers()
        {
            var list = new List<PlayerController>();
            if (mainController != null) list.Add(mainController);
            for (int i = 0; i < companions.Count; i++)
            {
                var c = companions[i];
                if (c != null)
                {
                    var health = c.GetComponent<PlayerHealth>();
                    if (health == null || !health.IsDead) list.Add(c);
                }
            }
            return list;
        }

        public void SetControlledActor(PlayerController next)
        {
            if (next == null) return;
            controlledController = next;

            if (mainController != null)
            {
                bool isHuman = next == mainController;
                mainController.ClearMovementInput();
                mainWeapon?.SetAttackHeld(false);
                mainWeapon?.SetPlayerInputEnabled(isHuman);
                if (isHuman) mainWeapon?.ClearExternalAimDirection();
                if (mainAI != null) mainAI.enabled = !isHuman;
            }

            for (int i = 0; i < companions.Count; i++)
            {
                var c = companions[i];
                if (c == null) continue;
                bool isHuman = c == next;
                c.ClearMovementInput();
                var w = c.GetComponent<SoulKnightWeapon>();
                w?.SetAttackHeld(false);
                w?.SetPlayerInputEnabled(isHuman);
                if (isHuman) w?.ClearExternalAimDirection();
                var ai = c.GetComponent<CompanionCombatAI>();
                if (ai != null) ai.enabled = !isHuman;
            }

            SetCameraTarget(next.transform);
            RefreshButtonLabel();
        }

        private void Update()
        {
            // Prune dead companions
            for (int i = companions.Count - 1; i >= 0; i--)
            {
                var c = companions[i];
                if (c == null || (c.GetComponent<PlayerHealth>() != null && c.GetComponent<PlayerHealth>().IsDead))
                {
                    if (c != null && controlledController == c)
                    {
                        SetControlledActor(mainController);
                    }
                    // KOL gục do roster quản lý thì giữ lại (object đã tắt) để còn hồi sinh.
                    bool keptByRoster = c != null && DungeonCleaner.Systems.CompanionRoster.Instance != null &&
                                        DungeonCleaner.Systems.CompanionRoster.Instance.IsDowned(c);
                    if (c != null && !keptByRoster) Destroy(c.gameObject);
                    companions.RemoveAt(i);
                }
            }

            if (companions.Count == 0 && controlledController != mainController)
            {
                SetControlledActor(mainController);
            }

            if (companions.Count == 0 && buttonCanvas != null)
            {
                Destroy(buttonCanvas);
                buttonCanvas = null;
                buttonText = null;
            }

            if (HasCompanion && Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleControl();
            }
        }

        private void FindCameraFollow()
        {
            if (cameraFollow != null) return;
            Camera camera = Camera.main;
            if (camera == null) camera = FindFirstObjectByType<Camera>();
            if (camera != null) cameraFollow = camera.GetComponent<Cainos.PixelArtTopDown_Basic.CameraFollow>();
        }

        private void SetCameraTarget(Transform target)
        {
            FindCameraFollow();
            if (cameraFollow != null) cameraFollow.target = target;
        }

        private void CreateSwitchButton()
        {
            if (buttonCanvas != null) return;
            buttonCanvas = new GameObject("Companion Control Switch UI",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = buttonCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = buttonCanvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var buttonObject = new GameObject("Switch Character", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(buttonCanvas.transform, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-24f, -92f);
            rect.sizeDelta = new Vector2(350f, 58f);
            buttonObject.GetComponent<Image>().color = new Color(0.18f, 0.43f, 0.58f, 0.96f);
            buttonObject.GetComponent<Button>().onClick.AddListener(ToggleControl);

            var textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(buttonObject.transform, false);
            var textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 4f);
            textRect.offsetMax = new Vector2(-8f, -4f);
            buttonText = textObject.GetComponent<Text>();
            buttonText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            buttonText.fontSize = 20;
            buttonText.fontStyle = FontStyle.Bold;
            buttonText.alignment = TextAnchor.MiddleCenter;
            buttonText.color = Color.white;
            buttonText.raycastTarget = false;
            RefreshButtonLabel();
            BindDashButton();
        }

        private void BindDashButton()
        {
            var dashObject = GameObject.Find("DashButton");
            if (dashObject == null) return;
            var candidate = dashObject.GetComponent<Button>();
            if (candidate == null || candidate == dashButton) return;
            dashButton = candidate;
            dashAction = () => { if (ControlledDash != null) ControlledDash.TryDash(); };
            dashButton.onClick.AddListener(dashAction);
        }

        private void RefreshButtonLabel()
        {
            if (buttonText == null) return;
            string currentName = "NHÂN VẬT CHÍNH";
            if (controlledController != null && controlledController != mainController)
            {
                currentName = controlledController.gameObject.name.Replace("Ally_", "").ToUpperInvariant();
            }
            buttonText.text = "ĐANG ĐIỀU KHIỂN: " + currentName + "  [TAB]";
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (buttonCanvas != null) Destroy(buttonCanvas);
            if (dashButton != null && dashAction != null) dashButton.onClick.RemoveListener(dashAction);
            dashButton = null;
            dashAction = null;
        }
    }
}
