using UnityEngine;

namespace DungeonCleaner.Dungeon
{
    /// <summary>Kiểu hazard môi trường của mỏ hầm ngục.</summary>
    public enum HazardStyle
    {
        AcidPool,
        TrashMountain,
        SparkArc
    }

    /// <summary>
    /// Sinh động cho hazard môi trường (hồ axit, núi rác, tia điện).
    /// Toàn bộ hình khối nằm trong prefab ở Assets/Resources/Dungeon/Hazards:
    /// script này chỉ nhấp nhô bọt/khí/tia điện và đổi màu đèn, không dựng hình lúc chạy.
    /// Ngoài Play Mode giữ nguyên dáng tĩnh để scene không bị bẩn liên tục.
    /// </summary>
    [DisallowMultipleComponent]
    public class HazardAnimator : MonoBehaviour
    {
        public const string AcidPrefabPath = "Dungeon/Hazards/AcidPool";
        public const string TrashPrefabPath = "Dungeon/Hazards/TrashMountain";
        public const string SparkPrefabPath = "Dungeon/Hazards/SparkArc";

        // Kích thước prefab được dựng sẵn (dùng để co giãn cho vừa chỗ trống trong phòng).
        public const float AcidAuthoredWidth = 6.4f;
        public const float AcidAuthoredHeight = 4.2f;
        public const float TrashAuthoredWidth = 4.2f;
        public const float TrashAuthoredHeight = 2.6f;
        public const float SparkAuthoredLength = 13.6f;
        public const float SparkAuthoredHeight = 1.6f;

        public HazardStyle style;

        [Header("Phần tử trong prefab")]
        public SpriteRenderer surface;
        public SpriteRenderer glow;
        public SpriteRenderer[] bubbles;
        public SpriteRenderer[] puffs;
        public SpriteRenderer[] arcs;
        public SpriteRenderer[] emitters;

        [Header("Nhịp hoạt ảnh")]
        public float speed = 1f;
        public float sparkInterval = 2.4f;
        public float sparkDuration = 0.45f;

        public Color acidDeep = new Color(0.06f, 0.28f, 0.13f, 1f);
        public Color acidBright = new Color(0.45f, 1f, 0.35f, 1f);
        public Color sparkColor = new Color(0.62f, 0.97f, 1f, 1f);
        public Color sparkIdle = new Color(0.30f, 0.52f, 0.66f, 1f);

        private Vector3[] bubbleHome;
        private Vector3[] puffHome;
        private Vector3[] arcHome;
        private Color[] bubbleColor;
        private Color[] puffColor;
        private Color[] arcColor;
        private Color[] emitterColor;
        private Color glowColor;
        private bool captured;

        private void Awake()
        {
            Capture();
        }

        /// <summary>Ghi lại vị trí/màu gốc của prefab để hoạt ảnh không trôi dần theo thời gian.</summary>
        public void Capture()
        {
            bubbleHome = Home(bubbles);
            puffHome = Home(puffs);
            arcHome = Home(arcs);
            bubbleColor = Colors(bubbles);
            puffColor = Colors(puffs);
            arcColor = Colors(arcs);
            emitterColor = Colors(emitters);
            glowColor = glow != null ? glow.color : Color.white;
            captured = true;
        }

        private void Update()
        {
            if (!captured || !Application.isPlaying) return;

            float t = Time.time * Mathf.Max(0.01f, speed);
            switch (style)
            {
                case HazardStyle.AcidPool:
                    AnimateAcid(t);
                    break;
                case HazardStyle.TrashMountain:
                    AnimateTrash(t);
                    break;
                default:
                    AnimateSpark(t);
                    break;
            }
        }

        // ---------------------------------------------------------------- hồ axit

        private void AnimateAcid(float t)
        {
            if (surface != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(t * 1.3f);
                surface.color = Color.Lerp(acidDeep, acidBright, 0.22f + wave * 0.18f);
            }

            if (glow != null)
            {
                Color c = glowColor;
                c.a = (0.20f + 0.12f * Mathf.Sin(t * 0.9f)) * glowColor.a;
                glow.color = c;
            }

            if (bubbles != null)
            {
                for (int i = 0; i < bubbles.Length; i++)
                {
                    if (bubbles[i] == null) continue;

                    float phase = Mathf.Repeat(t * 0.33f + i * 0.29f, 1f);
                    Vector3 p = bubbleHome[i];
                    p.y += phase * AcidAuthoredHeight * 0.62f;
                    p.x += Mathf.Sin((t + i * 1.7f) * 2.1f) * 0.18f;
                    bubbles[i].transform.localPosition = p;

                    Color c = bubbleColor[i];
                    c.a = bubbleColor[i].a * Mathf.Sin(phase * Mathf.PI);
                    bubbles[i].color = c;

                    float s = 0.55f + phase * 0.65f;
                    bubbles[i].transform.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        // --------------------------------------------------------------- núi rác

        private void AnimateTrash(float t)
        {
            // Mảnh kim loại lấp lánh: chỉ loé lên trong vài khung hình như phản chiếu.
            if (bubbles != null)
            {
                for (int i = 0; i < bubbles.Length; i++)
                {
                    if (bubbles[i] == null) continue;
                    float glint = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 1.35f + i * 1.93f)), 12f);
                    Color c = bubbleColor[i];
                    c.a = bubbleColor[i].a * (0.08f + glint);
                    bubbles[i].color = c;
                }
            }

            // Khí độc bốc lên rồi tan.
            if (puffs != null)
            {
                for (int i = 0; i < puffs.Length; i++)
                {
                    if (puffs[i] == null) continue;

                    float phase = Mathf.Repeat(t * 0.22f + i * 0.5f, 1f);
                    Vector3 p = puffHome[i];
                    p.y += phase * 2.1f;
                    p.x += Mathf.Sin((t + i) * 1.1f) * 0.3f;
                    puffs[i].transform.localPosition = p;

                    Color c = puffColor[i];
                    c.a = puffColor[i].a * Mathf.Sin(phase * Mathf.PI);
                    puffs[i].color = c;

                    float s = 0.6f + phase * 1.1f;
                    puffs[i].transform.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        // -------------------------------------------------------------- tia điện

        private void AnimateSpark(float t)
        {
            float cycle = Mathf.Repeat(t, Mathf.Max(0.2f, sparkInterval));
            bool zapping = cycle < sparkDuration;

            // Nhấp nháy trước khi phóng: 0.25s cuối của chu kỳ nghỉ.
            bool charging = !zapping && cycle > sparkInterval - 0.25f;
            float charge = charging ? (cycle - (sparkInterval - 0.25f)) / 0.25f : 0f;

            float flicker = zapping
                ? 0.55f + 0.45f * Mathf.PerlinNoise(t * 42f, 0.37f)
                : 0f;

            Color arc = zapping ? Color.Lerp(sparkIdle, sparkColor, flicker) : sparkIdle;
            arc.a = zapping ? 0.55f + 0.45f * flicker : 0.07f + charge * 0.12f;

            if (arcs != null)
            {
                for (int i = 0; i < arcs.Length; i++)
                {
                    if (arcs[i] == null) continue;
                    Color c = arcColor[i];
                    c.a *= arc.a;
                    c = Color.Lerp(c, sparkColor, zapping ? flicker * 0.6f : 0f);
                    arcs[i].color = c;

                    Vector3 p = arcHome[i];
                    p.y += zapping ? Mathf.Sin(t * 55f + i) * 0.06f : 0f;
                    arcs[i].transform.localPosition = p;
                }
            }

            Color emitter = zapping ? sparkColor : Color.Lerp(sparkIdle, sparkColor, charge * 0.7f);
            if (emitters != null)
            {
                for (int i = 0; i < emitters.Length; i++)
                {
                    if (emitters[i] == null) continue;
                    Color c = emitterColor[i];
                    c.a = emitterColor[i].a * (zapping ? 1f : 0.55f + charge * 0.45f);
                    emitters[i].color = Color.Lerp(c, emitter, 0.65f);
                }
            }

            if (glow != null)
            {
                Color c = glowColor;
                c.a = glowColor.a * (zapping ? 0.45f + 0.4f * flicker : 0.12f + charge * 0.15f);
                glow.color = c;
            }
        }

        private static Vector3[] Home(SpriteRenderer[] renderers)
        {
            if (renderers == null) return new Vector3[0];
            var result = new Vector3[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                result[i] = renderers[i] != null ? renderers[i].transform.localPosition : Vector3.zero;
            return result;
        }

        private static Color[] Colors(SpriteRenderer[] renderers)
        {
            if (renderers == null) return new Color[0];
            var result = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                result[i] = renderers[i] != null ? renderers[i].color : Color.white;
            return result;
        }
    }
}
