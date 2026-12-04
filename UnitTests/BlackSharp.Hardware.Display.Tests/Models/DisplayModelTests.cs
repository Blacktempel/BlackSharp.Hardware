// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;

namespace BlackSharp.Hardware.Display.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of display model.
    /// </summary>
    [TestClass]
    public sealed class DisplayModelTests
    {
        #region Public

        /// <summary>
        /// Verifies that display mode validates dimensions rates and pixel clock.
        /// </summary>
        [TestMethod]
        public void DisplayModeValidatesDimensionsRatesAndPixelClock()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DisplayMode(0, 1080, 60));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DisplayMode(1920, 0, 60));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DisplayMode(1920, 1080, 0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new DisplayMode(1920, 1080, 60, false, 0));
        }

        /// <summary>
        /// Verifies that display mode formats optional rate and interlace state.
        /// </summary>
        [TestMethod]
        public void DisplayModeFormatsOptionalRateAndInterlaceState()
        {
            // Act and assert
            Assert.AreEqual("3840x2160 @ 119.88 Hz interlaced", new DisplayMode(3840, 2160, 119.88, true).ToString());
            Assert.AreEqual("1920x1080"                       , new DisplayMode(1920, 1080, null).ToString()        );
        }

        /// <summary>
        /// Verifies that hardware information list owns read only children.
        /// </summary>
        [TestMethod]
        public void HardwareInformationListOwnsReadOnlyChildren()
        {
            // Arrange
            var child = new HardwareInformation(
                "Display/Test/Modes/001",
                "1920x1080 @ 60 Hz",
                string.Empty,
                HardwareInformationKind.Text,
                "EDID");

            var children = new List<IHardwareInformation>
            {
                child,
            };

            var list = new HardwareInformation(
                "Display/Test/Modes",
                "Advertised Display Modes",
                "Display Modes",
                children,
                "1 mode");

            // Act
            children.Clear();

            // Assert
            Assert.AreEqual(HardwareInformationKind.List, list.InformationKind);
            Assert.AreEqual("1 mode"                    , list.Value          );
            Assert.AreEqual(1                           , list.Children.Count );

            Assert.AreSame(child, list.Children[0]);

            Assert.AreEqual(0, child.Children.Count);
        }

        /// <summary>
        /// Verifies that manufacturer resolver decodes and resolves PnP identifiers.
        /// </summary>
        [TestMethod]
        public void Resolve_PNPIdentifiers()
        {
            // Act and assert
            Assert.AreEqual("DEL"       , DisplayManufacturerResolver.DecodePNPID(0x10AC));
            Assert.AreEqual("Dell"      , DisplayManufacturerResolver.Resolve("del")     );
            Assert.AreEqual("XYZ"       , DisplayManufacturerResolver.Resolve("xyz")     );
            Assert.AreEqual(string.Empty, DisplayManufacturerResolver.DecodePNPID(0)     );
            Assert.AreEqual(string.Empty, DisplayManufacturerResolver.Resolve(null)      );
        }

        /// <summary>
        /// Verifies that display device calculates physical diagonal.
        /// </summary>
        [TestMethod]
        public void DisplayDeviceCalculatesPhysicalDiagonal()
        {
            // Arrange
            var display = new DisplayDeviceInfo
            {
                MaximumHorizontalSizeMillimeters = 600,
                MaximumVerticalSizeMillimeters   = 340,
            };

            // Act and assert
            Assert.AreEqual(27.15, display.DiagonalSizeInches.Value, 0.01);

            display.MaximumVerticalSizeMillimeters = null;

            Assert.IsNull(display.DiagonalSizeInches);
        }

        /// <summary>
        /// Verifies that provider options clone is independent.
        /// </summary>
        [TestMethod]
        public void ProviderOptionsCloneIsIndependent()
        {
            // Arrange
            var options = new DisplayHardwareProviderOptions
            {
                EnableHardwareChangeMonitoring            = false,
                EnablePhysicalMonitorQueries              = false,
                HardwareChangePollingIntervalMilliseconds = 2750,
                IncludeDisconnectedDisplays               = true,
                IncludeRawEDIDInformation                 = true,
                MaximumDisplays                           = 7,

                LinuxDrmPath                              = "/test/drm",
            };

            // Act
            var clone = options.Clone();

            clone.MaximumDisplays = 1;

            // Assert
            Assert.IsFalse(clone.EnablePhysicalMonitorQueries);
            Assert.IsFalse(clone.EnableHardwareChangeMonitoring);

            Assert.AreEqual(2750, clone.HardwareChangePollingIntervalMilliseconds);

            Assert.IsTrue(clone.IncludeDisconnectedDisplays);
            Assert.IsTrue(clone.IncludeRawEDIDInformation);

            Assert.AreEqual(7          , options.MaximumDisplays);

            Assert.AreEqual("/test/drm", clone.LinuxDrmPath);
        }

        #endregion
    }
}
