// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;
using HardwareSensor = BlackSharp.Hardware.Abstractions.Interfaces.ISensor;
using HardwareSensorType = BlackSharp.Hardware.Abstractions.Enums.SensorType;

namespace BlackSharp.Hardware.SuperIO.Tests.Models
{
    /// <summary>
    /// Verifies the behavior of mainboard sensor reading.
    /// </summary>
    [TestClass]
    public sealed class MainboardSensorReadingTests
    {
        #region Public

        /// <summary>
        /// Verifies that current mainboard sensor type maps to hardware current sensor type.
        /// </summary>
        [TestMethod]
        public void CurrentMainboardSensorTypeMapsToHardwareCurrentSensorType()
        {
            // Arrange
            var reading = new MainboardSensorReading
            {
                SensorType = MainboardSensorType.Current,
            };

            // Act and assert
            Assert.AreEqual(HardwareSensorType.Current, ((HardwareSensor)reading).SensorType);
        }

        /// <summary>
        /// Verifies that other mainboard sensor type maps to hardware other sensor type.
        /// </summary>
        [TestMethod]
        public void OtherMainboardSensorTypeMapsToHardwareOtherSensorType()
        {
            // Arrange
            var reading = new MainboardSensorReading
            {
                SensorType = MainboardSensorType.Other,
            };

            // Act and assert
            Assert.AreEqual(HardwareSensorType.Other, ((HardwareSensor)reading).SensorType);
        }

        #endregion
    }
}
