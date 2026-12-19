# Air Wizard Plus / Contiform 2 — CAD Automation Scope

## Reference interpretation

The supplied 87.9-second video is a Krones Air Wizard Plus presentation for a Contiform 2 stretch-blow-moulding platform. It shows a rotating multi-station carousel and a station-level vertical stretch/blow assembly. The pneumatic process is presented as pre-blowing, intermediate blowing and final blowing, with intermediate-blow air recycling and stretch-cylinder recycling. The video also labels a new intermediate-blowing valve and an LCS guarantee concept.

This is a visual/process reference, not a manufacturing drawing. It does not provide dimensioned geometry, materials, tolerances, exact valve part numbers, port sizes, pressure-vessel ratings, PLC timing tables, or complete internal routing. The project team will choose and document provisional dimensions and assumptions for the CAD concept, then revise them when verified data becomes available. Assumed dimensions must be labelled as assumptions, not manufacturer specifications.

## Design target

Build a mechanically coherent, configurable CAD model of:
1. One complete blow station as a reusable subassembly.
2. A multi-station rotary carousel carrying repeated station subassemblies.
3. The upper stationary/rotating pneumatic distribution interface as a separately defined subsystem.
4. The Air Wizard Plus pneumatic recovery circuit as a separate, traceable subsystem.
5. A complete machine-level assembly with guards, access, service clearances and maintainable routing.

The design must distinguish stationary frame parts from rotating carousel parts. The blow station is mounted to the carousel and follows its rotation; its local stretch/blow axes operate vertically. A top cylinder/actuator must not be assumed to carry the entire station unless a verified reference shows that arrangement.

## Required CAD/MCP capabilities

### A. Geometry and part authoring
- Create/edit sketches with lines, arcs, circles, slots, rectangles and construction geometry.
- Add fully defined dimensions and geometric relations; report under-defined entities.
- Create extrudes, cuts, revolves, lofts, sweeps, shells, ribs, drafts and fillets/chamfers.
- Create holes using Hole Wizard where supported.
- Create reference axes, planes, points and coordinate systems.
- Split, combine, move/copy, mirror and pattern bodies/features.
- Create configurations and design-table-driven variants.
- Read body count, volume, surface area, bounding boxes, mass properties and center of mass.

### B. Assembly authoring
- Create/open/save assemblies and insert components with transforms.
- Create coincident, concentric, parallel, perpendicular, tangent, distance, angle, width, slot, gear, rack-pinion, screw and limit mates where supported.
- Pattern components around a rotary axis and along linear directions.
- Replace/reconfigure components while preserving mates.
- Detect dangling, over-defined and unsolved mates; report degrees of freedom.
- Create subassemblies for blow station, carousel, rotary union/manifold, valve block, pneumatic recovery, guards and frame.

### C. Motion and kinematic verification
- Define rotary carousel axis, station pitch angle and indexing/continuous rotation alternatives.
- Define vertical stretch-rod stroke and blow-head engagement.
- Define mould open/close motion and mechanical stops.
- Check swept envelopes, collisions and minimum clearances over a motion range.
- Export motion traces/positions for later PLC sequence design.
- Do not claim Motion Study automation is available until the installed SolidWorks license/API is checked.

### D. Pneumatic and process engineering support
- Create a component/port register for pre-blow, intermediate blow, final blow, exhaust, recovered-air and stretch-cylinder circuits.
- Associate valves, manifolds, tubing, fittings, silencers, sensors and pressure instruments with tagged ports.
- Generate a pneumatic connection list and bill of materials.
- Track pressure setpoints, flow requirements, timing and air-recovery destinations as engineering parameters.
- Keep the process diagram separate from physical tube routing.
- Do not size pressure components or certify safety from the video alone; require supplier data and engineering calculations.

### E. Engineering verification and release
- Interference and clearance checks at static and motion states.
- Mass, center-of-gravity and inertia reports for station and rotor.
- Hole/fastener and component completeness checks.
- Drawing generation with orthographic, section, detail and exploded views.
- BOM export, STEP/Parasolid/SLDPRT/SLDASM/PDF export and revision metadata.
- Validation report listing failed checks; never silently report a pass.

## Tool implementation backlog

The original server already provides document creation/open/save/export, sketch creation and geometry, sketch dimensions, boss/cut extrudes, revolve, fillet/chamfer, component insertion, basic mates, feature/property inspection and rebuild. This extension branch adds source for solid-body inspection, mass-property inspection, batch component placement at explicit XYZ coordinates, component-transform and component-tree inspection, radial carousel placement, rebuild/feature-tree diagnostics, pneumatic port/connection metadata, pneumatic register consistency checks, and basic BOM/connection CSV exports. The new C# source still requires local compilation and live SolidWorks validation. Other names below remain backlog items, not existing tools. Register implemented extension modules in Program.BuildTools.

| Priority | Tool group | Target tools |
|---|---|---|
| P0 | Reference and model inspection | Existing: sw_get_features, sw_get_assembly_components, sw_get_active_document. Added source: sw_get_mass_properties, sw_inspect_solid_bodies, sw_get_solid_body_geometry, sw_get_component_transforms |
| P0 | Reliable part construction | sw_apply_sketch_relation (added source; live verification pending), sw_add_sketch_dimension, sw_get_sketch_dof, sw_create_reference_axis, sw_create_reference_plane, sw_extrude_boss, sw_extrude_cut, sw_revolve, sw_shell, sw_sweep, sw_loft, sw_add_hole_wizard, sw_add_draft, sw_add_rib |
| P0 | Solid-body operations | sw_split_body, sw_combine_bodies, sw_move_copy_body, sw_mirror_body, sw_mirror_features, sw_linear_pattern, sw_circular_pattern |
| P0 | Assembly construction | Existing: sw_new_document (Assembly), sw_add_component, sw_add_mate. Added source: sw_add_components_at_positions, sw_get_component_transforms, sw_get_component_tree, sw_add_radial_components. Still backlog: sw_transform_component, sw_add_advanced_mate, sw_edit_mate, sw_pattern_components, sw_replace_component |
| P0 | Verification | Added source: sw_rebuild_and_validate (rebuild/feature-tree diagnostics only). Still backlog: sw_check_interference, sw_check_clearance, sw_check_mate_dof, sw_check_component_envelope |
| P1 | Rotary and motion | sw_define_motion_motor, sw_create_motion_study, sw_set_motion_keypoint, sw_run_motion_study, sw_export_motion_trace, sw_check_motion_collision |
| P1 | Pneumatic documentation | Added source: sw_register_pneumatic_port, sw_register_pneumatic_connection, sw_validate_pneumatic_register (document custom-property metadata and consistency checks only). Added source: sw_export_pneumatic_connection_list and sw_export_pneumatic_port_list (export registered custom-property records only). Still backlog: sw_generate_pneumatic_bom, physical port geometry and tube routing |
| P1 | Drawings and release | sw_create_drawing, sw_add_drawing_view, sw_add_section_view, sw_add_exploded_view, Added source: sw_export_assembly_bom_csv. Still backlog: drawing-specific BOM, sw_create_drawing, sw_add_drawing_view, sw_add_section_view, sw_add_exploded_view, sw_export_drawing_pdf, sw_export_neutral_files (neutral export is partly covered by existing sw_export_document) |
| P2 | Configuration and automation | sw_create_configuration, sw_set_configuration_parameter, sw_generate_design_variants, sw_batch_rebuild_validate |

## Implementation and acceptance rules

- Every modifying tool must validate document type, required selections, units and parameter ranges before changing the model.
- Every modifying operation must rebuild, inspect the feature result and return feature name, status, warnings and resulting body/component counts.
- Destructive operations must require explicit confirmation flags and must never silently overwrite files.
- All COM calls must run through the existing STA host wrapper.
- Use stable entity identifiers where possible; do not depend only on transient face/edge indices.
- Tool schemas must state units explicitly (prefer millimetres, degrees, seconds, bar, and SI output units).
- Add tests for invalid inputs, missing selections, rebuild failures and unsaved-document protection.
- A source file is not considered complete until it compiles against the user's SolidWorks 2025 interop assemblies and passes a live test on a disposable document.
- Never replace the active MCP executable until the complete build and live smoke test pass.

## Required engineering inputs before claiming an exact replica

- Overall machine envelope and station count.
- Carousel diameter, station pitch, height levels and drive arrangement.
- Blow-station dimensions, stroke lengths and mould interface dimensions.
- Preform/bottle CAD and neck-finish standard.
- Pneumatic schematic, valve/manifold datasheets, port sizes, tubing sizes and rated pressures.
- Air-recovery circuit details and validated pressure/time profiles.
- Materials, fits, tolerances, fastener standards and supplier models.
