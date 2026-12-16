using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using WackyTown.Driving;
using WackyTown.Tracks;

namespace WackyTown.Game
{
    // The front end (main.js's flow): the title, the course list, the garage, the drive, the pause and the results. TownView owns it and
    // calls Frame each frame. Behind the menus the camera circles the town, or the garage's car, as main.js's OrbitCam does.
    //
    // Units: the game's numbers are in the game's frame, whose z is Unity's turned round. Points are converted where they meet the camera.
    public sealed class FrontEnd
    {
        public enum Screen { Title, Courses, Garage, Playing, Paused, Results, Settings }

        const string CarKey = "wt.car";               // PlayerPrefs: the car the player chose
        const string ColourKey = "wt.colour.";        // PlayerPrefs: the colour chosen for a car (ColourKey + the car's name)
        const double GarageX = -30, GarageZ = 0;      // where the garage's car stands (main.js showPreview)
        const double TitleX = -30, TitleZ = -30;      // what the title's camera circles (main.js orbitTitle)
        const string TabKey = "wt.courseTab";         // PlayerPrefs: 1 when the course list was last on the Stunt Park

        readonly TownView view;
        readonly IGameStore store;
        readonly MenuView menu;
        string mode = "joyride";     // what the player picked: "joyride", "race" or "clock"
        string courseId;             // the course of a race or of Beat the Clock: a town course's id, or a stunt track's
        bool stuntCourse;            // the course is one of the Stunt Park's tracks
        bool stuntTab;               // the course list shows the Stunt Park (kept between visits, as ui.js does)
        readonly List<string> listedIds = new List<string>(); // the ids of the cards as the list shows them, by place
        TrackFile tracks;            // the track file, read once: a stunt track's checkpoints are counted from it
        string car = "jumper";       // the car the player drives
        bool garageUpgrades;         // the garage is on its upgrades page (it stays there between visits, as ui.js does)
        double orbitAngle;           // the camera's turn behind the menus, kept from one screen to the next
        double time;                 // seconds since the front end began: the garage's car sways with it
        Screen settingsFrom = Screen.Title; // the screen the settings were opened from: the title, or the pause menu (Done goes back to it)

        // The screenshot tour: with -shots <folder> on the command line, the game shows each menu in turn, and a drive and its pause menu,
        // saves a picture of each in the folder, and quits. It is for checking the look in a real build at any window size.
        string shotFolder;
        (double wait, Action act)[] tour;
        int tourStep = -1;
        double tourWait;
        bool tourStuntTab;

        public Screen Current { get; private set; }

        public FrontEnd(TownView view, IGameStore store)
        {
            this.view = view;
            this.store = store;
            car = ChosenCar();
            stuntTab = PlayerPrefs.GetInt(TabKey, 0) == 1;
            view.PlayerCar = car;
            view.ColourOf = (type) => ColourOf(type);
            EnsureEventSystem();
            menu = new MenuView();
            menu.OnMode = PickMode;
            menu.OnCourse = PickCourse;
            menu.OnCourseTab = ShowCourseTab;
            menu.OnUnstick = Unstick;
            menu.OnBack = Back;
            menu.OnLaunch = Launch;
            menu.OnCar = ChangeCar;
            menu.OnColour = PickColour;
            menu.OnBuy = Buy;
            menu.OnTab = ShowTab;
            menu.OnResume = Resume;
            menu.OnRestart = Restart;
            menu.OnQuit = ToTitle;
            menu.OnSettings = ShowSettings;
            menu.OnSetting = PickSetting;
            menu.OnGraphicsPage=()=>{menu.Advanced=!menu.Advanced; menu.ShowSettings(SettingLines());};
            StartTourIfAsked();
            string[] args = Environment.GetCommandLineArgs();
            if (!Application.isEditor && tourStep < 0 && PlayerPrefs.HasKey(DisplayKey) &&
                Array.IndexOf(args, "-screen-fullscreen") < 0 && Array.IndexOf(args, "-popupwindow") < 0)
                ChangeDisplay(PlayerPrefs.GetInt(DisplayKey) == 1, false);
        }

        // The game opens on the title screen.
        public void Begin()
        {
            ToTitle();
        }

        // Each frame: the full screen key, the pause key, then the camera and the garage's car while the menus are up.
        public void Frame(float dt)
        {
            time += dt;
            menu.CountFrame(Time.unscaledDeltaTime);
            if (tourStep >= 0) Tour(Time.unscaledDeltaTime);
            // F12 saves a picture of the screen in Pictures\Wacky Town
            if (DriveInput.PressedThisFrame(KeyCode.F12)) SaveShot(PicturesFolder(), "Wacky Town " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture));
            if (DriveInput.PressedThisFrame(KeyCode.F) || DriveInput.PressedThisFrame(KeyCode.F11))
                ChangeDisplay(!UnityEngine.Screen.fullScreen, tourStep < 0);
            if (Current == Screen.Settings && shownFullscreen != UnityEngine.Screen.fullScreen)
                menu.ShowSettings(SettingLines());
            if (Current == Screen.Playing || Current == Screen.Paused)
            {
                if (DriveInput.PauseRequested() | view.TakeHudPause()) // the keys or the HUD's pause button (ui.js #bPause)
                {
                    if (Current == Screen.Playing) Pause();
                    else Resume();
                }
                // input.js's R: the car goes back to the road (or to its last checkpoint) and the drive goes on, as the pause menu's button does
                if (DriveInput.PressedThisFrame(KeyCode.R)) Unstick();
            }
            switch (Current)
            {
                case Screen.Title:
                case Screen.Courses:
                    OrbitTitle(dt);
                    break;
                case Screen.Settings:
                    if (settingsFrom == Screen.Title) OrbitTitle(dt); // the title's camera goes on behind the settings
                    break;
                case Screen.Garage:
                    // the camera stands back far enough for this car to fit between the arrows from any side (GarageRadius), and eases
                    // there when the car changes; the height keeps the same downward look
                    double want = GarageRadius(car);
                    garageRadius = garageRadius <= 0 ? want : garageRadius + (want - garageRadius) * (1 - Math.Exp(-6 * dt));
                    Orbit(GameToUnity(GarageX, GarageLook, GarageZ), garageRadius, garageRadius * (2.0 / 6.8), 0.22, dt, GarageCarAcross());
                    view.DrawPreview(car, ColourOf(car), GarageX, GarageZ, -Math.PI / 2 + 0.5 + Math.Sin(time * 0.6) * 0.04);
                    break;
                case Screen.Results:
                    Vector3 player = view.PlayerPosition();
                    Orbit(player + new Vector3(0f, 1f, 0f), 11, 4, 0.25, dt);
                    break;
            }
        }

        // The results are up: the HUD goes (the view does that), the camera circles the player, and the chase camera stops.
        public void OnResults()
        {
            Current = Screen.Results;
            view.SetChase(false);
        }

        // Again, from the results: the same mode and course once more.
        public void Again()
        {
            Launch();
        }

        // The title screen: the drive is stopped, and the camera circles the town.
        public void ToTitle()
        {
            view.StopDrive();
            Current = Screen.Title;
            menu.ShowTitle();
            view.MusicLevel(0.3); // main.js toTitle: the menus' music
        }

        // ---- the flow

        void PickMode(string picked)
        {
            mode = picked;
            if (mode == "joyride") ShowGarage();
            else ShowCourses();
        }

        void ShowCourses()
        {
            Current = Screen.Courses;
            var lines = new List<string>();
            listedIds.Clear();
            if (stuntTab)
            {
                foreach (StuntCourse c in StuntCourses.All())
                {
                    lines.Add(StuntLine(c));
                    listedIds.Add(c.Id);
                }
            }
            else
            {
                foreach (TownCourse c in TownCourses.All())
                {
                    lines.Add(CourseLine(c));
                    listedIds.Add(c.Id);
                }
            }
            menu.ShowCourses(mode == "clock" ? "Beat the Clock" : "Checkpoint Race", stuntTab, lines);
        }

        // The course list's tab: the town's courses, or the Stunt Park's tracks. The choice is kept for the next visit.
        void ShowCourseTab(bool stunt)
        {
            stuntTab = stunt;
            PlayerPrefs.SetInt(TabKey, stunt ? 1 : 0);
            ShowCourses();
        }

        void PickCourse(int index)
        {
            if (index < 0 || index >= listedIds.Count) return;
            courseId = listedIds[index];
            stuntCourse = stuntTab;
            ShowGarage();
        }

        void ShowGarage()
        {
            Current = Screen.Garage;
            view.SetChase(false);
            RefreshGarage();
            view.ShowcaseCar(car); // main.js toGarage: the car revs for the player to hear
        }

        void Back()
        {
            if (Current == Screen.Garage)
            {
                view.EndShowcase();
                if (mode == "joyride") ToTitle();
                else ShowCourses();
            }
            else if (Current == Screen.Courses)
            {
                ToTitle();
            }
            else if (Current == Screen.Settings)
            {
                CloseSettings();
            }
        }

        // Let's go!, and Start over, and Go again: the chosen drive starts with the chosen car, its colour and its upgrades.
        void Launch()
        {
            view.EndShowcase();
            Current = Screen.Playing;
            menu.HideAll();
            view.PlayerCar = car;
            RaceKind kind = mode == "clock" ? RaceKind.Clock : RaceKind.Race;
            if (mode == "joyride") view.PlayJoyride();
            else if (stuntCourse) view.PlayStunt(courseId, kind);
            else view.PlayRace(courseId, kind);
        }

        void Restart()
        {
            Launch();
        }

        // Unstick my car (the pause menu): the car goes back where the game puts it, and the drive goes on, as main.js's reset does.
        void Unstick()
        {
            view.UnstickPlayer();
            Resume();
        }

        void Pause()
        {
            Current = Screen.Paused;
            view.SetPaused(true);
            menu.ShowPause();
        }

        void Resume()
        {
            Current = Screen.Playing;
            view.SetPaused(false);
            menu.HideAll();
        }

        // ---- the settings

        // Settings, from the title or the pause menu: the screen it came from is kept, so that Done goes back to it.
        void ShowSettings()
        {
            menu.Advanced=false;
            settingsFrom = Current;
            Current = Screen.Settings;
            menu.ShowSettings(SettingLines());
        }

        // Done: back to the title, or to the pause menu when the settings were opened from it (the drive is still paused then).
        void CloseSettings()
        {
            if (settingsFrom == Screen.Paused)
            {
                Current = Screen.Paused;
                menu.ShowPause();
            }
            else
            {
                Current = Screen.Title;
                menu.ShowTitle();
            }
        }

        // A choice picked: it is saved at once, and the speed's units go to the HUD.
        const string DisplayKey = "wt.fullscreen";
        bool shownFullscreen;
        int windowWidth, windowHeight;

        void ChangeDisplay(bool fullscreen, bool save)
        {
            if (Application.isEditor) return;
            if (save)
            {
                PlayerPrefs.SetInt(DisplayKey, fullscreen ? 1 : 0);
                PlayerPrefs.Save();
            }
            if (UnityEngine.Screen.fullScreen == fullscreen) return;
            int w = Display.main.systemWidth, h = Display.main.systemHeight;
            if (fullscreen)
            {
                windowWidth = UnityEngine.Screen.width;
                windowHeight = UnityEngine.Screen.height;
                UnityEngine.Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            else
            {
                if (windowWidth <= 0 || windowHeight <= 0 || windowWidth > w || windowHeight > h)
                {
                    windowWidth = w * 4 / 5;
                    windowHeight = h * 4 / 5;
                }
                UnityEngine.Screen.SetResolution(windowWidth, windowHeight, FullScreenMode.Windowed);
            }
        }

        void PickSetting(string key, string choice)
        {
            if (key == DisplayKey)
            {
                ChangeDisplay(choice == "fullscreen", tourStep < 0);
                return;
            }
            if(menu.Advanced)
            {
                ScenicGraphics.Save(key,choice);
                menu.ShowSettings(SettingLines());
                return;
            }
            GameSettings.Set(key, choice);
            if (key == GameSettings.TimeOfDay) view.SetTimeOfDay(choice);
            if (key == GameSettings.Weather) view.SetWeather(choice);
            if (key == GameSettings.Quality)
            {
                ScenicGraphics.ResetOverrides();
                ScenicGraphics.Apply();
                view.SetSkyQuality(ScenicGraphics.Tier);
            }
            menu.ShowSettings(SettingLines());
        }

        // The settings as the screen shows them: each one's label, its choices with their words, and the choice that is on. Steering
        // (buttons or tilt) is left off the screen until tilt steering is ported, as it changes nothing yet; it stays saved.
        MenuView.SettingLine[] SettingLines()
        {
            if(menu.Advanced) return ScenicGraphics.Options();
            var keys = new List<string>(GameSettings.Keys());
            keys.Remove(GameSettings.Steering);
            bool desktop = Application.platform == RuntimePlatform.WindowsPlayer && !Application.isEditor;
            var lines = new MenuView.SettingLine[keys.Count + (desktop ? 1 : 0)];
            for (int k = 0; k < keys.Count; k++)
            {
                string key = keys[k];
                string[] choices = GameSettings.Choices(key);
                var names = new string[choices.Length];
                for (int c = 0; c < choices.Length; c++) names[c] = GameSettings.Name(choices[c]);
                lines[k] = new MenuView.SettingLine
                {
                    Key = key,
                    Label = GameSettings.Label(key),
                    Current = GameSettings.Get(key),
                    Choices = choices,
                    Names = names,
                };
            }
            shownFullscreen = UnityEngine.Screen.fullScreen;
            if (desktop)
                lines[keys.Count] = new MenuView.SettingLine
                {
                    Key = DisplayKey, Label = "Display (F11)",
                    Current = shownFullscreen ? "fullscreen" : "windowed",
                    Choices = new[] { "windowed", "fullscreen" },
                    Names = new[] { "Windowed", "Fullscreen" }
                };
            return lines;
        }

        // ---- the garage

        void ShowTab(bool upgrades)
        {
            garageUpgrades = upgrades;
            RefreshGarage();
        }

        void ChangeCar(int step)
        {
            string[] cars = PlayerCars();
            int i = Array.IndexOf(cars, car);
            car = cars[(i + step + cars.Length) % cars.Length];
            PlayerPrefs.SetString(CarKey, car);
            view.PlayerCar = car;
            RefreshGarage();
            view.ShowcaseCar(car); // main.js cycleCar: the new car revs
        }

        void PickColour(string hex)
        {
            PlayerPrefs.SetString(ColourKey + car, hex);
            RefreshGarage();
        }

        void Buy(string id)
        {
            if (Garage.Buy(store, car, id)) view.Coin(); // ui.js's buy: the coin, on a purchase
            RefreshGarage();
        }

        void RefreshGarage()
        {
            menu.ShowGarage(GarageScreen());
        }

        MenuView.GarageScreen GarageScreen()
        {
            CarSpec stock = CarSpec.Stock(car);
            UpgradeLevels levels = Garage.Levels(store, car);
            CarSpec tuned = Garage.Tuned(car, levels);
            int bank = Garage.Bank(store);
            string[] ids = Garage.UpgradeIds();
            var rows = new MenuView.UpgradeLine[ids.Length];
            for (int u = 0; u < ids.Length; u++)
            {
                string id = ids[u];
                int level = levels.Get(id);
                int? cost = Garage.Price(level);
                string what = id == "special" ? Garage.AbilityName(stock.Ability) : Garage.UpgradeWhat(id);
                rows[u] = new MenuView.UpgradeLine
                {
                    Id = id,
                    Name = Garage.UpgradeName(id),
                    What = what + ": " + Garage.Describe(car, id, levels),
                    Level = level,
                    Button = cost.HasValue ? HudFormat.Points(cost.Value) + " pts" : "Maxed",
                    CanBuy = cost.HasValue && bank >= cost.Value,
                };
            }
            string[] cars = PlayerCars();
            return new MenuView.GarageScreen
            {
                CarName = stock.Name,
                Blurb = Garage.CarBlurb(car),
                Special = "<b>Special: " + Garage.AbilityName(stock.Ability) + ".</b> " + Garage.AbilityBlurb(stock.Ability)
                          + " <b>" + DriveInput.SpecialHow() + ".</b> " + Garage.AbilityUse(stock.Ability),
                CarIndex = (Array.IndexOf(cars, car) + 1).ToString(CultureInfo.InvariantCulture) + " / " + cars.Length.ToString(CultureInfo.InvariantCulture),
                Bank = "Points to spend: <b>" + HudFormat.Points(bank) + "</b>",
                Colour = ColourOf(car),
                Colours = Garage.ColourChoices(car),
                Stats = Garage.Stats(tuned),
                UpgradesTab = garageUpgrades,
                Upgrades = rows,
            };
        }

        // ---- the courses

        // A town course's card: its name and blurb, its checkpoints (and its clock), and the player's best time and win.
        string CourseLine(TownCourse c)
        {
            string kind = mode == "clock" ? "clock" : "race";
            string meta = c.Checkpoints.Length.ToString(CultureInfo.InvariantCulture) + " checkpoints";
            if (mode == "clock") meta += " · " + c.Clock.ToString(CultureInfo.InvariantCulture) + "s on the clock";
            return Card(c.Id, kind, c.Name, c.Blurb, meta);
        }

        // A stunt track's card, as ui.js draws it: its name and blurb, its checkpoints (the finish counted) and its clock, and the best time and win.
        string StuntLine(StuntCourse c)
        {
            string kind = mode == "clock" ? "clock" : "race";
            string meta = StuntGates(c.Id).ToString(CultureInfo.InvariantCulture) + " checkpoints";
            if (mode == "clock") meta += " · " + c.Clock.ToString(CultureInfo.InvariantCulture) + "s on the clock";
            return Card(c.Id, kind, c.Name, c.Blurb, meta);
        }

        // The card's text: the name in bold, the blurb, then the meta line and the medal (the best time, and Won! for a race won).
        string Card(string id, string kind, string name, string blurb, string meta)
        {
            double? best = store.GetBest("best." + id + "." + kind);
            string medal = best.HasValue ? "Best " + HudFormat.Time(best.Value) : "Not driven yet";
            if (kind == "race" && store.GetFlag("win." + id)) medal += " · Won!";
            return "<b>" + name + "</b>\n<size=70%>" + blurb + "</size>\n<size=62%>" + meta + " · " + medal + "</size>";
        }

        // The checkpoints of a stunt track: its checkpoint pieces, and the finish (modes.js counts the CP pieces, plus one).
        int StuntGates(string id)
        {
            if (tracks == null) tracks = TrackLibrary.LoadTracks();
            TrackData data = Array.Find(tracks.tracks, t => t.id == id);
            if (data == null) return 0;
            int n = 0;
            foreach (PieceData p in data.pieces)
                if (p.t == "CP") n++;
            return n + 1;
        }

        // ---- the camera and the car

        // The title's camera: it circles the town's middle, as main.js's orbitTitle does.
        void OrbitTitle(float dt)
        {
            Orbit(GameToUnity(TitleX, 4, TitleZ), 78, 34, 0.045, dt);
        }

        // main.js's OrbitCam: the camera circles a point at a radius and a height, turning at a speed. The angle is kept between screens.
        // With across, the camera then turns so the point sits that far across the screen (-1 the left edge, 0 the middle, 1 the right).
        void Orbit(Vector3 target, double radius, double height, double speed, float dt, float across = 0f)
        {
            orbitAngle += dt * speed;
            view.SetMenuFocus(target);
            Camera cam = view.MainCamera;
            if (cam == null) return;
            // the game's z is Unity's turned round, so a circle in the game's frame is a circle with its z sign flipped here
            cam.transform.position = target + new Vector3((float)(Math.Sin(orbitAngle) * radius), (float)height, (float)(-Math.Cos(orbitAngle) * radius));
            cam.transform.LookAt(target);
            if (across != 0f)
            {
                float tanHalfWidth = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
                cam.transform.Rotate(0f, Mathf.Atan(-across * tanHalfWidth) * Mathf.Rad2Deg, 0f, Space.World);
            }
        }

        double garageRadius;   // the garage camera's distance from the car, eased towards GarageRadius

        // How far the garage's camera stands from the car: the car's footprint across its diagonal, seen from any side, fits in the 640 or so
        // reference pixels between the arrows with room to spare (at the 60 degree view, 1.65 m of distance for each metre of car), and never
        // closer than 7.6 m. The Puddle Jumper is at about 7.8 m, the Zippy 8.1 m, the Hot Dog 8.6 m and the Sundae 9.7 m.
        public static double GarageRadius(string car)
        {
            CarSpec spec = CarSpec.Stock(car);
            double across = Math.Sqrt(spec.Length * spec.Length + spec.Width * spec.Width);
            return Math.Max(7.6, 1.65 * across);
        }

        // The height the garage's camera looks at, a little under the car's middle, so the car sits higher on the screen, clear of the
        // colour swatches under it.
        const double GarageLook = 0.8;

        // Where the garage's car sits across the screen: under the middle of the garage's left column. The menus' canvas always shows the
        // whole 1920 by 1080 reference screen and adds width on a wider screen, so the column's share of the width shrinks as the screen widens.
        float GarageCarAcross()
        {
            Camera cam = view.MainCamera;
            float aspect = cam != null && cam.aspect > 0f ? cam.aspect : 16f / 9f;
            return MenuView.GarageCarX / Mathf.Max(960f, 540f * aspect);
        }

        // ---- pictures of the screen

        // F12's folder: Pictures\Wacky Town, or the game's own folder where there is no Pictures (a phone)
        static string PicturesFolder()
        {
            string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            return string.IsNullOrEmpty(pictures) ? Path.Combine(Application.persistentDataPath, "Screenshots") : Path.Combine(pictures, "Wacky Town");
        }

        // Saves a picture of the screen, menus and all, as it is at the end of this frame.
        static void SaveShot(string folder, string name)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, name + ".png");
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log("Wacky Town: saved a picture of the screen to " + path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Wacky Town: could not save a picture of the screen: " + e.Message);
            }
        }

        // A silent visual regression run with an in-memory bank. No car, course or time preferences are written.
        internal static string GraphicsTourFolder()
        {
            if (Application.isEditor) return null;
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-graphicsShots");
            return i >= 0 && i + 1 < args.Length && !string.IsNullOrWhiteSpace(args[i + 1]) ? args[i + 1] : null;
        }

        void CheckScreen(string name)
        {
            Debug.Log($"[Display test] {name} {UnityEngine.Screen.fullScreenMode} {UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
            Shot(name);
        }

        void StartGraphicsTour(string folder)
        {
            AudioListener.pause = true;
            Application.runInBackground = true;
            shotFolder = folder;
            car = "jumper";
            stuntTab = false;
            tour = new (double, Action)[]
            {
                (5.5, () => view.SetTimeOfDay("day")),
                (1.0, () => Shot("01-title")),
                (0.3, () => PickMode("joyride")),
                (1.8, () => Shot("02-garage")),
                (0.3, () => Launch()),
                (2.4, () => Shot("03-opening")),
                (3.0, () => Shot("04-day")),
                (0.3, () => view.SetTimeOfDay("sunset")),
                (1.0, () => Shot("05-sunset")),
                (0.3, () => view.SetTimeOfDay("night")),
                (1.0, () => Shot("06-night")),
                (0.3, () => { ToTitle(); view.SetTimeOfDay("day"); PickMode("race"); PickCourse(0); Launch(); }),
                (1.7, () => Shot("07-grid")),
                (2.4, () => Shot("08-go")),
                (2.0, () => Shot("09-race")),
                (0.3, () => { ToTitle(); stuntTab = true; PickMode("race"); PickCourse(0); Launch(); }),
                (4.5, () => Shot("10-park")),
                (0.3, () => ToTitle()),
                (1.5, () => Shot("11-return")),
                (1.0, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
            };
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-valleyShots") >= 0)
            {
                tour = new (double, Action)[]
                {
                    (5.5, () => { view.SetTimeOfDay("day"); PickMode("joyride"); }),
                    (1, () => Launch()),
                    (1.6, () => view.ValleyShot(316)),
                    (1.7, () => Shot("01-gate")),
                    (.25, () => view.ValleyShot(375)),
                    (1.2, () => Shot("02-approach")),
                    (.25, () => view.ValleyShot(419)),
                    (1.2, () => Shot("03-mill")),
                    (.25, () => view.ValleyShot(566)),
                    (1.2, () => Shot("04-turnaround")),
                    (.25, () => view.ValleyShot(422,true)),
                    (1, () => Shot("05-driver")),
                    (.25, () => view.ValleyShot(453,true,true)),
                    (.59, () => Shot("06-steering")),
                    (.25, () => { view.SetTimeOfDay("night"); view.ValleyShot(404,true); }),
                    (1, () => Shot("07-night")),
                    (.25, () => { view.SetTimeOfDay("day"); view.ValleyOverlook(false); }),
                    (1, () => Shot("08-valley")),
                    (.25, () => { view.SetTimeOfDay("sunset"); view.ValleyOverlook(true); }),
                    (1, () => Shot("09-river")),
                    (.3, () => { ToTitle(); view.SetTimeOfDay("day"); stuntTab=true; PickMode("race"); PickCourse(0); Launch(); }),
                    (1.3, () => view.chase.PressCamera()),
                    (.3, () => view.chase.PressCamera()),
                    (.3, () => view.chase.PressCamera()),
                    (2.6, () => Shot("10-track")),
                    (.25, () => view.chase.PressCamera()),
                    (1, () => Shot("11-chase")),
                    (.3, () => ToTitle()),
                    (.85, () => { Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sceneryShots") >= 0)
            {
                void Circuit(int index)
                {
                    ToTitle();
                    view.SetTimeOfDay("day");
                    stuntTab=true;
                    PickMode("race");
                    PickCourse(index);
                    Launch();
                }
                tour = new (double,Action)[]
                {
                    (5.5,()=>{ view.SetTimeOfDay("day"); PickMode("joyride"); }),
                    (.6,()=>Launch()),
                    (1.2,()=>view.ValleyShot(379)),
                    (1.2,()=>Shot("01-valley-road")),
                    (.25,()=>view.ValleyShot(439,true)),
                    (2.3,()=>Shot("02-cockpit")),
                    (.25,()=>view.SceneryShot(2)),
                    (.75,()=>Shot("03-meadow")),
                    (.25,()=>view.SceneryShot(0)),
                    (.8,()=>Shot("04-hills")),
                    (.25,()=>view.SceneryShot(1)),
                    (.75,()=>Shot("05-water")),
                    (.25,()=>view.SetTimeOfDay("sunset")),
                    (.9,()=>Shot("06-sunset")),
                    (.25,()=>{view.SetTimeOfDay("day");view.SceneryShot(-1);}),
                    (.84,()=>Shot("12-riverfront")),
                    (.25,()=>Circuit(0)),
                    (1.3,()=>view.SceneryShot(3)),
                    (.65,()=>Shot("07-loom")),
                    (.25,()=>view.SceneryShot(4)),
                    (.7,()=>Shot("08-park")),
                    (.25,()=>Circuit(6)),
                    (1.25,()=>view.SceneryShot(3)),
                    (.7,()=>Shot("09-forest")),
                    (.25,()=>Circuit(11)),
                    (1.25,()=>view.SceneryShot(4)),
                    (.7,()=>Shot("10-beach")),
                    (.25,()=>Circuit(10)),
                    (3.9,()=>Shot("11-snow")),
                    (.3,()=>ToTitle()),
                    (.8,()=>{ Debug.Log("Wacky Town: graphics tour complete."); Application.Quit(); })
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-westShots") >= 0)
            {
                tour = new (double,Action)[]
                {
                    (5.5,()=>{view.SetTimeOfDay("day"); PickMode("joyride");}),
                    (.6,()=>Launch()),
                    (1.3,()=>view.WestShot(318)),
                    (1.4,()=>Shot("01-west")),
                    (.26,()=>view.WestShot(407)),
                    (1,()=>Shot("02-summit")),
                    (.26,()=>view.WestShot(474,true)),
                    (.9,()=>Shot("03-tunnel")),
                    (.26,()=>view.WestShot(591)),
                    (1,()=>Shot("04-trestle")),
                    (.26,()=>view.WestOverlook(0)),
                    (.85,()=>Shot("05-cascade")),
                    (.26,()=>view.WestOverlook(1)),
                    (.8,()=>Shot("06-falls")),
                    (.26,()=>view.WestShot(712)),
                    (.9,()=>Shot("07-descent")),
                    (.26,()=>view.WestOverlook(3)),
                    (.85,()=>Shot("08-lower")),
                    (.26,()=>view.WestShot(1008)),
                    (1,()=>Shot("09-arrival")),
                    (.26,()=>view.WestShot(1142)),
                    (1,()=>Shot("10-street")),
                    (.26,()=>view.WestOverlook(2)),
                    (.82,()=>Shot("11-town")),
                    (.26,()=>{view.SetTimeOfDay("sunset");view.WestOverlook(4);}),
                    (.86,()=>Shot("12-clock")),
                    (.26,()=>{view.SetTimeOfDay("night");view.WestShot(836,true,true);}),
                    (1,()=>Shot("13-night")),
                    (.26,()=>{view.SetTimeOfDay("day");view.WestShot(382,false,true);}),
                    (.95,()=>Shot("14-return")),
                    (.26,()=>view.ValleyShot(377)),
                    (.95,()=>Shot("15-east")),
                    (.4,()=>ToTitle()),
                    (.7,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-breezeShots")>=0)
            {
                tour=new (double,Action)[]
                {
                    (5.3,()=>{view.SetTimeOfDay("day");PickMode("joyride");Launch();}),
                    (1.0,()=>{view.CoastShot(1720);view.HarborShot(0);}),
                    (.55,()=>Shot("01-bay")),
                    (2.1,()=>Shot("02-bay")),
                    (.22,()=>view.HarborShot(1)),
                    (.54,()=>Shot("03-sail")),
                    (2.05,()=>Shot("04-sail")),
                    (.22,()=>view.HarborShot(4)),
                    (.6,()=>Shot("05-palms")),
                    (1.83,()=>Shot("06-palms")),
                    (.25,()=>{view.SetTimeOfDay("sunset");view.HarborShot(3);}),
                    (.66,()=>Shot("07-dusk")),
                    (.28,()=>{view.SetTimeOfDay("night");view.HarborShot(2);}),
                    (.61,()=>Shot("08-beacon")),
                    (1.49,()=>Shot("09-beacon")),
                    (1.3,()=>Shot("10-beacon")),
                    (.27,()=>view.HarborShot(3)),
                    (.7,()=>Shot("11-night")),
                    (.26,()=>{view.SetTimeOfDay("day");view.HarborShot(5);}),
                    (.61,()=>Shot("12-mill")),
                    (.34,()=>ToTitle()),
                    (.4,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-mixShots")>=0)
            {
                tour=new (double,Action)[] {
                    (5.3,()=>{view.SetTimeOfDay("day");car="hotdog";PickMode("joyride");Launch();}),
                    (.67,()=>view.PrepareDashboard(1620)),
                    (1.2,()=>view.MixStart()),
                    (.84,()=>view.MixHorn(false)),
                    (.14,()=>{view.CheckDashboard(1);Shot("idle");}),
                    (1.30,()=>view.MixHorn(true)),
                    (.16,()=>view.CheckDashboard(1)),
                    (2.20,()=>view.MixHorn(true)),
                    (.15,()=>{view.CheckDashboard(1);Shot("accelerating");}),
                    (1.33,()=>view.MixFinish(shotFolder)),
                    (.33,()=>ToTitle()),
                    (.45,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})};
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-clearShots")>=0)
            {
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>{view.SetTimeOfDay("day");stuntTab=true;}));
                foreach(string type in new[]{"hotdog","sundae"})
                {
                    steps.Add((.4,()=>{car=type;PickMode("race");PickCourse(0);Launch();}));
                    steps.Add((1.16,()=>view.chase.PressCamera()));
                    steps.Add((.26,()=>view.chase.PressCamera()));
                    steps.Add((.26,()=>view.chase.PressCamera()));
                    steps.Add((3.3,()=>{view.CheckGrid(true);view.TapDashboard(2);}));
                    steps.Add((.13,()=>{view.CheckDashboard(2);view.CheckParticles(true);Shot(type+"-burst");}));
                    steps.Add((.2,()=>{view.CheckParticles(true);Shot(type+"-moving");}));
                    steps.Add((.13,()=>view.chase.PressCamera()));
                    steps.Add((.16,()=>{view.CheckParticles(false);Shot(type+"-chase");}));
                    steps.Add((.42,()=>ToTitle()));
                }
                steps.Add((.42,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-signalShots")>=0)
            {
                tour=new (double,Action)[]{
                    (3,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (1.5,()=>view.SignalShot(9.2,true)),
                    (2.6,()=>Shot("01-red-queue")),
                    (.3,()=>view.MountainCamera(new Vector3(-7,5,-11),new Vector3(7,5,-7))),
                    (.45,()=>Shot("02-red")),
                    (.25,()=>view.SignalShot(17.1)),(.4,()=>Shot("03-clearance")),
                    (.75,()=>Shot("04-green")),
                    (.2,()=>view.MountainCamera(new Vector3(-23,7,-12),new Vector3(5,2,-4))),
                    (2.7,()=>Shot("05-moving")),
                    (.25,()=>{view.SignalShot(6.1);view.MountainCamera(new Vector3(-7,5,-11),new Vector3(7,5,-7));}),
                    (.55,()=>Shot("06-amber")),
                    (.45,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-weatherShots")>=0)
            {
                tour=new (double,Action)[]{
                    (3,()=>{view.SetTimeOfDay("cycle");view.WeatherShot("changing",0);PickMode("joyride");Launch();}),
                    (1.6,()=>view.PlaceNorth(316)),(.65,()=>Shot("01-day")),
                    (.2,()=>view.WeatherShot("changing",91)),(.9,()=>Shot("02-clouds")),
                    (.2,()=>view.WeatherShot("changing",130)),(1.4,()=>Shot("03-rain")),
                    (.2,()=>view.PlaceNorth(596)),(.8,()=>Shot("04-tunnel")),
                    (.2,()=>view.PlaceNorth(2845)),(1.85,()=>Shot("05-snow")),
                    (.2,()=>view.PlaceNorth(3920)),(2,()=>Shot("06-summit")),
                    (.2,()=>{view.WeatherShot("clear",278);view.PlaceNorth(1810);}),(.8,()=>Shot("07-sunset")),
                    (.2,()=>view.WeatherShot("clear",415)),(.7,()=>Shot("08-night")),
                    (.2,()=>{view.WeatherShot("storm",415);view.PlaceNorth(965);}),(.95,()=>Shot("09-night-rain")),
                    (.2,()=>view.WeatherShot("clear",7)),(.65,()=>Shot("10-clear")),
                    (.5,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-boreShots")>=0)
            {
                var pass=new List<(double,Action)> { (4,()=>{view.SetTimeOfDay("day"); PickMode("joyride"); Launch();}) };
                void Approach(int s,bool reverse,int offset)
                {
                    string name=(reverse?"02-south-":"01-north-")+s+"-"+(offset+3);
                    pass.Add((.16,()=>view.PlaceNorth(s,offset,reverse)));
                    pass.Add((.44,()=>Shot(name)));
                }
                foreach(int s in new[]{316,386,435,460,480,500,520,540,566,612,660})
                    Approach(s,false,0);
                foreach(int s in new[]{660,612,580,562,540,520,500,480,460,435,360})
                    Approach(s,true,0);
                foreach(int offset in new[]{-3,3}) Approach(492,false,offset);
                foreach(int s in new[]{943,1204,1328,1705,2285,2845,3435,3924}) Approach(s,false,0);
                pass.Add((.55,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=pass.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-holidayShots")>=0)
            {
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (1.4,()=>view.PlaceNorth(3810)),(.5,()=>view.PlaceNorth(4070)),
                    (1.6,()=>Shot("01-summit")),
                    (.2,()=>view.FestivalCamera(12,4100,true)),(.48,()=>Shot("02-summit-traffic")),
                    (.2,()=>view.MountainCamera(new Vector3(17,2.5f+454,4109),new Vector3(22,455,4131))),(.5,()=>Shot("03-summit-walk")),
                    (.25,()=>view.MarketShot(-94,4944,Math.PI)),(.45,()=>view.FestivalCamera(-94,5012,false)),(.5,()=>Shot("04-pass")),
                    (.3,()=>view.MarketShot(135,5190,-Math.PI/2)),(1.7,()=>Shot("05-market")),
                    (.25,()=>view.FestivalCamera(86,5190,true)),(.45,()=>Shot("06-main-street")),
                    (.3,()=>view.MountainCamera(new Vector3(61,405,5187),new Vector3(85,403.5f,5184))),(.6,()=>Shot("07-shoppers")),
                    (.25,()=>view.MountainCamera(new Vector3(112,409,5191),new Vector3(84,406,5190))),(.5,()=>Shot("08-market-day")),
                    (.3,()=>view.SetTimeOfDay("night")),(1.25,()=>Shot("09-market-night")),
                    (.2,()=>view.FestivalCamera(70,5126,true)),(.45,()=>Shot("10-night-traffic")),
                    (.2,()=>view.MountainCamera(new Vector3(102,406,5127),new Vector3(65,405,5128))),(.55,()=>Shot("11-night-walk")),
                    (.6,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-summitRaceShots")>=0)
            {
                void StartTrip(string id)
                {
                    int index=listedIds.IndexOf(id);
                    if(index<0) throw new InvalidOperationException("Missing route "+id);
                    PickCourse(index);
                    Launch();
                }
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);stuntTab=false;PickMode("race");}),
                    (.6,()=>menu.ScrollToLastCourse()),(.6,()=>Shot("01-courses")),
                    (.25,()=>StartTrip("north-star-express")),
                    (1.8,()=>{view.FestivalRaceCheck();Shot("02-express-grid");}),
                    (2.2,()=>{view.tourHolidayGas=true;}),(2.1,()=>Shot("03-express-start")),
                    (.3,()=>{view.tourHolidayGas=false;ToTitle();}),(.5,()=>{view.SetTimeOfDay("sunset");stuntTab=false;PickMode("race");StartTrip("summit-sleigh-run");}),
                    (1.7,()=>{view.FestivalRaceCheck();Shot("04-sleigh-grid");}),
                    (2.25,()=>{view.tourHolidayGas=true;}),(1.65,()=>Shot("05-sleigh-start")),
                    (.25,()=>{view.tourHolidayGas=false;ToTitle();}),(.6,()=>{view.SetTimeOfDay("night");stuntTab=false;PickMode("clock");StartTrip("north-star-express");}),
                    (1.65,()=>{view.FestivalRaceCheck();Shot("06-express-clock");}),
                    (.3,()=>ToTitle()),(.6,()=>{stuntTab=false;PickMode("clock");StartTrip("summit-sleigh-run");}),
                    (1.6,()=>{view.FestivalRaceCheck();Shot("07-sleigh-clock");}),
                    (.55,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-marketShots")>=0)
            {
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (3,()=>view.PlaceNorth(5785)),(.8,()=>Shot("01-junction")),
                    (.3,()=>view.MarketShot(151,5818,Math.PI/2)),(.75,()=>Shot("02-connector")),
                    (.3,()=>view.MarketShot(WackyTown.Town.MarketRoad.Lane(5354),5354,-.32)),(.7,()=>Shot("03-approach")),
                    (.3,()=>view.MarketShot(175,5190,-Math.PI/2)),(.75,()=>Shot("04-street")),
                    (.3,()=>view.MarketShot(32.5,5171,0)),(.75,()=>Shot("05-lane")),
                    (.3,()=>view.MountainCamera(new Vector3(162,472,5040),new Vector3(87,419,5175))),(.9,()=>Shot("06-festival")),
                    (.2,()=>{view.SetTimeOfDay("night");view.MountainCamera(new Vector3(84,413,5190),new Vector3(80,425,5236));}),
                    (.8,()=>Shot("07-wheel")),(2.3,()=>Shot("08-wheel-turn")),
                    (.3,()=>view.MountainCamera(new Vector3(136,430,5083),new Vector3(84,421,5175))),(.8,()=>Shot("09-market")),
                    (.3,()=>view.MarketShot(63,5190,Math.PI/2)),(.65,()=>Shot("10-return")),
                    (.3,()=>{view.WeatherShot("storm",120);view.MountainCamera(new Vector3(45,419,5093),new Vector3(90,422,5160));}),
                    (1.7,()=>Shot("11-snow")),
                    (.6,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-ribbonShots")>=0)
            {
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");stuntTab=true;PickMode("race");}),
                    (.6,()=>menu.ScrollToLastCourse()),(.7,()=>Shot("01-course")),
                    (.2,()=>PickCourse(listedIds.IndexOf(RibbonRush.Id))),(.7,()=>Launch()),
                    (1.45,()=>Shot("02-grid")),(4.3,()=>view.CheckGrid(true)),(2.1,()=>Shot("03-run")),
                    (.3,()=>view.RibbonShot(0)),(.55,()=>Shot("04-bow")),
                    (1.5,()=>view.RibbonShot(1)),(.6,()=>Shot("05-descent")),
                    (.25,()=>view.RibbonShot(2)),(.6,()=>Shot("06-loop")),
                    (.25,()=>view.RibbonShot(3)),(.55,()=>Shot("07-gap")),
                    (.25,()=>ToTitle()),(.65,()=>{stuntTab=true;PickMode("clock");PickCourse(listedIds.IndexOf(RibbonRush.Id));Launch();}),
                    (1.6,()=>Shot("08-clock")), (.6,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-noelShots")>=0)
            {
                void Road(int s,bool back=false)
                {
                    view.SetChase(true);view.PlaceNorth(s,0,back);
                }
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day");view.WeatherShot("clear",0);PickMode("joyride");Launch();}),
                    (2.9,()=>Road(4200)),(.85,()=>Shot("01-gate")),
                    (.2,()=>Road(4400)),(.6,()=>Shot("02-forest")),
                    (.2,()=>Road(4720)),(.65,()=>Shot("03-tunnel")),
                    (.2,()=>Road(4832)),(.65,()=>Shot("04-reveal")),
                    (.2,()=>Road(4910)),(.65,()=>Shot("05-bridge")),
                    (.2,()=>Road(5000)),(2.8,()=>Shot("05a-parked")),
                    (.2,()=>{view.NorthSeat(true);Road(4924);}),(.78,()=>Shot("05b-driver")),
                    (.2,()=>{view.NorthSeat(false);Road(5290);}),(.65,()=>Shot("06-descent")),
                    (.2,()=>Road(5740)),(.65,()=>Shot("07-arrival")),
                    (.2,()=>Road(5170,true)),(.65,()=>Shot("08-return")),
                    (.2,()=>Road(4848,true)),(.65,()=>Shot("09-south")),
                    (.2,()=>view.MountainCamera(new Vector3(-163,536,4870),new Vector3(5,452,5088))),(.65,()=>Shot("10-valley")),
                    (.2,()=>view.MountainCamera(new Vector3(200,455,4915),new Vector3(95,413,5048))),(.65,()=>Shot("11-train")),
                    (.2,()=>{view.SetTimeOfDay("night");view.MountainCamera(new Vector3(-55,479,5030),new Vector3(84,420,5150));}),(.95,()=>Shot("12-lights")),
                    (.2,()=>view.MountainCamera(new Vector3(-159,521,4870),new Vector3(-43,471,5040))),(.8,()=>Shot("13-night")),
                    (.2,()=>view.MountainCamera(new Vector3(79,412,5777),new Vector3(104,409,5821))),(.8,()=>Shot("14-square")),
                    (.2,()=>{view.WeatherShot("storm",130);view.MountainCamera(new Vector3(57,421,5075),new Vector3(96,419,5152));}),
                    (2,()=>Shot("15-snow")),
                    (.5,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-mountainShots")>=0)
            {
                void North(int s,double x=0,bool back=false)
                {
                    view.SetChase(true); view.PlaceNorth(s,x,back);
                }
                tour=new (double,Action)[]{
                    (4,()=>{view.SetTimeOfDay("day"); PickMode("joyride");Launch();}),
                    (1.65,()=>North(308)),(.65,()=>Shot("01-gateway")),
                    (.22,()=>North(546)),(.65,()=>Shot("02-bore")),
                    (.22,()=>North(812)),(.65,()=>Shot("03-crossing")),
                    (.22,()=>North(1042)),(.65,()=>Shot("04-juniper")),
                    (.22,()=>North(1830)),(.65,()=>Shot("05-viaduct")),
                    (.22,()=>North(2280,-26)),(.65,()=>Shot("06-offroad")),
                    (.22,()=>North(3482,-6.6)),(.63,()=>Shot("06a-lookout-north")),
                    (.22,()=>North(3501,-6.6,true)),(.63,()=>Shot("06b-lookout-south")),
                    (.22,()=>North(3497,-245,true)),(.28,()=>Shot("07-lookout")),
                    (1.8,()=>Shot("07b-parked-view")),
                    (.2,()=>North(3524,-50)),(.48,()=>Shot("07c-return")),
                    (.22,()=>North(3990)),(.65,()=>Shot("08-summit")),
                    (.22,()=>view.MountainCamera(new Vector3(-203,390,2934),new Vector3(-70,332,3040))),(.55,()=>Shot("09-bridge")),
                    (.22,()=>view.MountainCamera(new Vector3(-146,425,3491),new Vector3(-64,157,2390))),(.55,()=>Shot("10-valley")),
                    (.22,()=>view.MountainCamera(new Vector3(160,558,3920),new Vector3(5,470,4100))),(.55,()=>Shot("11-city")),
                    (.22,()=>view.CoastShot(888)),(.65,()=>Shot("12-canyon")),
                    (.3,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-menuShots")>=0)
            {
                void Check(string label)
                {
                    Canvas.ForceUpdateCanvases();
                    foreach(var t in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshProUGUI>())
                    {
                        if(!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue;
                        if(t.isTextOverflowing || t.textBounds.size.y>t.rectTransform.rect.height+3 || t.textBounds.size.x>t.rectTransform.rect.width+4)
                            Debug.Log("Layout check "+label+" "+t.transform.parent.name+"/"+t.name+" "+t.preferredHeight+" vs "+t.rectTransform.rect.height+" "+t.text);
                    }
                    Shot(label);
                }
                tour=new (double,Action)[]{
                    (3,()=>view.SetTimeOfDay("day")),(1.7,()=>Check("01-title")),
                    (.2,()=>PickMode("race")),(.68,()=>Check("02-races")),
                    (.2,()=>menu.ScrollToLastCourse()),(.4,()=>Check("03-races-end")),
                    (.2,()=>{stuntTab=true;ShowCourses();}),(.65,()=>Check("04-parks")),
                    (.2,()=>menu.ScrollToLastCourse()),(.4,()=>Check("05-parks-end")),
                    (.2,()=>PickCourse(0)),(.8,()=>Check("06-garage")),
                    (.2,()=>ShowTab(true)),(.55,()=>Check("07-upgrades")),
                    (.16,()=>{car="zippy";view.ShowcaseCar(car);ShowTab(false);}),(.35,()=>Check("06b-zippy")),
                    (.16,()=>ShowTab(true)),(.35,()=>Check("07b-zippy")),
                    (.16,()=>{car="sundae";view.ShowcaseCar(car);ShowTab(false);}),(.35,()=>Check("06c-sundae")),
                    (.16,()=>ShowTab(true)),(.35,()=>Check("07c-sundae")),
                    (.16,()=>{car="hotdog";view.ShowcaseCar(car);ShowTab(false);}),(.35,()=>Check("06d-hotdog")),
                    (.16,()=>ShowTab(true)),(.35,()=>Check("07d-hotdog")),
                    (.2,()=>{car="jumper";ToTitle();stuntTab=false;PickMode("clock");}),(.65,()=>Check("08-clock")),
                    (.2,()=>{ToTitle();ShowSettings();}),(.7,()=>Check("09-settings")),
                    (.2,()=>menu.OnGraphicsPage()),(.5,()=>Check("10-graphics")),
                    (.2,()=>{CloseSettings();PickMode("joyride");Launch();}), (1,()=>Pause()),
                    (.7,()=>Check("11-pause")),
                    (.2,()=>{Resume();view.ResultPreview();}),(.68,()=>Check("12-results")),
                    (.18,()=>view.ClockPreview()),(.4,()=>Check("13-clock-results")),
                    (.45,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-dashboardShots")>=0)
            {
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>view.SetTimeOfDay("day")));
                foreach(string type in new[]{"hotdog","jumper","sundae","zippy"})
                {
                    steps.Add((.29,()=>{car=type; PickMode("joyride"); Launch();}));
                    steps.Add((.5,()=>view.PrepareDashboard(type=="zippy"?942:type=="jumper"?453:1620)));
                    steps.Add((1.38,()=>Shot(type+"-seat")));
                    steps.Add((.19,()=>view.TapDashboard(1)));
                    steps.Add((.13,()=>{view.CheckDashboard(1);if(type=="hotdog") Shot("squeeze");}));
                    steps.Add((.34,()=>view.TapDashboard(2)));
                    steps.Add((.16,()=>{view.CheckDashboard(2);view.CheckParticles(true);Shot(type+"-special");}));
                    steps.Add((.42,()=>ToTitle()));
                }
                steps.Add((.29,()=>{view.SetTimeOfDay("night");car="hotdog";PickMode("joyride");Launch();}));
                steps.Add((.42,()=>view.PrepareDashboard(1689)));
                steps.Add((.75,()=>{view.CheckDashboard(0,1);Shot("lights-auto");}));
                steps.Add((.26,()=>view.TapDashboard(0)));
                steps.Add((.4,()=>{view.CheckDashboard(0,2);Shot("lights-on");}));
                steps.Add((.26,()=>view.TapDashboard(0)));
                steps.Add((.4,()=>{view.CheckDashboard(0,0);Shot("lights-off");}));
                steps.Add((.26,()=>view.TapDashboard(0)));
                steps.Add((.33,()=>{view.CheckDashboard(0,1);ToTitle();}));
                steps.Add((.4,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-dashRaceShots")>=0)
            {
                tour=new (double,Action)[] {
                    (5.3,()=>{view.SetTimeOfDay("day");car="zippy";stuntTab=true;PickMode("race");PickCourse(0);Launch();}),
                    (1.15,()=>view.chase.PressCamera()),(.24,()=>view.chase.PressCamera()),(.24,()=>view.chase.PressCamera()),
                    (.48,()=>{Shot("race-seat");view.TapDashboard(2);}),
                    (.17,()=>view.CheckGrid(false)),
                    (.26,()=>view.TapDashboard(1)),(.11,()=>view.CheckDashboard(1)),
                    (2.94,()=>{view.CheckGrid(true);view.TapDashboard(2);}),(.22,()=>{view.CheckDashboard(2);Shot("race-nitro");}),
                    (.52,()=>view.TapDashboard(0)),(.41,()=>{view.CheckDashboard(0,2);Shot("race-beam");}),
                    (.32,()=>view.chase.PressCamera()),(.75,()=>Shot("race-chase")),
                    (.3,()=>ToTitle()),(.42,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})};
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-vistaShots")>=0)
            {
                int frame=0;
                double start=0;
                void CheckMirror(string name,int count)
                {
                    int found=0;
                    foreach(var cam in Resources.FindObjectsOfTypeAll<Camera>())
                        if(cam.name.StartsWith("Side mirrors | "))
                        {
                            found++;
                            var rt=cam.targetTexture;
                            Debug.Log($"[Mirror] {name} {cam.name} {rt.width}x{rt.height} ready={rt.IsCreated()}");
                            if(!rt.IsCreated()) Debug.LogError("Mirror test failed, rear texture missing");
                        }
                    if(found!=count) Debug.LogError($"Mirror test failed at {name}, cameras {found} expected {count}");
                    else Debug.Log($"[Mirror] {name} count={found}");
                    Shot(name);
                }
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>{view.SetTimeOfDay("day");car="zippy";PickMode("joyride");Launch();}));
                steps.Add((.75,()=>view.CoastShot(1620,true)));
                foreach(string tier in new[]{"high","medium","low"})
                {
                    steps.Add((.3,()=>{ScenicGraphics.Apply(tier);view.SetSkyQuality(tier);}));
                    steps.Add((.84,()=>{frame=Time.frameCount;start=Time.realtimeSinceStartupAsDouble;}));
                    steps.Add((2.53,()=>
                    {
                        double dt=Time.realtimeSinceStartupAsDouble-start;
                        Debug.Log($"[Mirror] {tier} {Time.frameCount-frame} frames over {dt:F3}s mean={(Time.frameCount-frame)/dt:F1} fps");
                        CheckMirror("mirror-"+tier,1);
                    }));
                }
                steps.Add((.24,()=>{ScenicGraphics.Apply();view.SetSkyQuality(ScenicGraphics.Tier);view.ValleyShot(453,true,true);}));
                steps.Add((.65,()=>CheckMirror("steer",1)));
                steps.Add((.33,()=>{view.ValleyShot(453,false);}));
                steps.Add((.57,()=>CheckMirror("chase",0)));
                steps.Add((.28,()=>{ToTitle();stuntTab=true;PickMode("race");PickCourse(0);Launch();}));
                steps.Add((1.26,()=>view.chase.PressCamera()));
                steps.Add((.24,()=>view.chase.PressCamera()));
                steps.Add((.24,()=>view.chase.PressCamera()));
                steps.Add((1.37,()=>CheckMirror("starting-grid",1)));
                steps.Add((1.21,()=>CheckMirror("racers",1)));
                steps.Add((.27,()=>view.chase.PressCamera()));
                steps.Add((.62,()=>CheckMirror("race-chase",0)));
                steps.Add((.38,()=>ToTitle()));
                steps.Add((.46,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-cabinShots")>=0)
            {
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>view.SetTimeOfDay("day")));
                foreach(string type in new[]{"jumper","zippy","sundae","hotdog"})
                {
                    steps.Add((.32,()=>{car=type;PickMode("joyride");Launch();}));
                    steps.Add((.45,()=>view.CoastShot(1620,true)));
                    steps.Add((2.42,()=>Shot(type+"-driver")));
                    steps.Add((.21,()=>view.CoastShot(942,true)));
                    steps.Add((.67,()=>Shot(type+"-bridge")));
                    steps.Add((.26,()=>ToTitle()));
                }
                steps.Add((.28,()=>{view.SetTimeOfDay("night");PickMode("joyride");Launch();}));
                steps.Add((.38,()=>view.CoastShot(1689,true)));
                steps.Add((1.65,()=>Shot("night-cockpit")));
                steps.Add((.24,()=>ToTitle()));
                steps.Add((.43,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(), "-coastProfile")>=0)
            {
                int frame=0;
                double time=0;
                var steps=new List<(double,Action)>();
                steps.Add((5.3,()=>{view.SetTimeOfDay("day");PickMode("joyride");Launch();}));
                steps.Add((1.3,()=>view.CoastShot(1620)));
                foreach(string tier in new[]{"high","medium","low"})
                {
                    steps.Add((.3,()=>{ScenicGraphics.Apply(tier);view.SetSkyQuality(tier);}));
                    steps.Add((1.5,()=>{frame=Time.frameCount;time=Time.realtimeSinceStartupAsDouble;}));
                    steps.Add((3.4,()=>
                    {
                        double dt=Time.realtimeSinceStartupAsDouble-time;
                        Debug.Log($"[Cove FPS] {tier} {Time.frameCount-frame} frames over {dt:F3}s mean={(Time.frameCount-frame)/dt:F1} fps");
                        Shot("profile-"+tier);
                    }));
                }
                steps.Add((.6,()=>{ScenicGraphics.Apply();ToTitle();}));
                steps.Add((.4,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-canyonShots") >= 0)
            {
                tour=new (double,Action)[]
                {
                    (5.3,()=>{view.SetTimeOfDay("day");ShowSettings();menu.OnGraphicsPage();}),
                    (.82,()=>Shot("01-options")),
                    (.25,()=>{CloseSettings();PickMode("joyride");Launch();}),
                    (2.6,()=>view.CoastShot(692)),
                    (.88,()=>Shot("02-canyon")),
                    (.26,()=>view.CoastShot(770,true)),
                    (.83,()=>Shot("03-tunnel")),
                    (.23,()=>view.CoastShot(876)),
                    (.92,()=>Shot("04-highway")),
                    (.24,()=>view.CoastShot(942)),
                    (.86,()=>Shot("05-bridge")),
                    (.26,()=>view.CoveLook(0)),
                    (.66,()=>Shot("06-gorge")),
                    (.26,()=>view.CoastShot(1117)),
                    (.81,()=>Shot("07-mesas")),
                    (.26,()=>view.CoveLook(1)),
                    (.7,()=>Shot("08-arch")),
                    (.25,()=>view.CoastShot(1470)),
                    (.94,()=>Shot("09-descent")),
                    (.25,()=>view.CoastShot(1530)),
                    (.91,()=>Shot("10-gate")),
                    (.24,()=>view.CoastShot(1622)),
                    (1,()=>Shot("11-cove")),
                    (.25,()=>view.CoveLook(2)),
                    (.76,()=>Shot("12-port")),
                    (.25,()=>{view.SetTimeOfDay("sunset");view.CoveLook(3);}),
                    (.8,()=>Shot("13-pier")),
                    (.3,()=>{view.SetTimeOfDay("day");ScenicGraphics.Apply("low");view.SetSkyQuality("low");view.CoastShot(876);}),
                    (.93,()=>Shot("14-low")),
                    (.25,()=>{ScenicGraphics.Apply("high");view.SetSkyQuality("high");ToTitle();PickMode("race");}),
                    (.56,()=>menu.ScrollToLastCourse()),
                    (.65,()=>Shot("15-events")),
                    (.25,()=>{PickCourse(listedIds.IndexOf("ribbon-run"));Launch();}),
                    (.94,()=>Shot("16-grid")),
                    (.28,()=>{ToTitle();ScenicGraphics.Apply();}),
                    (.51,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trafficShots") >= 0)
            {
                tour = new (double,Action)[]
                {
                    (5.5,()=>{view.SetTimeOfDay("day"); PickMode("joyride"); Launch();}),
                    (2.6,()=>view.WestShot(590)),
                    (1,()=>Shot("01-traffic")),
                    (.2,()=>view.LinkCamera(3)),
                    (.7,()=>Shot("02-bridge")),
                    (.3,()=>view.WestShot(1140)),
                    (1,()=>view.LinkCamera(0)),
                    (.5,()=>Shot("03-promenade")),
                    (.3,()=>view.LinkCamera(1)),
                    (.5,()=>Shot("04-pine")),
                    (.3,()=>view.LinkCamera(2)),
                    (.5,()=>Shot("05-main")),
                    (.25,()=>{ToTitle(); PickMode("race");}),
                    (.6,()=>menu.ScrollToLastCourse()),
                    (.8,()=>Shot("06-courses")),
                    (.3,()=>{PickCourse(listedIds.IndexOf("pine-express")); Launch();}),
                    (1.2,()=>Shot("07-express")),
                    (3.9,()=>Shot("08-start")),
                    (.3,()=>{ToTitle(); PickMode("race"); PickCourse(listedIds.IndexOf("summit-return")); Launch();}),
                    (1.4,()=>Shot("09-return")),
                    (3.8,()=>Shot("10-summit")),
                    (.4,()=>ToTitle()),
                    (.5,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();})
                };
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-abilityShots") >= 0)
            {
                var steps = new List<(double,Action)>();
                steps.Add((5.5,()=>{view.SetTimeOfDay("day");stuntTab=true;}));
                foreach (string type in new[]{"zippy","sundae","jumper","hotdog"})
                {
                    steps.Add((.35,()=>{car=type; PickMode("race"); PickCourse(0); Launch();}));
                    steps.Add((1.25,()=>view.SpecialShot()));
                    steps.Add((type=="sundae"?.23:.54,()=>Shot(type+"-burst")));
                    steps.Add((1.14,()=>Shot(type+"-meter")));
                    steps.Add((.4,()=>ToTitle()));
                }
                steps.Add((.7,()=>{Debug.Log("Wacky Town: graphics tour complete.");Application.Quit();}));
                tour=steps.ToArray();
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-checkDisplay") >= 0)
            {
                var steps = new List<(double, Action)>(tour);
                steps.InsertRange(steps.Count - 1, new (double, Action)[]
                {
                    (.3, () => { ShowSettings(); PickSetting(DisplayKey, "fullscreen"); }),
                    (1, () => CheckScreen("12-fullscreen")),
                    (.3, () => PickSetting(DisplayKey, "windowed")),
                    (1, () => CheckScreen("13-windowed"))
                });
                tour = steps.ToArray();
            }
            tourStep = 0;
            tourWait = tour[0].wait;
        }

        // The tour (-shots <folder>): each step waits, then acts. A picture is taken on a step of its own, a frame or more before the next
        // screen is put up, as a picture is taken at the end of its frame.
        void StartTourIfAsked()
        {
            string graphics = GraphicsTourFolder();
            if (graphics != null) { StartGraphicsTour(graphics); return; }
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-shots") shotFolder = args[i + 1];
            if (shotFolder == null) return;
            // The title waits eight seconds, so the town has loaded and lit up behind it. Each car in the garage is shown in turn (a car
            // step later, the camera has turned on), and back to the first. The joyride is caught with its opening tip up and again
            // later; a checkpoint race in its countdown, at GO and under way; Beat the Clock under way; and the title again at the end.
            string firstCar = car;
            var steps = new List<(double, Action)>
            {
                (8.0, () => Shot("01-title")),
                (0.3, () => PickMode("race")),
                (1.6, () => Shot("02-courses-town")),
                (0.3, () => { tourStuntTab = stuntTab; ShowCourseTab(true); }),
                (1.2, () => Shot("03-courses-stunt-park")),
                (0.3, () => { ShowCourseTab(tourStuntTab); ToTitle(); PickMode("joyride"); }),
                (2.5, () => Shot("04-garage-car-" + car)),
                (0.3, () => ShowTab(true)),
                (1.2, () => Shot("05-garage-upgrades")),
                (0.3, () => { ShowTab(false); ChangeCar(1); }),
            };
            for (int k = 1; k < PlayerCars().Length; k++)
            {
                steps.Add((2.0, () => Shot("04-garage-car-" + car)));
                steps.Add((0.3, () => ChangeCar(1)));
            }
            steps.AddRange(new (double, Action)[]
            {
                (0.3, () => { if (car != firstCar) ChangeCar(1); ToTitle(); ShowSettings(); }),
                (1.2, () => Shot("06-settings")),
                (0.3, () => { CloseSettings(); PickMode("joyride"); Launch(); }),
                (2.5, () => Shot("07-driving-tip")),
                (4.5, () => Shot("08-driving")),
                (0.3, () => Pause()),
                (1.2, () => Shot("09-pause")),
                (0.3, () => { view.SetPaused(false); ToTitle(); tourStuntTab = stuntTab; stuntTab = false; PickMode("race"); PickCourse(0); Launch(); }),
                (1.5, () => Shot("10-race-countdown")),
                (2.6, () => Shot("11-race-go")),
                (4.0, () => Shot("12-race")),
                (0.3, () => { ToTitle(); PickMode("clock"); PickCourse(0); Launch(); }),
                (8.0, () => Shot("13-beat-the-clock")),
                (0.3, () => { ToTitle(); stuntTab = tourStuntTab; }),
                (5.0, () => Shot("14-title-again")),
                (1.5, () => { Debug.Log("Wacky Town: the screenshot tour is done."); Application.Quit(); }),
            });
            tour = steps.ToArray();
            tourStep = 0;
            tourWait = tour[0].wait;
            Debug.Log("Wacky Town: the screenshot tour has begun; its pictures go to " + shotFolder);
        }

        // A tour picture, named for its step, the window's size and the build, so pictures from different runs can sit side by side.
        void Shot(string name)
        {
            string build = Application.buildGUID;
            string id = string.IsNullOrEmpty(build) ? "editor" : build.Substring(0, Math.Min(8, build.Length));
            SaveShot(shotFolder, name + "_" + UnityEngine.Screen.width.ToString(CultureInfo.InvariantCulture) + "x" +
                                 UnityEngine.Screen.height.ToString(CultureInfo.InvariantCulture) + "_" + id);
        }

        void Tour(float dt)
        {
            tourWait -= dt;
            if (tourWait > 0) return;
            Action act = tour[tourStep].act;
            tourStep++;
            if (tourStep < tour.Length) tourWait = tour[tourStep].wait;
            else tourStep = -1;
            act();
        }

        static Vector3 GameToUnity(double x, double y, double z)
        {
            return new Vector3((float)x, (float)y, (float)-z);
        }

        // The colour of a car: the colour the player chose for the player's car, or the car's own colour.
        string ColourOf(string type)
        {
            string chosen = PlayerPrefs.GetString(ColourKey + type, "");
            string[] choices = Garage.ColourChoices(type);
            return Array.IndexOf(choices, chosen) >= 0 ? chosen : choices[0];
        }

        string ChosenCar()
        {
            string saved = PlayerPrefs.GetString(CarKey, "jumper");
            return Array.IndexOf(PlayerCars(), saved) >= 0 ? saved : "jumper";
        }

        // PLAYER_CARS in vehicles.js: the four cars the player can drive
        static string[] PlayerCars()
        {
            return new[] { "jumper", "zippy", "sundae", "hotdog" };
        }

        // The buttons need an event system in the scene. One is made if the scene has none.
        // The menus' clicks and taps need an event system. With the new Input System switched on, the old StandaloneInputModule reads
        // UnityEngine.Input, which then throws, so the menus take no clicks: the Input System's own UI module is used instead. The object is
        // built switched off and switched on once both parts are on it, so the module finds its default UI actions as it starts.
        static void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.SetActive(false);
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            go.SetActive(true);
        }
    }
}
