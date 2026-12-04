// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    public sealed partial class AcpiEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that discovery uses the supplied HP board identity to select the fan profile from a mixed chip inventory.
        /// </summary>
        /// <param name="includeSuperIO">Whether discovery also prepares the Super I/O fallback backend.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DiscoveryUsesSuppliedBoardIdentityForSensorAndControlProfiles(bool includeSuperIO)
        {
            // Arrange
            var supported = CreateAcpiEmbeddedControllerChip(0xF0EC0802);

            var unrelated = new MainboardChipDevice(1, default,
                new MainboardChipIdentity(MainboardChipVendor.Unknown, MainboardChipModel.Unknown, "Unknown", "Not an EC"));

            var access = new TestMainboardChipAccess(unrelated, supported);
            access.SetRegister(0xB2, 0xE0);
            access.SetRegister(0xB3, 0x01);

            var identity = new MainboardIdentity("HP", "HP Envy 17");

            var options  = new EmbeddedControllerHardwareProviderOptions
            {
                MainboardIdentityProvider        = new FixtureMainboardIdentityProvider(identity),
                IncludeSuperIOFanControlFallback = includeSuperIO,
                LinuxHwmonPath                   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
            };

            var provider = new EmbeddedControllerHardwareProvider(access, options);

            // Act
            var candidates = provider.DiscoverHardware();

            // Assert
            var hardware = (EmbeddedControllerHardware)candidates.Single();
            try
            {
                Assert.AreEqual("HP Envy 17"        , hardware.Name        );
                Assert.AreEqual("HP"                , hardware.Manufacturer);
                Assert.AreEqual("Embedded Controller", hardware.Model       );
                Assert.AreEqual(1000D, hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Fan).Value);

                Assert.HasCount(1, hardware.Controls);
                Assert.IsEmpty(access.Writes);
            }
            finally
            {
                hardware.Dispose();
            }
        }

        #endregion
    }
}
