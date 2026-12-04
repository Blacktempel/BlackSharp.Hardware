// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Display.Enumeration;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.Display.Tests.Parsing;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.Display.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of display hardware.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class DisplayHardwareTests
    {
        #region Fields

        /// <summary>
        /// Stores the hardware localization culture that was active before each test.
        /// </summary>
        private CultureInfo _previousHardwareCulture;

        #endregion

        #region Public

        /// <summary>
        /// Selects the invariant hardware culture so assertions against neutral resource text are deterministic.
        /// </summary>
        [TestInitialize]
        public void InitializeCulture()
        {
            _previousHardwareCulture     = HardwareLocalization.Culture;
            HardwareLocalization.Culture = CultureInfo.InvariantCulture;
        }

        /// <summary>
        /// Restores the hardware localization culture after each test.
        /// </summary>
        [TestCleanup]
        public void RestoreCulture()
        {
            HardwareLocalization.Culture = _previousHardwareCulture;
        }

        /// <summary>
        /// Verifies that hardware exposes display identity static information and report.
        /// </summary>
        [TestMethod]
        public void Constructor_ExposesIdentityInformationAndReport()
        {
            // Arrange
            var display = CreateDisplay();

            // Act
            var hardware = CreateHardware(display, false);

            // Assert
            Assert.AreEqual(HardwareType.Display, hardware.HardwareType     );
            Assert.AreEqual("UltraPanel"        , hardware.Name             );
            Assert.AreEqual("Dell"              , hardware.Manufacturer     );
            Assert.AreEqual("UltraPanel"        , hardware.Model            );
            Assert.AreEqual("SN-42"             , hardware.SerialNumber     );
            Assert.AreEqual(0                   , hardware.Sensors.Count    );
            Assert.AreEqual(0                   , hardware.Controls.Count   );
            Assert.AreEqual(0                   , hardware.SubHardware.Count);

            Assert.IsTrue(hardware.ID.StartsWith("Display/", StringComparison.Ordinal));

            AssertInformation(hardware, "Monitor Name"                , "UltraPanel"        );
            AssertInformation(hardware, "Manufacturer Name"           , "Dell"              );
            AssertInformation(hardware, "Serial Number"               , "SN-42"             );
            AssertInformation(hardware, "Manufacture Date"            , "Week 12, 2024"     );

            var maximumHorizontalSize = AssertInformation(hardware, "Max. Horizontal Size"        , "600 mm"            );

            Assert.AreEqual("600", maximumHorizontalSize.RawValue);

            AssertInformation(hardware, "Max. Vertical Size"          , "340 mm"            );

            var horizontalFrequency = AssertInformation(hardware, "Horizontal Frequency"        , "30 - 160 kHz"      );

            Assert.AreEqual("30 - 160", horizontalFrequency.RawValue);

            AssertInformation(hardware, "Vertical Frequency"          , "48 - 144 Hz"       );
            AssertInformation(hardware, "Max. Pixel Clock"            , "600 MHz"           );
            AssertInformation(hardware, "Panel Type"                  , "OLED"              );
            AssertInformation(hardware, "Current Display Mode"        , "2560x1440 @ 144 Hz");
            AssertInformation(hardware, "Current Horizontal Frequency", "222 kHz"           );

            var advertisedModes =
                AssertInformation(hardware, "Advertised Display Modes", "1 mode");

            Assert.AreEqual(HardwareInformationKind.List, advertisedModes.InformationKind  );
            Assert.AreEqual(1                           , advertisedModes.Children.Count   );
            Assert.AreEqual("1920x1080 @ 60 Hz"         , advertisedModes.Children[0].Name );
            Assert.AreEqual("EDID"                      , advertisedModes.Children[0].Value);

            var operatingSystemModes =
                AssertInformation(hardware, "Operating System Display Modes", "1 mode");

            Assert.AreEqual(HardwareInformationKind.List, operatingSystemModes.InformationKind  );
            Assert.AreEqual(1                           , operatingSystemModes.Children.Count   );
            Assert.AreEqual("2560x1440 @ 144 Hz"        , operatingSystemModes.Children[0].Name );
            Assert.AreEqual("Operating System"          , operatingSystemModes.Children[0].Value);

            var sRgbCoverage =
                hardware.Information.Single(item => item.Name == "sRGB Coverage");

            Assert.AreEqual("Color Gamut"                 , sRgbCoverage.Category       );
            Assert.AreEqual(HardwareInformationKind.Number, sRgbCoverage.InformationKind);

            StringAssert.EndsWith(sRgbCoverage.Value, " %");

            Assert.IsTrue(double.TryParse(
                sRgbCoverage.RawValue,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out _));

            Assert.IsFalse(hardware.Information.Any(item => item.Name == "Raw EDID"));

            var report = hardware.GetReport();

            StringAssert.Contains(report, "Name: UltraPanel"           );
            StringAssert.Contains(report, "Panel Technology: OLED"     );
            StringAssert.Contains(report, "Physical Size: 600 x 340 mm");
            StringAssert.Contains(report, "sRGB Coverage:"             );

            hardware.Refresh();
        }

        /// <summary>
        /// Verifies that hardware can expose raw EDID on request.
        /// </summary>
        [TestMethod]
        public void Constructor_ExposesRawEdidOnRequest()
        {
            // Arrange
            var hardware = CreateHardware(CreateDisplay(), true);

            // Act
            var raw = hardware.Information.Single(item => item.Name == "Raw EDID");

            // Assert
            Assert.AreEqual(HardwareInformationKind.Bytes, raw.InformationKind);

            StringAssert.StartsWith(raw.Value, "00 FF FF FF FF FF FF 00");
        }

        /// <summary>
        /// Verifies that display information preserves VCP values alongside their report representations.
        /// </summary>
        [TestMethod]
        public void Constructor_ExposesVcpMeasurementsAndReportValues()
        {
            // Arrange
            var display = new DisplayDeviceInfo
            {
                ID                   = "Test/Display/VCP",
                VCPBrightness        = 63,
                VCPBrightnessMaximum = 100,
                VCPPowerMode         = 4,
            };

            // Act
            var hardware = CreateHardware(display, false);
            var report   = hardware.GetReport();

            // Assert
            var brightness = AssertInformation(hardware, "VCP Brightness", "63 / 100");
            var powerMode  = AssertInformation(hardware, "VCP Power Mode", "0x04");

            Assert.AreEqual(HardwareInformationKind.Number     , brightness.InformationKind);
            Assert.AreEqual("63"                               , brightness.RawValue       );
            Assert.AreEqual(HardwareInformationKind.Enumeration, powerMode.InformationKind );
            Assert.AreEqual("4"                                , powerMode.RawValue        );

            StringAssert.Contains(report, "VCP Brightness: 63 / 100");
            StringAssert.Contains(report, "VCP Power Mode: 0x04");
        }

        /// <summary>
        /// Verifies that an absent VCP maximum does not hide the current brightness.
        /// </summary>
        [TestMethod]
        public void Constructor_ExposesBrightnessWithoutMaximum()
        {
            // Arrange
            var display = new DisplayDeviceInfo
            {
                ID            = "Test/Display/VCP",
                VCPBrightness = 0,
            };

            // Act
            var hardware = CreateHardware(display, false);

            // Assert
            var brightness = AssertInformation(hardware, "VCP Brightness", "0");

            Assert.AreEqual("0", brightness.RawValue);

            Assert.IsFalse(hardware.Information.Any(item => item.Name == "VCP Power Mode"));
        }

        /// <summary>
        /// Verifies that EDID distinguishes a model year from a production year of unknown week.
        /// </summary>
        /// <param name="modelYear">Whether the EDID year denotes a model year.</param>
        /// <param name="expectedDate">The expected manufacture date text.</param>
        [TestMethod]
        [DataRow(true, "Model year 2024")]
        [DataRow(false, "2024")]
        public void Constructor_PreservesMeaningOfEdidYear(bool modelYear, string expectedDate)
        {
            // Arrange
            var display = new DisplayDeviceInfo
            {
                ID                         = "Test/Display/ModelYear",
                ManufactureYear            = 2024,
                ManufactureYearIsModelYear = modelYear,
            };

            // Act
            var hardware = CreateHardware(display, false);

            // Assert
            var date = AssertInformation(hardware, "Manufacture Date", expectedDate);

            Assert.AreEqual(HardwareInformationKind.DateTime, date.InformationKind);
        }

        /// <summary>
        /// Verifies that hardware falls back to generic name and stable sanitized ID.
        /// </summary>
        [TestMethod]
        public void Constructor_UsesGenericNameAndStableID()
        {
            // Act
            var hardware = CreateHardware(
                new DisplayDeviceInfo
                {
                    ID = @"\\?\DISPLAY#TEST/1",
                },
                false);

            // Assert
            Assert.AreEqual("Display", hardware.Name);

            Assert.IsFalse(hardware.ID.Contains("#"));
            Assert.IsFalse(hardware.ID.Contains("?"));
        }

        /// <summary>
        /// Verifies that hardware formats distinct flat panel technologies.
        /// </summary>
        /// <param name="technology">The technology used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        [TestMethod]
        [DataRow(DisplayPanelTechnology.LiquidCrystal, "LCD")]
        [DataRow(DisplayPanelTechnology.MiniLED, "MiniLED")]
        [DataRow(DisplayPanelTechnology.ThinFilmTransistor, "TFT")]
        public void Constructor_FormatsFlatPanelTechnologies(DisplayPanelTechnology technology, string expected)
        {
            // Arrange
            var display = CreateDisplay();

            display.PanelTechnology = technology;

            var hardware = CreateHardware(display, false);

            // Act and assert
            AssertInformation(hardware, "Panel Type", expected);

            // Assert
            StringAssert.Contains(hardware.GetReport(), "Panel Technology: " + expected);
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts information.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        /// <returns>The information entry that matched the expected name and value.</returns>
        private static IHardwareInformation AssertInformation(DisplayHardware hardware, string name, string expectedValue)
        {
            var information = hardware.Information.Single(item => item.Name == name);

            Assert.AreEqual(expectedValue, information.Value);

            Assert.IsTrue(information.ID.StartsWith(hardware.ID + "/Information/", StringComparison.Ordinal));

            return information;
        }

        /// <summary>
        /// Verifies that create display.
        /// </summary>
        /// <returns>A new display instance.</returns>
        private static DisplayDeviceInfo CreateDisplay()
        {
            var edid = EdidParser.Parse(EdidTestData.CreateCompleteBaseEdid());

            return new DisplayDeviceInfo
            {
                ID                               = "Test/Display/1",
                Name                             = "UltraPanel",
                ManufacturerID                   = "DEL",
                ManufacturerName                 = "Dell",
                ProductCode                      = 0x1234,
                SerialNumber                     = "SN-42",
                ManufactureWeek                  = 12,
                ManufactureYear                  = 2024,
                MaximumHorizontalSizeMillimeters = 600,
                MaximumVerticalSizeMillimeters   = 340,
                ChromaticityCoordinates          = edid.ChromaticityCoordinates,
                ColorGamutCoverage               = edid.ColorGamutCoverage,
                FrequencyRange                   = new DisplayFrequencyRange(48, 144, 30, 160, 600),
                AdvertisedModes = new[]
                {
                    new DisplayMode(1920, 1080, 60, source: DisplayModeSource.EDID),
                },
                OperatingSystemModes = new[]
                {
                    new DisplayMode(2560, 1440, 144, source: DisplayModeSource.OperatingSystem),
                },
                CurrentMode                  = new DisplayMode(2560, 1440, 144, source: DisplayModeSource.CurrentConfiguration),
                CurrentHorizontalFrequencyHz = 222000,
                CurrentVerticalFrequencyHz   = 144,
                PanelTechnology              = DisplayPanelTechnology.OrganicLightEmittingDiode,
                PanelTechnologySource        = "Test",
                ConnectionType               = DisplayConnectionType.DisplayPort,
                ConnectorName                = "DP-1",
                DevicePath                   = "TestPath",
                IsActive                     = true,
                IsPrimary                    = true,
                EDID                         = edid,
            };
        }

        /// <summary>
        /// Verifies that create hardware.
        /// </summary>
        /// <param name="display">The display used by the operation.</param>
        /// <param name="includeRawEDIDInformation">The include raw EDID information used by the operation.</param>
        /// <returns>A new hardware instance.</returns>
        private static DisplayHardware CreateHardware(DisplayDeviceInfo display, bool includeRawEDIDInformation)
        {
            var provider = new DisplayHardwareProvider(
                new TestDisplayDeviceEnumerator(display),
                new DisplayHardwareProviderOptions
                {
                    IncludeRawEDIDInformation = includeRawEDIDInformation,
                });

            return provider.DiscoverDisplayHardware().Single();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Discovers test display device entries exposed by the system.
        /// </summary>
        sealed class TestDisplayDeviceEnumerator : IDisplayDeviceEnumerator
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestDisplayDeviceEnumerator"/> class.
            /// </summary>
            /// <param name="display">The display used by the operation.</param>
            public TestDisplayDeviceEnumerator(DisplayDeviceInfo display)
            {
                _display = display;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the display state associated with this instance.
            /// </summary>
            private readonly DisplayDeviceInfo _display;

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
            {
                return new[] { _display };
            }

            #endregion
        }

        #endregion
    }
}
