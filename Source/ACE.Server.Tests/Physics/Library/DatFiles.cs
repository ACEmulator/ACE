using System;
using System.IO;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.DatLoader;
using ACE.Physics.Common;

using OldObjectMaint = global::ACE.Server.Physics.Common.ObjectMaint;
using OldPhysicsEngine = global::ACE.Server.Physics.PhysicsEngine;
using OldSmartBox = global::ACE.Server.Physics.Common.SmartBox;

namespace ACE.Server.Tests.Physics.Library
{
    /// <summary>
    /// The client's dat files, for the tests that compare geometry read from them. A build server does not have them:
    /// without them such a test is inconclusive, not failed.<para />
    /// They are looked for in the folder that the environment variable ACE_DAT_FILES names, and then where the dat loader's tests look.
    /// </summary>
    internal static class DatFiles
    {
        public const string Variable = "ACE_DAT_FILES";

        private const string DefaultFolder = @"C:\Turbine\Asheron's Call\";

        private static readonly object Gate = new object();

        private static PhysicsData data;

        /// <summary>
        /// Opens the dat files once, for ACE.Server's physics (through the dat manager) and for the library, and puts
        /// ACE.Server's physics in the server's mode.
        /// </summary>
        public static PhysicsData Require()
        {
            lock (Gate)
            {
                if (data != null)
                    return data;

                var folder = Environment.GetEnvironmentVariable(Variable);

                if (string.IsNullOrEmpty(folder))
                    folder = DefaultFolder;

                foreach (var name in new[] { "client_portal.dat", "client_cell_1.dat" })
                {
                    if (!File.Exists(Path.Combine(folder, name)))
                        Assert.Inconclusive($"{Path.Combine(folder, name)} was not found. This test reads the client's dat files: set {Variable} to their folder.");
                }

                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

                if (DatManager.PortalDat == null || DatManager.CellDat == null)
                    DatManager.Initialize(folder, true);

                if (OldPhysicsEngine.Instance == null)
                    _ = new OldPhysicsEngine(new OldObjectMaint(), new OldSmartBox());

                OldPhysicsEngine.Instance.Server = true;

                // the server's height table is read when its class is first used, which a test without dat files may have done before now
                global::ACE.Server.Physics.Common.LandDefs.LandHeightTable ??= DatManager.PortalDat.RegionDesc.LandDefs.LandHeightTable;

                data = new PhysicsData(DatManager.PortalDat, DatManager.CellDat);

                return data;
            }
        }
    }
}
