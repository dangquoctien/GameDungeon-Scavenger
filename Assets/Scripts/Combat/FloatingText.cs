using UnityEngine;

namespace DungeonCleaner.Combat
{
    public class FloatingText : MonoBehaviour
    {
        private TextMesh textMesh;
        private float lifeTime = 0.8f;
        private float timer = 0f;
        private Vector3 moveVector;
        private Color initialColor;

        public static FloatingText Create(Vector3 position, string text, Color color, float size = 1f)
        {
            GameObject go = new GameObject("FloatingText");
            go.transform.position = position + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0f, 0.3f), 0f);

            FloatingText ft = go.AddComponent<FloatingText>();
            ft.Setup(text, color, size);
            return ft;
        }

        public void Setup(string text, Color color, float size)
        {
            textMesh = gameObject.AddComponent<TextMesh>();
            textMesh.text = text;
            textMesh.fontSize = Mathf.RoundToInt(28 * size);
            textMesh.characterSize = 0.12f;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = color;
            initialColor = color;

            MeshRenderer mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = "Default";
                mr.sortingOrder = 100;
            }

            moveVector = new Vector3(Random.Range(-0.5f, 0.5f), 1.8f, 0f);
        }

        private void Update()
        {
            transform.position += moveVector * Time.deltaTime;
            moveVector.y -= 1.2f * Time.deltaTime;

            timer += Time.deltaTime;
            if (textMesh != null)
            {
                float alpha = Mathf.Clamp01(1f - (timer / lifeTime));
                textMesh.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            }

            if (timer >= lifeTime)
            {
                Destroy(gameObject);
            }
        }
    }
}