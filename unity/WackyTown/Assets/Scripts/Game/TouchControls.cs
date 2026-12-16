#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // The touch controls of a touch screen: index.html's #touch, the two steering pads, the brake and gas pedals, the drift, the honk and the
    // special, drawn over the drive as style.css places them. The fingers are read here and given to TouchPads (input.js's bindTouch), which
    // DriveInput reads beside the keys and the gamepad. They show while the HUD does, and only where there is a touch screen.
    //
    // The pictures are uGUI images in a canvas whose units are CSS pixels, so the sizes are the web's. The canvas scale is the screen's
    // density over 160 on a phone (Android's unit, which Chrome's devicePixelRatio follows), and one screen pixel anywhere else. Each shape is
    // made from the same box that TouchPads tests the fingers against, so what is drawn is what is touched. The labels are TextMeshPro, as the
    // rest of the HUD's text is. Nothing here takes a click: the menus and the pause take touches as they did.
    //
    // This runs before the other scripts each frame (DefaultExecutionOrder), so the drive reads this frame's touches.
    [DefaultExecutionOrder(-100)]
    public sealed class TouchControls : MonoBehaviour
    {
        // The controls' state, which DriveInput.Read takes. The pads and the pedals are held while a finger is on them; the horn and the special
        // are presses, which are set for the frame they happen in.
        public TouchPads Pads { get; private set; }

        const int SortingOrder = 11;        // over the HUD (10), as the web's controls are over its HUD; the pause hides them (SetPaused)
        const float PressedScale = 0.93f;  // style.css's .on

        // One drawn control: its image, its colours at rest and while held, and whether it was last painted as held.
        sealed class Shape
        {
            public string Name;
            public GameObject Go;
            public Image Image;
            public Color Rest, Held;
            public bool IsHeld;
        }

        // style.css's colours, from its rgba values
        static readonly Color Cream = Rgba(255, 243, 220, 0.55f);
        static readonly Color CreamHeld = Rgba(255, 243, 220, 0.85f);
        static readonly Color Ink = Rgba(42, 45, 67, 0.85f);

        GameObject canvasRoot;
        Shape[] shapes = new Shape[0];
        Shape special;                     // the special's pad: its colours follow its charge, not the finger
        Image specialFill;                 // the charge: a sector that fills clockwise from the top
        TMPro.TextMeshProUGUI specialLabel;
        string specialName;                // the name the label shows
        int specialState = -1;             // 0 charging, 1 ready, 2 live: the colour last set for the special

        bool hudOn;                        // the HUD is up (SetShown)
        bool paused;                       // the game is paused (SetPaused)
        bool shown;                        // the controls are up: the HUD is, the game is not paused, and there is a touch screen
        float scale = 1f;                  // screen pixels to a CSS pixel
        float lastW = -1f, lastH = -1f, lastSafeLeft = -1f, lastSafeRight = -1f, lastSafeBottom = -1f;

        void Awake()
        {
            Pads = new TouchPads(new List<TouchPads.Control>());
            UpdateLayout();
        }

        void OnDestroy()
        {
            if (canvasRoot != null) Destroy(canvasRoot);
        }

        void Update()
        {
            UpdateLayout();
            Pads.BeginFrame();  // the last frame's presses go; this frame's touches make this frame's presses
            ReadTouches();
            Paint();
        }

        // ui.js hud(on): the controls show while the HUD does, and only where there is a touch screen.
        public void SetShown(bool on)
        {
            hudOn = on;
            if (on) paused = false; // a HUD that comes up belongs to a game that is starting, and a starting game is not paused
            Refresh();
        }

        // ui.js's pause: the controls sit under the pause's panel, so they go while the game is paused.
        public void SetPaused(bool on)
        {
            paused = on;
            Refresh();
        }

        // The controls show when the HUD is up, the game is not paused, and there is a touch screen.
        void Refresh()
        {
            shown = hudOn && !paused && TouchScreenPresent();
            if (canvasRoot != null) canvasRoot.SetActive(shown);
        }

        // ui.js abilityHud, for the special's pad: its short name, its charge as a sector, and its colour when it is live, ready or charging,
        // as the HUD's bar shows them. The pad is hidden for a car without a special.
        public void Ability(Car car)
        {
            CarAbility a = car != null ? car.Abil : null;
            if (special == null) return;
            special.Go.SetActive(a != null);
            if (a == null) return;

            bool live = a.Active > 0, ready = !live && a.Charge >= 1;
            int state = live ? 2 : ready ? 1 : 0;
            if (state != specialState)
            {
                specialState = state;
                special.Image.color = state == 2 ? Rgba(65, 42, 72, 0.85f) : state == 1 ? Rgba(242, 193, 78, 0.9f) : Rgba(255, 243, 220, 0.45f);
                specialLabel.color = state == 2 ? new Color(1f, 1f, 1f, 1f) : Ink;
            }
            specialFill.color = live ? Rgba(255, 138, 61, .94f) : Rgba(242, 193, 78, .85f);
            specialFill.fillAmount = ready ? 0f : (float)a.Meter;

            string name = JoyrideHud.ShortName(a.Kind);
            if (name != specialName)
            {
                specialName = name;
                specialLabel.text = name;
            }
        }

        // The fingers as the touch screen gives them: each began, moved or ended, and TouchPads takes it in. A finger's place is in screen
        // pixels, so it is turned into CSS pixels first, from the bottom left as TouchPads counts.
        void ReadTouches()
        {
#if ENABLE_INPUT_SYSTEM
            Touchscreen screen = Touchscreen.current;
            if (screen == null) return;
            foreach (var t in screen.touches)
            {
                int id = t.touchId.ReadValue();
                Vector2 p = t.position.ReadValue();
                double x = p.x / scale, y = p.y / scale;
                if (t.press.wasPressedThisFrame) Pads.Down(id, x, y);
                else if (t.press.isPressed) Pads.Move(id, x, y);
                if (t.press.wasReleasedThisFrame) Pads.Up(id);
            }
#else
            int n = Input.touchCount;
            for (int i = 0; i < n; i++)
            {
                Touch t = Input.GetTouch(i);
                double x = t.position.x / scale, y = t.position.y / scale;
                switch (t.phase)
                {
                    case TouchPhase.Began: Pads.Down(t.fingerId, x, y); break;
                    case TouchPhase.Moved:
                    case TouchPhase.Stationary: Pads.Move(t.fingerId, x, y); break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled: Pads.Up(t.fingerId); break;
                }
            }
#endif
        }

        // The layout follows the screen: its size, its safe area (the notch and the bars) and its density, in CSS pixels. The pictures are made
        // again when any of them changes, as they are when the phone turns.
        void UpdateLayout()
        {
            float s = Density();
            Rect safe = Screen.safeArea;
            float w = Screen.width / s, h = Screen.height / s;
            float sl = safe.xMin / s, sr = (Screen.width - safe.xMax) / s, sb = safe.yMin / s;
            if (s == scale && w == lastW && h == lastH && sl == lastSafeLeft && sr == lastSafeRight && sb == lastSafeBottom) return;

            scale = s;
            lastW = w;
            lastH = h;
            lastSafeLeft = sl;
            lastSafeRight = sr;
            lastSafeBottom = sb;
            List<TouchPads.Control> layout = TouchPads.Layout(w, h, sl, sr, sb);
            Pads.SetLayout(layout);
            Build(layout, (float)TouchPads.UnitFor(w, h));
        }

        // Screen pixels to a CSS pixel: on a phone, the density over 160 dots to the inch, as the web's devicePixelRatio is; elsewhere 1.
        static float Density()
        {
            if (!Application.isMobilePlatform || Screen.dpi <= 0) return 1f;
            return Screen.dpi / 160f;
        }

        // The canvas and its shapes for a layout. Each shape is the box that TouchPads tests, and u is style.css's --u in CSS pixels.
        void Build(List<TouchPads.Control> layout, float u)
        {
            if (canvasRoot != null) Destroy(canvasRoot);
            canvasRoot = new GameObject("Touch controls", typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = scale;

            shapes = new Shape[layout.Count];
            for (int i = 0; i < layout.Count; i++) shapes[i] = MakeShape(layout[i], u);
            canvasRoot.SetActive(shown);
        }

        // One control: a shape in its colour at rest, with its label, and (for the special) its charge between the two.
        Shape MakeShape(TouchPads.Control c, float u)
        {
            string label;
            float size;
            Color rest, held;
            switch (c.Name)
            {
                case "left": label = "<"; size = 4.4f; rest = Cream; held = CreamHeld; break;
                case "right": label = ">"; size = 4.4f; rest = Cream; held = CreamHeld; break;
                case "brake": label = "Brake"; size = 4.2f; rest = Rgba(247, 161, 196, 0.6f); held = Rgba(247, 161, 196, 0.9f); break;
                case "gas": label = "Gas"; size = 4.2f; rest = Rgba(143, 214, 180, 0.6f); held = Rgba(143, 214, 180, 0.9f); break;
                case "drift": label = "Drift"; size = 3.2f; rest = Rgba(195, 174, 214, 0.65f); held = CreamHeld; break;
                case "horn": label = "Honk"; size = 2.8f; rest = Cream; held = CreamHeld; break;
                default: label = "Jump"; size = 3.4f; rest = Rgba(255, 243, 220, 0.45f); held = rest; break; // the special: see Ability
            }

            Vector2 centre = new Vector2((float)(c.X + c.W / 2), (float)(c.Y + c.H / 2));
            Vector2 box = new Vector2((float)c.W, (float)c.H);
            GameObject go = new GameObject("Touch " + c.Name, typeof(RectTransform));
            go.transform.SetParent(canvasRoot.transform, false);
            UiKit.Place((RectTransform)go.transform, Vector2.zero, new Vector2(0.5f, 0.5f), centre, box);
            Image image = go.AddComponent<Image>();
            image.sprite = ShapeSprite(c);
            image.color = rest;
            image.raycastTarget = false;

            Shape shape = new Shape { Name = c.Name, Go = go, Image = image, Rest = rest, Held = held };
            if (c.Name == "ability")
            {
                special = shape;
                specialFill = MakeCharge(go.transform, image.sprite);
                specialName = null;
                specialState = -1;
            }

            TMPro.TextMeshProUGUI text = UiKit.MakeText(go.transform, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, box,
                (int)Math.Round(u * size), TMPro.TextAlignmentOptions.Center, Ink);
            text.text = label;
            if (c.Name == "ability") specialLabel = text;
            return shape;
        }

        // The special's charge: a sector of its pad that fills clockwise from the top, as style.css's conic gradient fills it.
        static Image MakeCharge(Transform parent, Sprite sprite)
        {
            GameObject go = UiKit.MakeGroup(parent, "Charge");
            Image fill = go.AddComponent<Image>();
            fill.sprite = sprite;
            fill.color = Rgba(242, 193, 78, 0.85f);
            fill.raycastTarget = false;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            fill.fillAmount = 0f;
            return fill;
        }

        // A control's picture: white, with the box's outline as its alpha, so that the image takes the colour it is given. A picture of a
        // pedal has the proportions of its box, so the corners are TouchPads' corners.
        static Sprite ShapeSprite(TouchPads.Control c)
        {
            const int side = 128;
            int w = side;
            int h = c.Circle ? side : Math.Max(1, (int)Math.Round(side * c.H / c.W));
            var pixels = new Color[w * h];
            for (int j = 0; j < h; j++)
            {
                for (int i = 0; i < w; i++)
                {
                    double x = c.X + (i + 0.5) * c.W / w, y = c.Y + (j + 0.5) * c.H / h;
                    pixels[j * w + i] = new Color(1f, 1f, 1f, c.Contains(x, y) ? 1f : 0f);
                }
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        // A held control is a little smaller and a little stronger in colour (style.css's .on). Only a change is painted.
        void Paint()
        {
            if (!shown) return;
            foreach (Shape s in shapes)
            {
                bool held = IsHeld(s.Name);
                if (held == s.IsHeld) continue;
                s.IsHeld = held;
                float k = held ? PressedScale : 1f;
                s.Go.transform.localScale = new Vector3(k, k, 1f);
                if (s != special) s.Image.color = held ? s.Held : s.Rest;
            }
        }

        bool IsHeld(string name)
        {
            switch (name)
            {
                case "left": return Pads.Left;
                case "right": return Pads.Right;
                case "brake": return Pads.Brake;
                case "gas": return Pads.Gas;
                case "drift": return Pads.Drift;
                case "horn": return Pads.Horn;
                default: return Pads.Ability;
            }
        }

        // A touch screen is there: the new Input System's Touchscreen, or the old Input Manager's touch support.
        static bool TouchScreenPresent()
        {
#if ENABLE_INPUT_SYSTEM
            return Touchscreen.current != null;
#else
            return Input.touchSupported;
#endif
        }

        // A colour from style.css's rgba, with the red, green and blue from 0 to 255.
        static Color Rgba(int r, int g, int b, float a)
        {
            return new Color(r / 255f, g / 255f, b / 255f, a);
        }
    }
}
