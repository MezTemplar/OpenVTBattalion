## MODIFIED Requirements

### Requirement: Device-independent driving commands

The movement experiment SHALL accept logical accelerator, brake, steering, and either sequential or absolute gear-selection commands independently of device polling. Accelerator input SHALL represent driving demand, not a target speed or latched throttle setting.

#### Scenario: Equivalent input commands

- **WHEN** keyboard, gamepad and calibrated cockpit adapters produce equivalent demands and gear selections from the same initial state and tuning
- **THEN** the simulation produces movement state matching within 1e-6 in each field's documented units with identical simulation steps, and gear selection matches exactly

#### Scenario: Keyboard driving controls

- **WHEN** the keyboard adapter is active
- **THEN** W requests acceleration, S requests braking, A/D request steering, Q requests shifting down, and E requests shifting up

#### Scenario: Standard-gamepad driving controls

- **WHEN** the standard-gamepad adapter is active
- **THEN** the right trigger requests acceleration, left trigger requests braking, left-stick X requests steering, left shoulder requests shifting down, and right shoulder requests shifting up

#### Scenario: Cockpit calibration

- **WHEN** F3 selects an unmapped cockpit without valid local calibration or the stopped operator presses C in cockpit mode
- **THEN** driving input is suppressed while Enter captures rest, steering left and right, independent middle brake and right accelerator endpoints; ambiguous movement is rejected and successful calibration is saved locally by device name and GUID, not runtime ID

#### Scenario: Cockpit rearming

- **WHEN** selecting a cockpit, finishing setup, resetting, regaining focus or reconnecting
- **THEN** commands remain cleared until steering is centered, both pedals are released and one valid lever position is held; that position is accepted without requiring Neutral

#### Scenario: Cockpit driving controls

- **WHEN** using an armed CockpitLEDFade joystick
- **THEN** the rotation control steers, middle and right pedals supply independent brake and accelerator demands, the left pedal is unused and raw buttons 39–45 select R/N/1–5 directly; zero or multiple positions suppress acceleration without changing gear

### Requirement: VT gear semantics

The movement experiment SHALL support Reverse, Neutral, 1, 2, 3, 4, and 5 at any speed or travel direction, sequentially on keyboard/gamepad and by absolute maintained position on the cockpit. Gear 5 SHALL represent wheel mode using smooth movement without leg/wheel animation. The provisional reference top speed SHALL be approximately 100 km/h, with individual gear speed and acceleration limits documented as tuning rather than established handling values.

#### Scenario: Neutral while moving

- **WHEN** Neutral is selected while the VT is moving
- **THEN** accelerator demand supplies no drive, automatic direction-change slowing is canceled and the VT can coast and brake

#### Scenario: Direction change requested while moving

- **WHEN** a drive gear opposed to the current velocity is selected through Neutral or directly
- **THEN** the gear engages immediately without snapping velocity, and the VT automatically slows to rest at a minimum net 6 m/s² even downhill or with no throttle, instead of applying normal overspeed recovery or opposite propulsion

#### Scenario: Depart after changing direction

- **WHEN** the VT reaches zero during a direction change
- **THEN** it holds until throttle is applied without braking or Neutral is selected; already-held throttle can drive in the selected direction immediately at zero subject to normal torque and load limits

#### Scenario: Single-press shifts and endpoints

- **WHEN** a shift control is pressed and held or requests a gear beyond Reverse or gear 5
- **THEN** holding produces only one shift request, gear selection does not wrap, and an endpoint-blocked request produces a brief HUD message

#### Scenario: Downshift above the new speed limit

- **WHEN** a forward downshift is requested while moving forward above the destination gear's limit on level ground
- **THEN** the shift is accepted without an instantaneous velocity reduction, propulsion is suppressed while overspeed, and speed decreases smoothly toward the new limit at the provisional 3.0 m/s^2 recovery rate without stacking brake or passive slowing; recovery alone does not overshoot the limit and an active brake can continue slowing below it
