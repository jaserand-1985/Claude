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
            StartTourIfAsked();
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
            if (tourStep >= 0) Tour(Time.unscaledDeltaTime);
            // F12 saves a picture of the screen in Pictures\Wacky Town
            if (DriveInput.PressedThisFrame(KeyCode.F12)) SaveShot(PicturesFolder(), "Wacky Town " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture));
            // ui.js: F goes full screen and back on every screen (the browser's full screen; here the window's, since a desktop build has no page).
            // UnityEngine.Screen, as Screen here is the front end's own enum.
            if (DriveInput.PressedThisFrame(KeyCode.F)) UnityEngine.Screen.fullScreen = !UnityEngine.Screen.fullScreen;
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
        void PickSetting(string key, string choice)
        {
            GameSettings.Set(key, choice);
            if (key == GameSettings.Units) view.SetKmH(GameSettings.KmH);
            if (key == GameSettings.TimeOfDay) view.SetTimeOfDay(choice);
            if (key == GameSettings.Quality) view.SetSkyQuality(choice);
            menu.ShowSettings(SettingLines());
        }

        // The settings as the screen shows them: each one's label, its choices with their words, and the choice that is on. Steering
        // (buttons or tilt) is left off the screen until tilt steering is ported, as it changes nothing yet; it stays saved.
        MenuView.SettingLine[] SettingLines()
        {
            var keys = new List<string>(GameSettings.Keys());
            keys.Remove(GameSettings.Steering);
            var lines = new MenuView.SettingLine[keys.Count];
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

        // The tour (-shots <folder>): each step waits, then acts. A picture is taken on a step of its own, a frame or more before the next
        // screen is put up, as a picture is taken at the end of its frame.
        void StartTourIfAsked()
        {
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
