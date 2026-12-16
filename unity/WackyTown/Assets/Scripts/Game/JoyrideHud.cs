using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The joyride's HUD in uGUI, drawn over the town. It follows ui.js: the score with the combo, the golden buttons and the best in
    // the top left, the speed in the top right in mph, the Fuzz with its stars and the bust
    // meter under the score, up to four popups on the right that go after 1.5 s, the banner in the middle for 1.8 s, and the toast
    // at the bottom for 3.2 s. The text is TextMeshPro, as the project's UI guidance asks. The pause and camera controls are
    // (ui.js's #bPause and #bCam), in a row under the speed; the owner takes their taps with TakePause and TakeCamera.
    //
    // The minimap is MinimapView, in the bottom left corner. The damage bar and the specials' bar (ui.js damageHud and abilityHud) sit at
    // the bottom centre. The garage is a screen of its own (FrontEnd's Garage screen, ui.js garage), not part of this HUD.
    public sealed class JoyrideHud
    {
        const float PopupLife = 1.5f;
        const int MaxPopups = 4;
        const float BigLife = 1.8f;
        const float ToastLife = 3.2f;
        const float ToastMaxWidth = 1100f;   // the tip's patch at its widest: clear of the minimap on the left and the popups on the right
        const float ScoreLinesHeight = 200f, ScoreTwoLinesHeight = 148f;   // the score patch, for three lines and for two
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
        readonly UnityEngine.UI.Image abilBack, abilFill, abilReady;
        readonly TMPro.TextMeshProUGUI abilLabel;
        readonly UnityEngine.UI.Image toastPatch, scorePatch;
        bool pauseTapped, cameraTapped; // the pause and camera buttons, tapped since their owner last took them
        const float MiniSize = 110f;    // style.css's .mini: 11 units across, on the 1080-high reference screen
        static readonly Color Ink = new Color(0.165f, 0.176f, 0.263f, 1f);
        static readonly Color Patch = new Color(0.165f, 0.176f, 0.263f, 0.62f);           // the dark felt behind the score and the speed
        static readonly Color PatchStitches = new Color(1f, 0.965f, 0.878f, 0.45f);       // cream stitches on it
        readonly Transform hudTop;      // the safe area, which holds everything on the HUD

        // the race's results screen, on a canvas of its own, so that the HUD can go while it shows
        const int ResultRows = 4;   // the most rows in a results table: the four racers
        public System.Action OnAgain, OnMenu;   // the results' buttons, set by the owner (TownView)
        readonly GameObject resultsRoot;
        readonly UnityEngine.UI.Image resultsPanel;
        readonly TMPro.TextMeshProUGUI resultsTitle, resultsSub, resultsTime, resultsNote, resultsEarned;
        readonly TMPro.TextMeshProUGUI[] resultsPos, resultsName, resultsRowTime;

        public JoyrideHud()
        {
            // The canvas always shows the whole 1920 by 1080 reference screen (a wider or taller one adds room), and the HUD sits in the
            // safe area, clear of a phone's notch.
            root = UiKit.MakeCanvas("Joyride HUD", 10, true, true); // raycast for the pause and camera buttons; the rest takes no clicks
            Transform top = UiKit.MakeSafeGroup(root.transform, "HUD safe area").transform;
            hudTop = top;

            // the score (or the race's place, checkpoint and time) and the speed, on dark felt patches with light stitches
            scorePatch = UiKit.MakeCard(top, "Score patch", Patch, new Vector2(0, 1), new Vector2(32, -28), new Vector2(560, ScoreLinesHeight),
                                        PatchStitches, 34f, 9f);
            UiKit.MakeCard(top, "Speed patch", Patch, new Vector2(1, 1), new Vector2(-32, -28), new Vector2(340, 112), PatchStitches, 34f, 9f);
            // ui.js: #bPause and #bCam go to main.js's 'pause' and 'camera' actions, as Escape and C do
            MiniButton(top, "Pause button", "pause", 1, () => pauseTapped = true);
            MiniButton(top, "Camera button", "camera", 0, () => cameraTapped = true);
            scoreText = UiKit.UseDisplayFont(MakeText(top, "Score", new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -46), new Vector2(520, 170), 42,
                                                      TMPro.TextAlignmentOptions.TopLeft));
            scoreText.lineSpacing = -8f;
            fuzzText = MakeText(top, "Fuzz", new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -246), new Vector2(700, 60), 36,
                                TMPro.TextAlignmentOptions.TopLeft);
            speedText = UiKit.UseDisplayFont(MakeText(top, "Speed", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-60, -44), new Vector2(300, 90), 64,
                                                      TMPro.TextAlignmentOptions.TopRight));
            popupText = MakeText(top, "Popups", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-48, 0), new Vector2(760, 420), 40,
                                 TMPro.TextAlignmentOptions.MidlineRight);
            bigText = UiKit.UseDisplayFont(MakeText(top, "Banner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120),
                                                    new Vector2(1400, 160), 100, TMPro.TextAlignmentOptions.Center));
            // the tip: on a dark felt patch at the bottom middle, under the special's bar, which grows to fit its words (two lines at most)
            toastPatch = UiKit.MakeCard(top, "Toast patch", Patch, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(ToastMaxWidth, 92),
                                        PatchStitches, 30f, 8f);
            toastText = MakeText(toastPatch.transform, "Toast", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                 new Vector2(ToastMaxWidth - 64f, 80f), 34, TMPro.TextAlignmentOptions.Center);
            toastText.textWrappingMode = TMPro.TextWrappingModes.Normal;
            toastPatch.gameObject.SetActive(false);
            bustBack = MakeBar(top, "Bust back", new Color(0.1f, 0.1f, 0.12f, 0.6f), new Vector2(BustWidth, 16));
            bustFill = MakeBar(top, "Bust fill", new Color(0.9f, 0.27f, 0.37f, 1f), new Vector2(0, 16));
            UiKit.Round(bustBack, 8f);
            UiKit.Round(bustFill, 8f);
            bustBack.rectTransform.anchorMin = bustBack.rectTransform.anchorMax = bustBack.rectTransform.pivot = new Vector2(0, 1);
            bustBack.rectTransform.anchoredPosition = new Vector2(48, -320);
            bustFill.rectTransform.anchorMin = bustFill.rectTransform.anchorMax = bustFill.rectTransform.pivot = new Vector2(0, 1);
            bustFill.rectTransform.anchoredPosition = new Vector2(48, -320);
            bustBack.gameObject.SetActive(false);
            bustFill.gameObject.SetActive(false);

            // the damage bar: a pill over the bottom centre, with the stuffing left as its fill (ui.js damageHud and #dmgBar)
            dmgBack = MakeBar(top, "Damage back", Patch, new Vector2(200f, 34f));
            UiKit.Round(dmgBack, 17f);
            dmgBack.rectTransform.anchorMin = dmgBack.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            dmgBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            dmgBack.rectTransform.anchoredPosition = new Vector2(0f, 190f);
            dmgFill = MakeBar(dmgBack.transform, "Damage fill", new Color(0.561f, 0.839f, 0.706f, 1f), Vector2.zero);
            UiKit.Round(dmgFill, 17f);
            dmgFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            dmgFill.rectTransform.anchorMax = new Vector2(1f, 1f);
            TMPro.TextMeshProUGUI label = MakeText(dmgBack.transform, "Damage label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                                   Vector2.zero, new Vector2(200f, 34f), 22, TMPro.TextAlignmentOptions.Center);
            label.text = "Stuffing";
            dmgBack.gameObject.SetActive(false);

            // the specials' bar: a long pill under the damage bar, filled as the special charges (ui.js abilityHud and #abil)
            abilBack = MakeBar(top, "Ability back", Patch, new Vector2(260f, 54f));
            UiKit.Round(abilBack, 27f);
            abilBack.rectTransform.anchorMin = abilBack.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            abilBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            abilBack.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            abilFill = MakeBar(abilBack.transform, "Ability fill", new Color(0.949f, 0.757f, 0.306f, 1f), Vector2.zero);
            UiKit.Round(abilFill, 27f);
            abilFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            abilFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            abilLabel = MakeText(abilBack.transform, "Ability label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 Vector2.zero, new Vector2(220f, 54f), 31, TMPro.TextAlignmentOptions.Center);
            // a star at the bar's right end when the special is full, so ready does not rest on the colour alone
            abilReady = UiKit.MakeIcon(abilBack.transform, "Ability ready", "star", new Vector2(104f, 0f), new Vector2(40f, 40f), Color.white);
            abilReady.gameObject.SetActive(false);
            abilBack.gameObject.SetActive(false);

            // the race's results (ui.js results and #results): a cream panel over the town, hidden until a race ends
            // a felt card like the menus', on a canvas of its own, with a shade over the town
            Switches=new SwitchPanel(root.transform);
            resultsRoot = UiKit.MakeCanvas("Race results", 20, true, true);
            UiKit.MakePanel(resultsRoot.transform, "Results shade", new Color(0.05f, 0.05f, 0.1f, 0.4f), new Vector2(0.5f, 0.5f), Vector2.zero,
                            new Vector2(8000f, 6000f));
            Transform resultsSafe = UiKit.MakeSafeGroup(resultsRoot.transform, "Results safe area").transform;
            RectTransform resultsHolder = UiKit.MakeHolder(resultsSafe, "Results holder", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                                           new Vector2(1000f, 956f));
            resultsPanel = UiKit.MakeCard(resultsHolder, "Results panel", new Color(1f, 0.965f, 0.878f, 0.97f), new Vector2(0.5f, 0.5f), Vector2.zero,
                                          new Vector2(1000f, 956f), new Color(Ink.r, Ink.g, Ink.b, 0.35f));
            UiKit.Motion(resultsHolder.gameObject, new Vector2(0f, -60f), 0f, 0.45f, 0.85f);
            Transform panel = resultsPanel.transform;
            var anchorTop = new Vector2(0.5f, 1f);
            resultsTitle = UiKit.Headline(MakeText(panel, "Results title", anchorTop, anchorTop, new Vector2(0f, -50f), new Vector2(940f, 90f), 70,
                                                   TMPro.TextAlignmentOptions.Center, UiKit.Hex("#e84a5f")));
            resultsSub = MakeText(panel, "Results course", anchorTop, anchorTop, new Vector2(0f, -140f), new Vector2(940f, 50f), 36,
                                  TMPro.TextAlignmentOptions.Center, Ink);
            resultsTime = UiKit.UseDisplayFont(MakeText(panel, "Results time", anchorTop, anchorTop, new Vector2(0f, -200f), new Vector2(940f, 140f), 110,
                                                        TMPro.TextAlignmentOptions.Center, UiKit.Hex("#f2c14e")));
            resultsNote = MakeText(panel, "Results note", anchorTop, anchorTop, new Vector2(0f, -344f), new Vector2(940f, 100f), 36,
                                   TMPro.TextAlignmentOptions.Center, Ink);
            resultsPos = new TMPro.TextMeshProUGUI[ResultRows];
            resultsName = new TMPro.TextMeshProUGUI[ResultRows];
            resultsRowTime = new TMPro.TextMeshProUGUI[ResultRows];
            for (int k = 0; k < ResultRows; k++)
            {
                float y = -443f - k * 62f;
                resultsPos[k] = MakeText(panel, "Row place " + (k + 1), anchorTop, anchorTop, new Vector2(-400f, y), new Vector2(80f, 60f), 38,
                                         TMPro.TextAlignmentOptions.Right, Ink);
                resultsName[k] = MakeText(panel, "Row name " + (k + 1), anchorTop, anchorTop, new Vector2(-98f, y), new Vector2(496f, 60f), 38,
                                          TMPro.TextAlignmentOptions.Left, Ink);
                resultsName[k].enableAutoSizing=true;
                resultsName[k].fontSizeMin=24;
                resultsName[k].fontSizeMax=38;
                resultsRowTime[k] = MakeText(panel, "Row time " + (k + 1), anchorTop, anchorTop, new Vector2(310f, y), new Vector2(260f, 60f), 38,
                                             TMPro.TextAlignmentOptions.Right, Ink);
            }
            var anchorBottom = new Vector2(0.5f, 0f);
            resultsEarned = MakeText(panel, "Results earned", anchorBottom, anchorBottom, new Vector2(0f, 159f), new Vector2(924f, 94f), 32,
                                     TMPro.TextAlignmentOptions.Center, Ink);
            // the results' buttons: Go again, and Menu (ui.js's #results buttons, again and quit)
            UiKit.MakeButton(resultsPanel.transform, "Results again", new Vector2(-200f, -385f), new Vector2(360f, 90f), UiKit.Hex("#e84a5f"),
                             new Color(1f, 1f, 1f, 1f), "Go again", 44, () => { if (OnAgain != null) OnAgain(); }, 45f);
            UiKit.MakeButton(resultsPanel.transform, "Results menu", new Vector2(200f, -385f), new Vector2(300f, 90f), UiKit.Hex("#fff6e0"),
                             UiKit.Hex("#2a2d43"), "Menu", 44, () => { if (OnMenu != null) OnMenu(); }, 45f);
            resultsRoot.SetActive(false);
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

        // ui.js toast(text): the message at the bottom, for 3.2 s, on a patch that fits it: one line if it can, two at most.
        public void Toast(string text)
        {
            toastPatch.gameObject.SetActive(true);
            toastText.text = text;
            toastLeft = ToastLife;
            float inner = ToastMaxWidth - 64f;
            Vector2 one = toastText.GetPreferredValues(text, 10000f, 0f);
            float width = Mathf.Min(inner, one.x);
            Vector2 wrapped = toastText.GetPreferredValues(text, width, 0f);
            toastText.rectTransform.sizeDelta = new Vector2(width + 2f, wrapped.y);
            ((RectTransform)toastPatch.transform).sizeDelta = new Vector2(width + 64f, wrapped.y + 30f);
        }

        // The speed as the HUD writes it: the car's forward speed in metres a second, in miles per hour, rounded as ui.js
        // rounds it, with the units smaller than the number.
        string SpeedText(double speed)
        {
            long number = (long)System.Math.Floor(System.Math.Abs(speed) * WackyTown.Driving.CarSpec.Mph + 0.5);
            return number.ToString(CultureInfo.InvariantCulture) + "<size=50%> mph</size>";
        }

        // ui.js updateHud for the joyride: the numbers, the Fuzz and the bust meter. speed is the car's forward speed in metres a second.
        public void Show(JoyHud hud, double speed, Cops cops)
        {
            string combo = hud.Combo > 1.01
                ? " <size=60%><color=#e84a5f>x" + hud.Combo.ToString("F1", CultureInfo.InvariantCulture) + "</color></size>"
                : "";
            SetScoreLines(3);
            scoreText.text = "Score " + ((long)hud.Score).ToString(CultureInfo.InvariantCulture) + combo + "\n" +
                             "Buttons " + hud.Buttons + "/" + hud.Of + "\n" +
                             "Best " + ((long)hud.Best).ToString(CultureInfo.InvariantCulture);
            speedText.text = SpeedText(speed);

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
        internal readonly SwitchPanel Switches;
        bool cockpit;
        public void Cockpit(bool enabled)
        {
            if (enabled == cockpit) return;
            cockpit = enabled;
            var toast=toastPatch.rectTransform;
            toast.anchorMin=toast.anchorMax=new Vector2(.5f,enabled?1:0);
            toast.pivot=toast.anchorMin;
            toast.anchoredPosition=new Vector2(0,enabled?-154:26);
            var anchor = new Vector2(.5f,enabled ? 1 : 0);
            var ability = abilBack.rectTransform;
            var damage = dmgBack.rectTransform;
            ability.anchorMin = ability.anchorMax = damage.anchorMin = damage.anchorMax = anchor;
            ability.anchoredPosition = new Vector2(0,enabled ? -94 : 130);
            damage.anchoredPosition = new Vector2(0,enabled ? -139 : 190);
        }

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

        // ui.js abilityHud: the special's bar, shown for a car that has one. It fills as the special charges, goes green with a star once it
        // is full and ready, and orange while it is going off. The label is the control the player last drove with (Q, or LB on a gamepad;
        // a touch screen has the special's own button) and the special's short name.
        public void Ability(Car car)
        {
            CarAbility a = car != null ? car.Abil : null;
            abilBack.gameObject.SetActive(a != null);
            if (a == null) return;
            bool live = a.Active > 0, ready = !live && a.Charge >= 1;
            double fill = a.Meter;
            abilFill.rectTransform.anchorMax = new Vector2((float)fill, 1f);
            abilFill.color = live ? new Color(1f, 0.541f, 0.239f, 1f)
                : ready ? new Color(0.561f, 0.839f, 0.706f, 1f)
                : new Color(0.949f, 0.757f, 0.306f, 1f);
            string key = DriveInput.SpecialKey();
            abilLabel.text = key.Length > 0 ? key + " · " + ShortName(a.Kind) : ShortName(a.Kind);
            abilReady.gameObject.SetActive(ready);
        }

        // vehicles.js ABILITIES' short names, as the bar shows them.
        public static string ShortName(string kind)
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

        // Shows or hides the HUD (ui.js hud(on)): the panel and everything on it, the map included.
        // The pause button, tapped since the last call. Reading it clears it.
        public bool TakePause()
        {
            bool tapped = pauseTapped;
            pauseTapped = false;
            return tapped;
        }

        // The camera button, tapped since the last call. Reading it clears it.
        public bool TakeCamera()
        {
            bool tapped = cameraTapped;
            cameraTapped = false;
            return tapped;
        }

        // One of style.css's .mini buttons: a round cream felt button with an ink icon, in the row at the top right under the speed (place 0
        // is the right-hand one). A row, not the web's column, keeps them clear of the touch special's pad on a wide phone.
        static void MiniButton(Transform parent, string name, string icon, int place, System.Action onClick)
        {
            UnityEngine.UI.Button button = UiKit.MakeIconButton(parent, name, icon, Vector2.zero, new Vector2(MiniSize, MiniSize), UiKit.Hex("#fff6e0"),
                                                                UiKit.Hex("#2a2d43"), "", 36, onClick, MiniSize * 0.5f);
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-48f - place * (MiniSize + 8f), -170f);
        }

        public void SetShown(bool on)
        {
            root.SetActive(on);
        }

        // ui.js updateHud for a race: the place (a checkpoint race only), the checkpoint, and the time, or the clock's time left, which turns
        // red under ten seconds. A race has no fuzz and no bust meter, as its cops are off.
        public void ShowRace(RaceHud hud, double speed)
        {
            bool clock = hud.Kind == RaceKind.Clock;
            double left = hud.Left ?? 0;
            string time = HudFormat.Time(clock ? left : hud.T);
            if (clock && left < 10) time = "<color=#e84a5f>" + time + "</color>";
            string place = hud.Kind == RaceKind.Race
                ? "Place <color=#e84a5f>" + hud.Pos.ToString(CultureInfo.InvariantCulture) + "</color><size=60%>/" +
                  hud.Of.ToString(CultureInfo.InvariantCulture) + "</size>\n"
                : "";
            string checkpoint = "Checkpoint " + hud.Cp.ToString(CultureInfo.InvariantCulture) + "<size=60%>/" +
                                hud.Cps.ToString(CultureInfo.InvariantCulture) + "</size>";
            // Beat the Clock leads with the time left, which is what the player is racing; a race leads with the place
            scoreText.text = clock ? "Time left " + time + "\n" + checkpoint : place + checkpoint + "\nTime " + time;
            SetScoreLines(place.Length > 0 ? 3 : 2);
            speedText.text = SpeedText(speed);
            fuzzText.text = "";
            bustBack.gameObject.SetActive(false);
            bustFill.gameObject.SetActive(false);
        }

        // ui.js results(r): the race's results on their own screen over the town. The time, what is left on the clock, the best time or a
        // new best, the rows of a checkpoint race (the player's in bold), and the points that go to the garage.
        public void ShowResults(RaceResult result)
        {
            resultsTitle.text = result.Title;
            resultsSub.text = result.Sub;
            resultsTime.text = result.Time.HasValue ? HudFormat.Time(result.Time.Value) : "--";
            var notes = new List<string>();
            if (result.Left.HasValue) notes.Add(HudFormat.Time(result.Left.Value) + " to spare");
            notes.Add(result.IsBest ? "New best time!" : "Best: " + (result.Best.HasValue ? HudFormat.Time(result.Best.Value) : "--:--"));
            resultsNote.text = string.Join("\n", notes);
            for (int k = 0; k < ResultRows; k++)
            {
                string place = "", name = "", time = "";
                if (result.Rows != null && k < result.Rows.Count)
                {
                    RaceRow row = result.Rows[k];
                    place = row.Pos + ".";
                    name = row.Name;
                    time = row.Time.HasValue ? HudFormat.Time(row.Time.Value) : "--";
                    if (row.Me)
                    {
                        place = "<b>" + place + "</b>";
                        name = "<b>" + name + "</b>";
                        time = "<b>" + time + "</b>";
                    }
                }
                resultsPos[k].text = place;
                resultsName[k].text = name;
                resultsRowTime[k].text = time;
            }
            resultsEarned.text = result.Earned > 0
                ? "+" + HudFormat.Points(result.Earned) + " points for upgrades" +
                  (result.Bonus > 0 ? " (with a " + HudFormat.Points(result.Bonus) + " first-win bonus)" : "")
                : "";
            resultsRoot.SetActive(true);
        }

        // The results screen goes, when a race starts again or the joyride does.
        public void HideResults()
        {
            resultsRoot.SetActive(false);
        }

        // Adds the minimap in the corner, over the town's layout and its landmarks.
        public void AddMap(TownLayout layout, IList<TownLandmark> landmarks)
        {
            map = new MinimapView(hudTop, layout, landmarks);
        }

        // The map is on for the town and for a stunt race (with its own picture, from SetMapBase), and off where no race or town is shown.
        public void SetMapShown(bool on)
        {
            if (map != null) map.SetShown(on);
        }

        // minimap.js's setBase: the minimap draws another picture (a stunt track's) with its own offsets, until UseTownMap puts the town's back.
        public void SetMapBase(MinimapPicture picture)
        {
            if (map != null) map.SetBase(picture);
        }

        public void UseTownMap()
        {
            if (map != null) map.UseTown();
        }

        // minimap.js draw: the car's picture and its marks (the golden buttons not found, and the cops), as main.js passes them.
        public void Map(Car car, List<MapMark> marks, double time)
        {
            if (map == null) return;
            mapMarks.Clear();
            foreach (MapMark m in marks)
            {
                mapMarks.Add(new MinimapMark { X = m.X, Z = m.Z, Kind = m.Kind, Colour = m.Colour });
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
                if (toastLeft <= 0)
                {
                    toastText.text = "";
                    toastPatch.gameObject.SetActive(false);
                }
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

        // The score patch fits the mode's lines: three for the joyride and a race, two for Beat the Clock. Its width stays as it is.
        void SetScoreLines(int lines)
        {
            float height = lines >= 3 ? ScoreLinesHeight : ScoreTwoLinesHeight;
            RectTransform rect = (RectTransform)scorePatch.transform;
            if (Mathf.Abs(rect.sizeDelta.y - height) > 0.5f) rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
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
        // White text over the town has the body font with a thin outline and shadow; text on the results' cream card is ink, in the plain
        // body font.
        TMPro.TextMeshProUGUI MakeText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
                                       int fontSize, TMPro.TextAlignmentOptions alignment)
        {
            return UiKit.UseOutlinedBody(MakeText(parent, name, anchor, pivot, position, size, fontSize, alignment, Color.white));
        }

        TMPro.TextMeshProUGUI MakeText(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
                                       int fontSize, TMPro.TextAlignmentOptions alignment, Color colour)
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
            text.color = colour;
            text.richText = true;
            text.raycastTarget = false;
            text.text = "";
            if (UiKit.BodyFont != null) text.font = UiKit.BodyFont;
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
