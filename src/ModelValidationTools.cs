using System;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Rebuild and feature-tree diagnostics. A successful rebuild is not a substitute for interference or motion checks.
    /// </summary>
    internal static class ModelValidationTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            tools.Add("sw_rebuild_and_validate", new McpToolDef
            {
                Name = "sw_rebuild_and_validate",
                Description = "Rebuild the active Part or Assembly and report rebuild result plus feature-tree diagnostics. Does not claim interference-free or motion-safe geometry.",
                InputSchema = ToolSchema.Obj(null),
                ReadOnly = false,
                Handler = args => host.RunOnSta(() =>
                {
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    int type = doc.GetType();
                    if (type != (int)swDocumentTypes_e.swDocPART &&
                        type != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("Active document must be a Part or Assembly.");

                    bool rebuilt = doc.EditRebuild3();
                    var features = new List<Dictionary<string, object>>();
                    IFeature feature = doc.FirstFeature() as IFeature;
                    int guard = 0;
                    while (feature != null && guard < 2000)
                    {
                        features.Add(new Dictionary<string, object> {
                            { "name", feature.Name ?? "" },
                            { "type", feature.GetTypeName2() ?? "" },
                            { "suppressed", feature.IsSuppressed2((int)swInConfigurationOpts_e.swThisConfiguration, null) }
                        });
                        feature = feature.GetNextFeature() as IFeature;
                        guard++;
                    }
                    return new Dictionary<string, object> {
                        { "document", doc.GetTitle() ?? "" },
                        { "documentType", SwHelpers.DocTypeName(type) },
                        { "rebuildSucceeded", rebuilt },
                        { "featureCount", features.Count },
                        { "featureTraversalTruncated", guard >= 2000 },
                        { "features", features },
                        { "validationLimit", "This reports rebuild and feature-tree state only. It does not perform interference, clearance, mate-DOF, pressure, or motion validation." }
                    };
                })
            });
        }
    }
}
