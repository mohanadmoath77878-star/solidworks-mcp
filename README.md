# SolidWorks MCP – Engineering Extensions

This repository is an extension workspace for the user's existing SolidWorks MCP server (C# / .NET Framework 4.8 x64, SolidWorks 2025).

The original server source and binaries are maintained separately on the user's Windows workstation. This repository is not a drop-in replacement executable.

## Implemented extension source

### Solid-body inspection

`src/GeometryInspectionTools.cs` adds two read-only MCP tools:

- `sw_inspect_solid_bodies`: list solid bodies in the active Part, including volume and bounding box.
- `sw_get_solid_body_geometry`: return volume and bounding box for one body by index.

### Mass-property inspection

`src/MassPropertiesTools.cs` adds:

- `sw_get_mass_properties`: read mass, volume, surface area, center of mass, and principal moments of inertia for the active Part or Assembly using SolidWorks system units.

### Assembly automation\n\n`src/AssemblyAutomationTools.cs` adds two tools:\n\n- `sw_add_components_at_positions`: insert multiple instances of a Part/subassembly at supplied XYZ coordinates (mm). The instances retain the source orientation; this is useful for initial station placement, not a substitute for radial orientation or mates.\n- `sw_get_component_transforms`: inspect SolidWorks component transform arrays (read-only).\n- `sw_get_component_tree`: inspect the nested component hierarchy (read-only).\n\n### Rotary carousel placement\n\n`src/RotaryAssemblyTools.cs` adds `sw_add_radial_components`: insert a repeated station/subassembly around the assembly Z axis using a pitch radius, station count, center, height and start angle. Optional tangential orientation rotates each instance about Z. The source component origin/orientation still needs validation in a disposable assembly.\n\n### Engineering CSV exports\n\n`src/EngineeringExportTools.cs` adds `sw_export_assembly_bom_csv` and `sw_export_pneumatic_connection_list`. The BOM groups component instances by file/configuration. The pneumatic CSV exports stored `PNEU_LINE_*` custom properties only.\n\n### Pneumatic register\n\n`src/PneumaticRegisterTools.cs` adds `sw_register_pneumatic_port` and `sw_register_pneumatic_connection`. They store tagged port/line metadata in document-level custom properties. They do not create tube geometry, calculate flow/pressure loss, or certify pressure safety.\n\n### Rebuild diagnostics\n\n`src/ModelValidationTools.cs` adds `sw_rebuild_and_validate`, which rebuilds the active Part/Assembly and reports its feature tree. It is not an interference, clearance, mate-DOF or motion solver.\n\nAll extension source must be compiled and live-tested on the Windows workstation with SolidWorks 2025 before being relied upon.

## Integrate into the existing project

1. Copy `GeometryInspectionTools.cs`, `MassPropertiesTools.cs`, and `AssemblyAutomationTools.cs`, `RotaryAssemblyTools.cs`, and `ModelValidationTools.cs`, and `PneumaticRegisterTools.cs`, and `EngineeringExportTools.cs` from `src/` into the original project's `src` folder.
2. In `Program.cs`, inside `BuildTools(SolidWorksHost host)`, add:
   ```csharp
   GeometryInspectionTools.RegisterAll(tools, host);
   MassPropertiesTools.RegisterAll(tools, host);\n   AssemblyAutomationTools.RegisterAll(tools, host);\n   RotaryAssemblyTools.RegisterAll(tools, host);\n   ModelValidationTools.RegisterAll(tools, host);\n   PneumaticRegisterTools.RegisterAll(tools, host);\n   EngineeringExportTools.RegisterAll(tools, host);
   ```
3. Build on the Windows machine with SolidWorks 2025 and its API redistributables.
4. Keep the previous executable as a rollback copy. Do not replace the active MCP executable until compilation and live tests pass.

## Machine-specific scope\n\nSee [docs/AIR_WIZARD_PLUS_DESIGN_SCOPE.md](docs/AIR_WIZARD_PLUS_DESIGN_SCOPE.md) for the Air Wizard Plus/Contiform 2 CAD scope, implementation backlog, and validation criteria. Provisional dimensions may be assumed by the design team and must be tagged as assumptions.\n\n## Tool roadmap

See [docs/ENGINEERING_TOOLS_ROADMAP.md](docs/ENGINEERING_TOOLS_ROADMAP.md) for proposed mold, geometry, assembly, interference, motion, and drawing tools. Roadmap entries are not implemented tools.

## Verification status

The repository's C# extensions have not been compiled or live-tested in GitHub's hosted environment. A local Windows/SolidWorks 2025 build and live test is required.
