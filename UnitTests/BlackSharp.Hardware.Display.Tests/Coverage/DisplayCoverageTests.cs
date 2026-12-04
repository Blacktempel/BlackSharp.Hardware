// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Colorimetry;
using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Localization;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Monitoring;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.Display.Reporting;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.Display.Tests.Coverage
{
    /// <summary>
    /// Verifies display formatting, inference and topology monitoring branches.
    /// </summary>
    [TestClass]
    public sealed class DisplayCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies every public display enum has a localized and invariant report representation.
        /// </summary>
        [TestMethod]
        public void ReportFormattersCoverEveryDisplayEnumValue()
        {
            // Act and assert
            foreach (var value in (DisplayConnectionType[])Enum.GetValues(typeof(DisplayConnectionType)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatConnectionType(value)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatConnectionType(value, true)));
            }

            foreach (var value in (DisplayModeSource[])Enum.GetValues(typeof(DisplayModeSource)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatModeSource(value)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatModeSource(value, true)));
            }

            foreach (var value in (DisplayPanelTechnology[])Enum.GetValues(typeof(DisplayPanelTechnology)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatPanelTechnology(value)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatPanelTechnology(value, true)));
            }

            Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatConnectionType((DisplayConnectionType)int.MaxValue)));
            Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatModeSource((DisplayModeSource)int.MaxValue)));
            Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayValueFormatter.FormatPanelTechnology((DisplayPanelTechnology)int.MaxValue)));

            foreach (var key in (DisplayTextKey[])Enum.GetValues(typeof(DisplayTextKey)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayTextTranslation.GetText(key)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(DisplayTextTranslation.GetInvariantText(key)));
            }
        }

        /// <summary>
        /// Verifies OLED model inference and degenerate color-gamut input handling.
        /// </summary>
        [TestMethod]
        public void PanelInferenceAndGamutCalculationCoverBoundaryInputs()
        {
            // Arrange
            DisplayPanelTechnologyResolver.Resolve(null);

            // Act and assert
            foreach (var marker in new[] { "OLED", "QD-OLED", "QD OLED", "QDOLED", "WOLED", "AMOLED" })
            {
                var edid = new EdidData(Array.Empty<byte>(), true, new[] { true }, 0, 0)
                {
                    DisplayName = "Test " + marker,
                };

                DisplayPanelTechnologyResolver.Resolve(edid);

                Assert.AreEqual(DisplayPanelTechnology.OrganicLightEmittingDiode, edid.PanelTechnology);
            }

            var known = new EdidData(Array.Empty<byte>(), true, new[] { true }, 0, 0)
            {
                DisplayName     = "OLED",
                PanelTechnology = DisplayPanelTechnology.Plasma,
            };
            DisplayPanelTechnologyResolver.Resolve(known);

            Assert.AreEqual(DisplayPanelTechnology.Plasma, known.PanelTechnology);

            Assert.AreEqual(0, ColorGamutCalculator.Calculate(null).Count);

            var zero = new ChromaticityCoordinate(0, 0);

            Assert.AreEqual(0, ColorGamutCalculator.Calculate(new DisplayChromaticityCoordinates(zero, zero, zero, zero)).Count);
        }

        /// <summary>
        /// Verifies topology comparison, timer refresh, error isolation and disposal behavior.
        /// </summary>
        [TestMethod]
        public void ChangeTrackerHandlesTimerTopologyAndFailures()
        {
            // Arrange
            var displays = new List<DisplayDeviceInfo>
            {
                new DisplayDeviceInfo { ID = "A", Name = "First" },
            };

            var enumeration = new TestDisplayEnumeration
            {
                Displays = displays,
                Topology = new[] { "A", "", "a" },
            };

            using var tracker = new DisplayHardwareChangeTracker(
                enumeration,
                enumeration,
                new DisplayHardwareProviderOptions
                {
                    EnableHardwareChangeMonitoring = false,
                    MaximumDisplays                = 8,
                });

            var changes = new List<DisplayHardwareChangesDetectedEventArgs>();
            tracker.HardwareChanged += (_, e) => changes.Add(e);

            // Act and assert
            Assert.AreEqual(1, tracker.Refresh().Hardware.Count);

            displays.Add(new DisplayDeviceInfo { ID = "B", Name = "Second" });
            enumeration.Topology = new[] { "B", "A" };
            InvokeTrackerTimer(tracker);

            Assert.AreEqual(1, changes.Count         );
            Assert.AreEqual(2, tracker.Hardware.Count);

            InvokeTrackerTimer(tracker);

            Assert.AreEqual(1, changes.Count);

            enumeration.Topology = null;
            displays.RemoveAt(0);
            InvokeTrackerTimer(tracker);

            Assert.AreEqual(2, changes.Count);

            var throwingEnumeration = new TestDisplayEnumeration { Displays = displays, FailTopology = true };

            using var throwingTopology = new DisplayHardwareChangeTracker(
                throwingEnumeration,
                throwingEnumeration,
                new DisplayHardwareProviderOptions { EnableHardwareChangeMonitoring = false });
            _ = throwingTopology.Refresh();
            InvokeTrackerTimer(throwingTopology);

            var disposed = new DisplayHardwareChangeTracker(
                enumeration,
                null,
                new DisplayHardwareProviderOptions { EnableHardwareChangeMonitoring = false });

            disposed.Dispose();
            disposed.Dispose();

            Assert.ThrowsExactly<ObjectDisposedException>(() => disposed.Refresh());

            Assert.ThrowsExactly<ArgumentNullException>(() => new DisplayHardwareChangeTracker(
                null,
                null,
                new DisplayHardwareProviderOptions()));
            Assert.ThrowsExactly<ArgumentNullException>(() => new DisplayHardwareChangeTracker(
                enumeration,
                null,
                null));
        }

        /// <summary>
        /// Verifies EDID merge behavior, stable hardware identity fallbacks and localized information rebuilding.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void DisplayModelsCoverIdentityAndEdidFallbacks()
        {
            // Arrange
            var display = new DisplayDeviceInfo();

            display.ApplyEDID(null);

            // Act and assert
            var edid = new EdidData(Array.Empty<byte>(), true, new[] { true }, 0, 0)
            {
                DisplayName           = "EDID Display",
                ManufacturerID        = "TST",
                ManufacturerName      = "Test",
                ProductCode           = 123,
                PanelTechnology       = DisplayPanelTechnology.OrganicLightEmittingDiode,
                PanelTechnologySource = "EDID",
                DigitalInterface      = DisplayConnectionType.DisplayPort,
            };
            display.ApplyEDID(edid);

            Assert.AreEqual("EDID Display"                                  , display.Name           );
            Assert.AreEqual(DisplayPanelTechnology.OrganicLightEmittingDiode, display.PanelTechnology);
            Assert.AreEqual(DisplayConnectionType.DisplayPort               , display.ConnectionType );

            var byID     = new DisplayHardware(new DisplayDeviceInfo { ID = "ID", Name = "ID" }, false);
            var byPath   = new DisplayHardware(new DisplayDeviceInfo { DevicePath = "Path", Name = "Path" }, false);
            var bySerial = new DisplayHardware(new DisplayDeviceInfo { SerialNumber = "Serial", Name = "Serial" }, false);
            var byMetadata = new DisplayHardware(new DisplayDeviceInfo
            {
                ManufacturerID = "TST",
                ProductCode    = 123,
                Name           = "Metadata",
            }, false);

            Assert.IsFalse(string.IsNullOrWhiteSpace(byID.ID));
            Assert.IsFalse(string.IsNullOrWhiteSpace(byPath.ID));
            Assert.IsFalse(string.IsNullOrWhiteSpace(bySerial.ID));
            Assert.IsFalse(string.IsNullOrWhiteSpace(byMetadata.ID));

            var previousCulture = HardwareLocalization.Culture;
            try
            {
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");
                _                            = byID.Information;
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("en-US");
                _                            = byID.Information;
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }

            Assert.ThrowsExactly<ArgumentNullException>(() => new DisplayHardware(null, false));
            Assert.ThrowsExactly<ArgumentNullException>(() => new DisplayHardwareChangesDetectedEventArgs(null));

        }

        #endregion

        #region Private

        /// <summary>
        /// Invokes the timer callback synchronously so topology behavior is deterministic.
        /// </summary>
        private static void InvokeTrackerTimer(DisplayHardwareChangeTracker tracker)
        {
            tracker.ProcessTopologyCheck();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies display descriptors and topology keys from test data.
        /// </summary>
        private sealed class TestDisplayEnumeration : IDisplayDeviceEnumerator, IDisplayTopologyEnumerator
        {
            #region Properties

            /// <summary>
            /// Gets or sets the detected displays.
            /// </summary>
            internal IReadOnlyList<DisplayDeviceInfo> Displays { get; set; }

            /// <summary>
            /// Gets or sets the keys from the current topology check.
            /// </summary>
            internal IReadOnlyList<string> Topology { get; set; }

            /// <summary>
            /// Gets whether the topology check throws.
            /// </summary>
            internal bool FailTopology { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<DisplayDeviceInfo> GetDisplays() => Displays;

            /// <inheritdoc/>
            public IReadOnlyList<string> GetDisplayTopologyKeys()
            {
                return FailTopology ? throw new InvalidOperationException("Expected topology failure.") : Topology;
            }

            #endregion
        }

        #endregion
    }
}
