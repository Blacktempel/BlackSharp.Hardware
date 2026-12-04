// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.FanControl.Provider;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    public sealed partial class AcpiEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that Compal manual fan commands encode duty as a percentage.
        /// </summary>
        /// <param name="productName">The board name reported by the fixture.</param>
        /// <param name="expectedChannels">The number of controls found for this board.</param>
        [TestMethod]
        [DataRow("ISRAA", 1)]
        [DataRow("IBL80", 2)]
        public void CompalFanControlsConvertDutyToPercent(string productName, int expectedChannels)
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xF0EC0770);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            var options = new EmbeddedControllerFanControlOptions
            {
                Mainboard      = new MainboardIdentity("Compal", productName),
                ExternalAccess = externalAccess,
            };

            var provider = new AcpiEmbeddedControllerFanControlProvider(options);
            var channels = provider.GetFanControls(access, chip);

            // Act
            var manual = provider.TrySetManualFanDuty(access, chip, channels[0].ChannelID, 128);

            // Assert
            Assert.HasCount(expectedChannels, channels);
            Assert.IsTrue(manual);

            CollectionAssert.AreEqual(new[] { "46:32" }, externalAccess.Writes);
            Assert.IsEmpty(access.Writes);
        }

        /// <summary>
        /// Verifies that a matching board name alone cannot enable writes to an unverified controller.
        /// </summary>
        [TestMethod]
        public void CompalFanControlsRejectUnexpectedChipID()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xF0EC0201);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            var options = new EmbeddedControllerFanControlOptions
            {
                Mainboard      = new MainboardIdentity("Compal", "IBL80"),
                ExternalAccess = externalAccess,
            };

            var provider = new AcpiEmbeddedControllerFanControlProvider(options);

            // Act
            var channels = provider.GetFanControls(access, chip);

            // Assert
            Assert.IsEmpty(channels);
            Assert.IsEmpty(externalAccess.Writes);
            Assert.IsEmpty(access.Writes);
        }

        #endregion
    }
}
