# Zero to MVP

## Product intent

Deliver a small, independently created vehicle simulation that makes a heavy machine satisfying to operate. Steel Battalion hardware is an important supported input device, but must not be a requirement for participation.

The MVP is **two players on two Windows PCs completing a short driving exercise over LAN**. It is not a remake, full combat game, or Xbox-compatible client.

Current implementation: the bootstrap scene plus a local movement experiment. Milestone 1 has provisional designer acceptance of Preset B on keyboard/gamepad. The physical cockpit driving checks in milestone 2 have passed; later milestones remain future work. Use evidence-based gates rather than a fixed delivery date; this is a solo, spare-time project.

## Definition of MVP completion

- A fresh checkout can be built and run using documented prerequisites.
- Two Windows PCs can host/join a private LAN session by address without editor-only dependencies.
- Both players can accelerate, brake, steer, select gears, and complete an original checkpoint course.
- Keyboard/mouse, a standard gamepad, and the selected Steel Battalion adapter can issue the shared driving commands. Each scheme is tested; the two-player test includes specialist and standard controls together.
- Movement feels deliberate and predictable in a recorded playtest, rather than sluggish merely for its own sake.
- A speed/gear/connection display makes machine and session state understandable.
- Disconnection removes or safely neutralizes the affected vehicle; unplugged input devices cannot leave stale throttle active.
- Builds, automated checks, and manual test instructions are available. Hardware and two-PC results are recorded honestly.
- The project license is selected, third-party dependencies are reviewed, and no original game content is included.

## Scope boundaries

### Included

One configurable vehicle, one simple original map, a follow camera or provisional cockpit view, a basic driving HUD, input calibration/mapping diagnostics, and one two-player host/join flow. The checkpoint exercise is a repeatable test, not a campaign.

### Deferred

Weapons and combat systems, advanced cockpit procedures, progression, matchmaking, public servers, NAT traversal, voice chat, production models, complex terrain, VR, cross-platform certification, independent LEDs, asset importing, and original Xbox LAN interoperability.

The accepted [terrain-driving experiment](../openspec/changes/archive/2026-12-16-terrain-driving-experiment/proposal.md) is a bounded exception before LAN: a selectable editable original hills/beach course, upright contact, grade forces and recoverable climb/water limits are implemented. The revised climb limit is 45 degrees inclusive, with extra uphill deceleration ramping from zero at 30 degrees to 1.5 m/s² at 45 degrees. Gravity remains 9.8 m/s² by designer decision. Numeric, contact and boundary checks passed. On 2026-12-16 the designer accepted revised hill handling and keyboard/gamepad testing, reporting approximately 230 FPS on both courses. Simplifying the HUD remains a follow-up. The flat reference and bootstrap are retained. This does not add production terrain, tilt/balance, combat, water physics or networking.

Full hardware utilization remains a long-term aim. The MVP must diagnose adapter inputs and map every driving-essential control; it need not assign a gameplay system to every physical button.

## Milestones and exit gates

### 0. Establish a reproducible foundation

**Output:** the Godot .NET bootstrap, organized folders, this plan, setup guide, Copilot guidance, and OpenSpec integration.

- Verify C# compilation and main-scene startup.
- Open the scene visually and learn the scene tree, inspector, script editor, and run controls.
- Confirm engine and project SDK versions match.
- Code and associated documentation are licensed under [MIT](../LICENSE); define a contribution policy before external contributions. Artwork/audio licensing remains deferred.

**Gate:** the designer can launch the scaffold and explain where scenes, scripts, and generated files belong. Automated bootstrap validation is already available; visual confirmation remains a local onboarding step.

### 1. Resolve movement feel before building networking

**OpenSpec changes:** `movement-feel-experiment` and `gear-torque-curves` (Preset B accepted after torque retuning; further Preset A comparison dropped and cockpit-controller check deferred).

**Output:** a single controllable machine and a repeatable driving loop.

- Start with a simple velocity/heading model and Godot collision integration; do not start with complex rigid-body suspension.
- Expose acceleration, braking, maximum speed, turn response, and gear tuning for experimentation.
- Use accepted default B's nominal 1.5 m/s² propulsion reference with provisional gear-specific speed-ratio curves: strong first-gear launch, sluggish second, no launch in gears 3-5, and early-shift bogging. A remains an optional legacy comparison, not an acceptance requirement. Launch in first and shift while moving; this is not a full engine/RPM simulation.
- Advance movement in `_PhysicsProcess`; keep testable calculations separate from scene manipulation.
- Use keyboard/mouse first to establish a baseline, then compare a standard gamepad. Add a specialist adapter after verifying what it actually exposes.
- Add an instrumented HUD and an open test area with stopping and turning markers.
- Add focused calculation tests for bounds, braking, heading response, and equivalent logical inputs.
- Compare at least two handling presets. Record observed stopping behavior, overshoot, turn predictability, and player impressions.

**Gate:** on 2026-12-07 the designer preferred Preset B using keyboard/gamepad, then reported better braking after full deceleration increased to 6.0 m/s². Those scene measurements were taken while floor contact halved simulated acceleration and braking, so they are not direct readings of the configured rates. The first torque-curve keyboard session found upper gears too punitive when shifted slightly early and supplied original-game pull times of 3.5/3.5/3.5/4.5/5 seconds. Curves were retuned toward those Preset B times and floor contact no longer replaces speed. Preset B is provisionally accepted from keyboard and gamepad runs recorded in the archived torque-curve design. Final movement review was approved and supplied a gamepad stop from 100 km/h over 64.720 m longitudinal displacement, with downshifts at rest. Further Preset A comparison was dropped and cockpit-controller verification deferred because of technical issues. Both changes are archived and their requirements synchronized. Do not equate numeric checks with handling or cockpit-controller approval.

### 2. Prove input parity and hardware feasibility

In progress: both courses support [guided CockpitLEDFade calibration](GETTING-STARTED.md#calibrate-the-cockpit-controller), independent pedals and direct gear selection. Godot detected the raw Teensy and first gear. On 2026-12-16 the designer confirmed physical steering, both pedals, all seven gear positions, reset, focus recovery and unplug/reconnect. Held throttle did not resume on focus return until released and pressed again.

**Suggested change:** `shared-input-and-controller-diagnostics`.

**Output:** input adapters that feed one command model, plus a diagnostic screen.

- Define commands and units explicitly: throttle, braking, steering, gear selection, and any camera/look controls retained in scope.
- Decide analog versus discrete gear mapping through a small proposal, not assumptions hidden in code.
- Enumerate devices and observe actual axes, buttons, pedal ranges, gear positions, and tuner reports from the Teensy adapter.
- Check whether standard HID preserves every needed input. If not, specify a separate input channel or revised firmware mapping; do not truncate silently.
- Calibrate dead zones, axis direction, and pedal zero points. Store local user settings separately from simulation tuning.
- Handle persistent physical toggle/gear positions without requiring a particular boot sequence.
- Verify unplug/replug and reset stale commands on disconnect.
- Test a logical-command recording against each adapter; simulation should not branch on device brand.

**Gate:** all driving-essential commands work with each supported scheme, and device absence/disconnection is safe. Record the tested adapter firmware/configuration and any unused controls.

**Scope contingency:** if hardware work blocks progress, continue standard-control LAN development, but do not claim the full MVP is complete until specialist driving support passes its gate.

### 3. Make a two-PC LAN vertical slice

**Suggested change:** `two-player-lan-driving`.

**Output:** a host/join screen and two synchronized machines.

- Use Godot's high-level multiplayer API with an ENet-based transport as the initial candidate.
- Host is authoritative; clients send bounded driving commands, not trusted final transforms.
- Specify command sequencing, update cadence, snapshots, ownership, and disconnect handling.
- Initially interpolate remote machines. Measure the local client's response before adding prediction/reconciliation; add complexity only when the LAN experiment demonstrates a need.
- Version the session protocol and reject incompatible clients with a readable message.
- Test two processes locally, then two real PCs on a trusted LAN. Localhost alone is insufficient.
- Document the chosen UDP port and allow only the needed application/port on a private network. Do not disable the firewall or forward router ports for this MVP.
- Exercise failed joins, duplicate joins, invalid input values, client disconnects, and host shutdown.

**Gate:** two actual PCs complete a ten-minute driving session with understandable state and acceptable handling. Agree measurable tolerances after recording a baseline; do not invent arbitrary promises. Logs show no persistent ownership or synchronization errors.

### 4. Turn the vertical slice into a usable MVP

**Suggested change:** `lan-driving-mvp-polish`.

**Output:** a short checkpoint exercise and enough UI to use it without developer assistance.

- Add spawn/reset positions, checkpoint feedback, and a clear completion state.
- Provide speed, gear, basic control help, calibration access, and connection state.
- Retest the approved handling with the actual camera and HUD; presentation changes can alter perceived weight.
- Keep geometry, materials, and audio original and simple. Track provenance for every added asset.
- Make tuning changes small and repeatable; preserve the previous approved preset for comparisons.

**Gate:** another tester can launch, join, choose controls, and complete the exercise using the documentation rather than live coaching.

### 5. Release a reproducible MVP

**Suggested change:** `mvp-release-readiness`.

- Install matching Godot .NET export templates and create a Windows export preset.
- Choose whether to distribute a console/debug build for testing and a windowed release build for players.
- Run the automated checks and the manual hardware/two-PC matrix against exported builds, not just the editor.
- Test extraction and startup on a clean Windows machine/account. Verify any required native/runtime components rather than assuming portability.
- Add CI build/spec checks once the local process is stable; install engine/tool versions explicitly in CI.
- Publish a small release checklist, known limitations, control mapping, and configuration instructions.
- Include the selected MIT code license and required third-party notices, resolve artwork/audio licensing, check asset provenance, and audit the release contents for personal/original game files.

**Gate:** all MVP completion criteria above are evidenced. Only then publish/tag a release. No automated publishing is configured in the scaffold.

## Architecture guardrails

| Layer | Responsibility | Avoid |
|---|---|---|
| Simulation | Numeric state transitions, tuning, command semantics | Reading devices or driving LEDs |
| Input | Device discovery, calibration, logical commands | Device-specific physics behavior |
| Networking | Authority, command delivery, snapshots, session lifecycle | Accepting unchecked client state |
| Presentation | Scene transforms, camera, HUD, optional light output | Owning authoritative state |

Keep this separation practical: a few small classes are preferable to a framework full of interfaces before there are real implementations. Deterministic command semantics do not imply cross-machine deterministic Godot physics.

`game/scripts/simulation/` is reserved for the initial calculations. When adding tests, choose a focused test runner and, if needed, move pure calculations into a small ordinary .NET library. Do not create an empty testing framework now. Keep future library/test C# files outside the Godot project unless deliberately included.

## Spec and AI working rhythm

1. Select one uncertainty and define the smallest observable experiment.
2. Explore alternatives; approve proposal, requirements, and design before implementation.
3. Ask Copilot for one bounded implementation task with explicit non-goals.
4. Inspect the diff and run focused checks.
5. Perform the required human/hardware checks; record actual results and limitations.
6. Update requirements when evidence changes decisions. Do not rewrite requirements just to excuse a bug.
7. Archive completed work into the main specs only after its exit gate passes.

Budget each working session for both implementation and evaluation. If documentation is growing faster than playable evidence, reduce change size, not verification.

## Deferred research tracks

### Independent controller lighting

The SBC API exposes individual LED selection and 0–15 intensity. A PC-to-Teensy output channel is a candidate, not an implemented feature. Test serial versus HID output, USB composite configuration, packet batching, update cadence, and reconnect behavior separately. Keep input functional even if lighting fails. Review upstream and transitive firmware licenses before distribution.

### Original Xbox interoperability and import tools

Investigate protocol compatibility and asset formats independently of PC LAN networking. Establish lawful research methods, permissions, and jurisdiction-specific advice where needed. Owning a disc does not establish redistribution rights. Do not commit game dumps, keys, original assets, or private captures. No Xbox-compatible protocol or importer is promised by this plan.

## Validation ledger

The initial scaffold passed a C# build, headless Godot import, and C# bootstrap smoke check on Windows with Godot 4.7.2 .NET. Both SDK 10.0.403 and SDK 8.0.427 were checked; SDK 10 can build the unchanged net8.0 target. OpenSpec validation is required separately for requirement changes.

The retuned torque curves passed 16 focused numeric movement checks, including Preset B shift-at-limit times, slightly early fifth-gear acceleration, launch/bogging, and nontrivial 30/60/120 Hz trajectories. These do not establish handling quality. Later keyboard/gamepad playtests provisionally accepted Preset B, and final review supplied high-speed gamepad braking evidence. Further Preset A comparison was dropped. Physical cockpit driving was later verified as recorded in milestone 2; independent LEDs, multiplayer, exported builds, and Xbox interoperability remain unverified. Keep future validation reports equally explicit.

The terrain change passes 24 numeric groups and 20 engine groups (two repeated seam groups), including synthesized motor playback and gear response, moving direction shifts, interpolated footprint support, 44.9/45/45.1-degree boundaries, inclusive 2 m depth, invalid support, saved edit reload, resets and 100 km/h seam/obstacle/deep-water checks. Motor audio is synthesized locally from original oscillators. The designer confirmed the popping sound was gone after the loop correction. Regressions cover angled 29-degree recovery, angled 2-degree Reverse/steering and ceiling obstruction. Earlier keyboard/gamepad B hill/yaw retests used the original 30-degree limit. Original generation into a fresh directory saved 27 regions. Build/import/bootstrap smoke passed with 85 upstream nullable warnings and zero errors.

On 2026-12-16 the average VT reference was set to 10.0/20 torque, mass 10.0 and 100 km/h. The stored 30-degree hill now passes a first-gear restart, second-gear stall and downshift recovery. Removing repeated terrain sampling reduced standalone fixed-step idle cost from 25.99 to 5.61 ms/frame locally. This is not an F6 driving result. The designer reports good handling on both courses. The remaining playtest matrix and actual editor FPS are pending; do not archive yet.
