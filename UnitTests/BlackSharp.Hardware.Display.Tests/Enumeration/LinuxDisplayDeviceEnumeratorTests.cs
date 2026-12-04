// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.Display.Tests.Parsing;

namespace BlackSharp.Hardware.Display.Tests.Enumeration
{
    /// <summary>
    /// Verifies the behavior of Linux display device enumerator.
    /// </summary>
    [TestClass]
    public sealed class LinuxDisplayDeviceEnumeratorTests
    {
        #region Public

        /// <summary>
        /// Verifies that reads connected DRM connector EDID and operating system modes.
        /// </summary>
        [TestMethod]
        public void ReadsConnectedDrmConnectorEdidAndOperatingSystemModes()
        {
            // Act
            var root = CreateTemporaryDirectory();

            // Assert
            try
            {
                var connector = Path.Combine(root, "card0-HDMI-A-1");

                Directory.CreateDirectory(connector);

                File.WriteAllText(Path.Combine(connector, "status")      , "connected\n");
                File.WriteAllText(Path.Combine(connector, "enabled")     , "enabled\n"  );
                File.WriteAllText(Path.Combine(connector, "connector_id"), "42\n"       );
                File.WriteAllText(Path.Combine(connector, "modes"), "1920x1080\n2560x1440\n1920x1080\ninvalid\n");

                File.WriteAllBytes(Path.Combine(connector, "edid"), EdidTestData.CreateCompleteBaseEdid());

                var enumerator   = CreateEnumerator(new DisplayHardwareProviderOptions(), root);
                var display      = enumerator.GetDisplays().Single();
                var topologyKeys = ((IDisplayTopologyEnumerator)enumerator).GetDisplayTopologyKeys();

                Assert.AreEqual("LinuxDRM/42"             , display.ID              );
                Assert.AreEqual("UltraPanel"              , display.Name            );
                Assert.AreEqual("Dell"                    , display.ManufacturerName);
                Assert.AreEqual("SN-42"                   , display.SerialNumber    );
                Assert.AreEqual(DisplayConnectionType.HDMI, display.ConnectionType  );

                Assert.IsTrue(display.IsActive);

                Assert.AreEqual(2, display.OperatingSystemModes.Count);

                Assert.IsTrue(display.OperatingSystemModes.All(mode => mode.Source == DisplayModeSource.OperatingSystem));

                Assert.IsNotNull(display.EDID);

                CollectionAssert.AreEqual(new[] { "LinuxDRM/42" }, topologyKeys.ToArray());
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that skips disconnected connectors unless explicitly included.
        /// </summary>
        [TestMethod]
        public void SkipsDisconnectedConnectorsUnlessExplicitlyIncluded()
        {
            // Act
            var root = CreateTemporaryDirectory();

            // Assert
            try
            {
                var connector = Path.Combine(root, "card1-eDP-1");

                Directory.CreateDirectory(connector);

                File.WriteAllText(Path.Combine(connector, "status"), "disconnected\n");

                var defaults = CreateEnumerator(new DisplayHardwareProviderOptions(), root);
                var includingDisconnected = CreateEnumerator(
                    new DisplayHardwareProviderOptions
                    {
                        IncludeDisconnectedDisplays = true,
                    },
                    root);

                Assert.AreEqual(0, defaults.GetDisplays().Count                                         );
                Assert.AreEqual(0, ((IDisplayTopologyEnumerator)defaults).GetDisplayTopologyKeys().Count);

                var display = includingDisconnected.GetDisplays().Single();

                Assert.IsFalse(display.IsActive);

                Assert.IsTrue(display.IsInternal);

                Assert.AreEqual(DisplayConnectionType.EmbeddedDisplayPort, display.ConnectionType);
                Assert.AreEqual("card1-eDP-1"                            , display.Name          );
                CollectionAssert.AreEqual(
                    new[] { "LinuxDRM/card1-eDP-1" },
                    ((IDisplayTopologyEnumerator)includingDisconnected)
                        .GetDisplayTopologyKeys()
                        .ToArray());
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that missing DRM root returns empty result.
        /// </summary>
        [TestMethod]
        public void MissingDrmRootReturnsEmptyResult()
        {
            // Act
            var enumerator = CreateEnumerator(
                new DisplayHardwareProviderOptions(),
                Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));

            // Assert
            Assert.AreEqual(0, enumerator.GetDisplays().Count                                         );
            Assert.AreEqual(0, ((IDisplayTopologyEnumerator)enumerator).GetDisplayTopologyKeys().Count);
        }

        /// <summary>
        /// Verifies every DRM connector-name family and configured display limit.
        /// </summary>
        [TestMethod]
        public void MapsAllDrmConnectorFamiliesAndHonorsLimit()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            // Act and assert
            try
            {
                var connectorNames = new[]
                {
                    "card0-DP-1",
                    "card0-DisplayPort-2",
                    "card0-HDMI-A-1",
                    "card0-DVI-D-1",
                    "card0-VGA-1",
                    "card0-LVDS-1",
                    "card0-Virtual-1",
                    "card0-USB-1",
                    "card0-Unknown-1",
                };

                foreach (var connectorName in connectorNames)
                {
                    var connector = Path.Combine(root, connectorName);
                    Directory.CreateDirectory(connector);
                    File.WriteAllText(Path.Combine(connector, "status"), "disconnected");
                }

                Directory.CreateDirectory(Path.Combine(root, "not-a-connector"));

                var enumerator = new LinuxDisplayDeviceEnumerator(
                    new DisplayHardwareProviderOptions
                    {
                        IncludeDisconnectedDisplays = true,
                        MaximumDisplays             = connectorNames.Length,
                    },
                    root);
                var displays = enumerator.GetDisplays();

                Assert.AreEqual(connectorNames.Length, displays.Count);

                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.DisplayPort));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.HDMI));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.DVI));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.VGA));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.LVDS));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.Virtual));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.USB));
                Assert.IsTrue(displays.Any(display => display.ConnectionType == DisplayConnectionType.Unknown));

                Assert.AreEqual(connectorNames.Length, enumerator.GetDisplayTopologyKeys().Count);

                var zeroLimit = new LinuxDisplayDeviceEnumerator(
                    new DisplayHardwareProviderOptions
                    {
                        IncludeDisconnectedDisplays = true,
                        MaximumDisplays             = 0,
                    },
                    root);

                Assert.AreEqual(0, zeroLimit.GetDisplays().Count           );
                Assert.AreEqual(0, zeroLimit.GetDisplayTopologyKeys().Count);

                Assert.AreEqual(0, new LinuxDisplayDeviceEnumerator(null, null).GetDisplays().Count);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create temporary directory.
        /// </summary>
        /// <returns>A new temporary directory instance.</returns>
        private static string CreateTemporaryDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Driver.Display.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// Verifies that create enumerator.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="drmPath">The DRM path used by the operation.</param>
        /// <returns>A new enumerator instance.</returns>
        private static IDisplayDeviceEnumerator CreateEnumerator(DisplayHardwareProviderOptions options, string drmPath)
        {
            return new LinuxDisplayDeviceEnumerator(options, drmPath);
        }

        #endregion
    }
}
