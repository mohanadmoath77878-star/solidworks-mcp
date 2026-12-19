# Local Validation Plan — SolidWorks 2025

This plan is the required acceptance checklist before copying extension files into the active MCP project or replacing any executable. It is deliberately based on disposable documents and does not assume that source code has already compiled.

## 1. Build gate

1. Use the original MCP solution/project and target its existing .NET Framework 4.8 x64 configuration.
2. Add the eight extension source files listed in the root README to the project.
3. Confirm references resolve to the installed SolidWorks 2025 interop assemblies, especially `SolidWorks.Interop.sldworks` and `SolidWorks.Interop.swconst`.
4. Add each module registration exactly once inside `Program.BuildTools`.
5. Build in Release and Debug. Record compiler output and fix all errors; do not suppress interop/compiler errors with broad casts or disabled warnings.
6. Confirm the tool registry starts and that every expected tool name is registered exactly once.

## 2. Disposable-document smoke tests

Create a temporary test folder and never use production machine files for first-run tests.

| Module | Test document / action | Acceptance evidence |
|---|---|---|
| SketchConstraintTools | New Part; create and edit a simple sketch with two compatible entities; apply horizontal, coincident and equal relations separately | Tool reports selected entities; sketch opens without a relation error; relation appears in the sketch; incompatible entity pairs fail clearly |
| GeometryInspectionTools | Part with one and then two solid bodies | Body count, volume and bounding boxes agree with SolidWorks Mass Properties / body folders within display precision |
| MassPropertiesTools | Known simple solid with assigned material/density | Mass, volume, center of mass and inertia are plausible and agree with SolidWorks document properties |
| AssemblyAutomationTools | Assembly with one saved test Part and one nested subassembly | Inserted component count and positions agree with the assembly; tree hierarchy and transform arrays are inspectable |
| RotaryAssemblyTools | Empty disposable Assembly; insert a simple asymmetric test Part at 4 stations | Four instances appear at the expected pitch locations; orientation and transform convention are visually checked before using real station geometry |
| ModelValidationTools | Valid Part, then intentionally failed/suppressed feature | Rebuild status and feature diagnostics reflect the model; tool does not claim collision or motion validation |
| PneumaticRegisterTools | Disposable Part; register two ports and one connection; test duplicate, malformed and missing endpoint cases | Custom properties persist; validator reports missing ports and malformed records; no claim of physical tubing or pressure validation |
| EngineeringExportTools | Disposable Assembly and document with pneumatic records | CSV opens correctly in spreadsheet software; quotes, commas and UTF-8 are preserved; overwrite is blocked unless explicitly confirmed |

## 3. Regression checks

- Existing MCP tools still register and behave as before.
- All modifying calls execute through the existing STA host wrapper.
- Invalid paths, unsupported document types, empty identifiers and out-of-range counts fail before model mutation.
- Batch insertion failure reports partial insertions accurately; manually inspect and remove partial test instances before rerunning.
- Export paths are tested with spaces and non-ASCII characters.
- CSV output is checked for quoting and correct row counts.
- No test writes to or replaces the active production executable.

## 4. Rotary placement verification

The radial placement tool assumes the assembly Z axis and a particular interpretation of the SolidWorks transform array. Before production use:

1. Use an asymmetric Part whose local axes are visible.
2. Insert four stations at 0, 90, 180 and 270 degrees.
3. Inspect each component origin and local X/Y/Z axes.
4. Confirm the radius, center, height and tangential orientation.
5. Repeat with `tangentOrientation=false` to confirm preserved source orientation.
6. Save screenshots and record the verified transform convention.

Do not infer that the station's mounting face, blow axis or local vertical axis is correctly oriented merely because component origins lie on a circle.

## 5. Release gate

Release is allowed only after:
- The complete project builds without errors.
- The tool registry starts with no duplicate-name or registration errors.
- Every smoke test above has recorded evidence.
- Rotary transforms are visually verified.
- The original executable and MCP configuration are backed up.
- The user explicitly approves local integration.

Until then, status must remain **source added; build and live verification pending**.
