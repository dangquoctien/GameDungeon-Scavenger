using UnityEngine;

namespace Cainos.PixelArtTopDown_Basic
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float lerpSpeed = 5f;
        private Vector3 offset;
        private void Start()
        {
            if (target != null) offset = transform.position - target.position;
        }
        private void LateUpdate()
        {
            if (target == null) return;
            float weight = 1f - Mathf.Exp(-Mathf.Max(0f, lerpSpeed) * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, target.position + offset, weight);
        }
    }
}
