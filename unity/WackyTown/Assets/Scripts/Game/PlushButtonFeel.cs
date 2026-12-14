using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WackyTown.Game
{
    // How a menu button answers the player: it swells a little under the pointer and its shadow deepens, as if it rose off the cloth; it
    // squashes and its shadow shrinks when pressed; and when it is chosen with the keys or a pad its stitches go bright, so the focus shows
    // without changing the button's colour (a paint swatch keeps its paint). A button can also rise under the pointer (Lift) and throb
    // gently while it waits (Pulse). A button that cannot be pressed stays still. It runs on unscaled time, so it works while the game is
    // paused.
    public sealed class PlushButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler,
                                          ISelectHandler, IDeselectHandler
    {
        public Graphic Stitch;   // the button's stitched edge
        public float Lift;       // reference pixels it rises under the pointer (0: it stays where it is)
        public float Pulse;      // an idle throb, as a share of its size (0: none)

        const float Grow = 0.05f, Squash = 0.05f, Rate = 18f, PulseRate = 4f;
        bool over, down, focused, kept;
        float amount;            // -1 pressed, 0 resting, 1 under the pointer or focused, eased between them
        float stitchAlpha = -1f;
        Shadow shadow;
        Selectable selectable;
        Vector2 shadowHome, home;

        public void OnPointerEnter(PointerEventData e) { over = true; }
        public void OnPointerExit(PointerEventData e) { over = false; down = false; }
        public void OnPointerDown(PointerEventData e) { down = true; }
        public void OnPointerUp(PointerEventData e) { down = false; }
        // a click selects the button too; only a selection by the keys or a pad shows as focus
        public void OnSelect(BaseEventData e) { focused = !(e is PointerEventData); }
        public void OnDeselect(BaseEventData e) { focused = false; }

        void Awake()
        {
            shadow = GetComponent<Shadow>();
            if (shadow != null) shadowHome = shadow.effectDistance;
            selectable = GetComponent<Selectable>();
        }

        void OnDisable()
        {
            over = down = focused = false;
            amount = 0f;
            transform.localScale = Vector3.one;
            if (kept) ((RectTransform)transform).anchoredPosition = home;
            if (shadow != null) shadow.effectDistance = shadowHome;
            ShowFocus(false);
        }

        void Update()
        {
            bool live = selectable == null || selectable.IsInteractable();
            float target = !live ? 0f : down ? -1f : (over || focused) ? 1f : 0f;
            amount = Mathf.Lerp(amount, target, 1f - Mathf.Exp(-Rate * Time.unscaledDeltaTime));
            if (Mathf.Abs(amount - target) < 0.002f) amount = target;

            float s = 1f + (amount >= 0f ? Grow * amount : Squash * amount);
            if (Pulse > 0f) s *= 1f + Pulse * (1f - Mathf.Abs(amount)) * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseRate));
            if (transform.localScale.x != s) transform.localScale = new Vector3(s, s, 1f);

            if (Lift != 0f)
            {
                RectTransform rect = (RectTransform)transform;
                if (!kept)
                {
                    home = rect.anchoredPosition;
                    kept = true;
                }
                rect.anchoredPosition = home + new Vector2(0f, Lift * Mathf.Max(amount, 0f) - 3f * Mathf.Max(-amount, 0f));
            }
            // the shadow: deeper as it rises, shallower as it is pressed in
            if (shadow != null) shadow.effectDistance = shadowHome * (1f + (amount >= 0f ? 0.7f : 0.6f) * amount);
            ShowFocus(focused);
        }

        void ShowFocus(bool on)
        {
            if (Stitch == null) return;
            Color c = Stitch.color;
            if (stitchAlpha < 0f) stitchAlpha = c.a;
            float a = on ? 1f : stitchAlpha;
            if (c.a != a)
            {
                c.a = a;
                Stitch.color = c;
            }
        }
    }
}
