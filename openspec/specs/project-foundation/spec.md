# Project Foundation

## Purpose

Provide a minimal runnable Godot .NET foundation and reproducible developer checks without implying that gameplay or networking already exists.

## Requirements

### Requirement: C# bootstrap startup

The project SHALL launch its configured main scene through Godot .NET and emit a C# bootstrap marker when the main node is ready.

#### Scenario: Headless project startup

- **WHEN** the project is built, imported, and started headlessly
- **THEN** output includes `OpenVTBattalion: bootstrap ready.` without script or engine errors

### Requirement: Honest initial status

The bootstrap SHALL display its foundation status and indicate that driving, controller mapping, and LAN are not yet implemented.

#### Scenario: Visible bootstrap launch

- **WHEN** a developer runs the main scene in the editor
- **THEN** the status overlay identifies the foundation and its unimplemented gameplay features

### Requirement: Developer validation

The repository SHALL provide a Windows PowerShell check that builds the C# project, imports engine resources, starts the main scene, and fails if its marker or error checks fail.

#### Scenario: Missing engine configuration

- **WHEN** the validation check has neither a valid GODOT4 environment value nor a supplied GodotPath
- **THEN** it stops with instructions to configure the Godot .NET executable

#### Scenario: Successful scaffold validation

- **WHEN** the C# build, Godot import, and bootstrap startup checks succeed
- **THEN** the check reports scaffold validation passed without claiming gameplay validation
