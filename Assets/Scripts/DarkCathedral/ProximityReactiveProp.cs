using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public sealed class ProximityReactiveProp : MonoBehaviour
{
    public enum MotionStyle { GrassRustle, StatueTurn, MirrorWake, HangingSway }
    public MotionStyle style;
    public Transform movingPart;
    public Renderer reactiveSurface;
    public float triggerRadius = 2.25f;
    public float responseSpeed = 4f;

    readonly HashSet<Collider> occupants = new HashSet<Collider>();
    Vector3 baseScale;
    Quaternion baseRotation;
    Quaternion partRotation;
    bool initialized;
    float forcedReactionUntil;

    void Awake()
    {
        baseScale = transform.localScale;
        baseRotation = transform.localRotation;
        if (movingPart != null) partRotation = movingPart.localRotation;
        var trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = triggerRadius;
        initialized = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.transform == transform || other.transform.IsChildOf(transform)) return;
        occupants.Add(other);
    }

    void OnTriggerExit(Collider other) => occupants.Remove(other);

    public void Interact()
    {
        forcedReactionUntil = Mathf.Max(forcedReactionUntil, Time.time + 2.5f);
    }

    void Update()
    {
        if (!initialized) return;
        occupants.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        bool near = occupants.Count > 0 || Time.time < forcedReactionUntil;
        float wave = Mathf.Sin(Time.time * (style == MotionStyle.GrassRustle ? 10f : 2.2f)) * (near ? 1f : .12f);
        if (style == MotionStyle.GrassRustle)
        {
            var target = baseRotation * Quaternion.Euler(wave * 7f, wave * 4f, wave * 9f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target, Time.deltaTime * responseSpeed);
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (near ? 1.05f : 1f), Time.deltaTime * responseSpeed);
        }
        else if (style == MotionStyle.StatueTurn && movingPart != null)
        {
            Quaternion target = partRotation;
            if (near)
            {
                Collider closest = null;
                float best = float.MaxValue;
                foreach (var c in occupants)
                {
                    float d = (c.transform.position - movingPart.position).sqrMagnitude;
                    if (d < best) { best = d; closest = c; }
                }
                if (closest != null)
                {
                    Vector3 direction = closest.transform.position - movingPart.position;
                    direction.y = 0f;
                    if (direction.sqrMagnitude > .001f)
                    {
                        Quaternion worldLook = Quaternion.LookRotation(direction.normalized, Vector3.up);
                        target = Quaternion.Inverse(movingPart.parent.rotation) * worldLook * partRotation;
                    }
                }
            }
            movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, target, Time.deltaTime * responseSpeed * (near ? 1f : .35f));
        }
        else if (style == MotionStyle.MirrorWake && movingPart != null)
        {
            var target = partRotation * Quaternion.Euler(0f, near ? wave * 3.5f : 0f, 0f);
            movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, target, Time.deltaTime * responseSpeed);
            if (reactiveSurface != null && reactiveSurface.material.HasProperty("_EmissionColor"))
            {
                Color dim = Color.black;
                Color glow = new Color(.035f,.06f,.065f,1f);
                Color emission = Color.Lerp(dim, glow, near ? .65f + .35f * Mathf.Abs(wave) : .08f);
                reactiveSurface.material.SetColor("_EmissionColor", emission);
            }
        }
        else if (style == MotionStyle.HangingSway && movingPart != null)
        {
            var target = partRotation * Quaternion.Euler(0f, 0f, near ? wave * 5f : 0f);
            movingPart.localRotation = Quaternion.Slerp(movingPart.localRotation, target, Time.deltaTime * responseSpeed);
        }
    }
}
