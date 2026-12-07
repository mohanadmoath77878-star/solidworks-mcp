using System;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Read-only geometry inspection tools used to verify generated mold geometry.
    /// Add this file to the existing project and register it from Program.BuildTools.
    /// </summary>
    internal static class GeometryInspectionTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            Add(tools, "sw_inspect_solid_bodies",
                "List all solid bodies in the active Part document with volume (m^3) and axis-aligned bounding box (meters). Read-only.",
                ToolSchema.Obj(null),
                args => host.RunOnSta(() =>
                {
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocPART)
                        throw new InvalidOperationException("The active document must be a Part.");

                    IPartDoc part = doc as IPartDoc;
                    object raw = part.GetBodies2((int)swBodyType_e.swSolidBody, false);
                    object[] bodies = raw as object[];
                    var items = new List<Dictionary<string, object>>();
                    if (bodies != null)
                    {
                        for (int i = 0; i < bodies.Length; i++)
                        {
                            IBody2 body = bodies[i] as IBody2;
                            if (body == null) continue;
                            items.Add(DescribeBody(body, i));
                        }
                    }

                    return new Dictionary<string, object>
                    {
                        { "document", doc.GetTitle() ?? "" },
                        { "bodyType", "Solid" },
                        { "count", items.Count },
                        { "units", "meters; volume in cubic meters" },
                        { "bodies", items }
                    };
                }));

            Add(tools, "sw_get_solid_body_geometry",
                "Return volume and axis-aligned bounding box for one solid body in the active Part, selected by zero-based index from sw_inspect_solid_bodies. Read-only.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "bodyIndex", ToolSchema.Prop("integer", "Zero-based body index from sw_inspect_solid_bodies.") }
                }, "bodyIndex"),
                args => host.RunOnSta(() =>
                {
                    int index = JsonHelper.GetInt(args, "bodyIndex", -1);
                    if (index < 0) throw new ArgumentOutOfRangeException("bodyIndex", "bodyIndex must be zero or greater.");

                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocPART)
                        throw new InvalidOperationException("The active document must be a Part.");

                    IPartDoc part = doc as IPartDoc;
                    object[] bodies = part.GetBodies2((int)swBodyType_e.swSolidBody, false) as object[];
                    if (bodies == null || index >= bodies.Length)
                        throw new ArgumentOutOfRangeException("bodyIndex", "No solid body exists at index " + index + ".");

                    IBody2 body = bodies[index] as IBody2;
                    if (body == null) throw new InvalidOperationException("SolidWorks returned an invalid body at index " + index + ".");
                    return DescribeBody(body, index);
                }));
        }

        private static Dictionary<string, object> DescribeBody(IBody2 body, int index)
        {
            object rawBox = body.GetBodyBox();
            double[] box = rawBox as double[];
            if (box == null || box.Length < 6)
                throw new InvalidOperationException("SolidWorks did not return a valid body bounding box.");

            return new Dictionary<string, object>
            {
                { "index", index },
                { "volume_m3", body.GetVolume() },
                { "boundingBox_m", new Dictionary<string, object>
                    {
                        { "minX", box[0] }, { "minY", box[1] }, { "minZ", box[2] },
                        { "maxX", box[3] }, { "maxY", box[4] }, { "maxZ", box[5] },
                        { "sizeX", box[3] - box[0] }, { "sizeY", box[4] - box[1] }, { "sizeZ", box[5] - box[2] }
                    }
                }
            };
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
                ReadOnly = true,
                Handler = handler
            });
        }
    }
}
