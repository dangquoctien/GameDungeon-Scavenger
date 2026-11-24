using UnityEngine;

namespace Cainos.PixelArtTopDown_Basic
{
    public class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }
        public Transform target;
        public float lerpSpeed = 5f;
        private Vector3 offset = new Vector3(0f, 0f, -10f);
        private float shakeDuration;
        private float shakeMagnitude;
        private bool hasSnappedToTarget;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            ResolveTarget();
            SnapToTarget();
        }

        private void ResolveTarget()
        {
            if (target != null) return;
            if (DungeonCleaner.Player.PlayerStats.Instance != null)
            {
                target = DungeonCleaner.Player.PlayerStats.Instance.transform;
                return;
            }
            var pc = FindAnyObjectByType<DungeonCleaner.Player.PlayerController>();
            if (pc != null) target = pc.transform;
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            float zOffset = transform.position.z < -0.5f ? transform.position.z - target.position.z : -10f;
            offset = new Vector3(0f, 0f, zOffset);
            transform.position = target.position + offset;
            hasSnappedToTarget = true;
        }

        public static void Shake(float duration = 0.25f, float magnitude = 0.25f)
        {
            if (Instance != null)
            {
                Instance.shakeDuration = duration;
                Instance.shakeMagnitude = magnitude;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                ResolveTarget();
                if (target == null) return;
            }
            if (!hasSnappedToTarget)
            {
                SnapToTarget();
                return;
            }
            float weight = 1f - Mathf.Exp(-Mathf.Max(0f, lerpSpeed) * Time.deltaTime);
            Vector3 targetPos = Vector3.Lerp(transform.position, target.position + offset, weight);

            if (shakeDuration > 0f)
            {
                shakeDuration -= Time.deltaTime;
                Vector2 randomOffset = Random.insideUnitCircle * shakeMagnitude;
                targetPos += new Vector3(randomOffset.x, randomOffset.y, 0f);
            }

            transform.position = targetPos;
        }
    }
}
