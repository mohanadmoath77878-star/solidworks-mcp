using System;
using System.Collections.Generic;
using System.IO;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Rotary carousel placement helpers. Coordinates and radius are millimetres; angles are degrees.
    /// The generated transforms rotate each station about the assembly Z axis.
    /// </summary>
    internal static class RotaryAssemblyTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            Add(tools, "sw_add_radial_components",
                "Insert repeated instances of a Part or subassembly on a circular pitch around the assembly Z axis. Each instance is rotated tangentially by its station angle. Radius and center coordinates are in mm; angles are in degrees.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "componentPath", ToolSchema.Prop("string", "Full path to source .SLDPRT or .SLDASM.") },
                    { "count", ToolSchema.Prop("integer", "Number of stations, 2..120.") },
                    { "radiusMm", ToolSchema.Prop("number", "Circular pitch radius in mm; must be positive.") },
                    { "centerXMm", ToolSchema.Prop("number", "Carousel center X in mm (default 0).") },
                    { "centerYMm", ToolSchema.Prop("number", "Carousel center Y in mm (default 0).") },
                    { "zMm", ToolSchema.Prop("number", "Station insertion height in mm (default 0).") },
                    { "startAngleDeg", ToolSchema.Prop("number", "First station angle in degrees (default 0).") },
                    { "configuration", ToolSchema.Prop("string", "Optional referenced configuration.") },
                    { "tangentOrientation", ToolSchema.Prop("boolean", "Rotate each component about Z by its station angle (default true).") }
                }, "componentPath", "count", "radiusMm"),
                args => host.RunOnSta(() =>
                {
                    string path = JsonHelper.RequireString(args, "componentPath");
                    int count = JsonHelper.GetInt(args, "count", 0);
                    double radius = JsonHelper.RequireDouble(args, "radiusMm");
                    double cx = JsonHelper.GetDouble(args, "centerXMm", 0);
                    double cy = JsonHelper.GetDouble(args, "centerYMm", 0);
                    double z = JsonHelper.GetDouble(args, "zMm", 0);
                    double start = JsonHelper.GetDouble(args, "startAngleDeg", 0);
                    string cfg = JsonHelper.GetString(args, "configuration", "");
                    bool tangent = JsonHelper.GetBool(args, "tangentOrientation", true);
                    if (count < 2 || count > 120) throw new ArgumentOutOfRangeException("count", "count must be between 2 and 120.");
                    if (radius <= 0) throw new ArgumentOutOfRangeException("radiusMm", "radiusMm must be positive.");
                    if (!File.Exists(path)) throw new FileNotFoundException("Component file not found: " + path);
                    string ext = Path.GetExtension(path).ToLowerInvariant();
                    int docType = ext == ".sldprt" ? (int)swDocumentTypes_e.swDocPART :
                        ext == ".sldasm" ? (int)swDocumentTypes_e.swDocASSEMBLY : (int)swDocumentTypes_e.swDocNONE;
                    if (docType == (int)swDocumentTypes_e.swDocNONE) throw new ArgumentException("componentPath must be .SLDPRT or .SLDASM.");

                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document must be an Assembly.");
                    string asmTitle = doc.GetTitle();
                    int openErrors = 0, openWarnings = 0;
                    sw.OpenDoc6(path, docType, (int)swOpenDocOptions_e.swOpenDocOptions_Silent, cfg, ref openErrors, ref openWarnings);
                    int activateErrors = 0;
                    sw.ActivateDoc3(asmTitle, false, (int)swRebuildOnActivation_e.swUserDecision, ref activateErrors);
                    IAssemblyDoc asm = (IAssemblyDoc)doc;
                    IMathUtility math = sw.GetMathUtility() as IMathUtility;
                    if (math == null) throw new InvalidOperationException("SolidWorks MathUtility is unavailable.");

                    var inserted = new List<Dictionary<string, object>>();
                    for (int i = 0; i < count; i++)
                    {
                        double angle = start + 360.0 * i / count;
                        double rad = angle * Math.PI / 180.0;
                        double x = (cx + radius * Math.Cos(rad)) / 1000.0;
                        double y = (cy + radius * Math.Sin(rad)) / 1000.0;
                        double zz = z / 1000.0;
                        IComponent2 comp = asm.AddComponent5(path,
                            (int)swAddComponentConfigOptions_e.swAddComponentConfigOptions_CurrentSelectedConfig,
                            "", !string.IsNullOrEmpty(cfg), cfg, x, y, zz);
                        if (comp == null)
                            throw new InvalidOperationException("Insertion failed at station " + (i + 1) + "; " + inserted.Count + " components were already inserted.");

                        if (tangent)
                        {
                            double a = rad;
                            double c = Math.Cos(a), s = Math.Sin(a);
                            double[] data = new double[] {
                                c, s, 0,
                                -s, c, 0,
                                0, 0, 1,
                                x, y, zz,
                                1, 0, 0, 0
                            };
                            IMathTransform transform = math.CreateTransform(data) as IMathTransform;
                            if (transform == null) throw new InvalidOperationException("Could not create transform for station " + (i + 1) + ".");
                            comp.Transform2 = transform;
                        }
                        inserted.Add(new Dictionary<string, object> {
                            { "station", i + 1 }, { "component", comp.Name2 ?? "" },
                            { "angleDeg", angle }, { "xMm", x * 1000.0 }, { "yMm", y * 1000.0 }, { "zMm", z }
                        });
                    }
                    bool rebuilt = doc.EditRebuild3();
                    return new Dictionary<string, object> {
                        { "insertedCount", inserted.Count }, { "stations", inserted }, { "rebuilt", rebuilt },
                        { "axis", "Assembly Z axis" },
                        { "orientation", tangent ? "Each component rotated about Z by its station angle." : "Source orientation preserved." },
                        { "warning", "Verify the source subassembly origin and local radial direction in a disposable assembly before using this placement as a production layout." }
                    };
                }));
        }

        private static void Add(Dictionary<string, McpToolDef> tools, string name, string description,
            Dictionary<string, object> schema, Func<Dictionary<string, object>, object> handler)
        {
            tools.Add(name, new McpToolDef { Name = name, Description = description, InputSchema = schema,
                ReadOnly = false, Handler = handler });
        }
    }
}
