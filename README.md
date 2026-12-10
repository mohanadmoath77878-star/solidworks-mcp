# SolidWorks MCP – Engineering Extensions

Extension source for the existing SolidWorks MCP server (C# / .NET Framework 4.8 x64 / SolidWorks 2025). This repository is not a replacement executable.

## Implemented extension source

- `SketchConstraintTools.cs`\n  - `sw_apply_sketch_relation`: apply an explicit geometric relation to selected named sketch entities.\n- `GeometryInspectionTools.cs`
  - `sw_inspect_solid_bodies`: inspect solid bodies, volume and bounding boxes.
  - `sw_get_solid_body_geometry`: inspect one solid body by index.
- `MassPropertiesTools.cs`
  - `sw_get_mass_properties`: mass, volume, surface area, center of mass and principal inertia.
- `AssemblyAutomationTools.cs`
  - `sw_add_components_at_positions`: batch-insert components at explicit XYZ coordinates (mm).
  - `sw_get_component_transforms`: inspect component transform arrays.
  - `sw_get_component_tree`: inspect nested assembly hierarchy.
- `RotaryAssemblyTools.cs`
  - `sw_add_radial_components`: place repeated components around the assembly Z axis using a pitch radius, count, center, height and start angle. Orientation must be validated in a disposable assembly.
- `ModelValidationTools.cs`
  - `sw_rebuild_and_validate`: rebuild and report feature-tree diagnostics; not a geometric or kinematic verification solver.
- `PneumaticRegisterTools.cs`
  - `sw_register_pneumatic_port`: store tagged port metadata.
  - `sw_register_pneumatic_connection`: store tagged line metadata.
  - `sw_validate_pneumatic_register`: read-only check that connection endpoints reference registered ports and that records are structurally complete.
- `EngineeringExportTools.cs`
  - `sw_export_assembly_bom_csv`: basic BOM grouped by component path/configuration.
  - `sw_export_pneumatic_connection_list`: export stored line metadata to CSV.\n  - `sw_export_pneumatic_port_list`: export stored port metadata to CSV.

Pneumatic records are document-level custom properties. They do not create physical ports/tubing, calculate flow or pressure loss, verify component ratings, or certify safety. The BOM is a basic component listing, not yet a purchasing-grade BOM.

## Integrating into the existing server

Copy these source files from `src/` into the original project's source folder:

- `GeometryInspectionTools.cs`
- `MassPropertiesTools.cs`
- `AssemblyAutomationTools.cs`
- `RotaryAssemblyTools.cs`
- `ModelValidationTools.cs`
- `PneumaticRegisterTools.cs`
- `EngineeringExportTools.cs`

In `Program.cs`, inside `BuildTools(SolidWorksHost host)`, register each module:

```csharp
SketchConstraintTools.RegisterAll(tools, host);\nGeometryInspectionTools.RegisterAll(tools, host);
MassPropertiesTools.RegisterAll(tools, host);
AssemblyAutomationTools.RegisterAll(tools, host);
RotaryAssemblyTools.RegisterAll(tools, host);
ModelValidationTools.RegisterAll(tools, host);
PneumaticRegisterTools.RegisterAll(tools, host);
EngineeringExportTools.RegisterAll(tools, host);
```

Build against the workstation's SolidWorks 2025 interop assemblies. Keep a rollback copy of the current executable. Do not replace the active MCP executable until compilation and live tests pass.

## Machine-specific scope

See [docs/AIR_WIZARD_PLUS_DESIGN_SCOPE.md](docs/AIR_WIZARD_PLUS_DESIGN_SCOPE.md) for the machine decomposition, provisional assumptions, engineering backlog and acceptance criteria.

## Verification status

The extension source has not yet been compiled or live-tested against the user's SolidWorks installation. GitHub source commits are not proof of a successful build. Local Windows compilation and disposable-document tests are required.
