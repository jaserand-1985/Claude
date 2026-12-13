using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The joyride's HUD in uGUI, drawn over the town. It follows ui.js: the score with the combo, the golden buttons and the best in
    // the top left, the speed in the top right (in miles an hour, as the default units are), the Fuzz with its stars and the bust
    // meter under the score, up to four popups on the right that go after 1.5 s, the banner in the middle for 1.8 s, and the toast
    // at the bottom for 3.2 s. The text is TextMeshPro, as the project's UI guidance asks. Nothing on it is interactive.
    //
    // The minimap is MinimapView, in the bottom left corner. The damage bar and the specials' bar (ui.js damageHud and abilityHud) sit at
    // the bottom centre. Not ported yet: the garage.
    public sealed class JoyrideHud
    {
        const float PopupLife = 1.5f;
        const int MaxPopups = 4;
        const float BigLife = 1.8f;
        const float ToastLife = 3.2f;
        const float BustWidth = 300f;

        sealed class PopupLine
        {
            public string Text;
            public string Colour;
            public float Left;
        }

        readonly GameObject root;
        readonly TMPro.TextMeshProUGUI scoreText, speedText, fuzzText, popupText, bigText, toastText;
        readonly UnityEngine.UI.Image bustBack, bustFill;
        readonly List<PopupLine> popups = new List<PopupLine>();
        readonly List<MinimapMark> mapMarks = new List<MinimapMark>();
        MinimapView map;
        float bigLeft, toastLeft, blink;
        bool dmgLow;
        readonly UnityEngine.UI.Image dmgBack, dmgFill;
        readonly UnityEngine.UI.Image abilBack, abilFill;
        readonly TMPro.TextMeshProUGUI abilLabel;

        public JoyrideHud()
        {
            root = new GameObject("Joyride HUD", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            UnityEngine.UI.CanvasScaler scaler = root.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Transform top = root.transform;
            scoreText = MakeText(top, "Score", new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -40), new Vector2(700, 240), 44,
                                 TMPro.TextAlignmentOptions.TopLeft);
            fuzzText = MakeText(top, "Fuzz", new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -270), new Vector2(700, 60), 36,
                                TMPro.TextAlignmentOptions.TopLeft);
            speedText = MakeText(top, "Speed", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -40), new Vector2(420, 120), 60,
                                 TMPro.TextAlignmentOptions.TopRight);
            popupText = MakeText(top, "Popups", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-48, 0), new Vector2(760, 420), 40,
                                 TMPro.TextAlignmentOptions.MidlineRight);
            bigText = MakeText(top, "Banner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1400, 160),
                               96, TMPro.TextAlignmentOptions.Center);
            toastText = MakeText(top, "Toast", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1500, 80), 40,
                                 TMPro.TextAlignmentOptions.Center);
            bustBack = MakeBar(top, "Bust back", new Color(0.1f, 0.1f, 0.12f, 0.6f), new Vector2(BustWidth, 16));
            bustFill = MakeBar(top, "Bust fill", new Color(0.9f, 0.27f, 0.37f, 1f), new Vector2(0, 16));
            bustBack.rectTransform.anchorMin = bustBack.rectTransform.anchorMax = bustBack.rectTransform.pivot = new Vector2(0, 1);
            bustBack.rectTransform.anchoredPosition = new Vector2(48, -320);
            bustFill.rectTransform.anchorMin = bustFill.rectTransform.anchorMax = bustFill.rectTransform.pivot = new Vector2(0, 1);
            bustFill.rectTransform.anchoredPosition = new Vector2(48, -320);
            bustBack.gameObject.SetActive(false);
            bustFill.gameObject.SetActive(false);

            // the damage bar: a pill over the bottom centre, with the stuffing left as its fill (ui.js damageHud and #dmgBar)
            dmgBack = MakeBar(top, "Damage back", new Color(0.165f, 0.176f, 0.263f, 0.35f), new Vector2(200f, 34f));
            dmgBack.rectTransform.anchorMin = dmgBack.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            dmgBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            dmgBack.rectTransform.anchoredPosition = new Vector2(0f, 190f);
            dmgFill = MakeBar(dmgBack.transform, "Damage fill", new Color(0.561f, 0.839f, 0.706f, 1f), Vector2.zero);
            dmgFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            dmgFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            TMPro.TextMeshProUGUI label = MakeText(dmgBack.transform, "Damage label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                   Vector2.zero, new Vector2(200f, 34f), 22, TMPro.TextAlignmentOptions.Center);
            label.text = "Stuffing";
            dmgBack.gameObject.SetActive(false);

            // the specials' bar: a long pill under the damage bar, filled as the special charges (ui.js abilityHud and #abil)
            abilBack = MakeBar(top, "Ability back", new Color(0.165f, 0.176f, 0.263f, 0.35f), new Vector2(260f, 54f));
            abilBack.rectTransform.anchorMin = abilBack.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            abilBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            abilBack.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            abilFill = MakeBar(abilBack.transform, "Ability fill", new Color(0.949f, 0.757f, 0.306f, 1f), Vector2.zero);
            abilFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            abilFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            abilLabel = MakeText(abilBack.transform, "Ability label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 Vector2.zero, new Vector2(260f, 54f), 31, TMPro.TextAlignmentOptions.Center);
            abilBack.gameObject.SetActive(false);
        }

        // ui.js big(text, kind): the banner in the middle. The bad tone is red, and the others are the joyride's yellow.
        public void Big(string text, string tone)
        {
            string colour = tone == "bad" ? "#e84a5f" : "#ffd23f";
            bigText.text = "<color=" + colour + ">" + text + "</color>";
            bigLeft = BigLife;
        }

        // ui.js popup(text, color): a line on the right. Only the last four are kept, and each one goes after 1.5 s.
        public void Popup(string text, string colour)
        {
            popups.Add(new PopupLine { Text = text, Colour = colour ?? "#ffd23f", Left = PopupLife });
            while (popups.Count > MaxPopups) popups.RemoveAt(0);
            RebuildPopups();
        }

        // ui.js toast(text): the message at the bottom, for 3.2 s.
        public void Toast(string text)
        {
            toastText.text = text;
            toastLeft = ToastLife;
        }

        // ui.js updateHud for the joyride: the numbers, the Fuzz and the bust meter. speed is the car's forward speed in metres a second.
        public void Show(JoyHud hud, double speed, Cops cops)
        {
            string combo = hud.Combo > 1.01
                ? " <size=60%><color=#e84a5f>x" + hud.Combo.ToString("F1", CultureInfo.InvariantCulture) + "</color></size>"
                : "";
            scoreText.text = "Score " + ((long)hud.Score).ToString(CultureInfo.InvariantCulture) + combo + "\n" +
                             "Buttons " + hud.Buttons + "/" + hud.Of + "\n" +
                             "Best " + ((long)hud.Best).ToString(CultureInfo.InvariantCulture);
            long mph = (long)System.Math.Floor(System.Math.Abs(speed) * 2.237 + 0.5);
            speedText.text = mph.ToString(CultureInfo.InvariantCulture) + " mph";

            if (cops != null && cops.Chasing)
            {
                int stars = System.Math.Max(1, (int)cops.Peak);
                fuzzText.text = "<color=#e84a5f>FUZZ</color> " + new string('*', stars);
            }
            else
            {
                fuzzText.text = "";
            }
            double bust = cops != null ? cops.BustProgress : 0;
            bool showBust = bust > 0.05;
            bustBack.gameObject.SetActive(showBust);
            bustFill.gameObject.SetActive(showBust);
            bustFill.rectTransform.sizeDelta = new Vector2((float)(BustWidth * System.Math.Min(1, bust)), 16f);
        }

        // ui.js damageHud: how much stuffing is left, shown once the car has taken a knock, until it fluffs back up. The bar is green,
        // yellow at 60% or less, and red (blinking, in Tick) at 30% or less.
        public void Damage(Car car)
        {
            double d = car != null ? car.Dmg : 0;
            bool show = d > 0.02 && !(car != null && car.WreckT > 0);
            dmgBack.gameObject.SetActive(show);
            if (!show) return;
            int left = (int)System.Math.Floor((1 - d) * 100 + 0.5);
            dmgFill.rectTransform.anchorMax = new Vector2(left / 100f, 1f);
            dmgLow = left <= 30;
            if (!dmgLow)
            {
                dmgFill.color = left <= 60 ? new Color(0.949f, 0.757f, 0.306f, 1f) : new Color(0.561f, 0.839f, 0.706f, 1f);
            }
        }

        // ui.js abilityHud: the special's bar, shown for a car that has one. It fills as the special charges, goes green once it is full and
        // ready, and orange while it is going off. The label is the desktop's: the key (Q) and the special's short name.
        public void Ability(Car car)
        {
            CarAbility a = car != null ? car.Abil : null;
            abilBack.gameObject.SetActive(a != null);
            if (a == null) return;
            bool live = a.Active > 0, ready = !live && a.Charge >= 1;
            double fill = live ? 1 : System.Math.Min(1, System.Math.Max(0, a.Charge));
            abilFill.rectTransform.anchorMax = new Vector2((float)fill, 1f);
            abilFill.color = live ? new Color(1f, 0.541f, 0.239f, 1f)
                : ready ? new Color(0.561f, 0.839f, 0.706f, 1f)
                : new Color(0.949f, 0.757f, 0.306f, 1f);
            abilLabel.text = "Q · " + ShortName(a.Kind);
        }

        // vehicles.js ABILITIES' short names, as the bar shows them.
        static string ShortName(string kind)
        {
            switch (kind)
            {
                case "jump": return "Jump";
                case "nitro": return "Nitro";
                case "grip": return "Grip";
                case "shock": return "Blast";
                default: return kind;
            }
        }

        // Adds the minimap in the corner, over the town's layout and its landmarks.
        public void AddMap(TownLayout layout, IList<TownLandmark> landmarks)
        {
            map = new MinimapView(root.transform, layout, landmarks);
        }

        // minimap.js draw: the car's picture and its marks (the golden buttons not found, and the cops), as main.js passes them.
        public void Map(Car car, List<MapMark> marks, double time)
        {
            if (map == null) return;
            mapMarks.Clear();
            foreach (MapMark m in marks)
            {
                mapMarks.Add(new MinimapMark { X = m.X, Z = m.Z, Kind = m.Kind });
            }
            map.Draw(car, mapMarks, time);
        }

        // Counts the banner, the toast and the popups down, and clears them when their time is up.
        public void Tick(float dt)
        {
            blink += dt;
            if (dmgLow) dmgFill.color = new Color(0.910f, 0.290f, 0.373f, blink % 0.6f < 0.3f ? 1f : 0.35f);
            if (bigLeft > 0)
            {
                bigLeft -= dt;
                if (bigLeft <= 0) bigText.text = "";
            }
            if (toastLeft > 0)
            {
                toastLeft -= dt;
                if (toastLeft <= 0) toastText.text = "";
            }
            bool changed = false;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].Left -= dt;
                if (popups[i].Left <= 0)
                {
                    popups.RemoveAt(i);
                    changed = true;
                }
            }
            if (changed) RebuildPopups();
        }

        // Takes the HUD off the screen.
        public void Release()
        {
            if (map != null) map.Release();
            if (root == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(root);
            else UnityEngine.Object.DestroyImmediate(root);
        }

        void RebuildPopups()
        {
            var lines = new List<string>();
            foreach (PopupLine p in popups) lines.Add("<color=" + p.Colour + ">" + p.Text + "</color>");
            popupText.text = string.Join("\n", lines);
        }

        // A line of text, anchored to a corner or an edge: the anchor is set first, then the pivot, then the position (ui-ugui's order).
        TMPro.TextMeshProUGUI MakeText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
                                       int fontSize, TMPro.TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TMPro.TextMeshProUGUI text = go.AddComponent<TMPro.TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.richText = true;
            text.raycastTarget = false;
            text.text = "";
            return text;
        }

        // A plain coloured bar for the bust meter (an Image with no sprite is a solid colour).
        UnityEngine.UI.Image MakeBar(Transform parent, string name, Color colour, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = size;
            UnityEngine.UI.Image image = go.AddComponent<UnityEngine.UI.Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }
    }
}
