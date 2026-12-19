using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Practical assembly helpers for placing repeated machine stations/components.
    /// All coordinates are millimetres in the assembly coordinate system.
    /// </summary>
    internal static class AssemblyAutomationTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            Add(tools, "sw_add_components_at_positions",
                "Insert multiple instances of one Part or subassembly into the active Assembly at explicit XYZ positions (mm). Each instance keeps the source component orientation. Useful for placing repeated blow stations around a carousel before applying mates or orientation transforms.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "componentPath", ToolSchema.Prop("string", "Full path to source .SLDPRT or .SLDASM.") },
                    { "configuration", ToolSchema.Prop("string", "Optional referenced configuration.") },
                    { "positions", new Dictionary<string, object>
                        {
                            { "type", "array" },
                            { "description", "Array of placement objects. Each object requires xMm, yMm and zMm." },
                            { "items", new Dictionary<string, object>
                                {
                                    { "type", "object" },
                                    { "properties", new Dictionary<string, object>
                                        {
                                            { "xMm", ToolSchema.Prop("number", "X coordinate in mm.") },
                                            { "yMm", ToolSchema.Prop("number", "Y coordinate in mm.") },
                                            { "zMm", ToolSchema.Prop("number", "Z coordinate in mm.") },
                                            { "name", ToolSchema.Prop("string", "Optional label returned with this instance.") }
                                        }
                                    },
                                    { "required", new[] { "xMm", "yMm", "zMm" } }
                                }
                            }
                        }
                    },
                    { "maxInstances", ToolSchema.Prop("integer", "Safety limit for one call (default 48, maximum 120).") }
                }, "componentPath", "positions"),
                args => host.RunOnSta(() =>
                {
                    string componentPath = JsonHelper.RequireString(args, "componentPath");
                    string configuration = JsonHelper.GetString(args, "configuration", "");
                    int maxInstances = JsonHelper.GetInt(args, "maxInstances", 48);
                    if (maxInstances < 1 || maxInstances > 120)
                        throw new ArgumentOutOfRangeException("maxInstances", "maxInstances must be between 1 and 120.");
                    if (!File.Exists(componentPath))
                        throw new FileNotFoundException("Component file not found: " + componentPath);

                    var rawPositions = args.ContainsKey("positions") ? args["positions"] as IEnumerable : null;
                    if (rawPositions == null || args["positions"] is string)
                        throw new ArgumentException("'positions' must be an array of XYZ placement objects.");

                    var positions = new List<Dictionary<string, object>>();
                    foreach (object raw in rawPositions)
                    {
                        var p = raw as Dictionary<string, object>;
                        if (p == null)
                            throw new ArgumentException("Each positions item must be an object.");
                        if (!p.ContainsKey("xMm") || !p.ContainsKey("yMm") || !p.ContainsKey("zMm"))
                            throw new ArgumentException("Every position requires xMm, yMm and zMm.");
                        positions.Add(p);
                        if (positions.Count > maxInstances)
                            throw new ArgumentException("Requested instance count exceeds maxInstances.");
                    }
                    if (positions.Count == 0)
                        throw new ArgumentException("At least one placement position is required.");

                    string via;
                    ISldWorks sw = host.GetConnectedApp(out via);
                    IModelDoc2 asmDoc = SwHelpers.RequireActiveDoc(sw);
                    if (asmDoc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document is not an Assembly.");

                    string asmTitle = asmDoc.GetTitle();
                    string ext = Path.GetExtension(componentPath).ToLowerInvariant();
                    int compType = ext == ".sldasm"
                        ? (int)swDocumentTypes_e.swDocASSEMBLY
                        : ext == ".sldprt"
                            ? (int)swDocumentTypes_e.swDocPART
                            : (int)swDocumentTypes_e.swDocNONE;
                    if (compType == (int)swDocumentTypes_e.swDocNONE)
                        throw new ArgumentException("componentPath must end with .SLDPRT or .SLDASM.");

                    int openErrors = 0, openWarnings = 0;
                    sw.OpenDoc6(componentPath, compType, (int)swOpenDocOptions_e.swOpenDocOptions_Silent,
                        configuration, ref openErrors, ref openWarnings);
                    int activateErrors = 0;
                    sw.ActivateDoc3(asmTitle, false, (int)swRebuildOnActivation_e.swUserDecision, ref activateErrors);

                    var assembly = (IAssemblyDoc)asmDoc;
                    var added = new List<Dictionary<string, object>>();
                    foreach (var p in positions)
                    {
                        double x = JsonHelper.RequireDouble(p, "xMm") / 1000.0;
                        double y = JsonHelper.RequireDouble(p, "yMm") / 1000.0;
                        double z = JsonHelper.RequireDouble(p, "zMm") / 1000.0;
                        IComponent2 component = assembly.AddComponent5(
                            componentPath,
                            (int)swAddComponentConfigOptions_e.swAddComponentConfigOptions_CurrentSelectedConfig,
                            "",
                            !string.IsNullOrEmpty(configuration),
                            configuration,
                            x, y, z);
                        if (component == null)
                            throw new InvalidOperationException("SolidWorks failed while inserting instance " + (added.Count + 1) +
                                ". " + added.Count + " instance(s) were inserted before the failure.");

                        added.Add(new Dictionary<string, object>
                        {
                            { "name", component.Name2 ?? "" },
                            { "label", JsonHelper.GetString(p, "name", "") },
                            { "path", component.GetPathName() ?? componentPath },
                            { "xMm", x * 1000.0 },
                            { "yMm", y * 1000.0 },
                            { "zMm", z * 1000.0 }
                        });
                    }

                    bool rebuilt = asmDoc.EditRebuild3();
                    return new Dictionary<string, object>
                    {
                        { "insertedCount", added.Count },
                        { "components", added },
                        { "rebuilt", rebuilt },
                        { "orientationNote", "All inserted instances retain the source component orientation. Use mates or a separately validated transform operation to orient stations radially." }
                    };
                }));

            Add(tools, "sw_get_component_tree",
                "Return the hierarchical component tree of the active Assembly, including component names, paths, suppression state and child counts. Read-only.",
                ToolSchema.Obj(null),
                args => host.RunOnSta(() =>
                {
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document is not an Assembly.");
                    IAssemblyDoc assembly = (IAssemblyDoc)doc;
                    object raw = assembly.GetComponents(true);
                    object[] roots = raw as object[];
                    var tree = new List<Dictionary<string, object>>();
                    if (roots != null)
                    {
                        foreach (object item in roots)
                        {
                            IComponent2 component = item as IComponent2;
                            if (component != null) tree.Add(DescribeComponentTree(component, 0));
                        }
                    }
                    return new Dictionary<string, object> {
                        { "document", doc.GetTitle() ?? "" }, { "rootCount", tree.Count }, { "components", tree }
                    };
                }));

            Add(tools, "sw_get_component_transforms",
                "Read component transforms in the active Assembly. Returns the SolidWorks transform matrix data when available; read-only.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "topLevelOnly", ToolSchema.Prop("boolean", "Return only top-level components (default false).") }
                }),
                args => host.RunOnSta(() =>
                {
                    bool topOnly = JsonHelper.GetBool(args, "topLevelOnly", false);
                    string via;
                    ISldWorks sw = host.GetConnectedApp(out via);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document is not an Assembly.");

                    var assembly = (IAssemblyDoc)doc;
                    var result = new List<Dictionary<string, object>>();
                    object raw = assembly.GetComponents(topOnly);
                    var components = raw as object[];
                    if (components != null)
                    {
                        foreach (object item in components)
                        {
                            var component = item as IComponent2;
                            if (component == null) continue;
                            var transform = component.Transform2;
                            var matrix = transform != null ? transform.ArrayData as double[] : null;
                            result.Add(new Dictionary<string, object>
                            {
                                { "name", component.Name2 ?? "" },
                                { "path", component.GetPathName() ?? "" },
                                { "suppressed", component.IsSuppressed() },
                                { "transformArrayData", matrix ?? new double[0] }
                            });
                        }
                    }

                    return new Dictionary<string, object>
                    {
                        { "componentCount", result.Count },
                        { "components", result },
                        { "transformNote", "Transform array layout follows the SolidWorks MathTransform API. Values are returned unchanged; do not treat them as XYZ-only coordinates." }
                    };
                }));
        }

        private static void Add(
            Dictionary<string, McpToolDef> tools,
            string name,
            string description,
            Dictionary<string, object> schema,
            Func<Dictionary<string, object>, object> handler)
        {
            tools.Add(name, new McpToolDef
            {
                Name = name,
                Description = description,
                InputSchema = schema,
                ReadOnly = name == "sw_get_component_transforms" || name == "sw_get_component_tree",
                Handler = handler
            });
        }
    }
}
