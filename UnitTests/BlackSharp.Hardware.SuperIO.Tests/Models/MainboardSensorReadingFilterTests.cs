// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of mainboard sensor reading filter.
    /// </summary>
    [TestClass]
    public sealed class MainboardSensorReadingFilterTests
    {
        #region Public

        /// <summary>
        /// Verifies that get available readings returns original list when all readings are available.
        /// </summary>
        [TestMethod]
        public void GetAvailableReadings_ReturnsOriginalListWhenAllReadingsAreAvailable()
        {
            // Arrange
            var readings = new[]
            {
                new MainboardSensorReading { Value = 0.0 },
                new MainboardSensorReading { Value = 42.5 },
            };

            // Act
            var result = MainboardSensorReadingFilter.GetAvailableReadings(readings);

            // Assert
            Assert.AreSame(readings, result);
        }

        /// <summary>
        /// Verifies that get available readings removes unavailable readings.
        /// </summary>
        [TestMethod]
        public void GetAvailableReadings_RemovesUnavailableReadings()
        {
            // Arrange
            var firstAvailableReading = new MainboardSensorReading { Value = 1.0 };

            var secondAvailableReading = new MainboardSensorReading { Value = -2.0 };

            var readings = new[]
            {
                firstAvailableReading,
                new MainboardSensorReading { Value = null },
                new MainboardSensorReading { Value = double.NaN },
                secondAvailableReading,
                new MainboardSensorReading { Value = double.PositiveInfinity },
                new MainboardSensorReading { Value = double.NegativeInfinity },
            };

            // Act
            var result = MainboardSensorReadingFilter.GetAvailableReadings(readings);

            // Assert
            CollectionAssert.AreEqual(
                new[] { firstAvailableReading, secondAvailableReading },
                result.ToArray());
        }

        /// <summary>
        /// Verifies that get available readings throws argument null exception.
        /// </summary>
        [TestMethod]
        public void GetAvailableReadings_ThrowsArgumentNullException()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => MainboardSensorReadingFilter.GetAvailableReadings(null));
        }

        #endregion
    }
}
