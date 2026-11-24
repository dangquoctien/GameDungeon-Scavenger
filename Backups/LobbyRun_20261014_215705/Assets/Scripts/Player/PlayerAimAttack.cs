using UnityEngine;
using DungeonCleaner.Combat;
using DungeonCleaner.Systems;

namespace DungeonCleaner.Player
{
    public class PlayerAimAttack : MonoBehaviour
    {
        [Header("Weapons")]
        public ElectricBroom electricBroom;
        public SolventSprayer solventSprayer;

        [Header("Aim Reticle / Pivot")]
        public Transform aimPivot;

        public Vector2 AimDirection { get; private set; } = Vector2.right;
        private PlayerStats stats;
        private Camera mainCamera;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            mainCamera = Camera.main;

            if (aimPivot == null)
            {
                GameObject pivotGo = new GameObject("AimPivot");
                pivotGo.transform.SetParent(transform);
                pivotGo.transform.localPosition = Vector3.zero;
                aimPivot = pivotGo.transform;
            }

            if (electricBroom == null)
            {
                electricBroom = GetComponentInChildren<ElectricBroom>();
                if (electricBroom == null)
                {
                    GameObject broomObj = new GameObject("ElectricBroom");
                    broomObj.transform.SetParent(aimPivot);
                    broomObj.transform.localPosition = new Vector3(0.5f, 0f, 0f);
                    electricBroom = broomObj.AddComponent<ElectricBroom>();
                }
            }

            if (solventSprayer == null)
            {
                solventSprayer = GetComponentInChildren<SolventSprayer>();
                if (solventSprayer == null)
                {
                    GameObject sprayObj = new GameObject("SolventSprayer");
                    sprayObj.transform.SetParent(aimPivot);
                    sprayObj.transform.localPosition = new Vector3(0.6f, 0f, 0f);
                    solventSprayer = sprayObj.AddComponent<SolventSprayer>();
                }
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            UpdateAimDirection();
            HandleAttacks();
        }

        private void UpdateAimDirection()
        {
            // Mobile Aim Joystick
            if (UI.VirtualJoystick.AimJoystick != null && UI.VirtualJoystick.AimJoystick.InputVector.sqrMagnitude > 0.05f)
            {
                AimDirection = UI.VirtualJoystick.AimJoystick.InputVector.normalized;
            }
            else
            {
                // PC Mouse Aim
                if (mainCamera == null) mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    Vector3 mousePos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
                    Vector2 diff = (mousePos - transform.position);
                    if (diff.sqrMagnitude > 0.01f)
                    {
                        AimDirection = diff.normalized;
                    }
                }
            }

            // Rotate aim pivot
            float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
            aimPivot.rotation = Quaternion.Euler(0, 0, angle);

            // Keep weapon sprites upright
            bool flip = AimDirection.x < 0;
            if (electricBroom != null)
            {
                var sr = electricBroom.GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipY = flip;
            }
            if (solventSprayer != null)
            {
                var sr = solventSprayer.GetComponent<SpriteRenderer>();
                if (sr != null) sr.flipY = flip;
            }
        }

        private void HandleAttacks()
        {
            // Primary Attack: Electric Broom (Left Click / Fire1 / Mobile Right joystick touch)
            bool primaryPress = Input.GetMouseButton(0) || Input.GetKey(KeyCode.J) ||
                (UI.VirtualJoystick.AimJoystick != null && UI.VirtualJoystick.AimJoystick.InputVector.sqrMagnitude > 0.2f);

            if (primaryPress)
            {
                electricBroom?.TryAttack(AimDirection, stats);
            }

            // Secondary Attack: Solvent Sprayer (Right Click / Fire2 / K Key)
            bool secondaryPress = Input.GetMouseButton(1) || Input.GetKey(KeyCode.K) || Input.GetKey(KeyCode.U);
            if (secondaryPress)
            {
                solventSprayer?.TryAttack(AimDirection, stats);
            }
        }
    }
}
