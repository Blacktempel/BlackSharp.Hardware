// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;

namespace BlackSharp.Hardware.Tests.Abstractions
{
    /// <summary>
    /// Verifies the behavior of hardware identifier.
    /// </summary>
    [TestClass]
    public sealed class HardwareIdentifierTests
    {
        #region Public

        /// <summary>
        /// Verifies that sensor identifiers use central prefixes.
        /// </summary>
        [TestMethod]
        public void SensorIdentifiersUseCentralPrefixes()
        {
            // Act and assert
            Assert.AreEqual("Temperature/2"  , HardwareSensorID.Temperature(2)                                            );
            Assert.AreEqual("Fan/Fan3"       , HardwareSensorID.FanChannel(3)                                             );
            Assert.AreEqual("Power/Package"  , HardwareSensorID.Power("Package")                                          );
            Assert.AreEqual("PMT/Zen4/1/Tctl", HardwareSensorID.PMT(HardwareSensorID.CombineSegments("Zen4", "1", "Tctl")));
        }

        /// <summary>
        /// Verifies that control identifiers use central prefix.
        /// </summary>
        [TestMethod]
        public void ControlIdentifiersUseCentralPrefix()
        {
            // Act and assert
            Assert.AreEqual("Control/Fan2" , HardwareControlID.Fan(2)        );
            Assert.AreEqual("Control/Pump1", HardwareControlID.Pump(1)       );
            Assert.AreEqual("Control/Mode" , HardwareControlID.Create("Mode"));
        }

        #endregion
    }
}
