# Vehicle Movement Specification

## Purpose

Define device-independent driving commands, bounded physics-tick movement, provisional tuning, gear semantics, safe input loss, and repeatable handling evaluation for the VT movement experiment.

## Requirements

### Requirement: Device-independent driving commands

The movement experiment SHALL accept logical accelerator, brake, steering, and sequential gear-selection commands independently of keyboard, gamepad, or cockpit-controller polling. Accelerator input SHALL represent driving demand, not a target speed or latched throttle setting.

#### Scenario: Equivalent input commands

- **WHEN** keyboard and gamepad adapters produce the same logical command sequence from the same initial state and tuning
- **THEN** the simulation produces movement state matching within 1e-6 in each field's documented units with identical simulation steps, and gear selection matches exactly

#### Scenario: Keyboard driving controls

- **WHEN** the keyboard adapter is active
- **THEN** W requests acceleration, S requests braking, A/D request steering, Q requests shifting down, and E requests shifting up

#### Scenario: Provisional cockpit-controller driving controls

- **WHEN** the cockpit-controller adapter is active with its axis ranges and button mapping verified
- **THEN** the low end of Z requests acceleration, the high end requests braking, a centered dead zone requests neither, X requests steering

#### Scenario: Standard-gamepad driving controls

- **WHEN** the standard-gamepad adapter is active
- **THEN** the right trigger requests acceleration, left trigger requests braking, left-stick X requests steering, left shoulder requests shifting down, and right shoulder requests shifting up

### Requirement: Bounded configurable movement

The movement experiment SHALL apply configured acceleration, braking, turning, and gear constraints on the physics tick, with tuning values treated as provisional until playtested.

#### Scenario: Acceleration under a speed limit

- **WHEN** sustained accelerator demand without braking is applied in a selected drive gear on the flat test area starting at or below its speed limit
- **THEN** speed changes according to the selected gear's speed-normalized torque curve and propulsion-minus-resistance balance, within a maximum propulsion bound of twice the nominal acceleration reference, and does not exceed the configured gear speed limit; insufficient propulsion can slow the VT toward rest and gears 3-5 cannot launch from rest

#### Scenario: Braking a moving vehicle

- **WHEN** braking is applied to a moving vehicle in either direction without accelerator demand on the flat test area
- **THEN** speed decreases toward rest according to the configured braking behavior without reversing solely because of braking

#### Scenario: Coasting without pedal demand

- **WHEN** neither accelerator nor brake is requested for a moving vehicle on the flat test area
- **THEN** speed gradually decreases toward rest through configured passive resistance without reversing solely because of that resistance

#### Scenario: Brake overrides accelerator

- **WHEN** accelerator and positive brake demands are supplied together
- **THEN** accelerator demand supplies no propulsion and braking follows the requested brake demand

#### Scenario: Stationary turning

- **WHEN** steering is requested while the VT is at rest, including in Neutral
- **THEN** its heading changes within configured turning-rate and response bounds without translating solely because of steering

#### Scenario: Speed-dependent turning

- **WHEN** steering is requested at a given speed magnitude in forward or Reverse
- **THEN** the maximum turning-rate magnitude interpolates linearly from 15 degrees/s at rest to 5 degrees/s at 100 km/h, clamped at those endpoints, and turning rate approaches its requested value within the 30 degrees/s^2 response bound

### Requirement: Approved experimental tuning and numerical checks

The experiment SHALL provide the designer-approved starting presets and numerical tolerances documented in the design, while treating tuning as provisional rather than playtest-validated behavior.

#### Scenario: Initial preset comparison

- **WHEN** the initial presets are selected
- **THEN** A uses a nominal propulsion reference of 1.0 m/s^2 and B uses 1.5 m/s^2, with identical provisional gear torque curves, 6.0 m/s^2 full braking, passive resistance, gear limits, and turning settings; the references are not constant actual acceleration or guaranteed means

#### Scenario: Physics-step comparison

- **WHEN** the same 10-second collision-free logical command sequence is simulated at 30, 60, and 120 Hz with input transitions aligned to common step boundaries
- **THEN** corresponding states differ by no more than 0.1 m/s speed, 1 meter position, and 1 degree shortest-angle heading

### Requirement: VT gear semantics

The movement experiment SHALL support sequential selection through Reverse, Neutral, 1, 2, 3, 4, and 5. Gear 5 SHALL represent wheel mode using smooth movement without leg/wheel animation. The provisional top-speed reference SHALL be approximately 100 km/h, with individual gear speed and acceleration limits documented as tuning rather than established handling values.

#### Scenario: Neutral while moving

- **WHEN** Neutral is selected while the VT is moving
- **THEN** accelerator demand supplies no drive and the VT can coast and brake

#### Scenario: Direction change requested while moving

- **WHEN** a Reverse/forward direction change is requested before the VT is stopped within the documented stopping tolerance
- **THEN** the request is rejected with a brief HUD message, is not queued, and requires a new request after stopping; selecting Neutral in between does not bypass this rule

#### Scenario: Single-press shifts and endpoints

- **WHEN** a shift control is pressed and held or requests a gear beyond Reverse or gear 5
- **THEN** holding produces only one shift request, gear selection does not wrap, and an endpoint-blocked request produces a brief HUD message

#### Scenario: Downshift above the new speed limit

- **WHEN** a forward downshift is requested while speed exceeds the destination gear's limit
- **THEN** the shift is accepted without an instantaneous velocity reduction, propulsion is suppressed while overspeed, and speed decreases smoothly toward the new limit at the provisional 3.0 m/s^2 recovery rate without stacking brake or passive slowing; recovery alone does not overshoot the limit and an active brake can continue slowing below it

### Requirement: Safe input loss

The movement experiment SHALL clear stale driving commands when its active input source becomes unavailable or focus is lost.

#### Scenario: Unavailable input

- **WHEN** the active input source disconnects or focus is lost
- **THEN** stale driving commands are cleared by the next physics tick rather than remaining latched

### Requirement: Repeatable handling evaluation

The movement experiment SHALL provide a simple original test area, visible speed/gear information, and at least two adjustable handling presets for manual comparison.

#### Scenario: VT-scale first-person test area

- **WHEN** the driving experiment scene is launched
- **THEN** it provides a placeholder VT representing a height of 18-25 meters, a first-person camera mounted on its nose, and four rectangular markers each X=8 m, Y=8 m, Z=16 m in a straight row at 200 m center-to-center spacing in an appropriately scaled test area

#### Scenario: Designer evaluates handling

- **WHEN** the designer performs the documented marker-1-to-marker-2 exercise at up to 35 km/h, launching in first gear and shifting while moving, including braking, a stationary 180-degree turn, a short reverse segment, and a moving-steering return, with both presets using keyboard and gamepad
- **THEN** the results identify the tested build, controls, and presets, record acceleration time, stopping distance, turning overshoot, corrective inputs, and weight/predictability observations, and state whether a provisional preset is approved without claiming unmeasured handling thresholds

#### Scenario: Final acceptance after torque-curve retuning

- **WHEN** the designer accepts Preset B after keyboard/gamepad evaluation of the revised torque curves and explicitly drops further Preset A comparison
- **THEN** the final review records that approval, retains the initial comparison as historical evidence, and distinguishes measured observations from unrecorded measures; Preset A remains selectable without claiming approval of its revised handling, and deferred cockpit-controller verification is not reported as passed

#### Scenario: No human evaluation has occurred

- **WHEN** compilation and automated checks pass but the handling exercise has not been performed
- **THEN** the change remains unverified for handling quality and its manual tasks remain unchecked
