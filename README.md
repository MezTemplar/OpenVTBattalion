# OpenVTBattalion

A Windows-first, C# vehicle simulation project built with **Godot .NET**. The goal is to recapture the deliberate handling, cockpit operation, and teamwork associated with Steel Battalion on Xbox while allowing participation through keyboard/mouse and standard gamepads.

This is an independent, unofficial project. It is not affiliated with or endorsed by the original games' creators or rights holders.

## Current status

**Initial scaffold, not a playable game.** The project launches a simple 3D scene with a C# status overlay. Vehicle movement, input mapping, and multiplayer are not implemented yet.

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

## Repository layout

| Location | Purpose |
|---|---|
| [game/](game/) | Godot project, scenes, C# scripts, and original assets |
| [docs/](docs/) | Setup instructions and delivery plan |
| [openspec/](openspec/) | Requirements, proposed changes, and archived work |
| [tests/](tests/) | Reserved for simulation and integration tests |
| [tools/](tools/) | Reserved for optional controller and interoperability utilities |
| [scripts/](scripts/) | Developer validation scripts |
| [.github/](.github/) | Copilot instructions and generated OpenSpec integration |

The test and tool folders are placeholders; no gameplay test suite or hardware utilities exist yet.

## Development approach

**Spec-driven engineering, playtest-driven design.** Approve a small change, implement it, test the observable behavior, then playtest and revise the handling. OpenSpec requirements are not substitutes for executable tests or physical hardware checks.

The [first proposed change](openspec/changes/movement-feel-experiment/proposal.md) investigates movement feel. Its implementation tasks remain unchecked. See the [OpenSpec workflow](docs/GETTING-STARTED.md#8-use-openspec-for-the-next-change) for using it with Copilot.

Contributions should keep both specialist and standard controls viable and include relevant validation. Discuss substantial scope changes before implementation. AI-assisted code must be reviewed and tested like any other contribution.

## Licensing and content

**Project code and associated documentation are licensed under the [MIT License](LICENSE).** Copyright (c) 2026 Mez Maneuvers and OpenVTBattalion contributors. Code contributions must be provided under the same license; a fuller contribution policy remains to be defined.

Artwork and audio are excluded from this code license; their licensing remains undecided. Third-party material retains its own license and notices.

Do not contribute original Xbox assets, game dumps, encryption keys, or unlicensed third-party content. Use independently created placeholders. Keep any personal game files outside the repository; `local-content/` is ignored as an additional safeguard, not a guarantee against accidental disclosure.

The proposed controller adapter builds on [SantiagoSaldana/SBC](https://github.com/SantiagoSaldana/SBC). No firmware is vendored here. Review upstream and transitive licenses before reuse or distribution.
