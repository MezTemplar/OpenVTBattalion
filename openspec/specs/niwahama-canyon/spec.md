# Niwahama Canyon

## Purpose

Define a coastal driving level where drivers can compare vehicle handling on level roads and uneven dunes from a repeatable beach starting point.

## Requirements

### Requirement: Coastal driving space
The separate scene SHALL provide at least 4 km² of connected dry drivable ground bounded by three mountain sides and ocean under dark overcast skies.

#### Scenario: Automated terrain check
- **WHEN** the collision surface is sampled across the playable core
- **THEN** it stays above water and below the driver's slope limit across at least 4 km²

#### Scenario: Manual approach
- **WHEN** driving inland and looking back from the loop
- **THEN** a sandy landing beach, ocean, mountain enclosure and overcast sky are visible without buildings

### Requirement: Route choice
The driver SHALL have a flat unobstructed loop and connected inland spur, uneven off-road alternatives and a repeatable beach reset.

#### Scenario: Automated route and reset check
- **WHEN** sampling road surfaces and resetting the vehicle
- **THEN** the road remains level and the vehicle returns stationary to the beach in Neutral

#### Scenario: Manual drive
- **WHEN** leaving the loop and rejoining it across the dunes
- **THEN** the vehicle follows the relief without falling through the ground
