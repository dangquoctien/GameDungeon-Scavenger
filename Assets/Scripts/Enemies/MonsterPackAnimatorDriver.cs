using UnityEngine;

namespace DungeonCleaner.Enemies
{
    /// <summary>
    /// Feeds the Rigidbody2D speed of a ported Monster Pack prefab into its Animator,
    /// so the Idle / Walk / Run states in the generated controller react on their own.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MonsterPackAnimatorDriver : MonoBehaviour
    {
        private Rigidbody2D body;
        private Animator animator;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            animator = GetComponent<Animator>();
        }

        private void Update()
        {
            if (body == null || animator == null) return;
            animator.SetFloat("Speed", body.linearVelocity.magnitude);
        }
    }
}
