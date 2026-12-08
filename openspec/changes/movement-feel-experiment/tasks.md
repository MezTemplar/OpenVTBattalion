## 1. Scope review

- [x] 1.1 Finish designer scope review: scale, marker dimensions/spacing, nose camera, brake priority, stationary turning, gear/shift rules, standard-control mappings, coasting, starting driving procedure, linear turning interpolation, and non-stacked downshift slowing are approved and recorded; test-runner selection and actual device checks remain implementation work.
- [x] 1.2 Approve initial numerical tolerances and observable playtest measures, and label designer-approved starting tuning as provisional, not tested handling.

## 2. Simulation and test scene

- [x] 2.1 Add logical accelerator/brake/steering/shift commands, brake priority, stationary turning, Reverse-Neutral-1-2-3-4-5 semantics, smooth downshift recovery, and the two approved starting presets.
- [x] 2.2 Implement fixed-physics-tick calculations and a simple collision-integrated vehicle.
- [x] 2.3 Create an original test area scaled for an 18-25 meter VT, with four X=8 m, Y=8 m, Z=16 m rectangular markers in a straight row at 200 m center-to-center spacing and a documented start/stop/turn exercise.
- [x] 2.4 Add a nose-mounted first-person camera, readable speed/gear and current-preset display, and brief blocked-shift messages; defer leg/wheel animation.

## 3. Standard controls and checks

- [x] 3.1 Add WASD/Q/E keyboard, standard-gamepad, and provisional Z/X/Joy5/Joy6 joystick mappings into the shared command model, including a centered Z-axis dead zone. Actual joystick axis/button verification remains task 3.5.
- [x] 3.2 Clear stale commands when input is unavailable or loses focus.
- [x] 3.3 Add focused calculation tests for bounds, brake priority, coasting, Neutral, stationary turning, direction-change gating through Neutral, single-press/endpoint shifts, smooth downshift recovery, command parity, and joystick normalization; verify the approved 30/60/120 Hz tolerances with a documented runner and command.
- [x] 3.4 Build/import/run the project and validate the OpenSpec change.
- [ ] 3.5 Verify actual joystick axes and Joy5/Joy6 button indices on the device. Provisional engine indices are not hardware evidence. Deferred on 2026-12-07 because of technical issues, not a completed or failed hardware check.

## 4. Manual evidence and documentation

- [x] 4.1 Compare at least two handling presets using keyboard and gamepad.
- [x] 4.2 Record actual observations and obtain designer approval of a provisional preset. Preset B is preferred. Full brake is 6.0 m/s^2; the designer found that test better. The supplied stop was from 4.587 km/h, so high-speed braking distance is still unmeasured.
- [x] 4.3 Document controls, launch steps, test commands, and known limitations.
- [ ] 4.4 Review requirements against implementation and evidence before archiving.
