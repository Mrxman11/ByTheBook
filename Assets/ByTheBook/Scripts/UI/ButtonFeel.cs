using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ByTheBook
{
    /// <summary>
    /// Makes a button feel responsive: it grows a little when the mouse is over it, dips when pressed,
    /// and plays a soft hover tick and click. The game adds this to every button automatically;
    /// add it yourself to a button to change its settings in the Inspector.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [Tooltip("Size while the mouse is over the button (1 = normal).")]
        [Range(1f, 1.2f)] public float hoverScale = 1.05f;
        [Tooltip("Size while the button is held down.")]
        [Range(0.8f, 1f)] public float pressedScale = 0.95f;
        [Tooltip("How quickly the button eases to its new size.")]
        [Range(5f, 40f)] public float speed = 18f;
        public bool playHoverSound = true;
        public bool playClickSound = true;

        Button button;
        Vector3 baseScale;
        bool hovered;
        bool pressed;
        SoundEffects sfx;

        void Awake()
        {
            button = GetComponent<Button>();
            baseScale = transform.localScale;
        }

        void OnDisable()
        {
            hovered = pressed = false;
            transform.localScale = baseScale;
        }

        void Update()
        {
            float target = 1f;
            if (button.interactable)
            {
                if (pressed) target = pressedScale;
                else if (hovered) target = hoverScale;
            }
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target,
                1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        }

        SoundEffects Sfx
        {
            get
            {
                if (sfx == null) sfx = FindAnyObjectByType<SoundEffects>();
                return sfx;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (playHoverSound && button.interactable && Sfx != null) Sfx.PlayButtonHover();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            pressed = false;
        }

        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        // Uses the pointer click (not button.onClick), because the game re-binds onClick each time a screen opens.
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (playClickSound && button.interactable && Sfx != null) Sfx.PlayButtonClick();
        }
    }
}
