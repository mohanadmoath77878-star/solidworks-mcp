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

These are source implementations. They must be compiled and live-tested on the Windows workstation with SolidWorks 2025 before being relied upon.

## Integrate into the existing project

1. Copy both files from `src/` into the original project's `src` folder.
2. In `Program.cs`, inside `BuildTools(SolidWorksHost host)`, add:
   ```csharp
   GeometryInspectionTools.RegisterAll(tools, host);
   MassPropertiesTools.RegisterAll(tools, host);
   ```
3. Build on the Windows machine with SolidWorks 2025 and its API redistributables.
4. Keep the previous executable as a rollback copy. Do not replace the active MCP executable until compilation and live tests pass.

## Tool roadmap

See [docs/ENGINEERING_TOOLS_ROADMAP.md](docs/ENGINEERING_TOOLS_ROADMAP.md) for proposed mold, geometry, assembly, interference, motion, and drawing tools. Roadmap entries are not implemented tools.

## Verification status

The repository's C# extensions have not been compiled or live-tested in GitHub's hosted environment. A local Windows/SolidWorks 2025 build and live test is required.
