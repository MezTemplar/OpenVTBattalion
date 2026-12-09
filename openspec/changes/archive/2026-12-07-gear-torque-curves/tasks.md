## 1. Confirm the proposed tuning

- [x] 1.1 Record designer approval of the concrete curve knots, zero-propulsion bands, and propulsion-minus-resistance semantics in the design before code changes; an explicit request to implement this proposal counts as approval.
- [x] 1.2 Reconcile the active movement-feel-experiment spec/design with nominal rather than constant acceleration, curve-based bounds, and first-gear launch followed by moving shifts; preserve previous playtest records and unresolved hardware tasks.

## 2. Implement gear-dependent propulsion

- [x] 2.1 Add the small immutable gear curves and continuous speed-ratio interpolation in the pure simulation layer, retaining existing gear limits and nominal tuning exports.
- [x] 2.2 Integrate net propulsion against passive resistance with safe zero-rate, rest, cap, and curve-boundary behavior; support slow second-gear launch, high-gear bogging, and downshift recovery without instantaneous velocity changes.
- [x] 2.3 Keep braking, Neutral, overspeed recovery, turning, input parity/loss, and direction-change rules unchanged; update directly affected scene tuning/help text without adding RPM state or a new HUD system.

## 3. Automated verification

- [x] 3.1 Replace constant-acceleration/all-gears-launch assumptions in existing movement checks with focused first/second/Reverse launches, gear-3/4/5 rest and residual-motion cases, interpolation/band boundaries, and early-shift/downshift recovery cases for both presets.
- [x] 3.2 Verify speed caps from useful starting bands, partial-pedal negative and zero net balance without reversal or nonfinite states, and preserved brake priority/overspeed behavior; run dotnet run --project .\tests\simulation\MovementChecks.csproj.
- [x] 3.3 Run nontrivial aligned ten-second trajectories at 30/60/120 Hz for both presets, including knot crossings and early shift/recovery; assert existing speed/position/heading tolerances and exact gear parity rather than testing a stationary gear-5 trajectory.
- [x] 3.4 Build the game, perform Godot 4.7.2 .NET headless import and movement-scene startup using GODOT4, and run strict noninteractive OpenSpec validation; record what was actually performed.

## 4. Documentation and human evaluation

- [x] 4.1 Update the setup guide and directly related project status documentation with nominal references, proposed gear behavior, launch/moving-shift procedure, and historical-versus-new playtest evidence.
- [ ] 4.2 Have the designer compare both presets with keyboard/gamepad using the revised marker exercise and launch/bogging/recovery probes; record build, controls, actual shift speeds, acceleration/stopping observations, and handling impressions. Left unchecked at archive: Preset B keyboard and gamepad evidence is recorded and accepted. On 2026-12-07 the designer dropped further Preset A comparison and the isolated probes.
- [x] 4.3 Record provisional acceptance or requested curve adjustments and review archive readiness without claiming cockpit-controller verification or automatically archiving either active change.
