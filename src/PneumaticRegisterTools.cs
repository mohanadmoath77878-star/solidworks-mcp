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
                    ValidateRecordField(component, "componentTag", true);
                    ValidateRecordField(port, "portTag", true);
                    ValidateRecordField(service, "service", true);
                    ValidateRecordField(notes, "notes", false);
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
                    ValidateRecordField(fc, "fromComponent", true);
                    ValidateRecordField(fp, "fromPort", true);
                    ValidateRecordField(tc, "toComponent", true);
                    ValidateRecordField(tp, "toPort", true);
                    ValidateRecordField(circuit, "circuit", true);
                    ValidateRecordField(line, "lineTag", true);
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

            AddReadOnly(tools, "sw_validate_pneumatic_register",
                "Read-only consistency check for the document pneumatic metadata register. Checks whether each connection endpoint refers to a registered port and reports malformed or self-loop connections. It does not validate pressure, flow, tube sizing or safety.",
                ToolSchema.Obj(new Dictionary<string, object>()),
                args => host.RunOnSta(() =>
                {
                    ICustomPropertyManager mgr = GetManager(host);
                    object rawNames = null, rawTypes = null, rawValues = null, rawResolved = null, rawLinks = null;
                    int count = mgr.GetAll3(ref rawNames, ref rawTypes, ref rawValues, ref rawResolved, ref rawLinks);
                    string[] names = rawNames as string[];
                    string[] values = rawValues as string[];
                    var ports = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var issues = new List<string>();
                    var lineRows = new List<KeyValuePair<string, string>>();
                    if (names != null)
                    {
                        for (int i = 0; i < count && i < names.Length; i++)
                        {
                            string value = values != null && i < values.Length ? values[i] : "";
                            if (names[i].StartsWith("PNEU_PORT_", StringComparison.OrdinalIgnoreCase))
                            {
                                string component = Field(value, "component");
                                string port = Field(value, "port");
                                if (string.IsNullOrWhiteSpace(component) || string.IsNullOrWhiteSpace(port))
                                    issues.Add("Malformed port record: " + names[i]);
                                else ports.Add(component + ":" + port);
                            }
                            else if (names[i].StartsWith("PNEU_LINE_", StringComparison.OrdinalIgnoreCase))
                                lineRows.Add(new KeyValuePair<string, string>(names[i], value));
                        }
                    }
                    int checkedLines = 0;
                    foreach (KeyValuePair<string, string> row in lineRows)
                    {
                        checkedLines++;
                        string from = Field(row.Value, "from");
                        string to = Field(row.Value, "to");
                        string circuit = Field(row.Value, "circuit");
                        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) || string.IsNullOrWhiteSpace(circuit))
                        {
                            issues.Add("Malformed connection record: " + row.Key);
                            continue;
                        }
                        if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
                            issues.Add("Self-loop connection: " + row.Key + " (" + from + ")");
                        if (!ports.Contains(from)) issues.Add("Unregistered source port in " + row.Key + ": " + from);
                        if (!ports.Contains(to)) issues.Add("Unregistered destination port in " + row.Key + ": " + to);
                    }
                    return new Dictionary<string, object> {
                        { "valid", issues.Count == 0 }, { "registeredPorts", ports.Count },
                        { "connectionRecords", checkedLines }, { "issueCount", issues.Count },
                        { "issues", issues.ToArray() },
                        { "scope", "Metadata consistency only; not pneumatic design, pressure, flow, sizing or safety validation." }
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

        private static void ValidateRecordField(string value, string fieldName, bool required)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                if (required) throw new ArgumentException(fieldName + " cannot be blank.");
                return;
            }
            if (value.IndexOf(';') >= 0 || value.IndexOf('=') >= 0 ||
                value.IndexOf('\r') >= 0 || value.IndexOf('\n') >= 0 ||
                (fieldName.IndexOf("Component", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 fieldName.IndexOf("Port", StringComparison.OrdinalIgnoreCase) >= 0) && value.IndexOf(':') >= 0)
                throw new ArgumentException(fieldName + " contains a reserved delimiter (;, =, :, or newline).");
        }

        private static string Field(string record, string field)
        {
            if (string.IsNullOrEmpty(record)) return "";
            string prefix = field + "=";
            string[] parts = record.Split(';');
            foreach (string part in parts)
                if (part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return part.Substring(prefix.Length).Trim();
            return "";
        }

        private static string Safe(string value)
        {
            var b = new StringBuilder();
            foreach (char ch in value)
                if (char.IsLetterOrDigit(ch) || ch == '_' || ch == '-') b.Append(ch);
                else b.Append('_');
            return b.ToString();
        }

        private static void AddReadOnly(Dictionary<string, McpToolDef> tools, string name, string description,
            Dictionary<string, object> schema, Func<Dictionary<string, object>, object> handler)
        {
            tools.Add(name, new McpToolDef { Name = name, Description = description,
                InputSchema = schema, ReadOnly = true, Handler = handler });
        }

        private static void Add(Dictionary<string, McpToolDef> tools, string name, string description,
            Dictionary<string, object> schema, Func<Dictionary<string, object>, object> handler)
        {
            tools.Add(name, new McpToolDef { Name = name, Description = description,
                InputSchema = schema, ReadOnly = false, Handler = handler });
        }
    }
}
