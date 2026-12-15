# Bloodshed Mod Menu · Codex of the Cult

**[Download the latest release](https://github.com/Wambo420Rambo/Bloodshed_Mod_Menu/releases/latest)** · [Installation](#installation) · [Chapters](#chapters) · [Building](#building) · [Laniakea UI on GitHub](https://github.com/Wambo420Rambo/Laniakea_Framework)

Press **M** in [Bloodshed](https://store.steampowered.com/app/2747550/Bloodshed/) to open the Codex. Pick one of seven chapters on the ritual circle. The book turns to that chapter while the hunter’s card keeps your health, XP and gold in view.

![The Codex turns from the Dashboard to the Player and Look chapters and back](docs/images/codex.gif)

*Preview with sample run data. Select a page below for a full-size still image.*

| [Dashboard](docs/images/dashboard.png) | [Player](docs/images/player.png) | [Look](docs/images/look.png) |
| --- | --- | --- |
| Follow your kill rate and check active rites. | Adjust movement and character attributes. | Change the ink, switch languages or save a preset. |

The [book and ritual circle](Menu/Codex/CodexLayout.cs) use a custom layout built with [Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework). The game pauses while the Codex is open. Press **M** again to return to the run or **End** to close the overlay process.

## Installation

### What you need

| | Download |
| --- | --- |
| **Bloodshed** (Steam) | [store.steampowered.com](https://store.steampowered.com/app/2747550/Bloodshed/) |
| **BepInEx 6 (IL2CPP, x64)** | [builds.bepinex.dev](https://builds.bepinex.dev/projects/bepinex_be) → `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.755+3fab71a.zip` (tested build) |
| **.NET 10 Desktop Runtime** (x64), for the Codex | [dotnet.microsoft.com](https://dotnet.microsoft.com/download/dotnet/10.0) → ".NET Desktop Runtime" |
| **Bloodshed Mod Menu** | [Latest release](https://github.com/Wambo420Rambo/Bloodshed_Mod_Menu/releases/latest) → `BloodshedModMenu-V2.0.zip` |

### Step by step

1. **Open the game folder.** In Steam: right-click Bloodshed → *Manage* → *Browse local files*.
2. **Install BepInEx.** Extract the BepInEx zip into that folder, so `winhttp.dll`, `dotnet/` and `BepInEx/` sit next to `Bloodshed.exe`.
3. **Start Bloodshed once** and wait until the main menu shows. The first start with BepInEx IL2CPP takes a while (it generates the interop assemblies); later starts are quick. Close the game.
4. **Install the mod.** Extract `BloodshedModMenu-V2.0.zip` into the same game folder and allow Windows to merge the `BepInEx` folder. Afterwards it looks like this:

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

5. **Run Bloodshed in borderless or windowed mode.** The Codex is an overlay window and cannot draw over exclusive fullscreen.
6. **Start Bloodshed** and press **`M`**. The Codex starts with the game by itself and closes with it (turn that off with `Codex.AutoStart` in `BepInEx/config`).

If nothing opens, look in `BepInEx/LogOutput.log`: a line `Codex not found at …` means the `BloodshedMenu` folder is in the wrong place.

**Updating from V1.0:** just do step 4 and overwrite `mod_menu.dll`. The old in-game menu is replaced by the Codex.

## Chapters

| Chapter | What you can do |
| --- | --- |
| **I · Dashboard** | Check the connection, health, XP, kills, elapsed time and nearby enemies. The graph tracks kills per minute. Quick actions let you heal or clear the horde. |
| **II · Combat** | Set aim smoothing, radius, aim point, target priority and key mode. Adjust accuracy, ammo, heat, reloads and damage. Preview the aim circle, boxes, health bars, names, distances and elite highlights at screen scale. |
| **III · Player** | Set health, godmode, movement speed, jump force, gravity, air jumps, bunnyhop, dash and knockback. Adjust Might, Area, Cooldown, Luck, Attraction and Armor. |
| **IV · Run** | Set your level, XP rate, magnet, re-rolls, holds and aways. Control spawns, the camping penalty, the timer and game speed. Level-up choices appear when you close the book. |
| **V · Economy** | Add revives, re-rolls, aways, holds, tickets, super tickets or coins individually or together. Unlock content and achievements or force a save. |
| **VI · Look** | Pick an ink colour, change the page animation, glow and blood moon, or position the radar. Switch between English and German and choose where notices appear. |
| **VII · Arsenal** | Browse the items loaded by the game. Add, upgrade or remove weapons, passives and active abilities, equip an owned weapon or give it a trait. |

**Quick keys** work with the book open or closed. **F1** toggles aimbot, **F2** bunnyhop, **F3** godmode, **F4** infinite ammo and **F5** ESP.

### Saving and sharing settings

Open **Look → Sigil Book** to copy or paste a `BLOOD1:` code. You can also save four presets locally. Click a slot name to rename it. The active slot lights up and shows when you have changed a setting since the last save.

The Codex starts in English. Changes to the language and notification corner take effect immediately. The Codex keeps those preferences in `%LocalAppData%\BloodshedCodex\prefs.json` and the four presets in the adjacent `sigils` folder.

### Overlay

The aim circle uses your ESP colour. The radar covers 60 metres and marks elites in gold. To move it, drag the marker on the miniature screen in **Look**.

## Building

```powershell
dotnet build mod_menu.sln -c Release
```

- `mod_menu.csproj` builds the BepInEx plugin (`net6.0`) against `Laniakea.Bridge` **1.3.0** and HarmonyX (shipped with BepInEx).
- `Menu/BloodshedMenu.csproj` builds the Codex (`net10.0-windows`) against `Laniakea` **1.3.0**.
- Both Laniakea packages come from nuget.org; BepInEx and the IL2CPP interop from the BepInEx feeds in `NuGet.config`.

After every build the plugin's `PostBuild` target copies `mod_menu.dll` and `Laniakea.Bridge.dll` into `<Bloodshed>/BepInEx/plugins` and starts the game through Steam. `-p:BloodshedDir="D:\Games\Bloodshed"` points it at another install, `-p:SkipLaunch=true` copies without starting the game, `-p:SkipDeploy=true` builds only.

## How the pieces fit

The BepInEx plugin and the overlay exchange settings and live values through a local named pipe using [Laniakea.Bridge](https://wambo420rambo.github.io/Laniakea_Framework/bridge/overview).

| Piece | Runs | Job |
|---|---|---|
| **`mod_menu.dll`** | inside Bloodshed (BepInEx IL2CPP plugin) | reads the menu's settings, runs the rites, publishes live values, freezes the game while the menu is open |
| **`BloodshedMenu.exe`** | as its own .NET 10 process | the Codex overlay, drawn on top of the game window |

- The Codex window is a `LaniakeaOptions.DrawLayout`: `Menu/Codex/CodexLayout.cs` paints the night, the ritual circle, the hunter's card and the book, and lets Laniakea draw the open page inside it (saving, undo and scrolling stay Laniakea's).
- Every control is a custom `Control<T>` in `Menu/Controls/` (switch, slider, stepper, bind, button, counter, skull rating, colour vial, meter, status, graph).
- Buttons are `int` settings that count up on each click; the plugin runs the rite when the number rises (`Cheats/Triggers.cs`).
- Godmode, the damage multiplier and the XP multiplier hook the game's `Health.Damage`, `PlayerStats.TakeDamage` and `PlayerStats.AddXp` with Harmony (`Cheats/Patches.cs`).
- Speed, jump, gravity and attributes are applied on top of the game's own value and follow it when the game changes it (`Cheats/Scaled.cs`); everything is put back when the menu closes.

```
mod_menu.csproj          BepInEx plugin (game side)
ModMenuBehaviour.cs      bridge client: update loop, pause/cursor handling, player references
Plugin.cs                BepInEx entry point (+ Harmony)
Cheats/                  config, triggers, patches, aimbot, ESP, player, weapons, run, currency, unlocks, save, live values
Menu/                    the Codex (.NET 10): Program, Settings, Live, Codex/, Controls/, Look/, Assets/Fonts
UI/                      old uGUI menu, kept for reference; excluded from the build
```

Pixelify Sans (headings) is licensed under the SIL Open Font License 1.1, see `Menu/Assets/Fonts/PixelifySans-OFL.txt`.
