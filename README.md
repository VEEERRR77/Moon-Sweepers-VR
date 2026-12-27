# Moon Sweepers VR

![Sweeping the Moon with a toothbrush in VR](media/gameplay.gif)

*[Watch the full clip with sound](media/gameplay.mp4)*

Play **Moon Sweepers** (Steam) in PC VR with head tracking and motion controls.

- Stereo 3D with full head tracking (look and lean)
- **Quest / Touch motion controllers:** sweep where your right hand points, the tool is held in your hand, and you point at items and machines to use them
- **Laser pointer** from the right hand when you're not sweeping, with adjustable colour and brightness
- **Moon map with the laser:** point at the map to move its cursor and press A to select; the station teleport buttons work too. The laser turns bright yellow on the map and switches itself on while the map is open
- **Supply wall and upgrade matrix with the laser:** point at an item or upgrade to select it, press A to use it
- **Building with your hand:** point at a card in the build menu and pull the right trigger to choose it; the piece then follows your right hand across the ground, and a conveyor's far end follows your hand too
- **Garage menu with the laser:** point at a vehicle, fleet row, upgrade, tab or button and pull the right trigger
- **Brushes and hammer in your hand:** brushes sit close and low when you're not sweeping (sweeping on the floor is unchanged); the hammer sits in your hand
- **Internet radio on your wrist:** both grips + Y shows a radio above your left hand; point and pull the right trigger to play, change station or volume. **Search** finds stations by name or genre (on-panel keyboard), and **Save** adds one to your list
- **VR Controls and VR Settings in the pause menu:** two buttons beside the pause menu show every VR control and let you change the main VR settings in game
- **Name tags in 3D:** other players' names float above their heads and face you
- **Update check:** a notice above the main menu when a newer version of the mod is out
- **Point-and-click main menu:** point the laser at anything on the main menu (new game, join game, world settings) and pull the right trigger. Text boxes such as the world name open a **VR keyboard**
- **Research machine menu with the laser**, closer and bigger; the research machine and the motorbike are also easier to point at
- **Pause menu with the laser:** point at any button, setting or slider and pull the right trigger; hold the trigger to drag a slider
- **Robot control menus with the laser:** pick a robot, tab or button with the right trigger
- **Leviathan cargo menu with the laser**
- **Driver's seat view:** the motorbike, ride-on sweepers and crater vehicle put you in the driver's seat (your own head hidden); click the right stick to swap to the chase view. The Leviathan, Lunar sweeper and Mega vacuum stay in third person
- **Pause menu cinema:** the pause menu fills a big screen in a dark room, with VR Controls and VR Settings underneath
- **Handheld vacuums in your hand:** MK1 and MK2 sit upright in your hand and point straight ahead while vacuuming (where they clean is unchanged)
- **Robot tablet in your hand**
- **Comfort:** optional right-stick look up / down, no flickering light effects, optional no bloom
- **Coffee in your hand:** the mug sits in your right hand when you pick up a coffee, and the laser hides until you're done
- **Air hockey and chess in VR:** sit down at the air hockey table and you get a proper view from your end of the table; at the chess table you're seated in the chair you walked up to
- **Chess with the laser:** point at a piece or square and pull the right trigger to pick it up or move it; move dots show black on light squares so you can see them
- **Full-view loading screens:** loading, teleport and studio intro screens fill your view instead of floating in a window
- **Wrist HUD:** dust/inventory, money and notices sit on your left wrist; the tool belt stays at the bottom of your view and the compass at the top
- Menus float in front of you (main and pause menus further back); the field manual and the new-hire contract display properly
- HUD modes: full, wrist only, or none; the screen shading, vignette, motion blur and brush reticle are removed for comfort
- Works anywhere on the Moon, including the far side
- Xbox / PlayStation controllers also work, at the same time
- **Thumb-rest D-pad:** rest your right thumb on the thumb rest and the left stick works as the D-pad
- In-game recenter and height adjustment

Built on [UUVR](https://github.com/Raicuparta/uuvr) and [BepInEx](https://github.com/BepInEx/BepInEx), plus a custom plugin (this repo) that makes them work on the game's Unity 6 engine.

> ☕ **Enjoying the mod?** It's free, and always will be. If you'd like to say thanks, you can
> [buy me a coffee](https://buymeacoffee.com/VEEERRR). It's never expected, but it's always hugely appreciated. Thank you!

> Tested on Moon Sweepers 1.0.5 with a Meta Quest 3S through SteamVR. Other headsets get head tracking and gamepad play; their motion controller buttons are untested. A game update may break the mod until it is updated. Play solo: mods and multiplayer don't mix well.

## Requirements

- Moon Sweepers on Steam (Windows)
- A PC VR headset and **SteamVR**
- A free [Nexus Mods](https://www.nexusmods.com/) account, to download the
  [MoonSweepers BepInEx Patcher](https://www.nexusmods.com/moonsweepers/mods/9) by boverson777.
  That patcher is someone else's work and is **not included** here; the installer walks you through getting it.

## Install

1. Download `MoonSweepersVR-<version>.zip` from [Releases](../../releases) and **extract the whole zip** (e.g. to your Desktop).
2. Close the game, then double-click **`Install.bat`**. If Windows shows "Windows protected your PC", click *More info* > *Run anyway*.

The installer:

1. Finds Moon Sweepers in your Steam library (or asks for the folder) and backs up your save.
2. Downloads **BepInEx 6.0.0-be.791** from the official BepInEx build server.
3. Checks for the **MoonSweepers BepInEx Patcher**. If it isn't installed or already in your Downloads folder, it opens the patcher's Nexus Mods page. You log in, click *Manual download* (then *Slow download*), and the installer spots the file when it lands in Downloads and carries on by itself.
4. Checks that the patcher installed correctly (version 1.0.2).
5. Downloads **UUVR** from Raicuparta's GitHub releases.
6. Installs the VR plugin, its settings and the Quest controller layout.

Every download is checked against the exact file the mod was tested with (SHA-256). Offline? Put the files in your Downloads folder first and the installer will use them. A log of each run is saved as `install-log.txt` next to `Install.bat`.

Then: **connect your headset and start SteamVR**, then launch Moon Sweepers from Steam. The first launch takes a minute or two longer while BepInEx prepares the game.

### Installing by hand

1. Extract [BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.791](https://builds.bepinex.dev/projects/bepinex_be) into the game folder (next to `MoonSweepers.exe`).
2. Put `MoonSweepers.ModEngine.dll` from the [Nexus patcher](https://www.nexusmods.com/moonsweepers/mods/9) in `BepInEx\patchers\MoonSweepers.ModEngine\`.
3. From [UUVR](https://github.com/Raicuparta/uuvr/releases)'s `uuvr-il2cpp-legacy.zip`, copy `patchers\*` to `BepInEx\patchers\uuvr-il2cpp-legacy\` and `plugins\*` to `BepInEx\plugins\uuvr-il2cpp-legacy\`.
4. From the release zip's `files\mod` folder: copy `BepInEx\` into the game folder, and copy `SteamVR\bindings_oculus_touch.json` into `BepInEx\patchers\uuvr-il2cpp-legacy\CopyToGame\Data\StreamingAssets\SteamVR\`.

## Controls

**Quest / Touch controllers**

| Input | Does |
|---|---|
| Point right hand | Aim the tool, highlight items and machines (laser shows where) |
| Left stick | Move |
| Right thumb on the thumb rest + left stick | D-pad |
| Right stick | Turn and look up / down |
| Triggers | LT / RT (right trigger sweeps) |
| Grips | LB / RB |
| A, B, X, Y | A, B, X, Y (A = jump) |
| Right grip + B / Left grip + Y | Start / Select |
| Both grips + A (or click both sticks) | Recenter the view |
| Both grips + right stick up / down | Raise / lower your view |
| Both grips + X | Laser on / off |
| Both grips + Y | Show / hide the wrist radio |
| Both grips + right stick left / right | Laser colour (yellow, blue, red, green, white) |
| Both grips + left stick left / right | Laser brightness |
| Both grips + left stick up / down | Held-tool height (gamepad play) |
| Both grips + click left stick | HUD: full → hand only → none |

On the tool upgrade / supply wall screen the left stick steps through items.

On the **moon map**, **supply wall** and **upgrade matrix**, point the laser at what you want and press **A** to select it. The laser switches on, turns bright yellow and stops on the screen while these are open.

At the **chess table**, point the laser at a piece and pull the **right trigger** to pick it up, then point at a square and pull it again to move. At the **air hockey table** the laser switches off.

On the **main menu**, **pause menu**, **robot control menus**, **research machine menu** and **Leviathan cargo menu**, point the laser and pull the **right trigger**. Pointing at a text box (world name, crew search, host password) opens a VR keyboard: point at keys and pull the trigger, then **Done**. The new-hire contract is signed with the right trigger as normal.

In a vehicle with a driver's seat view, **click the right stick** to swap between the seat and the chase view.

In the **garage menu**, point the laser at a card, row, tab or button and pull the **right trigger** to press it.

In the **build menu**, point at a card and pull the **right trigger** to choose it. While placing, the piece (or the end of a conveyor) follows where your right hand points; confirm as normal.

**Steam Frame controllers**

The Steam Frame controllers get their own layout (picked automatically by SteamVR): A, B, X, Y, the D-pad and the bumpers work like a gamepad, **View** is Select and **Menu** is Start. The grips also work as LB / RB, so all the *both grips +* shortcuts above work the same. There's no thumb-rest D-pad on the Frame (it has a real one).

**Xbox / PlayStation controller**

| Input | Does |
|---|---|
| LB + RB + A (or click both sticks) | Recenter |
| LB + RB + D-pad up / down | View height |
| LB + RB + D-pad right / left | Tool height |
| LB + RB + X | Laser on / off |
| LB + RB + Y | Laser colour |
| LB + RB + click left stick | HUD: full → hand only → none |

Keyboard: F9 recenter, F11 / F10 view height.

## Settings

`BepInEx\config\claude.moonxrstarter.cfg` (edit with the game closed). Highlights:

| Section | Setting | What it does |
|---|---|---|
| `[VR Start]` | Start SteamVR | Start SteamVR with the game if it isn't running |
| `[Head Tracking]` | Height Offset, Tool Height Offset | View and tool height (also adjustable in game) |
| `[Motion Controls]` | Enabled, Hand Interaction | Motion controls on/off; point-to-use on/off |
| `[Motion Controls]` | Laser Pointer, Laser Colour, Laser Brightness, Laser Length | Laser options |
| `[Motion Controls]` | Thumb Rest D-pad, Thumb Rest Hold Seconds | Left stick becomes the D-pad once your right thumb has rested on the thumb rest this long |
| `[Motion Controls]` | Build Menu Laser | Choose build menu cards by pointing + right trigger (off: left stick + trigger/A) |
| `[Motion Controls]` | Coffee Cup In Hand, Coffee Cup Offset X/Y/Z | Hold the coffee mug in your right hand, and where it sits |
| `[Motion Controls]` | Hide Reticle | Hide the brush reticle (cleaning still works) |
| `[Air Hockey VR]` | Keep Normal View, Player End, Eye Height Above Table Base, Distance Behind End, Side Offset | Air hockey view: off to keep the game's camera; which end you play from (`Auto`, `Left`, `Right`) and where your eyes sit |
| `[Chess VR]` | Seated View, Eye Height Above Seat, Lean Toward Table, Flip Move Dot Colours | Chess: sit in the chair, eye height and lean; flip which squares get black dots if your board is the other way round |
| `[Hand HUD]` | Hand, Width, Height Above Hand | Wrist HUD on `Left`, `Right` or `Off`, its size and height |
| `[VR UI]` | Distance, Width, Height Offset | Menu panel placement |
| `[VR UI]` | Main Menu Distance | How far back the main and pause menus sit |
| `[VR UI]` | Compass Size / Raise, Tool Belt Size / Lower | Size and position of the compass and tool belt |
| `[VR UI]` | Map Width, Teleport Panel Size | Moon map size; optionally show the teleport list as its own bigger panel |
| `[VR UI]` | Tools Screen Width | Size of the supply wall, upgrade matrix and garage screens |
| `[VR UI]` | Build Menu Width | Size of the build menu |
| `[VR UI]` | Garage Menu Distance, Garage Menu Size | Where the garage menu appears and how big |
| `[VR UI]` | Full View Loading Screens, Loading Logo Size, Studio Intro Lower | Full-view loading screens, their logo size, and the intro's height |
| `[VR UI]` | Studio Intro Logo Size, Studio Intro Speed | Size of the developer logo on the intro, and how fast the intro plays |
| `[VR UI]` | HUD Mode | `Full`, `Hand Only` (just the wrist HUD) or `None` (also stepped through in game) |
| `[VR UI]` | Field Manual Width, Field Manual Zoom Out, Field Manual Face On | Field manual panel |
| `[Motion Controls]` | Brush Pull In, Brush Lower, Brush Closer To Body, Brush Offset Fade | Where a held brush sits when you're not sweeping |
| `[Motion Controls]` | Laser Click Menus | Menus you can point at and click (canvas names, comma-separated) |
| `[Motion Controls]` | Vacuum Pull In, Vacuum Tilt Left, Vacuum Straight In Use, Vacuum Use Turn | Where the handheld vacuums sit, their tilt, and pointing straight ahead while vacuuming |
| `[Motion Controls]` | Research Aim Assist, Aim Assist Vehicles, Aim Assist Radius | Make the research machine and listed vehicles easier to point at |
| `[VR UI]` | Vehicle Eye Height, Vehicle Eye Forward, Vehicle Hide Own Head, Vehicle Third Person | Driver's seat view placement, and which vehicles always stay in third person |
| `[VR UI]` | Research Menu Size, Research Menu Distance | Size and distance of the research machine menu |
| `[VR UI]` | Pause Menu Cinema, Pause Cinema Distance, Pause Cinema Width | The pause menu's big screen |
| `[Motion Controls]` | Hammer Offset X/Y/Z | Nudge the hammer in your hand |
| `[Diagnostics]` | Performance Log | Log the mod's own timings and slow frames (for tracking down stutters) |
| `[Radio]` | Enabled, Stations, Volume, Height Above Hand, Width | Wrist radio: station list (`Name|URL; Name|URL`), volume and panel placement |
| `[Name Tags]` | Enabled, Max Distance, Size | Other players' names above their heads |
| `[Updates]` | Check For Updates | Check GitHub for a newer version at start-up and show a notice above the main menu |
| `[Comfort]` | Disable Motion Blur, Disable Vignette | Comfort tweaks |
| `[Comfort]` | Hide Broken Pink Objects | Hide objects the game can't draw in VR (they show as pink boxes) |

## Troubleshooting

- **Game on the monitor but not in the headset:** the mod is waiting for SteamVR to find your headset (a message on the monitor says so). Connect the headset (Quest: start Quest Link), then start or restart SteamVR. VR comes on by itself, without restarting the game.
- **Motion controller buttons do nothing:** SteamVR > Settings > Controllers > Manage controller bindings > Moon Sweepers > choose the default binding.
- **Highlighting or prompts behave oddly:** set `Hand Interaction = false` under `[Motion Controls]`.
- **Wrist HUD in the way:** set `Hand = Off` under `[Hand HUD]` to put the HUD back in front of you.
- **No mods load:** `BepInEx\LogOutput.log` should contain `Chainloader startup complete`. If it doesn't, check the patcher is in `BepInEx\patchers\MoonSweepers.ModEngine\`.

## Uninstall

Delete `BepInEx`, `dotnet`, `winhttp.dll`, `doorstop_config.ini` and `.doorstop_version` from the game folder, then in Steam: *Properties > Installed Files > Verify integrity of game files*.

## Building from source

Needs the [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) and a Moon Sweepers install that already has BepInEx and the patcher and has been launched once.

```
cd src
dotnet build -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Moon Sweepers"
```

### Release zip layout

```
Install.bat
README.txt
files\install.ps1
files\mod\BepInEx\plugins\MoonXrStarter\MoonXrStarter.dll
files\mod\BepInEx\config\claude.moonxrstarter.cfg
files\mod\BepInEx\config\raicuparta.uuvr-legacy.cfg
files\mod\SteamVR\bindings_oculus_touch.json
```

Source files: `Plugin.cs` (settings, starts OpenVR), `HeadTracking.cs`, `UiToWorld.cs` (menus/HUD panels), `HudLayout.cs` (wrist HUD), `MotionControls.cs` + `XrPadSource.cs` + `VirtualPad.cs` (controllers), `Laser.cs`, `MenuFix.cs` (supply-wall navigation), `Comfort.cs` (blur/vignette, image cameras), `ManualView.cs` (field manual framing), `ScreenProbe.cs` (diagnostics).

`Install.bat` comes from `installer\`, `files\install.ps1` from `installer\install.ps1`, and `files\mod` from `mod\` plus the built DLL. If you update a dependency, update its URL and SHA-256 at the top of `install.ps1`.

## Credits and licences

- **This project:** MIT (see [LICENSE](LICENSE)).
- **[NAudio](https://github.com/naudio/NAudio)** by Mark Heath, MIT. Plays the wrist radio; included in the zip.
- **Bamasuperman** for the air hockey camera fix and for testing. Officially, any bug in any part of the mod is his fault.
- **[UUVR](https://github.com/Raicuparta/uuvr)** by Raicuparta, GPL-3.0. Downloaded by the installer from its official releases; not included.
- **[BepInEx](https://github.com/BepInEx/BepInEx)**, LGPL-2.1. Downloaded by the installer from builds.bepinex.dev; not included.
- **[MoonSweepers BepInEx Patcher](https://www.nexusmods.com/moonsweepers/mods/9)** by boverson777. Not included or re-hosted: users download it from Nexus Mods themselves. Please endorse it there.

## Support

If this mod made your day a bit better, please consider [buying me a coffee](https://buymeacoffee.com/VEEERRR). Thank you!

Not affiliated with or endorsed by the Moon Sweepers developers.
