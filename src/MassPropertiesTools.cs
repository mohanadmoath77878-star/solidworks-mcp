using System;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace SolidWorksMcp
{
    /// <summary>
    /// Read-only mass-property inspection for the active Part or Assembly.
    /// Uses SolidWorks' native mass-property calculation in system units.
    /// </summary>
    internal static class MassPropertiesTools
    {
        public static void RegisterAll(Dictionary<string, McpToolDef> tools, SolidWorksHost host)
        {
            Add(tools, "sw_get_mass_properties",
                "Return mass, volume, surface area, center of mass, and principal moments for the active Part or Assembly. Read-only; values use SolidWorks system units (SI).",
                ToolSchema.Obj(null),
                args => host.RunOnSta(() =>
                {
                    ISldWorks sw = host.GetConnectedApp(out _);
                    IModelDoc2 doc = SwHelpers.RequireActiveDoc(sw);
                    int type = doc.GetType();
                    if (type != (int)swDocumentTypes_e.swDocPART &&
                        type != (int)swDocumentTypes_e.swDocASSEMBLY)
                        throw new InvalidOperationException("The active document must be a Part or Assembly.");

                    IMassProperty massProperty = doc.Extension.CreateMassProperty() as IMassProperty;
                    if (massProperty == null)
                        throw new InvalidOperationException("SolidWorks could not create a mass-property calculator.");

                    massProperty.UseSystemUnits = true;

                    double[] center = massProperty.CenterOfMass as double[];
                    double[] principalMoments = massProperty.PrincipalMomentsOfInertia as double[];

                    return new Dictionary<string, object>
                    {
                        { "document", doc.GetTitle() ?? "" },
                        { "documentType", SwHelpers.DocTypeName(type) },
                        { "units", new Dictionary<string, string>
                            {
                                { "mass", "kg" },
                                { "volume", "m^3" },
                                { "surfaceArea", "m^2" },
                                { "centerOfMass", "m" },
                                { "principalMomentsOfInertia", "kg*m^2" }
                            }
                        },
                        { "massKg", massProperty.Mass },
                        { "volumeM3", massProperty.Volume },
                        { "surfaceAreaM2", massProperty.SurfaceArea },
                        { "centerOfMassMeters", center ?? new double[0] },
                        { "principalMomentsOfInertiaKgM2", principalMoments ?? new double[0] }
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
                ReadOnly = true,
                Handler = handler
            });
        }
    }
}
