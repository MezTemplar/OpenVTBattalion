# Getting started with Godot .NET, C#, and OpenSpec

This guide is for a Windows developer returning to C#. It covers the scaffold as it exists, not features still planned in the [MVP plan](MVP-PLAN.md).

## 1. Understand the two application roots

Open **the repository root** in VS Code so it finds `.github/`, `.vscode/`, and `openspec/`. Open **`game/project.godot`** in Godot. These are different roots by design.

Godot uses `res://` for paths inside `game/`. For example, `res://scenes/bootstrap/Main.tscn` means `game/scenes/bootstrap/Main.tscn`. The other repository folders are not imported as game resources.

## 2. Install or verify prerequisites

### Godot

Use **Godot 4.7.2 .NET for Windows x64**, matching the project's `Godot.NET.Sdk/4.7.2`. The normal, non-.NET editor cannot build these C# scripts.

The designer's existing installation is:

```text
C:\Program Files\Godot_v4.7.2-stable_mono_win64
```

The console executable is convenient for logs and validation:

```text
C:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe
```

Other contributors should substitute their own path. Do not commit their local installation path to project settings.

### .NET SDK

A .NET **runtime alone is not enough**. Verify an SDK exists:

```powershell
dotnet --list-sdks
```

**SDK 10.0.403 works and is the recommended installed SDK for the designer. SDK 8 is not required.** The scaffold was built successfully with both SDK 10.0.403 and SDK 8.0.427.

The SDK is the build toolchain; `net8.0` is the game's target framework. A newer SDK can build that older target, restoring its reference packs as needed. Keep the target at `net8.0` for this tested Godot runtime rather than changing it to `net10.0` simply because SDK 10 is installed. Review engine/runtime compatibility and support status before upgrading the target; update code and docs together.

Download an appropriate Windows x64 SDK from [Microsoft .NET downloads](https://dotnet.microsoft.com/download/dotnet). Use an SDK installer, not a runtime-only installer.

The designer subsequently installed SDK 10.0.403 into the normal system installation. **Use that system SDK; skip the local-SDK configuration below if `dotnet --list-sdks` already shows 10.0.403.**

Earlier in setup, no system SDK existed, so SDK 8.0.427 was installed without admin access at:

```text
%LOCALAPPDATA%\Microsoft\dotnet
```

If using that local SDK, put it first in **each terminal session**:

```powershell
$env:DOTNET_ROOT = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
dotnet --list-sdks
```

This does not change machine-wide settings. The system `C:\Program Files\dotnet\dotnet.exe` may still report no SDK if launched from an unconfigured terminal. A conventional system SDK installation avoids this extra step.

### Terrain3D dependency (terrain experiment)

Before building or opening the editor, install the pinned Terrain3D **v1.1.0-stable** addon:

```powershell
.\scripts\Install-Terrain3D.ps1
```

The installer verifies the official release archive's SHA256, installs matching native libraries and typed C# wrappers, and retains the upstream MIT `LICENSE.txt`. It excludes demo content and optional extras. The installed addon is ignored by Git; every fresh checkout must run this command. An unrecognized existing installation is never overwritten. No engine, framework or renderer upgrade is required.

The focused compatibility fixture checks native version, typed height access and `CharacterBody3D` collision:

```powershell
& $env:GODOT4 --headless --fixed-fps 60 --path .\game res://scenes/worlds/TerrainCompatibilityCheck.tscn
```

Require the `typed C# height and CharacterBody3D collision PASS` log, not merely a zero exit status. Headless execution does **not** establish rendering. To capture a rendered frame:

```powershell
$env:OPENVT_TERRAIN_SCREENSHOT = Join-Path $env:TEMP 'OpenVT-terrain-gate.png'
& $env:GODOT4 --path .\game res://scenes/worlds/TerrainCompatibilityCheck.tscn
```

Inspect the PNG for terrain and the resting box. This is dependency evidence, not a driving playtest. Upstream generated wrappers currently produce 85 nullable-analysis warnings; the local game build succeeds with zero errors. The addon remains unmodified.

### VS Code

Install the Microsoft **C#** extension. GitHub Copilot Chat is optional for building/running, but needed for the generated OpenSpec chat prompts. Accept the repository's extension recommendations if appropriate.

### OpenSpec

OpenSpec is a developer planning tool, not a game runtime dependency. This repository's integration was generated with CLI **1.3.1**, already installed on the initial machine. To reproduce that version elsewhere:

```powershell
npm.cmd install -g @fission-ai/openspec@1.3.1
openspec.cmd --version
```

This npm installation requires Node.js 22.12.0 or later. The initial machine used Node.js 24.14.1. Using `npm.cmd` and `openspec.cmd` avoids PowerShell policy issues with their `.ps1` wrappers.

The integration is already checked into the scaffold. **Do not run `openspec init` again just to use it.** For a future upgrade, read release notes and review changes from `openspec update`; generated prompts may differ between versions. See [OpenSpec installation](https://openspec.dev/docs/installation).

## 3. Configure this terminal and open the tools

At the repository root, set the engine path for the current terminal:

```powershell
$env:GODOT4 = 'C:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
& $env:GODOT4 --version
```

If needed, also configure the local SDK as described above. Environment changes affect child processes, not an already running Godot or VS Code process.

To retain just the engine path for future processes, this optional command stores a **user-level** variable:

```powershell
[Environment]::SetEnvironmentVariable('GODOT4', $env:GODOT4, 'User')
```

Restart VS Code/terminals after that change. It does not install the SDK or configure SDK discovery.

Launch Godot directly from the configured terminal:

```powershell
& $env:GODOT4 --editor --path .\game
```

Alternatively open Godot's Project Manager, select **Import**, browse to `game/project.godot`, and import/edit the existing project. Do not create a second project or move the project file to the repository root.

For VS Code debugging with a local-only SDK, close all VS Code instances and relaunch from the configured terminal with `code .`; an existing instance may retain its old environment. Save work before closing. Running Godot from the configured terminal is sufficient for initial onboarding if restarting the IDE is inconvenient.

## 4. Learn the editor using the bootstrap scene

When the editor opens:

1. In the **FileSystem** dock, open `scenes/bootstrap/Main.tscn`.
2. In the **Scene** dock, select `Main`. Its C# script runs when the scene becomes ready.
3. Select `Floor`, `ReferenceMarker`, `Sun`, and `Camera` to inspect their properties.
4. Select `Interface/Status` to inspect the text overlay.
5. Press **F6** to run the currently open scene, or **F5** to run the configured main project scene. Godot's shortcuts are separate from VS Code's F5 debugger shortcut.
6. Stop with **F8** or the stop button.

Expected result: a floor and upright reference box, lit by a directional light, plus text beginning **“OpenVTBattalion — foundation ready”**. Output should include **“OpenVTBattalion: bootstrap ready.”**

There are no movement controls yet. An immobile box is expected, not a broken vehicle controller. The headless smoke check cannot confirm the visual composition; verify it in the editor yourself.

### Concepts to know

- **Node:** one object with a responsibility, such as a camera, mesh, light, or UI control.
- **Scene:** a saved node hierarchy; scenes can be instantiated inside other scenes.
- **Inspector:** edits properties of the selected node/resource.
- **Resource:** reusable data such as a mesh, material, or tuning asset.
- **Signal:** an event used to communicate between nodes without hard-wiring every caller.
- **`_Ready()`:** runs when a node and its children enter the scene tree and are ready.
- **`_Process(double delta)`:** frame-based updates; useful for presentation.
- **`_PhysicsProcess(double delta)`:** fixed-step updates; planned for movement integration.

C# Godot node classes must be `partial`. The filename/class name should match, and derive from the appropriate Godot node type. Use Godot's Inspector to expose tuning with `[Export]` once the movement change adds it.

## 5. Connect C# editing to VS Code

In Godot, open **Editor → Editor Settings → Dotnet → Editor** and choose **Visual Studio Code** as the external editor. Double-click the script attached to `Main` to open it externally.

The C# project is `game/OpenVTBattalion.csproj`. This scaffold does not require a solution file; VS Code's C# tooling can open the project directly. The `.NET SDK` version is separate from the `Godot.NET.Sdk` package version. The latter deliberately matches Godot 4.7.2.

Try a harmless change to the status text, rebuild, run, and restore it if desired. Do not attach new gameplay scripts to the bootstrap while still exploring the editor; create a dedicated vehicle scene during the first approved change.

## 6. Build and validate

From a configured PowerShell terminal at the repository root:

```powershell
dotnet build .\game\OpenVTBattalion.csproj --nologo
.\scripts\Validate-Scaffold.ps1
```

You can supply an engine path instead of the environment variable:

```powershell
.\scripts\Validate-Scaffold.ps1 -GodotPath 'C:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
```

The validation script builds C#, imports Godot resources headlessly, launches the main scene briefly, and checks its C# marker. It exits with an error if those steps fail.

In VS Code, **Terminal → Run Build Task** runs **Build game**. **Terminal → Run Task → Validate scaffold** runs the smoke check. These require the same SDK/engine environment as terminal commands.

Focused movement checks live in `tests/simulation` and do not use `dotnet test`:

```powershell
dotnet run --project .\tests\simulation\MovementChecks.csproj
```

They check numeric bounds, gears, input normalization, and the approved step tolerances. They do not prove first-person appearance, collision feel, or handling quality. `tests/integration` remains a placeholder.

Godot creates `.godot/` caches and C# build outputs inside it. These are ignored. Script `.uid` files generated by Godot identify resources and should be committed alongside scripts, not ignored. Review `git status` after imports or editor changes.

## 7. Debug C#

The included VS Code configuration is **Godot .NET: play**. It uses `GODOT4` and builds the C# project before launch.

1. Make sure VS Code inherited `GODOT4` and a usable SDK.
2. Open `game/scripts/bootstrap/Main.cs` and place a breakpoint inside `_Ready()`.
3. Choose **Godot .NET: play** in Run and Debug, then press F5 in VS Code.
4. Inspect locals and continue execution.

If the launch cannot find the engine, restart the IDE after setting `GODOT4`. If it cannot find the SDK, use the configured-terminal launch described above. You can always build in the terminal and run from Godot while resolving IDE debugger configuration.

## 8. Use OpenSpec for the next change

The repository has:

- `openspec/config.yaml`: project context and artifact rules.
- `openspec/specs/project-foundation/spec.md`: requirements for the existing bootstrap.
- [Vehicle movement requirements](../openspec/specs/vehicle-movement/spec.md): synchronized movement experiment requirements.
- [Archived movement experiment](../openspec/changes/archive/2026-12-07-movement-feel-experiment/proposal.md): design, scenarios, completed tasks, and acceptance evidence.
- `openspec/changes/archive/`: completed changes, including movement and gear torque curves.
- `.github/prompts/` and `.github/skills/`: CLI-generated Copilot integration.
- `.github/copilot-instructions.md`: concise project-wide guidance written for this repository.

Reload/restart VS Code if its prompt list has not picked up the new files. The generated Copilot prompts are named `/opsx-explore`, `/opsx-propose`, `/opsx-apply`, and `/opsx-archive`; select them from chat's slash-command list. Other OpenSpec documentation may use colon-separated names instead. Do not assume every optional command is installed in the core profile.

Suggested first conversation:

```text
/opsx-explore
Review the archived movement experiment and current movement requirements.
Ask me about the smallest next driving improvement and how we will judge it.
Do not implement anything yet.
```

Use `/opsx-propose` with a short feature description to create a new change rather than editing archived work. Review its proposal, scenarios, and design, and choose an approved scope before asking `/opsx-apply` to implement it.

Validate documents from PowerShell:

```powershell
$env:OPENSPEC_TELEMETRY = '0'
$env:DO_NOT_TRACK = '1'
openspec.cmd list
openspec.cmd validate --all --strict --no-interactive
```

These environment settings keep CLI telemetry disabled for this session. Document validation checks structure and requirement formatting; it does not execute the game or prove acceptance criteria. Likewise, `openspec status` reporting all artifacts complete means the planning documents exist, not that the unchecked implementation tasks are done. Run builds/tests and perform manual checks separately. Archive only after implementation and its actual validation are complete.

## 9. Put new files in the right places

| Folder | What belongs there |
|---|---|
| `game/scenes/vehicles/` | Vehicle node hierarchies |
| `game/scenes/worlds/` | Original test maps |
| `game/scripts/simulation/` | Initial numeric movement/state logic |
| `game/scripts/input/` | Logical commands and device adapters |
| `game/scripts/networking/` | Host/join, authority, snapshots |
| `game/scripts/presentation/` | HUD, camera, optional light output integration |
| `game/assets/original/` | Independently created art/audio |
| `tests/simulation/` | Future focused calculation tests |
| `tests/integration/` | Future engine/session integration checks |
| `tools/controller/` | Future separate hardware utilities |
| `tools/interop/` | Future separate interoperability research tools |

`.gitkeep` files keep empty directories visible in Git; remove them when a folder has real content. Keep test source outside `game/` so Godot's C# project does not compile test files accidentally.

## 10. Common problems

### “No .NET SDKs were found”

A runtime-only installation was selected. Install an SDK, or configure the already-installed local SDK before launching the build/editor. Verify `dotnet --list-sdks` is nonempty in the actual terminal used to build.

### “Unable to find package Godot.NET.Sdk” or restore failure

Verify connectivity and NuGet configuration with `dotnet nuget list source`. Standard NuGet restore needs `https://api.nuget.org/v3/index.json`. Do not reset shared configuration blindly. The installed Godot distribution also contains matching packages in `GodotSharp\Tools\nupkgs`; that is a potential offline/local source, not a reason to commit binaries here.

### Overlay remains “Waiting for C# bootstrap…”

Check build errors and confirm the .NET editor is being used. Build, rerun, and inspect Godot's Output/Debugger panels. The smoke check intentionally requires the C# log marker to catch this failure.

### PowerShell blocks a script

For npm/OpenSpec, use their `.cmd` wrappers. For the repository validation script, follow your organization's execution-policy rules. On a personal machine, an approved one-process invocation can be used without changing machine-wide policy:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Validate-Scaffold.ps1
```

Do not bypass an organization-enforced policy.

### F5 starts the wrong thing

F5 in Godot runs the main project scene. F5 in VS Code runs its selected debugger configuration. Keep the project manager and repository roots straight.

### Future LAN join fails

LAN is not implemented in the scaffold. Once it is, follow that change's configured address/UDP-port documentation and private-network firewall instructions. Do not disable firewalls to make a test pass.

## 11. Run the movement experiment

The project main scene remains the bootstrap. Launch the driving scene explicitly:

1. Open `game/project.godot` in Godot 4.7.2 .NET.
2. Open `scenes/worlds/MovementExperiment.tscn`.
3. Press **F6** to run the current scene. Do not press F5 unless the main scene has been changed locally; shared configuration keeps the bootstrap as the project scene.

The scene is a 20 m placeholder hull in a lane at x = 30 m, facing four original markers. Each marker is 8 m wide, 8 m tall, and 16 m deep, spaced 200 m center to center along -Z. The camera is on the nose at local `(0, 18, -3.1)` with a 75° field of view. Both are exported and can be tuned in the Inspector. No leg or wheel animation is included.

Controls:

| Command | Keyboard | Gamepad | 
|---|---|---|
| Accelerator | W | Right trigger | 
| Brake | S | Left trigger | 
| Steering | A/D | Left stick X | 
| Shift down/up | Q/E | Left/right shoulder |

Shift at any speed on either course. Tap through **1 → N → R** or **R → N → 1**. The new gear engages immediately. If it opposes current travel, the VT automatically slows to zero at **at least 6 m/s²**, even downhill. With no throttle it holds there; with throttle held it starts pulling in the selected direction at zero if the gear has enough torque. Brake takes priority. Select Neutral to cancel automatic slowing or release the hold. Ordinary same-direction downshifts retain their existing behavior.

F1, F2, and F3 select keyboard, gamepad, and cockpit controller. F4 cycles connected devices. Both driving scenes start with the accepted preset B (1.5 m/s² nominal propulsion reference). P retains the optional comparison with A (1.0 m/s²) only while stopped, then resets; no A comparison is required for acceptance. These are not constant actual accelerations or guaranteed means: gear-specific speed-ratio torque curves scale propulsion, then passive resistance is subtracted. R resets without changing the selected preset. Stop before changing source. A lost window focus or disconnected device clears driving commands; release the controls before they arm again.

First gear launches strongly; second launches sluggishly. Gears 3-5 cannot launch from rest. A slightly early shift, including fifth gear around 40 km/h, should still accelerate. A much earlier upshift can fall below a useful torque band and lose speed; shift down to recover. Reverse remains launch-capable. Brake overrides accelerator and full braking remains 6.0 m/s². These are provisional original curves, not a full engine/RPM simulation.

Preset B is the timing target. With full accelerator and a shift at each gear's limit, its numeric pulls are about 3.5, 3.5, 3.5, 4.5, and 5.1 seconds for gears 1-5. Preset A uses the same curves with a lower nominal reference, so it is slower. Floor contact previously replaced simulated speed and made the scene about half as responsive as the numeric model. That is fixed; earlier acceleration and stopping logs are not readings of the configured rates. Final acceptance includes later runs with the fix.

### Calibrate the cockpit controller

Use the existing 64-byte CockpitLEDFade joystick without Steam Input or gamepad emulation. Stop in either course, press **F3**, and check the HUD for `Teensyduino Serial/Keyboard/Mouse/Joystick`. **F4** cycles raw joysticks while stopped. **F1** returns to keyboard.

Hold each position and press **Enter** once. Keep all other controls still:

1. Center steering and release both drive pedals.
2. Rotate fully left.
3. Rotate fully right.
4. Center steering and fully press only the middle brake.
5. Release the brake and fully press only the right accelerator.

Release both pedals and center steering. The current lever position engages without requiring Neutral. The left pedal is unused. Calibration is shared between courses under Godot `user://` by device name and GUID. Press **C** while stopped to recalibrate. If a step fails, return unrelated controls to rest and retry.

Check steering from −1 to +1, each pedal from 0 to 1, brake priority, and every R/N/1–5 detent. A `?` means no unique lever position: throttle is suppressed and gear is retained. Verify saved calibration after restarting. Test reset, focus loss and unplug/reconnect with throttle held: commands must clear and stay inactive until centered and released. Coasting is not a latched command.

Exercise: from the reset, shift N-1 and accelerate. Shift to 2 at about 10 km/h and to 3 at about 20 km/h while moving; continue toward 35 km/h. Release the accelerator and brake fully at the marker 2 plane (200 m), turn 180° in Neutral, reverse about 10 m, then return at no more than 35 km/h with one gentle steering input. The Output panel logs accepted shifts with their onset speeds, acceleration, and stopping observations. Stopping distance is longitudinal Z displacement, not path length; compare straight runs with matched brake-onset speeds.

For future tuning comparisons, reset for isolated first/second-gear launches and stationary gear-3/4/5 attempts. Try a 2-to-3 upshift at 5 km/h, observe slowing, then shift back to 2 to recover. Use higher gears only while moving (3-to-4 at about 35 km/h and 4-to-5 at about 50 km/h). Record the tested build/worktree revision, controls/device, preset, actual shift speeds, elapsed acceleration time, brake-onset speed/stopping displacement, and launch/bogging/recovery/turning impressions. State acceptance or requested tuning changes explicitly. Further Preset A comparison was dropped for this change, not reported as passed.

Preset B is provisionally accepted from later keyboard and gamepad runs. Those runs do not approve Preset A, cockpit-controller hardware, or the earlier constant-acceleration logs. Automated checks and headless startup are not handling approval.

Final designer review on 2026-12-07 supplied a Preset B gamepad stop from 100.000 km/h over 64.720 m longitudinal displacement at heading 0 degrees. Logged downshifts occurred at rest, so this is not the earlier overspeed-recovery stop. It is consistent with the configured 6.0 m/s² brake reference, not a formal stopping-distance pass threshold. Cockpit verification was deferred at that review. On 2026-12-16 the designer confirmed steering, both pedals, all seven lever positions, reset, focus loss and reconnection on the physical cockpit. If you hold the accelerator while switching windows, release it and press it again after returning. This prevents unexpected acceleration.

Headless startup, which does not prove the first-person view:

```powershell
$env:GODOT4 = 'C:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
& $env:GODOT4 --headless --path .\game res://scenes/worlds/MovementExperiment.tscn --quit-after 3
```

Substitute another Godot 4.7.2 .NET executable when needed. Expected log text includes `OpenVTBattalion: movement experiment ready.`

**Motor listening check (both courses):** Listen for a quiet pulsing rumble and faint turbine tone at idle. Accelerate in first, shift up, then coast in Neutral. The tone should rise in pitch and volume, drop on the upshift and return to idle in Neutral. Reverse uses its own speed limit. A downhill overspeed or downshift should raise pitch slightly above the rated note (at most 10%), not volume. Check for clicks, harshness and obvious loop seams. Headless checks do not confirm audible quality.

## 12. Run and edit the terrain experiment

Install Terrain3D as described above, build, then open `scenes/worlds/TerrainDrivingExperiment.tscn` in Godot and press **F6**. **F5 remains the bootstrap.** The retained flat scene is `scenes/worlds/MovementExperiment.tscn`; **T** switches between them only while stopped. Switching loads a fresh scene with preset B and keyboard selected. Use **F1/F2** for keyboard/gamepad and **R** for reset. **P** remains an optional stopped-only comparison toggle, not a required setup step. The driving controls from section 11 are unchanged.

### Course and provisional behavior

- Spawn: x=30, z=0, heading toward -Z on level terrain at y=6 m. The four original markers retain their dimensions and spacing.
- Hill centers: x=180; uphill entries at z=-80, -280, -480, -680, -880, -1080. Labels identify **2, 5, 10, 29, 30 and 31 degrees**. Each has a 50 m climb, plateau and descent; leave room to turn around.
- The flatter x=30 route descends to the beach between z=-1400 and -1800. Water elevation is **y=0 m**, shoreline about z=-1600. The simple opaque blue surface adds no drag or buoyancy.
- The upright hull uses sampled support across its 6 m footprint. Uphill travel beyond **45 degrees** is blocked; 45 degrees is permitted by the boundary. Turn away or retreat downhill. On uphill longitudinal grades from **30 to 45 degrees**, extra deceleration ramps linearly from **0 to 1.5 m/s²**, in addition to gravity and existing resistance/braking or overspeed recovery. Downhill travel is unchanged. Water depth up to **2 m inclusive** is permitted across the footprint; deeper entry is blocked. On the prepared x=30 beach route, the forward footprint reaches this boundary near center z=-1663.67, before the center itself reaches 2 m depth.
- The average VT starts with **Torque Rating 10.0/20**, **Mass 10.0** (game units) and **100 km/h** fifth-gear limit. Tune the scene root in the Inspector before launching. Propulsion scales with torque divided by mass; gear limits scale with the square root of that ratio. This is a provisional model, not a reproduction of the original formula.
- Gravity remains **9.8 m/s²**. First and Reverse have the greatest uphill pulling reserve; second has less and higher gears rely on their normal torque curves. On the labeled 30-degree hill, stop in first facing directly uphill. Apply full throttle: expect a slow crawl near 3.5 km/h. Shift to second and let it bog, then downshift to first to recover. A stall should not produce a boundary warning. The 45-degree limit does not guarantee sufficient torque to climb.
- Neutral permits downhill drift/rollback. Sufficient braking holds it still. Forward gears hold against backward rollback; Reverse holds against forward rollback. Gravity can exceed a gear's speed cap without an instantaneous clamp; brake and downshift appropriately.
- HUD/logs show course, support height, slope, depth, contact and blocking reason. Ground-path travel is distinct from the existing longitudinal Z stopping measurement.

### Sculpt, save, reopen and reset

The original 27 regions were generated from height/color formulas in `scripts/validation/PrepareTerrainCourse.cs`. The edited course in `assets/original/terrain-driving/` now contains 58 regions. The terrain textures (including the `rock_016` DDS files and embedded textures) are from [ambientCG](https://ambientcg.com/) under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). The opaque water is a placeholder. Other artwork licensing remains undecided; upstream Terrain3D keeps its own MIT notice.

1. Stop the game. Back up the exact terrain region directory before editing; do not sculpt the only copy while learning.
2. Open `TerrainDrivingExperiment.tscn`, select its **Terrain** node, and enable the installed Terrain3D editor plugin in Project Settings > Plugins if its toolbar is absent.
3. Keep Region Size at **256** and Data Directory at `res://assets/original/terrain-driving`. Choose a height sculpting tool (such as Raise/Lower or Smooth) and a small brush/strength. Make one small edit away from spawn and the flat measurement lane. See the [official editor introduction](https://terrain3d.readthedocs.io/en/stable/docs/introduction.html) for tool details.
4. Save the scene/terrain, close and reopen the scene, then run F6. Confirm the edited shape remains. Runtime launch never regenerates the regions. Review changed region files before committing.
5. R returns to dry flat Neutral with commands and velocity cleared. If edits invalidate spawn, reset logs an error and disables driving; restore dry level terrain across the footprint around x=30,z=0, then reload the scene. Missing regions/holes stop unsafe travel rather than becoming zero-height ground.

Terrain material **World Background = Noise** creates procedural scenery outside stored regions. Runtime preserves this saved setting, but background noise is visual only: it does not add drivable support or collision. Use the height sculpting tools within terrain regions to create mountains the VT can drive on. If mountains appear in the editor but not at runtime, distinguish background noise from saved heightmap edits before regenerating anything.

The **native save/reload API is automated-tested; the above beginner UI workflow and full-course appearance still need manual verification**. Do not report them as passed merely because the course starts.

For reproducible preparation, generate only into a **new** directory. Existing output directories are rejected, not overwritten:

```powershell
$env:OPENVT_TERRAIN_OUTPUT = Join-Path $env:TEMP ('OpenVT-terrain-' + [guid]::NewGuid())
& $env:GODOT4 --headless --path .\game res://scenes/worlds/PrepareTerrainCourse.tscn
Remove-Item Env:\OPENVT_TERRAIN_OUTPUT
```

Expect `Terrain preparation PASS: 27 original regions saved`. Inspect the generated copy before deliberately replacing any edited course; do not delete the stored course just to bypass the overwrite guard.

### Automated verification and human gate

```powershell
dotnet build .\game\OpenVTBattalion.csproj
dotnet run --project .\tests\simulation\MovementChecks.csproj
.\scripts\Validate-Scaffold.ps1
$env:OPENVT_TERRAIN_CHECK_OUTPUT = Join-Path $env:TEMP ('OpenVT-terrain-check-' + [guid]::NewGuid())
& $env:GODOT4 --headless --path .\game res://scenes/worlds/TerrainDrivingCheck.tscn --fixed-fps 60
Remove-Item Env:\OPENVT_TERRAIN_CHECK_OUTPUT
```

Require all **24 numeric groups**, the final **`Terrain driving checks PASS: 20 groups`**, and successful exit. Numeric checks cover moving direction selection, torque/mass scaling, low-gear pulling, the 30-45-degree slowing ramp and downhill behavior. The engine groups include two repeated maximum-speed seam checks. They verify motor playback state and gear response, flat/contact regression, 30-degree restart, bogging and downshift recovery, 44.9/45/45.1-degree slope edges and escape, footprint depth/retreat, invalid support, independent saved edit reload, dry reset, gentle hill following and 100 km/h seam/marker/water boundaries. Added regressions cover shallow floor-overlap recovery on the angled 29-degree hill, angled 2-degree Reverse/steering, and genuine ceiling obstruction. The fixture writes only its fresh scratch directory. Build has zero errors and 85 upstream nullable warnings; scaffold smoke verifies import/bootstrap, not driving quality.

**Terrain playtest:** earlier gamepad logs exposed terrain-normal obstacle contacts; a shallow floor-overlap regression reproduced the lift/yaw failure, and bounded collision-swept recovery now passes it without disabling obstacle collision. On 2026-12-09 the designer reports a successful preset-B retest on mouse/keyboard and gamepad: no premature hill stop before the 31-degree hill, with acceleration/deceleration as planned. Both supplied logs reach the intended uphill boundary without obstacle-contact feedback. Keyboard also reaches the deep-water boundary and records subsequent Reverse travel/braking. The gamepad excerpt ends at the hill boundary; water/retreat coverage is not established for it. This successful retest does not prove an intermittent issue can never recur. On 2026-12-16 the designer confirmed the complete keyboard/gamepad checklist with revised hills and accepted the experiment. Sculpted hills slowed uphill travel, accelerated downhill travel and allowed Reverse escape. First-gear crawl and recovery from second worked. The HUD showed approximately 230 FPS on both courses, though the reading was difficult to find. Use the checklist below for regression testing.

1. Record worktree/build, device/source, preset, torque, mass, gravity, climb/depth limits and terrain edits. In a separate F6 window, compare HUD FPS at idle, while turning in place and while driving on both courses (target: smooth 60 FPS). Confirm labels, hills, beach/water appearance and HUD readability. Repeat the 30-degree restart and downshift check above once motion is smooth.
2. Compare a flat-lane launch, shifts, turn and stop with the retained flat scene. Record actual shift/brake-onset speeds, stopping displacement and any snagging.
3. On 2/5-degree hills, try uphill launch, moving uphill/downhill, Neutral rollback, sufficient/partial braking and forward/Reverse hold. While rolling, select the opposite gear through Neutral. Check immediate gear display, smooth stopping and holding, then repeat with held throttle and verify departure in the new direction. Try canceling with Neutral.
4. On steeper hills, test momentum/downhill overspeed and braking. Use backed-up sculpted hills to compare 30, 37.5 and 45-degree uphill slowing and the boundary just above 45 degrees, then steer/reverse downhill without a lock. Original hill labels are unchanged; the 31-degree hill is now below the hard-stop limit. Do not interpret propulsion stalls as the climb-limit boundary; gravity and extra slowing may stop a climb before the boundary.
5. Follow x=30 to the beach; enter shallow water, approach the deep boundary at slow and fast speeds, retreat, and R-reset from hills/water. Watch feet/contact and camera staying upright. Report all unexpected blocking or penetration.
6. Verify one backed-up editor sculpt/save/reopen cycle. Record observations and explicitly accept handling or request changes. LAN and exported-build checks remain deferred.

On 2026-12-16 the designer reported good handling on both courses, liked the motor tone and confirmed the popping sound was gone after the loop correction. Device-specific scenarios remain open.

## References

- [Godot C# basics and external editor setup](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html)
- [Godot step-by-step introduction](https://docs.godotengine.org/en/stable/getting_started/step_by_step/index.html)
- [Godot high-level multiplayer](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html)
- [OpenSpec repository](https://github.com/Fission-AI/OpenSpec)
- [SBC controller library](https://github.com/SantiagoSaldana/SBC)
