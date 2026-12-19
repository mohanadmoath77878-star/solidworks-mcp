# SolidWorks MCP – Engineering Extensions

Extension source for the existing SolidWorks MCP server (C# / .NET Framework 4.8 x64 / SolidWorks 2025). This repository is an extension source package, not a replacement executable.

## Implemented extension source

- `SketchConstraintTools.cs`
  - `sw_apply_sketch_relation`: apply an explicit geometric relation to named entities in an active Part sketch.
- `GeometryInspectionTools.cs`
  - `sw_inspect_solid_bodies`: inspect solid bodies, volume and bounding boxes.
  - `sw_get_solid_body_geometry`: inspect one solid body by index.
- `MassPropertiesTools.cs`
  - `sw_get_mass_properties`: mass, volume, surface area, center of mass and principal inertia.
- `AssemblyAutomationTools.cs`
  - `sw_add_components_at_positions`: batch-insert components at explicit XYZ coordinates (mm).
  - `sw_get_component_transforms`: inspect component transform arrays.
  - `sw_get_component_tree`: inspect nested assembly hierarchy.
- `RotaryAssemblyTools.cs`
  - `sw_add_radial_components`: place repeated components around the assembly Z axis. Validate origin and orientation in a disposable assembly before production use.
- `ModelValidationTools.cs`
  - `sw_rebuild_and_validate`: rebuild and report feature-tree diagnostics; not a geometric, interference or kinematic solver.
- `PneumaticRegisterTools.cs`
  - `sw_register_pneumatic_port`: store tagged port metadata.
  - `sw_register_pneumatic_connection`: store tagged line metadata.
  - `sw_validate_pneumatic_register`: check record structure and endpoint references.
- `EngineeringExportTools.cs`
  - `sw_export_assembly_bom_csv`: basic BOM grouped by component path/configuration.
  - `sw_export_pneumatic_connection_list`: export registered line metadata.
  - `sw_export_pneumatic_port_list`: export registered port metadata.

Pneumatic records are document-level custom properties. They do not create physical ports/tubing, calculate flow or pressure loss, verify component ratings, or certify safety. The BOM is a basic component listing, not a purchasing-grade BOM.

## Integration into the existing server

Copy all eight extension source files from `src/` into the original project's source folder:

- `SketchConstraintTools.cs`
- `GeometryInspectionTools.cs`
- `MassPropertiesTools.cs`
- `AssemblyAutomationTools.cs`
- `RotaryAssemblyTools.cs`
- `ModelValidationTools.cs`
- `PneumaticRegisterTools.cs`
- `EngineeringExportTools.cs`

Inside `Program.cs`, in `BuildTools(SolidWorksHost host)`, register the modules once:

```csharp
SketchConstraintTools.RegisterAll(tools, host);
GeometryInspectionTools.RegisterAll(tools, host);
MassPropertiesTools.RegisterAll(tools, host);
AssemblyAutomationTools.RegisterAll(tools, host);
RotaryAssemblyTools.RegisterAll(tools, host);
ModelValidationTools.RegisterAll(tools, host);
PneumaticRegisterTools.RegisterAll(tools, host);
EngineeringExportTools.RegisterAll(tools, host);
```

Build against the workstation's SolidWorks 2025 interop assemblies. Keep a rollback copy of the current executable. Do not replace the active MCP executable until compilation and live tests pass.

## Machine-specific scope

See [docs/AIR_WIZARD_PLUS_DESIGN_SCOPE.md](docs/AIR_WIZARD_PLUS_DESIGN_SCOPE.md) for the machine decomposition, provisional assumptions and engineering backlog. See [docs/LOCAL_VALIDATION_PLAN.md](docs/LOCAL_VALIDATION_PLAN.md) for the required build, smoke-test and release gates.

## Verification status

The extension source has not been compiled or live-tested against the user's SolidWorks installation. GitHub source commits are not proof of a successful build. Local Windows compilation and disposable-document tests are required.
