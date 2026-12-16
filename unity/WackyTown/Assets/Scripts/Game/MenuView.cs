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

        // one setting's row on the settings screen: its key and label, its choices (their values, and the words on their buttons), and the
        // value that is on
        public sealed class SettingLine
        {
            public string Key, Label, Current;
            public string[] Choices, Names;
        }

        const float CardHeight = 206f; // a course's card in the list: its name, its blurb (up to three lines) and its meta line
        const int MeterSlots = 4;      // speed, pickup, handling and heft
        const int UpgradeRows = 4;     // engine, acceleration, handling and special
        const int Swatches = 5;        // the most colours a car has
        const int Pips = 5;            // the levels of an upgrade (garage.js MAX_LVL)
        const float MeterWidth = 720f;
        const float MeterHeight = 22f;
        const float SwatchSize = 92f, SwatchStep = 116f;
        const int SettingRows = 6;        // graphics, steering, time of day, sound, music and speed in
        const int SettingOptions = 4;     // the most choices a setting has
        const float SettingsLeft = -150f; // where a setting's buttons start, from the centre of the panel
        const float GarageLeft = -480f;   // the middle of the garage's left column, where the car stands (FrontEnd's camera puts it there)
        public const float GarageCarX = GarageLeft;

        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        static readonly Vector2 BottomRight = new Vector2(1f, 0f);
        static readonly Vector2 BottomMiddle = new Vector2(0.5f, 0f);

        readonly Color cream = new Color(1f, 0.965f, 0.878f, 0.97f);
        readonly Color paper = new Color(1f, 1f, 0.97f, 0.96f);
        readonly Color ink = new Color(0.165f, 0.176f, 0.263f, 1f);
        readonly Color white = new Color(1f, 1f, 1f, 1f);
        readonly Color stitches = new Color(0.165f, 0.176f, 0.263f, 0.35f);   // ink stitches on the cream cards
        readonly Color red = UiKit.Hex("#e84a5f");
        readonly Color blue = UiKit.Hex("#3d7fd9");
        readonly Color yellow = UiKit.Hex("#f2c14e");
        readonly Color teal = UiKit.Hex("#2a9d8f");
        readonly Color green = UiKit.Hex("#90be6d");
        readonly Color spent = UiKit.Hex("#d8d3c4");                          // a button that cannot be pressed
        readonly Color track = new Color(0.165f, 0.176f, 0.263f, 0.12f);      // the groove under tabs and meters
        readonly Color shade = new Color(0.05f, 0.05f, 0.1f, 0.5f);           // over the game, behind a menu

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
        public Action OnGraphicsPage;
        public bool Advanced;
        readonly TMPro.TextMeshProUGUI pageTitle, pageToggle, pageNote, counter;
        float fpsElapsed;
        int fpsFrames;
        public void CountFrame(float dt)
        {
            if(counter.gameObject.activeSelf!=ScenicGraphics.Counter) counter.gameObject.SetActive(ScenicGraphics.Counter);
            if(!ScenicGraphics.Counter) return;
            fpsFrames++;
            fpsElapsed+=dt;
            if(fpsElapsed<.5f) return;
            counter.text=Mathf.RoundToInt(fpsFrames/fpsElapsed)+" FPS";
            fpsElapsed=0;
            fpsFrames=0;
        }
        public Action OnSettings;                // Settings, from the title or from the pause menu
        public Action<string, string> OnSetting; // a choice picked on the settings: the setting's key, then the choice

        readonly GameObject root;
        readonly GameObject title, courses, garage, pause, settings;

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
        readonly Image[] swatchRings = new Image[Swatches];
        readonly string[] swatchColours = new string[Swatches];
        readonly TMPro.TextMeshProUGUI[] upgradeName = new TMPro.TextMeshProUGUI[UpgradeRows], upgradeWhat = new TMPro.TextMeshProUGUI[UpgradeRows];
        readonly Image[,] upgradePips = new Image[UpgradeRows, Pips];
        readonly Button[] upgradeButtons = new Button[UpgradeRows];
        readonly TMPro.TextMeshProUGUI[] upgradeButtonText = new TMPro.TextMeshProUGUI[UpgradeRows];
        readonly string[] upgradeIds = new string[UpgradeRows];
        readonly TMPro.TextMeshProUGUI carIndexText;

        // the settings screen: each row's label, its buttons, their plates and words, and the key and choices each row is for
        readonly TMPro.TextMeshProUGUI[] settingLabel = new TMPro.TextMeshProUGUI[SettingRows];
        readonly Image[] settingRows = new Image[SettingRows];
        readonly Button[,] settingButtons = new Button[SettingRows, SettingOptions];
        readonly Image[,] settingPlates = new Image[SettingRows, SettingOptions];
        readonly TMPro.TextMeshProUGUI[,] settingTexts = new TMPro.TextMeshProUGUI[SettingRows, SettingOptions];
        readonly string[] settingKeys = new string[SettingRows];
        readonly string[][] settingChoices = new string[SettingRows][];

        // The screens are laid out on the 1920 by 1080 reference screen, which the canvas always shows whole (a wider or taller screen
        // adds room round it). Each screen's buttons and cards sit in the screen's safe area; its shades fill the whole screen. Positions
        // are from the middle unless a corner is named.
        public MenuView()
        {
            root = UiKit.MakeCanvas("Menus", 10, true, true);
            Transform top = root.transform;

            // ---- the title: the logo, a card for each way to play, and Settings (and Quit, on a computer) along the foot
            title = UiKit.MakeGroup(top, "Title");
            UiKit.MakeFade(title.transform, "Title shade below", true, 500f, new Color(ink.r, ink.g, ink.b, 0.4f));
            UiKit.MakeFade(title.transform, "Title shade above", false, 280f, new Color(ink.r, ink.g, ink.b, 0.18f));
            Transform titleSafe = UiKit.MakeSafeGroup(title.transform, "Title safe area").transform;

            RectTransform logo = UiKit.MakeHolder(titleSafe, "Logo", Middle, Middle, new Vector2(0f, 265f), new Vector2(1400f, 300f));
            UiKit.Headline(UiKit.MakeText(logo, "Logo first line", Middle, new Vector2(0f, 65f), new Vector2(1400f, 170f), 150,
                                          TMPro.TextAlignmentOptions.Center, red)).text = "Wacky Town";
            UiKit.Headline(UiKit.MakeText(logo, "Logo second line", Middle, new Vector2(0f, -65f), new Vector2(1400f, 170f), 150,
                                          TMPro.TextAlignmentOptions.Center, yellow)).text = "Rampage";
            UiKit.Motion(logo.gameObject, new Vector2(0f, 320f), 0f, 0.75f, 0.7f).Idle(5f, 1.2f, 0.22f);

            // the tagline, on a cream patch sewn on a little crooked
            RectTransform patch = UiKit.MakeHolder(titleSafe, "Tagline patch", Middle, Middle, new Vector2(0f, 92f), new Vector2(640f, 84f));
            patch.localRotation = Quaternion.Euler(0f, 0f, -2f);
            UiKit.MakeCard(patch, "Tagline plate", cream, Middle, Vector2.zero, new Vector2(640f, 84f), stitches, 26f, 9f);
            UiKit.MakeText(patch, "Tagline", Middle, Vector2.zero, new Vector2(600f, 64f), 42, TMPro.TextAlignmentOptions.Center, ink).text =
                "Welcome to Fluffington!";
            UiKit.Motion(patch.gameObject, new Vector2(0f, -30f), 0.35f, 0.45f, 0.5f);

            ModeCard(titleSafe, 0, "Joyride", "joyride", "star", red, white, "Free roam, chaos and golden buttons");
            ModeCard(titleSafe, 1, "Checkpoint Race", "race", "flag", blue, white, "You against three rivals");
            ModeCard(titleSafe, 2, "Beat the Clock", "clock", "clock", yellow, ink, "Every checkpoint before time runs out");

            RectTransform settingsCorner = UiKit.MakeHolder(titleSafe, "Settings corner", BottomRight, BottomRight, new Vector2(-40f, 40f),
                                                            new Vector2(280f, 88f));
            UiKit.MakeIconButton(settingsCorner, "Settings", "gear", Vector2.zero, new Vector2(280f, 88f), teal, white, "Settings", 40,
                                 () => { if (OnSettings != null) OnSettings(); }, 44f);
            UiKit.Motion(settingsCorner.gameObject, new Vector2(0f, -140f), 0.55f, 0.45f);
#if UNITY_STANDALONE
            // a computer's game quits from its title; a phone's is closed by the phone
            RectTransform quitCorner = UiKit.MakeHolder(titleSafe, "Quit corner", BottomLeft, BottomLeft, new Vector2(40f, 40f), new Vector2(220f, 88f));
            UiKit.MakeIconButton(quitCorner, "Quit", "cross", Vector2.zero, new Vector2(220f, 88f), cream, ink, "Quit", 40, Application.Quit, 44f);
            UiKit.Motion(quitCorner.gameObject, new Vector2(0f, -140f), 0.6f, 0.45f);
#endif
            var footPlate=UiKit.MakePanel(titleSafe,"Title footnote",new Color(.09f,.08f,.16f,.74f),
                                             BottomMiddle,new Vector2(0f,76f),new Vector2(956f,56f));
            UiKit.Round(footPlate,28f);
            TMPro.TextMeshProUGUI foot = UiKit.MakeText(footPlate.transform, "Foot", Middle, Vector2.zero, new Vector2(918f, 44f), 25,
                                                        TMPro.TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.85f));
            foot.text = "No townsfolk are harmed: everyone in Fluffington is stuffed with cotton.";
            UiKit.Motion(footPlate.gameObject, Vector2.zero, 0.8f, 0.6f);

            // ---- the course list (checkpoint race or beat the clock): the town's courses or the Stunt Park's, on two tabs
            courses = UiKit.MakeGroup(top, "Courses");
            UiKit.MakePanel(courses.transform, "Courses shade", new Color(shade.r, shade.g, shade.b, 0.3f), Middle, Vector2.zero, new Vector2(8000f, 6000f));
            Transform coursesSafe = UiKit.MakeSafeGroup(courses.transform, "Courses safe area").transform;
            RectTransform coursesHolder = UiKit.MakeHolder(coursesSafe, "Courses holder", Middle, Middle, Vector2.zero, new Vector2(1100f, 960f));
            Transform coursesPanel = UiKit.MakeCard(coursesHolder, "Courses panel", cream, Middle, Vector2.zero, new Vector2(1100f, 960f), stitches).transform;
            UiKit.Motion(coursesHolder.gameObject, new Vector2(0f, -70f), 0f, 0.45f, 0.94f);
            coursesHeading = UiKit.Headline(UiKit.MakeText(coursesPanel, "Courses heading", Middle, new Vector2(0f, 385f), new Vector2(1000f, 100f), 80,
                                                           TMPro.TextAlignmentOptions.Center, red));
            Groove(coursesPanel, "Course tabs", new Vector2(0f, 290f), new Vector2(728f, 92f));
            townTabButton = UiKit.MakeButton(coursesPanel, "Tab town", new Vector2(-178f, 290f), new Vector2(350f, 72f), paper, ink, "Town", 38,
                                             () => { if (OnCourseTab != null) OnCourseTab(false); }, 36f);
            stuntTabButton = UiKit.MakeButton(coursesPanel, "Tab stunt park", new Vector2(178f, 290f), new Vector2(350f, 72f), paper, ink,
                                              "Stunt Park", 38, () => { if (OnCourseTab != null) OnCourseTab(true); }, 36f);
            cardsScroll = UiKit.MakeScroll(coursesPanel, "Course list", new Vector2(0f, -105f), new Vector2(1000f, 680f), out cardsContent);
            // the list's foot fades into the card, so a card cut off there reads as more to scroll to
            Image listFoot = UiKit.MakePanel(coursesPanel, "Course list foot", cream, Middle, new Vector2(0f, -105f - 340f + 35f), new Vector2(1000f, 70f));
            listFoot.sprite = UiKit.FadeSprite;
            cardsContent.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(30, 30, 12, 70); // room for a card to grow on hover; the last can scroll clear of the fade
            BackCorner(coursesSafe, "Courses back");

            // ---- the garage, in two columns: the car on the left (FrontEnd's camera puts it there), with its name, the arrows to change it,
            // its number and its colours; and on the right a card with the car's page and the upgrades' page. Let's go is in the corner.
            garage = UiKit.MakeGroup(top, "Garage");
            Transform garageSafe = UiKit.MakeSafeGroup(garage.transform, "Garage safe area").transform;

            RectTransform nameHolder = UiKit.MakeHolder(garageSafe, "Car name holder", Middle, Middle, new Vector2(GarageLeft, 405f), new Vector2(860f, 130f));
            carName = UiKit.Headline(UiKit.MakeText(nameHolder, "Car name", Middle, Vector2.zero, new Vector2(860f, 130f), 100,
                                                    TMPro.TextAlignmentOptions.Center, red));
            // the car's number (1 / 4) on a small dark pill just under its name, where it reads with the name and stays clear of the car
            Image indexPill = UiKit.MakePanel(nameHolder, "Car index pill", new Color(ink.r, ink.g, ink.b, 0.62f), Middle, new Vector2(0f, -98f),
                                              new Vector2(150f, 56f));
            UiKit.Round(indexPill, 28f);
            carIndexText = UiKit.UseDisplayFont(UiKit.MakeText(indexPill.transform, "Car index", Middle, new Vector2(0f, 2f), new Vector2(140f, 52f), 36,
                                                               TMPro.TextAlignmentOptions.Center, cream));
            UiKit.Motion(nameHolder.gameObject, new Vector2(-240f, 0f), 0.05f, 0.5f);

            RectTransform arrows = UiKit.MakeHolder(garageSafe, "Car arrows", Middle, Middle, new Vector2(GarageLeft, -20f), new Vector2(880f, 120f));
            UiKit.MakeIconButton(arrows, "Previous car", "left", new Vector2(-380f, 0f), new Vector2(110f, 110f), paper, ink, "", 10,
                                 () => { if (OnCar != null) OnCar(-1); }, 55f);
            UiKit.MakeIconButton(arrows, "Next car", "right", new Vector2(380f, 0f), new Vector2(110f, 110f), paper, ink, "", 10,
                                 () => { if (OnCar != null) OnCar(1); }, 55f);
            UiKit.Motion(arrows.gameObject, Vector2.zero, 0.25f, 0.4f, 0.85f);

            // the colours, low in the column, under the car (the garage's camera keeps the car above them)
            RectTransform colours = UiKit.MakeHolder(garageSafe, "Car colours", Middle, Middle, new Vector2(GarageLeft, -280f), new Vector2(700f, 200f));
            for (int k = 0; k < Swatches; k++)
            {
                int slot = k;
                // the ring shows behind the chosen colour
                swatchRings[k] = UiKit.MakePanel(colours, "Colour ring " + (k + 1), white, Middle, new Vector2(0f, -45f),
                                                 new Vector2(SwatchSize + 18f, SwatchSize + 18f));
                UiKit.Round(swatchRings[k], (SwatchSize + 18f) * 0.5f);
                swatchButtons[k] = UiKit.MakeButton(colours, "Colour " + (k + 1), new Vector2(0f, -45f), new Vector2(SwatchSize, SwatchSize),
                                                    white, ink, "", 10, () => { if (OnColour != null && swatchColours[slot] != null) OnColour(swatchColours[slot]); },
                                                    SwatchSize * 0.5f);
                swatchPlates[k] = swatchButtons[k].GetComponent<Image>();
                swatchButtons[k].gameObject.SetActive(false);
                swatchRings[k].gameObject.SetActive(false);
            }
            UiKit.Motion(colours.gameObject, new Vector2(0f, -140f), 0.18f, 0.5f);

            RectTransform sheetHolder = UiKit.MakeHolder(garageSafe, "Garage card holder", Middle, Middle, new Vector2(450f, 60f), new Vector2(800f, 800f));
            Transform panel = UiKit.MakeCard(sheetHolder, "Garage panel", cream, Middle, Vector2.zero, new Vector2(800f, 800f), stitches).transform;
            UiKit.Motion(sheetHolder.gameObject, new Vector2(300f, 0f), 0.08f, 0.55f);
            Groove(panel, "Garage tabs", new Vector2(0f, 325f), new Vector2(728f, 92f));
            carTabButton = UiKit.MakeButton(panel, "Tab car", new Vector2(-178f, 325f), new Vector2(350f, 72f), paper, ink, "Car", 38,
                                            () => { if (OnTab != null) OnTab(false); }, 36f);
            upgradesTabButton = UiKit.MakeButton(panel, "Tab upgrades", new Vector2(178f, 325f), new Vector2(350f, 72f), paper, ink, "Upgrades", 38,
                                                 () => { if (OnTab != null) OnTab(true); }, 36f);

            // the car tab: the blurb, the special on a yellow patch, and the four meters
            carTab = UiKit.MakeGroup(panel, "Car tab");
            UiKit.Motion(carTab, new Vector2(0f, -24f), 0f, 0.3f);
            carBlurb = UiKit.MakeText(carTab.transform, "Blurb", Middle, new Vector2(0f, 215f), new Vector2(720f, 110f), 32,
                                      TMPro.TextAlignmentOptions.Center, ink);
            Image specialPatch = UiKit.MakePanel(carTab.transform, "Special patch", new Color(yellow.r, yellow.g, yellow.b, 0.4f), Middle,
                                                 new Vector2(0f, 80f), new Vector2(720f, 140f));
            UiKit.Round(specialPatch, 26f);
            UiKit.MakeIcon(specialPatch.transform, "Special icon", "star", new Vector2(-305f, 0f), new Vector2(72f, 72f), red);
            carSpecial = UiKit.MakeText(specialPatch.transform, "Special", Middle, new Vector2(45f, 0f), new Vector2(600f, 130f), 25,
                                        TMPro.TextAlignmentOptions.Left, ink);
            carSpecial.enableAutoSizing = true;
            carSpecial.fontSizeMax = 25f;
            carSpecial.fontSizeMin = 18f;
            for (int m = 0; m < MeterSlots; m++)
            {
                float y = -55f - 82f * m;
                meterLabel[m] = UiKit.MakeText(carTab.transform, "Meter label " + (m + 1), Middle, new Vector2(-180f, y + 18f), new Vector2(360f, 40f), 32,
                                               TMPro.TextAlignmentOptions.Left, ink);
                meterValue[m] = UiKit.MakeText(carTab.transform, "Meter value " + (m + 1), Middle, new Vector2(180f, y + 18f), new Vector2(360f, 40f), 28,
                                               TMPro.TextAlignmentOptions.Right, ink);
                UiKit.Round(UiKit.MakePanel(carTab.transform, "Meter back " + (m + 1), track, Middle, new Vector2(0f, y - 18f),
                                            new Vector2(MeterWidth, MeterHeight)), MeterHeight * 0.5f);
                Image fill = UiKit.MakePanel(carTab.transform, "Meter fill " + (m + 1), green, Middle, new Vector2(-MeterWidth / 2f, y - 18f),
                                             new Vector2(MeterWidth, MeterHeight));
                UiKit.Round(fill, MeterHeight * 0.5f);
                meterFill[m] = (RectTransform)fill.transform;
                meterFill[m].pivot = new Vector2(0f, 0.5f);
            }

            // the upgrades tab: the points to spend, and a row for each upgrade with its level in pips and its button
            upgradesTab = UiKit.MakeGroup(panel, "Upgrades tab");
            UiKit.Motion(upgradesTab, new Vector2(0f, -24f), 0f, 0.3f);
            bankText = UiKit.MakeText(upgradesTab.transform, "Bank", Middle, new Vector2(0f, 235f), new Vector2(720f, 64f), 40,
                                      TMPro.TextAlignmentOptions.Center, ink);
            for (int u = 0; u < UpgradeRows; u++)
            {
                int row = u;
                float y = 120f - 128f * u;
                UiKit.Round(UiKit.MakePanel(upgradesTab.transform, "Upgrade row " + (u + 1), paper, Middle, new Vector2(0f, y), new Vector2(740f, 114f)), 26f);
                upgradeName[u] = UiKit.MakeText(upgradesTab.transform, "Upgrade name " + (u + 1), Middle, new Vector2(-180f, y + 24f),
                                                new Vector2(360f, 50f), 36, TMPro.TextAlignmentOptions.Left, ink);
                upgradeWhat[u] = UiKit.MakeText(upgradesTab.transform, "Upgrade what " + (u + 1), Middle, new Vector2(-102f, y - 26f),
                                                new Vector2(502f, 52f), 21, TMPro.TextAlignmentOptions.Left, ink);
                upgradeWhat[u].enableAutoSizing = true;
                upgradeWhat[u].fontSizeMax = 21f;
                upgradeWhat[u].fontSizeMin = 16f;
                for (int p = 0; p < Pips; p++)
                {
                    upgradePips[u, p] = UiKit.MakePanel(upgradesTab.transform, "Upgrade pip " + (u + 1) + "." + (p + 1), track,
                                                        Middle, new Vector2(30f + 34f * p, y + 24f), new Vector2(26f, 26f));
                    UiKit.Round(upgradePips[u, p], 13f);
                }
                upgradeButtons[u] = UiKit.MakeButton(upgradesTab.transform, "Buy " + (u + 1), new Vector2(268f, y), new Vector2(190f, 82f), yellow, ink, "", 32,
                                                     () => { if (OnBuy != null && upgradeIds[row] != null) OnBuy(upgradeIds[row]); }, 41f);
                upgradeButtonText[u] = upgradeButtons[u].GetComponentInChildren<TMPro.TextMeshProUGUI>();
            }

            BackCorner(garageSafe, "Garage back");
            RectTransform goCorner = UiKit.MakeHolder(garageSafe, "Let's go corner", BottomRight, BottomRight, new Vector2(-40f, 36f), new Vector2(440f, 120f));
            UiKit.MakeButton(goCorner, "Let's go", Vector2.zero, new Vector2(440f, 120f), red, white, "Let's go!", 60,
                             () => { if (OnLaunch != null) OnLaunch(); }, 60f).GetComponent<PlushButtonFeel>().Pulse = 0.035f;
            UiKit.Motion(goCorner.gameObject, new Vector2(0f, -170f), 0.3f, 0.5f);

            // ---- the pause menu over the game
            pause = UiKit.MakeGroup(top, "Pause");
            UiKit.MakePanel(pause.transform, "Pause shade", shade, Middle, Vector2.zero, new Vector2(8000f, 6000f));
            Transform pauseSafe = UiKit.MakeSafeGroup(pause.transform, "Pause safe area").transform;
            RectTransform pauseHolder = UiKit.MakeHolder(pauseSafe, "Pause holder", Middle, Middle, Vector2.zero, new Vector2(720f, 840f));
            Transform pausePanel = UiKit.MakeCard(pauseHolder, "Pause panel", cream, Middle, Vector2.zero, new Vector2(720f, 840f), stitches).transform;
            UiKit.Motion(pauseHolder.gameObject, new Vector2(0f, -40f), 0f, 0.35f, 0.85f);
            UiKit.Headline(UiKit.MakeText(pausePanel, "Paused heading", Middle, new Vector2(0f, 320f), new Vector2(640f, 100f), 84,
                                          TMPro.TextAlignmentOptions.Center, red)).text = "Paused";
            UiKit.MakeButton(pausePanel, "Keep driving", new Vector2(0f, 195f), new Vector2(560f, 100f), red, white, "Keep driving", 48,
                             () => { if (OnResume != null) OnResume(); }, 50f);
            UiKit.MakeButton(pausePanel, "Unstick my car", new Vector2(0f, 75f), new Vector2(560f, 96f), paper, ink, "Unstick my car", 44,
                             () => { if (OnUnstick != null) OnUnstick(); }, 48f);
            UiKit.MakeButton(pausePanel, "Start over", new Vector2(0f, -45f), new Vector2(560f, 96f), paper, ink, "Start over", 44,
                             () => { if (OnRestart != null) OnRestart(); }, 48f);
            UiKit.MakeIconButton(pausePanel, "Settings", "gear", new Vector2(0f, -165f), new Vector2(560f, 96f), paper, ink, "Settings", 44,
                                 () => { if (OnSettings != null) OnSettings(); }, 48f);
            UiKit.MakeButton(pausePanel, "Quit to menu", new Vector2(0f, -285f), new Vector2(560f, 96f), paper, ink, "Quit to menu", 44,
                             () => { if (OnQuit != null) OnQuit(); }, 48f);

            // ---- the settings, from the title or the pause menu: a row for each setting, with its choices as pills; Done goes back where it
            // came from
            settings = UiKit.MakeGroup(top, "Settings");
            UiKit.MakePanel(settings.transform, "Settings shade", shade, Middle, Vector2.zero, new Vector2(8000f, 6000f));
            Transform settingsSafe = UiKit.MakeSafeGroup(settings.transform, "Settings safe area").transform;
            RectTransform settingsHolder = UiKit.MakeHolder(settingsSafe, "Settings holder", Middle, Middle, Vector2.zero, new Vector2(1100f, 1000f));
            Transform settingsPanel = UiKit.MakeCard(settingsHolder, "Settings panel", cream, Middle, Vector2.zero, new Vector2(1100f, 1000f), stitches).transform;
            UiKit.Motion(settingsHolder.gameObject, new Vector2(0f, -40f), 0f, 0.35f, 0.9f);
            pageTitle=UiKit.Headline(UiKit.MakeText(settingsPanel, "Settings heading", Middle, new Vector2(0f, 410f), new Vector2(1000f, 100f), 80,
                                          TMPro.TextAlignmentOptions.Center, red));
            for (int r = 0; r < SettingRows; r++)
            {
                float y = 290f - 104f * r;
                settingRows[r] = UiKit.MakePanel(settingsPanel, "Setting row " + (r + 1), new Color(ink.r, ink.g, ink.b, 0.06f), Middle, new Vector2(0f, y),
                                                 new Vector2(1000f, 92f));
                UiKit.Round(settingRows[r], 46f);
                settingLabel[r] = UiKit.MakeText(settingsPanel, "Setting label " + (r + 1), Middle, new Vector2(-320f, y), new Vector2(320f, 84f), 36,
                                                 TMPro.TextAlignmentOptions.Left, ink);
                for (int o = 0; o < SettingOptions; o++)
                {
                    int row = r, option = o;
                    settingButtons[r, o] = UiKit.MakeButton(settingsPanel, "Setting " + (r + 1) + " choice " + (o + 1), new Vector2(0f, y),
                                                            new Vector2(150f, 72f), paper, ink, "", 32, () => Choose(row, option), 36f);
                    settingPlates[r, o] = settingButtons[r, o].GetComponent<Image>();
                    settingTexts[r, o] = settingButtons[r, o].GetComponentInChildren<TMPro.TextMeshProUGUI>();
                    settingButtons[r, o].gameObject.SetActive(false);
                }
            }
            pageNote=UiKit.MakeText(settingsPanel,"Device",Middle,new Vector2(0f,-330f),new Vector2(994f,70f),26,
                TMPro.TextAlignmentOptions.Center,ink);
            var toggle=UiKit.MakeButton(settingsPanel,"Graphics page",new Vector2(-190,-425),new Vector2(490,88),
                paper,ink,"Graphics options",38,()=>OnGraphicsPage?.Invoke(),44f);
            pageToggle=toggle.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            UiKit.MakeButton(settingsPanel,"Settings done",new Vector2(277,-425),new Vector2(320,88),red,white,"Done",44,Back,44f);
            counter=UiKit.Headline(UiKit.MakeText(top,"Frame rate",new Vector2(.5f,1),new Vector2(0,-28),new Vector2(230,46),
                28,TMPro.TextAlignmentOptions.Center,white));
            counter.gameObject.SetActive(false);

            HideAll();
        }

        // ---- showing the screens

        public void ShowTitle()
        {
            Show(title);
        }

        // The course list: the heading (the race or the clock), the tab that is on, and one card for each line, made as the list grows. A
        // card's text is rich text; its click is OnCourse with its place in the list.
        internal void ScrollToLastCourse() => cardsScroll.verticalNormalizedPosition = 0f;

        public void ShowCourses(string heading, bool stuntTab, IList<string> cardLines)
        {
            Show(courses);
            coursesHeading.text = heading;
            SetTab(townTabButton, !stuntTab);
            SetTab(stuntTabButton, stuntTab);
            while (cardButtons.Count < cardLines.Count) MakeCourseCard(cardButtons.Count);
            for (int k = 0; k < cardButtons.Count; k++)
            {
                bool shown = k < cardLines.Count;
                cardButtons[k].gameObject.SetActive(shown);
                if (shown) cardTexts[k].text = cardLines[k];
            }
            cardsScroll.verticalNormalizedPosition = 1f; // the list starts at its top
        }

        // The tab that is on is red with white lettering; the other is paper with ink lettering.
        void SetTab(Button tab, bool on)
        {
            tab.targetGraphic.color = on ? red : paper;
            tab.GetComponentInChildren<TMPro.TextMeshProUGUI>().color = on ? white : ink;
        }

        // One card of the list: a paper plate with the course's number on a red button at the left and its text beside it (set by
        // ShowCourses), which is clicked to pick its course.
        void MakeCourseCard(int index)
        {
            int slot = index;
            Button card = UiKit.MakeButton(cardsContent, "Course " + (index + 1), Vector2.zero, new Vector2(960f, CardHeight), paper, ink, "", 40,
                                           () => { if (OnCourse != null) OnCourse(slot); }, 36f);
            var sizing = card.gameObject.AddComponent<LayoutElement>();
            sizing.minHeight = CardHeight;
            sizing.preferredHeight = CardHeight;
            TMPro.TextMeshProUGUI text = card.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            text.alignment = TMPro.TextAlignmentOptions.Left;
            text.rectTransform.anchoredPosition = new Vector2(60f, 0f);
            text.rectTransform.sizeDelta = new Vector2(740f, CardHeight - 24f);   // 25 pixels clear of the card's right edge
            Image badge = UiKit.MakePanel(card.transform, "Number", red, Middle, new Vector2(-400f, 0f), new Vector2(112f, 112f));
            UiKit.Round(badge, 56f);
            UiKit.Headline(UiKit.MakeText(badge.transform, "Number text", Middle, new Vector2(0f, 3f), new Vector2(100f, 90f), 58,
                                          TMPro.TextAlignmentOptions.Center, white)).text = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            cardButtons.Add(card);
            cardTexts.Add(text);
        }

        public void ShowGarage(GarageScreen screen)
        {
            Show(garage);
            carName.text = screen.CarName;
            carBlurb.text = screen.Blurb;
            carSpecial.text = screen.Special;
            carIndexText.text = screen.CarIndex;
            bankText.text = screen.Bank;
            carTab.SetActive(!screen.UpgradesTab);
            upgradesTab.SetActive(screen.UpgradesTab);
            SetTab(carTabButton, !screen.UpgradesTab);
            SetTab(upgradesTabButton, screen.UpgradesTab);
            for (int m = 0; m < MeterSlots; m++)
            {
                GarageStat stat = screen.Stats[m];
                meterLabel[m].text = stat.Label;
                meterValue[m].text = stat.Value;
                float fraction = (float)Math.Max(0.12, Math.Min(1.0, stat.Fraction));
                meterFill[m].sizeDelta = new Vector2(MeterWidth * fraction, MeterHeight);
            }
            // the colours in a row under the car, centred, with a white ring round the chosen one
            int count = Math.Min(screen.Colours.Length, Swatches);
            for (int k = 0; k < Swatches; k++)
            {
                bool shown = k < count;
                swatchColours[k] = shown ? screen.Colours[k] : null;
                swatchButtons[k].gameObject.SetActive(shown);
                if (!shown)
                {
                    swatchRings[k].gameObject.SetActive(false);
                    continue;
                }
                Vector2 at = new Vector2((k - (count - 1) * 0.5f) * SwatchStep, -45f);
                ((RectTransform)swatchButtons[k].transform).anchoredPosition = at;
                ((RectTransform)swatchRings[k].transform).anchoredPosition = at;
                swatchPlates[k].color = UiKit.Hex(screen.Colours[k]);
                swatchRings[k].gameObject.SetActive(string.Equals(screen.Colours[k], screen.Colour, StringComparison.OrdinalIgnoreCase));
            }
            for (int u = 0; u < UpgradeRows; u++)
            {
                UpgradeLine line = screen.Upgrades[u];
                upgradeIds[u] = line.Id;
                upgradeName[u].text = line.Name;
                upgradeWhat[u].text = line.What;
                for (int p = 0; p < Pips; p++)
                {
                    upgradePips[u, p].color = p < line.Level ? yellow : track;
                }
                upgradeButtonText[u].text = line.Button;
                upgradeButtons[u].interactable = line.CanBuy;
                // the buttons have no colour tint (UiKit), so a button that cannot be bought is greyed here
                upgradeButtons[u].GetComponent<Image>().color = line.CanBuy ? yellow : spent;
            }
        }

        public void ShowPause()
        {
            Show(pause);
        }

        // The settings screen: each row's label and its choices, with the choice that is on in red and the others on paper. A row with two
        // choices has wider buttons than one with more.
        public void ShowSettings(SettingLine[] lines)
        {
            Show(settings);
            pageTitle.text=Advanced?"Graphics options":"Settings";
            pageToggle.text=Advanced?"General settings":"Graphics options";
            pageNote.text=Advanced ? ScenicGraphics.Device+"   /   "+ScenicGraphics.Tier.ToUpperInvariant()+" base preset" :
                "Picking a graphics preset resets the graphics options.";
            int count = Math.Min(lines.Length, SettingRows);
            float firstY = 290f - (SettingRows - count) * 52f; // fewer rows sit in the middle of the space for six
            for (int r = 0; r < SettingRows; r++)
            {
                bool used = r < count;
                settingRows[r].gameObject.SetActive(used);
                settingLabel[r].gameObject.SetActive(used);
                if (!used)
                {
                    settingKeys[r] = null;
                    settingChoices[r] = null;
                    for (int o = 0; o < SettingOptions; o++) settingButtons[r, o].gameObject.SetActive(false);
                    continue;
                }
                float y = firstY - 104f * r;
                ((RectTransform)settingRows[r].transform).anchoredPosition = new Vector2(0f, y);
                RectTransform labelRect = settingLabel[r].rectTransform;
                labelRect.anchoredPosition = new Vector2(labelRect.anchoredPosition.x, y);
                SettingLine line = lines[r];
                settingKeys[r] = line.Key;
                settingChoices[r] = line.Choices;
                settingLabel[r].text = line.Label;
                float width = line.Choices.Length <= 2 ? 260f : 150f;
                for (int o = 0; o < SettingOptions; o++)
                {
                    bool shown = o < line.Choices.Length;
                    settingButtons[r, o].gameObject.SetActive(shown);
                    if (!shown) continue;
                    RectTransform rect = (RectTransform)settingButtons[r, o].transform;
                    rect.sizeDelta = new Vector2(width, 72f);
                    rect.anchoredPosition = new Vector2(SettingsLeft + width / 2f + o * (width + 14f), y);
                    // the label's box follows the button's width
                    settingTexts[r, o].rectTransform.sizeDelta = new Vector2(width - 28f, 72f - 14f);
                    bool on = string.Equals(line.Choices[o], line.Current, StringComparison.Ordinal);
                    settingPlates[r, o].color = on ? red : paper;
                    settingTexts[r, o].color = on ? white : ink;
                    settingTexts[r, o].text = line.Names[o];
                }
            }
        }

        public void HideAll()
        {
            title.SetActive(false);
            courses.SetActive(false);
            garage.SetActive(false);
            pause.SetActive(false);
            settings.SetActive(false);
            root.SetActive(false);
        }

        // Shows a screen and hides the others. A screen that is already up is left as it is, so that its pieces do not come in again
        // each time it changes (a colour picked, an upgrade bought). True if it was not up.
        bool Show(GameObject screen)
        {
            if (root.activeSelf && screen.activeSelf) return false;
            HideAll();
            root.SetActive(true);
            screen.SetActive(true);
            return true;
        }

        // ---- building helpers

        // a choice's button was clicked: its setting's key and the choice, if the screen still has that row
        void Choose(int row, int option)
        {
            string key = settingKeys[row];
            string[] choices = settingChoices[row];
            if (OnSetting != null && key != null && choices != null && option < choices.Length) OnSetting(key, choices[option]);
        }

        // A way to play on the title: a big felt card in its colour, with its icon on a cream button, its name and a line about it. It
        // rises under the pointer, and the three come in one after another.
        void ModeCard(Transform parent, int index, string name, string mode, string icon, Color colour, Color labelColour, string blurb)
        {
            Vector2 size = new Vector2(440f, 400f);
            RectTransform holder = UiKit.MakeHolder(parent, name + " card", Middle, Middle, new Vector2((index - 1) * 500f, -190f), size);
            Button card = UiKit.MakeButton(holder, name, Vector2.zero, size, colour, labelColour, "", 10,
                                           () => { if (OnMode != null) OnMode(mode); }, 44f);
            card.GetComponent<PlushButtonFeel>().Lift = 16f;
            Image badge = UiKit.MakePanel(card.transform, "Badge", cream, Middle, new Vector2(0f, 82f), new Vector2(172f, 172f));
            UiKit.Round(badge, 86f);
            UiKit.MakeIcon(badge.transform, "Icon", icon, Vector2.zero, new Vector2(112f, 112f), colour);
            UiKit.Headline(UiKit.MakeText(card.transform, "Name", Middle, new Vector2(0f, -48f), new Vector2(404f, 72f), 46,
                                          TMPro.TextAlignmentOptions.Center, white)).text = name;
            UiKit.MakeText(card.transform, "Blurb", Middle, new Vector2(0f, -125f), new Vector2(380f, 80f), 28,
                           TMPro.TextAlignmentOptions.Center, labelColour).text = blurb;
            UiKit.Motion(holder.gameObject, new Vector2(0f, -280f), 0.2f + 0.09f * index, 0.6f);
        }

        // the groove under a pair of tabs, which sit in it as pills
        void Groove(Transform parent, string name, Vector2 position, Vector2 size)
        {
            UiKit.Round(UiKit.MakePanel(parent, name, track, Middle, position, size), size.y * 0.5f);
        }

        // Back, in the bottom left corner of the screen, with an arrow
        void BackCorner(Transform parent, string name)
        {
            RectTransform corner = UiKit.MakeHolder(parent, name + " corner", BottomLeft, BottomLeft, new Vector2(40f, 40f), new Vector2(260f, 96f));
            UiKit.MakeIconButton(corner, name, "left", Vector2.zero, new Vector2(260f, 96f), cream, ink, "Back", 44, Back, 48f);
            UiKit.Motion(corner.gameObject, new Vector2(0f, -150f), 0.25f, 0.45f);
        }

        void Back()
        {
            if (OnBack != null) OnBack();
        }
    }
}
