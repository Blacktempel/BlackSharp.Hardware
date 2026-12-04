// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Parsing;

namespace BlackSharp.Hardware.Display.Tests.Parsing
{
    /// <summary>
    /// Verifies the behavior of EDID parser.
    /// </summary>
    [TestClass]
    public sealed partial class EdidParserTests
    {
        #region Public

        /// <summary>
        /// Verifies that parses identity manufacture physical and signal metadata.
        /// </summary>
        [TestMethod]
        public void Parse_IdentityManufacturePhysicalAndSignalMetadata()
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateCompleteBaseEdid());

            // Assert
            Assert.IsTrue(data.IsValid);

            Assert.AreEqual("1.4"           , data.Version            );
            Assert.AreEqual("DEL"           , data.ManufacturerID     );
            Assert.AreEqual("Dell"          , data.ManufacturerName   );
            Assert.AreEqual((ushort)0x1234  , data.ProductCode        );
            Assert.AreEqual((uint)0xAABBCCDD, data.NumericSerialNumber);
            Assert.AreEqual("SN-42"         , data.SerialNumber       );
            Assert.AreEqual("UltraPanel"    , data.DisplayName        );
            Assert.AreEqual(12              , data.ManufactureWeek    );
            Assert.AreEqual(2024            , data.ManufactureYear    );

            Assert.IsFalse(data.ManufactureYearIsModelYear);

            Assert.IsTrue(data.IsDigital);

            Assert.AreEqual(8                         , data.BitDepth                        );
            Assert.AreEqual(DisplayConnectionType.HDMI, data.DigitalInterface                );
            Assert.AreEqual(600                       , data.MaximumHorizontalSizeMillimeters);
            Assert.AreEqual(340                       , data.MaximumVerticalSizeMillimeters  );
            Assert.AreEqual(2.2, data.Gamma.Value, 0.001);

            Assert.IsNotNull(data.ChromaticityCoordinates);

            Assert.AreEqual(0.640, data.ChromaticityCoordinates.Red.X  , 0.002);
            Assert.AreEqual(0.600, data.ChromaticityCoordinates.Green.Y, 0.002);
            Assert.AreEqual(0.150, data.ChromaticityCoordinates.Blue.X , 0.002);
            Assert.AreEqual(0.329, data.ChromaticityCoordinates.White.Y, 0.002);

            var sRgb =
                data.ColorGamutCoverage.Single(value => value.Name == "sRGB");

            Assert.AreEqual(100, sRgb.CoveragePercent, 0.5);
        }

        /// <summary>
        /// Verifies that parses frequency range and all base timing kinds.
        /// </summary>
        [TestMethod]
        public void Parse_FrequencyRangeAndAllBaseTimingKinds()
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateCompleteBaseEdid());

            // Assert
            Assert.IsNotNull(data.FrequencyRange);

            Assert.AreEqual(48 , data.FrequencyRange.MinimumVerticalHz   );
            Assert.AreEqual(144, data.FrequencyRange.MaximumVerticalHz   );
            Assert.AreEqual(30 , data.FrequencyRange.MinimumHorizontalKHz);
            Assert.AreEqual(160, data.FrequencyRange.MaximumHorizontalKHz);
            Assert.AreEqual(600, data.FrequencyRange.MaximumPixelClockMHz);

            Assert.IsTrue(data.AdvertisedModes.Any(mode =>
                mode.Width == 640 && mode.Height == 480 && mode.RefreshRateHz == 60));
            Assert.IsTrue(data.AdvertisedModes.Any(mode =>
                mode.Width == 1920 && mode.Height == 1080 && mode.RefreshRateHz == 120));

            var detailedMode = data.AdvertisedModes.Single(mode =>
                mode.Width == 1920
             && mode.Height == 1080
             && mode.PixelClockHz == 148500000);

            Assert.AreEqual(60.0, detailedMode.RefreshRateHz.Value, 0.001);

            Assert.IsFalse(detailedMode.IsInterlaced);
        }

        /// <summary>
        /// Verifies that parses cta video identification codes and detailed timings.
        /// </summary>
        [TestMethod]
        public void Parse_CtaVideoIdentificationCodesAndDetailedTimings()
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateCtaEdid());

            // Assert
            Assert.IsTrue(data.IsValid);

            Assert.AreEqual(1, data.DeclaredExtensionCount);
            Assert.AreEqual(1, data.ParsedExtensionCount  );
            Assert.AreEqual(0, data.UnknownExtensionCount );

            Assert.IsTrue(data.AdvertisedModes.Any(mode =>
                mode.Width == 1920 && mode.Height == 1080 && mode.RefreshRateHz == 60));
            Assert.IsTrue(data.AdvertisedModes.Any(mode =>
                mode.Width == 3840 && mode.Height == 2160 && mode.RefreshRateHz == 60));
            Assert.IsTrue(data.AdvertisedModes.Any(mode =>
                mode.Width == 3840 && mode.Height == 2160 && mode.RefreshRateHz == 120));
            Assert.IsTrue(data.AdvertisedModes.Any(mode =>
                mode.Width == 2560 && mode.Height == 1440 && mode.PixelClockHz == 586000000));
        }

        /// <summary>
        /// Verifies that uses numeric serial when text descriptor is missing.
        /// </summary>
        [TestMethod]
        public void Parse_UsesNumericSerialWhenTextDescriptorIsMissing()
        {
            // Arrange
            var edid = EdidTestData.CreateBaseEdid();

            // Act
            var data = EdidParser.Parse(edid);

            // Assert
            Assert.AreEqual("2864434397", data.SerialNumber);
        }

        /// <summary>
        /// Verifies that parses model year marker.
        /// </summary>
        [TestMethod]
        public void Parse_ModelYearMarker()
        {
            // Arrange
            var edid = EdidTestData.CreateBaseEdid();

            edid[16] = 0xFF;

            EdidTestData.UpdateChecksum(edid, 0);

            // Act
            var data = EdidParser.Parse(edid);

            // Assert
            Assert.IsNull(data.ManufactureWeek);

            Assert.AreEqual(2024, data.ManufactureYear);

            Assert.IsTrue(data.ManufactureYearIsModelYear);
        }

        /// <summary>
        /// Verifies that parses range limit offset flags.
        /// </summary>
        [TestMethod]
        public void Parse_RangeLimitOffsetFlags()
        {
            // Arrange
            var edid = EdidTestData.CreateBaseEdid();

            EdidTestData.SetRangeDescriptor(edid, 54, 1, 2, 3, 4, 300, 0x06);

            EdidTestData.UpdateChecksum(edid, 0);

            // Act
            var data = EdidParser.Parse(edid);

            // Assert
            Assert.AreEqual(256, data.FrequencyRange.MinimumVerticalHz   );
            Assert.AreEqual(257, data.FrequencyRange.MaximumVerticalHz   );
            Assert.AreEqual(258, data.FrequencyRange.MinimumHorizontalKHz);
            Assert.AreEqual(259, data.FrequencyRange.MaximumHorizontalKHz);
        }

        /// <summary>
        /// Verifies that uses detailed timing image size when base size is missing.
        /// </summary>
        [TestMethod]
        public void Parse_UsesDetailedTimingImageSizeWhenBaseSizeIsMissing()
        {
            // Arrange
            var edid = EdidTestData.CreateBaseEdid();

            edid[21] = 0;
            edid[22] = 0;

            EdidTestData.SetDetailedTiming(edid, 54, 1920, 280, 1080, 45, 148500000, 521, 293);

            EdidTestData.UpdateChecksum(edid, 0);

            // Act
            var data = EdidParser.Parse(edid);

            // Assert
            Assert.AreEqual(521, data.MaximumHorizontalSizeMillimeters);
            Assert.AreEqual(293, data.MaximumVerticalSizeMillimeters  );
        }

        /// <summary>
        /// Verifies invalid-header and checksum reporting with retained best-effort data.
        /// </summary>
        [TestMethod]
        public void ReportsInvalidHeaderAndChecksumWithoutDiscardingBestEffortData()
        {
            // Arrange
            var invalidHeader = EdidTestData.CreateCompleteBaseEdid();

            invalidHeader[0] = 0x01;

            EdidTestData.UpdateChecksum(invalidHeader, 0);

            // Act
            var invalidChecksum = EdidTestData.CreateCompleteBaseEdid();

            invalidChecksum[20] ^= 0x01;

            // Assert
            Assert.IsTrue(EdidParser.TryParse(invalidHeader, out var headerData));

            Assert.IsFalse(headerData.HasValidHeader);
            Assert.IsFalse(headerData.IsValid);

            Assert.AreEqual("UltraPanel", headerData.DisplayName);

            Assert.IsTrue(EdidParser.TryParse(invalidChecksum, out var checksumData));

            Assert.IsFalse(checksumData.BlockChecksumValidity[0]);
            Assert.IsFalse(checksumData.IsValid);
        }

        /// <summary>
        /// Verifies that reports truncated and unknown extension blocks.
        /// </summary>
        [TestMethod]
        public void Parse_ReportsTruncatedAndUnknownExtensionBlocks()
        {
            // Arrange
            var declaredExtension = EdidTestData.CreateBaseEdid(1).Take(128).ToArray();
            var unknownExtension  = EdidTestData.CreateBaseEdid(1);

            unknownExtension[128] = 0x71;

            EdidTestData.UpdateChecksum(unknownExtension, 1);

            var truncated = EdidParser.Parse(declaredExtension);

            // Act
            var unknown = EdidParser.Parse(unknownExtension);

            // Assert
            Assert.IsFalse(truncated.IsComplete);
            Assert.IsFalse(truncated.IsValid);

            Assert.AreEqual(0, truncated.ParsedExtensionCount);

            Assert.IsTrue(unknown.IsValid);

            Assert.AreEqual(1, unknown.UnknownExtensionCount);
        }

        /// <summary>
        /// Verifies that calculates unclipped color gamut area ratios.
        /// </summary>
        [TestMethod]
        public void Parse_CalculatesUnclippedColorGamutAreaRatios()
        {
            // Arrange
            var edid = EdidTestData.CreateCompleteBaseEdid();

            EdidTestData.SetChromaticityCoordinates(
                edid,
                0.683594,
                0.304688,
                0.244141,
                0.708984,
                0.143555,
                0.055664,
                0.313477,
                0.329102);

            EdidTestData.UpdateChecksum(edid, 0);

            // Act
            var data = EdidParser.Parse(edid);

            // Assert
            Assert.AreEqual(146.26, data.ColorGamutCoverage.Single(value => value.Name == "sRGB").CoveragePercent, 0.02);
            Assert.AreEqual(
                108.43,
                data.ColorGamutCoverage.Single(value => value.Name == "Adobe RGB").CoveragePercent,
                0.02);
            Assert.AreEqual(107.82, data.ColorGamutCoverage.Single(value => value.Name == "DCI-P3").CoveragePercent , 0.02);
            Assert.AreEqual(77.35 , data.ColorGamutCoverage.Single(value => value.Name == "BT.2020").CoveragePercent, 0.02);
            Assert.AreEqual(
                103.59,
                data.ColorGamutCoverage.Single(value => value.Name == "NTSC 1953").CoveragePercent,
                0.02);
        }

        /// <summary>
        /// Verifies that parses display ID oled panel technology.
        /// </summary>
        [TestMethod]
        public void Parse_DisplayIDOledPanelTechnology()
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateDisplayIDEdid(0x50));

            // Assert
            Assert.IsTrue(data.IsValid);

            Assert.AreEqual(0                                               , data.UnknownExtensionCount);
            Assert.AreEqual(DisplayPanelTechnology.OrganicLightEmittingDiode, data.PanelTechnology      );
            Assert.AreEqual("DisplayID Display Device Data Block"           , data.PanelTechnologySource);
        }

        /// <summary>
        /// Verifies that parses AMD vendor specific panel technology.
        /// </summary>
        /// <param name="panelType">The panel type used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        [TestMethod]
        [DataRow((byte)1, DisplayPanelTechnology.MiniLED)]
        [DataRow((byte)2, DisplayPanelTechnology.OrganicLightEmittingDiode)]
        public void Parse_AmdVendorSpecificPanelTechnology(byte panelType, DisplayPanelTechnology expected)
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateAmdVendorSpecificDataBlockEdid(panelType));

            // Assert
            Assert.IsTrue(data.IsValid);

            Assert.AreEqual(expected                                , data.PanelTechnology      );
            Assert.AreEqual("CTA-861 AMD Vendor-Specific Data Block", data.PanelTechnologySource);
        }

        /// <summary>
        /// Verifies that ignores unsupported AMD vendor specific panel technology.
        /// </summary>
        [TestMethod]
        public void Parse_IgnoresUnsupportedAmdVendorSpecificPanelTechnology()
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateAmdVendorSpecificDataBlockEdid(3));

            // Assert
            Assert.AreEqual(DisplayPanelTechnology.Unknown, data.PanelTechnology      );
            Assert.AreEqual(string.Empty                  , data.PanelTechnologySource);
        }

        /// <summary>
        /// Verifies that prefers AMD vendor specific panel technology over display ID.
        /// </summary>
        [TestMethod]
        public void Parse_PrefersAmdVendorSpecificPanelTechnologyOverDisplayID()
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateConflictingPanelTechnologyEdid());

            // Assert
            Assert.AreEqual(DisplayPanelTechnology.OrganicLightEmittingDiode, data.PanelTechnology      );
            Assert.AreEqual("CTA-861 AMD Vendor-Specific Data Block"        , data.PanelTechnologySource);
        }

        /// <summary>
        /// Verifies that parses display ID V 2 panel technology.
        /// </summary>
        /// <param name="displayTechnology">The display technology used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        [TestMethod]
        [DataRow((byte)1, DisplayPanelTechnology.LiquidCrystal)]
        [DataRow((byte)2, DisplayPanelTechnology.OrganicLightEmittingDiode)]
        public void Parse_DisplayIDV2PanelTechnology(byte displayTechnology, DisplayPanelTechnology expected)
        {
            // Act
            var data = EdidParser.Parse(EdidTestData.CreateDisplayIDV2Edid(displayTechnology));

            // Assert
            Assert.IsTrue(data.IsValid);

            Assert.AreEqual(expected                                 , data.PanelTechnology      );
            Assert.AreEqual("DisplayID Display Parameters Data Block", data.PanelTechnologySource);
        }

        /// <summary>
        /// Verifies that rejects missing or truncated base block.
        /// </summary>
        [TestMethod]
        public void RejectsMissingOrTruncatedBaseBlock()
        {
            // Act and assert
            Assert.IsFalse(EdidParser.TryParse(null, out _));
            Assert.IsFalse(EdidParser.TryParse(new byte[127], out _));

            Assert.ThrowsExactly<FormatException>(() => EdidParser.Parse(new byte[0]));
        }

        #endregion
    }
}
