# Engineering Tool Expansion Roadmap

Target: the existing SolidWorks MCP server, C# / .NET Framework 4.8 x64, SolidWorks 2025.

This file distinguishes implemented source from planned work. A name in the roadmap is **not** a registered or working MCP tool until its implementation is added, compiled, and tested against SolidWorks.

## Implemented in this extension workspace

| Tool | Status | Notes |
|---|---|---|
| `sw_inspect_solid_bodies` | Source implemented | Lists solid bodies with volume and axis-aligned bounding boxes. |
| `sw_get_solid_body_geometry` | Source implemented | Returns volume and bounding box for one body index. |
| `sw_get_mass_properties` | Source added in this branch | Reads native mass, volume, surface area, center of mass, and principal moments for active Part/Assembly. Requires Windows/SolidWorks build and live verification. |

## Planned geometry and mold tools

| Proposed tool | Intended responsibility | Acceptance criteria |
|---|---|---|
| `sw_split_body` | Split a solid into bodies using supported SolidWorks split workflow | Resulting body count and names returned; no silent body loss |
| `sw_combine_subtract` | Boolean subtract one or more tool bodies from a target body | Target/tool selection explicit; resulting volume and body count returned |
| `sw_move_copy_body` | Translate/rotate or copy selected solid bodies | Explicit transform; source preservation when copying |
| `sw_mirror_features` | Mirror selected features or bodies about a reference plane | Validate selected entities and resulting feature |
| `sw_hole_wizard` | Create standard hole features from a declared standard/type/size/position | Reject unsupported standard/size combinations |
| `sw_linear_pattern` | Pattern a feature/body along a direction | Count, spacing, direction, and seed are explicit |
| `sw_circular_pattern` | Pattern a feature/body about an axis | Axis, count, and angular span are explicit |
| `sw_create_reference_plane` | Create a reference plane from selected references and constraints | Validate reference count and constraint types |
| `sw_create_assembly` | Create and save an Assembly document | Explicit template/path and successful document type check |

## Planned assembly and verification tools

| Proposed tool | Intended responsibility | Acceptance criteria |
|---|---|---|
| `sw_add_advanced_mate` | Add supported coincident/concentric/distance/angle/limit mates | Mate type and references validated; mate status returned |
| `sw_check_interference` | Detect interferences in an Assembly | Return component pairs and interference volume |
| `sw_check_clearance` | Measure minimum clearance between selected components | Return distance and units; distinguish contact from interference |

## Implementation policy

1. Implement against the actual SolidWorks interop API available to the user's installed SolidWorks 2025.
2. Register each tool in the MCP tool registry and expose a precise JSON schema.
3. Use the existing STA execution wrapper and return structured errors.
4. Build on the user's Windows machine with the installed SolidWorks API redistributables.
5. Run a live test on a disposable document/assembly before treating a tool as available.
6. Do not replace the active executable or modify the user's existing Part files during tool development.

Motion Study, motor, and drawing/PDF tools are a later extension group. Their availability depends on the installed SolidWorks licenses and APIs and is not claimed by this roadmap.
