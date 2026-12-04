// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Cooler.Protocols.AquaComputer;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.AquaComputer
{
    /// <summary>
    /// Verifies Aqua Computer sensor-model initialization through simulated HID responses.
    /// </summary>
    [TestClass]
    public sealed class AquaComputerProtocolStateTests
    {
        #region Public

        /// <summary>
        /// Verifies the MPS feature-report topology and decoded values.
        /// </summary>
        [TestMethod]
        public void MPS_InitializesSensorModelFromFeatureReport()
        {
            // Arrange
            using var device = new AquaComputerMPSDevice(
                HIDDeviceTestFactory.Create("mps", 0x0C70, AquaComputerMPSDevice.ProductID),
                new CoolerHardwareProviderOptions());

            var data = new byte[64];

            data.WriteUInt16LittleEndian(3 , 123 );
            data.WriteUInt16LittleEndian(35, 456 );
            data.WriteUInt16LittleEndian(43, 2500);
            data.WriteUInt16LittleEndian(45, 3150);

            // Act
            device.InitializeSensorModel(data);

            // Assert
            Assert.AreEqual("123", device.FirmwareVersion);
            Assert.HasCount(3, device.Sensors);

            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
        }

        /// <summary>
        /// Verifies every Aquastream XT license variant and its complete feature-report telemetry.
        /// </summary>
        [TestMethod]
        public void AquastreamXT_InitializesEveryVariantFromFeatureReport()
        {
            // Arrange
            var variants = new[]
            {
                new AquastreamVariant((byte)0x01, "Ultra + Internal Flow Sensor"),
                new AquastreamVariant((byte)0x04, "Ultra"),
                new AquastreamVariant((byte)0x02, "Advanced"),
                new AquastreamVariant((byte)0x00, "Standard"),
            };

            // Act and assert
            foreach (var variant in variants)
            {
                using var device = new AquaComputerAquastreamXTDevice(
                    HIDDeviceTestFactory.Create("aquastream-xt", 0x0C70, AquaComputerAquastreamXTDevice.ProductID),
                    new CoolerHardwareProviderOptions());
                var data = new byte[64];

                data.WriteUInt16LittleEndian(7 , 610 );
                data.WriteUInt16LittleEndian(9 , 732 );
                data.WriteInt16LittleEndian (11, 625 );
                data.WriteUInt16LittleEndian(13, 2500);
                data.WriteUInt16LittleEndian(15, 2600);
                data.WriteUInt16LittleEndian(17, 2700);
                data.WriteInt16LittleEndian (19, 1500);
                data.WriteUInt16LittleEndian(21, 1250);
                data.WriteUInt32LittleEndian(23, 120 );
                data.WriteUInt32LittleEndian(27, 1300);
                data.WriteUInt16LittleEndian(50, 321 );

                data[31] = 128;
                data[33] = variant.Mode;

                device.InitializeSensorModel(data);

                Assert.AreEqual("321", device.FirmwareVersion);
                Assert.Contains(variant.Name, device.Name);
                Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));

                Assert.AreEqual(device.Sensors.Single(sensor => sensor.ID.EndsWith("Duty/ExternalFan", StringComparison.Ordinal)).Value, device.FanControls[0].CurrentDutyPercent);
            }
        }

        /// <summary>
        /// Verifies both Farbwerk report layouts, including unavailable temperature probes.
        /// </summary>
        [TestMethod]
        public void Farbwerk_InitializesBothReportLayouts()
        {
            // Arrange
            var devices = new AquaComputerFarbwerkDeviceBase[]
            {
                new AquaComputerFarbwerkDevice(
                    HIDDeviceTestFactory.Create("farbwerk", 0x0C70, AquaComputerFarbwerkDevice.ProductID),
                    new CoolerHardwareProviderOptions()),
                new AquaComputerFarbwerk360Device(
                    HIDDeviceTestFactory.Create("farbwerk-360", 0x0C70, AquaComputerFarbwerk360Device.ProductID),
                    new CoolerHardwareProviderOptions()),
            };

            // Act and assert
            foreach (var device in devices)
            {
                using (device)
                {
                    var data = Enumerable.Repeat((byte)1, 140).ToArray();

                    if (device is AquaComputerFarbwerkDevice)
                    {
                        data.WriteUInt16BigEndian(47, (ushort)short.MaxValue);
                    }
                    else
                    {
                        data.WriteUInt16BigEndian(50, (ushort)short.MaxValue);
                    }

                    device.InitializeSensorModel(data);

                    Assert.HasCount(16, device.Sensors);
                    Assert.HasCount(1, device.Sensors.Where(sensor => !sensor.Value.HasValue));
                }
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Describes an Aquastream XT mode and its display name.
        /// </summary>
        private readonly struct AquastreamVariant
        {
            #region Constructor

            /// <summary>
            /// Creates a value that describes an Aquastream XT mode and its display name.
            /// </summary>
            /// <param name="mode">The raw mode byte.</param>
            /// <param name="name">The expected variant name.</param>
            public AquastreamVariant(byte mode, string name)
            {
                Mode = mode;
                Name = name;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the raw mode byte.
            /// </summary>
            public byte Mode { get; }

            /// <summary>
            /// Gets the expected variant name.
            /// </summary>
            public string Name { get; }

            #endregion
        }

        #endregion
    }
}
