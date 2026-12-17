# Terrain Driving Course Specification

## Purpose

Define an editable driving course for evaluating VT handling on slopes and in shallow water, with reliable ground contact, recoverable boundaries and a flat reference for comparison.

## Requirements

### Requirement: Prepared editable terrain course

The movement experiment SHALL provide an original editable Terrain3D landscape containing the existing flat marker lane, progressively steeper hills beside it, and a flatter route to a beach and open water approximately 1-2 km ahead of the initial position. It SHALL retain a selectable flat reference course and the bootstrap launch path.

#### Scenario: Initial course layout
- **WHEN** the terrain course is launched
- **THEN** the VT starts on dry flat ground at the existing lane position, the four markers retain their dimensions and 200 m spacing, hills are accessible beside the lane, and a flatter route leads toward the beach ahead

#### Scenario: Editable original landscape
- **WHEN** the designer sculpts and saves terrain using the documented editor procedure
- **THEN** saved edits persist after reopening and running the course rather than being implicitly overwritten by generation

### Requirement: Verified terrain dependency integration

The implementation SHALL pin Terrain3D 1.1.0 stable and matching C# bindings, retain required third-party notices, and verify local extension loading, rendering, and collision without changing the Godot 4.7.2 / net8.0 baseline or Compatibility renderer.

#### Scenario: Integration gate
- **WHEN** the pinned terrain dependency is first integrated
- **THEN** local loading, C# access, rendering, and collision results are recorded separately from upstream support claims, and a failure blocks further integration rather than causing an unapproved engine or framework upgrade

### Requirement: Upright terrain contact

The VT SHALL follow valid terrain support on the physics tick while remaining upright with yaw-only orientation. It SHALL preserve obstacle collision and use a recoverable dry flat reset position.

#### Scenario: Crossing broad hills
- **WHEN** the VT traverses a supported climbable hill and returns to level ground
- **THEN** its feet follow ground elevation without forced obstacle penetration, its hull and nose camera do not tilt with the slope, and driving/steering controls remain available

#### Scenario: Invalid support
- **WHEN** proposed travel encounters missing regions, holes, or nonfinite terrain support
- **THEN** unsafe travel is blocked with explicit feedback rather than treating missing terrain as flat ground

#### Scenario: Reset
- **WHEN** reset is requested from a hill or shallow water
- **THEN** the VT returns upright to validated dry flat support in Neutral with velocity and stale input cleared

### Requirement: Grade-dependent movement with flat regression

Pure simulation SHALL accept terrain-derived grade inputs independently of Godot and input devices. Uphill gravity SHALL oppose travel and downhill gravity SHALL assist it. With flat terrain inputs it SHALL preserve existing torque curves, brake priority, gear rules, turning, and numeric regression tolerances.

#### Scenario: Uphill and downhill comparison
- **WHEN** matched moving states and logical commands are simulated on a flat grade, an uphill grade, and a downhill grade within the climb limit without blocking contact
- **THEN** longitudinal acceleration reflects gravity opposing uphill travel and assisting downhill travel compared with the flat reference

#### Scenario: Progressive steep uphill slowing
- **WHEN** the VT travels uphill on a longitudinal grade between 30 and 45 degrees in either forward or Reverse travel
- **THEN** additional deceleration increases linearly from 0 m/s^2 at 30 degrees to 1.5 m/s^2 at 45 degrees, on top of gravity and existing resistance/braking or overspeed recovery; it does not apply to downhill travel or create motion at rest

#### Scenario: Slowing range boundaries
- **WHEN** the longitudinal uphill grade is at or below 30 degrees, or above 45 degrees at an already supported position
- **THEN** additional deceleration is respectively zero or capped at 1.5 m/s^2, and downhill retreat, Neutral rollback and selected-gear hold retain their existing rules

#### Scenario: Neutral rollback and brake holding
- **WHEN** a stationary VT is in Neutral on a climbable slope
- **THEN** it rolls downhill if grade gravity exceeds resistance and brake demand, but sufficient braking holds it at rest without oscillating speed signs

#### Scenario: Selected drive gear holds against opposing rollback
- **WHEN** gravity would push a stopped VT backward in a forward gear or forward in Reverse
- **THEN** the selected gear prevents motion opposed to its drive direction; switching to Neutral removes that gear hold

#### Scenario: Downhill overspeed
- **WHEN** grade gravity carries a VT above its selected gear speed limit
- **THEN** propulsion is suppressed without an instantaneous speed clamp, gravity can overcome smooth overspeed recovery, and sufficient braking reduces speed

#### Scenario: Direction selection while rolling
- **WHEN** a rolling VT selects a drive gear opposed to its current travel, including during Neutral rollback
- **THEN** the selected gear is shown immediately, speed falls toward zero at no less than 6 m/s² net even downhill, and the VT holds at zero until throttle without braking or selection of Neutral; held throttle can drive from zero subject to available torque

#### Scenario: Flat baseline and input parity
- **WHEN** the existing numeric checks run with flat terrain inputs and matching keyboard/gamepad logical commands
- **THEN** existing flat trajectories and command parity retain their specified tolerances without changes to the approved flat tuning

#### Scenario: Terrain physics-rate comparison
- **WHEN** the same collision-free 10-second grade/command sequence with transitions aligned to common boundaries is simulated at 30, 60, and 120 Hz
- **THEN** corresponding states differ by no more than 0.1 m/s speed, 1 meter position, and 1 degree shortest-angle heading

### Requirement: Average VT drivetrain

The experiment SHALL use one configurable VT with positive finite decimal torque up to 20 and positive finite mass. The reference torque 10.0 and mass 10.0 SHALL preserve preset B flat acceleration and 100 km/h fifth-gear limit. Higher torque relative to mass SHALL increase propulsion and gear speed limits. Low gears SHALL provide additional pulling force against uphill load without changing brake priority, gear hold, downhill gravity or the steep-grade slowing rule.

#### Scenario: Restart and recover on a 30-degree climb
- **WHEN** the reference VT applies full throttle from rest facing uphill on a supported 30-degree grade in first, shifts into second, then downshifts to first
- **THEN** it climbs slowly below first-gear top speed, loses speed and stalls if left in second, and regains climbing speed in first without boundary feedback

#### Scenario: Vary torque relative to mass
- **WHEN** torque is increased or mass is reduced with other settings unchanged
- **THEN** flat launch acceleration and fifth-gear speed limit increase, while proportionally equal torque and mass changes preserve the reference response

### Requirement: Gear-relative motor audio

Both driving courses SHALL provide an original subtly oscillating mechanical rumble with a faint turbine whine, independent of input source and without changing movement.

#### Scenario: Rest and rolling Neutral
- **WHEN** the VT stops or selects Neutral at any speed
- **THEN** motor audio settles to a low, quiet idle

#### Scenario: Gear speed and overspeed
- **WHEN** speed magnitude rises toward the selected forward or Reverse gear's effective speed limit, or a shift changes the speed fraction
- **THEN** pitch and gain smoothly follow that fraction without restarting the sound, and overspeed increases pitch by at most 10% above rated pitch without further increasing gain

### Requirement: Terrain frame cost and feedback

The experiment SHALL display FPS and avoid redundant same-pose terrain sampling within a physics tick without thinning the footprint or skipping swept boundary checks.

#### Scenario: Stationary contact and changed position
- **WHEN** the VT remains at the same horizontal pose or moves to a different pose due to collision
- **THEN** current support is refreshed each physics tick, identical samples may be reused within the tick, and the actual resulting pose determines final support

### Requirement: Recoverable climb limit

The terrain course SHALL start with a configurable provisional 45-degree maximum climbable slope, inclusive. It SHALL block uphill traversal beyond the limit while permitting steering away, reversing, or downhill retreat; autonomous steep-slope sliding is excluded. The climb boundary uses surface slope; progressive slowing uses the longitudinal grade along travel.

#### Scenario: Over-limit approach
- **WHEN** the VT attempts to climb a slope steeper than the configured limit
- **THEN** uphill entry is blocked with readable feedback while escape-direction commands remain usable

#### Scenario: Limit boundary
- **WHEN** otherwise supported travel approaches slopes just below, at, and above the configured limit
- **THEN** the limit alone does not block the below-limit or at-limit climb, and blocks the above-limit climb; propulsion may independently be insufficient

### Requirement: Shallow-water access and deep-water boundary

The course SHALL provide visual water at a documented elevation, permit terrain-supported travel through depths up to a configurable provisional 2 m, and block deeper entry without preventing retreat. Water SHALL introduce no buoyancy or drag in this change.

#### Scenario: Shallow entry
- **WHEN** the VT enters water with supported depth at or below 2 m using the initial limit
- **THEN** it remains terrain-supported and upright with unchanged propulsion/braking apart from grade effects

#### Scenario: Deep-water entry and retreat
- **WHEN** proposed travel would cross into water deeper than the configured limit, including within a single high-speed physics tick
- **THEN** deeper entry is blocked with feedback without teleporting across the boundary, and travel back toward permitted depth remains possible

#### Scenario: Terrain edit leaves the VT beyond the boundary
- **WHEN** a valid supported position becomes deeper than the limit after editing
- **THEN** movement toward permitted depth and reset remain available rather than locking all movement

### Requirement: Evidence-based terrain evaluation

The experiment SHALL expose terrain elevation, slope, water depth, contact state, and boundary feedback, and provide a documented keyboard/gamepad playtest. Numeric checks and engine smoke tests SHALL NOT be reported as human handling approval.

#### Scenario: Designer terrain playtest
- **WHEN** the designer evaluates the flat lane, progressive hills, Neutral rollback/brake holding, gear hold, downhill overspeed, climb boundary, beach, shallow water, deep-water boundary, and reset
- **THEN** results record build, device, preset, relevant slope/depth settings, observed behavior and requested changes, and separately state acceptance or outstanding issues

#### Scenario: Automated checks only
- **WHEN** numeric checks, compilation, import, and startup pass without a human terrain playtest
- **THEN** those checks are recorded as automated evidence and terrain handling remains unverified with manual tasks unchecked
