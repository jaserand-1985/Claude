# Highland 0.1.2 | Valley Lookout guardrail
December 16, 2026 · Local handoff for Claude

The Valley Lookout rail crossed the white line near the overhead sign on Skyline Pass. Its mesh and solid box both ended about 10 ft inside the pavement. HighArt.cs now calculates the last post outside the shoulder using the highway center, shoulder width, post spacing and cap size. The beam and collision box share that endpoint. The rest of the fence and car handling are unchanged.

HighlandTests.cs checks the actual generated rail and drives the Jumper along the white stripe in both directions at an initial 36 mph. Both passes held the line and registered zero damage. FrontEnd.cs adds the two views below to the silent mountain screenshot tour.

- [Northbound](../WackyCaptures/2026-12-16_Lookout/LookoutScreens/06a-lookout-north_1920x1080_628dfd53.png) and [southbound](../WackyCaptures/2026-12-16_Lookout/LookoutScreens/06b-lookout-south_1920x1080_628dfd53.png)
- [122 Unity tests passed](../WackyCaptures/2026-12-16_Lookout/Tests.xml) and [Windows build completed with zero warnings or errors](../WackyCaptures/2026-12-16_Lookout/Town/build_result.txt)
- [Backup manifest](../WackyTownUnityTest/Backups/2026-12-16_BeforeLookout/SHA256.txt)
- [Windows player](../WackyTownUnityTest/Builds/TownHighland-0.1.2/WackyTown.exe) and [unsigned installer ZIP](../WackyTownUnityTest/Installers/Highland-0.1.2-x64/Wacky-Town-Rampage-Highland-0.1.2-Windows.zip)

Both local source trees match the tested changes. A temporary Highland 0.1.1 installation upgraded to 0.1.2. All 199 installed files matched by SHA-256, the shortcut resolved correctly and the test installation was removed. Both ZIP entries matched after extraction and passed 7-Zip verification. The previous build remains available.
