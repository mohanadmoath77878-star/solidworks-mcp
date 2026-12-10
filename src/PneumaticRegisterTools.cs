using System;
using System.Collections.Generic;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Lightweight engineering register stored as document-level custom properties.
    /// This records pneumatic connectivity metadata; it does not create physical tubing or validate pressure design.
    /// </summary>
    internal static class PneumaticRegisterTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            Add(tools, "sw_register_pneumatic_port",
                "Register a tagged pneumatic port in the active Part or Assembly using document custom properties. Stores component tag, port tag, service and nominal design metadata; does not model a physical port.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "componentTag", ToolSchema.Prop("string", "Equipment tag, e.g. VLV-01 or MAN-01.") },
                    { "portTag", ToolSchema.Prop("string", "Unique port tag, e.g. P, A, R, PREBLOW-IN.") },
                    { "service", ToolSchema.Prop("string", "Circuit service: pre-blow, intermediate blow, final blow, exhaust, recovery, stretch cylinder, etc.") },
                    { "nominalPressureBar", ToolSchema.Prop("number", "Optional nominal pressure in bar; informational only.") },
                    { "nominalTubeOdMm", ToolSchema.Prop("number", "Optional tube outside diameter in mm; informational only.") },
                    { "notes", ToolSchema.Prop("string", "Optional engineering note.") },
                    { "replaceExisting", ToolSchema.Prop("boolean", "Allow replacing an existing port record (default false).") }
                }, "componentTag", "portTag", "service"),
                args => host.RunOnSta(() =>
                {
                    string component = JsonHelper.RequireString(args, "componentTag").Trim();
                    string port = JsonHelper.RequireString(args, "portTag").Trim();
                    string service = JsonHelper.RequireString(args, "service").Trim();
                    double pressure = JsonHelper.GetDouble(args, "nominalPressureBar", -1);
                    double tube = JsonHelper.GetDouble(args, "nominalTubeOdMm", -1);
                    string notes = JsonHelper.GetString(args, "notes", "");
                    bool replace = JsonHelper.GetBool(args, "replaceExisting", false);
                    if (component.Length == 0 || port.Length == 0 || service.Length == 0)
                        throw new ArgumentException("componentTag, portTag and service cannot be blank.");
                    if (pressure < -0.000001 || tube < -0.000001)
                        throw new ArgumentOutOfRangeException("Nominal pressure and tube OD must be non-negative when supplied.");
                    string key = "PNEU_PORT_" + Safe(component) + "_" + Safe(port);
                    string value = "component=" + component + ";port=" + port + ";service=" + service +
                        ";nominalPressureBar=" + (pressure < 0 ? "" : pressure.ToString(System.Globalization.CultureInfo.InvariantCulture)) +
                        ";nominalTubeOdMm=" + (tube < 0 ? "" : tube.ToString(System.Globalization.CultureInfo.InvariantCulture)) +
                        ";notes=" + notes;
                    ICustomPropertyManager mgr = GetManager(host);
                    object rawNames = mgr.GetNames();
                    string[] names = rawNames as string[];
                    bool exists = false;
                    if (names != null) foreach (string n in names) if (string.Equals(n, key, StringComparison.OrdinalIgnoreCase)) exists = true;
                    if (exists && !replace)
                        throw new InvalidOperationException("Port record already exists: " + key + ". Set replaceExisting=true to replace it.");
                    int rc = mgr.Add3(key, (int)swCustomInfoType_e.swCustomInfoText, value,
                        (int)swCustomPropertyAddOption_e.swCustomPropertyDeleteAndAdd);
                    return new Dictionary<string, object> {
                        { "registered", true }, { "propertyName", key }, { "componentTag", component },
                        { "portTag", port }, { "service", service }, { "resultCode", rc },
                        { "note", "Metadata only; no physical geometry, flow calculation, pressure rating or safety validation was created." }
                    };
                }));

            Add(tools, "sw_register_pneumatic_connection",
                "Register a pneumatic connection between two previously defined component/port tags in the active document. Stores a traceable connection record as a custom property; does not create tubing geometry.",
                ToolSchema.Obj(new Dictionary<string, object>
                {
                    { "fromComponent", ToolSchema.Prop("string", "Source equipment tag.") },
                    { "fromPort", ToolSchema.Prop("string", "Source port tag.") },
                    { "toComponent", ToolSchema.Prop("string", "Destination equipment tag.") },
                    { "toPort", ToolSchema.Prop("string", "Destination port tag.") },
                    { "circuit", ToolSchema.Prop("string", "Circuit/service identifier.") },
                    { "lineTag", ToolSchema.Prop("string", "Unique pneumatic line tag.") },
                    { "tubeOdMm", ToolSchema.Prop("number", "Optional tube outside diameter in mm.") },
                    { "replaceExisting", ToolSchema.Prop("boolean", "Allow replacing an existing line record (default false).") }
                }, "fromComponent", "fromPort", "toComponent", "toPort", "circuit", "lineTag"),
                args => host.RunOnSta(() =>
                {
                    string fc = JsonHelper.RequireString(args, "fromComponent").Trim();
                    string fp = JsonHelper.RequireString(args, "fromPort").Trim();
                    string tc = JsonHelper.RequireString(args, "toComponent").Trim();
                    string tp = JsonHelper.RequireString(args, "toPort").Trim();
                    string circuit = JsonHelper.RequireString(args, "circuit").Trim();
                    string line = JsonHelper.RequireString(args, "lineTag").Trim();
                    double tube = JsonHelper.GetDouble(args, "tubeOdMm", -1);
                    bool replace = JsonHelper.GetBool(args, "replaceExisting", false);
                    if (fc.Length == 0 || fp.Length == 0 || tc.Length == 0 || tp.Length == 0 || circuit.Length == 0 || line.Length == 0)
                        throw new ArgumentException("All connection identifiers are required.");
                    if (tube < -0.000001) throw new ArgumentOutOfRangeException("tubeOdMm", "Tube OD must be non-negative.");
                    string key = "PNEU_LINE_" + Safe(line);
                    string value = "from=" + fc + ":" + fp + ";to=" + tc + ":" + tp + ";circuit=" + circuit +
                        ";lineTag=" + line + ";tubeOdMm=" + (tube < 0 ? "" : tube.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    ICustomPropertyManager mgr = GetManager(host);
                    string[] names = mgr.GetNames() as string[];
                    bool exists = false;
                    if (names != null) foreach (string n in names) if (string.Equals(n, key, StringComparison.OrdinalIgnoreCase)) exists = true;
                    if (exists && !replace)
                        throw new InvalidOperationException("Line record already exists: " + key + ". Set replaceExisting=true to replace it.");
                    int rc = mgr.Add3(key, (int)swCustomInfoType_e.swCustomInfoText, value,
                        (int)swCustomPropertyAddOption_e.swCustomPropertyDeleteAndAdd);
                    return new Dictionary<string, object> {
                        { "registered", true }, { "propertyName", key }, { "lineTag", line },
                        { "from", fc + ":" + fp }, { "to", tc + ":" + tp }, { "circuit", circuit },
                        { "resultCode", rc }, { "note", "Metadata only; port existence and pneumatic suitability must be verified separately." }
                    };
                }));
        }

        private static ICustomPropertyManager GetManager(SolidWorksHost host)
        {
            ISldWorks sw = host.GetConnectedApp(out _);
            IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
            if (doc.GetType() != (int)swDocumentTypes_e.swDocPART &&
                doc.GetType() != (int)swDocumentTypes_e.swDocASSEMBLY)
                throw new InvalidOperationException("Active document must be a Part or Assembly.");
            return doc.Extension.CustomPropertyManager[""];
        }

        private static string Safe(string value)
        {
            var b = new StringBuilder();
            foreach (char ch in value)
                if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-') b.Append(ch);
                else b.Append('_');
            return b.ToString();
        }

        private static void Add(Dictionary<string, McpToolDef> tools, string name, string description,
            Dictionary<string, object> schema, Func<Dictionary<string, object>, object> handler)
        {
            tools.Add(name, new McpToolDef { Name = name, Description = description,
                InputSchema = schema, ReadOnly = false, Handler = handler });
        }
    }
}
