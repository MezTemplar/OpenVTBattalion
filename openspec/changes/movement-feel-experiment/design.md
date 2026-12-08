# Design: movement-feel experiment

## Context

Only the bootstrap exists. The designer selected heavy, satisfying movement as the first uncertainty. The eventual MVP includes two-player LAN and specialist input, but this experiment isolates local handling first.

## Goals / Non-goals

Goals: observable motion, tunable response, shared command semantics, and inexpensive comparisons. Non-goals: network prediction, detailed suspension, combat, full cockpit procedures, or hardware transport work.

## Decisions

1. Use a straightforward velocity/heading model integrated with a Godot collision body, provisionally CharacterBody3D. Review collision/slope needs before committing to a more complex rigid-body model.
2. Integrate in `_PhysicsProcess` using its elapsed time. Presentation may update separately; render frame rate must not determine acceleration.
3. Keep numeric calculations callable without polling Godot Input. Use explicit command values and state/tuning data. Add a small ordinary .NET library only if the test runner needs it.
4. Keep device mapping outside simulation. Keyboard, gamepad, and joystick create equivalent commands; matching capabilities does not require identical physical sequences. The joystick mapping is provisional and does not establish specialist-adapter support.
5. Expose tuning and record presets. Do not hard-code values as permanent requirements until tested.
6. Keep the bootstrap scene intact and create a dedicated driving experiment scene. Explicitly document how to launch it.
7. Scale the scene in meters (one Godot unit represents one meter), with a placeholder VT height within 18-25 meters. Size the test area and references for that vehicle rather than a human-sized vehicle. Use four rectangular markers, each X=8 m, Y=8 m, Z=16 m, in a straight row at 200 m center-to-center spacing.
8. Use accelerator and brake demands like driving controls, not target-speed selection or a latched throttle setting. Any positive brake demand suppresses accelerator demand. Releasing both permits gradual slowing through passive resistance. Braking reduces motion toward rest, including in Reverse, without changing direction by itself. Permit turning at rest without translation: the VT is bipedal, even though leg animation is deferred.
9. Use sequential gear selection through Reverse, Neutral, 1, 2, 3, 4, and 5. Neutral removes drive but permits coasting and braking. Reverse/forward direction changes require stopping. Gear 5 is wheel mode, represented only by smooth movement and its tuning for now; leg/wheel movements are deferred. Use approximately 100 km/h as the typical VT top-speed reference, not as a limit for every gear. Individual speed/acceleration limits remain provisional.
10. Mount the camera on the VT's nose for a first-person perspective, not a follow camera. Camera height/offset and field of view remain tunable; scale references must be readable from this view.
11. Shift once per key/button press, not repeatedly while held. Do not wrap beyond Reverse or gear 5. Reject Reverse/forward engagement while moving and require a new request after stopping; do not queue it. Give a brief HUD message for blocked shifts. Passing through Neutral must not bypass the direction-change stopping rule.
12. Accept forward downshifts above the destination gear's speed limit, preserving velocity at the shift and reducing speed smoothly toward the new limit. Suppress propulsion while above that limit; use bounded deceleration, not an instantaneous speed clamp. The ordinary speed-limit guarantee applies when already within the selected gear's limit, with this explicit temporary overspeed exception after downshifting.
13. Linearly interpolate the maximum turning-rate magnitude from 15 degrees/s at zero speed to 5 degrees/s at 100 km/h, using speed magnitude in either direction and clamping the interpolation to that range. Approach the requested turning rate using the configured 30 degrees/s^2 response bound.
14. Use 3.0 m/s^2 slowing during downshift overspeed recovery. Apply only one longitudinal slowing rate: do not add brake or passive resistance on top of downshift slowing. Clamp recovery at the new gear limit rather than overshooting it solely through recovery; an active brake may continue slowing below that limit. Normal braking and coasting also use their configured rates without stacking passive resistance onto braking.

### Designer-confirmed input mappings

| Command | Keyboard | Standard gamepad | Provisional joystick |
|---|---|---|---|
| Accelerator | W | Right trigger | Low end of Z-axis, increasing demand toward the low endpoint |
| Brake | S | Left trigger | High end of Z-axis, increasing demand toward the high endpoint |
| Steering | A/D | Left-stick X | X-axis |
| Shift down | Q | Left shoulder | Joy5 |
| Shift up | E | Right shoulder | Joy6 |

The Z-axis has a centered dead zone that requests neither accelerator nor brake. Normalize/calibrate the device axis outside simulation; use the provisional width below. Joy5/Joy6 are the designer's button labels, not assumed Godot button indices. Confirm their actual engine mapping on the device. Gamepad triggers produce independent pedal demands and left-stick X produces steering demand through the same logical command model.

### Approved starting tuning, not validated handling

| Parameter | Preset A | Preset B |
|---|---|---|
| Nominal propulsion reference, scaled by gear torque curve | 1.0 m/s^2 | 1.5 m/s^2 |
| Full brake deceleration | 6.0 m/s^2 | Same as A |
| Passive slowing | 0.25 m/s^2 | Same as A |
| Gear speed magnitudes | R: 15; 1: 10; 2: 20; 3: 35; 4: 50; 5: 100 km/h | Same as A |
| Maximum turning rate | 15 degrees/s at rest, tapering to 5 degrees/s at 100 km/h | Same as A |
| Turning-rate acceleration/deceleration | 30 degrees/s^2 | Same as A |
| Downshift overspeed slowing | 3.0 m/s^2, without stacked braking or passive resistance | Same as A |
| Joystick centered dead zone | +/-0.05 on a normalized -1 to +1 axis | Same as A |
| Stopped speed threshold | Magnitude <=0.05 m/s; snap residual motion to zero when stopping | Same as A |

The gear speed limits reflect the designer's revised research-informed starting values, not independently verified original-game gear ratios. They remain provisional experiment tuning.

Vary only the nominal propulsion reference between presets to isolate its effect. The approved [gear-torque-curves follow-up](../gear-torque-curves/design.md) replaces constant acceleration with gear-specific speed-ratio multipliers and subtracts passive resistance during propulsion. First gear launches strongly, second gear sluggishly, and gears 3-5 cannot launch from rest. The references are not guaranteed mean accelerations. Keep stopping cleanup from suppressing a successful slow launch.

Future selectable VTs may derive acceleration from a torque rating. No rating-to-acceleration formula, physical torque unit, or vehicle-selection system is defined here. Max Speed, Stabilizer, Torque, Veering, Fuel, Max Load, Durability, Generation, Class, and Cost are future design context, not additional systems for this experiment. A/B remain handling presets for one placeholder VT.

At 100 km/h, constant full braking at 6.0 m/s^2 gives an analytical reference of approximately 4.6 seconds and 64 meters, excluding reaction time. This is a calculation, not a measured playtest result. The earlier 3.0 m/s^2 brake rate was doubled after the first playtest because stopping felt too slow.

### Approved initial verification tolerances

- Identical logical commands with identical simulation steps: state fields match within 1e-6 in their documented units (meters, m/s, degrees, and degrees/s as applicable); gear selection matches exactly.
- Acceleration and speed bounds: propulsion is bounded by twice the nominal acceleration reference; net propulsion subtracts passive resistance once. No speed-cap excess beyond a documented floating-point epsilon is allowed except the explicit downshift overspeed transition. During that transition speed must decrease toward the new limit within the documented deceleration bound.
- Physics-step comparison: use the same 10-second collision-free command sequence at 30, 60, and 120 Hz, with input changes aligned to common step boundaries. Compare corresponding states: speed difference <=0.1 m/s, position difference <=1 m, and shortest-angle heading difference <=1 degree.
- Input loss: clear stale commands by the next physics tick.
- Human acceptance: record acceleration time, stopping distance, turning overshoot, corrective inputs, build, controls, and preset. The designer must judge a provisional preset heavy but predictable; no enjoyment score or stopping-distance pass threshold is established before the baseline playtest.

### Starting repeatable driving exercise

1. Reset alongside marker 1 in a collision-free lane parallel to the marker row, at rest in Neutral and facing marker 2. Use the same spawn position and heading for both presets and control schemes; document the lane offset when laying out the scene.
2. Select first gear and launch. Shift to second at 10 km/h and third at 20 km/h while accelerating toward 35 km/h; do not preselect third at rest. Record actual shift speeds, acceleration time, and the gear-change sequence; repeat that sequence consistently rather than changing the procedure between presets.
3. At the plane through marker 2's center perpendicular to the row, release accelerator and apply full brake to rest. Record actual brake-onset speed, stopping distance, and any corrective inputs. Provide clear ground beyond the trigger for stopping; the marker is a reference, not an obstacle to hit.
4. Select Neutral and turn 180 degrees in place. Release steering when aligned toward marker 1; record heading overshoot and corrections. This tests turning response without requiring gait animation.
5. At rest, select Reverse, back up approximately 10 meters in the clear lane, and brake to rest. Select forward gears again only after stopping.
6. Return alongside marker 1 at no more than 35 km/h, including a gentle moving steering input and release in the clear area to observe turn predictability. Stop and reset before changing preset or control scheme. Record the moving-turn input sequence so subsequent comparisons use the same procedure.

Use all four markers as visible distance/scale references; this first loop uses markers 1 and 2 as its start and brake trigger. No course-completion gameplay, target-speed controller, or automated human score is introduced. The procedure is an approved starting exercise, not evidence that handling succeeds.

## Implementation follow-through

- Select the smallest practical pure-calculation test runner and document its command during implementation; do not add an empty framework in exploration.
- Verify joystick axis ranges and Joy5/Joy6 mapping on the actual device, and test the standard-gamepad bindings separately. These are implementation/hardware checks, not completed scope-review evidence.
- Document scene lane clearance, camera tuning, and repeatable gear/steering input sequences with the implemented exercise; preserve the approved course, command semantics, and provisional tuning.

Scope review is complete for the starting experiment. Revisit approved behavior only when implementation or playtest evidence warrants a design change.

## Risks / Trade-offs

A simple model may eventually need replacement for slopes or terrain. Accept that risk for this isolated experiment. Keyboard input is digital; command equivalence is measured at the logical input boundary, not by demanding identical user gestures. Automatic tests cannot determine whether motion feels enjoyable.

## Validation

Check acceleration/speed bounds including smooth downshift overspeed recovery, brake priority, braking in both directions without brake-induced reversal, passive slowing, Neutral behavior, stationary turning, direction-change gating through Neutral, single-press shifts, endpoints, centered joystick commands, heading response, and equivalent commands. Use the initial tolerances above; do not promise cross-platform deterministic physics. Manually compare at least two presets with keyboard and gamepad, recording build, preset, observations, and unresolved problems. Check the joystick mapping separately on the actual device; do not substitute this for the standard-gamepad playtest or claim hardware verification from calculation tests.

### First handling observation, 2026-12-07

The designer launched the uncommitted movement scene from the `agents/opsx-apply` worktree, whose base commit was `c0da050`. They drove both presets with keyboard and a standard gamepad through the marker exercise, including accelerating, turning, and stopping. Preset B had the better feel. Handling was acceptable for now except braking, which felt too slow.

Godot Output from that session, before the brake-rate change:

- Preset A, keyboard: 35 km/h in 19.933 s; marker 2 crossing 45.556 km/h at 48.333 s; another 35 km/h acceleration in 37.167 s; brake onset 27.364 km/h, longitudinal stop 18.880 m, heading -172.121°.
- Preset A, gamepad: 35 km/h in 66.433 s; brake onset 84.432 km/h, longitudinal stop 149.550 m, heading 130.382°.

Those distances are longitudinal Z changes, not necessarily straight-line path length. The gamepad stop was from a much higher onset speed and a large heading, so it is not a matched comparison with the keyboard stop. Full brake deceleration was then changed from 3.0 to 6.0 m/s^2.

After that change, the designer reported that the test felt better and supplied one Preset B keyboard log: 35 km/h in 12.983 s; marker 2 crossing 62.335 km/h at 27.583 s; brake onset 4.587 km/h, longitudinal stop 0.509 m, heading -165.120°. That stop was from near rest, so it does not measure a high-speed braking distance. No new gamepad or Preset A log was supplied for the 6.0 m/s^2 rate.

These scene logs were recorded while floor contact replaced simulated speed with the tick's average velocity, approximately halving acceleration and braking. They remain historical impressions, not measurements of the configured rates. Floor contact no longer does that; obstacle collisions still reduce speed. Configured full braking stays 6.0 m/s^2, so the next run will feel stronger than the approved post-change session.

Preset B remains the provisional preferred starting preset from these historical constant-acceleration runs. The torque-curve revision requires a new keyboard/gamepad comparison; the earlier logs do not validate it. Joystick axes and Joy5/Joy6 remain unverified. On 2026-12-07 the designer explicitly deferred that check because of technical issues. Preset A is no longer a required comparison; Preset B is the accepted handling preset. This change stays active until its pre-archive review is done.
