# SolidWorks MCP – Engineering Extensions

This repository is the extension workspace for the user's existing SolidWorks MCP server (C# / .NET Framework 4.8 x64, SolidWorks 2025).

## Important

The original server source was supplied separately as `solidworks-mcp.zip`. The GitHub repository was empty when first inspected, so this repository initially contains extension source and integration notes, not a complete replacement build.

## First extension: solid-body inspection

`src/GeometryInspectionTools.cs` adds two read-only MCP tools:
- `sw_inspect_solid_bodies`: list solid bodies in the active Part, including volume and bounding box.
- `sw_get_solid_body_geometry`: return volume and bounding box for one body by index.

These tools are intended to support verification after creating mold halves and subtractive features. They do not modify geometry.

## Integrate into the existing project

1. Copy `src/GeometryInspectionTools.cs` into the original project's `src` folder.
2. In `Program.cs`, inside `BuildTools(SolidWorksHost host)`, add:
   `GeometryInspectionTools.RegisterAll(tools, host);`
3. Build on the Windows machine that has SolidWorks 2025 and its API redist installed:
   `powershell -ExecutionPolicy Bypass -File .\build.ps1 -OutDir bin_v4`
4. Keep the previous executable as a rollback copy. Do not replace the active MCP executable until the live test passes.

## Verification status

Source-level implementation only. A live SolidWorks COM integration test cannot run in GitHub's hosted environment; verify on the user's Windows/SolidWorks 2025 workstation before relying on results.
