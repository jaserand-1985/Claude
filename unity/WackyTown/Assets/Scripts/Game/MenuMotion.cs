using UnityEngine;

namespace WackyTown.Game
{
    // A menu piece that comes in each time its screen shows: it slides in from an offset, grows from a scale and fades in, with a little
    // overshoot, as a stuffed toy would land. It can also bob and sway while it is up. It runs on unscaled time, so it works while the
    // game is paused, and it puts the piece back where it was when its screen goes.
    //
    // Put it on a holder (UiKit.MakeHolder) rather than on a button, as PlushButtonFeel moves and scales the button itself.
    public sealed class MenuMotion : MonoBehaviour
    {
        public float Delay;             // seconds after the screen shows before it starts
        public float Duration = 0.5f;   // seconds it takes to come in
        public Vector2 From;            // the offset it comes in from, in reference pixels
        public float FromScale = 1f;    // the scale it grows from
        public float BobHeight;         // an idle bob up and down, in reference pixels (0: none)
        public float SwayDegrees;       // an idle sway, in degrees (0: none)
        public float IdleSpeed = 0.3f;  // the bob's and the sway's rate, in cycles a second

        const float Overshoot = 1.4f;

        RectTransform rect;
        CanvasGroup group;
        Vector2 home;
        Quaternion homeTurn;
        bool kept, settled;
        float began;

        // An idle bob and sway, for a logo.
        public MenuMotion Idle(float bobHeight, float swayDegrees, float speed)
        {
            BobHeight = bobHeight;
            SwayDegrees = swayDegrees;
            IdleSpeed = speed;
            return this;
        }

        void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        }

        void OnEnable()
        {
            if (!kept)
            {
                home = rect.anchoredPosition;
                homeTurn = rect.localRotation;
                kept = true;
            }
            began = Time.unscaledTime;
            settled = false;
            Apply(-Delay / Mathf.Max(Duration, 0.01f));
        }

        void OnDisable()
        {
            if (kept)
            {
                rect.anchoredPosition = home;
                rect.localRotation = homeTurn;
                if (FromScale != 1f) rect.localScale = Vector3.one;
            }
            if (group != null) group.alpha = 1f;
        }

        void Update()
        {
            if (settled && BobHeight == 0f && SwayDegrees == 0f) return;
            float t = (Time.unscaledTime - began - Delay) / Mathf.Max(Duration, 0.01f);
            Apply(t);
            if (t >= 1f) settled = true;
        }

        void Apply(float t)
        {
            float p = Mathf.Clamp01(t);
            float landed = BackOut(p);
            Vector2 offset = From * (1f - landed);
            float idle = (Time.unscaledTime - began) * IdleSpeed * 2f * Mathf.PI;
            if (BobHeight != 0f) offset.y += Mathf.Sin(idle) * BobHeight;
            rect.anchoredPosition = home + offset;
            if (SwayDegrees != 0f) rect.localRotation = homeTurn * Quaternion.Euler(0f, 0f, Mathf.Sin(idle * 0.7f) * SwayDegrees);
            if (FromScale != 1f)
            {
                float s = Mathf.LerpUnclamped(FromScale, 1f, landed);
                rect.localScale = new Vector3(s, s, 1f);
            }
            group.alpha = Mathf.Clamp01(t * 3f);
        }

        // eases out past the end and back, by Overshoot
        static float BackOut(float x)
        {
            float u = x - 1f;
            return 1f + (Overshoot + 1f) * u * u * u + Overshoot * u * u;
        }
    }
}
