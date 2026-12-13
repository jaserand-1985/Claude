using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WackyTown.Driving;

namespace WackyTown.Game
{
    // The front end (main.js's flow): the title, the course list, the garage, the drive, the pause and the results. TownView owns it and
    // calls Frame each frame. Behind the menus the camera circles the town, or the garage's car, as main.js's OrbitCam does.
    //
    // Units: the game's numbers are in the game's frame, whose z is Unity's turned round. Points are converted where they meet the camera.
    public sealed class FrontEnd
    {
        public enum Screen { Title, Courses, Garage, Playing, Paused, Results }

        const string CarKey = "wt.car";               // PlayerPrefs: the car the player chose
        const string ColourKey = "wt.colour.";        // PlayerPrefs: the colour chosen for a car (ColourKey + the car's name)
        const double GarageX = -30, GarageZ = 0;      // where the garage's car stands (main.js showPreview)
        const double TitleX = -30, TitleZ = -30;      // what the title's camera circles (main.js orbitTitle)

        readonly TownView view;
        readonly IGameStore store;
        readonly MenuView menu;
        string mode = "joyride";     // what the player picked: "joyride", "race" or "clock"
        TownCourse course;           // the course of a race or of Beat the Clock
        string car = "jumper";       // the car the player drives
        bool garageUpgrades;         // the garage is on its upgrades page (it stays there between visits, as ui.js does)
        double orbitAngle;           // the camera's turn behind the menus, kept from one screen to the next
        double time;                 // seconds since the front end began: the garage's car sways with it

        public Screen Current { get; private set; }

        public FrontEnd(TownView view, IGameStore store)
        {
            this.view = view;
            this.store = store;
            car = ChosenCar();
            view.PlayerCar = car;
            view.ColourOf = (type) => ColourOf(type);
            EnsureEventSystem();
            menu = new MenuView();
            menu.OnMode = PickMode;
            menu.OnCourse = PickCourse;
            menu.OnBack = Back;
            menu.OnLaunch = Launch;
            menu.OnCar = ChangeCar;
            menu.OnColour = PickColour;
            menu.OnBuy = Buy;
            menu.OnTab = ShowTab;
            menu.OnResume = Resume;
            menu.OnRestart = Restart;
            menu.OnQuit = ToTitle;
        }

        // The game opens on the title screen.
        public void Begin()
        {
            ToTitle();
        }

        // Each frame: the pause key, then the camera and the garage's car while the menus are up.
        public void Frame(float dt)
        {
            time += dt;
            if (Current == Screen.Playing || Current == Screen.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                {
                    if (Current == Screen.Playing) Pause();
                    else Resume();
                }
            }
            switch (Current)
            {
                case Screen.Title:
                case Screen.Courses:
                    Orbit(GameToUnity(TitleX, 4, TitleZ), 78, 34, 0.045, dt);
                    break;
                case Screen.Garage:
                    Orbit(GameToUnity(GarageX, 1.0, GarageZ), 8.2, 2.2, 0.22, dt);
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
            TownCourse[] all = TownCourses.All();
            var lines = new List<string>();
            foreach (TownCourse c in all) lines.Add(CourseLine(c));
            menu.ShowCourses(mode == "clock" ? "Beat the Clock" : "Checkpoint Race", all, lines);
        }

        void PickCourse(TownCourse picked)
        {
            course = picked;
            ShowGarage();
        }

        void ShowGarage()
        {
            Current = Screen.Garage;
            view.SetChase(false);
            RefreshGarage();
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
        }

        // Let's go!, and Start over, and Go again: the chosen drive starts with the chosen car, its colour and its upgrades.
        void Launch()
        {
            Current = Screen.Playing;
            menu.HideAll();
            view.PlayerCar = car;
            if (mode == "joyride") view.PlayJoyride();
            else view.PlayRace(course.Id, mode == "clock" ? RaceKind.Clock : RaceKind.Race);
        }

        void Restart()
        {
            Launch();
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
        }

        void PickColour(string hex)
        {
            PlayerPrefs.SetString(ColourKey + car, hex);
            RefreshGarage();
        }

        void Buy(string id)
        {
            Garage.Buy(store, car, id);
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
                          + " (Q: use it any time, and half full does half as much)",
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

        // One course's card: its name and blurb, its checkpoints (and its clock), and the player's best time and win.
        string CourseLine(TownCourse c)
        {
            string kind = mode == "clock" ? "clock" : "race";
            string meta = c.Checkpoints.Length.ToString(CultureInfo.InvariantCulture) + " checkpoints";
            if (mode == "clock") meta += " · " + c.Clock.ToString(CultureInfo.InvariantCulture) + "s on the clock";
            double? best = store.GetBest("best." + c.Id + "." + kind);
            string medal = best.HasValue ? "Best " + HudFormat.Time(best.Value) : "Not driven yet";
            if (mode != "clock" && store.GetFlag("win." + c.Id)) medal += " · Won!";
            return "<b>" + c.Name + "</b>\n<size=70%>" + c.Blurb + "</size>\n<size=62%>" + meta + "</size>\n<size=62%>" + medal + "</size>";
        }

        // ---- the camera and the car

        // main.js's OrbitCam: the camera circles a point at a radius and a height, turning at a speed. The angle is kept between screens.
        void Orbit(Vector3 target, double radius, double height, double speed, float dt)
        {
            orbitAngle += dt * speed;
            view.SetMenuFocus(target);
            Camera cam = view.MainCamera;
            if (cam == null) return;
            // the game's z is Unity's turned round, so a circle in the game's frame is a circle with its z sign flipped here
            cam.transform.position = target + new Vector3((float)(Math.Sin(orbitAngle) * radius), (float)height, (float)(-Math.Cos(orbitAngle) * radius));
            cam.transform.LookAt(target);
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
        static void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            }
        }
    }
}
