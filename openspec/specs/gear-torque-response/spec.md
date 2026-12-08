# Gear torque response

## Purpose

Define speed-normalized gear propulsion for the local movement experiment. Preset B is the provisionally accepted handling reference. Preset A remains an implemented slower nominal reference, but further Preset A comparison was dropped on 2026-12-07. Curve knots are experimental tuning, not original-game internals. The approved knots and playtest record are in [gear-torque-curves design](../../changes/archive/2026-12-07-gear-torque-curves/design.md).

## Requirements

### Requirement: Speed-normalized gear propulsion

The movement simulation SHALL calculate accelerator-only propulsion from pedal demand, a positive nominal acceleration reference, and the selected gear's nonnegative piecewise-linear torque multiplier at speed magnitude divided by that gear's limit, clamped to [0, 1]. It SHALL use the provisional curve knots defined in the archived gear-torque-curves design; these values SHALL remain experimental rather than established original-game data.

#### Scenario: Nominal preset references

- **WHEN** preset A or B is selected
- **THEN** the nominal acceleration reference is respectively 1.0 or 1.5 m/s^2, both use identical gear curves and resistance, and neither reference is represented as constant actual acceleration or a guaranteed mean

#### Scenario: Curve interpolation

- **WHEN** speed ratio falls between adjacent knots of the selected gear's curve
- **THEN** its torque multiplier interpolates linearly and continuously between those knots, using speed magnitude for Reverse as well as forward drive

### Requirement: Gear-dependent launch and bogging

During accelerator-only in-limit driving, the simulation SHALL subtract configured passive resistance once from gross propulsion to determine the rate of change of speed magnitude. Positive balance SHALL accelerate toward the gear cap, negative balance SHALL slow toward rest without reversal, and zero balance SHALL hold speed. Rest and cap constraints SHALL prevent unintended reversal or limit overshoot.

#### Scenario: Strong first-gear and sluggish second-gear launch

- **WHEN** full accelerator is applied from exact rest in gear 1 or gear 2 using preset B and the proposed tuning
- **THEN** initial net acceleration is respectively 1.10 or 0.275 m/s^2, and sustained second-gear demand produces motion rather than being suppressed by stopped-threshold cleanup

#### Scenario: Higher gears cannot launch

- **WHEN** full accelerator is sustained from rest in any of gears 3, 4, or 5
- **THEN** speed and translation remain zero while gear selection and stationary steering remain available

#### Scenario: Residual motion does not bypass a zero band

- **WHEN** full accelerator is requested at a positive speed within gear 3's 0-7, gear 4's 0-7.5, or gear 5's 0-18 km/h inclusive zero-propulsion band
- **THEN** propulsion is zero and speed decreases toward rest through passive resistance rather than accelerating from residual motion

#### Scenario: Reverse remains launch-capable

- **WHEN** full accelerator is applied from rest in Reverse
- **THEN** the VT accelerates in Reverse using its launch-capable curve and does not exceed the existing 15 km/h magnitude limit

#### Scenario: Premature upshift loses speed

- **WHEN** the VT upshifts from gear 2 at 5 km/h to gear 3 under full accelerator
- **THEN** the shift is accepted without instant velocity change and gear 3 supplies zero propulsion, causing passive slowing at 0.25 m/s^2 with the proposed tuning

#### Scenario: Preset B matches timed shift-at-limit pulls

- **WHEN** preset B holds full accelerator and each forward upshift occurs at the current gear's speed limit
- **THEN** the pulls to the next limits take approximately 3.5, 3.5, 3.5, 4.5, and 5 seconds for gears 1 through 5; gear 5 may take up to 5.2 seconds because that pull requires the twice-nominal propulsion bound

#### Scenario: Slightly early fifth gear still accelerates

- **WHEN** preset B enters gear 5 at 40 km/h with full accelerator
- **THEN** net acceleration remains above 1.0 m/s^2 instead of stalling, while a much earlier shift can still enter a zero-propulsion band

#### Scenario: Useful shift and recovery

- **WHEN** the VT shifts at the existing forward gear limits into the next gear, or downshifts out of a bogged band into a gear with positive net propulsion while within its limit
- **THEN** accelerator demand can increase speed smoothly without automatic shifts or a persistent engine-stall state

### Requirement: Preserved movement constraints

Torque curves SHALL NOT change logical input mappings, gear selection/direction gating, speed limits, turning, brake priority, or the existing independent braking/coasting/overspeed rates. Propulsion SHALL be suppressed during braking, Neutral, and downshift overspeed recovery.

#### Scenario: Braking excludes torque and resistance stacking

- **WHEN** positive brake and accelerator demands are supplied together outside overspeed recovery
- **THEN** the VT slows only according to brake demand and the configured 6.0 m/s^2 full-brake rate, without propulsion, additional resistance, or brake-induced reversal

#### Scenario: Downshift overspeed recovery remains separate

- **WHEN** a downshift places speed above the destination gear's cap
- **THEN** the existing 3.0 m/s^2 recovery behavior applies without torque or resistance stacking, recovery alone stops at the cap, and an active brake can continue below it using the existing boundary behavior

### Requirement: Torque-curve verification and evaluation

The experiment SHALL verify nontrivial torque-driven motion numerically and SHALL distinguish those results from human handling evidence. The exercise SHALL require launch in first gear and moving shifts.

#### Scenario: Physics-step comparison exercises torque response

- **WHEN** identical collision-free ten-second sequences with aligned transitions exercise successful launch, curve-knot crossings, and premature shift/recovery at 30, 60, and 120 Hz for both presets
- **THEN** results remain finite and corresponding states differ by at most 0.1 m/s speed, 1 m position, and 1 degree shortest-angle heading, with exact gear agreement

#### Scenario: Logical command parity

- **WHEN** different input adapters deliver identical logical sequences, initial states, tuning, and steps
- **THEN** resulting state fields match within 1e-6 in their documented units and gear selection matches exactly

#### Scenario: Human torque-curve comparison

- **WHEN** the designer evaluates the revised keyboard/gamepad exercise
- **THEN** the record identifies build, preset, control scheme, actual shift speeds, launch/bogging/recovery impressions, acceleration and stopping observations, and approval or requested changes; earlier constant-acceleration playtests are not reported as validation of the new curves
