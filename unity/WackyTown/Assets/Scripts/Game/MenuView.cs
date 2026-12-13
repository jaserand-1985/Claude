using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // The front end's screens (index.html's title, course list, garage and pause menu), built in code on a canvas of their own. This class
    // shows what FrontEnd gives it and passes the buttons' clicks back; FrontEnd decides what they do. The results screen's buttons are on
    // the joyride HUD's results panel (JoyrideHud).
    public sealed class MenuView
    {
        // what a garage screen shows: the car's name, blurb and special, its meters, its colours and its upgrades
        public sealed class GarageScreen
        {
            public string CarName, Blurb, Special, CarIndex, Bank, Colour;
            public bool UpgradesTab;
            public GarageStat[] Stats;
            public string[] Colours;
            public UpgradeLine[] Upgrades;
        }

        // one upgrade's line in the garage: its name, what it does now and next, its level, and its buy button
        public sealed class UpgradeLine
        {
            public string Id, Name, What, Button;
            public int Level;
            public bool CanBuy;
        }

        const float CardHeight = 200f; // a course's card in the list: its name, its blurb (up to three lines) and its meta line
        const int MeterSlots = 4;      // speed, pickup, handling and heft
        const int UpgradeRows = 4;     // engine, acceleration, handling and special
        const int Swatches = 5;        // the most colours a car has
        const int Pips = 5;            // the levels of an upgrade (garage.js MAX_LVL)
        const float MeterWidth = 560f;

        readonly Color cream = new Color(1f, 0.965f, 0.878f, 0.97f);
        readonly Color paper = new Color(1f, 1f, 0.97f, 0.96f);
        readonly Color ink = new Color(0.165f, 0.176f, 0.263f, 1f);
        readonly Color white = new Color(1f, 1f, 1f, 1f);

        public Action<string> OnMode;        // "joyride", "race" or "clock", from the title
        public Action<int> OnCourse;         // a course picked from the list, by its place in the list as shown
        public Action<bool> OnCourseTab;     // the course list's tab: true for the Stunt Park, false for the town
        public Action OnBack;                // Back, on the course list or in the garage
        public Action OnLaunch;              // Let's go!
        public Action<int> OnCar;            // -1 or 1: the car before or after
        public Action<string> OnColour;      // a colour swatch
        public Action<string> OnBuy;         // an upgrade's button, by its id
        public Action<bool> OnTab;           // true: the upgrades tab; false: the car tab
        public Action OnResume, OnRestart, OnUnstick, OnQuit;

        readonly GameObject root;
        readonly GameObject title, courses, garage, pause;

        // the course list: a tab for the town's courses and one for the Stunt Park's, and the tab's cards in a list that scrolls
        readonly TMPro.TextMeshProUGUI coursesHeading;
        readonly Button townTabButton, stuntTabButton;
        readonly RectTransform cardsContent;
        readonly ScrollRect cardsScroll;
        readonly List<Button> cardButtons = new List<Button>();
        readonly List<TMPro.TextMeshProUGUI> cardTexts = new List<TMPro.TextMeshProUGUI>();

        // the garage
        readonly TMPro.TextMeshProUGUI carName, carBlurb, carSpecial, bankText;
        readonly GameObject carTab, upgradesTab;
        readonly Button carTabButton, upgradesTabButton;
        readonly TMPro.TextMeshProUGUI[] meterLabel = new TMPro.TextMeshProUGUI[MeterSlots], meterValue = new TMPro.TextMeshProUGUI[MeterSlots];
        readonly RectTransform[] meterFill = new RectTransform[MeterSlots];
        readonly Button[] swatchButtons = new Button[Swatches];
        readonly Image[] swatchPlates = new Image[Swatches];
        readonly string[] swatchColours = new string[Swatches];
        readonly TMPro.TextMeshProUGUI[] upgradeName = new TMPro.TextMeshProUGUI[UpgradeRows], upgradeWhat = new TMPro.TextMeshProUGUI[UpgradeRows];
        readonly Image[,] upgradePips = new Image[UpgradeRows, Pips];
        readonly Button[] upgradeButtons = new Button[UpgradeRows];
        readonly TMPro.TextMeshProUGUI[] upgradeButtonText = new TMPro.TextMeshProUGUI[UpgradeRows];
        readonly string[] upgradeIds = new string[UpgradeRows];
        readonly TMPro.TextMeshProUGUI carIndexText;

        public MenuView()
        {
            root = UiKit.MakeCanvas("Menus", 10, true);
            Transform top = root.transform;

            // ---- the title: the logo, three buttons and a line of fun at the foot
            title = UiKit.MakeGroup(top, "Title");
            UiKit.MakeText(title.transform, "Logo", new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(1400f, 170f), 150,
                           TMPro.TextAlignmentOptions.Center, UiKit.Hex("#e84a5f"));
            UiKit.MakeText(title.transform, "Logo second line", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1400f, 170f), 150,
                           TMPro.TextAlignmentOptions.Center, UiKit.Hex("#f2c14e")).text = "Rampage";
            UiKit.MakeText(title.transform, "Tagline", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1200f, 60f), 44,
                           TMPro.TextAlignmentOptions.Center, white).text = "Welcome to Fluffington!";
            TitleButton(title.transform, "Joyride", "joyride", 0f, -60f, "#e84a5f", white, "Free roam, chaos and golden buttons");
            TitleButton(title.transform, "Checkpoint Race", "race", 0f, -200f, "#3d7fd9", white, "You against three rivals");
            TitleButton(title.transform, "Beat the Clock", "clock", 0f, -340f, "#f2c14e", ink, "Every checkpoint before time runs out");
            UiKit.MakeText(title.transform, "Foot", new Vector2(0.5f, 0.5f), new Vector2(0f, -470f), new Vector2(1400f, 60f), 34,
                           TMPro.TextAlignmentOptions.Center, white).text = "No townsfolk are harmed: everyone in Fluffington is stuffed with cotton.";

            // ---- the course list (checkpoint race or beat the clock): the town's courses or the Stunt Park's, on two tabs
            courses = UiKit.MakeGroup(top, "Courses");
            UiKit.MakePanel(courses.transform, "Courses panel", cream, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 1000f));
            coursesHeading = UiKit.MakeText(courses.transform, "Courses heading", new Vector2(0.5f, 0.5f), new Vector2(0f, 400f),
                                            new Vector2(1000f, 100f), 80, TMPro.TextAlignmentOptions.Center, ink);
            townTabButton = UiKit.MakeButton(courses.transform, "Tab town", new Vector2(-200f, 300f), new Vector2(340f, 70f), paper, ink, "Town", 40,
                                             () => { if (OnCourseTab != null) OnCourseTab(false); });
            stuntTabButton = UiKit.MakeButton(courses.transform, "Tab stunt park", new Vector2(200f, 300f), new Vector2(340f, 70f), paper, ink,
                                              "Stunt Park", 40, () => { if (OnCourseTab != null) OnCourseTab(true); });
            cardsScroll = UiKit.MakeScroll(courses.transform, "Course list", new Vector2(0f, -60f), new Vector2(1000f, 630f), out cardsContent);
            UiKit.MakeButton(courses.transform, "Courses back", new Vector2(-260f, -440f), new Vector2(300f, 100f), cream, ink, "Back", 48, Back);

            // ---- the garage: the car's page and the upgrades' page, with the car's colours and the buttons to go
            garage = UiKit.MakeGroup(top, "Garage");
            Transform panel = UiKit.MakePanel(garage.transform, "Garage panel", cream, new Vector2(0.5f, 0.5f), Vector2.zero,
                                              new Vector2(1100f, 980f)).transform;
            carName = UiKit.MakeText(panel, "Car name", new Vector2(0.5f, 0.5f), new Vector2(0f, 400f), new Vector2(1000f, 100f), 88,
                                     TMPro.TextAlignmentOptions.Center, ink);
            carTabButton = UiKit.MakeButton(panel, "Tab car", new Vector2(-170f, 300f), new Vector2(300f, 70f), paper, ink, "Car", 40,
                                            () => { if (OnTab != null) OnTab(false); });
            upgradesTabButton = UiKit.MakeButton(panel, "Tab upgrades", new Vector2(170f, 300f), new Vector2(300f, 70f), paper, ink, "Upgrades", 40,
                                                 () => { if (OnTab != null) OnTab(true); });

            // the car tab
            carTab = UiKit.MakeGroup(panel, "Car tab");
            carBlurb = UiKit.MakeText(carTab.transform, "Blurb", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(960f, 110f), 34,
                                      TMPro.TextAlignmentOptions.Center, ink);
            carSpecial = UiKit.MakeText(carTab.transform, "Special", new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(960f, 150f), 30,
                                        TMPro.TextAlignmentOptions.Center, ink);
            for (int m = 0; m < MeterSlots; m++)
            {
                float y = -60f - 70f * m;
                meterLabel[m] = UiKit.MakeText(carTab.transform, "Meter label " + (m + 1), new Vector2(0.5f, 0.5f), new Vector2(-400f, y),
                                               new Vector2(300f, 50f), 36, TMPro.TextAlignmentOptions.Left, ink);
                meterValue[m] = UiKit.MakeText(carTab.transform, "Meter value " + (m + 1), new Vector2(0.5f, 0.5f), new Vector2(-100f, y),
                                               new Vector2(200f, 50f), 30, TMPro.TextAlignmentOptions.Right, ink);
                UiKit.MakePanel(carTab.transform, "Meter back " + (m + 1), UiKit.Hex("#2a2d43"), new Vector2(0.5f, 0.5f), new Vector2(120f, y),
                                new Vector2(MeterWidth, 26f));
                Image fill = UiKit.MakePanel(carTab.transform, "Meter fill " + (m + 1), UiKit.Hex("#90be6d"), new Vector2(0.5f, 0.5f),
                                             new Vector2(120f - MeterWidth / 2f, y), new Vector2(MeterWidth, 26f));
                meterFill[m] = (RectTransform)fill.transform;
                meterFill[m].pivot = new Vector2(0f, 0.5f);
            }
            for (int k = 0; k < Swatches; k++)
            {
                int slot = k;
                swatchButtons[k] = UiKit.MakeButton(carTab.transform, "Colour " + (k + 1), new Vector2(-320f + 160f * k, -360f), new Vector2(110f, 110f),
                                                    white, ink, "", 10, () => { if (OnColour != null && swatchColours[slot] != null) OnColour(swatchColours[slot]); });
                swatchPlates[k] = swatchButtons[k].GetComponent<Image>();
                swatchButtons[k].gameObject.SetActive(false);
            }

            // the upgrades tab
            upgradesTab = UiKit.MakeGroup(panel, "Upgrades tab");
            bankText = UiKit.MakeText(upgradesTab.transform, "Bank", new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(960f, 70f), 48,
                                      TMPro.TextAlignmentOptions.Center, ink);
            for (int u = 0; u < UpgradeRows; u++)
            {
                int row = u;
                float y = 120f - 130f * u;
                upgradeName[u] = UiKit.MakeText(upgradesTab.transform, "Upgrade name " + (u + 1), new Vector2(0.5f, 0.5f), new Vector2(-400f, y + 25f),
                                                new Vector2(520f, 60f), 46, TMPro.TextAlignmentOptions.Left, ink);
                upgradeWhat[u] = UiKit.MakeText(upgradesTab.transform, "Upgrade what " + (u + 1), new Vector2(0.5f, 0.5f), new Vector2(-400f, y - 25f),
                                                new Vector2(560f, 60f), 30, TMPro.TextAlignmentOptions.Left, ink);
                for (int p = 0; p < Pips; p++)
                {
                    upgradePips[u, p] = UiKit.MakePanel(upgradesTab.transform, "Upgrade pip " + (u + 1) + "." + (p + 1), UiKit.Hex("#2a2d43"),
                                                        new Vector2(0.5f, 0.5f), new Vector2(70f + 40f * p, y + 25f), new Vector2(28f, 28f));
                }
                upgradeButtons[u] = UiKit.MakeButton(upgradesTab.transform, "Buy " + (u + 1), new Vector2(340f, y), new Vector2(300f, 90f), paper, ink, "", 36,
                                                     () => { if (OnBuy != null && upgradeIds[row] != null) OnBuy(upgradeIds[row]); });
                upgradeButtonText[u] = upgradeButtons[u].GetComponentInChildren<TMPro.TextMeshProUGUI>();
            }
            carIndexText = UiKit.MakeText(panel, "Car index", new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(300f, 80f), 44,
                                          TMPro.TextAlignmentOptions.Center, ink);
            UiKit.MakeButton(panel, "Previous car", new Vector2(-300f, -420f), new Vector2(120f, 100f), paper, ink, "<", 56, () => { if (OnCar != null) OnCar(-1); });
            UiKit.MakeButton(panel, "Next car", new Vector2(300f, -420f), new Vector2(120f, 100f), paper, ink, ">", 56, () => { if (OnCar != null) OnCar(1); });
            UiKit.MakeButton(garage.transform, "Garage back", new Vector2(-260f, -600f), new Vector2(300f, 110f), cream, ink, "Back", 48, Back);
            UiKit.MakeButton(garage.transform, "Let's go", new Vector2(260f, -600f), new Vector2(380f, 110f), UiKit.Hex("#e84a5f"), white, "Let's go!", 56,
                             () => { if (OnLaunch != null) OnLaunch(); });

            // ---- the pause menu over the game
            pause = UiKit.MakeGroup(top, "Pause");
            UiKit.MakePanel(pause.transform, "Pause shade", new Color(0.05f, 0.05f, 0.1f, 0.45f), new Vector2(0.5f, 0.5f), Vector2.zero,
                            new Vector2(4000f, 3000f));
            Transform pausePanel = UiKit.MakePanel(pause.transform, "Pause panel", cream, new Vector2(0.5f, 0.5f), Vector2.zero,
                                                   new Vector2(760f, 700f)).transform;
            UiKit.MakeText(pausePanel, "Paused heading", new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(700f, 100f), 80,
                           TMPro.TextAlignmentOptions.Center, ink).text = "Paused";
            UiKit.MakeButton(pausePanel, "Keep driving", new Vector2(0f, 120f), new Vector2(560f, 100f), UiKit.Hex("#e84a5f"), white, "Keep driving", 48,
                             () => { if (OnResume != null) OnResume(); });
            UiKit.MakeButton(pausePanel, "Unstick my car", new Vector2(0f, 0f), new Vector2(560f, 100f), paper, ink, "Unstick my car", 48,
                             () => { if (OnUnstick != null) OnUnstick(); });
            UiKit.MakeButton(pausePanel, "Start over", new Vector2(0f, -120f), new Vector2(560f, 100f), paper, ink, "Start over", 48,
                             () => { if (OnRestart != null) OnRestart(); });
            UiKit.MakeButton(pausePanel, "Quit to menu", new Vector2(0f, -240f), new Vector2(560f, 100f), paper, ink, "Quit to menu", 48,
                             () => { if (OnQuit != null) OnQuit(); });

            HideAll();
        }

        // ---- showing the screens

        public void ShowTitle()
        {
            HideAll();
            root.SetActive(true);
            title.SetActive(true);
        }

        // The course list: the heading (the race or the clock), and a card for each course, with its text (rich text) and its place in the list.
        // The course list: the heading, the tab that is on, and one card for each line, made as the list grows. A card's click is OnCourse with
        // its place in the list.
        public void ShowCourses(string heading, bool stuntTab, IList<string> cardLines)
        {
            HideAll();
            root.SetActive(true);
            courses.SetActive(true);
            coursesHeading.text = heading;
            SetTab(townTabButton, !stuntTab);
            SetTab(stuntTabButton, stuntTab);
            while (cardButtons.Count < cardLines.Count) MakeCard(cardButtons.Count);
            for (int k = 0; k < cardButtons.Count; k++)
            {
                bool shown = k < cardLines.Count;
                cardButtons[k].gameObject.SetActive(shown);
                if (shown) cardTexts[k].text = cardLines[k];
            }
            cardsScroll.verticalNormalizedPosition = 1f; // the list starts at its top
        }

        // The tab that is on is ink with cream lettering; the other is paper with ink lettering.
        void SetTab(Button tab, bool on)
        {
            tab.targetGraphic.color = on ? ink : paper;
            tab.GetComponentInChildren<TMPro.TextMeshProUGUI>().color = on ? cream : ink;
        }

        // One card of the list: a paper plate with its text (set by ShowCourses), which is clicked to pick its course.
        void MakeCard(int index)
        {
            int slot = index;
            Button card = UiKit.MakeButton(cardsContent, "Course " + (index + 1), Vector2.zero, new Vector2(960f, CardHeight), paper, ink, "", 40,
                                           () => { if (OnCourse != null) OnCourse(slot); });
            var sizing = card.gameObject.AddComponent<LayoutElement>();
            sizing.minHeight = CardHeight;
            sizing.preferredHeight = CardHeight;
            cardButtons.Add(card);
            cardTexts.Add(card.GetComponentInChildren<TMPro.TextMeshProUGUI>());
        }

        public void ShowGarage(GarageScreen screen)
        {
            HideAll();
            root.SetActive(true);
            garage.SetActive(true);
            carName.text = screen.CarName;
            carBlurb.text = screen.Blurb;
            carSpecial.text = screen.Special;
            carIndexText.text = screen.CarIndex;
            bankText.text = screen.Bank;
            carTab.SetActive(!screen.UpgradesTab);
            upgradesTab.SetActive(screen.UpgradesTab);
            carTabButton.GetComponent<Image>().color = screen.UpgradesTab ? paper : UiKit.Hex("#e84a5f");
            upgradesTabButton.GetComponent<Image>().color = screen.UpgradesTab ? UiKit.Hex("#e84a5f") : paper;
            for (int m = 0; m < MeterSlots; m++)
            {
                GarageStat stat = screen.Stats[m];
                meterLabel[m].text = stat.Label;
                meterValue[m].text = stat.Value;
                float fraction = (float)Math.Max(0.12, Math.Min(1.0, stat.Fraction));
                meterFill[m].sizeDelta = new Vector2(MeterWidth * fraction, 26f);
            }
            for (int k = 0; k < Swatches; k++)
            {
                bool shown = k < screen.Colours.Length;
                swatchColours[k] = shown ? screen.Colours[k] : null;
                swatchButtons[k].gameObject.SetActive(shown);
                if (!shown) continue;
                swatchPlates[k].color = UiKit.Hex(screen.Colours[k]);
                bool chosen = string.Equals(screen.Colours[k], screen.Colour, StringComparison.OrdinalIgnoreCase);
                swatchButtons[k].transform.localScale = chosen ? new Vector3(1.12f, 1.12f, 1f) : Vector3.one;
            }
            for (int u = 0; u < UpgradeRows; u++)
            {
                UpgradeLine line = screen.Upgrades[u];
                upgradeIds[u] = line.Id;
                upgradeName[u].text = line.Name;
                upgradeWhat[u].text = line.What;
                for (int p = 0; p < Pips; p++)
                {
                    upgradePips[u, p].color = p < line.Level ? UiKit.Hex("#f2c14e") : UiKit.Hex("#2a2d43");
                }
                upgradeButtonText[u].text = line.Button;
                upgradeButtons[u].interactable = line.CanBuy;
            }
        }

        public void ShowPause()
        {
            HideAll();
            root.SetActive(true);
            pause.SetActive(true);
        }

        public void HideAll()
        {
            title.SetActive(false);
            courses.SetActive(false);
            garage.SetActive(false);
            pause.SetActive(false);
            root.SetActive(false);
        }

        // ---- building helpers

        void TitleButton(Transform parent, string name, string mode, float x, float y, string colour, Color labelColour, string blurb)
        {
            UiKit.MakeButton(parent, name, new Vector2(x, y), new Vector2(820f, 120f), UiKit.Hex(colour), labelColour,
                             name + "\n<size=60%>" + blurb + "</size>", 56, () => { if (OnMode != null) OnMode(mode); });
        }

        void Back()
        {
            if (OnBack != null) OnBack();
        }
    }
}
