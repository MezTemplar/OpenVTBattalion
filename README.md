# OpenVTBattalion

A Windows-first, C# vehicle simulation project built with **Godot .NET**. The goal is to recapture the deliberate handling, cockpit operation, and teamwork associated with Steel Battalion on Xbox while allowing participation through keyboard/mouse and standard gamepads.

This is an independent, unofficial project. It is not affiliated with or endorsed by the original games' creators or rights holders.

## Current status

**Local movement experiment, not a playable multiplayer game.** The bootstrap scene still launches. A separate driving scene provides a 20 m placeholder VT, four scale markers, and keyboard, standard-gamepad, and unverified cockpit-controller mappings. Gear-dependent torque curves give strong first-gear launch, sluggish second-gear launch, and no launch in gears 3-5. Preset B is tuned toward original-game shift-at-limit pulls of about 3.5, 3.5, 3.5, 4.5, and 5.1 seconds; a slightly early fifth gear still accelerates. Presets A/B use nominal propulsion references of 1.0/1.5 m/s². Full braking remains 6.0 m/s². Floor contact was incorrectly halving scene acceleration and braking; that is fixed, so earlier logs do not measure the configured rates. Preset B is provisionally accepted after keyboard and gamepad runs. Gamepad pulls were 3.77, 3.67, and 3.85 seconds, and an early fifth-gear shift still reached about 100 km/h. Final gamepad review recorded a 100 km/h stop over 64.720 m longitudinal displacement. Further Preset A comparison was dropped and cockpit-controller verification deferred, not passed. Networking is not implemented.

The first MVP is a **two-player PC LAN driving sandbox**:

- Weighty, predictable acceleration, braking, turning, and gear behavior.
- Shared logical controls for keyboard/mouse, gamepad, and a Steel Battalion USB adapter.
- A minimal cockpit/status interface and a simple original test environment.
- Host/join by LAN address, synchronized vehicle state, and safe disconnect behavior.
- A reproducible build and a short documented playtest procedure.

Independent controller lighting and interoperability with original Xbox LAN sessions are **stretch goals**, not MVP promises. Import tooling would operate on user-supplied files; original game content will not be distributed here.

## Getting started

Baseline: **Godot 4.7.2 .NET**, **Godot.NET.Sdk 4.7.2**, and a **.NET SDK capable of building net8.0**. The scaffold was verified with SDKs **10.0.403** and **8.0.427** on Windows. SDK 10 works; SDK 8 is not required. The game's target remains `net8.0`, matching the tested Godot runtime. Use the .NET edition of Godot, not the standard edition.

1. Follow the detailed [beginner setup guide](docs/GETTING-STARTED.md).
2. Import `game/project.godot` in Godot and run the main scene with F6, or the project with F5.
3. Review the [zero-to-MVP plan](docs/MVP-PLAN.md) before adding features.

From a configured PowerShell terminal at the repository root:

```powershell
dotnet build .\game\OpenVTBattalion.csproj
.\scripts\Validate-Scaffold.ps1
```

The smoke check requires `GODOT4` to point to the Godot .NET executable. It checks compilation, headless import, and the C# bootstrap—not handling quality or multiplayer.

Focused movement checks, which do not load Godot or claim handling quality:

```powershell
dotnet run --project .\tests\simulation\MovementChecks.csproj
```

## Niwahama Canyon — local driving level

After building, open [NiwahamaCanyon.tscn](game/scenes/worlds/NiwahamaCanyon.tscn) in Godot .NET and press **F6**. The landscape generates at runtime. F5 still runs the bootstrap. This original interpretation of Okaura Niwahama Beach, Japan, is not a surveyed replica.

Start facing inland on the sand. Release controls, tap **E** for first, then use **W/S** for throttle/brake, **A/D** to turn and **Q/E** to shift. **R** returns to the beach. The [experiment controls](docs/GETTING-STARTED.md#11-run-the-movement-experiment) also apply.

- After 280 m, turn either way for the flat circuit, or go straight to the far side. Slow down before the junctions. The central 2.24 × 1.92 km (4.30 km²) excludes the ocean and steep rim.
- For a manual check, complete a lap, cross the dunes to rejoin the road, and look back toward the surf. Check road visibility in haze, ground contact and reset. Buildings and combat are out of scope.

## Repository layout

| Location | Purpose |
|---|---|
| [game/](game/) | Godot project, scenes, C# scripts, and original assets |
| [docs/](docs/) | Setup instructions and delivery plan |
| [openspec/](openspec/) | Requirements, proposed changes, and archived work |
| [tests/](tests/) | Focused movement and coastal scene checks |
| [tools/](tools/) | Reserved for optional controller and interoperability utilities |
| [scripts/](scripts/) | Developer validation scripts |
| [.github/](.github/) | Copilot instructions and generated OpenSpec integration |

`tests/simulation` runs the numeric movement checks. After building and importing, run the coastal collision and reset checks from the repository root:

```powershell
& $env:GODOT4 --headless --path .\game --script (Resolve-Path .\tests\integration\NiwahamaChecks.gd).Path
```

## Development approach

**Spec-driven engineering, playtest-driven design.** Approve a small change, implement it, test the observable behavior, then playtest and revise the handling. OpenSpec requirements are not substitutes for executable tests or physical hardware checks.

The [movement experiment](openspec/changes/archive/2026-12-07-movement-feel-experiment/proposal.md) is archived with final designer approval of Preset B on keyboard/gamepad and requirements synchronized to the [vehicle movement spec](openspec/specs/vehicle-movement/spec.md). The follow-up [gear torque curves](openspec/changes/archive/2026-12-07-gear-torque-curves/proposal.md) is also archived. Final gamepad evidence includes a 100 km/h stop over 64.720 m longitudinal displacement. Further Preset A comparison was dropped and cockpit-controller verification deferred, not passed. See the [OpenSpec workflow](docs/GETTING-STARTED.md#8-use-openspec-for-the-next-change) and [movement launch steps](docs/GETTING-STARTED.md#11-run-the-movement-experiment).

Contributions should keep both specialist and standard controls viable and include relevant validation. Discuss substantial scope changes before implementation. AI-assisted code must be reviewed and tested like any other contribution.

## Licensing and content

**Project code and associated documentation are licensed under the [MIT License](LICENSE).** Copyright (c) 2026 Mez Maneuvers and OpenVTBattalion contributors. Code contributions must be provided under the same license; a fuller contribution policy remains to be defined.

Artwork and audio are excluded from this code license; their licensing remains undecided. Third-party material retains its own license and notices.

Do not contribute original Xbox assets, game dumps, encryption keys, or unlicensed third-party content. Use independently created placeholders. Keep any personal game files outside the repository; `local-content/` is ignored as an additional safeguard, not a guarantee against accidental disclosure.

The proposed controller adapter builds on [SantiagoSaldana/SBC](https://github.com/SantiagoSaldana/SBC). No firmware is vendored here. Review upstream and transitive licenses before reuse or distribution.
