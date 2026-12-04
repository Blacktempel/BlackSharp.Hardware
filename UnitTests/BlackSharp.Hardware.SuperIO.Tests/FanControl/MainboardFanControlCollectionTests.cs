// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.Tests.FanControl
{
    /// <summary>
    /// Verifies the behavior of mainboard fan control collection.
    /// </summary>
    [TestClass]
    public sealed class MainboardFanControlCollectionTests
    {
        #region Public

        /// <summary>
        /// Verifies that synchronize preserves instances and copies manual duty values.
        /// </summary>
        [TestMethod]
        public void Synchronize_PreservesInstancesAndCopiesManualDutyValues()
        {
            // Arrange
            var existingControl = new MainboardFanControlChannel
            {
                ChannelID         = "PWM1",
                ManualDutyRaw     = 0x20,
                ManualDutyPercent = 12.5,
            };

            var target = new List<MainboardFanControlChannel> { existingControl };

            var source = new[]
            {
                new MainboardFanControlChannel
                {
                    ChannelID         = "PWM1",
                    ManualDutyRaw     = 0x99,
                    ManualDutyPercent = 60.0,
                },
            };

            // Act
            MainboardFanControlCollection.Synchronize(target, source);

            // Assert
            Assert.AreEqual(1, target.Count);

            Assert.AreSame(existingControl, target[0]);

            Assert.AreEqual((byte)0x99, target[0].ManualDutyRaw    );
            Assert.AreEqual(60.0      , target[0].ManualDutyPercent);
        }

        #endregion
    }
}
