using UnityEngine;

namespace DungeonCleaner.Systems
{
    [DefaultExecutionOrder(200)]
    public class CameraImpulse : MonoBehaviour
    {
        static CameraImpulse instance;
        Vector3 punch;
        float remaining;
        float duration = 0.16f;

        public static void AttachToMainCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (cam.GetComponent<CameraImpulse>() == null)
                cam.gameObject.AddComponent<CameraImpulse>();
        }

        public static void Shake(float magnitude = 0.16f, float duration = 0.16f)
        {
            if (instance == null)
            {
                AttachToMainCamera();
                instance = FindAnyObjectByType<CameraImpulse>();
            }
            if (instance == null) return;
            instance.punch = Random.insideUnitCircle * magnitude;
            instance.duration = Mathf.Max(0.05f, duration);
            instance.remaining = instance.duration;
        }

        public static void HitStop(float duration = 0.045f)
        {
            if (instance == null)
            {
                AttachToMainCamera();
                instance = FindAnyObjectByType<CameraImpulse>();
            }
            if (instance != null)
            {
                instance.StartCoroutine(instance.HitStopRoutine(duration));
            }
        }

        private System.Collections.IEnumerator HitStopRoutine(float duration)
        {
            float prevTimeScale = Time.timeScale;
            if (prevTimeScale <= 0f) yield break;

            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            
            // Only restore if game wasn't paused in the meantime
            if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing)
            {
                Time.timeScale = 1f;
            }
        }

        void Awake() => instance = this;

        void LateUpdate()
        {
            if (remaining <= 0f) return;
            remaining -= Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(remaining / duration);
            transform.position += (Vector3)punch * t;
        }
    }
}
