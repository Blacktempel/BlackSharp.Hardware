// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.Tests.Reporting
{
    /// <summary>
    /// Verifies the behavior of super I/O hardware report.
    /// </summary>
    [TestClass]
    public sealed class SuperIOHardwareReportTests
    {
        #region Public

        /// <summary>
        /// Verifies that report contains chip sensor and register information.
        /// </summary>
        [TestMethod]
        public void ReportContainsChipSensorAndRegisterInformation()
        {
            // Arrange
            var chip   = CreateChip();
            var access = new TestMainboardChipAccess(chip);

            access.SetRuntimeRegister(0x10, 0x7B);

            access.SetConfigurationRegister(0x20, 0x42);

            var reader = new SuperIOReader(access, new ISuperIOSensorProvider[] { new TestSensorProvider() }, new SuperIOReaderOptions { Mainboard = new MainboardIdentity("TestVendor", "TestBoard"), BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance }, });

            var fanControlBackend = new SuperIOFanControlBackend(access, Array.Empty<ISuperIOSensorProvider>(), new SuperIOFanControlOptions { Mainboard = new MainboardIdentity("TestVendor", "TestBoard"), BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance }, });

            var hardware = new SuperIOHardware(chip, reader, fanControlBackend);

            // Act
            var report = hardware.GetReport();

            // Assert
            Assert.AreEqual("TestBoard"       , hardware.Name        );
            Assert.AreEqual("TestVendor"      , hardware.Manufacturer);
            Assert.AreEqual("Nuvoton NCT6798D", hardware.Model       );

            StringAssert.Contains(report, "SuperIO"               );
            StringAssert.Contains(report, "RawChipID: 0x0005D428" );
            StringAssert.Contains(report, "TEST.VIN1"             );
            StringAssert.Contains(report, "RawValue: 0x0000007B"  );
            StringAssert.Contains(report, "ConfigurationRegisters");
            StringAssert.Contains(report, "RuntimeRegisters"      );
            StringAssert.Contains(report, "20: 42"                );
            StringAssert.Contains(report, "10: 7B"                );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create chip.
        /// </summary>
        /// <returns>A new chip instance.</returns>
        private static MainboardChipDevice CreateChip()
        {
            var info = new MainboardChipInfo
            {
                Vendor           = MainboardChipVendor.NuvotonWinbond,
                AccessKind       = MainboardChipAccessKind.SuperIoIndexedIo,
                RawChipID        = 0x0005D428,
                RawRevision      = 0x00000001,
                ConfigIndexPort  = 0x002E,
                ConfigDataPort   = 0x002F,
                RuntimeIndexPort = 0x0295,
                RuntimeDataPort  = 0x0296,
                BaseAddress      = 0x0290,
            };

            var identity = new MainboardChipIdentity(
                MainboardChipVendor.NuvotonWinbond,
                MainboardChipModel.NuvotonNCT6798D,
                "Nuvoton",
                "Nuvoton NCT6798D");

            return new MainboardChipDevice(0, info, identity);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test mainboard chip access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestMainboardChipAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestMainboardChipAccess"/> class.
            /// </summary>
            /// <param name="chips">The chips used by the operation.</param>
            public TestMainboardChipAccess(params MainboardChipDevice[] chips)
            {
                _chips = chips;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known chips entries used by this component.
            /// </summary>
            readonly IReadOnlyList<MainboardChipDevice> _chips;

            /// <summary>
            /// Stores the known registers entries used by this component.
            /// </summary>
            readonly Dictionary<string, byte> _registers = new Dictionary<string, byte>();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = _chips;

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out byte value,
                out DriverIoctlFailure? failure)
            {
                failure = null;
                var key = CreateKey(space, registerIndex, bank);

                value = _registers.TryGetValue(key, out var registerValue) ? registerValue : (byte)0;

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte value,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                _registers[CreateKey(space, registerIndex, bank)] = value;

                return true;
            }

            /// <summary>
            /// Verifies that set configuration register.
            /// </summary>
            /// <param name="registerIndex">The register index used by the operation.</param>
            /// <param name="value">The value to use for set configuration register.</param>
            public void SetConfigurationRegister(byte registerIndex, byte value)
            {
                _registers[CreateKey(MainboardChipRegisterSpace.Configuration, registerIndex, 0)] =
                    value;
            }

            /// <summary>
            /// Verifies that set runtime register.
            /// </summary>
            /// <param name="registerIndex">The register index used by the operation.</param>
            /// <param name="value">The value to use for set runtime register.</param>
            public void SetRuntimeRegister(byte registerIndex, byte value)
            {
                _registers[CreateKey(MainboardChipRegisterSpace.Runtime, registerIndex, 0)] =
                    value;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that create key.
            /// </summary>
            /// <param name="space">The space used by the operation.</param>
            /// <param name="registerIndex">The register index used by the operation.</param>
            /// <param name="bank">The bank used by the operation.</param>
            /// <returns>A new key instance.</returns>
            private static string CreateKey(MainboardChipRegisterSpace space, byte registerIndex, byte bank)
            {
                return HardwareIDUtilities.CombineSegments(
                    ((int)space).ToString(CultureInfo.InvariantCulture),
                    bank.ToString("X2", CultureInfo.InvariantCulture),
                    registerIndex.ToString("X2", CultureInfo.InvariantCulture));
            }

            #endregion
        }

        /// <summary>
        /// Provides test sensor services to the hardware monitoring pipeline.
        /// </summary>
        sealed class TestSensorProvider : ISuperIOBoardAwareSensorProvider
        {
            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardChipDevice chip)
            {
                return true;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
            {
                return ReadSensors(access, MainboardIdentity.Empty, chip);
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(
                IMainboardChipAccess access,
                MainboardIdentity mainboard,
                MainboardChipDevice chip)
            {
                if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, 0x10, 0, MainboardChipRegisterAccessFlags.None, out var raw, out _))
                {
                    return Array.Empty<MainboardSensorReading>();
                }

                return new[]
                {
                    new MainboardSensorReading
                    {
                        ChipIndex   = chip.Index,
                        Vendor      = chip.Identity.Vendor,
                        Chip        = chip.Identity.Chip,
                        VendorName  = chip.Identity.VendorName,
                        ChipName    = chip.Identity.ChipName,
                        BoardVendor = mainboard.Manufacturer,
                        BoardName   = mainboard.ProductName,
                        ProfileName = "TestProfile",
                        SensorType  = MainboardSensorType.Voltage,
                        SensorID    = "TEST.VIN1",
                        Name        = "Voltage #1",
                        Register    = 0x10,
                        RawValue    = raw,
                        Value       = raw / 100.0,
                        Unit        = "V",
                    },
                };
            }

            #endregion
        }

        #endregion
    }
}
