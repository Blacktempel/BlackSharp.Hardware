// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Parsing;

namespace BlackSharp.Hardware.Display.Tests.Parsing
{
    /// <summary>
    /// Verifies EDID lookup tables and defensive parser branches not tied to one complete fixture.
    /// </summary>
    public sealed partial class EdidParserTests
    {
        #region Public

        /// <summary>
        /// Verifies every supported CTA video identification code and the unknown fallback.
        /// </summary>
        [TestMethod]
        public void CtaVideoModeLookupCoversEverySupportedCode()
        {
            // Arrange
            var supportedCodes = new[]
            {
                1, 2, 3, 4, 5, 16, 17, 18, 19, 20, 31, 32, 33, 34, 60, 61, 62, 63, 64,
                93, 94, 95, 96, 97, 98, 99, 100, 101, 102, 117, 118, 119, 120,
            };

            // Act and assert
            foreach (var code in supportedCodes)
            {
                Assert.IsNotNull(EdidParser.GetCtaVideoMode(code), $"CTA VIC {code} was not mapped.");
            }

            Assert.IsNull(EdidParser.GetCtaVideoMode(255));

            Assert.IsTrue(EdidParser.NullableRatesEqual(null, null));

            Assert.IsFalse(EdidParser.NullableRatesEqual(60.0, null));

            Assert.IsTrue(EdidParser.NullableRatesEqual(60.0, 60.005));

            Assert.IsFalse(EdidParser.NullableRatesEqual(60.0, 61.0));
        }

        /// <summary>
        /// Verifies DisplayID technology families and every EDID 1.4 digital input encoding.
        /// </summary>
        [TestMethod]
        public void DisplayTechnologyAndDigitalInputMappingsCoverEveryFamily()
        {
            // Arrange
            var technologyInputs = new byte[] { 0, 1, 2, 0x10, 0x20, 0x50, 0x60, 0x90, 0xF0 };

            foreach (var value in technologyInputs)
            {
                _ = EdidParser.MapDisplayIDPanelTechnology(value);
            }

            // Act and assert
            for (byte depth = 1; depth <= 6; ++depth)
            {
                var edid = CreateEdid();

                edid.IsDigital = true;

                EdidParser.ParseDigitalInput((byte)(depth << 4), 4, edid);

                Assert.IsNotNull(edid.BitDepth);
            }

            var expectedInterfaces = new Dictionary<byte, DisplayConnectionType>
            {
                [1] = DisplayConnectionType.DVI,
                [2] = DisplayConnectionType.HDMI,
                [3] = DisplayConnectionType.HDMI,
                [5] = DisplayConnectionType.DisplayPort,
            };

            foreach (var pair in expectedInterfaces)
            {
                var edid = CreateEdid();

                edid.IsDigital = true;
                EdidParser.ParseDigitalInput(pair.Key, 4, edid);

                Assert.AreEqual(pair.Value, edid.DigitalInterface);
            }

            var analog = CreateEdid();
            EdidParser.ParseDigitalInput(byte.MaxValue, 4, analog);

            Assert.IsNull(analog.BitDepth);

            var oldRevision = CreateEdid();

            oldRevision.IsDigital = true;
            EdidParser.ParseDigitalInput(byte.MaxValue, 3, oldRevision);

            Assert.IsNull(oldRevision.BitDepth);
        }

        /// <summary>
        /// Verifies descriptor termination, range extensions and malformed extension boundaries.
        /// </summary>
        [TestMethod]
        public void DescriptorAndExtensionBoundariesAreHandled()
        {
            // Arrange
            var descriptor = new byte[32];
            descriptor[5] = (byte)'A';
            descriptor[6] = 0x0A;

            // Act and assert
            Assert.AreEqual("A", EdidParser.DecodeTextDescriptor(descriptor, 0));

            foreach (var flag in new byte[] { 0x02, 0x04, 0x06 })
            {
                var range = new byte[18];
                range[4] = flag;
                range[5] = 1;
                range[6] = 2;
                range[7] = 3;
                range[8] = 4;
                range[9] = 5;

                Assert.IsNotNull(EdidParser.ParseFrequencyRange(range, 0));
            }

            var zeroChromaticity = new byte[128];
            EdidParser.ParseChromaticity(zeroChromaticity, CreateEdid());

            var malformedDisplayID = new byte[256];
            malformedDisplayID[130] = 10;
            malformedDisplayID[133] = 0x0C;
            malformedDisplayID[135] = 20;
            EdidParser.ParseDisplayIDExtension(malformedDisplayID, 128, CreateEdid());

            var malformedDescriptor = new byte[32];
            malformedDescriptor[2] = 1;
            EdidParser.ParseDescriptor(malformedDescriptor, 0, CreateEdid(), new List<DisplayMode>());

            var malformedTiming = new byte[32];

            Assert.IsNull(EdidParser.ParseDetailedTiming(malformedTiming, 0, CreateEdid()));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a writable parser result for focused helper tests.
        /// </summary>
        private static EdidData CreateEdid()
        {
            return new EdidData(Array.Empty<byte>(), true, new[] { true }, 0, 0);
        }

        #endregion
    }
}
