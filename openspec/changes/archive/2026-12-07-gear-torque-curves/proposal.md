## Why

The local movement experiment currently gives every drive gear constant acceleration, so a VT can launch in gear 5 and early upshifts have no torque penalty. Gear-dependent acceleration should make selecting the right gear meaningful and resolve whether a simple speed-based torque approximation produces predictable driving feel.

## What Changes

- Introduce provisional gear-specific torque multipliers driven by speed magnitude divided by the selected gear's top speed.
- Make first gear launch strongly, second gear launch sluggishly, and gears 3-5 unable to launch from rest or tiny residual motion. Keep Reverse launch-capable.
- Allow passive resistance to overcome weak propulsion after premature upshifts, without instant velocity changes or automatic shifts.
- Treat A's 1.0 and B's 1.5 m/s^2 as nominal propulsion references, not constant acceleration or guaranteed means.
- Preserve controls, brake priority, 6.0 m/s^2 full braking, 3.0 m/s^2 downshift recovery, gear limits, turning, camera, and course.
- Update focused checks and the exercise instructions; require a new human comparison without relabeling earlier playtests as torque-curve evidence.
- Non-goals: physical RPM state, clutch or engine stalling/restarting, engine audio, automatic transmission, selectable VT ratings, terrain dynamics, networking, hardware changes, or engine/framework upgrades.

## Capabilities

### New Capabilities

- `gear-torque-response`: Speed-normalized gear propulsion, launch/bogging behavior, provisional curve tuning, and verification.

### Modified Capabilities

None in the canonical specs. `vehicle-movement` exists only in the unarchived `movement-feel-experiment` change; implementation must reconcile that change's constant-acceleration wording and exercise with this follow-up rather than create a MODIFIED delta against a nonexistent canonical requirement.

## Impact

- Depends on the implemented, uncommitted `movement-feel-experiment` in this worktree. Neither change is archived by this proposal.
- Affects `game/scripts/simulation/MovementModel.cs`, directly dependent scene tuning/HUD text, `tests/simulation/Program.cs`, and movement documentation.
- Adds no packages or input commands; retains Godot 4.7.2 / net8.0.
- Exact curve values are original provisional experiment choices, not researched original-game data or validated handling. They are specified in the design for implementation review.
