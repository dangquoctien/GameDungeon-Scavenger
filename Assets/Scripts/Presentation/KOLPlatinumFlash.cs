using UnityEngine;

/// <summary>Gives the KOL chest label a bright platinum pulse at runtime.</summary>
[DisallowMultipleComponent]
public sealed class KOLPlatinumFlash : MonoBehaviour
{
    [SerializeField] private float pulseSpeed = 2.6f;
    [SerializeField] private float brightness = 0.85f;
    private TextMesh[] labels;
    private Vector3 initialScale;

    private void Awake()
    {
        labels = GetComponentsInChildren<TextMesh>(true);
        initialScale = transform.localScale;
    }

    private void Update()
    {
        if (labels == null || labels.Length == 0) return;
        float wave = (Mathf.Sin(Time.unscaledTime * pulseSpeed) + 1f) * 0.5f;
        float glint = Mathf.Pow(wave, 7f);
        for (int i = 0; i < labels.Length; i++)
        {
            var text = labels[i];
            if (text == null) continue;
            if (text.gameObject.name == "Platinum Glint")
                text.color = new Color(0.92f, 0.98f, 1f, Mathf.Lerp(0.18f, brightness, glint));
            else
                text.color = Color.Lerp(new Color(0.60f, 0.72f, 0.84f, 1f), Color.white, glint);
        }
        transform.localScale = initialScale * (1f + wave * 0.015f + glint * 0.04f);
    }
}
