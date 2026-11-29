using UnityEngine;
using UnityEngine.UI;

namespace DungeonCleaner.UI
{
    /// <summary>
    /// Bộ màu, khung bo góc và biểu tượng dùng chung cho HUD, trạm chiêu mộ và bảng hồi sinh.
    /// Toàn bộ sprite được dựng bằng code nên không cần thêm asset vào scene.
    /// </summary>
    public static class ScavengerUiTheme
    {
        public static readonly Color Ink = new Color32(7, 12, 19, 255);
        public static readonly Color PanelColor = new Color32(14, 24, 34, 250);
        public static readonly Color PanelSoft = new Color32(21, 35, 46, 250);
        public static readonly Color PanelRaised = new Color32(28, 46, 58, 255);
        public static readonly Color Border = new Color32(43, 70, 82, 255);
        public static readonly Color BorderSoft = new Color32(30, 50, 60, 255);
        public static readonly Color Accent = new Color32(85, 224, 194, 255);
        public static readonly Color AccentDark = new Color32(24, 86, 80, 255);
        public static readonly Color Gold = new Color32(255, 200, 87, 255);
        public static readonly Color Danger = new Color32(255, 93, 82, 255);
        public static readonly Color DangerDark = new Color32(112, 35, 33, 255);
        public static readonly Color Text = new Color32(234, 244, 248, 255);
        public static readonly Color Muted = new Color32(143, 166, 178, 255);
        public static readonly Color Blue = new Color32(99, 200, 255, 255);

        static Sprite rounded;
        static Sprite roundedSoft;
        static Sprite glow;
        static Sprite gemIcon;
        static Sprite helmetIcon;
        static Sprite bootIcon;
        static Sprite noiseIcon;
        static Sprite pickIcon;
        static Sprite heartIcon;
        static Sprite ropeIcon;
        static Sprite boltIcon;

        public static Sprite Rounded => rounded != null ? rounded : rounded = MakeRounded(32, 9, 9);
        public static Sprite RoundedSoft => roundedSoft != null ? roundedSoft : roundedSoft = MakeRounded(24, 6, 6);
        public static Sprite Glow => glow != null ? glow : glow = MakeGlow(64);
        public static Sprite GemIcon => gemIcon != null ? gemIcon : gemIcon = MakeGem();
        public static Sprite HelmetIcon => helmetIcon != null ? helmetIcon : helmetIcon = MakeHelmet();
        public static Sprite BootIcon => bootIcon != null ? bootIcon : bootIcon = MakeBoot();
        public static Sprite NoiseIcon => noiseIcon != null ? noiseIcon : noiseIcon = MakeNoise();
        public static Sprite PickIcon => pickIcon != null ? pickIcon : pickIcon = MakePick();
        public static Sprite HeartIcon => heartIcon != null ? heartIcon : heartIcon = MakeHeart();
        public static Sprite RopeIcon => ropeIcon != null ? ropeIcon : ropeIcon = MakeRope();
        public static Sprite BoltIcon => boltIcon != null ? boltIcon : boltIcon = MakeBolt();

        public static Font Font
        {
            get { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        }

        public static RectTransform Place(Component component, Vector2 position, Vector2 size)
        {
            var rect = component.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Panel(Transform parent, string name, Vector2 size, Color fill, Color border, float radius = 9f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var outer = go.GetComponent<Image>();
            outer.sprite = radius > 7f ? Rounded : RoundedSoft;
            outer.type = Image.Type.Sliced;
            outer.color = border;
            outer.raycastTarget = false;

            var innerObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            innerObject.transform.SetParent(go.transform, false);
            var innerRect = innerObject.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(2f, 2f);
            innerRect.offsetMax = new Vector2(-2f, -2f);
            var inner = innerObject.GetComponent<Image>();
            inner.sprite = radius > 7f ? Rounded : RoundedSoft;
            inner.type = Image.Type.Sliced;
            inner.color = fill;
            inner.raycastTarget = false;
            return outer;
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.preserveAspect = true;
            return image;
        }

        public static Text Label(Transform parent, string name, string value, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(200f, 30f);

            var text = go.GetComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        public static Button Button(Transform parent, string label, Vector2 size, Color fill, Color textColor,
            UnityEngine.Events.UnityAction onClick, int fontSize = 18)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = fill;
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);

            var text = Label(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            return button;
        }

        public static Image Bar(Transform parent, string name, Vector2 size, Color background, Color fillColor,
            bool vertical, out Image fillImage, float radius = 6f)
        {
            var backgroundImage = Panel(parent, name, size, background, new Color(1f, 1f, 1f, 0.05f), radius);

            var fillObject = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObject.transform.SetParent(backgroundImage.transform, false);
            var fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);

            fillImage = fillObject.GetComponent<Image>();
            fillImage.sprite = radius > 6f ? Rounded : RoundedSoft;
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = vertical ? Image.FillMethod.Vertical : Image.FillMethod.Horizontal;
            fillImage.fillOrigin = vertical ? (int)Image.OriginVertical.Bottom : (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;
            return backgroundImage;
        }

        // ---------- generated sprites ----------

        static Sprite MakeRounded(int size, int radius, int border)
        {
            var texture = NewTexture(size, size, FilterMode.Bilinear);
            float half = size * 0.5f;
            float inner = half - radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) - inner;
                    float dy = Mathf.Abs(y + 0.5f - half) - inner;
                    float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
                    float distance = outside + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = "ScavengerRounded";
            return sprite;
        }

        static Sprite MakeGlow(int size)
        {
            var texture = NewTexture(size, size, FilterMode.Bilinear);
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * 0.85f));
                }
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "ScavengerGlow";
            return sprite;
        }

        static Sprite MakeGem()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float ny = Mathf.Abs(y + 0.5f - size * 0.5f) / (size * 0.5f);
                    bool inside = nx * 0.72f + ny <= 0.92f;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeHelmet()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - 12f) / 8.4f;
                    float dy = (y + 0.5f - 12f) / 6.2f;
                    bool dome = dx * dx + dy * dy <= 1f && y >= 8;
                    bool brim = y >= 7 && y <= 9 && x >= 2 && x <= 21;
                    bool lamp = Mathf.Abs(x + 0.5f - 12f) <= 2f && Mathf.Abs(y + 0.5f - 15f) <= 2f;
                    texture.SetPixel(x, y, dome || brim || lamp ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeBoot()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool leg = x >= 7 && x <= 13 && y >= 4 && y <= 18;
                    bool foot = x >= 7 && x <= 19 && y >= 4 && y <= 9;
                    texture.SetPixel(x, y, leg || foot ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeNoise()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool a = x >= 4 && x <= 6 && y >= 9 && y <= 15;
                    bool b = x >= 9 && x <= 11 && y >= 5 && y <= 19;
                    bool c = x >= 14 && x <= 16 && y >= 2 && y <= 22;
                    texture.SetPixel(x, y, a || b || c ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeHeart()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - 12f;
                    float py = y + 0.5f - 12f;
                    float left = (px + 4.6f) * (px + 4.6f) + (py - 2.2f) * (py - 2.2f);
                    float right = (px - 4.6f) * (px - 4.6f) + (py - 2.2f) * (py - 2.2f);
                    bool lobes = left <= 26f || right <= 26f;
                    bool point = py <= 2.5f && Mathf.Abs(px) <= (2.5f - py) * 1.15f + 1f;
                    texture.SetPixel(x, y, lobes || point ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeRope()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool rope = Mathf.Abs((x - 3f) - (y - 3f) * 0.75f) <= 1.6f && x >= 3 && x <= 17 && y >= 3 && y <= 19;
                    float dx = x + 0.5f - 17f;
                    float dy = y + 0.5f - 19f;
                    float loop = Mathf.Sqrt(dx * dx + dy * dy);
                    bool hook = loop >= 3.2f && loop <= 5.6f && y >= 15;
                    texture.SetPixel(x, y, rope || hook ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeBolt()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool top = x >= 10 && x <= 17 && y >= 13 && y <= 21 && (x - 10) <= (21 - y) * 0.9f;
                    bool middle = x >= 7 && x <= 14 && y >= 8 && y <= 14;
                    bool bottom = x >= 6 && x <= 13 && y >= 2 && y <= 10 && (13 - x) <= (y - 2) * 0.9f;
                    texture.SetPixel(x, y, top || middle || bottom ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakePick()
        {
            const int size = 24;
            var texture = NewTexture(size, size, FilterMode.Point);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool handle = Mathf.Abs((x - y) - 1f) <= 1.2f && x >= 4 && x <= 18;
                    float dx = x + 0.5f - 12f;
                    float dy = y + 0.5f - 12f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    bool head = distance >= 6f && distance <= 9f && y >= 12;
                    texture.SetPixel(x, y, handle || head ? Color.white : Color.clear);
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        static Texture2D NewTexture(int width, int height, FilterMode filter)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp
            };
        }
    }
}
