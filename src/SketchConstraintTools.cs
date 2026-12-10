using System;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Applies explicit sketch relations to named sketch entities.
    /// Selection is cleared before and after the operation to avoid acting on stale UI selections.
    /// </summary>
    internal static class SketchConstraintTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            tools.Add("sw_apply_sketch_relation", new McpToolDef
            {
                Name = "sw_apply_sketch_relation",
                Description = "Apply one SolidWorks geometric relation to explicitly named entities in the active sketch. Entity names may be qualified (Line1@Sketch1). Supported relations: horizontal, vertical, coincident, tangent, concentric, parallel, perpendicular, equal, midpoint, fixed, coradial. The operation requires an active editable sketch and may fail if the selected entity types are incompatible.",
                InputSchema = ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "entities", ToolSchema.Prop("array", "Two or more sketch entity names. Each entry must identify a segment or sketch point; qualify with @SketchName when needed.") },
                    { "relation", ToolSchema.EnumProp("string", "Geometric relation to apply.", "horizontal", "vertical", "coincident", "tangent", "concentric", "parallel", "perpendicular", "equal", "midpoint", "fixed", "coradial") },
                    { "entityType", ToolSchema.Prop("string", "Optional SolidWorks selection type for all entities, e.g. SKETCHSEGMENT or SKETCHPOINT. Leave blank for automatic selection.") }
                }, "entities", "relation"),
                ReadOnly = false,
                Handler = args => host.RunOnSta(() =>
                {
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocPART)
                        throw new InvalidOperationException("Active document must be a Part.");
                    if (doc.SketchManager.ActiveSketch == null)
                        throw new InvalidOperationException("Start editing the target sketch before applying a relation.");
                    object raw = args.ContainsKey("entities") ? args["entities"] : null;
                    var list = raw as IList<object>;
                    if (list == null || list.Count < 2)
                        throw new ArgumentException("entities must contain at least two entity names.");
                    string relation = JsonHelper.RequireString(args, "relation").Trim().ToUpperInvariant();
                    var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
                        "HORIZONTAL", "VERTICAL", "COINCIDENT", "TANGENT", "CONCENTRIC",
                        "PARALLEL", "PERPENDICULAR", "EQUAL", "MIDPOINT", "FIXED", "CORADIAL"
                    };
                    if (!allowed.Contains(relation)) throw new ArgumentException("Unsupported relation: " + relation);
                    string entityType = JsonHelper.GetString(args, "entityType", "");
                    doc.ClearSelection2(true);
                    var selected = new List<string>();
                    try
                    {
                        foreach (object item in list)
                        {
                            string name = Convert.ToString(item);
                            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Entity names cannot be blank.");
                            bool ok = false;
                            if (!string.IsNullOrWhiteSpace(entityType))
                                ok = doc.Extension.SelectByID2(name, entityType, 0, 0, 0, selected.Count > 0, 0, null, 0);
                            else
                            {
                                string[] types = { "SKETCHSEGMENT", "SKETCHPOINT" };
                                foreach (string type in types)
                                {
                                    if (doc.Extension.SelectByID2(name, type, 0, 0, 0, selected.Count > 0, 0, null, 0))
                                    { ok = true; break; }
                                }
                            }
                            if (!ok) throw new InvalidOperationException("Could not select sketch entity: " + name);
                            selected.Add(name);
                        }
                        doc.SketchAddConstraints(relation);
                        doc.EditRebuild3();
                        return new Dictionary<string, object> {
                            { "applied", true }, { "relation", relation },
                            { "selectedEntities", selected.ToArray() },
                            { "note", "Rebuild requested. Inspect the sketch to confirm SolidWorks accepted the intended relation and did not over-constrain it." }
                        };
                    }
                    finally { doc.ClearSelection2(true); }
                })
            });
        }
    }
}
