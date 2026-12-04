// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;

namespace BlackSharp.Hardware.AuxiliaryControllers.Tests.MSI.Nuc126.Protocol
{
    /// <summary>
    /// Verifies the behavior of nuc 126 value decoder.
    /// </summary>
    [TestClass]
    public sealed class Nuc126ValueDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that fan speed uses packed divisor and integer division.
        /// </summary>
        [TestMethod]
        public void DecodeFanSpeed_UsesPackedDivisorAndIntegerDivision()
        {
            // Act and assert
            Assert.AreEqual(1000.0, Nuc126ValueDecoder.DecodeFanSpeed(42, 48).Value  , 0.000001);
            Assert.AreEqual(0.0   , Nuc126ValueDecoder.DecodeFanSpeed(0, 0).Value    , 0.000001);
            Assert.AreEqual(0.0   , Nuc126ValueDecoder.DecodeFanSpeed(255, 248).Value, 0.000001);
        }

        /// <summary>
        /// Verifies that invalid temperature values are unavailable.
        /// </summary>
        [TestMethod]
        public void InvalidTemperatureValuesAreUnavailable()
        {
            // Act and assert
            Assert.IsFalse(Nuc126ValueDecoder.DecodeTemperature(0).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeTemperature(192).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeRtdTemperature(0x80, 0).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeRtdTemperature(0xC0, 0).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeRtdTemperature(0xCF, 0).HasValue);
        }

        /// <summary>
        /// Verifies that invalid voltage values are unavailable.
        /// </summary>
        [TestMethod]
        public void InvalidVoltageValuesAreUnavailable()
        {
            // Act and assert
            Assert.IsFalse(Nuc126ValueDecoder.DecodeVoltage(0).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeVoltage(10).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeVoltage(ushort.MaxValue).HasValue);
            Assert.IsFalse(Nuc126ValueDecoder.DecodeLegacyVoltage(0, 0).HasValue);
        }

        /// <summary>
        /// Verifies that legacy voltage uses two millivolt resolution.
        /// </summary>
        [TestMethod]
        public void DecodeLegacyVoltage_UsesTwoMillivoltResolution()
        {
            // Act and assert
            Assert.AreEqual(1.0, Nuc126ValueDecoder.DecodeLegacyVoltage(125, 0).Value, 0.000001);
        }

        /// <summary>
        /// Verifies that rtd temperature uses one eighth degree fraction.
        /// </summary>
        [TestMethod]
        public void DecodeRtdTemperature_UsesOneEighthDegreeFraction()
        {
            // Act and assert
            Assert.AreEqual(30.375, Nuc126ValueDecoder.DecodeRtdTemperature(30, 96).Value, 0.000001);
        }

        /// <summary>
        /// Verifies that temperature uses whole degree resolution.
        /// </summary>
        [TestMethod]
        public void DecodeTemperature_UsesWholeDegreeResolution()
        {
            // Act and assert
            Assert.AreEqual(1.0  , Nuc126ValueDecoder.DecodeTemperature(1).Value  , 0.000001);
            Assert.AreEqual(191.0, Nuc126ValueDecoder.DecodeTemperature(191).Value, 0.000001);
        }

        /// <summary>
        /// Verifies that voltage values use millivolt resolution.
        /// </summary>
        [TestMethod]
        public void DecodeVoltage_VoltageValuesUseMillivoltResolution()
        {
            // Act and assert
            Assert.AreEqual(1.1  , Nuc126ValueDecoder.DecodeVoltage(1100).Value, 0.000001);
            Assert.AreEqual(1.8  , Nuc126ValueDecoder.DecodeVoltage(1800).Value, 0.000001);
            Assert.AreEqual(0.925, Nuc126ValueDecoder.DecodeVoltage(925).Value , 0.000001);
        }

        /// <summary>
        /// Verifies that water flow uses controller scaling.
        /// </summary>
        [TestMethod]
        public void DecodeWaterFlow_UsesControllerScaling()
        {
            // Act and assert
            Assert.AreEqual(10.0, Nuc126ValueDecoder.DecodeWaterFlow(392).Value, 0.000001);
        }

        #endregion
    }
}
