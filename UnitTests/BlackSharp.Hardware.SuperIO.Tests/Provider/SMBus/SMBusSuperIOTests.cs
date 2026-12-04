// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Provider.SMBus;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.Tests.Provider.SMBus
{
    /// <summary>
    /// Verifies the behavior of SMBus super I/O.
    /// </summary>
    [TestClass]
    public sealed class SMBusSuperIOTests
    {
        #region Public

        /// <summary>
        /// Verifies that detects NCT7511OR NCT7802AND reads sensors.
        /// </summary>
        [TestMethod]
        public void DetectsNct7511OrNct7802AndReadsSensors()
        {
            // Arrange
            var access = new TestSMBusAccess();

            access.AddController(3, true);

            AddDetectedChip(access, 3, 0x2D);

            AddSensorRegisters(access, 3, 0x2D);

            // Act
            var hardware = new SMBusSuperIOHardwareProvider(access)
                .DiscoverHardware()
                .Single();

            // Assert
            Assert.AreEqual(HardwareType.SuperIO, hardware.HardwareType);
            Assert.AreEqual("NCT7511Y/NCT7802Y" , hardware.Name        );

            var sensors = hardware.Sensors.ToDictionary(sensor => sensor.ID);

            Assert.AreEqual(14, sensors.Count);

            AssertValue(sensors, "NCT7511Y_NCT7802Y.VCC"  , 1.612             );
            AssertValue(sensors, "NCT7511Y_NCT7802Y.VCORE", 0.726             );
            AssertValue(sensors, "NCT7511Y_NCT7802Y.VSEN1", 0.646             );
            AssertValue(sensors, "NCT7511Y_NCT7802Y.TEMP0", 30.625            );
            AssertValue(sensors, "NCT7511Y_NCT7802Y.TEMP4", 50.25             );
            AssertValue(sensors, "NCT7511Y_NCT7802Y.FAN1" , 1350000.0 / 1347.0);
        }

        /// <summary>
        /// Verifies that ignores disabled controllers and unsupported IDs.
        /// </summary>
        [TestMethod]
        public void IgnoresDisabledControllersAndUnsupportedIDs()
        {
            // Arrange
            var access = new TestSMBusAccess();

            access.AddController(1, false);
            access.AddController(2, true );

            AddDetectedChip(access, 1, 0x2D);

            access.SetRegister(2, 0x2D, 0xFE, 0xC3);
            access.SetRegister(2, 0x2D, 0xFF, 0x10);

            // Act
            var hardware = new SMBusSuperIOHardwareProvider(access)
                .DiscoverHardware();

            // Assert
            Assert.AreEqual(0, hardware.Count);
        }

        /// <summary>
        /// Verifies that report contains SMBus chip readings and register dump.
        /// </summary>
        [TestMethod]
        public void ReportContainsSMBusChipReadingsAndRegisterDump()
        {
            // Arrange
            var access = new TestSMBusAccess();

            access.AddController(3, true);

            AddDetectedChip(access, 3, 0x2D);

            AddSensorRegisters(access, 3, 0x2D);

            var hardware = new SMBusSuperIOHardwareProvider(access)
                .DiscoverHardware()
                .Single();

            // Act
            var report = ((IHardwareReportProvider)hardware).GetReport();

            // Assert
            StringAssert.Contains(report, "SMBusChip"                      );
            StringAssert.Contains(report, "Address: 0x2D"                  );
            StringAssert.Contains(report, "SensorID: NCT7511Y_NCT7802Y.VCC");
            StringAssert.Contains(report, "SMBusRegisters"                 );
            StringAssert.Contains(report, "F0:"                            );
            StringAssert.Contains(report, "C3 20"                          );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that add detected chip.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        private static void AddDetectedChip(TestSMBusAccess access, uint controllerIndex, byte address)
        {
            access.SetRegister(controllerIndex, address, 0xFE, 0xC3);
            access.SetRegister(controllerIndex, address, 0xFF, 0x20);
        }

        /// <summary>
        /// Verifies that add sensor registers.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        private static void AddSensorRegisters(TestSMBusAccess access, uint controllerIndex, byte address)
        {
            access.SetRegister(controllerIndex, address, 0x01, 40  );
            access.SetRegister(controllerIndex, address, 0x02, 31  );
            access.SetRegister(controllerIndex, address, 0x03, 32  );
            access.SetRegister(controllerIndex, address, 0x04, 30  );
            access.SetRegister(controllerIndex, address, 0x05, 0xA0);
            access.SetRegister(controllerIndex, address, 0x06, 50  );
            access.SetRegister(controllerIndex, address, 0x07, 51  );
            access.SetRegister(controllerIndex, address, 0x08, 0x40);
            access.SetRegister(controllerIndex, address, 0x09, 100 );
            access.SetRegister(controllerIndex, address, 0x0A, 90  );
            access.SetRegister(controllerIndex, address, 0x0C, 80  );
            access.SetRegister(controllerIndex, address, 0x0D, 70  );
            access.SetRegister(controllerIndex, address, 0x0E, 60  );
            access.SetRegister(controllerIndex, address, 0x0F, 0xC0);
            access.SetRegister(controllerIndex, address, 0x10, 0x2A);
            access.SetRegister(controllerIndex, address, 0x11, 0x20);
            access.SetRegister(controllerIndex, address, 0x12, 0x30);
            access.SetRegister(controllerIndex, address, 0x13, 0x18);
        }

        /// <summary>
        /// Asserts value.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertValue(IReadOnlyDictionary<string, ISensor> sensors, string id, double expected)
        {
            Assert.IsTrue(sensors.TryGetValue(id, out var sensor), "Sensor '" + id + "' was not published.");
            Assert.IsTrue(sensor.Value.HasValue                  , "Sensor '" + id + "' returned no value.");

            Assert.AreEqual(expected, sensor.Value.Value, 0.000001, "Sensor '" + id + "' returned an unexpected value.");
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test SMBus access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestSMBusAccess : ISMBusAccess
        {
            #region Fields

            /// <summary>
            /// Stores the known controllers entries used by this component.
            /// </summary>
            readonly List<SMBusIdentificationResult> _controllers = new();

            /// <summary>
            /// Stores the known registers entries used by this component.
            /// </summary>
            readonly Dictionary<string, byte>        _registers   = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<SMBusIdentificationResult> controllers, out DriverIoctlFailure? failure)
            {
                controllers = _controllers;
                failure     = null;

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadByte(uint controllerIndex, byte address, byte command, out byte value, out DriverIoctlFailure? failure)
            {
                failure = null;

                return _registers.TryGetValue(CreateKey(controllerIndex, address, command), out value);
            }

            /// <summary>
            /// Verifies that add controller.
            /// </summary>
            /// <param name="controllerIndex">The controller index used by the operation.</param>
            /// <param name="enabled">The enabled used by the operation.</param>
            public void AddController(uint controllerIndex, bool enabled)
            {
                _controllers.Add(new SMBusIdentificationResult
                {
                    IsIOEnabled = enabled,
                    DriverIndex = controllerIndex,
                    Descriptor = new SMBusDescriptor
                    {
                        Name = new byte[32],
                    },
                });
            }

            /// <summary>
            /// Verifies that set register.
            /// </summary>
            /// <param name="controllerIndex">The controller index used by the operation.</param>
            /// <param name="address">The address used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">The value to use for set register.</param>
            public void SetRegister(uint controllerIndex, byte address, byte command, byte value)
            {
                _registers[CreateKey(controllerIndex, address, command)] = value;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that create key.
            /// </summary>
            /// <param name="controllerIndex">The controller index used by the operation.</param>
            /// <param name="address">The address used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <returns>A new key instance.</returns>
            private static string CreateKey(uint controllerIndex, byte address, byte command)
            {
                return HardwareIDUtilities.CombineSegments(
                    controllerIndex.ToString(CultureInfo.InvariantCulture),
                    address.ToString("X2", CultureInfo.InvariantCulture),
                    command.ToString("X2", CultureInfo.InvariantCulture));
            }

            #endregion
        }

        #endregion
    }
}
