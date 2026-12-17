## Why

Flat-ground handling has provisional keyboard/gamepad approval, but does not establish how the VT drives over hills. A bounded terrain experiment will resolve ground-contact, uphill/downhill response, and shoreline-limit uncertainties before adding LAN complexity.

## What Changes

- Add a prepared original Terrain3D landscape to the movement experiment: retain the flat four-marker lane, place progressively steeper hills beside it, and provide a flatter route to a beach and open water about 1-2 km ahead of the initial position.
- Keep the VT upright while following terrain height. Add uphill slowing, downhill acceleration, and gravity-driven coasting/rollback in Neutral; sufficient braking holds it still.
- Use a provisional 45-degree maximum climbable slope, inclusive. Add uphill deceleration increasing linearly from zero at 30 degrees to 1.5 m/s^2 at 45 degrees, in addition to gravity. Block climbing beyond 45 degrees while allowing steering away or reversing downhill.
- Add visual water with a provisional 2 m permitted depth. Block deeper entry while allowing retreat; no buoyancy or water drag.
- Preserve the flat-ground handling reference, standard controls, reset, markers, and bootstrap launch path. Provide terrain diagnostics and a repeatable playtest.
- Prepare an editable landscape and beginner sculpting instructions after the initial course works.
- Provide original synthesized motor audio on both driving courses, with a quiet pulsing idle, gear-relative pitch and volume, and a bounded overspeed cue.
- Reduce repeated terrain probes while maintaining footprint and sweep coverage, display FPS, and measure rendered performance separately from handling approval.
- Model one average VT with decimal torque rating 10.0/20, mass 10.0 and 100 km/h reference top speed. Scale propulsion and speed limits by torque relative to mass, and provide low-gear pulling reserve for climbing. No vehicle selector or claim of reproducing a proprietary formula.
- Support the existing 64-byte CockpitLEDFade joystick in both courses with guided calibration, independent pedals, absolute gear selection and safe reconnection.
- Non-goals: tilt, balance, fallovers/recovery, suspension, leg/wheel animation, advanced terrain art/foliage, swimming, hydrodynamics, networking, firmware changes, LED output, or engine/framework upgrades.

## Capabilities

### New Capabilities

- `terrain-driving-course`: Prepared editable terrain, beach/water boundaries, upright terrain contact, slope forces and climb limits, and observable terrain evaluation.

### Modified Capabilities

- `vehicle-movement`: accept sequential shifts at any speed or direction on both courses. An opposing gear automatically slows motion to zero at a minimum net 6 m/s² and permits departure under throttle, including held throttle. Preserve same-direction shifts, keyboard/gamepad mappings and other flat handling. Replace the provisional combined cockpit axis with calibrated controls and accept direct lever changes under the same drivetrain rules.

## Impact

- Presentation: movement scene/course construction, collision integration, camera, HUD, spawn/reset, terrain data and water presentation.
- Simulation: extend pure movement calculations with terrain-derived inputs and shared moving direction changes; preserve other flat reference handling. Input commands stay device-independent; networking remains unimplemented.
- Dependency candidate: Terrain3D `v1.1.0-stable`, including matching C# bindings. Its [release notes](https://github.com/TokisanGames/Terrain3D/releases/tag/v1.1.0-stable) explicitly support Godot 4.5-4.8+, covering the project's 4.7.2 baseline. [Renderer documentation](https://terrain3d.readthedocs.io/en/stable/docs/platforms.html#compatibility) supports Compatibility rendering. This is upstream compatibility evidence, not a local binary, rendering, or collision test.
- Review the pinned distribution's MIT notices and individual asset licenses before vendoring. Use original terrain and simple materials rather than assuming demo-asset licensing.
- Update setup, movement launch/playtest instructions, and MVP plan during implementation to distinguish this bounded terrain experiment from deferred complex terrain. No dependencies or gameplay code are installed by this proposal.
