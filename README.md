# 🩸 Bloodshed Mod Menu: Codex of the Cult

A mod for the Steam game **[Bloodshed](https://store.steampowered.com/app/2747550/Bloodshed/)**, built on **[Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework) 1.3.0**.

The menu is a hand-drawn grimoire: an open book whose chapters you pick from a ritual circle, every control
drawn by the mod itself (no stock Laniakea widgets), in a pixel blood-and-bone look of its own.

> ### 🌌 Built with [Laniakea UI](https://github.com/Wambo420Rambo/Laniakea_Framework)
> The whole Codex is made with **Laniakea UI**, my open-source C# framework for overlay menus in single-player game mods.
> Write a settings class, mark its fields with attributes, and Laniakea draws the menu, or paint your own like this grimoire with custom controls and a `DrawLayout`. `Laniakea.Bridge` connects it to your BepInEx plugin (Mono or IL2CPP).
> Want a menu like this for your own mod? → [GitHub](https://github.com/Wambo420Rambo/Laniakea_Framework) · [Documentation](https://wambo420rambo.github.io/Laniakea_Framework/) · `dotnet new install Laniakea.Templates`

It ships as two pieces that talk over a local named pipe:

| Piece | Runs | Job |
|---|---|---|
| **`mod_menu.dll`** | inside Bloodshed (BepInEx IL2CPP plugin) | reads the menu's settings, runs the rites, publishes live values, freezes the game while the menu is open |
| **`BloodshedMenu.exe`** | as its own .NET 10 process | the Codex overlay, drawn on top of the game window |

---

## 📖 Chapters

| Chapter | What's in it |
|---|---|
| **I · Dashboard** | Connection, life and XP bars, kills and run time, enemies nearby, kills-per-minute graph, active rites, quick heal / kill all |
| **II · Combat** | Aimbot (smoothing, radius, aim point head / chest / body, always precise (no spread, recoil or precision loss), target rule: closest / lowest HP / elite first, bind with hold/toggle/always), aim circle, a true-to-scale preview of circle and ESP against your screen, infinite ammo, no overheat, no reload, ESP (boxes, health bars, name + distance, elite highlight, colour), damage multiplier, kill all |
| **III · Player** | Godmode, max HP, heal, move speed, jump force, gravity, infinite air jumps, bunnyhop, dash without cooldown, no knockback, attributes (Might, Area, Cooldown, Luck, Attraction, Armor) |
| **IV · Run** | Current level, set level (each level is a real level-up with its upgrade choice, shown once the Codex is closed), XP multiplier, set level, +1 level, XP magnet, infinite re-rolls / holds / aways, spawns off, camping penalty off, clear the horde, freeze timer, game speed |
| **V · Economy** | Offerings (revives, re-rolls, aways, holds, tickets, super tickets, coins): type an amount into any tally, give one row with its bowl or all at once; unlock everything, all achievements, force save |
| **VII · Arsenal** | Every weapon, passive, active ability and weapon trait the game has loaded: add or level up (+), remove (−), put an owned weapon in your hand, give the weapon in hand a trait. Owned and held items are lit |
| **VI · Look** | Language (English by default, Deutsch), notice corner, radar overlay, its size and its place (drag it on a small copy of your screen), ink (Fresh Blood, Clotted, Venom), page turn, motion and glow, blood moon, and the **sigil book**: your settings as one `BLOOD1:` code to copy or paste, plus four save slots for whole configs (click a name to rename it; the slot in use is lit and says when your settings have changed since) |

Language and notice corner switch at once (the Codex sets them in Laniakea's app state; if a future Laniakea moves them, it restarts itself instead). Both are kept in `%LocalAppData%\BloodshedCodex\prefs.json`; the sigil slots live next to it in `sigils/`.

In game, the plugin draws the aim circle as a turning sigil ring in your ESP colour and, when Radar is on, a round radar where you placed it (60 m range, elites gold).

The left column keeps the **hunter's card** (HP, XP, level, kills, gold, revives) in view on every page.

**Keys:** `M` opens the Codex, `End` closes the menu process. `F1` aimbot, `F2` bunnyhop, `F3` godmode, `F4` infinite ammo, `F5` ESP.

---

## 🚀 Installation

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

---

## 🔨 Building

```powershell
dotnet build mod_menu.sln -c Release
```

- `mod_menu.csproj` builds the BepInEx plugin (`net6.0`) against `Laniakea.Bridge` **1.3.0** and HarmonyX (shipped with BepInEx).
- `Menu/BloodshedMenu.csproj` builds the Codex (`net10.0-windows`) against `Laniakea` **1.3.0**.
- Both Laniakea packages come from nuget.org; BepInEx and the IL2CPP interop from the BepInEx feeds in `NuGet.config`.

After every build the plugin's `PostBuild` target copies `mod_menu.dll` and `Laniakea.Bridge.dll` into `<Bloodshed>/BepInEx/plugins` and starts the game through Steam. `-p:BloodshedDir="D:\Games\Bloodshed"` points it at another install, `-p:SkipLaunch=true` copies without starting the game, `-p:SkipDeploy=true` builds only.

---

## 🧩 How the pieces fit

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
