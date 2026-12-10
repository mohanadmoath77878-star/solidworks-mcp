using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// CSV exports for assembly BOM and pneumatic custom-property registers.
    /// </summary>
    internal static class EngineeringExportTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            Add(tools, "sw_export_assembly_bom_csv",
                "Export a basic assembly BOM CSV grouped by component file path and referenced configuration. Includes quantity and component name. Does not infer purchased-part metadata.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "outputPath", ToolSchema.Prop("string", "Full output CSV path.") },
                    { "topLevelOnly", ToolSchema.Prop("boolean", "Count only top-level components (default false).") },
                    { "confirmOverwrite", ToolSchema.Prop("boolean", "Must be true to overwrite an existing file (default false).") }
                }, "outputPath"),
                args => host.RunOnSta(() =>
                {
                    string path = JsonHelper.RequireString(args, "outputPath");
                    bool topOnly = JsonHelper.GetBool(args, "topLevelOnly", false);
                    bool overwrite = JsonHelper.GetBool(args, "confirmOverwrite", false);
                    PreparePath(path, overwrite);
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document must be an Assembly.");
                    object raw = ((IAssemblyDoc)doc).GetComponents(topOnly);
                    object[] components = raw as object[];
                    var grouped = new SortedDictionary<string, BomRow>(StringComparer.OrdinalIgnoreCase);
                    if (components != null)
                    {
                        foreach (object item in components)
                        {
                            IComponent2 comp = item as IComponent2;
                            if (comp == null || comp.IsSuppressed()) continue;
                            string file = comp.GetPathName() ?? "";
                            string cfg = comp.ReferencedConfiguration ?? "";
                            string key = file + "|" + cfg;
                            BomRow row;
                            if (!grouped.TryGetValue(key, out row))
                            {
                                row = new BomRow { File = file, Configuration = cfg, Name = comp.Name2 ?? "" };
                                grouped.Add(key, row);
                            }
                            row.Quantity++;
                        }
                    }
                    var sb = new StringBuilder();
                    sb.AppendLine("Item,Component,FilePath,Configuration,Quantity");
                    int index = 1;
                    foreach (BomRow row in grouped.Values)
                        sb.Append(index++).Append(',').Append(Q(row.Name)).Append(',').Append(Q(row.File)).Append(',')
                          .Append(Q(row.Configuration)).Append(',').Append(row.Quantity).AppendLine();
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                    return new Dictionary<string, object> {
                        { "exported", true }, { "path", path }, { "lineItems", grouped.Count },
                        { "componentInstances", grouped.Values.Sum(x => x.Quantity) },
                        { "scope", topOnly ? "Top-level only" : "All returned components, including subassembly contents where SolidWorks exposes them" }
                    };
                }));

            Add(tools, "sw_export_pneumatic_connection_list",
                "Export document-level PNEU_LINE_* custom properties to CSV. These records are engineering metadata only and are not a verified pneumatic schematic.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "outputPath", ToolSchema.Prop("string", "Full output CSV path.") },
                    { "confirmOverwrite", ToolSchema.Prop("boolean", "Must be true to overwrite an existing file (default false).") }
                }, "outputPath"),
                args => host.RunOnSta(() =>
                {
                    string path = JsonHelper.RequireString(args, "outputPath");
                    bool overwrite = JsonHelper.GetBool(args, "confirmOverwrite", false);
                    PreparePath(path, overwrite);
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocPART &&
                        doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document must be a Part or Assembly.");
                    ICustomPropertyManager mgr = doc.Extension.CustomPropertyManager[""];
                    object namesObj = null, typesObj = null, valsObj = null, resolvedObj = null, linkObj = null;
                    int count = mgr.GetAll3(ref namesObj, ref typesObj, ref valsObj, ref resolvedObj, ref linkObj);
                    string[] names = namesObj as string[];
                    string[] values = valsObj as string[];
                    var sb = new StringBuilder();
                    sb.AppendLine("PropertyName,ConnectionRecord");
                    int rows = 0;
                    if (names != null)
                    {
                        for (int i = 0; i < count && i < names.Length; i++)
                        {
                            if (!names[i].StartsWith("PNEU_LINE_", StringComparison.OrdinalIgnoreCase)) continue;
                            string value = values != null && i < values.Length ? values[i] : "";
                            sb.Append(Q(names[i])).Append(',').Append(Q(value)).AppendLine();
                            rows++;
                        }
                    }
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                    return new Dictionary<string, object> {
                        { "exported", true }, { "path", path }, { "connectionRecords", rows },
                        { "document", doc.GetTitle() ?? "" },
                        { "warning", "CSV contains stored custom-property records only; verify every endpoint, line size, pressure, flow and schematic independently." }
                    };
                }));
        }

            Add(tools, "sw_export_pneumatic_port_list",
                "Export document-level PNEU_PORT_* custom properties to CSV. These are registered metadata records, not verified physical ports.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "outputPath", ToolSchema.Prop("string", "Full output CSV path.") },
                    { "confirmOverwrite", ToolSchema.Prop("boolean", "Must be true to overwrite an existing file (default false).") }
                }, "outputPath"),
                args => host.RunOnSta(() =>
                {
                    string path = JsonHelper.RequireString(args, "outputPath");
                    bool overwrite = JsonHelper.GetBool(args, "confirmOverwrite", false);
                    PreparePath(path, overwrite);
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    if (doc.GetType() != (int)swDocumentTypes_e.swDocPART &&
                        doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document must be a Part or Assembly.");
                    ICustomPropertyManager mgr = doc.Extension.CustomPropertyManager[""];
                    object namesObj = null, typesObj = null, valsObj = null, resolvedObj = null, linkObj = null;
                    int count = mgr.GetAll3(ref namesObj, ref typesObj, ref valsObj, ref resolvedObj, ref linkObj);
                    string[] names = namesObj as string[];
                    string[] values = valsObj as string[];
                    var sb = new StringBuilder();
                    sb.AppendLine("PropertyName,PortRecord");
                    int rows = 0;
                    if (names != null)
                    {
                        for (int i = 0; i < count && i < names.Length; i++)
                        {
                            if (!names[i].StartsWith("PNEU_PORT_", StringComparison.OrdinalIgnoreCase)) continue;
                            string value = values != null && i < values.Length ? values[i] : "";
                            sb.Append(Q(names[i])).Append(',').Append(Q(value)).AppendLine();
                            rows++;
                        }
                    }
                    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
                    return new Dictionary<string, object> {
                        { "exported", true }, { "path", path }, { "portRecords", rows },
                        { "document", doc.GetTitle() ?? "" },
                        { "warning", "CSV contains stored custom-property records only; confirm physical port geometry, service, pressure and connection compatibility independently." }
                    };
                }));

        private static void PreparePath(string path, bool overwrite)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("outputPath cannot be blank.");
            if (File.Exists(path) && !overwrite)
                throw new InvalidOperationException("Target file already exists. Set confirmOverwrite=true to overwrite.");
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }

        private static string Q(string value)
        {
            return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        }

        private sealed class BomRow
        {
            public string File;
            public string Configuration;
            public string Name;
            public int Quantity;
        }

        private static void Add(Dictionary<string, McpToolDef> tools, string name, string description,
            Dictionary<string, object> schema, Func<Dictionary<string, object>, object> handler)
        {
            tools.Add(name, new McpToolDef { Name = name, Description = description,
                InputSchema = schema, ReadOnly = false, Handler = handler });
        }
    }
}
