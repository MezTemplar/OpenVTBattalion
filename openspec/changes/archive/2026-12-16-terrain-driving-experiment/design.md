## Context

The movement experiment builds its flat course and upright CharacterBody3D in C#. Pure movement state currently stores X/Z, signed speed, heading, turning rate, and gear. It has no terrain-height or grade input. Existing floor-contact correction deliberately preserves simulated speed because replacing it with average slide velocity previously halved acceleration/braking.

The designer selected terrain driving as the next experiment, before LAN: a flat marker lane, increasingly steep hills beside it, and a flatter beach route extending about 1-2 km ahead. This is a bounded exception to deferred complex terrain, not an expansion into a large production map.

## Goals / Non-Goals

**Goals:** editable original terrain; upright ground following; uphill slowing and downhill acceleration; Neutral rollback and brake holding; recoverable steep-slope and deep-water boundaries; preserve flat-ground tuning and standard controls.

**Non-Goals:** tilt, balance/fallovers/recovery, suspension, sideways sliding simulation, airborne handling/jumping, water physics/drag, advanced art/foliage, LAN, controller diagnostics, or engine/framework upgrades.

## Decisions

### 1. Pin Terrain3D 1.1.0, with a local integration gate

Use `v1.1.0-stable` and its matching typed C# bindings rather than nightly builds or string-based reflection throughout game code. Keep Godot 4.7.2 / net8.0 and Compatibility rendering unchanged. The [release notes](https://github.com/TokisanGames/Terrain3D/releases/tag/v1.1.0-stable) support Godot 4.5-4.8+; [platform documentation](https://terrain3d.readthedocs.io/en/stable/docs/platforms.html#compatibility) supports this renderer. These establish upstream eligibility only. First verify extension loading, bindings, rendering, and collision locally in a small scene. Stop and report a blocker if that gate fails; do not silently upgrade the engine or replace the terrain library.

Keep required MIT notices and review the actual distribution and any reused shader separately. Terrain3D includes an ocean mesh/example shader, but a simple original water surface is sufficient if the bundled example requires unsuitable renderer features or additional asset licenses. Do not include the demo landscape or textures by default.

### 2. Author a bounded editable course, not runtime-only scenery

Store a prepared original heightfield as Terrain3D regions, with simple original materials and explicit land beyond the playable boundary. Preserve the existing start at x=30 m, facing -Z, four marker dimensions/spacing, and flat measurement lane. Extend a flatter route to a beach 1-2 km ahead; put hill tests alongside it. Include labeled gentle, moderate, near-limit, and over-limit slopes and enough maneuvering space to retreat. Final dimensions and hill grades are preparation details, recorded with the course for repeatability.

Prefer stored editable terrain over regenerating it on every launch so beginner sculpting persists. If preparation uses a generator, keep its original source and document regeneration without overwriting edited terrain implicitly. Keep the old flat course selectable as a reference; preserve the bootstrap main-scene setting.

### 3. Terrain contact belongs to scene orchestration; forces stay numeric

Sample terrain height and normal in scene orchestration and pass finite, normalized terrain-derived values into pure simulation on the physics tick. The simulation must not reference Terrain3D, Godot nodes, or devices. Define signed speed as longitudinal ground-path speed and explicitly project travel onto the heading's ground tangent; account for horizontal versus ground-path distance in diagnostics. Flat inputs must retain the existing numeric trajectory and torque/brake semantics.

Keep yaw-only body orientation and the attached nose camera upright. Use CharacterBody3D contact, gravity, and suitable snapping for broad hills, with slope limits and blocked-normal checks rather than the current fixed normal-Y obstacle classification alone. Probe/validate support across the hull footprint when necessary; center height alone must not justify embedding the 6 m-wide hull in a steep incline. Do not forcibly teleport through obstacles to match height. Reset places the feet on valid dry flat terrain and clears velocity/commands.

Use Terrain3D dynamic collision initially, checking that generated collision covers the VT footprint ahead of the nose camera at maximum test speed. WorldNoise outside stored regions is visual only. Missing/hole/nonfinite support must stop unsafe travel with explicit feedback, never default to zero elevation or success-shaped ground contact.

### 4. Grade forces are additive; selected gears prevent opposing rollback

Project gravity along the heading's ground tangent to obtain signed longitudinal acceleration. Start with the existing scene gravity reference of 9.8 m/s^2; terrain gravity response remains provisional and subject to playtest. No new sideways sliding model is included. Turning changes the projected grade and can therefore change longitudinal drift.

Maintain brake priority over propulsion. Passive resistance and braking oppose motion; at rest, sufficient brake demand counters grade gravity without introducing sign-flip jitter. Neutral supplies no drive or automatic gear hold: gravity can cause downhill coasting and rollback when it exceeds resistance/braking.

The designer chose rollback only in Neutral. A forward gear holds at zero against backward rollback; Reverse symmetrically holds against forward rollback. Holding is an intentional provisional drivetrain constraint, not a full transmission simulation.

On 2026-12-16 the designer superseded the moving direction rejection on both courses. Accept every in-range sequential request immediately, regardless of speed or input source. While gear and velocity oppose one another, replace ordinary drive and overspeed recovery with at least 6 m/s² net deceleration. Compensate downhill gravity; uphill gravity and steep-grade slowing can help, and stronger braking takes priority without stacking. Split at the exact stop: held throttle can use remaining tick time without repeating the shift. Without unopposed throttle, retain a direction-change hold even when gravity favors the newly selected gear. Neutral cancels slowing or hold. Show the gear and stopping/hold state on the HUD. No input mapping or hardware verification is implied.

Gear limits constrain propulsion, not gravity-driven downhill speed. Above the selected limit, suppress propulsion without an instantaneous speed clamp. Preserve existing non-stacked overspeed recovery on flat ground; on slopes include grade gravity in the resulting acceleration, allowing it to overcome recovery. Braking slows the VT when its requested deceleration exceeds the net downhill force. Integrate transitions at zero and gear limits explicitly, with focused 30/60/120 Hz checks rather than assuming a final clamp is sufficient.

### 5. Boundaries block entry, not escape

Use a provisional maximum climbable slope of 45 degrees, inclusive. Block uphill traversal beyond it, not all movement on that surface: steering away, reversing, and downhill retreat remain available. Do not introduce autonomous steep-slope sliding in this change. Use approach direction and contact geometry to avoid an invisible all-direction lock.

For uphill longitudinal travel, add deceleration of `1.5 * clamp((abs(grade) - 30) / 15, 0, 1)` m/s^2 on top of gravity and resistance/braking or overspeed recovery. Apply it only when signed speed and signed grade indicate uphill travel, including Reverse. Keep downhill travel, Neutral rollback and selected-gear holding unchanged. Surface slope governs entry blocking; longitudinal grade governs forces, including on diagonal approaches. No flat tuning or gravity change is implied.

Use one documented water-surface elevation and depth = water elevation minus terrain support elevation. Permit entry to 2 m depth inclusive, provisionally, and block travel that increases depth beyond it. Test the transition along the swept movement/footprint, not just after arrival, so a high-speed tick cannot skip the limit. Keep retreat from an over-depth position possible after edits. Visual water does not change propulsion, braking, or add buoyancy. Display why movement was blocked.

### 6. Preserve input and isolate evaluation

Keep keyboard/gamepad mappings and shared input-loss clearing. F3 prefers an unmapped Teensy; F4 cycles raw devices separately from the gamepad. Capture steering center and asymmetric travel, middle brake and right accelerator independently instead of guessing Godot axis indices from Windows Z/Rx/Ry. Store validated JSON under `user://` by hashed GUID/name; identical devices sharing both identifiers share a profile. On loss, disarm and wait for the same identity or explicit device selection. Accept a held detent after controls return to rest. Poll raw buttons 39–45 for R/N/1–5, not shift edges. Conflicting or missing detents cut throttle without selecting Neutral.

A Windows Godot probe saw a mapped XInput pad and an unmapped Teensyduino Serial/Keyboard/Mouse/Joystick with button 41 held. A scene probe confirmed F3 selected the Teensy, displayed lever 1 and began setup with no driving demand. The 26 numeric checks and 20 engine groups do not establish physical axis travel, all detents or reconnect behavior. Networking remains unimplemented. Add height, slope, water depth, ground contact, selected course, and boundary feedback to the existing HUD/logs. Distinguish ground-path distance from the existing longitudinal stopping measurement.

## Risks / Trade-offs

- Upright tall box can snag or visually intersect hills -> Broad smooth hill geometry, footprint contact checks, collision inspection, and human playtesting; do not conceal this with teleportation.
- Full gravity may overwhelm low gear propulsion on modest slopes -> Record stall/climb grades and braking observations; tune only with designer approval, without retuning the flat reference silently.
- Terrain sliding velocity can corrupt approved acceleration -> Keep endpoint simulated speed separate from per-tick average displacement; only reconcile actual blocking contact, with a flat scene regression.
- Native binaries, shader features, collision coverage, or C# wrappers may fail locally -> Compatibility gate before course work; preserve baseline versions and report exact failures.
- New downhill/Neutral behavior crosses zero and gear-limit boundaries -> Focused integration tests and physics-rate comparison; reject invalid numeric input explicitly.
- Terrain edits can invalidate spawn or boundaries -> Validate spawn/support, provide feedback, and document a recoverable reset workflow.

## Migration Plan

Implement only after proposal review. Verify the pinned dependency first, preserve the flat reference, then add numeric slope behavior, terrain contact, course, and boundaries. Update README, setup/playtest instructions, and MVP plan to describe implemented versus unverified work. Rollback of this feature is selecting the retained flat reference and reverting only the feature's own changes; no unrelated work is removed.

## Implementation Evidence and Decision Gate

The pinned dependency passed local Windows x64 Godot 4.7.2 .NET loading, typed C# height access, CharacterBody3D contact, and inspected OpenGL Compatibility rendering. The simple fixture uses an original constant-height region, not demo terrain. The game builds with zero errors and 85 warnings from unmodified upstream nullable annotations. Bootstrap import/startup remains successful.

The pure grade implementation passes 21 numeric checks including existing flat regressions and 30/60/120 Hz grade trajectories, and is connected to the selectable terrain movement scene through terrain-derived inputs. Grade overspeed uses the stronger of braking or automatic recovery, never their sum; sufficient braking can therefore overcome downhill gravity without changing flat recovery.

At the provisional 9.8 m/s^2 gravity, first-gear rest launch ceases above approximately 3.803 degrees in A and 6.445 degrees in B. These are propulsion thresholds, not the 30-degree traversal boundary. Steeper hills will primarily test momentum, downhill behavior and escape rather than uphill launches. The designer confirmed keeping gravity 9.8 m/s^2, gentle climb hills, and steeper momentum/downhill tests. No flat tuning has changed.

The stored original course contains 27 regions of 256 m, covering x=-256..512 and z=-2048..256. Inland height is 6 m. Hill entries at x=180, z=-(80+200*i) use 2/5/10/29/30/31-degree ramps; the x=30 beach route descends 12 m from z=-1400 to -1800. Water elevation is 0 m. Original height/color formulas are retained in PrepareTerrainCourse; generation into a fresh directory passes without overwriting the stored course. The water uses an original opaque blue StandardMaterial3D, not a bundled ocean shader.

Native startup exposed an initialization dependency: the terrain scene must set region_size=256 before data_directory. The reverse order crashed this local native extension; the preserved ordering passes subsequent launches. Contact must use Terrain3DData.GetSurfaceHeight (interpolated rendered/collision surface), not raw/floored GetHeight. The raw samples caused clearance/yaw queries to overlap beach collision and snag. Contact now probes the rotated 6 m footprint at 0.5 m spacing and sweeps translation/rotation in <=0.25 m equivalent increments; clearance covers both current/target support and movement remains collision-swept. Over-limit slope approach uses center translation so stationary steering away is not mistaken for uphill movement.

The engine fixture passes 14 groups with exit 0: flat endpoint/contact regression, 29.9/30/30.1-degree boundaries and over-steep escape, inclusive 2 m footprint depth/high-speed crossing/retreat, missing/hole/nonfinite support, independent edited-region save/reload, dry spawn, terrain flat trajectory, gentle hill contact, resets, and actual 100 km/h seam/marker/water scenarios. One seam group is repeated, not a distinct scenario. The actual beach boundary stopped near x=30,z=-1663.60 with every checked depth <=2.001 m. Fixture relocations establish test starting states, not collision-safe gameplay teleportation. Manually stepped fixtures disable automatic physics again after Reset or P, which intentionally re-enable production processing.

The designer subsequently reported obstacle contact at the labeled 2-degree hill. The expanded straight-entry case starts before the ramp at x=180,z=-60 and runs 1800 ticks, crossing z=-125 without obstacle feedback. After rebuilding and restarting the scene, the designer confirms Keyboard/preset A traverses the hills in sequence through 30 degrees, then stops at the 31-degree hill as expected. Supplied output records the uphill boundary near x=192.23,z=-1077.77 and subsequent Reverse travel/braking. The initial failure's exact cause was not reproduced; this retest is hill-specific human evidence, not full terrain acceptance or gamepad verification. Collision diagnostics record the first blocked tick's position, heading and lift/travel/rotation stages without repeated per-tick logging.

Current build/import/bootstrap smoke and preparation pass with 0 build errors and 85 upstream nullable warnings. VS Code reports no errors. Numeric checks do not establish contact; engine checks do not establish human handling, full-course appearance, beginner editor workflow or hardware performance. Discrete probes are not exhaustive continuous coverage of arbitrary sculpted spikes/holes. Human keyboard/gamepad terrain evaluation, editor sculpt/save/reopen verification and designer acceptance remain pending; do not archive yet.

The designer subsequently supplied a preset-B gamepad run, including shifts, Reverse/braking and the expected 30-degree uphill boundary near x=175.16,z=-1077.40. The same log exposes unresolved obstacle feedback at x=152.35,z=-102.10, heading about 32 degrees, with a 2-degree terrain lift normal and blocked rotation, and terrain contact during retreat near x=175.04,z=-1076.60. This is actual gamepad evidence, not a clean terrain-contact pass or complete scenario acceptance. At the designer's request, both driving scenes now start with accepted B; the optional stopped-only A/B toggle remains. The engine fixture compares default scene trajectories against B directly and no longer switches to B before its maximum-speed checks. No torque curves, gravity or boundaries are retuned.

Default-B validation passes: build with zero errors and 85 upstream nullable warnings, no VS Code diagnostics in the changed scripts, all 14 engine fixture groups with exit 0 (including straight hill entry and maximum-speed checks without P), strict OpenSpec validation and diff whitespace checks. The angled gamepad contacts remain unresolved; the straight automated case does not cover them.

The next preset-B gamepad report shows the same failure at x=183.35388,z=-696.8969, heading about 2.22 degrees, with a 29-degree lift normal and blocked rotation. Starting an engine regression at that hill with a seeded 1 cm floor overlap reproduced terrain-normal lift contact, blocked yaw and zero travel in the old path. This establishes a recovery failure, not the exact initial trigger of every intermittent overlap.

The upward lift now retries collision-swept separating floor contacts within the body's existing MaxSlides budget, checking that the required height was actually reached. A nonseparating obstruction or incomplete recovery still blocks; no terrain collider is ignored and no height teleport or tuning change is introduced. Clearance also includes the proposed yaw footprint at the current position before horizontal travel, important during retreat. The fixture passes 18 groups: the previous cases, angled 29-degree recovery/traversal, angled 2-degree Reverse/steering recovery, a real ceiling blocking lift, and a third seam pass (two repeated seam groups). Build passes with zero errors and 85 upstream nullable warnings. Fresh gamepad retesting, the initial overlap trigger, and full human/editor acceptance remain pending.

### Human recovery retest - 2026-12-09

The designer reports the yaw fix worked on this retest, without premature hill stops before the 31-degree hill, and acceleration/deceleration behaved as planned on both mouse/keyboard and gamepad using preset B. Neither supplied log contains obstacle-contact feedback. Keyboard reaches the 30-degree uphill boundary at x=171.41,z=-1077.54, then records Reverse travel/braking; gamepad reaches the same boundary at x=180.35,z=-1077.60. Keyboard also reaches the 2 m deep-water boundary near x=25.61,z=-1663.45..-1663.48 and subsequently records Reverse travel/braking. This is successful human retest evidence, not proof that an intermittent issue can never recur. The gamepad excerpt ends at the hill boundary and does not establish gamepad water/retreat coverage. Full hold/rollback/overspeed/reset coverage and beginner sculpt/save/reopen verification remain unconfirmed; do not archive yet.

The designer subsequently reports successful slope hold, rollback and overspeed checks, followed by completed reset checks from both a hill and water with no unintended movement. These additional reports do not specify input-scheme coverage. Reset is now human-verified to the reported extent; editor sculpt/save/reopen verification and final acceptance remain pending.

### Editor/runtime background mismatch - 2026-12-15

The designer reports mountains visible after saving/reopening the editor scene but absent when running it with F6, while original hills remain visible. Inspection finds the scene material has World Background = Noise, whereas BuildCourse unconditionally set None. Saved heightmap pixel scans show only the original raised hills; recently saved additional regions are flat. The designer is unsure which tool created the mountains, so this establishes a background-setting mismatch rather than proof of lost sculpt edits. Runtime now preserves the authored background setting. Noise outside stored regions remains visual-only and does not bypass missing-support checks or create collision. Beginner instructions distinguish background scenery from sculpted drivable terrain; visual retest and final acceptance remain pending. User scene/region edits are preserved.

### Organic terrain and revised climb response - 2026-12-15

The designer confirms editor-created organic hills are traversable, then requests a less restrictive boundary. The confirmed decision allows 45 degrees and blocks only above it, with additional uphill deceleration ramping linearly from zero at 30 degrees to 1.5 m/s^2 at 45 degrees. The original labeled 2/5/10/29/30/31-degree hills and all user-authored scene/region edits remain untouched; the 31-degree hill is no longer an over-limit test. Use sculpted slopes around 45 degrees for the new human boundary check. Previous 30-degree-limit playtest evidence remains historical, not acceptance of the revised behavior.

Validation: 22 numeric groups pass, including exact additional deceleration at 29.9/30/37.5/45/46 degrees, both travel signs, braking/overspeed, unchanged downhill travel, zero-speed hold/rollback, and 30/60/120 Hz steep-grade trajectories. All 18 engine groups pass, including 44.9/45/45.1-degree boundary edges and downhill/yaw escape. The game builds with zero errors and 85 upstream nullable warnings; VS Code reports no errors in changed code. Runtime background preservation was independently verified as authored=2/runtime=2 at scene startup. Human acceptance of revised steep-slope handling remains pending.

### Performance and single reference VT - 2026-12-16

The designer reported roughly 4 FPS even stationary in a separate terrain F6 window. The old stationary path normally evaluated 1,018 points per tick (four 170-point samples plus 338 swept queries). Bind terrain data once; sample all 169 positions once per distinct required footprint, using the center already in the grid. Carry probe heights in tick-local stack storage to check water descent and evaluate climb direction in the same traversal. Keep the 0.5 m spacing, 0.25 m sweep subdivision, per-tick refresh, obstacle sweeps, yaw clearance and re-sampling after an unexpected final pose. No cross-tick terrain cache or changes to edited assets.

Local standalone idle measurements: 1280×720 Compatibility, VSync off, fixed 60 simulation steps/s, 20 warmup and 90 measured frames. Rendered elapsed time averaged 25.99 ms/frame before, 5.54 after contact changes and 5.61 after drivetrain changes. Baseline disabling driving physics measured 1.60 ms/frame. Headless before/after contact changes: 19.98/3.83 ms per step. Separately, normal timing with VSync requested after two seconds of warmup gave about 239 rendered FPS and 300 physics ticks in five seconds at idle. These are local measurements, not editor F6, driving or human results. Target smooth 60 FPS; use the HUD to retest stationary, turning and moving.

The corrected designer values are torque 10.0 on a 20-point scale, mass 10.0 in game units, reference speed 100 km/h. The 14.5 example is not the default. This is an original provisional model: ratio = torque / mass; multiply nominal propulsion and pulling ceilings by the ratio and gear speed limits by its square root. At ratio 1 the flat B trajectory is unchanged. No selector or original formula is assumed.

First and Reverse can draw up to 90% of opposing grade gravity as extra full-throttle pull, limited by a total capacity of (5.7 - 1.55r) times the ratio in m/s², where r is speed divided by effective gear limit. Second has a lower capacity of (4.0 - 0.8r) times the ratio. Never reduce the nominal curve merely because the reserve is exhausted. Higher gears use nominal curves alone. Throttle scales total pull; no reserve in Neutral, braking, downhill drive or overspeed. Existing grade gravity, resistance, 30-45-degree ramp, 45-degree boundary, rollback and brake priority remain. A permissible slope need not be climbable from rest.

This supersedes the old 3.8/6.4-degree launch estimates. At 30/60/120 Hz the reference first gear reaches 3.535 km/h after 10 seconds on 30 degrees. All 23 numeric groups and 19 engine groups pass including actual stored-hill restart, second-gear stall and downshift recovery. The fixture timeout was extended to 135 simulated seconds for the added sequence. Human performance and handling acceptance remain pending.

### Motor audio - 2026-12-16

The designer selected a low mechanical rumble with a subtle pulse and faint turbine whine. Generate a two-second mono PCM loop once per driving scene from original integer-cycle oscillators; no imported recording, additional dependency or change to audio licensing. A single non-spatial player belongs to the scene. Render updates read actual speed magnitude divided by the effective gear limit, never feeding back into driving. Neutral and rest target 1× pitch and -28 dB; the limit targets 2× and -13 dB. Up to 25% overspeed adds up to another 10% of rated pitch without raising gain. A 120 ms exponential response smooths changes without restarting the loop. Headless checks verify playback state and response, not listening quality.

### Motor loop correction - 2026-12-16

The designer tried both courses, reported good handling and liked the motor tone except for a quiet click that sped up with the motor. Native mixed samples exposed a spike at wrap despite continuous source PCM. Copy eight opening frames after the unchanged loop endpoint to supply interpolation lookahead. At 44.1 kHz output and 2× pitch, peak absolute second difference near wrap fell from 1.093 to 0.00113. The native regression checks 1×, 1.25×, 1.6×, 2× and 2.2×. No oscillator, gain, pitch curve or handling changes. The designer confirmed on retest that the popping sound was gone.

## Open Questions

- Gravity is confirmed at 9.8 m/s^2; do not silently retune it or flat handling.
- Further handling revisions require recorded decisions and evidence.

## Final acceptance (2026-12-16)

The designer accepted both courses after the revised keyboard/gamepad checklist, superseding earlier pending notes. The 45-degree inclusive limit, 30–45-degree slowing ramp and 2 m water limit are accepted for this experiment. Sculpted hills produced uphill slowing, downhill acceleration and successful Reverse escape. First-gear crawl and recovery from second worked. The designer observed approximately 230 FPS on both courses, not a controlled benchmark. Follow-up: make key HUD readings easier to find. Physical cockpit checks are recorded separately in task 10.4.
