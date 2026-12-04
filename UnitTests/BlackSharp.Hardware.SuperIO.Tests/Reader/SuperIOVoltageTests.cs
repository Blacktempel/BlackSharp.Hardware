// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Tests.Reader
{
    /// <summary>
    /// Verifies the behavior of super I/O voltage.
    /// </summary>
    [TestClass]
    public sealed class SuperIOVoltageTests
    {
        #region Public

        /// <summary>
        /// Verifies the GA-990XA-UD3 voltage mapping and the IT8720F standby input routing.
        /// </summary>
        /// <param name="voltageRouting">The IT8720F voltage routing register value.</param>
        /// <param name="hasStandbyVoltage">Whether the board should publish the standby rail.</param>
        [TestMethod]
        [DataRow((byte)0x01, false)]
        [DataRow((byte)0x03, true)]
        public void GigabyteGA990XAUD3MapsIT8720FVoltageInputs(byte voltageRouting, bool hasStandbyVoltage)
        {
            // Arrange
            var access    = new TestMainboardChipAccess();
            var info      = new MainboardChipInfo { Vendor = MainboardChipVendor.Ite };
            var identity  = new MainboardChipIdentity(MainboardChipVendor.Ite, MainboardChipModel.IteIT8720F, "ITE", "IT8720F");
            var chip      = new MainboardChipDevice(0, info, identity);
            var options   = new SuperIOReaderOptions { Mainboard = new MainboardIdentity("Gigabyte Technology Co., Ltd.", "GA-990XA-UD3") };
            var reader    = new SuperIOReader(access, new[] { new IteSensorProvider() }, options);

            access.SetConfigurationRegister(0x2C, voltageRouting);

            access.SetRuntimeRegister(0x20, 0x5C);
            access.SetRuntimeRegister(0x21, 0x5E);
            access.SetRuntimeRegister(0x22, 0xD0);
            access.SetRuntimeRegister(0x23, 0xB8);
            access.SetRuntimeRegister(0x24, 0xC2);
            access.SetRuntimeRegister(0x25, 0xC6);
            access.SetRuntimeRegister(0x26, 0xFF);
            access.SetRuntimeRegister(0x27, 0xBA);
            access.SetRuntimeRegister(0x28, 0x1E);

            // Act
            var readings = reader.ReadSensors(chip)
                .Where(reading => reading.SensorType == MainboardSensorType.Voltage)
                .ToArray();

            // Assert
            var expectedNames = new List<string> { "Vcore", "DIMM", "+3.3V", "+5V", "+12V", "VBAT" };

            if (hasStandbyVoltage)
            {
                expectedNames.Insert(5, "5VSB");

                AssertVoltage(readings, "ITE.VIN7", 4.99968);
            }

            CollectionAssert.AreEqual(expectedNames, readings.Select(reading => reading.Name).ToArray());

            Assert.IsTrue(readings.All(reading => reading.ProfileName == "GIGABYTE GA-990XA-UD3"));

            AssertVoltage(readings, "ITE.VIN0", 1.472);
            AssertVoltage(readings, "ITE.VIN1", 1.504);
            AssertVoltage(readings, "ITE.VIN2", 3.328);
            AssertVoltage(readings, "ITE.VIN3", 4.94592);
            AssertVoltage(readings, "ITE.VIN4", 12.302439);
            AssertVoltage(readings, "ITE.VIN8", 0.480);
        }

        /// <summary>
        /// Verifies that NCT6795D voltage inputs use the correct pin scaling.
        /// </summary>
        [TestMethod]
        public void Nct6795DVoltageInputsUseTheCorrectPinScaling()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6795D);

            access.SetRuntimeRegister(0x480, 100);
            access.SetRuntimeRegister(0x482, 100);
            access.SetRuntimeRegister(0x483, 100);
            access.SetRuntimeRegister(0x487, 100);
            access.SetRuntimeRegister(0x488, 100);
            access.SetRuntimeRegister(0x489, 100);
            access.SetRuntimeRegister(0x48A, 100);
            access.SetRuntimeRegister(0x48B, 100);

            // Act
            var readings = new NuvotonNct6795DSensorProvider().ReadSensors(access, chip);

            // Assert
            AssertVoltage(readings, "NCT6795D.VIN0" , 0.8);
            AssertVoltage(readings, "NCT6795D.VIN2" , 1.6);
            AssertVoltage(readings, "NCT6795D.VIN3" , 1.6);
            AssertVoltage(readings, "NCT6795D.VIN7" , 1.6);
            AssertVoltage(readings, "NCT6795D.VIN8" , 1.6);
            AssertVoltage(readings, "NCT6795D.VIN9" , 0.8);
            AssertVoltage(readings, "NCT6795D.VIN10", 0.8);
            AssertVoltage(readings, "NCT6795D.VIN11", 0.8);
        }

        /// <summary>
        /// Verifies that NCT6797D exposes reference CPU tsi temperature channel.
        /// </summary>
        [TestMethod]
        public void Nct6797DExposesReferenceCpuTsiTemperatureChannel()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6797D);

            access.SetRuntimeRegister(0x409, 42);

            var readings = new NuvotonNct6795DSensorProvider().ReadSensors(access, chip);

            // Act and assert
            AssertTemperature(readings, "NCT6795D.TEMP11", 0x409, 42.0);

            // Assert
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6795D.TEMP12"));
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6795D.TEMP13"));
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6795D.TEMP14"));
        }

        /// <summary>
        /// Verifies that NCT6701D exposes reference CPU peci temperature channel.
        /// </summary>
        [TestMethod]
        public void Nct6701DExposesReferenceCpuPeciTemperatureChannel()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6701D);

            access.SetRuntimeRegister(0x720, 43);

            // Act
            var readings = new NuvotonNct6795DSensorProvider().ReadSensors(access, chip);

            // Assert
            AssertTemperature(readings, "NCT6795D.TEMP7", 0x720, 43.0);
        }

        /// <summary>
        /// Verifies that NCT6687D voltage uses packed twelve bit value.
        /// </summary>
        [TestMethod]
        public void Nct6687DVoltageUsesPackedTwelveBitValue()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687D);

            access.SetRuntimeRegister(0x120, 0x12);
            access.SetRuntimeRegister(0x121, 0x30);

            // Act
            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Assert
            AssertVoltage(readings, "NCT6687D.VIN0", 0.291);
        }

        /// <summary>
        /// Verifies that NCT6687D voltage indices use the hardware register order.
        /// </summary>
        [TestMethod]
        public void Nct6687DVoltageIndicesUseTheHardwareRegisterOrder()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687DR);

            access.SetRuntimeRegister(0x13A, 0x12);
            access.SetRuntimeRegister(0x13B, 0x30);
            access.SetRuntimeRegister(0x13E, 0x23);
            access.SetRuntimeRegister(0x13F, 0x40);
            access.SetRuntimeRegister(0x136, 0x34);
            access.SetRuntimeRegister(0x137, 0x50);
            access.SetRuntimeRegister(0x138, 0x45);
            access.SetRuntimeRegister(0x139, 0x60);
            access.SetRuntimeRegister(0x13C, 0x56);
            access.SetRuntimeRegister(0x13D, 0x70);
            access.SetRuntimeRegister(0x132, 0x67);
            access.SetRuntimeRegister(0x133, 0x80);
            access.SetRuntimeRegister(0x134, 0x78);
            access.SetRuntimeRegister(0x135, 0x90);

            // Act
            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Assert
            AssertVoltage(readings, "NCT6687D.VIN9" , 0.291);
            AssertVoltage(readings, "NCT6687D.VIN10", 0.564);
            AssertVoltage(readings, "NCT6687D.VIN11", 0.837);
            AssertVoltage(readings, "NCT6687D.VIN12", 1.11 );
            AssertVoltage(readings, "NCT6687D.VIN13", 1.383);
            Assert.IsFalse(readings.Any(reading => reading.Register == 0x132));
            Assert.IsFalse(readings.Any(reading => reading.Register == 0x134));
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6687D.VIN14"));
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6687D.VIN15"));
        }

        /// <summary>
        /// Verifies that NCT6687D high fan channels use direct reference registers.
        /// </summary>
        [TestMethod]
        public void Nct6687DHighFanChannelsUseDirectReferenceRegisters()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687D);

            access.SetRuntimeRegister(0x154, 0x04);
            access.SetRuntimeRegister(0x155, 0xD2);
            access.SetRuntimeRegister(0x15E, 0x10);
            access.SetRuntimeRegister(0x15F, 0xE1);
            access.SetRuntimeRegister(0x852, 0x01);
            access.SetRuntimeRegister(0x853, 0x00);

            // Act
            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Assert
            AssertFan(readings, "NCT6687D.FAN11", 0x154, 1234.0);
            AssertFan(readings, "NCT6687D.FAN16", 0x15E, 4321.0);
        }

        /// <summary>
        /// Verifies the packed SYS_FAN7 counter on both MSI MEG Z790 GODLIKE models.
        /// Checks the mapped sensor name.
        /// </summary>
        /// <param name="productName">The mainboard product name reported by SMBIOS.</param>
        [TestMethod]
        [DataRow("MEG Z790 GODLIKE (MS-7D85)")]
        [DataRow("MEG Z790 GODLIKE MAX (MS-7D85)")]
        public void MsiMegZ790GodlikeMapsPackedSystemFan7(string productName)
        {
            // Arrange
            var access = new TestMainboardChipAccess();
            var chip   = CreateChip(MainboardChipModel.NuvotonNCT6687D);
            var reader = new SuperIOReader(access, new SuperIOReaderOptions
            {
                Mainboard = new MainboardIdentity("Micro-Star International Co., Ltd.", productName),
            });

            // Set a period count of 900. The upper three bits of the low byte are outside the count.
            access.SetRuntimeRegister(0x852, 0x1C);
            access.SetRuntimeRegister(0x853, 0xE4);

            // Act
            var readings = reader.ReadSensors(chip);

            // Assert
            AssertFan(readings, "NCT6687D.FAN17", 0x852, 1500.0);
            Assert.AreEqual("System 7", readings.Single(reading => reading.SensorID == "NCT6687D.FAN17").Name);
        }

        /// <summary>
        /// Verifies that stopped, saturated, or out-of-range SYS_FAN7 counters are unavailable.
        /// </summary>
        /// <param name="high">The simulated byte at register 0x852.</param>
        /// <param name="low">The simulated byte at register 0x853.</param>
        [TestMethod]
        [DataRow((byte)0xFF, (byte)0xF8)]
        [DataRow((byte)0xFF, (byte)0x1F)]
        [DataRow((byte)0x00, (byte)0x14)]
        public void MsiMegZ790GodlikeMaxOmitsUnavailableSystemFan7(byte high, byte low)
        {
            // Arrange
            var access = new TestMainboardChipAccess();
            var chip   = CreateChip(MainboardChipModel.NuvotonNCT6687D);
            var reader = new SuperIOReader(access, new SuperIOReaderOptions
            {
                Mainboard = new MainboardIdentity("Micro-Star International Co., Ltd.", "MEG Z790 GODLIKE MAX (MS-7D85)"),
            });

            access.SetRuntimeRegister(0x852, high);
            access.SetRuntimeRegister(0x853, low );

            // Act
            var readings = reader.ReadSensors(chip);

            // Assert
            Assert.IsTrue(access.WasRuntimeRegisterRead(0x852));
            Assert.IsTrue(access.WasRuntimeRegisterRead(0x853));
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6687D.FAN17"));
        }

        /// <summary>
        /// Verifies that a different MSI model with the same board ID skips the GODLIKE tachometer.
        /// </summary>
        [TestMethod]
        public void OtherMsiModelSharingBoardIDSkipsGodlikeSystemFan7Registers()
        {
            // Arrange
            var access = new TestMainboardChipAccess();
            var chip   = CreateChip(MainboardChipModel.NuvotonNCT6687D);
            var reader = new SuperIOReader(access, new SuperIOReaderOptions
            {
                Mainboard = new MainboardIdentity("Micro-Star International Co., Ltd.", "MPG Z790 EDGE TI MAX WIFI (MS-7D85)"),
            });

            access.SetRuntimeRegister(0x852, 0x1C);
            access.SetRuntimeRegister(0x853, 0xE4);

            // Act
            var readings = reader.ReadSensors(chip);

            // Assert
            Assert.IsFalse(access.WasRuntimeRegisterRead(0x852));
            Assert.IsFalse(access.WasRuntimeRegisterRead(0x853));
            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6687D.FAN17"));
        }

        /// <summary>
        /// Verifies that NCT6687DR high fan channels keep MSI reverse direct layout.
        /// </summary>
        [TestMethod]
        public void Nct6687DRHighFanChannelsKeepMsiReverseDirectLayout()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687DR);

            access.SetRuntimeRegister(0x15E, 0x04);
            access.SetRuntimeRegister(0x15F, 0xD2);
            access.SetRuntimeRegister(0x154, 0x10);
            access.SetRuntimeRegister(0x155, 0xE1);

            // Act
            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Assert
            AssertFan(readings, "NCT6687D.FAN11", 0x15E, 1234.0);
            AssertFan(readings, "NCT6687D.FAN16", 0x154, 4321.0);
        }

        /// <summary>
        /// Verifies that NCT6687DR exposes only its seven temperature channels.
        /// </summary>
        [TestMethod]
        public void Nct6687DRExposesOnlyItsSevenTemperatureChannels()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687DR);

            // Act
            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Assert
            Assert.AreEqual(7, readings.Count(reading => reading.SensorType == MainboardSensorType.Temperature));

            Assert.IsTrue(readings.Any(reading => reading.SensorID == "NCT6687D.TEMP7"));

            Assert.IsFalse(readings.Any(reading => reading.SensorID == "NCT6687D.TEMP8"));
        }

        /// <summary>
        /// Verifies that NCT6687D zero temperature raw value is unavailable.
        /// </summary>
        [TestMethod]
        public void Nct6687DZeroTemperatureRawValueIsUnavailable()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687DR);

            // Act
            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Assert
            Assert.IsFalse(readings.Single(reading => reading.SensorID == "NCT6687D.TEMP1").Value.HasValue);
        }

        /// <summary>
        /// Verifies that super I/O reader hides unavailable NCT6687DR sensors of every type.
        /// </summary>
        [TestMethod]
        public void SuperIOReaderHidesUnavailableNct6687DRSensorsOfEveryType()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687DR);

            var options = new SuperIOReaderOptions
            {
                Mainboard     = new MainboardIdentity("Test", "Test"),
                BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
            };

            var reader = new SuperIOReader(access, new ISuperIOSensorProvider[] { new NuvotonNct6687DSensorProvider() }, options);

            // Act
            var readings = reader.ReadSensors(chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that NCT6687D temperature uses half degree resolution.
        /// </summary>
        [TestMethod]
        public void Nct6687DTemperatureUsesHalfDegreeResolution()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6687DR);

            access.SetRuntimeRegister(0x100, 42  );
            access.SetRuntimeRegister(0x101, 0x80);

            var readings = new NuvotonNct6687DSensorProvider().ReadSensors(access, chip);

            // Act
            var temperature = readings.Single(reading => reading.SensorID == "NCT6687D.TEMP1");

            // Assert
            Assert.AreEqual(42.5, temperature.Value.Value, 0.000001);
        }

        /// <summary>
        /// Verifies that zero voltage raw values are unavailable.
        /// </summary>
        [TestMethod]
        public void ZeroVoltageRawValuesAreUnavailable()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var nct6795DReadings = new NuvotonNct6795DSensorProvider().ReadSensors(access, CreateChip(MainboardChipModel.NuvotonNCT6795D));

            // Act
            var nct6687DReadings = new NuvotonNct6687DSensorProvider().ReadSensors(access, CreateChip(MainboardChipModel.NuvotonNCT6687D));

            // Assert
            Assert.IsFalse(nct6795DReadings.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.HasValue);
            Assert.IsFalse(nct6687DReadings.Single(reading => reading.SensorID == "NCT6687D.VIN0").Value.HasValue);
        }

        /// <summary>
        /// Verifies that super I/O reader hides unavailable sensor readings.
        /// </summary>
        [TestMethod]
        public void SuperIOReaderHidesUnavailableSensorReadings()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            var chip = CreateChip(MainboardChipModel.NuvotonNCT6795D);

            var options = new SuperIOReaderOptions
            {
                Mainboard     = new MainboardIdentity("Test", "Test"),
                BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
            };

            var reader = new SuperIOReader(access, new ISuperIOSensorProvider[] { new TestSensorProvider() }, options);

            // Act
            var readings = reader.ReadSensors(chip);

            // Assert
            Assert.AreEqual(4, readings.Count);

            Assert.IsTrue(readings.Any(reading => reading.SensorID == "TEST.VOLTAGE.VALID"));
            Assert.IsTrue(readings.Any(reading => reading.SensorID == "TEST.TEMPERATURE.VALID"));
            Assert.IsTrue(readings.Any(reading => reading.SensorID == "TEST.FAN.VALID"));
            Assert.IsTrue(readings.Any(reading => reading.SensorID == "TEST.FLOW.VALID"));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create chip.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>A new chip instance.</returns>
        private static MainboardChipDevice CreateChip(MainboardChipModel model)
        {
            var info = new MainboardChipInfo
            {
                Vendor = MainboardChipVendor.NuvotonWinbond,
            };

            var identity = new MainboardChipIdentity(MainboardChipVendor.NuvotonWinbond, model, "Nuvoton/Winbond", model.ToString());

            return new MainboardChipDevice(0, info, identity);
        }

        /// <summary>
        /// Asserts voltage.
        /// </summary>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertVoltage(IReadOnlyList<MainboardSensorReading> readings, string sensorID, double expected)
        {
            var reading = readings.Single(item => item.SensorID == sensorID);

            Assert.IsTrue(reading.Value.HasValue, $"Sensor '{sensorID}' returned no value.");

            Assert.AreEqual(expected, reading.Value.Value, 0.000001, $"Sensor '{sensorID}' returned an unexpected voltage.");
        }

        /// <summary>
        /// Asserts fan.
        /// </summary>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="expectedRegister">The expected register used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertFan(
            IReadOnlyList<MainboardSensorReading> readings,
            string sensorID,
            ushort expectedRegister,
            double expected)
        {
            var reading = readings.Single(item => item.SensorID == sensorID);

            Assert.AreEqual(expectedRegister, reading.Register, $"Sensor '{sensorID}' used an unexpected register.");

            Assert.IsTrue(reading.Value.HasValue, $"Sensor '{sensorID}' returned no value.");

            Assert.AreEqual(expected, reading.Value.Value, 0.000001, $"Sensor '{sensorID}' returned an unexpected fan speed.");
        }

        /// <summary>
        /// Asserts temperature.
        /// </summary>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="expectedRegister">The expected register used by the operation.</param>
        /// <param name="expected">The expected used by the operation.</param>
        private static void AssertTemperature(
            IReadOnlyList<MainboardSensorReading> readings,
            string sensorID,
            ushort expectedRegister,
            double expected)
        {
            var reading = readings.Single(item => item.SensorID == sensorID);

            Assert.AreEqual(expectedRegister, reading.Register, $"Sensor '{sensorID}' used an unexpected register.");

            Assert.IsTrue(reading.Value.HasValue, $"Sensor '{sensorID}' returned no value.");

            Assert.AreEqual(expected, reading.Value.Value, 0.000001, $"Sensor '{sensorID}' returned an unexpected temperature.");
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides test sensor services to the hardware monitoring pipeline.
        /// </summary>
        sealed class TestSensorProvider : ISuperIOSensorProvider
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
                return new[]
                {
                    CreateReading(chip, MainboardSensorType.Voltage    , "TEST.VOLTAGE.VALID"    , 1.0                    ),
                    CreateReading(chip, MainboardSensorType.Voltage    , "TEST.VOLTAGE.NULL"     , null                   ),
                    CreateReading(chip, MainboardSensorType.Temperature, "TEST.TEMPERATURE.VALID", 25.0                   ),
                    CreateReading(chip, MainboardSensorType.Temperature, "TEST.TEMPERATURE.NAN"  , double.NaN             ),
                    CreateReading(chip, MainboardSensorType.Fan        , "TEST.FAN.VALID"        , 1000.0                 ),
                    CreateReading(chip, MainboardSensorType.Fan        , "TEST.FAN.INFINITY"     , double.PositiveInfinity),
                    CreateReading(chip, MainboardSensorType.Flow       , "TEST.FLOW.VALID"       , 1.0                    ),
                    CreateReading(chip, MainboardSensorType.Flow       , "TEST.FLOW.NULL"        , null                   ),
                };
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that create reading.
            /// </summary>
            /// <param name="chip">The detected hardware chip model.</param>
            /// <param name="sensorType">The sensor type used by the operation.</param>
            /// <param name="sensorID">The sensor identifier.</param>
            /// <param name="value">The value to use for create reading.</param>
            /// <returns>A new reading instance.</returns>
            private static MainboardSensorReading CreateReading(
                MainboardChipDevice chip,
                MainboardSensorType sensorType,
                string sensorID,
                double? value)
            {
                return new MainboardSensorReading
                {
                    ChipIndex  = chip.Index,
                    Vendor     = chip.Identity.Vendor,
                    Chip       = chip.Identity.Chip,
                    VendorName = chip.Identity.VendorName,
                    ChipName   = chip.Identity.ChipName,
                    SensorType = sensorType,
                    SensorID   = sensorID,
                    Name       = sensorID,
                    Value      = value,
                    Unit       = string.Empty,
                };
            }

            #endregion
        }

        /// <summary>
        /// Provides the test mainboard chip access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestMainboardChipAccess : IMainboardChipAccess
        {
            #region Fields

            /// <summary>
            /// Stores the known runtime registers entries used by this component.
            /// </summary>
            readonly Dictionary<ushort, byte> _RuntimeRegisters = new();

            /// <summary>
            /// Stores the emulated configuration bytes by register address.
            /// </summary>
            private readonly Dictionary<byte, byte> _configurationRegisters = new();

            /// <summary>
            /// Stores the addresses of the runtime registers requested by the reader.
            /// </summary>
            private readonly HashSet<ushort> _runtimeRegisterReads = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = Array.Empty<MainboardChipDevice>();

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

                if (space == MainboardChipRegisterSpace.Configuration)
                {
                    return _configurationRegisters.TryGetValue(registerIndex, out value);
                }

                if (space != MainboardChipRegisterSpace.Runtime)
                {
                    value = 0;
                    return true;
                }

                var register = (ushort)((bank << 8) | registerIndex);

                _runtimeRegisterReads.Add(register);

                value = _RuntimeRegisters.TryGetValue(register, out var registerValue) ? registerValue : (byte)0;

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

                if (space == MainboardChipRegisterSpace.Runtime)
                {
                    var register = (ushort)((bank << 8) | registerIndex);

                    _RuntimeRegisters[register] = value;
                }

                return true;
            }

            /// <summary>
            /// Sets the byte returned by a read of the specified configuration register.
            /// </summary>
            /// <param name="register">The configuration register address.</param>
            /// <param name="value">The emulated register byte.</param>
            public void SetConfigurationRegister(byte register, byte value)
            {
                _configurationRegisters[register] = value;
            }

            /// <summary>
            /// Verifies that set runtime register.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="value">The value to use for set runtime register.</param>
            public void SetRuntimeRegister(ushort register, byte value)
            {
                _RuntimeRegisters[register] = value;
            }

            /// <summary>
            /// Checks whether the reader requested the specified runtime register.
            /// </summary>
            /// <param name="register">The runtime register address.</param>
            /// <returns><see langword="true"/> if the register was read; otherwise, <see langword="false"/>.</returns>
            public bool WasRuntimeRegisterRead(ushort register)
            {
                return _runtimeRegisterReads.Contains(register);
            }

            #endregion
        }

        #endregion
    }
}
