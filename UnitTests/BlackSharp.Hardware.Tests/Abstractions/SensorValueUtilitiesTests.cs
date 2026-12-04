// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;

namespace BlackSharp.Hardware.Tests.Abstractions
{
    /// <summary>
    /// Verifies the behavior of sensor value utilities.
    /// </summary>
    [TestClass]
    public sealed class SensorValueUtilitiesTests
    {
        #region Public

        /// <summary>
        /// Verifies that normalize percentage returns valid value.
        /// </summary>
        [TestMethod]
        public void NormalizePercentage_ReturnsValidValue()
        {
            // Act
            var result = SensorValueUtilities.NormalizePercentage(42.5);

            // Assert
            Assert.AreEqual(42.5, result);
        }

        /// <summary>
        /// Verifies that normalize percentage caps values above one hundred.
        /// </summary>
        [TestMethod]
        public void NormalizePercentage_CapsValuesAboveOneHundred()
        {
            // Act
            var result = SensorValueUtilities.NormalizePercentage(120);

            // Assert
            Assert.AreEqual(100, result);
        }

        /// <summary>
        /// Verifies that normalize percentage rejects invalid values.
        /// </summary>
        [TestMethod]
        public void NormalizePercentage_RejectsInvalidValues()
        {
            // Act and assert
            Assert.IsNull(SensorValueUtilities.NormalizePercentage(null));
            Assert.IsNull(SensorValueUtilities.NormalizePercentage(-1));
            Assert.IsNull(SensorValueUtilities.NormalizePercentage(double.NaN));
            Assert.IsNull(SensorValueUtilities.NormalizePercentage(double.NegativeInfinity));
            Assert.IsNull(SensorValueUtilities.NormalizePercentage(double.PositiveInfinity));
        }

        #endregion
    }
}
