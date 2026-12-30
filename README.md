<p align="center"><img src="docs/banner-21x9.jpg" alt="Neon Inferno Ultrawide mod"></p>

<h1 align="center">Neon Inferno Ultrawide + High FPS</h1>

<p align="center"><b>English</b> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

<p align="center">
  <a href="https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/raw/main/download/NeonInferno-Ultrawide.zip"><b>⬇ DOWNLOAD THE MOD (.zip)</b></a><br>Version 1.5.1
</p>

Real ultrawide support and unlocked FPS for [Neon Inferno](https://store.steampowered.com/app/2957720/Neon_Inferno/) on PC. The game shows more of the stage on the sides, with no stretching, no cropping and no black bars, and motion follows your monitor's refresh rate.

![16:9 original above, 21:9 with the mod below](docs/before-after.png)

*Top: the original 16:9 picture. Bottom: the same scene in 21:9 with the mod.*

## What it does

**Ultrawide**

- Fills 21:9 and 32:9 screens, in stages, menus, the stage map and cutscenes.
- Removes the invisible walls at the old 16:9 edges. The player, the motorcycle and the crosshair reach the real edge of the screen.
- Enemies come in from outside the wide screen and use its full width.
- Health and score move to the corners of the screen.
- Detects your screen by itself. On 16:9, 16:10 and 4:3 screens the picture keeps its original size.

**High FPS** (works on any screen, 16:9 included)

- One frame per screen refresh: 120, 144, 165, 240 Hz and so on.
- Motorcycles, drones, platforms and scenery that only moved 60 times per second now move on every frame.
- The game runs at its original speed. Rules and physics are still calculated 60 times per second, because the game counts those steps. The mod draws the positions in between, so what it smooths shows up to 1/60 of a second later.
- Fixes effects and one stage 6 scene that ran too fast above 60 FPS in the original game.

## Install

1. Close the game.
2. **[Download the zip](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/raw/main/download/NeonInferno-Ultrawide.zip)**.
3. In Steam, right-click **Neon Inferno** > **Manage** > **Browse local files**. This opens the game folder, wherever it is installed.
4. Extract **everything** in the zip into that folder. No game file is replaced.
5. Start the game from Steam. The first start takes a little longer.

The folder should look like this:

```
NEON INFERNO.exe
winhttp.dll
doorstop_config.ini
BepInEx\plugins\NeonInfernoUltrawide.dll
BepInEx\plugins\NeonInfernoHighFPS.dll
```

The two mods are independent. If you only want one, delete the other one's `.dll` from `BepInEx\plugins`.

Already using the ultrawide mod? Extract the new zip over it. Your settings are kept.

In full screen the game uses the Windows desktop resolution, so keep Windows at your monitor's own resolution (for example 3440x1440).

### Steam Deck and Linux (Proton)

Follow the same steps, then set this in Steam under **Properties** > **Launch options**:

```
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

## Screens

| Screen | Result |
| --- | --- |
| 21:9 (2560x1080, 3440x1440, 3840x1600) | Full screen |
| 32:9 (3840x1080, 5120x1440) | Full screen |
| Three monitors, 48:9 (5760x1080) | Most stages fill the screen. Menus, cutscenes and some rooms have soft blurred sides |
| 16:9, 16:10, 4:3 | Original picture size, with the high FPS |

## Settings (optional)

**F10** turns ultrawide on and off while you play. **F9** does the same for smooth motion.

After the first start, you can edit the files in `BepInEx\config`.

Ultrawide, `BepInEx\config\community.neoninferno.ultrawide.cfg`:

| Setting | What it does |
| --- | --- |
| `AspectRatio = auto` | Uses your screen's ratio |
| `AspectRatio = 21:9` | Forces a ratio. On a 16:9 monitor this gives a wide picture with bars above and below |
| `HudAtScreenEdges = false` | Keeps health and score in the central area |
| `ToggleKey = F10` | Changes the on/off key |

High FPS, `BepInEx\config\community.neoninferno.highfps.cfg`:

| Setting | What it does |
| --- | --- |
| `FrameRate = monitor` | One frame per screen refresh (V-Sync) |
| `FrameRate = game` | Follows the V-Sync option in the game's menu |
| `FrameRate = 144` | Fixed limit, without V-Sync |
| `SmoothMotion = false` | Turns smooth motion off |
| `ToggleKey = F9` | Changes the on/off key |

## Problems?

- **Nothing changed:** check that `BepInEx\LogOutput.log` exists. If it doesn't, the files went to the wrong folder.
- **The game stops in one place and never goes on:** use only one ultrawide mod. Two at the same time fight over the camera. Delete the other one from `BepInEx\plugins` (`NeonInfernoHighFPS.dll` can stay).
- **The game was updated and something looks wrong:** the mod skips parts of the game it no longer recognizes. Turn it off with F10 or F9 and report it.
- **Anything else:** [open an issue](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/issues), attach `BepInEx\LogOutput.log` and say which stage it was. The log can show your Windows user name if the game is inside your user folder, so check it before you post.

Known limits: two spots are still pits, as in the original game (the gap between the elevator platforms in stage 6 and the water beside the crates in the flooded room in stage 5).

## Uninstall

Delete `winhttp.dll`. That alone turns both mods off. To remove everything, also delete the `BepInEx` folder, `doorstop_config.ini` and `.doorstop_version`.

## Build it yourself

You need the .NET 8 SDK and the game with the mod (or BepInEx 5) installed:

```
dotnet build src/Ultrawide -c Release -p:GameDir="C:\Path\To\Neon Inferno"
dotnet build src/HighFPS -c Release -p:GameDir="C:\Path\To\Neon Inferno"
```

Each `.dll` is created in the `out` folder of its project.

## Versions

- **1.5.1:** Ultrawide 1.4.1. Turns off another ultrawide mod if one is installed and says so on the screen. In the stage 4 restaurant, fixes enemies that could stay just off the screen and stop the stage. High FPS stays at 1.0.0.
- **1.5.0:** adds High FPS 1.0.0. Ultrawide stays at 1.4.0.
- **1.4.0:** first public version, ultrawide only.

## Credits

This is an unofficial fan mod. It is not made or endorsed by Zenovia Interactive or Retroware, and you need your own copy of the game. Neon Inferno, its logo, characters and artwork belong to their owners. The side pictures in `src/Ultrawide/art` were AI-generated to continue the game's own artwork, and the cover uses the game's official art.

The mod runs on [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.4 and [Unity Doorstop](https://github.com/NeighTools/UnityDoorstop), which come in the zip with their licenses (`BepInEx\licenses`).
