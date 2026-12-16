## Context
The experiment owns a CharacterBody3D and a hard-coded marker course.

## Goals / Non-Goals
Reuse driving, reset and input without changing the simulation or adding networking. Provide a readable original coast rather than importing a real elevation model.

## Decisions
Use an optional world child instead of duplicating the driver. Generate one deterministic grid for rendering and collision. Flatten a rounded rectangular circuit and central beach access using distance fields instead of overlapping road meshes. Back the slopes and tide line with blockers. Use atmospheric perspective, layered ridgelines and wave bands for scale.

## Human playtest — 2026-12-16
The designer reported that the circuit, off-road shortcuts and visibility all passed: “It's basic but a good start.” Use Terrain3D for future terrain work. This version retains the procedural grid.

## Risks / Trade-offs
Coarse triangles can narrow turns → flatten extra shoulder width and check the surface. Fog can obscure routes → review visibility manually. Runtime generation means F6 rather than an editor preview.
