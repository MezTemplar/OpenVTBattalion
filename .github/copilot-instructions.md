# OpenVTBattalion project instructions

- Read [README](../README.md), [MVP plan](../docs/MVP-PLAN.md), and the relevant OpenSpec requirements before changing behavior. Beginner setup is in [GETTING-STARTED](../docs/GETTING-STARTED.md).
- Use Godot .NET and C#. The baseline is Godot 4.7.2 / net8.0, built with SDK 10.0.403 (SDK 8 also verified). SDK version and target framework are distinct; do not change the target to net10.0 just because SDK 10 is installed. Do not upgrade the engine, Godot SDK package, or target framework independently.
- Implement small approved OpenSpec changes. Treat unchecked tasks as planned, not implemented; distinguish automated verification from human playtest evidence. Ask before resolving significant design ambiguity.
- Keep simulation calculations separate from Godot scene orchestration where practical. Godot node scripts are partial classes. Advance movement on the physics tick, not the render tick.
- Translate keyboard/mouse, gamepad, and Steel Battalion inputs into shared logical commands. Preserve equivalent capabilities; do not require specialist hardware to launch or play.
- The MVP is a two-player Windows LAN driving sandbox. Host-authoritative networking is planned, not implemented. Do not add matchmaking, combat, asset import, Xbox compatibility, or firmware changes without an approved scope change.
- Controller LEDs are optional presentation output, never authoritative game state. Hardware disconnects must be safe and recoverable. Do not infer that generic HID exposes every controller input; verify actual reports.
- Create original content only. Do not commit original Xbox assets, keys, dumps, captures containing private data, credentials, or generated exports. Project code and associated documentation use MIT; artwork/audio licensing remains undecided. Do not assume third-party licenses are compatible.
- Make surgical changes and update related specs/docs. Use existing build/test tools; add dependencies only when necessary. Never report a test, controller check, LAN check, or playtest as passed unless actually performed.
- Build: `dotnet build .\game\OpenVTBattalion.csproj`. Scaffold smoke check: `.\scripts\Validate-Scaffold.ps1` with `GODOT4` configured. Focused movement checks: `dotnet run --project .\tests\simulation\MovementChecks.csproj`. Those checks are not a playtest or hardware verification.
- Do not commit or push unless requested. Do not store local installation paths in shared configuration; use `GODOT4` for the engine executable.
