# Wacky Town Rampage | Highland 0.1.1
## Handoff for Claude | December 16, 2026

The Windows x64 build is ready for local play and private sharing. Changes are local in WackyPort/unity/WackyTown/Assets and the matching WackyTownUnityTest/Assets/WackyTownPort tree. No remote push. Both copies were compared against the staged files. There are 22 changed files and two new files, DriveWeather.cs and WeatherFlakes.shader. The [pre-change backup manifest](../WackyTownUnityTest/Backups/2026-12-15_BeforeBoreFix/SHA256.txt) covers the originals in both trees.

- [Run the local Windows build](../WackyTownUnityTest/Builds/TownHighland-0.1.1/WackyTown.exe)
- [Shareable ZIP with the unsigned MSI and instructions](../WackyTownUnityTest/Installers/Highland-0.1.1-x64/Wacky-Town-Rampage-Highland-0.1.1-Windows.zip)
- [Build result](../WackyCaptures/2026-12-15_BoreFix/Town/build_result.txt) and [Unity test results](../WackyCaptures/2026-12-15_BoreFix/Tests.xml)

## Quick drive

Choose Joyride. In Settings choose Cycle for Time of day and Storm for Weather. Press M while driving and follow Skyline Pass north. Check the approach to the first tunnel in both directions. Climb past the elevation signs to see rain transition into snow. Try the same braking point on Clear. Select Auto to return to intermittent storms. Existing saves may retain a fixed time of day.

## Road and navigation

TownBuilder.cs used the wrong north coordinate sign for decorative hills. Before the fix, a mesh check counted 478 vertices intruding into the corridor. The collision surface was clear. Corrected the decorative geometry and added regression coverage. Check the 32 PassScreens captures for approaches, exits and the climb.

HighRoute and HighArt include 11 double-sided elevation signs and three destination elevations. Wacky Town is the local zero. Juniper Ridge is 256 ft, Valley Lookout 1,385 ft and Summit City 1,490 ft. The displayed route length follows the roadway for 1.9 mi. Updated driving and menu measurements to mph, mi and ft. Retain Unity's native units internally.

## Intersections and police

Traffic.cs, TrafficView.cs, TownLayout.cs and PlushFabric.shader now use a common simulation clock and intersection offsets. Signal rendering previously ran on shader time while traffic used a separate clock. Each direction has 6 seconds green, 2 seconds yellow and 1 second of all-red clearance before the other direction gets green. The full cycle lasts 18 seconds. Queues stop behind the bar before the crosswalk. The returning intercity routes now use the lights. Tests include a local lane and returning Pine Falls traffic.

Police are still active in Joyride. Property damage and traffic impacts can raise heat to three stars. The existing police spawn and road network is concentrated around Wacky Town. This release does not extend police navigation or add a new northern traffic network. Police behavior was checked in source only. A full pursuit across towns remains untested.

## Weather, lighting and grip

The open-world renderer stays on Unity 6000.7.0f1 and URP 17.7. DriveWeather uses Unity Particle Systems with world-space rain and drifting snow, a custom transparent shader and reduced emission at Low. SkyView and the sky and landscape shaders combine moving cloud cover, directional and ambient light, Unity fog, darker wet pavement and mountain snow. NativeRide applies the road condition to tire grip. No extra weather package is required.

- A full Cycle takes 12 minutes of active play. A fresh profile uses Cycle. Previously saved Day, Sunset or Night choices still work.
- Auto repeats every 293 seconds. Cloud cover builds around 65 seconds, reaches full storm around 105 seconds, then fades between 172 and 214 seconds. Clear and Storm are available for manual testing.
- The snow blend runs from about 650 to 950 ft during precipitation. Full rain uses 79% grip and full snow uses 58%. Covered tunnel sections suppress precipitation and restore ordinary grip. Stunt courses retain their own themes and handling.
- Controlled 45 mph player braking results were 20.7 ft dry, 26.2 ft rain and 35.8 ft snow. These are game tuning values. See the [weather player log](../WackyCaptures/2026-12-15_BoreFix/WeatherPlayer.log).

## Validation and release

Unity Edit Mode passed 122 of 122 with none skipped. Windows build reported zero errors and zero warnings. The weather, pass and junction images below are from the final player a23f4f86. The 19 menu images are from 698e9504 immediately before the final traffic stop position adjustment. The player captures use controlled test positions and conditions. Older GPU frame rates and a second PC were not tested.

Windows Installer initially skipped 44 files during the upgrade. Preserve the actual executable and DLL versions in the MSI File table on future builds. The corrected package upgraded a temporary 0.1.0 installation to 0.1.1, replaced the old registration and passed the Start menu target check. All 199 shipped files matched the build by SHA-256. The test installation was then removed successfully. The ZIP was extracted and both files matched, and the 7-Zip integrity check passed. The MSI is unsigned and Windows may show an unknown publisher notice.

- MSI SHA-256 `76272BAC96D3621742F66C0C731972FB489D4DDFF7FDD8542BCB70FE9EB90E71`
- ZIP SHA-256 `960B0F2A00B31D6A6C91B4E3AB7D70F73C3B7AAE8F0BF5ACE71E2B53CFAD3A43`

## Screenshot index


### WeatherScreens

- [01-day](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/01-day_1920x1080_a23f4f86.png)
- [02-clouds](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/02-clouds_1920x1080_a23f4f86.png)
- [03-rain](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/03-rain_1920x1080_a23f4f86.png)
- [04-tunnel](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/04-tunnel_1920x1080_a23f4f86.png)
- [05-snow](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/05-snow_1920x1080_a23f4f86.png)
- [06-summit](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/06-summit_1920x1080_a23f4f86.png)
- [07-sunset](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/07-sunset_1920x1080_a23f4f86.png)
- [08-night](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/08-night_1920x1080_a23f4f86.png)
- [09-night-rain](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/09-night-rain_1920x1080_a23f4f86.png)
- [10-clear](../WackyCaptures/2026-12-15_BoreFix/WeatherScreens/10-clear_1920x1080_a23f4f86.png)

### JunctionScreens

- [01-red-queue](../WackyCaptures/2026-12-15_BoreFix/JunctionScreens/01-red-queue_1920x1080_a23f4f86.png)
- [02-red](../WackyCaptures/2026-12-15_BoreFix/JunctionScreens/02-red_1920x1080_a23f4f86.png)
- [03-clearance](../WackyCaptures/2026-12-15_BoreFix/JunctionScreens/03-clearance_1920x1080_a23f4f86.png)
- [04-green](../WackyCaptures/2026-12-15_BoreFix/JunctionScreens/04-green_1920x1080_a23f4f86.png)
- [05-moving](../WackyCaptures/2026-12-15_BoreFix/JunctionScreens/05-moving_1920x1080_a23f4f86.png)
- [06-amber](../WackyCaptures/2026-12-15_BoreFix/JunctionScreens/06-amber_1920x1080_a23f4f86.png)

### PassScreens

- [01-north-1204-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-1204-3_1920x1080_a23f4f86.png)
- [01-north-1328-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-1328-3_1920x1080_a23f4f86.png)
- [01-north-1705-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-1705-3_1920x1080_a23f4f86.png)
- [01-north-2285-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-2285-3_1920x1080_a23f4f86.png)
- [01-north-2845-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-2845-3_1920x1080_a23f4f86.png)
- [01-north-316-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-316-3_1920x1080_a23f4f86.png)
- [01-north-3435-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-3435-3_1920x1080_a23f4f86.png)
- [01-north-386-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-386-3_1920x1080_a23f4f86.png)
- [01-north-3924-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-3924-3_1920x1080_a23f4f86.png)
- [01-north-435-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-435-3_1920x1080_a23f4f86.png)
- [01-north-460-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-460-3_1920x1080_a23f4f86.png)
- [01-north-480-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-480-3_1920x1080_a23f4f86.png)
- [01-north-492-0](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-492-0_1920x1080_a23f4f86.png)
- [01-north-492-6](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-492-6_1920x1080_a23f4f86.png)
- [01-north-500-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-500-3_1920x1080_a23f4f86.png)
- [01-north-520-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-520-3_1920x1080_a23f4f86.png)
- [01-north-540-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-540-3_1920x1080_a23f4f86.png)
- [01-north-566-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-566-3_1920x1080_a23f4f86.png)
- [01-north-612-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-612-3_1920x1080_a23f4f86.png)
- [01-north-660-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-660-3_1920x1080_a23f4f86.png)
- [01-north-943-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/01-north-943-3_1920x1080_a23f4f86.png)
- [02-south-360-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-360-3_1920x1080_a23f4f86.png)
- [02-south-435-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-435-3_1920x1080_a23f4f86.png)
- [02-south-460-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-460-3_1920x1080_a23f4f86.png)
- [02-south-480-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-480-3_1920x1080_a23f4f86.png)
- [02-south-500-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-500-3_1920x1080_a23f4f86.png)
- [02-south-520-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-520-3_1920x1080_a23f4f86.png)
- [02-south-540-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-540-3_1920x1080_a23f4f86.png)
- [02-south-562-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-562-3_1920x1080_a23f4f86.png)
- [02-south-580-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-580-3_1920x1080_a23f4f86.png)
- [02-south-612-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-612-3_1920x1080_a23f4f86.png)
- [02-south-660-3](../WackyCaptures/2026-12-15_BoreFix/PassScreens/02-south-660-3_1920x1080_a23f4f86.png)

### MenusScreens

- [01-title](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/01-title_1920x1080_698e9504.png)
- [02-races](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/02-races_1920x1080_698e9504.png)
- [03-races-end](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/03-races-end_1920x1080_698e9504.png)
- [04-parks](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/04-parks_1920x1080_698e9504.png)
- [05-parks-end](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/05-parks-end_1920x1080_698e9504.png)
- [06-garage](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/06-garage_1920x1080_698e9504.png)
- [06b-zippy](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/06b-zippy_1920x1080_698e9504.png)
- [06c-sundae](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/06c-sundae_1920x1080_698e9504.png)
- [06d-hotdog](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/06d-hotdog_1920x1080_698e9504.png)
- [07-upgrades](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/07-upgrades_1920x1080_698e9504.png)
- [07b-zippy](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/07b-zippy_1920x1080_698e9504.png)
- [07c-sundae](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/07c-sundae_1920x1080_698e9504.png)
- [07d-hotdog](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/07d-hotdog_1920x1080_698e9504.png)
- [08-clock](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/08-clock_1920x1080_698e9504.png)
- [09-settings](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/09-settings_1920x1080_698e9504.png)
- [10-graphics](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/10-graphics_1920x1080_698e9504.png)
- [11-pause](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/11-pause_1920x1080_698e9504.png)
- [12-results](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/12-results_1920x1080_698e9504.png)
- [13-clock-results](../WackyCaptures/2026-12-15_BoreFix/MenusScreens/13-clock-results_1920x1080_698e9504.png)
