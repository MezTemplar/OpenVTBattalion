## Context

The local movement experiment is implemented in this worktree but unarchived. Its pure C# model applies a constant acceleration reference in every drive gear. Preset B was preferred in earlier keyboard/gamepad playtests; those results predate torque curves. See [proposal](proposal.md) and [requirements](specs/gear-torque-response/spec.md).

The designer approved gear-dependent launch/bogging behavior and selected 1.5 m/s^2 as a nominal reference, with different gear means permitted. On 2026-12-07, `/opsx-apply gear-torque-curves` approved the concrete knots, zero bands, and propulsion-minus-resistance semantics below for implementation. They are original provisional tuning, not measured handling constants.

## Goals / Non-Goals

**Goals:** Meaningful manual shifts, strong first-gear launch, sluggish second-gear launch, no launch in gears 3-5, smooth early-shift penalties, and testable physics-step behavior.

**Non-Goals:** Physical engine RPM/inertia, clutch simulation, engine failure/restart, audio, automatic shifts, VT selection, networking, terrain simulation, new input mappings, or engine/framework changes.

## Decisions

### 1. Approximate engine operating range with normalized speed

For a selected drive gear, compute `r = clamp(abs(speed) / gearSpeedLimit, 0, 1)`. Linearly interpolate that gear's multiplier `M(r)` between the following knots. Neutral never evaluates a drive curve. Reverse uses speed magnitude and drives in the existing reverse direction.

| Gear | Proposed knots `(r, multiplier)` | No-propulsion band | Existing top speed |
|---|---|---|---|
| R | (0, 0.90), (0.50, 0.75), (1, 0.55) | None | 15 km/h |
| 1 | (0, 0.90), (0.50, 0.72), (1, 0.53) | None | 10 km/h |
| 2 | (0, 0.35), (0.15, 0.40), (0.50, 0.70), (1, 0.70) | None | 20 km/h |
| 3 | (0, 0), (0.20, 0), (0.40, 0.50), (0.57, 0.96), (1, 0.96) | 0-7 km/h inclusive | 35 km/h |
| 4 | (0, 0), (0.15, 0), (0.40, 0.45), (0.60, 0.72), (0.70, 0.78), (1, 0.78) | 0-7.5 km/h inclusive | 50 km/h |
| 5 | (0, 0), (0.18, 0), (0.30, 0.45), (0.40, 1.15), (0.50, 2.00), (1, 2.00) | 0-18 km/h inclusive | 100 km/h |

Gear-dependent curves are necessary: a single curve of `r` would give identical launch multipliers to every gear. Broad low-speed zero bands prevent epsilon-sized residual velocity from enabling high-gear launch. Nonzero endpoint torque permits reaching and holding the existing speed caps, rather than approaching them asymptotically.

Keep these small immutable numeric curves in the pure simulation layer. Do not introduce Godot Curve resources, a generic drivetrain framework, or mutable per-device physics. Retain the existing nominal acceleration exports; document their changed interpretation. Curve knots can be tuned in the single simulation definition without adding scene exports for every knot.

Alternative: a physical engine/clutch model offers richer behavior but needs unsupported RPM, mass, gearing, and clutch assumptions. Defer it; the normalized ratio is an operating-range proxy, not measured RPM.

### 2. Balance propulsion against existing passive resistance

In the accelerator-only, in-limit drive branch:

`grossPropulsion = accelerator * nominalAcceleration * M(r)`

`netAcceleration = grossPropulsion - Resistance`

Nominal acceleration remains A=1.0 and B=1.5 m/s^2; resistance remains 0.25 m/s^2. Positive net acceleration increases speed magnitude toward the selected cap; negative net acceleration reduces magnitude toward rest without reversing. Zero net acceleration holds velocity. At rest a negative result holds rest. Full accelerator therefore cannot launch gears 3-5; weak torque permits genuine speed loss, not merely slower positive acceleration.

For B at rest, retuned net accelerations are R=1.10, gear 1=1.10, gear 2=0.275, and gears 3-5=0 m/s^2. A's gear-2 net launch is still positive at 0.10 m/s^2. Do not snap away this slow launch using the stopped threshold. Small pedal demand can be insufficient to launch, which is intentional. Preset B's in-gear curves are shaped so a full-accelerator shift at each gear limit reaches the next limit in about 3.5, 3.5, 3.5, 4.5, and 5.1 seconds. Gear 5 stays at the twice-nominal bound from 50 to 100 km/h; that is as close to 5 seconds as the bound allows. A 40 km/h entry into gear 5 still accelerates above 1.0 m/s^2. Preset A uses the same curves and is therefore slower; it is not the original-game timing target.

This is a scoped change to resistance during propulsion, not new brake stacking. Brake demand still excludes all propulsion and uses the existing brake branch without added resistance. Neutral/no pedals and overspeed recovery retain their existing independent rates and stopping semantics. In particular, overspeed recovery remains 3.0 m/s^2, including its existing brake boundary split; ordinary full braking remains 6.0 m/s^2.

Alternative: apply resistance only when torque is exactly zero. That produces an abrupt slowing discontinuity at the dead-band edge and prevents weak nonzero propulsion from causing bogging. Continuous net-force balance is preferred.

### 3. Preserve smooth integration and shift rules

Select the accepted gear first, then evaluate its curve against current speed. Shifts change subsequent acceleration, never instant velocity. No automatic shifting, queued drive-direction changes, or new engine-stall state is introduced. Existing stopped-threshold direction gating remains in effect.

Retain pure calculations and physics-tick orchestration. Integrate the speed-dependent branch with a bounded method that satisfies the existing step tolerances; split/clamp cap and rest crossings and handle zero rates explicitly. The existing constant-rate Ramp cannot simply receive a zero rate because an already-reached target would create a zero divided by zero. Avoid nonfinite states and premature stopped-threshold cleanup during successful launches.

At the provisional limits, shifts 1-to-2 at 10, 2-to-3 at 20, 3-to-4 at 35, and 4-to-5 at 50 km/h enter useful propulsion bands for both presets. Entering gear 5 somewhat early, around 40 km/h, remains a useful pull rather than a stall. A premature 2-to-3 shift at 5 km/h enters gear 3's zero band and slows at 0.25 m/s^2. Downshifting back to a launch-capable/useful gear recovers propulsion when otherwise allowed.

Input adapters and command parity remain unchanged. Networking remains unimplemented. Presentation only needs directly related tuning/help text changes; no RPM gauge or new HUD system is required.

### 4. Replace misleading tests and exercise instructions

Existing checks launch gear 5 from rest and require every gear to reach its cap from rest. Replace those assumptions with launch, band, and correctly initialized speed-cap cases. The 30/60/120 Hz trajectory must actually accelerate and cross curve knots, not pass trivially because it starts stationary in gear 5. Exercise both presets and at least one early shift with recovery.

Update the manual procedure to launch in first gear and shift while moving, rather than preselect N-1-2-3 at rest. Record onset speeds, actual shift speeds, acceleration time, stopping observations, and impressions on keyboard/gamepad. Include isolated gear-2 launch and stationary gear-3/4/5 attempts, plus an early shift and downshift recovery. Prior qualitative B approval remains historical, not approval of these curves.

## Risks / Trade-offs

- High gears can feel stuck without feedback -> Document shifting down; preserve visible speed/gear information and test recovery.
- Curve values may be too strong or sluggish -> Treat all knots as proposed starting tuning and require fresh human evidence.
- Step-size error at knots or zero net acceleration -> Test nontrivial trajectories at 30/60/120 Hz, near band boundaries, rest, and caps.
- Speed ratio is not physical RPM -> Label it as a torque approximation; do not claim fidelity to original-game internals.
- Overlapping active specs can disagree -> Reconcile the original movement change's constant-acceleration scenario, tuning interpretation, bounds, and exercise during implementation; preserve its historical evidence and unchecked hardware tasks.

## Migration Plan

1. Approve these concrete provisional knots and resistance semantics before implementation.
2. Apply to the existing movement experiment, adjust affected tests/docs and reconcile its pending spec; do not archive either change automatically.
3. Run focused checks, game build, headless import/startup, and strict OpenSpec validation. Record human evaluation separately.
4. If playtests reject the behavior, revise the curve tuning through recorded feedback. A rollback restores the prior constant-acceleration branch and dependent tests/docs together without discarding unrelated worktree changes.

## Open Questions

- Curve strengths and dead-band thresholds are approved for implementation, not yet accepted through playtesting.
- Handling quality remains unknown until keyboard/gamepad playtests. No cockpit-controller verification or hardware deferral is implied.

## Implementation and verification evidence

Implemented in the existing isolated `opsx-apply` worktree, without committing or archiving either change. The pure model uses the specified piecewise-linear curves with midpoint propulsion substeps no longer than 1/120 s; speed is constrained at rest and the gear cap. Opposing residual motion after an allowed near-rest direction engagement coasts to zero before propulsion begins. Existing brake/coast/overspeed branches remain separate. The HUD labels nominal tuning, and the existing observation logger now records accepted shifts and their onset speeds.

Performed during this apply:

- `dotnet run --project .\tests\simulation\MovementChecks.csproj`: 15 checks passed. Both presets cover first/second/Reverse launch, high-gear rest/residual-motion bands, interpolation/continuity, useful and premature shifts, recovery, caps, and partial-pedal balance. Existing brake, turning, direction, input-loss, and logical-parity checks passed.
- Ten-second launch/moving-shift and early-shift/downshift-recovery sequences at 30/60/120 Hz passed speed <=0.1 m/s, position <=1 m, shortest-angle heading <=1 degree, and exact gear agreement at corresponding one-second samples. The largest printed sampled position difference was 0.000224 m. The trajectories explicitly assert acceleration, bogging, and recovery so stationary motion cannot satisfy the test accidentally.
- VS Code `Build game` task succeeded against the unchanged net8.0 target after the final scene logging edit. No editor diagnostics were reported for the changed C# files.
- Godot 4.7.2 .NET headless editor import and explicit movement-scene startup (`--quit-after 3`) exited successfully; startup printed the movement-experiment-ready marker. This tests loading, not visuals or controller interaction.
- `openspec.cmd validate --all --strict --no-interactive`: all three items passed (both active changes and canonical project-foundation), with telemetry disabled for that command.

On 2026-12-07 the designer playtested the first torque curves with keyboard. The overall feel was more authentic, but upper gears were too punitive on a slightly early shift, and lower gears needed more acceleration. Original-game full-throttle pulls, shifting near each gear's maximum, were timed at 3.5, 3.5, 3.5, 4.5, and 5 seconds for gears 1-5. The supplied log includes a Preset B gear-1 pull that reached 10 km/h in 3.500 seconds, early gear-5 entries at 38.8-41.9 km/h that were immediately downshifted, and a 57.394 km/h stop over 42.230 m. Gamepad and a complete both-preset exercise were not recorded. That evidence requested a retune; it does not accept the revised curves.

Investigation found that floor slide contact replaced simulated speed with the physics tick's average velocity, halving both acceleration and braking in the scene. The pure model was therefore about twice as fast as the logged feel. Obstacle collisions still reduce speed; flat floor contact no longer does. Configured full braking remains 6.0 m/s^2. Do not treat logs from before the floor-contact fix as readings of the configured rates.

After the retune, 16 focused checks passed, including those pulls at 3.500, 3.475, 3.508, 4.533, and 5.058 seconds, a 40 km/h fifth-gear acceleration above 1.0 m/s^2, and the 30/60/120 Hz trajectories. The game build succeeded. Godot 4.7.2 .NET headless import and movement-scene startup printed the ready marker and exited 0. Strict OpenSpec validation passed. These are numeric and startup results, not a new playtest. ### Retuned keyboard Preset B session, 2026-12-07

The designer relaunched the movement scene and reported that it felt better. This was keyboard and Preset B only. No Preset A, gamepad, isolated second-gear launch, stationary high-gear, or deliberate bog-and-recover probe was logged. Build was the uncommitted `agents/opsx-apply` worktree; no new commit hash exists.

- 0 to 1 at 0.000 km/h, t=5.317 s; 1 to 2 at 10.000 km/h, t=9.367 s. Gear 1 pull: 4.050 s.
- 2 to 3 at 20.000 km/h, t=12.867 s. Gear 2 pull: 3.500 s.
- 35.0 km/h acceleration elapsed: 10.783 s.
- 3 to 4 at 35.000 km/h, t=16.700 s. Gear 3 pull from 20 km/h: 3.833 s.
- 4 to 5 at 48.690 km/h, t=20.833 s. Gear 4 pull: 4.133 s, shifted 1.3 km/h before the 50 km/h limit and continued to accelerate.
- Marker 2 crossing: 97.983 km/h at t=25.800 s, 4.967 s after the slightly early fifth-gear shift.
- Then downshifts while slowing: 5 to 4 at 80.455 km/h, 4 to 3 at 75.415, 3 to 2 at 71.275, and 2 to 1 at 66.775.
- Brake onset 99.895 km/h, longitudinal stop 105.144 m, heading 0.000°. Those downshifts were above the destination limits, so much of that stop used 3.0 m/s^2 overspeed recovery rather than the 6.0 m/s^2 brake. It is not a pure high-speed braking measurement. A straight 6.0 m/s^2 stop from 99.895 km/h would be about 64 m.

Gear 2 matched the 3.5 s figure. Gear 1 was 0.55 s slower and gear 3 was 0.33 s slower than the numeric targets. Fifth gear still pulled after a slightly early shift and reached about 98 km/h in 5.0 s. The designer did not request another curve change.

### Gamepad Preset B session and provisional acceptance, 2026-12-07

The designer then ran Preset B with a gamepad and said performance was even closer to the desired original-game pulls. They provisionally accepted Preset B. Preset A was not compared. No isolated bogging probe or cockpit-controller check was logged.

- 0 to 1 at 0.000 km/h, t=3.250 s; 1 to 2 at 10.000 km/h, t=7.017 s. Gear 1 pull: 3.767 s.
- 2 to 3 at 20.000 km/h, t=10.683 s. Gear 2 pull: 3.666 s.
- 35.0 km/h acceleration elapsed: 10.933 s.
- 3 to 4 at 35.000 km/h, t=14.533 s. Gear 3 pull from 20 km/h: 3.850 s.
- 4 to 5 at 46.537 km/h, t=18.017 s. Gear 4 pull: 3.484 s, shifted about 3.5 km/h before the 50 km/h limit.
- Marker 2 crossing: 99.520 km/h at t=23.383 s, 5.366 s after that early fifth-gear shift. The early shift still accelerated.

No stopping observation was supplied for this gamepad run.

### Archive readiness

Preset B is provisionally accepted for keyboard and gamepad. On 2026-12-07 the designer dropped further Preset A comparison and deferred cockpit-controller verification because of technical issues, not because the device was tested. This change is archived with that task incomplete. The movement experiment remains active for its own unresolved review. No cockpit-controller, LAN, or export claim follows from this acceptance.
