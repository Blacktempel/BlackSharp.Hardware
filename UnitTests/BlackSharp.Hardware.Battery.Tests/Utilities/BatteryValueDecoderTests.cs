// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Models;
using BlackSharp.Hardware.Battery.Utilities;

namespace BlackSharp.Hardware.Battery.Tests.Utilities
{
    /// <summary>
    /// Verifies the behavior of battery value decoder.
    /// </summary>
    [TestClass]
    public sealed class BatteryValueDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that decode chemistry maps known battery codes.
        /// </summary>
        /// <param name="chemistry">The chemistry used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        [TestMethod]
        [DataRow(new byte[] { (byte)'P', (byte)'b', (byte)'A', (byte)'c' }, BatteryChemistry.LeadAcid)]
        [DataRow(new byte[] { (byte)'L', (byte)'I', (byte)'O', (byte)'N' }, BatteryChemistry.LithiumIon)]
        [DataRow(new byte[] { (byte)'L', (byte)'i', (byte)'-', (byte)'I' }, BatteryChemistry.LithiumIon)]
        [DataRow(new byte[] { (byte)'N', (byte)'i', (byte)'C', (byte)'d' }, BatteryChemistry.NickelCadmium)]
        [DataRow(new byte[] { (byte)'N', (byte)'i', (byte)'M', (byte)'H' }, BatteryChemistry.NickelMetalHydride)]
        [DataRow(new byte[] { (byte)'N', (byte)'i', (byte)'Z', (byte)'n' }, BatteryChemistry.NickelZinc)]
        [DataRow(new byte[] { (byte)'R', (byte)'A', (byte)'M', 0 }, BatteryChemistry.AlkalineManganese)]
        public void DecodeChemistry_MapsKnownBatteryCodes(byte[] chemistry, BatteryChemistry expected)
        {
            // Act and assert
            Assert.AreEqual(expected, BatteryValueDecoder.DecodeChemistry(chemistry));
        }

        /// <summary>
        /// Verifies that decode chemistry returns unknown for unsupported code.
        /// </summary>
        [TestMethod]
        public void DecodeChemistry_ReturnsUnknownForUnsupportedCode()
        {
            // Act and assert
            Assert.AreEqual(
                BatteryChemistry.Unknown,
                BatteryValueDecoder.DecodeChemistry(new byte[] { (byte)'?', (byte)'?', (byte)'?', (byte)'?' }));
        }

        /// <summary>
        /// Verifies that decode degradation level handles unknown capacity.
        /// </summary>
        [TestMethod]
        public void DecodeDegradationLevel_HandlesUnknownCapacity()
        {
            // Act and assert
            Assert.IsNull(BatteryValueDecoder.DecodeDegradationLevel(0xFFFFFFFF, 50000));
            Assert.IsNull(BatteryValueDecoder.DecodeDegradationLevel(50000, 0xFFFFFFFF));
        }

        /// <summary>
        /// Verifies that decode degradation level handles zero designed capacity.
        /// </summary>
        [TestMethod]
        public void DecodeDegradationLevel_HandlesZeroDesignedCapacity()
        {
            // Act and assert
            Assert.IsNull(BatteryValueDecoder.DecodeDegradationLevel(0, 50000));
        }

        /// <summary>
        /// Verifies that decode degradation level calculates wear percent.
        /// </summary>
        [TestMethod]
        public void DecodeDegradationLevel_CalculatesWearPercent()
        {
            // Act and assert
            Assert.AreEqual(20.0, BatteryValueDecoder.DecodeDegradationLevel(50000, 40000).Value, 0.0001);
        }

        /// <summary>
        /// Verifies that format chemistry returns display name.
        /// </summary>
        /// <param name="chemistry">The chemistry used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        [TestMethod]
        [DataRow(BatteryChemistry.LeadAcid, "Lead Acid")]
        [DataRow(BatteryChemistry.NickelCadmium, "Nickel-Cadmium")]
        [DataRow(BatteryChemistry.NickelMetalHydride, "Nickel-Metal Hydride")]
        [DataRow(BatteryChemistry.LithiumIon, "Lithium Ion")]
        [DataRow(BatteryChemistry.NickelZinc, "Nickel-Zinc")]
        [DataRow(BatteryChemistry.AlkalineManganese, "Rechargeable Alkaline-Manganese")]
        [DataRow(BatteryChemistry.Unknown, "Unknown")]
        public void FormatChemistry_ReturnsDisplayName(BatteryChemistry chemistry, string expected)
        {
            // Act and assert
            Assert.AreEqual(expected, BatteryValueDecoder.FormatChemistry(chemistry));
        }

        /// <summary>
        /// Verifies that decode chemistry handles null and wrong length codes.
        /// </summary>
        [TestMethod]
        public void DecodeChemistry_HandlesNullAndWrongLengthCodes()
        {
            // Act and assert
            Assert.AreEqual(BatteryChemistry.Unknown, BatteryValueDecoder.DecodeChemistry(null)                    );
            Assert.AreEqual(BatteryChemistry.Unknown, BatteryValueDecoder.DecodeChemistry(new byte[] { (byte)'L' }));
        }

        /// <summary>
        /// Verifies that format chemistry code trims trailing nulls and spaces.
        /// </summary>
        [TestMethod]
        public void FormatChemistryCode_TrimsTrailingNullsAndSpaces()
        {
            // Act and assert
            Assert.AreEqual(
                "LION",
                BatteryValueDecoder.FormatChemistryCode(
                    new byte[] { (byte)'L', (byte)'I', (byte)'O', (byte)'N', 0, (byte)' ' }));
            Assert.AreEqual(string.Empty, BatteryValueDecoder.FormatChemistryCode(null)               );
            Assert.AreEqual(string.Empty, BatteryValueDecoder.FormatChemistryCode(Array.Empty<byte>()));
        }

        #endregion
    }
}
