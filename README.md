# Stage Tour Auto Kick

A small [BepInEx](https://docs.bepinex.dev/) mod for **STAGE TOUR** that automatically hits the
kick-drum lane while you play the four drum pads yourself. Turn it off when you
want to practice the kick pedal too.

- Works on the **Drums / Pro Drums** instrument (the `FourLaneDrumsController`
  engine — four pads + kick, not the 4-lane gamepad mode).
- When enabled, it sends a kick press for every kick note at the right time.
  Pad, cymbal and strum inputs are untouched.
- While enabled, real kick-pedal/key inputs are ignored so a stray press cannot
  double-hit or overhit the automatic one. Turn Auto Kick off to use the pedal.
- Toggle in game with **F8** (configurable), or from **Mod Settings → Auto Kick**
  in the pause menu if you have [Mod Settings](https://thunderstore.io/c/stage-tour/p/sky0matic/ModSettings/)
  installed.
- **Offline / practice use only.** It injects normal inputs into the engine, so
  scores and replays look like a very accurate player — do not use it in online
  play or on leaderboards.

Tested with the Windows STAGE TOUR build from 2026-12-18 and
BepInEx 6.0.0-be.793. Linux/Proton is untested.

## Requirements

- STAGE TOUR (Steam)
- **BepInEx 6 IL2CPP (bleeding edge)** — manual download:
  [BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip),
  or the Thunderstore/r2modman **BepInExPack IL2CPP** package.
- Optional: **Mod Settings** mod for the pause-menu toggle.

## Install

1. In Steam: right-click **STAGE TOUR → Manage → Browse local files**. This is
   the folder containing `StageTour.exe`.
2. If BepInEx is not installed yet, extract the BepInEx 6 IL2CPP zip into that
   folder (it contains `winhttp.dll`, `doorstop_config.ini`, `BepInEx/`, …).
3. Launch the game once, wait for the main menu, then exit. BepInEx generates
   `BepInEx/interop` on that first launch.
4. Create `BepInEx/plugins/StageTourAutoKick/` and copy
   `StageTourAutoKick.dll` (from the release zip) into it.
5. Launch the game and start a Drums / Pro Drums song. Kick notes (orange lane)
   are hit automatically. Press **F8** to toggle.

Optional Mod Settings: install it the same way (Thunderstore, or put
`StageTour.ModSettings.dll` in `BepInEx/plugins/ModSettings/`). The
**Auto Kick** checkbox then appears in the pause menu under **Mods**.

## Config

File: `BepInEx/config/local.stagetour.autokick.cfg`

| Setting | Default | Meaning |
| --- | --- | --- |
| `General.AutoKick` | `true` | Master on/off. Also toggled by the hotkey / Mod Settings. The last F8 state is saved. |
| `General.TriggerLeadMs` | `8` | Fire this many milliseconds before the kick note (0–50). 8 ms centres the timing across 60/120 fps frames. Increase if hits show Late, decrease if Early. |
| `General.MaxLateMs` | `70` | If the game hitches, skip a kick note later than this instead of firing too late (0–100). |
| `General.ToggleKey` | `F8` | Input System key name used to toggle in game. |
| `Debug.LogKickEvents` | `false` | Write every automatic kick hit and its timing to the BepInEx log (for troubleshooting). |

## Troubleshooting

- Check `BepInEx/LogOutput.log` for `Stage Tour Auto Kick <version> loaded`.
  The `0 patcher plugins loaded` / `0 assemblies discovered` lines are normal
  BepInEx preloader lines; look for `Loading [Stage Tour Auto Kick ...]` and
  `1 plugin to load` further down.
- Make sure the DLL is at `BepInEx/plugins/StageTourAutoKick/StageTourAutoKick.dll`.
- If kick notes are not hit, set `Debug.LogKickEvents = true`, play one song,
  and open an issue with the `[AutoKick]` lines from `BepInEx/LogOutput.log`.
- A game update may change class/method signatures and break the Harmony
  patches; include `BepInEx/LogOutput.log` in the issue.

## Build

Requires the .NET SDK (8 or 9; target framework is `net6.0`).

Game interop assemblies are generated from the game and are **not** included
in this repository. To build, launch STAGE TOUR once with BepInEx installed,
then copy these files into `refs/`:

From `<STAGE TOUR>/BepInEx/interop/`:

- `RebirthClient.Common.dll`
- `RebirthClient.Scenes.dll`
- `RebirthCommon.Package.dll`
- `Il2Cppmscorlib.dll`
- `UnityEngine.CoreModule.dll`
- `Unity.InputSystem.dll`

Then:

```bash
./build.sh
# -> dist/StageTourAutoKick.dll
```

Use `-p:RefsDir=/path/to/interop` if your reference DLLs live elsewhere.
The BepInEx, HarmonyX and Il2CppInterop references are restored from NuGet
(`nuget.bepinex.dev`), so the first build needs network access.

## Releases & versioning

Versions live in the root `VERSION` file. To publish a release, run the
**Release** workflow from GitHub Actions (**Actions → Release → Run workflow**):

- calculates the next version from commits since the last tag (`feat…` bumps
  minor, everything else bumps patch; the first release uses `VERSION` as-is),
- updates `VERSION`, tags the commit with the bare version (for example `0.1.0`)
  and creates a GitHub Release with generated release notes,
- builds the plugin against the compile-only API stubs in `ci/stubs/` (so
  GitHub Actions does not need the game's interop assemblies), and attaches
  `StageTourAutoKick-<version>.zip` to the release,
- commits the next patch version in `VERSION` for potential hotfixes.

Pull requests and pushes to `main` run the **Build** workflow, which builds the
plugin with the same stubs. Test changes on a branch / PR before merging to
`main`.

## Source layout

- `src/Plugin.cs` — plugin entry point, config, F8 hotkey
- `src/KickAssist.cs` — Harmony patches, drum-controller tracking, kick scheduler
- `src/StageTourAutoKick.csproj` — project file
- `ci/stubs/` — compile-only game API stubs used by GitHub Actions
- `.github/workflows/` — Build (PR/main) and Release (manual) workflows

## Uninstall

Delete `BepInEx/plugins/StageTourAutoKick/StageTourAutoKick.dll` (and optionally
`BepInEx/config/local.stagetour.autokick.cfg`).

## License

MIT — see [LICENSE](LICENSE).

Not affiliated with RedOctane or STAGE TOUR. Use at your own risk.
