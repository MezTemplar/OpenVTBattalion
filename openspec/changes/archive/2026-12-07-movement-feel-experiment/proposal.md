# Movement-feel experiment

## Why

The project's highest initial risk is that its machine feels slow rather than heavy and satisfying. A small playable experiment must resolve that uncertainty before networking or detailed cockpit work amplifies it.

## What Changes

- Add one placeholder VT at an 18-25 meter height scale and a repeatable start/stop/turn test area with four rectangular markers, each X=8 m, Y=8 m, Z=16 m, in a straight row at 200 m center-to-center spacing.
- Introduce device-independent driving commands and configurable movement calculations.
- Add keyboard, standard-gamepad, and provisional cockpit-controller mappings for accelerator, brake, steering, and sequential gear selection, plus a diagnostic speed/gear display.
- Use Reverse-Neutral-1-2-3-4-5 gears, with 5 representing wheel mode, smooth movement without leg/wheel animation, and an approximate 100 km/h top-speed reference.
- Mount a first-person camera on the VT's nose.
- Compare at least two provisional handling presets through a recorded manual playtest.
- Add focused calculation tests and update setup/control documentation.

Designer-reviewed scale, camera, controls, shift behavior, starting tuning, automated tolerances, driving procedure, and standard-gamepad bindings are recorded in the design. Brake overrides accelerator, stationary turning is permitted, and downshifting above a gear's limit reduces speed smoothly rather than snapping velocity. Scope review is complete for the starting experiment. Starting figures are approved for experimentation, not proven handling; no gameplay code has been implemented by this exploration.

## Capabilities

### New Capabilities

- `vehicle-movement`: fixed-tick movement, command parity, safe stopping, and handling evaluation.

### Modified Capabilities

None. The existing project-foundation behavior remains available.

## Impact

Adds vehicle/world scenes and simulation/input/presentation code under `game/`. Adds the first focused tests under `tests/` and, if needed, a small pure .NET library outside the Godot project. No additional packages are selected yet.

## Non-goals

LAN networking, selectable VT models or torque-rating formulas, fuel/load/durability/economy systems, specialist firmware changes, independent LEDs, combat, leg/wheel animation or gait simulation, production art, original assets, Xbox protocol compatibility, and import tooling.

## Exit evidence

Focused tests pass and the designer completes a documented start/stop/turn exercise with keyboard and gamepad. A selected provisional preset is justified by observations rather than declared successful by an AI agent.

Final review on 2026-12-07 accepted Preset B on keyboard/gamepad, including a supplied 100 km/h gamepad stop over 64.720 m longitudinal displacement. The initial A/B comparison remains historical; the designer dropped further Preset A comparison after torque retuning and deferred cockpit-controller verification. Neither deferred item is claimed as tested or approved. See [design](design.md) for the evidence and limitations.
