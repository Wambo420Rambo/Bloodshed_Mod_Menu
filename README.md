# Bloodshed Mod Menu · Codex of the Cult

[Download the mod](https://github.com/Wambo420Rambo/Bloodshed_Mod_Menu/releases/latest) · [Installation](#installation) · [Hotkeys](#hotkeys) · [Building](#building)

The Codex is a mod menu for [Bloodshed](https://store.steampowered.com/app/2747550/Bloodshed/). Open it with **M** and click a numeral on the circle to turn the page. Your run pauses while the book is open. Press **M** again to keep playing with your changes.

![The Codex turns from the dashboard to the player settings and the sigil book](docs/images/codex.gif)

[Dashboard](docs/images/dashboard.png) · [Player](docs/images/player.png) · [Look](docs/images/look.png) — screenshots and GIF use sample stats.

The [book and chapter wheel](Menu/Codex/CodexLayout.cs) use [Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework). The hunter's card stays on the left so you can check your health, XP and gold without flipping back to the dashboard.

## Installation

Use the **Windows x64 IL2CPP** build of [BepInEx 6](https://builds.bepinex.dev/projects/bepinex_be). The tested archive is `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.755+3fab71a.zip`. The Codex also needs the [x64 .NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Right-click **Bloodshed** in Steam and choose **Manage → Browse local files**.
2. Extract BepInEx there. You should see `winhttp.dll`, `dotnet/` and `BepInEx/` next to `Bloodshed.exe`.
3. Start Bloodshed and wait for the main menu. The first launch takes longer because BepInEx generates the interop assemblies. Quit the game.
4. Download the **ZIP** from [Releases](https://github.com/Wambo420Rambo/Bloodshed_Mod_Menu/releases/latest) and extract it next to `Bloodshed.exe`. Merge the `BepInEx` folders. If you're upgrading from V1.0, replace the old `mod_menu.dll`.
5. Start Bloodshed in borderless or windowed mode and press **M**.

Keep the `BloodshedMenu` folder next to `plugins`. The standalone `mod_menu.dll` download doesn’t include the overlay.

```text
Bloodshed/
├── Bloodshed.exe
└── BepInEx/
    ├── plugins/
    │   ├── mod_menu.dll
    │   └── Laniakea.Bridge.dll
    └── BloodshedMenu/
        └── BloodshedMenu.exe   (+ its DLLs and Fonts/)
```

**If M does nothing**, check `BepInEx/LogOutput.log`. A line starting with `Codex not found at` tells you exactly where the plugin looked for the EXE. Move the whole `BloodshedMenu` folder there or set `MenuPath` to the full EXE path in the plugin's `[Codex]` config section. Set `AutoStart = false` there if you prefer to launch the book yourself.

## Hotkeys

| Key | Action |
| --- | --- |
| **M** | Open the book or return to your run. |
| **F1** | Toggle aimbot. |
| **F2** | Toggle bunnyhop. |
| **F3** | Toggle godmode. |
| **F4** | Toggle infinite ammo. |
| **F5** | Toggle ESP. |
| **End** | Quit the Codex. The plugin switches off active effects when it loses the connection. |

**F1–F5** also work with the book closed. Quitting the Codex won't undo permanent changes to your save, such as achievements or currency you've already added.

## Chapters

| Chapter | What's on the page |
| --- | --- |
| **I · Dashboard** | Health, XP, kills, elapsed time and nearby enemies. The graph shows kills per minute. The right page lists active rites and has buttons to heal or clear the horde. |
| **II · Combat** | Aim point, radius, smoothing, target priority and key mode. You can also adjust accuracy, ammo, heat, reloads and damage, or preview the aim circle and enemy overlays at screen scale. |
| **III · Player** | Health, godmode, speed, jump force, gravity, air jumps, bunnyhop, dash and knockback. The skulls on the right set Might, Area, Cooldown, Luck, Attraction and Armor. |
| **IV · Run** | Level, XP rate, magnet, re-rolls, holds, aways, spawns, camping penalty, timer and game speed. If you add levels, close the book to pick your upgrades. |
| **V · Economy** | Enter an amount for revives, re-rolls, aways, holds, tickets, super tickets or coins. Click the bowl for one row or apply all rows together. Unlocks, achievements and force save are here too. |
| **VI · Look** | Ink colour, page turns, glow, blood moon, radar, language, notification position and saved presets. |
| **VII · Arsenal** | The game supplies the item list. Add, upgrade or remove weapons, passives and active abilities. Equip a weapon you own or give the one in your hand a trait. |

### Saving a build

Open **Look** (VI) and click **Save** next to one of the four sigils. Click its name to rename it. The active slot lights up and tells you when your current settings differ from the saved copy.

To share a build, click **Copy** and send the `BLOOD1:` code. To import one, copy the code to your clipboard and click **Paste**. Language, ink and page animations stay local.

The Codex starts in English. You can switch to German in **Look**. The Codex stores your language and notification position in `%LocalAppData%\BloodshedCodex\prefs.json`, with presets in the adjacent `sigils` folder.

### Moving the radar

Drag the marker on the miniature screen under **Look → Overlay**. The outer ring is 60 metres from the centre. Elites appear as large gold dots. The aim circle uses the colour you picked for ESP.

## Building

Run Bloodshed once with BepInEx installed before you build. The plugin needs the assemblies in `BepInEx/core` and `BepInEx/interop`. If your Steam library is elsewhere, check the `HintPath` entries in [mod_menu.csproj](mod_menu.csproj). They point to the default Steam library.

This builds both projects with the .NET 10 SDK and leaves your game folder untouched.

```powershell
dotnet build mod_menu.sln -c Release -p:SkipDeploy=true
```

A plain Release build copies the plugin and overlay into the game folder and starts Bloodshed through Steam. Use `-p:SkipLaunch=true` to install without launching. `-p:BloodshedDir="D:\Games\Bloodshed"` changes the install destination only. The assembly references still use the paths in the project file.

### Source guide

- [ModMenuBehaviour.cs](ModMenuBehaviour.cs) runs inside Bloodshed on .NET 6. It handles the pause, cursor and game updates. [Laniakea.Bridge](https://wambo420rambo.github.io/Laniakea_Framework/bridge/overview) carries settings and live values over a local named pipe.
- [Menu/Program.cs](Menu/Program.cs) starts the .NET 10 overlay. Both projects use the same Laniakea version from [Directory.Build.props](Directory.Build.props), currently 1.5.1. For a private test feed, override it for both projects with `-p:LaniakeaVersion=<candidate>` and build with `-p:SkipDeploy=true`. [Settings.cs](Menu/Settings.cs) assigns each control to a page. [Controls](Menu/Controls/) contains the custom widgets.
- [Triggers.cs](Cheats/Triggers.cs) handles button presses, [Patches.cs](Cheats/Patches.cs) contains the Harmony hooks and [Scaled.cs](Cheats/Scaled.cs) tracks changes to base stats. The old Unity menu in [UI](UI/) is excluded from the build.

Pixelify Sans is distributed under the [SIL Open Font License 1.1](Menu/Assets/Fonts/PixelifySans-OFL.txt).
