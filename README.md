<p align="center"><img src="docs/banner-21x9.jpg" alt="Neon Inferno Ultrawide mod"></p>

<h1 align="center">Neon Inferno Ultrawide</h1>

<p align="center"><b>English</b> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

<p align="center">
  <a href="https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/releases/latest/download/NeonInferno-Ultrawide.zip"><b>⬇ DOWNLOAD THE MOD (.zip)</b></a>
</p>

Real ultrawide support for [Neon Inferno](https://store.steampowered.com/app/2957720/Neon_Inferno/) on PC. The game shows more of the stage on the sides, with no stretching, no cropping and no black bars.

![16:9 original above, 21:9 with the mod below](docs/before-after.png)

*Top: the original 16:9 picture. Bottom: the same scene in 21:9 with the mod.*

## What it does

- Fills 21:9 and 32:9 screens, in stages, menus, the stage map and cutscenes.
- Removes the invisible walls at the old 16:9 edges. The player, the motorcycle and the crosshair reach the real edge of the screen.
- Enemies come in from outside the wide screen and use its full width.
- Health and score move to the corners of the screen.
- Detects your screen by itself. On 16:9, 16:10 and 4:3 screens the game stays as it was.

## Install

1. Close the game.
2. **[Download the zip](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/releases/latest/download/NeonInferno-Ultrawide.zip)**.
3. In Steam, right-click **Neon Inferno** > **Manage** > **Browse local files**. This opens the game folder, wherever it is installed.
4. Extract **everything** in the zip into that folder. No game file is replaced.
5. Start the game from Steam. The first start takes a little longer.

The folder should look like this:

```
NEON INFERNO.exe
winhttp.dll
doorstop_config.ini
BepInEx\plugins\NeonInfernoUltrawide.dll
```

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
| 16:9, 16:10, 4:3 | Same as the original game |

## Settings (optional)

**F10** turns ultrawide on and off while you play.

After the first start, you can edit `BepInEx\config\community.neoninferno.ultrawide.cfg`:

| Setting | What it does |
| --- | --- |
| `AspectRatio = auto` | Uses your screen's ratio |
| `AspectRatio = 21:9` | Forces a ratio. On a 16:9 monitor this gives a wide picture with bars above and below |
| `HudAtScreenEdges = false` | Keeps health and score in the central area |
| `ToggleKey = F10` | Changes the on/off key |

## Problems?

- **Nothing changed:** check that `BepInEx\LogOutput.log` exists. If it doesn't, the files went to the wrong folder.
- **The game was updated and something looks wrong:** the mod skips parts of the game it no longer recognizes. Turn it off with F10 and report it.
- **Anything else:** [open an issue](https://github.com/Vevo999/Neon-Inferno-Ultrawide-Fix/issues), attach `BepInEx\LogOutput.log` and say which stage it was. The log can show your Windows user name if the game is inside your user folder, so check it before you post.

Known limits: two spots are still pits, as in the original game (the gap between the elevator platforms in stage 6 and the water beside the crates in the flooded room in stage 5).

## Uninstall

Delete `winhttp.dll`. That alone turns the mod off. To remove everything, also delete the `BepInEx` folder, `doorstop_config.ini` and `.doorstop_version`.

## Build it yourself

You need the .NET 8 SDK and the game with the mod (or BepInEx 5) installed:

```
cd src
dotnet build -c Release -p:GameDir="C:\Path\To\Neon Inferno"
```

The result is `src/out/NeonInfernoUltrawide.dll`.

## Credits

This is an unofficial fan mod. It is not made or endorsed by Zenovia Interactive or Retroware, and you need your own copy of the game. Neon Inferno, its logo, characters and artwork belong to their owners. The side pictures in `src/art` were AI-generated to continue the game's own artwork, and the cover uses the game's official art.

The mod runs on [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.4 and [Unity Doorstop](https://github.com/NeighTools/UnityDoorstop), which come in the zip with their licenses (`BepInEx\licenses`).
