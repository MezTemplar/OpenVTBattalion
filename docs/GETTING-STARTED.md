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

No gameplay unit tests exist yet. `tests/` contains placeholders; `dotnet test` is not an established validation command for this scaffold. Add focused tests as part of the movement implementation rather than assuming compilation proves physics behavior.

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
- `openspec/changes/movement-feel-experiment/`: a proposed experiment, design, scenarios, and unchecked implementation tasks.
- `openspec/changes/archive/`: reserved for completed changes.
- `.github/prompts/` and `.github/skills/`: CLI-generated Copilot integration.
- `.github/copilot-instructions.md`: concise project-wide guidance written for this repository.

Reload/restart VS Code if its prompt list has not picked up the new files. The generated Copilot prompts are named `/opsx-explore`, `/opsx-propose`, `/opsx-apply`, and `/opsx-archive`; select them from chat's slash-command list. Other OpenSpec documentation may use colon-separated names instead. Do not assume every optional command is installed in the core profile.

Suggested first conversation:

```text
/opsx-explore
Review the existing movement-feel-experiment proposal. Ask me about the
smallest driving loop and how we will judge weight and predictability.
Do not implement anything yet.
```

Then review/update the proposal, scenarios, and design. Choose an approved scope before asking `/opsx-apply` to implement it. For a new change, use `/opsx-propose` with a short feature description rather than creating a duplicate of the existing movement proposal.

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

## References

- [Godot C# basics and external editor setup](https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/c_sharp_basics.html)
- [Godot step-by-step introduction](https://docs.godotengine.org/en/stable/getting_started/step_by_step/index.html)
- [Godot high-level multiplayer](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html)
- [OpenSpec repository](https://github.com/Fission-AI/OpenSpec)
- [SBC controller library](https://github.com/SantiagoSaldana/SBC)
