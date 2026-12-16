using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WackyTown.Driving;
using WackyTown.Plush;
using WackyTown.Tracks;
using WackyTown.Town;

namespace WackyTown.Game
{
    // The town of Wacky Town Rampage, drawn in Unity. It builds the town as town.js does (TownBuilder, with the town's layout
    // and seed 7), then draws it every frame: each chunk at its level of detail, the chunks' contact shadows, the instanced trees,
    // lamps and traffic lights at full detail, the countryside, the ferris wheels with their gondolas, and the cars of traffic
    // (TrafficView). The town is in the
    // game's frame, so it is mirrored into Unity's as the stunt track is (see TownFrame).
    //
    // The chunks, the countryside and the wheels use the fabric material. The pieces and the gondolas use a second copy of it,
    // with instancing and the PLUSH_TINT keyword, which reads each copy's colour from _PlushInstanceColour.
    public sealed class TownView : MonoBehaviour, ITownView
    {
        // The camera the level of detail follows (the main camera when this is empty), and the focus that keeps its shadow area
        // near it (the camera when this is empty; for a joyride, the car).
        public Camera viewCamera;
        public Transform focus;

        // Drives the joyride in the town: the player's car on the streets, with the traffic it bumps, the props it smashes, the cops and
        // the golden buttons (TownGame). Off, the town is only drawn. The chase camera follows the car when it is set.
        public bool joyride;
        public ChaseCamera chase;
        TownChase townChase;        // camera.js's rules for the town's camera, which the joyride's car is followed by

        // The front end (FrontEnd): the title, the courses, the garage and the pause. Off, the scene starts what it names (joyride or
        // townRace) and no menu is shown. The car the player drives and its colour come from the front end's choices.
        public bool menus = true;
        public string PlayerCar = "jumper";
        public Func<string, string> ColourOf;   // the colour of a car, for the player's car (null: the car's own colour)

        // Starts a town race on this course instead of the joyride, once the town is built: dash, river or tour (TownCourses). raceClock
        // starts Beat the Clock rather than the Checkpoint Race. Until the menu can start a race, this is how one is started in the scene.
        public string townRace;
        public bool raceClock;

        // The high detail tier of tiers.js: full detail within lod0Radius metres of the camera, and the shadow span. The level of
        // detail uses 1.5 times the span, as main.js does.
        public float lod0Radius = 160f;
        public float shadowSpan = 75f;

        // The town's seed in town.js.
        public const int Seed = 7;

        // Graphics.DrawMeshInstanced takes at most this many copies in one call.
        const int Batch = 1023;

        const string ColourName = "_PlushInstanceColour";

        // One instanced model, with each copy of it that the chunks place.
        sealed class PieceModel
        {
            public Mesh Mesh;
            public readonly List<PieceCopy> Copies = new List<PieceCopy>();
        }

        struct PieceCopy
        {
            public int Chunk;
            public Matrix4x4 Matrix;
            public Vector4 Colour;
        }

        // A ferris wheel's meshes, and the colours of its twelve gondolas.
        sealed class WheelView
        {
            public TownWheel Wheel;
            public Mesh Near, Far, Gondola;
            public readonly Vector4[] Colours = new Vector4[TownAnimated.Gondolas];
        }

        TownChunk[] chunks;
        Mesh[] chunkMeshes;
        bool[] castsShadow;
        double[][] boxes;
        int[] lods;
        TrafficView traffic;
        TownsfolkView people;
        Props props;
        Particles particles;
        JoyrideFx fx;               // the joyride's own particles: the sprays, the stars, the flames, the smoke and the blast's ring
        PropsView propsView;
        Action<PropInstance, IPropHit, double> smashProp;
        readonly System.Random propRandom = new System.Random();
        readonly List<TrafficCar> looseCars = new List<TrafficCar>();
        TownLayout layout;          // the town's layout and its solids, for the cars that drive in it
        TownBuilder solids;
        NativeRide ride;
        EastValley valley;
        WestPass west;
        HighPass high;
        TownGame game;              // the joyride's game, or null while the town is only drawn
        TouchControls touchControls; // the touch controls, over the HUD on a touch screen; made with the HUD
        JoyrideHud hud;             // the joyride's HUD, made with the game (and the race's, and its results)
        RaceMarks raceMarks;        // the race's gates, balloons and pointer, made with the game
        bool resultsShown;          // the race's results are up: the HUD is off, as ui.js hides it
        SfxPlayer sound;            // the sound: audio.js's Sfx, played on this object's AudioSource (made in Build)
        SfxTownSound townSound;     // the joyride's sounds, as the game and the views call them (null without the sound)
        string appliedSound, appliedMusic; // the settings last applied to the sound
        FrontEnd front;             // the front end's screens and flow, made once the town is built (menus on)
        IGameStore gameStore;    // the save file: the bank, the garage and the bests
        Transform menuFocus;       // where the camera circles behind the menus; the streaming centre while they are up
        bool paused;                // the pause menu is up: the world stands still
        Transform follow;           // what the chase camera follows: the player's car, placed each frame

        // The sky dome and its fog, made once the camera is known. A stunt park takes its own tint once its road is built (the road says its
        // theme), and the sky goes back to the time of day when the park ends.
        SkyView sky;
        TrackView stuntRoad;
        bool skyTinted;

        // A stunt track's race, while one is on (PlayStunt): its controller makes the race and its cars, and this view draws its HUD and marks.
        StuntRaceController stunt;
        readonly List<Car> parkCars = new List<Car>(4);
        GameObject stuntRoot;       // the stunt track's objects: its road and the controller (with the race's cars under it)
        List<TownCheckpoint> stuntGates; // the track's gates, the finish last: made once the race exists
        TownCheckpoint stuntStart;  // the track's start gate
        bool stuntBegun;            // the race's marks have begun (UpdateStunt)
        readonly Dictionary<string, CarParts> carMeshes = new Dictionary<string, CarParts>(); // the plush parts of each kind of car, by colour
        Mesh wheelPlain, wheelMirrored;                                                       // the wheels, made by EnsureWheels

        readonly List<PieceModel> pieceModels = new List<PieceModel>();
        readonly List<WheelView> wheels = new List<WheelView>();
        Mesh countryside;
        Material plush, tinted, pointer, pointerEdge;
        MaterialPropertyBlock pickupLight;
        Mesh goldenButton;           // the joyride's golden button, made the first time it is drawn
        Texture2D contactShadows;

        // The road samples up to four nearby footprints (player first, then rivals or police).
        // Upload once per frame after the preview or driving poses have been submitted.
        const int ContactLimit = 4;
        readonly Vector4[] contactCentres = new Vector4[ContactLimit];
        readonly Vector4[] contactAxes = new Vector4[ContactLimit];
        int contactCount;
        MaterialPropertyBlock block;
        readonly Matrix4x4[] batchMatrices = new Matrix4x4[Batch];
        readonly Vector4[] batchColours = new Vector4[Batch];
        bool built;

        // How much of the town the view holds (the chunks, the instanced models and the ferris wheels), for the tests.
        public int ChunkCount { get { return chunkMeshes == null ? 0 : chunkMeshes.Length; } }
        public int ModelCount { get { return pieceModels.Count; } }
        public int WheelCount { get { return wheels.Count; } }
        public int TrafficCount { get { return traffic == null ? 0 : traffic.Count; } }
        public int PeopleCount { get { return people == null ? 0 : people.Count; } }

        void Start()
        {
            Build();
            EnsureSky();
        }

        // Builds the town: its chunks, pieces, wheels, countryside and contact-shadow map. It runs once.
        public void Build()
        {
            if (built) return;
            built = true;
            ScenicGraphics.Apply();

            plush = PlushCar.CreateMaterial();
            tinted = PlushCar.CreateMaterial();
            pointer = PlushCar.CreateSeeThroughMaterial(RaceMarks.PointerOpacity);
            pointerEdge = PlushCar.CreateSeeThroughMaterial(RaceMarks.EdgeOpacity);
            if (pointerEdge != null) pointerEdge.renderQueue = pointer != null ? pointer.renderQueue - 1 : 3001;
            if (plush == null || tinted == null || pointer == null)
            {
                Debug.LogError("TownView: no plush material, so the town is not drawn.");
                return;
            }
            tinted.EnableKeyword("PLUSH_TINT");
            tinted.enableInstancing = true;
            block = new MaterialPropertyBlock();

            var layout = new TownLayout();
            valley = new EastValley(layout);
            west = new WestPass(layout);
            high = new HighPass(layout);
            var town = new TownBuilder(layout, Seed);
            town.Build();
            valley.Build(town);
            west.Build(town);
            high.Build(town);

            BuildChunks(town);
            BuildPieces(town);
            BuildWheels(town);
            countryside = TownFrame.ToMesh(town.Countryside, "Town countryside");
            BuildContactShadows(town);
            traffic = new TrafficView(layout, town, tinted);
            people = new TownsfolkView(layout, town, tinted);
            props = new Props(layout, town.Props, () => propRandom.NextDouble());
            particles = new Particles(() => propRandom.NextDouble());
            fx = new JoyrideFx(particles, () => propRandom.NextDouble());
            // the sound: audio.js's Sfx, played by an SfxPlayer, which needs an AudioSource (the player adds one to this object)
            sound = GetComponent<SfxPlayer>();
            if (sound == null) sound = gameObject.AddComponent<SfxPlayer>();
            townSound = sound != null ? new SfxTownSound(sound) : null;
            UiKit.ButtonSound = () => { if (townSound != null) townSound.Click(); };
            traffic.Splashed = (x, z) =>
            {
                particles.Splash(x, -1.3, z, 24, 1);
                if (DistanceToListener(x, z) < 80) townSound?.Splash(); // main.js: if (d < 80) S.splash()
            };
            traffic.Honked = (x, z, kind) => townSound?.Honk(DistanceToListener(x, z), kind);
            traffic.Thudded = (x, z, s) =>
            {
                double d = DistanceToListener(x, z);
                if (d < 60) townSound?.Thump(s * 0.5 * (1 - d / 60)); // main.js: if (e.t === 'thud' && d < 60) S.thump(...)
            };
            propsView = new PropsView(props, particles, tinted);
            smashProp = (p, car, sp) => SmashProp(p, sp);
            this.layout = layout;
            solids = town;
            gameStore = FrontEnd.GraphicsTourFolder() != null ? (IGameStore)new MemoryGameStore()
                : new FileGameStore(System.IO.Path.Combine(Application.persistentDataPath, StuntRaceController.SaveFileName));
            menuFocus = new GameObject("Menu focus").transform;
            if (menus)
            {
                focus = menuFocus;
                front = new FrontEnd(this, gameStore);
                front.Begin();
            }
            else if (joyride) StartJoyride();
            else if (!string.IsNullOrEmpty(townRace)) StartRace(townRace, raceClock ? RaceKind.Clock : RaceKind.Race);
        }

        // The joyride: the player's car on the streets, bound to the town's solids, with the chase camera on it and the mode started
        // (TownGame.StartJoyride). The save file is the stunt race's, so the bank and the bests are shared between them.
        void StartJoyride()
        {
            StopStunt();
            EnsureDriving();
            hud.Switches.Reset();
            hud.HideResults();
            resultsShown = false;
            ShowHud(true);
            hud.SetMapShown(true);
            paused = false;
            game.PlayerType = PlayerCar;
            focus = follow;
            SetChase(true);
            game.StartJoyride();
            game.Later(7, () =>
            {
                if (game.Mode!=null && game.Player!=null && Math.Abs(game.Player.Pos.X)<300 && Math.Abs(game.Player.Pos.Z)<300)
                    Toast(DriveInput.LastDevice==DriveInput.Device.Keyboard
                        ? "B  Pine Falls   /   V  Sunset Cove   /   M  Skyline   /   J  Christmas"
                        : "Head north for Skyline Pass, west for Pine Falls or east for Sunset Cove");
            });
            if (sound != null) sound.Do(s => s.MusicVolume(0.22)); // main.js startMode: the joyride's music
        }

        // The front end's start of the joyride (FrontEnd.Launch).
        public void PlayJoyride()
        {
            StartJoyride();
        }

        // The town race (TownGame.StartRace) on a course of the town, with its rivals, its gates and balloons, its HUD and its results. It
        // starts once the town is built: the front end starts it when the player picks it, and the scene can when menus is off.
        public void StartRace(string courseId, RaceKind kind)
        {
            TownCourse course = TownCourses.Find(courseId);
            if (course == null || solids == null)
            {
                Debug.LogError("TownView: no town race called " + courseId + ", or the town is not built yet.");
                return;
            }
            StopStunt();
            EnsureDriving();
            hud.Switches.Reset();
            hud.HideResults();
            resultsShown = false;
            ShowHud(true);
            hud.SetMapShown(true);
            paused = false;
            game.PlayerType = PlayerCar;
            focus = follow;
            SetChase(true);
            game.StartRace(course, kind);
            if (sound != null) sound.Do(s => s.MusicVolume(0.16)); // main.js startMode: the races' music
            Vector3 cam = CameraPosition();
            raceMarks.Begin(RaceMarks.OfTown(game.Race), game.Time, cam.x, -cam.z);
        }

        // The front end's start of a town race (FrontEnd.Launch).
        public void PlayRace(string courseId, RaceKind kind)
        {
            StartRace(courseId, kind);
        }

        // The front end's start of a stunt track (FrontEnd.Launch): the track's road is built in its own place in the world, and its race starts
        // with the player's car and three rivals, or alone for Beat the Clock (StuntRaceController). The race's HUD, marks, banners and results
        // are the town race's. Its map and its scenery are not ported yet, so the town's map stays off while it runs.
        public void PlayStunt(string courseId, RaceKind kind)
        {
            if (solids == null)
            {
                Debug.LogError("TownView: the town is not built yet, so the stunt track " + courseId + " cannot start.");
                return;
            }
            StopStunt();
            EnsureDriving();
            hud.Switches.Reset();
            game.EndDrive();
            hud.HideResults();
            resultsShown = false;
            ShowHud(true);
            hud.SetMapShown(false);
            paused = false;
            raceMarks.HideAll();

            particles.Parts.Clear();
            stuntRoot = new GameObject("Stunt park");
            var road = new GameObject("Stunt road");
            road.transform.SetParent(stuntRoot.transform, false);
            road.AddComponent<MeshFilter>();
            road.AddComponent<MeshRenderer>();
            stuntRoad = road.AddComponent<TrackView>();
            stuntRoad.trackId = courseId; // it builds the road when it starts
            skyTinted = false;
            EnsureSky();

            stunt = stuntRoot.AddComponent<StuntRaceController>();
            stunt.touchControls = touchControls;
            stunt.courseId = courseId;
            stunt.beatTheClock = kind == RaceKind.Clock;
            stunt.playerType = PlayerCar;
            stunt.PlayerColour = ColourOf != null ? ColourOf(PlayerCar) : null;
            stunt.logEvents = false;
            stunt.Store = gameStore;
            stunt.chase = chase;
            stunt.OnEvent = OnStuntEvent;
            stunt.OnPlayerCarEvents = StuntCarSounds;
            stunt.OnRivalCarEvents = StuntRivalSounds;
            stunt.OnResult = ShowResults;
            if (sound != null) sound.Do(s => s.MusicVolume(0.16)); // main.js startMode: a stunt race's music, as a town race's
            stuntBegun = false;
            SetChase(true);
        }

        // The stunt track's frame, once its controller has made the race: the chase camera and the streaming follow the player's car, and the
        // race's HUD, its marks and the banners' time go on. The race steps in its controller, which reports its events and its results.
        RibbonTrim ribbonTrim;
        void UpdateStunt(float dt)
        {
            // the park takes its own sky once its road is built: modes.js's StuntRace.setup sets the tint, render.js's setSkyTint
            if (!skyTinted && sky != null && stuntRoad != null && stuntRoad.Built)
            {
                sky.SetTint(SkyTint.Of(stuntRoad.Theme));
                skyTinted = true;
            }
            if (stunt == null || stunt.Race == null || stunt.PlayerView == null) return; // the controller makes the race on its first frame
            StuntRace race = stunt.Race;
            if(stuntRoad!=null && stuntRoad.trackId==RibbonRush.Id)
            {
                if(ribbonTrim==null) ribbonTrim=new RibbonTrim(race.Track);
                ribbonTrim.Draw(plush,race.Player.Rider.S);
            }
            Vector3 cam = CameraPosition();
            if (!stuntBegun)
            {
                stuntBegun = true;
                foreach (var racer in race.Racers) parkCars.Add(racer.Car);
                stuntGates = race.GatePoses();
                stuntStart = race.StartGatePose();
                raceMarks.Begin(RaceMarks.OfStunt(race, stuntGates, stuntStart), race.Time, cam.x, -cam.z);
                hud.SetMapBase(StuntMinimap.Picture(race.Track)); // modes.js: the minimap draws the track's own picture (setBase)
                hud.SetMapShown(true);
            }
            focus = stunt.PlayerView.transform;
            float step = paused ? 0f : dt;
            if (hud.TakeCamera() && !paused && chase != null) chase.PressCamera(); // the HUD's CAM button, as the C key on a stunt track
            hud.Tick(step);
            DriveKeys keys = DriveInput.Read(touchControls); // the horn is read here: the stunt race's controller reads the car's other keys
            bool keyboardSpecial=keys.Ability;
            hud.Switches.Update(ref keys,race.Player.Car,chase!=null && chase.TrackDriver,!paused && !resultsShown);
            // StuntRaceController already reads direct input. Only forward a dashboard-only request.
            if(!keyboardSpecial && keys.Ability && race.KeysOn && !race.PressAbility() && race.Player.Car.Abil!=null)
                UiKit.ButtonSound?.Invoke();
            if (keys.Horn && !paused && !resultsShown && race.Player.Car != null) townSound?.Horn(race.Player.Car.Type); // main.js: the horn, while it plays
            UpdateSound(step, paused ? null : race.Player.Car, 0); // the stunt race's engine, as the town's
            if (!resultsShown)
            {
                Car player = race.Player.Car;
                hud.ShowRace(race.Hud(), player.Speed);
                hud.Cockpit(chase != null && chase.TrackDriver);
                hud.Damage(player);
                hud.Ability(player);
                if (touchControls != null) touchControls.Ability(player);
                hud.Map(player, StuntMapMarks(race), race.Time);
            }
            if (step > 0 && !resultsShown) fx.Cars(parkCars);
            propsView.EffectsOnly(step);
            raceMarks.Frame(RaceMarks.OfStunt(race, stuntGates, stuntStart), step, race.Time, cam.x, -cam.z);
        }

        // main.js wrecked, for a stunt race: the player's car is heard in full, and a rival's wreck from the focus, within 70 m of it.
        void StuntWreckSound(RaceEvent e)
        {
            if (townSound == null) return;
            bool me = e.Racer == 0;
            double near = Mathx.Clamp(1 - DistanceToListener(e.At.X, e.At.Z) / 70, 0, 1);
            if (me || near > 0) townSound.Wreck(me ? 1 : near);
        }

        // main.js crash between two cars, for a stunt race: the knock is heard from the focus (the player's car), within 80 m of it, and a knock
        // the player is in is heard in full. The voice is the kind of the first car, unless the player is in the knock.
        void StuntCrashSound(RaceEvent e)
        {
            if (townSound == null || stunt == null || stunt.Race == null) return;
            bool me = e.Racer == 0 || e.Other == 0;
            double d = DistanceToListener(e.At.X, e.At.Z);
            if (d >= 80) return;
            townSound.Hit(stunt.Race.Racers[me ? 0 : e.Racer].Car.Type, e.Impulse * (me ? 1 : 0.6) * Mathx.Clamp(1 - d / 80, 0.2, 1));
        }

        void SpecialFx(Car c, CarEvent e, bool player, double volume)
        {
            var p = c.Pos;
            townSound?.Ability(e.Kind, e.P*volume);
            switch (e.Kind)
            {
                case "jump":
                    particles.Stuffing(p.X,p.Y+.4,p.Z,24,1.35);
                    particles.Sparkle(p.X,p.Y+.65,p.Z,14,"#68ede2");
                    if (player) hud.Popup("SPRING JUMP!", "#68ede2");
                    break;
                case "shock":
                    fx.BlastRing(p.X,p.Y+.8,p.Z);
                    particles.Stuffing(p.X,p.Y+1,p.Z,16,1.4);
                    if (player) hud.Popup("SPRINKLE BLAST!", "#ff9aca");
                    break;
                case "nitro":
                    if (player) hud.Popup("NITRO!", "#ff8a3d");
                    break;
                case "grip":
                    particles.Sparkle(p.X,p.Y+1,p.Z,18,"#90be6d");
                    if (player) hud.Popup("SUPER GRIP!", "#90be6d");
                    break;
            }
        }

        // main.js's car events, for the player's car in a stunt race: its hits, landings, seams, splashes and speed pads, with the pad's
        // BOOST! popup. Its wrecks are the race's Wreck events, which StuntWreckSound hears.
        void StuntCarSounds(List<CarEvent> events)
        {
            if (stunt == null || stunt.Race == null) return;
            string type = stunt.Race.Player.Car.Type;
            foreach (CarEvent e in events)
            {
                if (e.T == "ability") SpecialFx(stunt.Race.Player.Car, e, true, 1);
                else if (e.T == "hit") townSound?.Hit(type, e.S);
                else if (e.T == "land" && e.S > 4) townSound?.Land(type, e.S);
                else if (e.T == "rip") townSound?.Rip(1);
                else if (e.T == "splash") townSound?.Splash();
                else if (e.T == "pad")
                {
                    townSound?.Ability("nitro", 0.5);
                    if (hud != null) hud.Popup("BOOST!", "#ffd23f"); // main.js: the speed pad's popup, for the player's car
                }
            }
        }

        // main.js's car events, for the rivals in a stunt race: a rival's hits, landings, seams and splashes are heard from the focus (the
        // player's car) within 70 m of it, as the town's cars are. A rival's hit is 0.6 of its strength times how near it is (main.js).
        void StuntRivalSounds(List<RaceCarEvent> events)
        {
            if (townSound == null || stunt == null || stunt.Race == null) return;
            foreach (RaceCarEvent r in events)
            {
                double near = Mathx.Clamp(1 - DistanceToListener(r.At.X, r.At.Z) / 70, 0, 1);
                if (near <= 0) continue;
                string type = stunt.Race.Racers[r.Racer].Car.Type;
                CarEvent e = r.E;
                if (e.T == "ability") SpecialFx(stunt.Race.Racers[r.Racer].Car, e, false, near*.6);
                if (e.T == "hit") townSound.Hit(type, e.S * near * 0.6);
                else if (e.T == "land" && e.S > 4) townSound.Land(type, e.S * near);
                else if (e.T == "rip") townSound.Rip(near);
                else if (e.T == "splash") townSound.Splash();
            }
        }

        // modes.js RaceMode.mapMarks for a stunt race, as TownRace.MapMarks does for the town's: the next checkpoint and the one after it
        // while the player is still racing, and every rival in its car's colour.
        List<MapMark> StuntMapMarks(StuntRace race)
        {
            var marks = new List<MapMark>();
            RaceRacer me = race.Racers[0];
            if (!me.Done && stuntGates != null)
            {
                if (me.Cp < stuntGates.Count)
                {
                    TownCheckpoint c = stuntGates[me.Cp];
                    marks.Add(new MapMark { X = c.X, Z = c.Z, Kind = "cp" });
                }
                if (me.Cp + 1 < stuntGates.Count)
                {
                    TownCheckpoint n = stuntGates[me.Cp + 1];
                    marks.Add(new MapMark { X = n.X, Z = n.Z, Kind = "cp2" });
                }
            }
            foreach (RaceRacer r in race.Racers)
            {
                if (r.Me) continue;
                marks.Add(new MapMark { X = r.Car.Pos.X, Z = r.Car.Pos.Z, Kind = "rival", Colour = TownRace.RivalColour(r.Car.Type) });
            }
            return marks;
        }

        // The banners and the popups of a stunt race's events, as modes.js shows them: the countdown, the start, the checkpoints, the finish,
        // the clock, the player's track and the player's air. The other racers' events are not shown.
        void OnStuntEvent(RaceEvent e)
        {
            if (hud == null) return;
            switch (e.Kind)
            {
                case RaceEventKind.Count:
                    hud.Big(e.Number.ToString(), "count");
                    if (townSound != null) townSound.Beep(false);
                    break;
                case RaceEventKind.Go:
                    hud.Big("GO!", "go");
                    if (townSound != null) townSound.Beep(true);
                    break;
                case RaceEventKind.Checkpoint:
                    if (e.Racer == 0 && e.Text != null)
                    {
                        if (townSound != null) townSound.Chime();
                        hud.Big(e.Text, "cp");
                    }
                    break;
                case RaceEventKind.Finish:
                    if (e.Text != null) hud.Big(e.Text, e.Won ? "go" : "cp");
                    if (townSound != null) townSound.Fanfare(e.Won);
                    break;
                case RaceEventKind.TimesUp:
                    hud.Big("Time's up!", "bad");
                    if (townSound != null) townSound.Fail();
                    break;
                case RaceEventKind.Off:
                    if (e.Racer == 0)
                    {
                        hud.Big("Off the track!", "bad");
                        if (townSound != null) townSound.Fall();
                    }
                    break;
                case RaceEventKind.BackOn:
                    if (e.Racer == 0) hud.Big("Back on track!", "cp");
                    break;
                case RaceEventKind.Wreck:
                    StuntWreckSound(e);
                    break;
                case RaceEventKind.Crash:
                    StuntCrashSound(e);
                    break;
                case RaceEventKind.Air:
                    if (e.Text != null) hud.Popup(e.Text, "#8fd6b4");
                    break;
            }
        }

        // The stunt track's objects go when its race ends: the controller with its cars, and the road. Their meshes and materials are made for
        // this race alone, so they are discarded with them. The chase camera and the streaming follow the town again.
        void StopStunt()
        {
            if (stuntRoot == null) return;
            // the park's sky gives way to the time of day, as modes.js's cleanup does
            if (sky != null && skyTinted) sky.SetTint(null);
            skyTinted = false;
            parkCars.Clear();
            particles.Parts.Clear();
            ribbonTrim?.Dispose(); ribbonTrim=null;
            stuntRoad = null;
            if (stunt != null) stunt.Paused = true;
            if (chase != null && follow != null) chase.target = follow;
            if (follow != null) focus = follow; // the streaming must not keep the destroyed car
            var discard = new List<UnityEngine.Object>();
            foreach (MeshFilter filter in stuntRoot.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && !discard.Contains(filter.sharedMesh)) discard.Add(filter.sharedMesh);
            foreach (MeshRenderer renderer in stuntRoot.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.sharedMaterial != null && !discard.Contains(renderer.sharedMaterial)) discard.Add(renderer.sharedMaterial);
            Destroy(stuntRoot);
            foreach (UnityEngine.Object asset in discard) Discard(asset);
            stuntRoot = null;
            stunt = null;
            stuntGates = null;
            stuntBegun = false;
            if (hud != null)
            {
                hud.UseTownMap(); // modes.js's cleanup: the town's picture again
                hud.SetMapShown(true);
            }
        }

        // The pause menu's Unstick my car (FrontEnd, then the drive resumes): a stunt track's car goes back to its last checkpoint, and the
        // town's car goes back to the nearest road (main.js unstickPlayer).
        public void UnstickPlayer()
        {
            if (stunt != null)
            {
                if (stunt.Race != null) stunt.Race.RespawnPlayer();
                return;
            }
            if (game != null) game.Unstick();
        }

        // ui.js hud(on): the HUD and the touch controls that go with it show and hide together.
        void ShowHud(bool on)
        {
            hud.SetShown(on);
            if (touchControls != null) touchControls.SetShown(on);
        }

        // The joyride and the race share one game, its HUD and map, the marks and the follow point. They are made on the first start.
        void EnsureDriving()
        {
            if (game != null) return;
            hud = new JoyrideHud();
            if(chase!=null) chase.Switches=hud.Switches;
            touchControls = new GameObject("Touch controls").AddComponent<TouchControls>();
            hud.AddMap(layout, solids.Landmarks);
            game = new TownGame(layout, solids, traffic.Traffic, props, (p, sp) => SmashProp(p, sp), gameStore, this,
                                () => (double)UnityEngine.Random.value);
            ride = new NativeRide(layout, solids, game.VehicleImpact);
            ride.AddLandscape(valley.Data);
            ride.AddCoast(valley.CoastData);
            ride.AddWestPass(west.Data);
            ride.AddHighPass(high.Tiles);
            game.VehicleStep = dt => ride.Step(game.Cars, dt);
            follow = new GameObject("Joyride follow").transform;
            if (focus == null) focus = follow;
            if (chase != null) chase.target = follow;
            townChase = new TownChase(CameraBlocked, GroundHeight);
            if (chase != null)
            {
                chase.Town = townChase;
                chase.ChassisTilt = ride.Tilt;
                chase.CabinColour = type => ColourOf?.Invoke(type);
                chase.PlayerCar = () => game != null ? game.Player : null;
            }
            raceMarks = new RaceMarks(plush, tinted, pointer, pointerEdge);
            hud.OnAgain = () => { if (front != null) front.Again(); };
            hud.OnMenu = () => { if (front != null) front.ToTitle(); };
        }

        // The camera's place in the game's frame, whose z is Unity's turned round (see DriveStep).
        Vector3 CameraPosition()
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            return cam != null ? cam.transform.position : Vector3.zero;
        }

        // Each chunk's mesh, its bounds for the level of detail, and whether its far-detail solids cast shadows.
        void BuildChunks(TownBuilder town)
        {
            IReadOnlyList<TownChunk> all = town.Chunks.All;
            chunks = new TownChunk[all.Count];
            chunkMeshes = new Mesh[all.Count];
            castsShadow = new bool[all.Count];
            boxes = new double[all.Count][];
            lods = new int[all.Count];
            for (int i = 0; i < all.Count; i++)
            {
                chunks[i] = all[i];
                TownSewn sewn = all[i].Sew();
                chunkMeshes[i] = TownChunkMesh.Build(sewn, "Town chunk " + all[i].Key);
                castsShadow[i] = chunkMeshes[i] != null && sewn.CastsShadow;
                boxes[i] = all[i].Bounds();
            }
        }

        // The instanced models, and every copy that a chunk places, with its matrix and colour in Unity's frame.
        void BuildPieces(TownBuilder town)
        {
            var byName = new Dictionary<string, PieceModel>();
            foreach (TownModel model in TownModels.Build())
            {
                var pieceModel = new PieceModel { Mesh = TownFrame.ToMesh(model.Geometry, "Town " + model.Name) };
                byName[model.Name] = pieceModel;
                pieceModels.Add(pieceModel);
            }
            for (int i = 0; i < chunks.Length; i++)
            {
                foreach (TownPiece piece in chunks[i].Pieces)
                {
                    PieceModel pieceModel;
                    if (!byName.TryGetValue(piece.Model, out pieceModel))
                    {
                        Debug.LogWarning("TownView: no instanced model called " + piece.Model);
                        continue;
                    }
                    pieceModel.Copies.Add(new PieceCopy
                    {
                        Chunk = i,
                        Matrix = TownFrame.ToMatrix(piece.M),
                        Colour = Colour(piece.C),
                    });
                }
            }
        }

        // The ferris wheels: their near and far shapes, and the gondolas' model and colours (town.js's six colours, in turn).
        void BuildWheels(TownBuilder town)
        {
            string[] hexes = TownAnimated.GondolaColours();
            foreach (TownWheel wheel in town.Wheels)
            {
                var view = new WheelView
                {
                    Wheel = wheel,
                    Near = TownFrame.ToMesh(wheel.Near, "Town ferris wheel"),
                    Far = TownFrame.ToMesh(wheel.Far, "Town ferris wheel far"),
                    Gondola = TownFrame.ToMesh(wheel.Gondola, "Town gondola"),
                };
                for (int k = 0; k < TownAnimated.Gondolas; k++)
                    view.Colours[k] = Colour(PlushMath.LinearFromHex(hexes[k % hexes.Length]));
                wheels.Add(view);
            }
        }

        // The contact-shadow map (fabric.js's uAOMap), with its origin and scale (uAOXform). The shader reads z as minus Unity's.
        void BuildContactShadows(TownBuilder town)
        {
            int size = TownAoMap.Size;
            contactShadows = new Texture2D(size, size, TextureFormat.R8, false, true)
            {
                name = "Town contact shadows",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            contactShadows.LoadRawTextureData(TownAoMap.Build(town.Ao));
            contactShadows.Apply(false, true);
            Shader.SetGlobalTexture("_TownAoMap", contactShadows);
            double off = TownAoMap.Offset;
            Shader.SetGlobalVector("_TownAoXform", new Vector4((float)off, (float)off, (float)(1.0 / TownAoMap.Span), 0f));
        }

        float scenerySeconds;
        bool nearNoelView;
        static readonly int ScenicTime=Shader.PropertyToID("_ScenicTime");
        static readonly int BeamVector=Shader.PropertyToID("_HarborBeam");

        void Update()
        {
            if (chunkMeshes == null || plush == null) return;
            contactCount = 0;
            if(!paused) scenerySeconds+=Time.deltaTime;
            sky?.MountainVisibility(MainCamera,stunt==null);
            UpdateWeather();
            bool beam=stunt==null && sky!=null && sky.LighthouseNight;
            Vector3 direction=HarborMotion.Beam(scenerySeconds);
            Shader.SetGlobalVector(ScenicTime,new Vector4(scenerySeconds,0,0,0));
            Shader.SetGlobalVector(BeamVector,beam ? new Vector4(direction.x,direction.y,direction.z,1) : Vector4.zero);
            valley?.Draw(plush, stunt == null, scenerySeconds, beam);
            west?.Draw(plush, stunt == null);
            high?.Draw(plush,stunt==null,scenerySeconds,MainCamera.transform.position.z);

            if (stunt != null)
            {
                // A stunt track is its own place, far from the town, so the town is neither drawn nor driven while it runs
                UpdateStunt(Time.deltaTime);
            }
            else
            {
                UpdateLevelOfDetail();
                DrawChunks();
                DrawPieces();
                DrawWheels();
                if (countryside != null && countryside.vertexCount > 0)
                    Graphics.DrawMesh(countryside, Matrix4x4.identity, plush, 0, null, 0, null, ShadowCastingMode.Off, false);
                UpdateTraffic();
            }
            if (front != null) front.Frame(Time.deltaTime);
            plush.SetInt("_CarContactCount", contactCount);
            if (contactCount > 0)
            {
                plush.SetVectorArray("_CarContactCentre", contactCentres);
                plush.SetVectorArray("_CarContactAxes", contactAxes);
            }
        }

        // The traffic moves on and is drawn for the camera, with its spawns kept away from the focus. The cars that have been knocked
        // loose knock props over before it moves on. Then the townsfolk walk on, the cars that have been knocked loose can bonk them,
        // and the props and their particles move on and are drawn, as main.js's update does.
        // The fabric shader uses its own lighting path. Supply a single moving projector
        // for the player, including the road bank and pitch in Stunt Park.
        void LateUpdate()
        {
            if(!released && propsView!=null)
                propsView.DrawParticles(chase!=null && chase.DrawingCabin ? MainCamera : null);
            Car car = stunt != null ? stunt.Race?.Player.Car : game != null && game.Driving ? game.Player : null;
            if (released || car == null || car.WreckT > 0 || car.SinkT > 0)
            {
                Shader.SetGlobalVector("_WackyHeadlight", Vector4.zero);
                return;
            }
            Vector3 origin = new Vector3((float)car.Pos.X, (float)car.Pos.Y, -(float)car.Pos.Z);
            Vector3 forward, up;
            if (stunt != null && stunt.PlayerView != null)
            {
                Transform t = stunt.PlayerView.transform;
                forward = t.forward;
                up = t.up;
            }
            else
            {
                Matrix4x4 tilt = ride != null ? ride.Tilt(car) : Matrix4x4.identity;
                forward = tilt.MultiplyVector(new Vector3((float)Math.Sin(car.Heading), 0, -(float)Math.Cos(car.Heading)));
                up = tilt.MultiplyVector(Vector3.up);
            }
            Vector3 lamp = origin + forward * ((float)car.L * .5f) + up * 1.28f;
            Shader.SetGlobalVector("_WackyHeadlight", new Vector4(lamp.x, lamp.y, lamp.z, hud?.Switches.Input.BeamPower ?? 1));
            Shader.SetGlobalVector("_WackyHeadForward", forward);
            Shader.SetGlobalVector("_WackyHeadUp", up);
        }

        void UpdateTraffic()
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (traffic == null || cam == null) return;
            float dt = paused ? 0f : Time.deltaTime;   // the pause menu stands the world still (main.js does not update while paused)
            if (chase != null) chase.Held = paused;    // and the camera with it
            if (hud != null) hud.Tick(dt);
            bool driving = game != null && game.Driving;
            if (driving) DriveStep(dt);
            else CollideProps(dt);
            Vector3 f = focus != null ? focus.position : cam.transform.position;
            traffic.Frame(dt, cam, f, driving ? game.StopFor : null);
            if (people != null) people.Frame(dt, cam, f, traffic, driving ? game.CarDangers : null);
            if (propsView != null) propsView.Frame(dt, cam);
            if (driving) DriveTail(dt);
            PeopleAndEffects(dt, driving, f);
            bool playing = driving && !paused; // main.js's state 'play': the results keep the engine on, but not the siren
            UpdateSound(dt, playing ? game.Player : null, playing && !resultsShown ? game.Cops.Siren() : 0);
        }

        // The joyride's frame up to the traffic, in main.js's order (TownGame.Frame): the keys, the mode, the cops, and the physics with
        // its collisions with the traffic and the props. Then the chase camera's target is placed on the player's car, which is where
        // the traffic and the townsfolk see the focus.
        void DriveStep(float dt)
        {
            DriveKeys k = DriveInput.Read(touchControls);
            // main.js 'camera': the C key or the HUD's CAM button cycles the mode, with its toast; a tap while paused goes unused
            bool cameraPressed = DriveInput.CameraPressed() | (hud != null && hud.TakeCamera());
            if (!paused && cameraPressed) Toast(TownChase.ModeName(townChase.Cycle()));
            hud.Switches.Update(ref k,game.Player,townChase.DriverView,!paused && !resultsShown);
            if (k.Ability && !paused && !resultsShown) game.PressAbility();
            if (k.Horn && !paused && !resultsShown && game.Player != null) townSound?.Horn(game.Player.Type); // main.js: the horn, while it plays
            if (!paused && !resultsShown && game.Mode != null && game.Player != null &&
                game.Player.WreckT <= 0 && !game.Player.Sunk && DriveInput.PressedThisFrame(KeyCode.V))
            {
                PlaceOnValleyRoad(316);
                Toast("East Valley to Sunset Cove");
            }
            if (!paused && !resultsShown && game.Mode != null && game.Player != null &&
                game.Player.WreckT<=0 && !game.Player.Sunk && DriveInput.PressedThisFrame(KeyCode.B))
            {
                PlaceWest(316);
                Toast("West Pass to Pine Falls");
            }
            if(!paused && !resultsShown && game.Mode!=null && game.Player!=null &&
               game.Player.WreckT<=0 && !game.Player.Sunk && DriveInput.PressedThisFrame(KeyCode.M))
            {
                PlaceNorth(316);
                Toast("Skyline Pass to Juniper Ridge and Summit City");
            }
            if(!paused && !resultsShown && game.Mode!=null && game.Player!=null &&
               game.Player.WreckT<=0 && !game.Player.Sunk && DriveInput.PressedThisFrame(KeyCode.J))
            {
                PlaceNorth(HighRoute.NoelStart);
                Toast("Christmas Town   /   Follow the road to the market");
            }
            game.Frame(Math.Min(dt, 0.1f), (tourLeft || mixThrottle || tourHolidayGas) ? 1 : k.GasAmount, k.BrakeAmount, tourLeft || k.Left, k.Right, k.PadSteer, k.Handbrake);
            Car car = game.Player;
            if (car == null) return;
            bool approach=Math.Abs(-car.Pos.Z-HighRoute.NoelBridge)<112 && car.Pos.Y>488;
            if(approach && !nearNoelView && game.Mode!=null && !townChase.DriverView)
                Toast("Stop near midspan for the Christmas Town view");
            nearNoelView=approach;
            // The game's frame has z minus Unity's, so the car is at (x, y, -z). Its nose is at (sin heading, 0, -cos heading) in Unity,
            // which is the forward of a turn of 180 degrees minus the heading about y.
            follow.SetPositionAndRotation(new Vector3((float)car.Pos.X, (float)car.Pos.Y, (float)-car.Pos.Z),
                                          Quaternion.Euler(0f, (float)(180 - car.Heading * 180 / Math.PI), 0f));
        }

        // A prop that is smashed: the game's scraps and stuffing (Props.Smash), and a hydrant sprays for a while where it fell (main.js smash).
        void SmashProp(PropInstance p, double sp)
        {
            Props.Smash(particles, p, sp);
            if (p.Def.Spray) fx.AddSpray(p.X, p.Y, p.Z);
        }

        // The end of main.js's events(dt), after the cars, the traffic and the townsfolk have moved on: a townsperson bonked within 45 m of
        // the focus puffs stuffing, and the joyride hears of it (the eeks and flops are for the sound). Then the stars over the dizzy and the
        // dazed, and the sprays of the hydrants. Nothing here runs while the game is paused. The traffic's splashes came in with the traffic.
        void PeopleAndEffects(float dt, bool driving, Vector3 f)
        {
            double fx0 = f.x, fz0 = -f.z; // the game's frame has z minus Unity's
            List<PedEvent> events = people != null ? people.TakeEvents() : new List<PedEvent>();
            if (paused) return;
            foreach (PedEvent e in events)
            {
                if (DistanceToListener(e.X, e.Z) > 45) continue; // main.js: the townsfolk's events are for those within 45 m of the focus
                if (e.Kind == PedEventKind.Eek) townSound?.Eek(e.Voice);
                else if (e.Kind == PedEventKind.Flop) townSound?.Thump(3);
                else if (e.Kind == PedEventKind.Bonk)
                {
                    townSound?.Squeak(e.Voice);
                    particles.Stuffing(e.X, 1.2, e.Z, 6, 0.5);
                    if (driving && game != null) game.Bonked(e.Car, e.Blast);
                }
            }
            float step = Math.Min(dt, 0.1f);
            fx.Stars(step, fx0, fz0, people != null ? people.Dizzy() : null, traffic.Traffic.Cars, game != null ? game.Time : 0);
            fx.Sprays(step);
        }

        // main.js's sound, each frame: the sound and the music are on or off as the settings say, and the engine runs for the car (null where no
        // engine runs: in the pause menu, where the world stands still, or with no car). The siren sounds at the cops' level (0 where there are none).
        void UpdateSound(float dt, Car car, double siren)
        {
            if (sound == null) return;
            string sfxSetting = GameSettings.Get(GameSettings.Sound), musicSetting = GameSettings.Get(GameSettings.Music);
            // The opt-in audio test needs both sources. Leave the saved preferences alone.
            if(sound.MixTour) sfxSetting=musicSetting="true";
            if (sfxSetting != appliedSound)
            {
                appliedSound = sfxSetting;
                bool sfxOn = sfxSetting != "false";
                sound.Do(s => s.SetEnabled(sfxOn));
            }
            if (musicSetting != appliedMusic)
            {
                appliedMusic = musicSetting;
                bool musicOn = musicSetting != "false";
                sound.Do(s => s.SetMusic(musicOn));
            }
            bool engineOn = car != null && car.WreckT <= 0;
            WackyTown.Sound.SfxCar engine = ToSfxCar(car);
            sound.Do(s =>
            {
                s.Drive(engine, engineOn, dt);
                s.SirenLevel(siren);
            });
        }

        // The car as the engine hears it (sfx.drive's car): what it is, its top speed and boost, how fast and how hard it is driven, and its damage.
        static WackyTown.Sound.SfxCar ToSfxCar(Car c)
        {
            if (c == null) return null;
            return new WackyTown.Sound.SfxCar
            {
                Type = c.Type, SpecTop = c.Spec.Top, TopMul = c.TopMul, Speed = c.Speed, Throttle = c.Throttle, Brake = c.Brake,
                Slip = c.Slip, Dmg = c.Dmg, OnGround = c.OnGround
            };
        }

        // main.js's distance to the focus, for a sound, from a point in the game's (x, z). It is the player's car in a stunt race, the game's
        // focus while the player drives, and the menus' spot before that (the focus, whose Unity z is minus the game's).
        double DistanceToListener(double x, double z)
        {
            if (stunt != null && stunt.Race != null)
            {
                var p = stunt.Race.Player.Car.Pos;
                return Mathx.Hypot2(x - p.X, z - p.Z);
            }
            if (game != null && game.Driving) return game.DistanceToFocus(x, z);
            Vector3 f = focus != null ? focus.position : Vector3.zero;
            return Mathx.Hypot2(x - f.x, z + f.z);
        }

        // The end of the joyride's frame, after the traffic, the townsfolk and the props have moved on (main.js's events(dt)): the cars'
        // events and their particles, then the cars are drawn where they now are.
        void DriveTail(float dt)
        {
            if (!paused)
            {
                game.Finish(Math.Min(dt, 0.1f));
                fx.Cars(game.Cars);
            }
            DrawCars();
            // ui.js updates the HUD only while the game is on, not on the results screen
            if (hud != null && !resultsShown)
            {
                if (game.Mode != null)
                {
                    hud.Show(game.Mode.Hud(), game.Player.Speed, game.Cops);
                    hud.Map(game.Player, game.Mode.MapMarks(), game.Time);
                }
                else if (game.Race != null)
                {
                    hud.ShowRace(game.Race.Hud(), game.Player.Speed);
                    hud.Map(game.Player, game.Race.MapMarks(), game.Time);
                }
                hud.Cockpit(townChase.DriverView);
                hud.Damage(game.Player);
                hud.Ability(game.Player);
                if (touchControls != null) touchControls.Ability(game.Player);
            }
            if (raceMarks != null && game.Race != null)
            {
                Vector3 cam = CameraPosition();
                raceMarks.Frame(RaceMarks.OfTown(game.Race), dt, game.Time, cam.x, -cam.z);
            }
        }

        // ---- the front end's hooks (FrontEnd), and the end of a drive

        // The HUD's pause button, tapped since the last call (FrontEnd takes it with the pause keys). Reading it clears it.
        public bool TakeHudPause()
        {
            return hud != null && hud.TakePause();
        }

        public Camera MainCamera
        {
            get { return viewCamera != null ? viewCamera : Camera.main; }
        }

        // The camera's circle behind the menus is centred here. While no drive is on, the streaming follows this point.
        public void SetMenuFocus(Vector3 point)
        {
            if (menuFocus == null) return;
            menuFocus.position = point;
            if (game == null || !game.Driving) focus = menuFocus;
        }

        // Where the player's car is: on a stunt track, its own car; in the town, the joyride's follow point.
        public Vector3 PlayerPosition()
        {
            if (stunt != null && stunt.PlayerView != null) return stunt.PlayerView.transform.position;
            return follow != null ? follow.position : Vector3.zero;
        }

        // The ground's height at a point of the game's frame.
        public double GroundAt(double x, double z)
        {
            return layout != null ? layout.GroundAt(x, z).H : 0;
        }

        // The garage's car, where it stands, in the colour the player chose; it is drawn as the game's cars are.
        public void DrawPreview(string type, string colour, double x, double z, double heading)
        {
            CarParts parts = CarPartsOf(type, colour);
            if (parts == null || plush == null) return;
            double[] m = PlushMath.TRS(x, GroundAt(x, z), z, heading);
            DrawCar(parts, m, m, 0, 0, true);
        }

        public void SetChase(bool on)
        {
            if (chase != null) chase.enabled = on;
        }

        // The sky, made the first time it is needed, once the camera is there (the dome follows the camera, as render.js's sky does)
        void EnsureSky()
        {
            if (sky != null) return;
            Camera cam = MainCamera;
            if (cam == null) return;
            sky = new SkyView(cam.transform, ScenicGraphics.Tier, GameSettings.Get(GameSettings.TimeOfDay));
        }

        // Settings: the time of day and the graphics setting change the sky and its fog
        bool tourLeft, mixThrottle;

        internal void MixStart() => sound.BeginCapture();
        internal void MixHorn(bool accelerate)
        {
            mixThrottle=accelerate;
            Debug.Log($"[Mix] Hot Dogger horn speed={game.Player.Speed:F1} m/s throttle={game.Player.Throttle:F2}");
            TapDashboard(1);
        }
        internal void MixFinish(string folder)
        {
            mixThrottle=false;
            sound.SaveCapture(folder);
        }

        internal void CheckParticles(bool driver)
        {
            bool seat=chase!=null && chase.DrawingCabin;
            Debug.Log($"[Windshield] seat={seat} hidden={propsView.Hidden} reduced={propsView.Reduced} drawn={propsView.Submitted}");
            if(seat!=driver || (!seat && propsView.Hidden+propsView.Reduced>0))
                Debug.LogError("Windshield test failed, unexpected camera or filter");
        }

        // The opt-in graphics tour uses the normal Joyride, steering and camera paths.
        internal void ValleyShot(float x, bool driver = false, bool left = false)
        {
            tourLeft = left;
            for (int i=0; i<4 && townChase.DriverView!=driver; i++) townChase.Cycle();
            PlaceOnValleyRoad(x);
        }

        // Opt-in graphics tour only. Fire the normal race action after GO.
        internal void PrepareDashboard(int x)
        {
            CoastShot(x,true);
            hud.Tick(5);
        }

        internal void TapDashboard(int i) => hud.Switches.TestClick(i);
        internal void CheckGrid(bool started)
        {
            var race=stunt.Race;
            if(race.KeysOn!=started || race.Player.Car.Abil.Charge<.999)
                Debug.LogError("Dashboard test failed, countdown state or charge");
            Debug.Log($"[Dashboard] keys={race.KeysOn} countdown check charge={race.Player.Car.Abil.Charge:F2}");
            if(started) stunt.TourGas=true;
        }
        internal void CheckDashboard(int i,int mode=0)
        {
            var car=stunt!=null?stunt.Race.Player.Car:game.Player;
            float w=Shader.GetGlobalVector("_WackyHeadlight").w;
            bool ok=i==0 ? w==mode : i==1 ? hud.Switches.Travel(1)>.1f : car.Abil.Charge<.5;
            if(!ok) Debug.LogError("Dashboard test failed "+car.Type+" switch "+i);
            Debug.Log($"[Dashboard] {car.Type} switch={i} projection={w} charge={car.Abil.Charge:F2} travel={hud.Switches.Travel(i):F2}");
        }

        internal void SpecialShot()
        {
            var race=stunt.Race;
            for(int i=0;i<40 && !race.KeysOn;i++) race.Advance(.1);
            hud.Tick(3.6f);
            stunt.TourGas = true;
            if(!race.PressAbility()) Debug.LogError("Special capture could not activate");
        }

        internal void LinkCamera(int shot)
        {
            SetChase(false);
            ShowHud(false);
            var cam=MainCamera;
            Vector3[] from={new Vector3(-1095,5.88f,7.85f),new Vector3(-1106,12,6),
                new Vector3(-1180,7.5f,-2),new Vector3(-623,45,23)};
            Vector3[] to={new Vector3(-1117,5.15f,8.4f),new Vector3(-1146,4,-6),
                new Vector3(-1220,5,1),new Vector3(-658,38,12)};
            cam.transform.position=from[shot];
            cam.transform.LookAt(to[shot]);
            cam.fieldOfView=shot==3?56:60;
        }

        internal void HarborShot(int angle)
        {
            ShowHud(false);
            SetChase(false);
            var cam=MainCamera;
            Vector3[] eyes={new Vector3(1749,12,-85),new Vector3(1661,3,-125),
                new Vector3(1736,15,-87),new Vector3(1696,9,-93),new Vector3(1693,6,-72),
                new Vector3(447,2,-32)};
            Vector3[] targets={new Vector3(1825,13,-31),new Vector3(1666,7,-183),
                new Vector3(1814,17,-18),new Vector3(1817,22,-43),new Vector3(1745,13,-79),
                new Vector3(494,7,-50)};
            cam.transform.position=eyes[angle];
            cam.transform.LookAt(targets[angle]);
            cam.fieldOfView=angle==1?47:angle==4?58:51;
            if(angle==2) scenerySeconds=7.6f;
        }

        internal void CoastShot(float x,bool driver=false)
        {
            ShowHud(true);
            SetChase(true);
            ValleyShot(x,driver);
        }

        internal void CoveLook(int index)
        {
            ShowHud(false);
            SetChase(false);
            var cam=MainCamera;
            Vector3[] eyes={new Vector3(940,82,-94),new Vector3(1349,32,-88),
                new Vector3(1589,67,-74),new Vector3(1766,17,-78)};
            Vector3[] targets={new Vector3(970,36,10),new Vector3(1378,21,6),
                new Vector3(1696,6,-15),new Vector3(1804,13,0)};
            cam.transform.position=eyes[index];
            cam.transform.LookAt(targets[index]);
            cam.fieldOfView=61;
        }

        internal void MountainCamera(Vector3 from,Vector3 target)
        {
            SetChase(false);
            ShowHud(false);
            MainCamera.transform.position=from;
            MainCamera.transform.LookAt(target);
            MainCamera.fieldOfView=59;
        }

        internal void ClockPreview()
        {
            hud.ShowResults(new RaceResult {Title="Clock beaten!",Sub="Sunset Sprint",Time=86.25,Left=3.75,
                Best=86.25,IsBest=true,Earned=1250});
        }

        internal void ResultPreview()
        {
            hud.ShowResults(new RaceResult {Title="You win!",Sub="Pine Falls Express",Time=97.5,Best=97.5,IsBest=true,
                Earned=12500,Bonus=2500,Rows=new List<RaceRow>{new RaceRow {Pos=1,Name="Puddle Jumper",Time=97.5,Me=true},
                    new RaceRow{Pos=2,Name="Hot Dog",Time=103.8},new RaceRow{Pos=3,Name="Street Sweeper",Time=106.1},
                    new RaceRow{Pos=4,Name="The Fuzz",Time=108.3}}});
        }

        internal void WestShot(float u,bool driver=false,bool back=false)
        {
            ShowHud(true);
            SetChase(true);
            for(int i=0;i<4 && townChase.DriverView!=driver;i++) townChase.Cycle();
            PlaceWest(u);
            if(back)
            {
                game.Player.Place(-u,WestRoute.Center(u),WestRoute.Heading(u)+Math.PI);
                townChase.Reset(game.Player);
            }
        }

        internal void WestOverlook(int view)
        {
            SetChase(false);
            ShowHud(false);
            var cam=MainCamera;
            Vector3[] from={new Vector3(-619,65,-9),new Vector3(-656,6,27),
                new Vector3(-1064,71,-52),new Vector3(-939,41,24),new Vector3(-1200,11,-3)};
            Vector3[] to={new Vector3(-657,34,38),new Vector3(-643,13,50),
                new Vector3(-1177,9,6),new Vector3(-973,8,-32),new Vector3(-1265,20,0)};
            cam.transform.position=from[view];
            cam.transform.LookAt(to[view]);
            cam.fieldOfView=view==2?57:62;
        }

        // Only called from the opt-in silent graphics tour. Follow real traffic,
        // so the pictures also exercise the normal vehicle and pedestrian pools.
        internal void FestivalCamera(double x,double s,bool street)
        {
            var cars=traffic.Traffic.Cars;
            Debug.Log($"[Festival] north={s:F0} walkers={people.OnStreet} vehicles={cars.FindAll(c=>c.State=="drive").Count} race={game.Race?.Course.Id}");
            TrafficCar best=null;
            double nearest=street?85:130;
            foreach(var c in cars)
            {
                if(c.State!="drive") continue;
                double range=Mathx.Hypot2(c.Pos.X-x,c.Pos.Z+s);
                if(range>=nearest) continue;
                nearest=range;best=c;
            }
            if(best==null) return;
            var pos=new Vector3((float)best.Pos.X,(float)best.Pos.Y,(float)-best.Pos.Z);
            var dir=new Vector3((float)Math.Sin(best.Heading),0,-(float)Math.Cos(best.Heading));
            var side=new Vector3(dir.z,0,-dir.x);
            MountainCamera(pos+Vector3.up*(street?3.1f:5f)+dir*13-side*3.2f,pos+Vector3.up*1.6f-dir*4);
        }
        internal void FestivalRaceCheck()
        {
            var race=game.Race;
            if(race==null || race.Course.FestivalGates==null || !traffic.Traffic.PassClosed ||
                traffic.Traffic.Cars.Exists(c=>c.State!="off"))
                Debug.LogError("Festival race did not close the course");
            else Debug.Log($"[Festival] {race.Course.Id} {race.Kind} racers={race.Racers.Count} gates={race.Checkpoints.Count} traffic closed");
        }

        internal bool tourHolidayGas;
        internal void MarketShot(double x,double north,double heading)
        {
            ShowHud(true);
            SetChase(true);
            var car=game.Player;
            car.Place(x,-north,heading);
            townChase.Reset(car);
        }
        internal void RibbonShot(int angle)
        {
            var path=stunt.Race.Track;
            Vector3 Point(int i)=>TrackView.ToUnity(path.P[3*i],path.P[3*i+1],path.P[3*i+2]);
            Vector3 Side(int i)=>TrackView.ToUnity(path.B[3*i],path.B[3*i+1],path.B[3*i+2]);
            int loop=Array.FindIndex(path.Flags,f=>(f&TrackFlags.Loop)!=0);
            int jump=(int)path.Gaps[0].S;
            if(angle==0) MountainCamera(Point(57)+Vector3.up*7+Side(57)*3,Point(106)+Vector3.up*9);
            if(angle==1) MountainCamera(Point(245)+Vector3.up*61-Side(245)*76,Point(295));
            if(angle==2) MountainCamera(Point(loop-44)+Vector3.up*24+Side(loop-44)*68,Point(loop+39));
            if(angle==3) MountainCamera(Point(jump-29)+Vector3.up*13+Side(jump-29)*12,Point(jump+36));
        }

        internal void NorthSeat(bool driver)
        {
            for(int i=0;i<4 && townChase.DriverView!=driver;i++) townChase.Cycle();
        }

        internal void PlaceNorth(int s,double offset=0,bool reverse=false)
        {
            var c=game.Player;
            c.Place(HighRoute.X(s)+offset,-s,HighRoute.Heading(s)+(reverse?Math.PI:0));
            townChase.Reset(c);
        }

        internal void PlaceWest(float u)
        {
            var c=game.Player;
            c.Place(-u,WestRoute.Center(u),WestRoute.Heading(u));
            townChase.Reset(c);
        }

        void PlaceOnValleyRoad(float x)
        {
            var c = game.Player;
            c.Place(x, valley.Center(x), valley.Heading(x));
            townChase.Reset(c);
        }

        internal void ValleyOverlook(bool river)
        {
            tourLeft = false;
            SetChase(false);
            ShowHud(false);
            var cam = MainCamera;
            cam.transform.position = river ? new Vector3(449,13,-73) : new Vector3(378,95,-112);
            cam.transform.LookAt(river ? new Vector3(505,12,13) : new Vector3(494,1,1));
            cam.fieldOfView = river ? 43 : 46;
        }

        // Offset camera positions for the opt-in scenery capture, in Unity coordinates.
        internal void SceneryShot(int index)
        {
            tourLeft=false;
            SetChase(false);
            ShowHud(false);
            var cam=MainCamera;
            if (index==-1)
            {
                cam.transform.position=new Vector3(49,6,-77);
                cam.transform.LookAt(new Vector3(-15,2,-90));
                cam.fieldOfView=56;
                return;
            }
            if (index<3)
            {
                Vector3[] eyes={new Vector3(384,48,-99),new Vector3(436,5,-67),new Vector3(406,6,-6)};
                Vector3[] aim={new Vector3(490,6,3),new Vector3(490,5,-23),new Vector3(487,8,2)};
                cam.transform.position=eyes[index];
                cam.transform.LookAt(aim[index]);
                cam.fieldOfView=index==0?53:50;
                return;
            }
            var path=stunt.Race.Track;
            Vector3 At(int i)=>TrackView.ToUnity(path.P[3*i],path.P[3*i+1],path.P[3*i+2]);
            int n=index==3 ? 103 : 14;
            Vector3 left=TrackView.ToUnity(path.B[3*n],path.B[3*n+1],path.B[3*n+2]);
            cam.transform.position=At(n)+Vector3.up*(index==3?4:22)+left*(index==3?0:27);
            cam.transform.LookAt(At(n+66)+Vector3.up*(index==3?1:-5));
            cam.fieldOfView=index==3?61:56;
        }

        WeatherParticles weatherFx;
        string weatherMode;
        float weatherTime,stormAmount,wetRoad;
        public void SetWeather(string mode) => weatherMode=mode;
        internal void SignalShot(double phase,bool reset=false)
        {
            if(reset)
            {
                game.Player.Place(-43,3,Math.PI/2);
                MountainCamera(new Vector3(-23,7,-12),new Vector3(5,2,-4));
            }
            traffic.JunctionPreview(phase,reset);
        }
        internal void WeatherShot(string mode,float seconds)
        {
            weatherTime=seconds;
            weatherMode=mode;
            stormAmount=wetRoad=mode=="storm"?1:mode=="changing"?DriveWeather.Storm(seconds):0;
        }
        void UpdateWeather()
        {
            var cam=MainCamera;
            if(sky==null || cam==null) return;
            if(weatherMode==null) weatherMode=GameSettings.Get(GameSettings.Weather);
            bool world=stunt==null;
            float dt=paused || !world?0:Mathf.Min(Time.deltaTime,.1f);
            if(game!=null && game.Driving) weatherTime+=dt;
            float target=weatherMode=="changing"?DriveWeather.Storm(weatherTime):weatherMode=="storm"?1:0;
            stormAmount=Mathf.MoveTowards(stormAmount,target,dt*.38f);
            float precipitation=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.9f,stormAmount));
            float dry=weatherMode=="clear"?.38f:.04f;
            wetRoad=Mathf.MoveTowards(wetRoad,precipitation,dt*(precipitation>wetRoad?.26f:dry));
            if(ride!=null) ride.Wetness=world?wetRoad:0;
            var p=cam.transform.position;
            float snow=DriveWeather.Snow(p.y);
            bool sheltered=DriveWeather.InTunnel(p.x,p.z);
            if(game!=null && game.Driving && game.Player!=null)
                sheltered|=DriveWeather.InTunnel((float)game.Player.Pos.X,-(float)game.Player.Pos.Z);
            Shader.SetGlobalVector("_TownWeather",new Vector4(world?wetRoad:0,0,0,0));
            sky.Weather(weatherTime,world?stormAmount:0,snow);
            float amount=world && !sheltered?precipitation:0;
            if(weatherFx==null && amount>.015f) weatherFx=new WeatherParticles();
            weatherFx?.Frame(cam,amount,snow,paused,ScenicGraphics.Tier=="low");
        }

        public void SetTimeOfDay(string name)
        {
            EnsureSky();
            if (sky != null) sky.SetTimeOfDay(name);
        }

        public void SetSkyQuality(string setting)
        {
            EnsureSky();
            if (sky != null) sky.SetQuality(setting);
        }

        public void SetPaused(bool on)
        {
            paused = on;
            hud?.Switches.Input.Clear();
            if (touchControls != null) touchControls.SetPaused(on);
            if (stunt != null) stunt.Paused = on;
        }

        // The drive ends (main.js endMode, and quitting to the menu): the mode, the race and the player's car go, and the HUD, the results
        // and the marks go with them. A stunt track's objects go too. The chase camera stops, and the streaming goes back to the menus' focus.
        public void StopDrive()
        {
            StopStunt();
            tourLeft = false;
            if (game != null) game.EndDrive();
            if (sound != null) sound.Do(s => { s.Drive(null, false, 0); s.SirenLevel(0); }); // main.js endMode: no engine, no siren
            if (hud != null)
            {
                hud.HideResults();
                ShowHud(false);
            }
            if (raceMarks != null) raceMarks.HideAll();
            resultsShown = false;
            paused = false;
            SetChase(false);
            if (menus && menuFocus != null) focus = menuFocus;
        }

        // The plush parts of a kind of car: its body, without its wheels, and the measures its wheels go by. The wheels are drawn
        // apart, so they can turn (DrawCar).
        sealed class CarParts
        {
            public Mesh Body;
            public double WheelX, WheelZ, Wr;
        }

        void DrawCars()
        {
            foreach (Car car in game.Cars)
            {
                if (car.WreckT > 0) continue;
                if (car == game.Player && chase != null && chase.enabled && townChase.DriverView) continue;
                CarParts parts = CarPartsOf(car.Type, car == game.Player && ColourOf != null ? ColourOf(car.Type) : null);
                if (parts == null) continue;
                double[] body = TownCarBody.Matrix(car.Pos.X, car.Pos.Y, car.Pos.Z, car.Heading, BodyPose.TownPitch(car), BodyPose.Roll(car), car.Squash);
                double[] group = PlushMath.TRS(car.Pos.X, car.Pos.Y, car.Pos.Z, car.Heading);
                DrawCar(parts, body, group, car.Spin, car.SteerVis, car.OnGround, car);
            }
        }

        // Draws a car: its body, which pitches and rolls with it, and its four wheels. The wheels hang from the car's group, which turns
        // with the heading only (vehicles.js), so they stay level. Each rolls by spin, and the front pair also turns by steer.
        void DrawCar(CarParts parts, double[] body, double[] group, double spin, double steer, bool grounded, Car car = null)
        {
            Matrix4x4 tilt = car != null ? ride.Tilt(car) : Matrix4x4.identity;
            Graphics.DrawMesh(parts.Body, tilt * TownFrame.ToMatrix(body), plush, 0, null, 0, null, ShadowCastingMode.On, true);
            EnsureWheels();
            Matrix4x4 at = tilt * TownFrame.ToMatrix(group);
            if (grounded && contactCount < ContactLimit)
            {
                // Use the same mirrored, yaw-only transform as the wheels. No floating decal at curbs or on jumps.
                contactCentres[contactCount] = new Vector4(at.m03, at.m13, at.m23, (float)parts.Wr);
                contactAxes[contactCount] = new Vector4(at.m00, at.m20, (float)parts.WheelX, (float)parts.WheelZ);
                contactCount++;
            }
            foreach (int sx in new[] { 1, -1 })
            {
                foreach (int sz in new[] { 1, -1 })
                {
                    int corner = (sx > 0 ? 0 : 2) + (sz > 0 ? 0 : 1);
                    double lift = car?.WheelTravel?[corner] ?? 0;
                    double[] wheel = PlushMath.TRS(sx * parts.WheelX, parts.Wr + lift, sz * parts.WheelZ, sz > 0 ? steer : 0, spin, 0);
                    Graphics.DrawMesh(sx > 0 ? wheelPlain : wheelMirrored, at * TownFrame.ToMatrix(wheel), plush, 0, null, 0, null, ShadowCastingMode.On, true);
                }
            }
        }

        // The two wheel meshes, made once: the wheel as vehicles.js draws it, and the left-hand one, which vehicles.js mirrors (scale.x = -1)
        // so its hub button faces outward. The mirror is made in the game's frame, and the town's frame then turns it as it turns every mesh.
        void EnsureWheels()
        {
            if (wheelPlain != null) return;
            wheelPlain = TownFrame.ToMesh(CarModels.Wheel(), "Car wheel");
            wheelMirrored = PlushCar.ToMesh(PlushMesh.From(CarModels.Wheel()).InUnityFrame(true).MirrorZ(false), "Car wheel mirrored");
        }

        // The plush parts of a kind of car, from the game's own geometry (CarModels), built once and in the town's frame. The panels
        // that take the paint (the body, the roof, the stripes) get the chosen colour multiplied in, as the track's cars do; the tyres,
        // the windows and the trim keep their own. A kind with no model yet has none, so its cars are not drawn.
        CarParts CarPartsOf(string type, string colour)
        {
            string key = type + "|" + (colour ?? "");
            CarParts parts;
            if (carMeshes.TryGetValue(key, out parts)) return parts;
            parts = null;
            if (CarModels.IsPorted(type))
            {
                string paint = colour ?? CarModels.DefaultColour(type);
                CarModels.Built built = CarModels.Build(type, paint, true, false);
                parts = new CarParts { Body = TownFrame.ToMesh(built.Body, "Car " + type, PlushMath.LinearFromHex(paint)), WheelX = built.WheelX, WheelZ = built.WheelZ, Wr = built.Wr };
            }
            carMeshes[key] = parts;
            return parts;
        }

        // main.js update(): the physics runs in up to eight steps of at most 1/120 s, and each step collides the cars with the props
        // (collide). Only the cars that have been knocked loose knock props over. While the joyride runs, TownGame does this itself,
        // in its steps, for the loose traffic as well.
        void CollideProps(float dt)
        {
            if (props == null) return;
            double step = Math.Min(dt, 0.1);
            int steps = (int)Math.Max(1, Math.Min(8, Math.Ceiling(step * 120 - 0.01)));
            looseCars.Clear();
            traffic.AddLooseCars(looseCars);
            for (int s = 0; s < steps; s++)
            {
                foreach (TrafficCar car in looseCars) props.Collide(car, smashProp);
            }
        }

        // updateLOD: which chunks show their full detail, and which wheels show their near shape, from the camera and the focus.
        // The game's frame has z minus Unity's, so the camera and focus z are negated.
        void UpdateLevelOfDetail()
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            if (cam == null) return;
            Vector3 c = cam.transform.position;
            Vector3 f = focus != null ? focus.position : c;
            TownLod.UpdateChunks(boxes, lods, c.x, -c.z, f.x, -f.z, lod0Radius, shadowSpan * 1.5);
            foreach (WheelView view in wheels) TownLod.UpdateWheel(view.Wheel, c.x, -c.z, lod0Radius);
        }

        // A chunk draws its full-detail run or its far-detail run. Its far-detail solids cast shadows at either level, as the
        // shadow pass of town.js draws them.
        void DrawChunks()
        {
            for (int i = 0; i < chunkMeshes.Length; i++)
            {
                Mesh mesh = chunkMeshes[i];
                if (mesh == null) continue;
                int run = lods[i] == 0 ? TownChunkMesh.Lod0 : TownChunkMesh.Lod1;
                Graphics.DrawMesh(mesh, Matrix4x4.identity, plush, 0, null, run, null, ShadowCastingMode.Off, true);
                if (castsShadow[i])
                    Graphics.DrawMesh(mesh, Matrix4x4.identity, plush, 0, null, TownChunkMesh.Shadow, null, ShadowCastingMode.ShadowsOnly, false);
            }
        }

        // The copies in chunks at full detail, drawn by instancing a batch at a time.
        void DrawPieces()
        {
            foreach (PieceModel model in pieceModels)
            {
                int n = 0;
                foreach (PieceCopy copy in model.Copies)
                {
                    if (lods[copy.Chunk] != 0) continue;
                    batchMatrices[n] = copy.Matrix;
                    batchColours[n] = copy.Colour;
                    n++;
                    if (n == Batch)
                    {
                        DrawBatch(model.Mesh, n, ShadowCastingMode.On, true);
                        n = 0;
                    }
                }
                if (n > 0) DrawBatch(model.Mesh, n, ShadowCastingMode.On, true);
            }
        }

        // Each wheel shows its near or far shape, turned by the clock (town.js's update), and its twelve gondolas, which always show.
        void DrawWheels()
        {
            double clock = Time.time;
            foreach (WheelView view in wheels)
            {
                TownWheel wheel = view.Wheel;
                Matrix4x4 at = TownFrame.ToMatrix(WheelMatrix(wheel, TownAnimated.WheelTurn(clock)));
                if (wheel.NearShown) Graphics.DrawMesh(view.Near, at, plush, 0, null, 0, null, ShadowCastingMode.On, false);
                if (wheel.FarShown) Graphics.DrawMesh(view.Far, at, plush, 0, null, 0, null, ShadowCastingMode.On, false);
                for (int k = 0; k < TownAnimated.Gondolas; k++)
                {
                    batchMatrices[k] = TownFrame.ToMatrix(TownAnimated.GondolaMatrix(wheel, k, clock));
                    batchColours[k] = view.Colours[k];
                }
                DrawBatch(view.Gondola, TownAnimated.Gondolas, ShadowCastingMode.On, false);
            }
        }

        // One instanced draw of the first count copies in the batch arrays.
        void DrawBatch(Mesh mesh, int count, ShadowCastingMode shadows, bool receive)
        {
            block.SetVectorArray(ColourName, batchColours);
            Graphics.DrawMeshInstanced(mesh, 0, tinted, batchMatrices, count, block, shadows, receive, 0);
        }

        // A wheel's game matrix: turned about z by the angle, then moved to its hub (sixteen elements, column by column).
        static double[] WheelMatrix(TownWheel wheel, double turn)
        {
            double c = Math.Cos(turn), s = Math.Sin(turn);
            return new double[] { c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, wheel.X, wheel.Y, wheel.Z, 1 };
        }

        // An instance colour in linear RGB, or white where a copy has none (plushchunks.js sets every piece's colour).
        static Vector4 Colour(double[] c)
        {
            return c == null ? Vector4.one : new Vector4((float)c[0], (float)c[1], (float)c[2], 1f);
        }

        // ITownView: the joyride's banners, popups and toasts go to the HUD.
        public void Big(string text, string tone)
        {
            if (hud != null) hud.Big(text, tone);
        }

        public void Popup(string text, string colour)
        {
            if (hud != null) hud.Popup(text, colour);
        }

        public void Toast(string text)
        {
            if (hud != null) hud.Toast(text);
        }

        public void Sparkle(double x, double y, double z, int n, string colour)
        {
            particles.Sparkle(x, y, z, n, colour);
        }

        // ITownView: the joyride's sounds, for the game's calls (null where there are none)
        public ITownSound Sounds { get { return townSound; } }

        public void Coin() { townSound?.Coin(); }

        // The garage's car is shown with its engine, as main.js's showcase does; the menus' music sits at its level (main.js musicVolume).
        internal void EndShowcase() => sound?.Do(s=>s.EndShowcase());
        public void ShowcaseCar(string type) { townSound?.Showcase(type); }

        public void MusicLevel(double level)
        {
            if (sound != null) sound.Do(s => s.MusicVolume(level));
        }

        // WorldMarks.setButtons: the golden buttons not yet found, bobbing and turning at the joyride's time. They are drawn each frame the joyride
        // asks for them, so they stop when it stops (modes.js hides them with the rest of the marks).
        public void ShowButtons(IList<JoyButton> buttons, double seconds)
        {
            if (plush == null) return;
            if (goldenButton == null)
            {
                goldenButton = TownFrame.ToMesh(RaceModels.Button(), "Golden button");
                pickupLight = new MaterialPropertyBlock();
                pickupLight.SetFloat("_WackyPickup", 1f);
            }
            foreach (JoyButton b in buttons)
            {
                if (b.Got) continue;
                Graphics.DrawMesh(goldenButton, TownFrame.ToMatrix(RaceModels.ButtonPlace(b.X, b.Y, b.Z, seconds)), plush, 0, null, 0, pickupLight,
                    ShadowCastingMode.On, false);
            }
        }

        // ui.js results and hud(false): the race's results come up over the town, and the HUD goes until the next start.
        public void ShowResults(RaceResult result)
        {
            if (front != null) front.OnResults();
            resultsShown = true;
            if (hud == null) return;
            ShowHud(false);
            hud.ShowResults(result);
        }

        // The race's marks go when the race ends (the game's endMode), so that nothing is drawn until the next race begins.
        public void HideMarks()
        {
            if (raceMarks != null) raceMarks.HideAll();
        }

        public void Stuffing(double x, double y, double z, double count, double size)
        {
            particles.Stuffing(x, y, z, (int)count, size);
        }

        public void Stuffing(double x, double y, double z, double count, double size, string colour)
        {
            particles.Stuffing(x, y, z, (int)count, size, colour);
        }

        public void Splash(double x, double y, double z, double count, double power)
        {
            particles.Splash(x, y, z, (int)count, power);
        }

        // main.js wrecked: the scraps come in the car's colour, as the car is drawn (the player's chosen colour), and four dark ones for its
        // wheels, which go too.
        public void Wreck(Car car)
        {
            string colour = car == game.Player && ColourOf != null ? ColourOf(car.Type) : null;
            colour = colour ?? CarModels.DefaultColour(car.Type);
            particles.Scraps(car.Pos.X, car.Pos.Y + 1, car.Pos.Z, 12, colour, 1.2);
            particles.Scraps(car.Pos.X, car.Pos.Y + 1, car.Pos.Z, 4, "#2f3040", 1.1);
        }

        public void BlastRing(double x, double y, double z)
        {
            fx.BlastRing(x, y, z);
        }

        public void ShovePeople(double x, double z, double r, IDanger src)
        {
            if (people != null) people.ShovePeople(x, z, r, src);
        }

        // main.js reset(car): the town's camera drops in behind the player's car. The follow point is the target for the menus' camera.
        public void ResetChase(Car car)
        {
            if (chase != null && follow != null) chase.target = follow;
            if (townChase != null) townChase.Reset(car);
        }

        // main.js bump(s): a knock shakes the chase camera for a moment.
        public void Bump(double s)
        {
            if (chase != null) chase.Bump(s);
        }

        // camera.js blocked(x, y, z): is (x, y, z) inside something tall? The town's solid boxes and round things, with a margin of 0.6 m.
        // The game's frame, as the camera works in it.
        readonly List<TownSolid> cameraSolids = new List<TownSolid>();
        bool CameraBlocked(double x, double y, double z)
        {
            cameraSolids.Clear();
            solids.Solid.Query(x - 0.6, z - 0.6, x + 0.6, z + 0.6, cameraSolids);
            return TownChase.IsBlocked(cameraSolids, x, y, z);
        }

        // camera.js town.groundAt(x, z).h: the ground's height, which the camera does not dip below.
        double GroundHeight(double x, double z)
        {
            return layout.GroundAt(x, z).H;
        }

        void OnDestroy()
        {
            Release();
        }

        // Releases the meshes and materials, and clears the contact shadows so the other plush shows none. OnDestroy calls it in Play
        // mode. In Edit mode Unity sends OnDestroy only to [ExecuteAlways] scripts, so the editor tests call it themselves before they
        // destroy the view. A second call does nothing.
        public void Release()
        {
            if (released) return;
            Shader.SetGlobalVector("_WackyHeadlight", Vector4.zero);
            Shader.SetGlobalVector(BeamVector,Vector4.zero);
            Shader.SetGlobalVector(ScenicTime,Vector4.zero);
            ride?.Dispose();
            valley?.Dispose();
            west?.Dispose();
            high?.Dispose();
            ribbonTrim?.Dispose(); ribbonTrim=null;
            weatherFx?.Dispose();
            Shader.SetGlobalVector("_TownWeather",Vector4.zero);
            released = true;
            Shader.SetGlobalVector("_TownAoXform", Vector4.zero);
            if (sky != null)
            {
                sky.Release();
                Shader.SetGlobalVector("_WackySkyLight", Vector4.zero);
                Shader.SetGlobalVector("_WackyGroundLight", Vector4.zero);
            }
            Discard(contactShadows);
            Discard(goldenButton);
            Discard(plush);
            Discard(tinted);
            Discard(pointer);
            Discard(pointerEdge);
            Discard(countryside);
            foreach (CarParts parts in carMeshes.Values) if (parts != null) Discard(parts.Body);
            Discard(wheelPlain);
            Discard(wheelMirrored);
            if (follow != null) Discard(follow.gameObject);
            if (hud != null) hud.Release();
            if (traffic != null) traffic.Release();
            if (people != null) people.Release();
            if (propsView != null) propsView.Release();
            if (chunkMeshes != null)
                foreach (Mesh mesh in chunkMeshes) Discard(mesh);
            foreach (PieceModel model in pieceModels) Discard(model.Mesh);
            foreach (WheelView view in wheels)
            {
                Discard(view.Near);
                Discard(view.Far);
                Discard(view.Gondola);
            }
        }

        bool released;

        // Destroys an asset: at once when play mode is not running (the editor tests build the view that way), and later in play
        // mode. A missing asset is skipped.
        static void Discard(UnityEngine.Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(asset);
            else UnityEngine.Object.DestroyImmediate(asset);
        }
    }
}
