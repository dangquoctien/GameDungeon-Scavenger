using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonCleaner.UI
{
    public class VirtualJoystick : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public static VirtualJoystick MovementJoystick { get; private set; }
        public static VirtualJoystick AimJoystick { get; private set; }

        public bool isAimJoystick = false;
        public RectTransform handle;
        public RectTransform background;
        public float handleRange = 60f;

        public Vector2 InputVector { get; private set; } = Vector2.zero;

        private void Awake()
        {
            if (isAimJoystick) AimJoystick = this;
            else MovementJoystick = this;

            if (background == null) background = GetComponent<RectTransform>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out Vector2 position))
            {
                position.x = (position.x / background.sizeDelta.x);
                position.y = (position.y / background.sizeDelta.y);

                Vector2 clamped = new Vector2(position.x * 2f, position.y * 2f);
                InputVector = (clamped.magnitude > 1.0f) ? clamped.normalized : clamped;

                if (handle != null)
                {
                    handle.anchoredPosition = new Vector2(
                        InputVector.x * (background.sizeDelta.x / 2f) * (handleRange / 100f),
                        InputVector.y * (background.sizeDelta.y / 2f) * (handleRange / 100f));
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            InputVector = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        private void OnDisable()
        {
            InputVector = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        private void OnDestroy()
        {
            if (MovementJoystick == this) MovementJoystick = null;
            if (AimJoystick == this) AimJoystick = null;
        }
    }
}