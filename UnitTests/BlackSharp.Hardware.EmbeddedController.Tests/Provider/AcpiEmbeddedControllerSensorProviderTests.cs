// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of ACPI embedded controller sensor provider.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed partial class AcpiEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that read sensors uses SMI profile for alienware.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesSmiProfileForAlienware()
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);
            var smiAccess = new TestSmiCallAccess();

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Alienware", "Alienware m18 R2"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            var powerReading       = readings.Single(reading => reading.SensorType == MainboardSensorType.Power);
            var fanReading         = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);
            var temperatureReading = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual(3                                        , readings.Count                    );
            Assert.AreEqual("Dell/Alienware ACPI EC SMI sensor table", readings[0].ProfileName           );
            Assert.AreEqual("AC Adapter Rating"                      , powerReading.Name                 );
            Assert.AreEqual(570.0                                    , powerReading.Value                );
            Assert.AreEqual("W"                                      , powerReading.Unit                 );
            Assert.AreEqual(SensorType.Power                         , ((ISensor)powerReading).SensorType);
            Assert.AreEqual(1200.0                                   , fanReading.Value                  );
            Assert.AreEqual("CPU"                                    , temperatureReading.Name           );
            Assert.AreEqual(65.0                                     , temperatureReading.Value          );
            Assert.AreEqual(0xF0EC0101u                              , options.ProfileIDs[chip.Index]    );

            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x00A3);
            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x03A3);
            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x11A3);
        }

        /// <summary>
        /// Verifies that read sensors reads ac adapter rating with expected SMI argument.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ReadsAcAdapterRatingWithExpectedSmiArgument()
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);
            var smiAccess = new TestSmiCallAccess();

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Alienware", "Alienware Area-51m R2"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            var reading = readings.Single(sensor => sensor.SensorID == "ACPI.EC.SMI.AC_ADAPTER_RATING");

            Assert.AreEqual(MainboardSensorType.Power, reading.SensorType               );
            Assert.AreEqual("AC Adapter Rating"      , reading.Name                     );
            Assert.AreEqual(570u                     , reading.RawValue                 );
            Assert.AreEqual(570.0                    , reading.Value                    );
            Assert.AreEqual("W"                      , reading.Unit                     );
            Assert.AreEqual((ushort)0x0300           , smiAccess.AcAdapterRatingArgument);

            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x24A3);
        }

        /// <summary>
        /// Verifies that read sensors does not publish invalid ac adapter rating.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishInvalidAcAdapterRating()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip();
            var access = new TestMainboardChipAccess(chip);

            var smiAccess = new TestSmiCallAccess
            {
                AcAdapterRatingResult = ushort.MaxValue,
            };

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Alienware", "Alienware Area-51m R2"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            Assert.IsFalse(readings.Any(reading => reading.SensorType == MainboardSensorType.Power));
        }

        /// <summary>
        /// Verifies that read sensors does not probe SMI profile for unsupported mainboard.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotProbeSmiProfileForUnsupportedMainboard()
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);
            var smiAccess = new TestSmiCallAccess();

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Other Vendor", "Other Product"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            Assert.AreEqual(0, readings.Count           );
            Assert.AreEqual(0, smiAccess.Commands.Length);
            Assert.AreEqual(0, options.ProfileIDs.Count );
        }

        /// <summary>
        /// Verifies that read sensors publishes available stopped fan immediately.
        /// </summary>
        [TestMethod]
        public void ReadSensors_PublishesAvailableStoppedFanImmediately()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip();
            var access = new TestMainboardChipAccess(chip);

            var smiAccess = new TestSmiCallAccess
            {
                FanRpmResult = 0,
            };

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Alienware", "Alienware Area-51m R2"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            var fanReading = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);

            Assert.AreEqual("CPU", fanReading.Name    );
            Assert.AreEqual(0u   , fanReading.RawValue);
            Assert.AreEqual(0.0  , fanReading.Value   );
            Assert.AreEqual("RPM", fanReading.Unit    );

            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x00A3);
            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x03A3);
            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x02A3);
        }

        /// <summary>
        /// Verifies that read sensors does not publish unavailable fan.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishUnavailableFan()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip();
            var access = new TestMainboardChipAccess(chip);

            var smiAccess = new TestSmiCallAccess
            {
                IsFanAvailable = false,
            };

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Alienware", "Alienware Area-51m R2"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            Assert.IsFalse(readings.Any(reading => reading.SensorType == MainboardSensorType.Fan));

            CollectionAssert.Contains(smiAccess.Commands, (ushort)0x00A3);

            CollectionAssert.DoesNotContain(smiAccess.Commands, (ushort)0x02A3);
        }

        /// <summary>
        /// Verifies that reads reuse fan availability and type. Queries the active preset for each sample.
        /// </summary>
        [TestMethod]
        public void ReadSensors_CachesFanAvailabilityAndType()
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);
            var smiAccess = new TestSmiCallAccess();

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Alienware", "Alienware Area-51m R2"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            provider.ReadSensors(access, options.Mainboard, chip, options);
            provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            Assert.AreEqual(10, smiAccess.CountCommand(0x00A3));
            Assert.AreEqual( 1, smiAccess.CountCommand(0x03A3));
            Assert.AreEqual( 2, smiAccess.CountCommand(0x02A3));
        }

        /// <summary>
        /// Verifies that Dell SMI fan readings use the active preset and cache the values by preset.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ReportsNominalSpeedAndRawToleranceForActivePreset()
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);

            var smiAccess = new TestSmiCallAccess
            {
                FanIndex                = 2,
                FanPreset               = 1,
                FanNominalSpeedResult   = 1400,
                FanSpeedToleranceResult = 0x120F,
            };

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Dell Inc.", "Precision WorkStation 490"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var firstReadings = provider.ReadSensors(access, options.Mainboard, chip, options);

            smiAccess.FanNominalSpeedResult = 2800;
            var cachedReadings = provider.ReadSensors(access, options.Mainboard, chip, options);

            smiAccess.FanPreset = 2;
            var otherPresetReadings = provider.ReadSensors(access, options.Mainboard, chip, options);

            smiAccess.FanPreset = 3;
            var ambiguousPresetReadings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            var nominalSpeed = firstReadings.Single(reading => reading.Register == 0x04A3);
            var tolerance    = firstReadings.Single(reading => reading.Register == 0x05A3);

            Assert.AreEqual("ACPI.EC.FAN3.NOMINAL_SPEED"  , nominalSpeed.SensorID);
            Assert.AreEqual(MainboardSensorType.Fan       , nominalSpeed.SensorType);
            Assert.AreEqual(1400.0                        , nominalSpeed.Value);
            Assert.AreEqual("RPM"                         , nominalSpeed.Unit);
            Assert.AreEqual("ACPI.EC.FAN3.SPEED_TOLERANCE", tolerance.SensorID);
            Assert.AreEqual(MainboardSensorType.Other     , tolerance.SensorType);
            Assert.AreEqual(15.0                          , tolerance.Value);
            Assert.AreEqual(string.Empty                  , tolerance.Unit);
            Assert.AreEqual(1400.0, cachedReadings.Single(reading => reading.SensorID == nominalSpeed.SensorID).Value);
            Assert.AreEqual(2800.0, otherPresetReadings.Single(reading => reading.SensorID == nominalSpeed.SensorID).Value);

            Assert.IsFalse(ambiguousPresetReadings.Any(reading => reading.Register == 0x04A3 || reading.Register == 0x05A3));

            Assert.AreEqual(2, smiAccess.CountCommand(0x04A3));
            Assert.AreEqual(2, smiAccess.CountCommand(0x05A3));
        }

        /// <summary>
        /// Verifies that an invalid Dell nominal speed does not suppress a valid zero tolerance or measured speed.
        /// </summary>
        [TestMethod]
        public void ReadSensors_OmitsRejectedFanPresetValueIndependently()
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);

            var smiAccess = new TestSmiCallAccess
            {
                FanNominalSpeedResult   = ushort.MaxValue,
                FanSpeedToleranceResult = 0,
            };

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Dell Inc.", "Precision WorkStation 490"),
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            Assert.IsFalse(readings.Any(reading => reading.Register == 0x04A3));

            Assert.AreEqual(0.0   , readings.Single(reading => reading.Register == 0x05A3).Value);
            Assert.AreEqual(1200.0, readings.Single(reading => reading.Register == 0x02A3).Value);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Compal notebook temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesCompalNotebookTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0201);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0xB0, 0 );
            access.SetRegister(0xB1, 31);
            access.SetRegister(0xB4, 34);
            access.SetRegister(0xB6, 36);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "IBL80"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(4                                     , temperatures.Length        );
            Assert.AreEqual("Compal notebook ACPI EC sensor table", temperatures[0].ProfileName);

            CollectionAssert.AreEqual(
                new[] { "CPU", "CPU Local", "GPU", "Northbridge" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 0.0, 31.0, 34.0, 36.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Compal notebook product specific visibility.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesCompalNotebookProductSpecificVisibility()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0201);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0xB0, 30);
            access.SetRegister(0xB1, 31);
            access.SetRegister(0xB2, 32);
            access.SetRegister(0xB3, 33);
            access.SetRegister(0xB4, 34);
            access.SetRegister(0xB5, 35);
            access.SetRegister(0xB6, 36);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "PAP00"), chip);

            // Assert
            Assert.IsFalse(readings.Any(reading => reading.SensorType == MainboardSensorType.Temperature));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Compal notebook indexed fan table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesCompalNotebookIndexedFanTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0201);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x46, 15);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "PAR10"), chip);

            // Assert
            var fans = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan).ToArray();

            Assert.AreEqual(3                                     , fans.Length        );
            Assert.AreEqual("Compal notebook ACPI EC sensor table", fans[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "GPU1", "GPU2" },
                fans.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 15u, 15u, 15u },
                fans.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1500.0, 1500.0, 1500.0 },
                fans.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Compal/Lenovo notebook temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesCompalLenovoNotebookTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0301);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x78, 31);
            access.SetRegister(0x79, 32);
            access.SetRegister(0x7A, 33);
            access.SetRegister(0x7B, 34);
            access.SetRegister(0x7C, 35);
            access.SetRegister(0x7D, 36);
            access.SetRegister(0x7E, 37);
            access.SetRegister(0x7F, 38);
            access.SetRegister(0xC0, 39);
            access.SetRegister(0xC1, 40);
            access.SetRegister(0xC2, 41);
            access.SetRegister(0xC3, 42);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(12                                           , temperatures.Length        );
            Assert.AreEqual("Compal/Lenovo notebook ACPI EC sensor table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[]
                {
                    "CPU", "APS", "PCMCIA", "GPU", "Battery", "Temp6",
                    "Battery2", "Temp8", "Northbridge", "MiniPCI", "PSU", "Temp12",
                },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 31.0, 32.0, 33.0, 34.0, 35.0, 36.0, 37.0, 38.0, 39.0, 40.0, 41.0, 42.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that the Compal/Lenovo notebook profile names its fan CPU Fan.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesCompalLenovoNotebookCpuFanName()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0301);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x84, 0x34);
            access.SetRegister(0x85, 0x12);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "Reference Board"), chip);

            // Assert
            var fan = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);

            Assert.AreEqual("Compal/Lenovo notebook ACPI EC sensor table", fan.ProfileName);
            Assert.AreEqual("CPU"                                        , fan.Name       );
            Assert.AreEqual(0x1234u                                      , fan.RawValue   );
            Assert.AreEqual(4660.0                                       , fan.Value      );
        }

        /// <summary>
        /// Verifies that the Compal/Lenovo notebook profile publishes only CPU temperatures on Lenovo systems.
        /// </summary>
        [TestMethod]
        public void ReadSensors_LimitsCompalLenovoNotebookTemperaturesToCpuOnLenovo()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0301);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x78, 31);
            access.SetRegister(0x79, 32);
            access.SetRegister(0x7A, 33);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("LENOVO", "ThinkPad"), chip);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual("CPU", temperature.Name );
            Assert.AreEqual(31.0 , temperature.Value);
        }

        /// <summary>
        /// Verifies that ReadSensors rejects invalid Compal/Lenovo notebook temperature raw values.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RejectsInvalidCompalLenovoNotebookTemperatureRawValues()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0301);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x78, 0   );
            access.SetRegister(0x79, 0x80);
            access.SetRegister(0x7A, 0x7F);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "Reference Board"), chip);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual("PCMCIA", temperature.Name    );
            Assert.AreEqual(0x7Fu   , temperature.RawValue);
            Assert.AreEqual(127.0   , temperature.Value   );
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS P7P55D temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusP7P55DTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0501);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x55, 42  );
            access.SetRegister(0x56, 0x80);
            access.SetRegister(0x57, 35  );

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(2                                 , temperatures.Length        );
            Assert.AreEqual("ASUS P7P55D ACPI EC sensor table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "Motherboard" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 42.5, 35.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS P7P55D voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusP7P55DVoltageTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0501);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x64, 125 );
            access.SetRegister(0x65, 200 );
            access.SetRegister(0x66, 210 );
            access.SetRegister(0x67, 220 );
            access.SetRegister(0x39, 0x01);
            access.SetRegister(0x3A, 0x10);
            access.SetRegister(0x3B, 0x02);
            access.SetRegister(0x3C, 0x20);
            access.SetRegister(0x3D, 0x03);
            access.SetRegister(0x3E, 0x30);
            access.SetRegister(0x41, 0x00);
            access.SetRegister(0x42, 0x40);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "Reference Board"), chip);

            // Assert
            var voltages = readings.Where(reading => reading.SensorType == MainboardSensorType.Voltage).ToArray();

            Assert.AreEqual(8                                 , voltages.Length        );
            Assert.AreEqual("ASUS P7P55D ACPI EC sensor table", voltages[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "Vcore", "+3.3V", "+5V", "+12V", "PCH Core", "IMC", "CPU PLL", "DIMM" },
                voltages.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 125u, 200u, 210u, 220u, 33u, 66u, 99u, 128u },
                voltages.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1.0, 3.2, 5.04, 12.32, 33 / 160.0, 66 / 160.0, 99 / 160.0, 128 / 160.0 },
                voltages.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors publishes full range ASUS P7P55D direct word fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_PublishesFullRangeAsusP7P55DDirectWordFans()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0501);
            var access = new TestMainboardChipAccess(chip);

            SetBigEndianWord(access, 0x5A, 0x0000);
            SetBigEndianWord(access, 0x5C, 0xFFFF);
            SetBigEndianWord(access, 0x5E, 0x4E21);
            SetBigEndianWord(access, 0x60, 0x7530);
            SetBigEndianWord(access, 0x62, 0x9C40);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Compal", "Reference Board"), chip);

            // Assert
            var fans = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan).ToArray();

            Assert.AreEqual(5                                 , fans.Length        );
            Assert.AreEqual("ASUS P7P55D ACPI EC sensor table", fans[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "Chassis1", "CPU", "Power", "Chassis2", "Chassis3" },
                fans.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 0x0000u, 0xFFFFu, 0x4E21u, 0x7530u, 0x9C40u },
                fans.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 0.0, 65535.0, 20001.0, 30000.0, 40000.0 },
                fans.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies sensor publication for recognized Clevo ODM notebook models.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishClevoOdmNotebookSensorsWithoutKnownModel()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0401);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0xD0, 0x12);
            access.SetRegister(0xD1, 0x34);
            access.SetRegister(0xD2, 0x56);
            access.SetRegister(0xD3, 0x78);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Reference", "Unknown Board"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that dynamic profiles require a matching model and external transport.
        /// </summary>
        /// <param name="rawChipID">The raw chip ID used by the operation.</param>
        [TestMethod]
        [DataRow(0xF0EC0975u)]
        [DataRow(0xF0EC0A00u)]
        [DataRow(0xF0EC0C01u)]
        public void ReadSensors_DoesNotPublishDynamicProfilesWithoutRequiredModelOrTransport(uint rawChipID)
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(rawChipID);
            var access = new TestMainboardChipAccess(chip);

            SetLittleEndianWord(access, 0x13, 0x1234);
            SetLittleEndianWord(access, 0x15, 0x5678);
            SetLittleEndianWord(access, 0x30, 0x2345);
            SetLittleEndianWord(access, 0x84, 0x3456);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = new TestAcpiEcExternalAccess(),
                SmiAccess      = new TestSmiCallAccess(),
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Reference", "Unknown Board"), chip, options);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS B850-E VRM temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusB850EVrmTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 61);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(
                access,
                new MainboardIdentity("ASUSTeK COMPUTER INC.", "ROG STRIX B850-E GAMING WIFI"),
                chip);

            // Assert
            var temperature = readings.Single();

            Assert.AreEqual("ASUS WMI ACPI EC platform sensor table", temperature.ProfileName);
            Assert.AreEqual(MainboardSensorType.Temperature         , temperature.SensorType );
            Assert.AreEqual("VRM"                                   , temperature.Name       );
            Assert.AreEqual(61u                                     , temperature.RawValue   );
            Assert.AreEqual(61.0                                    , temperature.Value      );
            Assert.AreEqual("°C"                                    , temperature.Unit       );
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS Z890 Extreme paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusZ890ExtremePagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 61);
            access.SetRegister(0x0C, 31);
            access.SetRegister(0x03, 32);
            access.SetRegister(0x04, 33);
            access.SetRegister(0x02, 34);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z890 EXTREME"), chip);

            // Assert
            Assert.AreEqual(5, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "T_Sensor", "DIMM.2 Sensor 1", "DIMM.2 Sensor 2", "WB" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 61u, 31u, 32u, 33u, 34u },
                readings.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 61.0, 31.0, 32.0, 33.0, 34.0 },
                readings.Select(reading => reading.Value).ToArray());
            Assert.AreEqual(4, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(4, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that paged ASUS temperatures are skipped when the EC lock is unavailable.
        /// </summary>
        [TestMethod]
        public void ReadSensors_AsusZ890ExtremeSkipsPagedTemperaturesWhenECLockIsUnavailable()
        {
            // Arrange
            var chip     = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access   = new TestMainboardChipAccess(chip);
            var locks    = new TestEmbeddedControllerAccessLocks { EmbeddedControllerAvailable = false };
            var provider = new AcpiEmbeddedControllerSensorProvider(locks);

            access.SetRegister(0x33, 61);
            access.SetRegister(0x0C, 31);
            access.SetRegister(0x03, 32);
            access.SetRegister(0x04, 33);
            access.SetRegister(0x02, 34);

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z890 EXTREME"), chip);

            // Assert
            Assert.AreEqual("VRM", readings.Single().Name);

            Assert.IsEmpty(access.Writes);

            Assert.AreEqual(0, locks.IsaBusAttempts);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS Z890 Apex paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusZ890ApexPagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 61);
            access.SetRegister(0x0C, 31);
            access.SetRegister(0x03, 32);
            access.SetRegister(0x04, 33);
            access.SetRegister(0x0D, 34);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z890 APEX"), chip);

            // Assert
            Assert.AreEqual(5, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "T_Sensor", "DIMM.2 Sensor 1", "DIMM.2 Sensor 2", "DIMM Thermistor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 61u, 31u, 32u, 33u, 34u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(4, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(4, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ASUS Strix Z890-E uses the paged temperature table with a single T Sensor.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusStrixZ890ESingleTSensorPagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 62);
            access.SetRegister(0x0C, 35);
            access.SetRegister(0x03, 99);
            access.SetRegister(0x04, 98);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG STRIX Z890-E GAMING WIFI"), chip);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "T_Sensor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 62u, 35u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(1, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(1, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS Strix Z890-I paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusStrixZ890IPagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 63);
            access.SetRegister(0x0C, 36);
            access.SetRegister(0x03, 99);
            access.SetRegister(0x04, 98);
            access.SetRegister(0x0D, 37);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG STRIX Z890-I GAMING WIFI"), chip);

            // Assert
            Assert.AreEqual(3, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "T_Sensor", "DIMM Thermistor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 63u, 36u, 37u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS WS Z890-ACE paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusWsZ890AcePagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 64);
            access.SetRegister(0x11, 38);
            access.SetRegister(0x0C, 39);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "WS Z890-ACE"), chip);

            // Assert
            Assert.AreEqual(3, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "Chipset", "T_Sensor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 64u, 38u, 39u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS TUF Z890 page only temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusTufZ890PageOnlyTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 65);
            access.SetRegister(0x0C, 40);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "TUF GAMING Z890-PRO WIFI"), chip);

            // Assert
            var temperature = readings.Single();

            Assert.AreEqual("T_Sensor", temperature.Name                              );
            Assert.AreEqual(40u       , temperature.RawValue                          );
            Assert.AreEqual(1         , access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(1         , access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that the ASUS WRX90 temperature table exposes both VRM sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusWrx90VrmPairTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x34, 70  );
            access.SetRegister(0x33, 71  );
            access.SetRegister(0x08, 0x80);
            access.SetRegister(0x0E, 0x80);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Pro WS WRX90E-SAGE SE"), chip);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM1", "VRM2" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 70u, 71u },
                readings.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 70.0, 71.0 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS Z690 high end temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusZ690HighEndTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x3E, 62);
            access.SetRegister(0x3A, 44);
            access.SetRegister(0x3D, 35);
            access.SetRegister(0x33, 99);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z690 EXTREME"), chip);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "T_Sensor1" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 62u, 35u },
                readings.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 62.0, 35.0 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS Prime Z690-A temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusPrimeZ690ATemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x3E, 58);
            access.SetRegister(0x3A, 44);
            access.SetRegister(0x3D, 31);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "PRIME Z690-A"), chip);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "T_Sensor1" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 58u, 31u },
                readings.Select(reading => reading.RawValue).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS B850 direct VRM temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusB850DirectVrmTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 64);
            access.SetRegister(0x3E, 99);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG STRIX B850-E GAMING WIFI"), chip);

            // Assert
            var temperature = readings.Single();

            Assert.AreEqual("VRM", temperature.Name    );
            Assert.AreEqual(64u  , temperature.RawValue);
            Assert.AreEqual(64.0 , temperature.Value   );
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS X670 paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusX670PagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 61);
            access.SetRegister(0x00, 31);
            access.SetRegister(0x01, 32);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG CROSSHAIR X670E HERO"), chip);

            // Assert
            Assert.AreEqual(3, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "Water In T Sensor", "Water Out T Sensor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 61u, 31u, 32u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS X670 Extreme paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusX670ExtremePagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 62);
            access.SetRegister(0x00, 33);
            access.SetRegister(0x01, 34);
            access.SetRegister(0x02, 35);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG CROSSHAIR X670E EXTREME"), chip);

            // Assert
            Assert.AreEqual(4, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "Water In T Sensor", "Water Out T Sensor", "WB" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 62u, 33u, 34u, 35u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(3, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(3, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS TRX50 paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusTrx50PagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x34, 70);
            access.SetRegister(0x33, 71);
            access.SetRegister(0x08, 36);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Pro WS TRX50-SAGE WIFI II"), chip);

            // Assert
            Assert.AreEqual(3, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM1", "VRM2", "T_Sensor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 70u, 71u, 36u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(1, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(1, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS WRX90 paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusWrx90PagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x34, 72);
            access.SetRegister(0x33, 73);
            access.SetRegister(0x08, 37);
            access.SetRegister(0x0E, 38);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Pro WS WRX90E-SAGE SE"), chip);

            // Assert
            Assert.AreEqual(4, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM1", "VRM2", "T_Sensor", "USB Thermistor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 72u, 73u, 37u, 38u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS X870 Apex paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusX870ApexPagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 63);
            access.SetRegister(0x0C, 39);
            access.SetRegister(0x0D, 40);
            access.SetRegister(0x07, 41);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG CROSSHAIR X870E APEX"), chip);

            // Assert
            Assert.AreEqual(4, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "DIMM.2 Sensor 1", "DIMM.2 Sensor 2", "DIMM Thermistor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 63u, 39u, 40u, 41u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(3, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(3, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS X870 Extreme paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusX870ExtremePagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 64);
            access.SetRegister(0x0C, 42);
            access.SetRegister(0x0D, 43);
            access.SetRegister(0x07, 99);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG CROSSHAIR X870E EXTREME"), chip);

            // Assert
            Assert.AreEqual(3, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "DIMM.2 Sensor 1", "DIMM.2 Sensor 2" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 64u, 42u, 43u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(2, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that ReadSensors does not use ASUS X870 Apex page table for Hero BTF variant.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotUseAsusX870ApexPageTableForHeroBtfVariant()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 65);
            access.SetRegister(0x0C, 42);
            access.SetRegister(0x0D, 43);
            access.SetRegister(0x07, 44);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG CROSSHAIR X870E HERO BTF"), chip);

            // Assert
            var temperature = readings.Single();

            Assert.AreEqual("VRM", temperature.Name    );
            Assert.AreEqual(65u  , temperature.RawValue);
            Assert.AreEqual(0    , access.Writes.Length);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS B850-I paged temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusB850IPagedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 66);
            access.SetRegister(0x07, 45);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG STRIX B850-I GAMING WIFI"), chip);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM", "DIMM Thermistor" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 66u, 45u },
                readings.Select(reading => reading.RawValue).ToArray());
            Assert.AreEqual(1, access.Writes.Count(write => write == "FF:01"));
            Assert.AreEqual(1, access.Writes.Count(write => write == "FF:00"));
        }

        /// <summary>
        /// Verifies that unsupported ASUS Prime Z690-P sensors are not published.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishAsusPrimeZ690PUnsupportedSensors()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x3E, 58);
            access.SetRegister(0x3D, 31);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "PRIME Z690-P"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies ASUS WMI sensor publication for recognized boards.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishAsusWmiSensorsWithoutKnownBoard()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 61);
            access.SetRegister(0x34, 70);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Unknown EC Board"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that invalid raw ASUS direct temperatures are not published.
        /// </summary>
        /// <param name="invalidRaw">The invalid raw used by the operation.</param>
        [TestMethod]
        [DataRow(0x80)]
        [DataRow(0xD8)]
        public void ReadSensors_DoesNotPublishAsusInvalidDirectTemperatureRaw(int invalidRaw)
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, (byte)invalidRaw);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG STRIX B850-E GAMING WIFI"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that invalid raw ASUS paged temperatures are not published.
        /// </summary>
        /// <param name="invalidRaw">The invalid raw used by the operation.</param>
        [TestMethod]
        [DataRow(0x6E)]
        [DataRow(0x70)]
        [DataRow(0x80)]
        [DataRow(0x8D)]
        [DataRow(0xD8)]
        [DataRow(0xFF)]
        public void ReadSensors_DoesNotPublishAsusInvalidPagedTemperatureRaw(int invalidRaw)
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 0x80            );
            access.SetRegister(0x0C, (byte)invalidRaw);
            access.SetRegister(0x03, 0x80            );
            access.SetRegister(0x04, 0x80            );
            access.SetRegister(0x02, 0x80            );

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z890 EXTREME"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS direct flow rate tables.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="expectedFlowCount">The expected flow count used by the operation.</param>
        [TestMethod]
        [DataRow("ROG MAXIMUS Z690 APEX", 1)]
        [DataRow("ROG MAXIMUS Z690 EXTREME", 2)]
        [DataRow("ROG MAXIMUS Z790 APEX", 1)]
        [DataRow("ROG MAXIMUS Z790 EXTREME", 2)]
        [DataRow("ROG MAXIMUS Z790 APEX ENCORE", 1)]
        [DataRow("ROG CROSSHAIR X670E HERO", 1)]
        [DataRow("ROG CROSSHAIR X670E EXTREME", 2)]
        public void ReadSensors_UsesAsusDirectFlowRateTables(string productName, int expectedFlowCount)
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            for (int registerIndex = 0; registerIndex <= 0x0D; registerIndex++)
            {
                access.SetRegister((byte)registerIndex, 0x80);
            }

            access.SetRegister(0x33, 0x80);
            access.SetRegister(0x34, 0x80);
            access.SetRegister(0x3D, 0x80);
            access.SetRegister(0x3E, 0x80);

            SetBigEndianWord(access, 0xBC, 0x0100);
            SetBigEndianWord(access, 0xBE, 0x0200);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", productName), chip);

            // Assert
            Assert.AreEqual(expectedFlowCount       , readings.Count        );
            Assert.AreEqual(MainboardSensorType.Flow, readings[0].SensorType);
            Assert.AreEqual("Flow Rate"             , readings[0].Name      );
            Assert.AreEqual(0x0100u                 , readings[0].RawValue  );

            Assert.IsTrue(Math.Abs(6.144 - readings[0].Value.GetValueOrDefault()) < 0.000001);

            Assert.AreEqual("l/m", readings[0].Unit);

            if (expectedFlowCount == 2)
            {
                Assert.AreEqual(MainboardSensorType.Flow, readings[1].SensorType);
                Assert.AreEqual("WB Flow Rate"          , readings[1].Name      );
                Assert.AreEqual(0x0200u                 , readings[1].RawValue  );

                Assert.IsTrue(Math.Abs(12.288 - readings[1].Value.GetValueOrDefault()) < 0.000001);

                Assert.AreEqual("l/m", readings[1].Unit);
            }
        }

        /// <summary>
        /// Verifies that ReadSensors uses the ASUS Z890 Extreme flow sensor.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAsusZ890ExtremeFlowSensor()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 0x80);
            access.SetRegister(0x0C, 0x80);
            access.SetRegister(0x03, 0x80);
            access.SetRegister(0x04, 0x80);
            access.SetRegister(0x02, 0x80);

            SetBigEndianWord(access, 0xBA, 0x0100);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z890 EXTREME"), chip);

            // Assert
            var flow = readings.Single();

            Assert.AreEqual(MainboardSensorType.Flow, flow.SensorType);
            Assert.AreEqual("WB Flow Rate"          , flow.Name      );
            Assert.AreEqual(0x0100u                 , flow.RawValue  );

            Assert.IsTrue(Math.Abs(6.144 - flow.Value.GetValueOrDefault()) < 0.000001);

            Assert.AreEqual("l/m", flow.Unit);
        }

        /// <summary>
        /// Verifies that invalid raw ASUS Z890 Extreme flow values are not published.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishAsusZ890ExtremeInvalidFlowRaw()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 0x80);
            access.SetRegister(0x0C, 0x80);
            access.SetRegister(0x03, 0x80);
            access.SetRegister(0x04, 0x80);
            access.SetRegister(0x02, 0x80);

            SetBigEndianWord(access, 0xBA, 0x00A5);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG MAXIMUS Z890 EXTREME"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that ReadSensors does not publish ASUS flow sensors for unsupported platform.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotPublishAsusFlowForUnsupportedPlatform()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0502);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x33, 0x80);

            SetBigEndianWord(access, 0xBA, 0x0100);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "ROG STRIX B850-E GAMING WIFI"), chip);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Acer Nitro/Predator fan table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAcerNitroPredatorFanTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0D01);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x13, 0x34);
            access.SetRegister(0x14, 0x12);
            access.SetRegister(0x15, 0x78);
            access.SetRegister(0x16, 0x56);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var fans = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan).ToArray();

            Assert.AreEqual(2                                      , fans.Length        );
            Assert.AreEqual("Acer Nitro/Predator ACPI EC fan table", fans[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "GPU" },
                fans.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 0x1234u, 0x5678u },
                fans.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 4660.0, 22136.0 },
                fans.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the HP OMEN fan table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesHpOmenFanTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0805);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0xB2, 0x34);
            access.SetRegister(0xB3, 0x12);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("HP", "Reference Board"), chip);

            // Assert
            var fan = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);

            Assert.AreEqual("HP OMEN ACPI EC fan table", fan.ProfileName);
            Assert.AreEqual("CPU"                      , fan.Name       );
            Assert.AreEqual(0x1234u                    , fan.RawValue   );
            Assert.AreEqual(4660.0                     , fan.Value      );
        }

        /// <summary>
        /// Verifies that ReadSensors uses the MAXSUN MS-iCraft Z890 voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesMaxsunMsICraftZ890VoltageTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xFE00A201);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x52, 200);
            access.SetRegister(0x54, 125);
            access.SetRegister(0x55, 75 );
            access.SetRegister(0x56, 50 );

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var voltages = readings.Where(reading => reading.SensorType == MainboardSensorType.Voltage).ToArray();

            Assert.AreEqual(4                                           , voltages.Length        );
            Assert.AreEqual("MAXSUN MS-iCraft Z890 ACPI EC sensor table", voltages[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU +1.8V", "CPU VNNAON", "CPU VCCIO", "PCH +0.82V" },
                voltages.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 2.0, 1.25, 0.75, 0.5 },
                voltages.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the PC-Farm B660I/B760I/H770I voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesPcFarmB660IB760IH770IVoltageTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xFE00A202);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x53, 150);
            access.SetRegister(0x54, 125);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var voltages = readings.Where(reading => reading.SensorType == MainboardSensorType.Voltage).ToArray();

            Assert.AreEqual(2                                               , voltages.Length        );
            Assert.AreEqual("PC-Farm B660I/B760I/H770I ACPI EC sensor table", voltages[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU Vcore", "DDR" },
                voltages.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1.5, 1.25 },
                voltages.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that the Nbook HX profile reads the CPU temperature and two big-endian fan speeds.
        /// Both fans can report zero RPM. The profile only issues unbanked register reads.
        /// </summary>
        /// <param name="firstFanRpm">The first fan's reported speed in RPM.</param>
        /// <param name="secondFanRpm">The second fan's reported speed in RPM.</param>
        [TestMethod]
        [DataRow(3605, 3529)]
        [DataRow(0, 0)]
        public void ReadSensors_ReadsNbookHxTemperatureAndFanSpeeds(int firstFanRpm, int secondFanRpm)
        {
            // Arrange
            var chip      = CreateAcpiEmbeddedControllerChip();
            var access    = new TestMainboardChipAccess(chip);
            var mainboard = new MainboardIdentity("Example", "EM_APX938_V2.0");
            var provider  = CreateProvider();

            access.SetRegister(0x70, 69);
            SetBigEndianWord(access, 0x76, (ushort)firstFanRpm);
            SetBigEndianWord(access, 0x79, (ushort)secondFanRpm);

            // Act
            var readings = provider.ReadSensors(access, mainboard, chip);

            // Assert
            Assert.AreEqual(3, readings.Count);

            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);
            var fans        = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan)
                                      .OrderBy(reading => reading.Register).ToArray();

            Assert.AreEqual(69u , temperature.RawValue);
            Assert.AreEqual(69.0, temperature.Value   );
            Assert.AreEqual("°C", temperature.Unit    );

            CollectionAssert.AreEqual(
                new[] { (uint)firstFanRpm, (uint)secondFanRpm },
                fans.Select(fan => fan.RawValue).ToArray());

            CollectionAssert.AreEqual(
                new[] { (double?)firstFanRpm, (double?)secondFanRpm },
                fans.Select(fan => fan.Value).ToArray());

            CollectionAssert.AreEqual(new[] { "RPM", "RPM" }, fans.Select(fan => fan.Unit).ToArray());

            var readFlags = access.ReadFlags;

            Assert.AreEqual(5, readFlags.Length);

            Assert.IsTrue(readFlags.All(flags => flags == MainboardChipRegisterAccessFlags.None));
            Assert.IsEmpty(access.Writes);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Sony VAIO VGN-Z temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesSonyVaioVgnZTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0602);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x00, 61);
            access.SetRegister(0x01, 42);
            access.SetRegister(0x02, 44);
            access.SetRegister(0x03, 70);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(4                                          , temperatures.Length        );
            Assert.AreEqual("Sony VAIO VGN-Z ACPI EC temperature table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "Motherboard", "Memory", "GPU" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 61.0, 42.0, 44.0, 70.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors rejects invalid Sony VAIO VGN-Z temperature raw values.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RejectsInvalidSonyVaioVgnZTemperatureRawValues()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0602);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x00, 0   );
            access.SetRegister(0x01, 0x80);
            access.SetRegister(0x02, 0xFF);
            access.SetRegister(0x03, 47  );

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual("GPU", temperature.Name    );
            Assert.AreEqual(47u  , temperature.RawValue);
            Assert.AreEqual(47.0 , temperature.Value   );
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Sony VAIO VGN-F SMI fan path.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesSonyVaioVgnFSmiFanPath()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0603);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x40, 62  );
            access.SetRegister(0x42, 39  );
            access.SetRegister(0x44, 41  );
            access.SetRegister(0x46, 0x12);
            access.SetRegister(0x47, 0x34);

            var smiAccess = new TestSmiCallAccess
            {
                FanRpmResult  = 12,
                FanTypeResult = 15,
            };

            var options = new EmbeddedControllerReaderOptions
            {
                SmiAccess = smiAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip, options);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();
            var fan          = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);

            Assert.AreEqual(3, temperatures.Length);
            CollectionAssert.AreEqual(
                new[] { "CPU", "Mainboard", "Temp3" },
                temperatures.Select(reading => reading.Name).ToArray());

            Assert.AreEqual("Sony VAIO VGN-F ACPI EC sensor table", fan.ProfileName               );
            Assert.AreEqual("Other"                               , fan.Name                      );
            Assert.AreEqual(360u                                  , fan.RawValue                  );
            Assert.AreEqual(360.0                                 , fan.Value                     );
            Assert.AreEqual(8                                     , smiAccess.CountCommand(0x00A3));
            Assert.AreEqual(1                                     , smiAccess.CountCommand(0x03A3));
            Assert.AreEqual(1                                     , smiAccess.CountCommand(0x02A3));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the HP Envy 15 temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesHpEnvy15TemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0803);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x58, 67  );
            access.SetRegister(0x5E, 41  );
            access.SetRegister(0xB7, 64  );
            access.SetRegister(0xBC, 36  );
            access.SetRegister(0xBD, 37  );
            access.SetRegister(0xBE, 38  );
            access.SetRegister(0xB2, 0x40);
            access.SetRegister(0xB3, 0x06);
            access.SetRegister(0xD2, 0x80);
            access.SetRegister(0xD3, 0x0C);
            access.SetRegister(0xBF, 0x60);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(6                                , temperatures.Length        );
            Assert.AreEqual("HP Envy 15 ACPI EC sensor table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "Mainboard", "GPU", "Skin (DxP1)", "Skin (DxP2)", "Skin (DxP3)" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 67.0, 41.0, 64.0, 36.0, 37.0, 38.0 },
                temperatures.Select(reading => reading.Value).ToArray());

            var fans = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan).ToArray();

            Assert.AreEqual(3, fans.Length);
            CollectionAssert.AreEqual(
                new[] { "CPU1", "CPU2", "GPU" },
                fans.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 0x0640u, 0x0C80u, 0x60u },
                fans.Select(reading => reading.RawValue).ToArray());
            CollectionAssert.AreEqual(
                new[] { 300.0, 150.0, 5000.0 },
                fans.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the HP Envy 17/Pavilion dv6/dv7 fan table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesHpEnvy17AndPavilionDv6Dv7FanTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0802);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0xB2, 0x40);
            access.SetRegister(0xB3, 0x06);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var fan = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);

            Assert.AreEqual("HP Envy 17/Pavilion dv6/dv7 ACPI EC sensor table", fan.ProfileName);
            Assert.AreEqual("CPU"                                             , fan.Name       );
            Assert.AreEqual(0x0640u                                           , fan.RawValue   );
            Assert.AreEqual(300.0                                             , fan.Value      );
        }

        /// <summary>
        /// Verifies that the MSI GT notebook quad-fan profile rejects temperatures at its upper limit.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RejectsMsiGtNotebookQuadFanTemperatureAtUpperLimit()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xF0EC0B03);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x68, 124);
            access.SetRegister(0x80, 125);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual("CPU", temperature.Name    );
            Assert.AreEqual(124u , temperature.RawValue);
            Assert.AreEqual(124.0, temperature.Value   );
        }

        /// <summary>
        /// Verifies that the BIOS mailbox direct-fan profile reads its temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesBiosMailboxDirectFanProfileTemperatureTable()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xF0EC0750);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetTemperature(0, 52);
            externalAccess.SetTemperature(3, 61);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Alienware", "Reference Board"), chip, options);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(2                                                    , temperatures.Length        );
            Assert.AreEqual("ACPI EC BIOS mailbox temperature and word fan table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "Temp 0", "Temp 3" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 52.0, 61.0 },
                temperatures.Select(reading => reading.Value).ToArray());
            Assert.AreEqual(10, externalAccess.CountWrite(0x82, 0x2C));

            CollectionAssert.Contains(externalAccess.Writes, "84:01");
            CollectionAssert.Contains(externalAccess.Writes, "82:2C");
        }

        /// <summary>
        /// Verifies that the BIOS mailbox divisor-fan profile rejects invalid temperatures.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RejectsInvalidBiosMailboxDivisorFanProfileTemperatureValues()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xF0EC0771);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetTemperature(0, 0   );
            externalAccess.SetTemperature(1, 0xFF);
            externalAccess.SetTemperature(2, 64  );
            externalAccess.SetTemperature(3, 44  );

            externalAccess.SetTemperatureStatus(3, 0xFF);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Alienware", "Reference Board"), chip, options);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual("Temp 2", temperature.Name                     );
            Assert.AreEqual(64u     , temperature.RawValue                 );
            Assert.AreEqual(64.0    , temperature.Value                    );
            Assert.AreEqual(10      , externalAccess.CountWrite(0x82, 0x2C));
        }

        /// <summary>
        /// Verifies that ReadSensors uses the AXIS S22 port mailbox sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesAxisS22PortMailboxSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00A101);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetPortMailboxWord(0x010030, 1200  );
            externalAccess.SetPortMailboxWord(0x010034, 2400  );
            externalAccess.SetPortMailboxWord(0x010044, 0x02A0);
            externalAccess.SetPortMailboxWord(0x010046, 0x0330);

            externalAccess.SetPortMailboxLowByte(0x010024, 100);
            externalAccess.SetPortMailboxLowByte(0x010025, 101);
            externalAccess.SetPortMailboxLowByte(0x010026, 102);
            externalAccess.SetPortMailboxLowByte(0x010027, 103);
            externalAccess.SetPortMailboxLowByte(0x010028, 104);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("ASUS", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(9                                           , readings.Count         );
            Assert.AreEqual("AXIS S22 ACPI EC port mailbox sensor table", readings[0].ProfileName);

            var fan1           = readings.Single(reading => reading.Name == "Fan1");
            var fan3           = readings.Single(reading => reading.Name == "Fan3");
            var m2Temperature  = readings.Single(reading => reading.Name == "M.2 Temperature");
            var pchTemperature = readings.Single(reading => reading.Name == "PCH Temperature");
            var vccCore        = readings.Single(reading => reading.Name == "VCC Core");
            var plus12V        = readings.Single(reading => reading.Name == "+12V");
            var plus5V         = readings.Single(reading => reading.Name == "+5V");
            var plus33V        = readings.Single(reading => reading.Name == "+3.3V");
            var vdd2           = readings.Single(reading => reading.Name == "VDD2");

            Assert.AreEqual(1200.0, fan1.Value          );
            Assert.AreEqual(2400.0, fan3.Value          );
            Assert.AreEqual(42.0  , m2Temperature.Value );
            Assert.AreEqual(51.0  , pchTemperature.Value);
            Assert.AreEqual(100u  , vccCore.RawValue    );

            Assert.IsTrue(Math.Abs(100 * 3300 / 255000.0 - vccCore.Value.GetValueOrDefault()) < 0.000001);
            Assert.IsTrue(Math.Abs(101 * 39600 / 255000.0 - plus12V.Value.GetValueOrDefault()) < 0.000001);
            Assert.IsTrue(Math.Abs(102 * 16566 / 255000.0 - plus5V.Value.GetValueOrDefault()) < 0.000001);
            Assert.IsTrue(Math.Abs(103 * 6600 / 255000.0 - plus33V.Value.GetValueOrDefault()) < 0.000001);
            Assert.IsTrue(Math.Abs(104 * 3300 / 255000.0 - vdd2.Value.GetValueOrDefault()) < 0.000001);

            CollectionAssert.Contains(externalAccess.Writes, "A04:30");
            CollectionAssert.Contains(externalAccess.Writes, "A05:00");
            CollectionAssert.Contains(externalAccess.Writes, "A06:01");
            CollectionAssert.Contains(externalAccess.Writes, "A04:31");
            CollectionAssert.Contains(externalAccess.Writes, "A04:24");
            CollectionAssert.Contains(externalAccess.Writes, "A04:25");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS Intel generic MMIO mailbox fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteAorusIntelMmioMailboxFans()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C101);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C0A, 1200);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C0C, 1300);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(2                                                    , readings.Count         );
            Assert.AreEqual("Gigabyte/AORUS ACPI EC Intel MMIO mailbox fan table", readings[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "System 7 Pump", "System 8 Pump" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1200.0, 1300.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.Contains(externalAccess.MmioReads, "IntelPciBar:000C0A:2");
            CollectionAssert.Contains(externalAccess.MmioReads, "IntelPciBar:000C0C:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS Intel water leak status.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="statusRaw">The status raw used by the operation.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        [TestMethod]
        [DataRow("Z590 AORUS XTREME WATERFORCE", 0x80, 1.0)]
        [DataRow("Z790 AORUS XTREME WB", 0x00, 0.0)]
        public void ReadSensors_UsesGigabyteAorusWaterLeakStatus(
            string productName,
            int statusRaw,
            double expectedValue)
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C101);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioByte(EmbeddedControllerMmioReadKind.IntelCs1Gir1IndexedIo, 0x001830, (byte)statusRaw);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", productName), chip, options);

            // Assert
            var status = readings.Single();

            Assert.AreEqual(MainboardSensorType.Other, status.SensorType);
            Assert.AreEqual("Water Leak"             , status.Name      );
            Assert.AreEqual((uint)statusRaw          , status.RawValue  );
            Assert.AreEqual(expectedValue            , status.Value     );
            Assert.AreEqual("Yes/No"                 , status.Unit      );

            CollectionAssert.Contains(externalAccess.MmioReads, "IntelCs1Gir1IndexedIo:001830:1");
        }

        /// <summary>
        /// Verifies that ReadSensors does not read Gigabyte/AORUS Intel water leak status for other boards.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DoesNotReadGigabyteAorusWaterLeakStatusForOtherBoards()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C101);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioByte(EmbeddedControllerMmioReadKind.IntelCs1Gir1IndexedIo, 0x001830, 0x80);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Z590 AORUS XTREME"), chip, options);

            // Assert
            Assert.AreEqual(0, readings.Count);

            CollectionAssert.DoesNotContain(externalAccess.MmioReads, "IntelCs1Gir1IndexedIo:001830:1");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS Intel Z890 MMIO mailbox fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteAorusZ890MmioMailboxFans()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C101);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C0A, 900 );
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C10, 1400);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C12, 1500);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C14, 1600);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Z890 AORUS MASTER"), chip, options);

            // Assert
            Assert.AreEqual(3, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "System 7 Pump", "System 8 Pump", "DDR Fan" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1400.0, 1500.0, 1600.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.DoesNotContain(externalAccess.MmioReads, "IntelPciBar:000C0A:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS Intel W790 AI MMIO mailbox fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteAorusW790AiMmioMailboxFans()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C101);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C0A, 900 );
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C10, 1700);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IntelPciBar, 0x000C12, 1800);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "W790 AI TOP"), chip, options);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "VRM_FAN1", "VRM_FAN2" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1700.0, 1800.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.DoesNotContain(externalAccess.MmioReads, "IntelPciBar:000C0A:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS AMD generic MMIO mailbox fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteAorusAmdMmioMailboxFans()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C102);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C0A, 1900);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C0C, 2000);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(2                                                  , readings.Count         );
            Assert.AreEqual("Gigabyte/AORUS ACPI EC AMD MMIO mailbox fan table", readings[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "System 7 Pump", "System 8 Pump" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1900.0, 2000.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.Contains(externalAccess.MmioReads, "AmdPciConfigRange:010C0A:2");
            CollectionAssert.Contains(externalAccess.MmioReads, "AmdPciConfigRange:010C0C:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS AMD X870 Extreme MMIO mailbox fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteAorusX870ExtremeMmioMailboxFans()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C102);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C0A, 900 );
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C10, 2100);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C12, 2200);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C14, 2300);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.AmdPciConfigRange, 0x010C16, 2400);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "X870E AORUS XTREME"), chip, options);

            // Assert
            Assert.AreEqual(4, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "System 7 Pump", "System 8 Pump", "DDR Fan", "M.2 Fan" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 2100.0, 2200.0, 2300.0, 2400.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.DoesNotContain(externalAccess.MmioReads, "AmdPciConfigRange:010C0A:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS generic ITE H2RAM mailbox fans.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteAorusIteH2RamMailboxFans()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C103);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IteH2Ram, 0x000C0A, 2500);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IteH2Ram, 0x000C0C, 2600);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(2                                                   , readings.Count         );
            Assert.AreEqual("Gigabyte/AORUS ACPI EC ITE H2RAM mailbox fan table", readings[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "System 7 Pump", "System 8 Pump" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 2500.0, 2600.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.Contains(externalAccess.MmioReads, "IteH2Ram:000C0A:2");
            CollectionAssert.Contains(externalAccess.MmioReads, "IteH2Ram:000C0C:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte/AORUS modern board ITE H2RAM mailbox fans.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        [TestMethod]
        [DataRow("Z890 AORUS MASTER")]
        [DataRow("X870E AORUS MASTER")]
        public void ReadSensors_UsesGigabyteAorusModernBoardIteH2RamMailboxFans(string productName)
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C103);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IteH2Ram, 0x000C0A, 900 );
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IteH2Ram, 0x000C10, 2700);
            externalAccess.SetMmioWord(EmbeddedControllerMmioReadKind.IteH2Ram, 0x000C12, 2800);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", productName), chip, options);

            // Assert
            Assert.AreEqual(2, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "System 7 Pump", "System 8 Pump" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 2700.0, 2800.0 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.DoesNotContain(externalAccess.MmioReads, "IteH2Ram:000C0A:2");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC Kaby Lake-Y firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNucKabyLakeYFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC86001);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareBigEndianWord(externalAccess, 18, 1234);

            SetIntelNucFirmwareByte(externalAccess, 2, 55);
            SetIntelNucFirmwareByte(externalAccess, 3, 44);
            SetIntelNucFirmwareByte(externalAccess, 4, 39);
            SetIntelNucFirmwareByte(externalAccess, 5, 48);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 6 , 1200);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 8 , 1250);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 10, 1350);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 12, 3300);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 14, 1100);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(10                                                          , readings.Count         );
            Assert.AreEqual("Intel NUC Kaby Lake-Y ACPI EC cached-firmware sensor table", readings[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "Slot Fan", "CPU", "PCH", "HDD", "DIMM", "VIN", "Vcore", "VDIMM", "Vcc3", "VCCIO" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1234.0, 55.0, 44.0, 39.0, 48.0, 1.2, 1.25, 1.35, 3.3, 1.1 },
                readings.Select(reading => reading.Value).ToArray());

            CollectionAssert.Contains(externalAccess.MmioReads, "IntelFirmwareBar:000412:1");
            CollectionAssert.Contains(externalAccess.MmioReads, "IntelFirmwareBar:000413:1");
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC7 BN firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNuc7BnFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC86003);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareBigEndianWord(externalAccess, 264, 1700);

            SetIntelNucFirmwareByte(externalAccess, 258, 62);
            SetIntelNucFirmwareByte(externalAccess, 259, 53);
            SetIntelNucFirmwareByte(externalAccess, 260, 49);
            SetIntelNucFirmwareByte(externalAccess, 261, 47);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 274, 1200);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 276, 1350);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 280, 950 );

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(8, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "CPU", "CPU", "PCH", "Memory", "Motherboard", "CPU1 INPUT", "SDRAM", "CPU I/O" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1700.0, 62.0, 53.0, 49.0, 47.0, 1.2, 1.35, 0.95 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC8 Hades Canyon firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNuc8HadesCanyonFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC86005);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareBigEndianWord(externalAccess, 18, 1100);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 20, 2100);

            SetIntelNucFirmwareByte(externalAccess, 22, 58);
            SetIntelNucFirmwareByte(externalAccess, 23, 50);
            SetIntelNucFirmwareByte(externalAccess, 24, 44);
            SetIntelNucFirmwareByte(externalAccess, 25, 41);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 6 , 900  );
            SetIntelNucFirmwareBigEndianWord(externalAccess, 8 , 1250 );
            SetIntelNucFirmwareBigEndianWord(externalAccess, 10, 19000);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(9, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "Fan1", "Fan2", "CPU", "PCH", "SSD1/Memory", "SSD2/Motherboard", "CPU", "DIMM", "DC In" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1100.0, 2100.0, 58.0, 50.0, 44.0, 41.0, 0.9, 1.25, 19.0 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC8 BE firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNuc8BeFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC86008);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareBigEndianWord(externalAccess, 264, 1800);

            SetIntelNucFirmwareByte(externalAccess, 260, 67);
            SetIntelNucFirmwareByte(externalAccess, 261, 52);
            SetIntelNucFirmwareByte(externalAccess, 262, 45);
            SetIntelNucFirmwareByte(externalAccess, 259, 59);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 272, 5000);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 274, 1000);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 276, 1250);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 278, 3300);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 280, 1100);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(10, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "CPU", "VR", "DIMM", "Motherboard", "PCH", "V5VSB", "Vcore", "VDIMM", "+3.3V", "VCCIO" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1800.0, 67.0, 52.0, 45.0, 59.0, 5.0, 1.0, 1.25, 3.3, 1.1 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC8 Mainstream-G firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNuc8MainstreamGFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC8600B);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareBigEndianWord(externalAccess, 17, 1450);

            SetIntelNucFirmwareByte(externalAccess, 19, 61);
            SetIntelNucFirmwareByte(externalAccess, 20, 54);
            SetIntelNucFirmwareByte(externalAccess, 28, 43);
            SetIntelNucFirmwareByte(externalAccess, 29, 65);
            SetIntelNucFirmwareByte(externalAccess, 30, 72);
            SetIntelNucFirmwareByte(externalAccess, 4 , 68);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 8 , 950  );
            SetIntelNucFirmwareBigEndianWord(externalAccess, 10, 1250 );
            SetIntelNucFirmwareBigEndianWord(externalAccess, 12, 19000);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 14, 850  );
            SetIntelNucFirmwareBigEndianWord(externalAccess, 64, 19500);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(12, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "Fan", "CPU", "PCH", "Motherboard", "CPU VR", "GPU", "GPU VR", "CPU Core", "DIMM", "DC In", "GPU Core", "DC In" },
                readings.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1450.0, 61.0, 54.0, 43.0, 65.0, 72.0, 68.0, 0.95, 1.25, 19.0, 0.85, 19.5 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC ELM firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNucElmFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC86009);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareSignature(externalAccess, "ELM EC");

            SetIntelNucFirmwareByte(externalAccess, 26, 1);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 27, 1500);

            SetIntelNucFirmwareByte(externalAccess, 29, 2);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 30, 2600);

            SetIntelNucFirmwareByte(externalAccess, 13, 4 );
            SetIntelNucFirmwareByte(externalAccess, 14, 47);
            SetIntelNucFirmwareByte(externalAccess, 15, 2 );
            SetIntelNucFirmwareByte(externalAccess, 16, 61);
            SetIntelNucFirmwareByte(externalAccess, 11, 70);
            SetIntelNucFirmwareByte(externalAccess, 10, 65);
            SetIntelNucFirmwareByte(externalAccess, 12, 55);
            SetIntelNucFirmwareByte(externalAccess, 35, 1 );

            SetIntelNucFirmwareBigEndianWord(externalAccess, 36, 1200);

            SetIntelNucFirmwareByte(externalAccess, 41, 0x0B);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 42, 980);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(9, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "CPU Fan", "dGPU Fan" },
                readings.Where(reading => reading.SensorType == MainboardSensorType.Fan)
                    .Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { "Motherboard Ambient (M.2 Slot 1)", "CPU VRM", "CPU", "dGPU", "PCH" },
                readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature)
                    .Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { "CPU VCCIN", "CPU Vcore" },
                readings.Where(reading => reading.SensorType == MainboardSensorType.Voltage)
                    .Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 1500.0, 2600.0, 47.0, 61.0, 70.0, 65.0, 55.0, 1.2, 0.98 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Intel NUC NUE firmware sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesIntelNucNueFirmwareSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC8600A);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareSignature(externalAccess, "NUE EC");

            SetIntelNucFirmwareByte(externalAccess, 28, 5);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 29, 3100);

            SetIntelNucFirmwareByte(externalAccess, 43, 7);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 44, 3200);

            SetIntelNucFirmwareByte(externalAccess, 16, 9   );
            SetIntelNucFirmwareByte(externalAccess, 17, 39  );
            SetIntelNucFirmwareByte(externalAccess, 26, 10  );
            SetIntelNucFirmwareByte(externalAccess, 27, 48  );
            SetIntelNucFirmwareByte(externalAccess, 14, 71  );
            SetIntelNucFirmwareByte(externalAccess, 13, 66  );
            SetIntelNucFirmwareByte(externalAccess, 15, 56  );
            SetIntelNucFirmwareByte(externalAccess, 46, 0x0E);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 47, 1050);

            SetIntelNucFirmwareByte(externalAccess, 49, 0x0F);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 50, 1100);

            SetIntelNucFirmwareByte(externalAccess, 52, 0x10);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 53, 1200);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(10, readings.Count);
            CollectionAssert.AreEqual(
                new[] { "Liquid Cooler Pump", "CPU Fan 2" },
                readings.Where(reading => reading.SensorType == MainboardSensorType.Fan)
                    .Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { "Baseboard Ambient", "Motherboard", "CPU", "dGPU", "PCH" },
                readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature)
                    .Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { "GPU System Agent", "GPU System Agent Controller", "GPU Memory" },
                readings.Where(reading => reading.SensorType == MainboardSensorType.Voltage)
                    .Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 3100.0, 3200.0, 39.0, 48.0, 71.0, 66.0, 56.0, 1.05, 1.1, 1.2 },
                readings.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that Intel NUC ELM firmware sensors require a matching firmware signature.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RejectsIntelNucElmFirmwareSensorsWithoutMatchingSignature()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC86009);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            SetIntelNucFirmwareByte(externalAccess, 26, 1);

            SetIntelNucFirmwareBigEndianWord(externalAccess, 27, 1500);

            SetIntelNucFirmwareByte(externalAccess, 11, 70);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("Intel", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(0, readings.Count);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte EC mailbox sensors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteEcMailboxSensors()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C107);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetGigabyteEcMailboxByte(0x0908, 41);
            externalAccess.SetGigabyteEcMailboxByte(0x0909, 42);
            externalAccess.SetGigabyteEcMailboxByte(0x090A, 43);

            externalAccess.SetGigabyteEcMailboxWord(0x0916, 1200);
            externalAccess.SetGigabyteEcMailboxWord(0x0C0C, 1800);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(5                                      , readings.Count         );
            Assert.AreEqual("Gigabyte ACPI EC mailbox sensor table", readings[0].ProfileName);

            var pciex4       = readings.Single(reading => reading.Name == "PCIEX4");
            var ecTemp2      = readings.Single(reading => reading.Name == "EC_TEMP2");
            var system2      = readings.Single(reading => reading.Name == "System2");
            var system5Pump1 = readings.Single(reading => reading.Name == "System5/Pump1");
            var system8Pump  = readings.Single(reading => reading.Name == "System 8 Pump");

            Assert.AreEqual(41.0  , pciex4.Value      );
            Assert.AreEqual(42.0  , ecTemp2.Value     );
            Assert.AreEqual(43.0  , system2.Value     );
            Assert.AreEqual(1200.0, system5Pump1.Value);
            Assert.AreEqual(1800.0, system8Pump.Value );

            CollectionAssert.Contains(externalAccess.Writes, "3F4:B0");
            CollectionAssert.Contains(externalAccess.Writes, "3F0:09");
            CollectionAssert.Contains(externalAccess.Writes, "3F0:08");
        }

        /// <summary>
        /// Verifies that ReadSensors rejects invalid Gigabyte EC temperature at reference limit.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RejectsInvalidGigabyteTemperature()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C107);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetGigabyteEcMailboxByte(0x0908, 0xC8);
            externalAccess.SetGigabyteEcMailboxByte(0x0909, 0xC7);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Reference Board"), chip, options);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);

            Assert.AreEqual("EC_TEMP2", temperature.Name    );
            Assert.AreEqual(0xC7u     , temperature.RawValue);
            Assert.AreEqual(199.0     , temperature.Value   );
        }

        /// <summary>
        /// Verifies that ReadSensors uses the Gigabyte EC mailbox fan subset.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesGigabyteEcMailboxFanSubset()
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFE00C106);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            externalAccess.SetGigabyteEcMailboxWord(0x0C0A, 1600);
            externalAccess.SetGigabyteEcMailboxWord(0x0C0C, 1700);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = externalAccess,
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("GIGABYTE", "Reference Board"), chip, options);

            // Assert
            Assert.AreEqual(2                                   , readings.Count         );
            Assert.AreEqual("Gigabyte ACPI EC mailbox fan table", readings[0].ProfileName);

            Assert.IsFalse(readings.Any(reading => reading.Name == "System5/Pump1"));

            Assert.AreEqual(1600.0, readings.Single(reading => reading.Name == "System 7 Pump").Value);
            Assert.AreEqual(1700.0, readings.Single(reading => reading.Name == "System 8 Pump").Value);
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA Z390 DARK temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaZ390DarkTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xFE00EA01);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x7D, 41);
            access.SetRegister(0x7E, 42);
            access.SetRegister(0x7F, 43);
            access.SetRegister(0x80, 44);
            access.SetRegister(0x81, 45);
            access.SetRegister(0x82, 46);
            access.SetRegister(0x83, 47);
            access.SetRegister(0x84, 48);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("EVGA", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(8                                                       , temperatures.Length        );
            Assert.AreEqual("EVGA Z390 DARK/Z490 FTW/Z490 DARK ACPI EC sensor table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "VREG PWM", "System", "ATX 6P/PCIe", "M.2 KEY-M(1)", "M.2 KEY-M(2)", "VDIMM VRM", "PCH" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 41.0, 42.0, 43.0, 44.0, 45.0, 46.0, 47.0, 48.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that the EVGA SR-3 DARK profile exposes only its supported temperature channels.
        /// </summary>
        [TestMethod]
        public void ReadSensors_LimitsEvgaSr3DarkTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xFE00EA02);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x7D, 51);
            access.SetRegister(0x7E, 52);
            access.SetRegister(0x7F, 53);
            access.SetRegister(0x80, 54);
            access.SetRegister(0x81, 55);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("EVGA", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(3                                    , temperatures.Length        );
            Assert.AreEqual("EVGA SR-3 DARK ACPI EC sensor table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "VREG PWM", "System" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 51.0, 52.0, 53.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA Z790 CLASSIFIED temperature table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaZ790ClassifiedTemperatureTable()
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(0xFE00EA30);
            var access = new TestMainboardChipAccess(chip);

            access.SetRegister(0x7D, 61);
            access.SetRegister(0x7E, 62);
            access.SetRegister(0x7F, 63);
            access.SetRegister(0x80, 64);
            access.SetRegister(0x83, 65);
            access.SetRegister(0x84, 66);

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("EVGA", "Reference Board"), chip);

            // Assert
            var temperatures = readings.Where(reading => reading.SensorType == MainboardSensorType.Temperature).ToArray();

            Assert.AreEqual(6                                               , temperatures.Length        );
            Assert.AreEqual("EVGA Z790 CLASSIFIED/DARK ACPI EC sensor table", temperatures[0].ProfileName);
            CollectionAssert.AreEqual(
                new[] { "CPU", "VREG PWM", "System", "Ext. Thermal", "VDIMM VRM", "PCH" },
                temperatures.Select(reading => reading.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { 61.0, 62.0, 63.0, 64.0, 65.0, 66.0 },
                temperatures.Select(reading => reading.Value).ToArray());
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA Z390 DARK voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaZ390DarkVoltageTable()
        {
            // Act and assert
            AssertEvgaVoltageTable(
                0xFE00EA01,
                "EVGA Z390 DARK/Z490 FTW/Z490 DARK ACPI EC sensor table",
                new[] { "CPU VCore", "VSA", "VCCIO", "+1.8V", "+3.3V", "3.3V EC", "+5V", "+5V Standby", "+12V", "+12V FLT CPU", "VGT", "PCH", "VCCST", "VCCPLL", "VCCPLL_OC", "DIMM", "DIMM VTT", "DMI PLL", "USB/PCIe PLL", "BCLK PLL", "DIMM CA CPU VrefA", "DIMM DQ CPU VrefB" },
                new byte[] { 0x54, 0x60, 0x62, 0x52, 0x5E, 0x50, 0x58, 0x74, 0x5C, 0x76, 0x6A, 0x5A, 0x64, 0x66, 0x68, 0x56, 0x6C, 0x6E, 0x70, 0x72, 0x78, 0x7A });
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA SR-3 DARK voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaSr3DarkVoltageTable()
        {
            // Act and assert
            AssertEvgaVoltageTable(
                0xFE00EA02,
                "EVGA SR-3 DARK ACPI EC sensor table",
                new[] { "CPU VCore", "VSA", "VCCIO", "+1.8V", "+3.3V", "3.3V EC", "+5V", "+5V Standby", "+12V", "+12V_FLT CPU", "PCH", "DIMM 0/1/2", "DIMM 3/4/5", "USB/PCIe PLL", "VCCACLK" },
                new byte[] { 0x54, 0x60, 0x62, 0x52, 0x5E, 0x50, 0x58, 0x74, 0x5C, 0x76, 0x5A, 0x56, 0x6E, 0x70, 0x72 });
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA Z590 FTW voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaZ590FtwVoltageTable()
        {
            // Act and assert
            AssertEvgaVoltageTable(
                0xFE00EA05,
                "EVGA Z590 FTW ACPI EC sensor table",
                new[] { "CPU VCore", "VSA", "VCCIO", "+1.8V", "+3.3V", "3.3V EC", "+5V", "+12V", "VGT", "PCH", "VCCST", "VCCPLL", "VCCPLL_OC", "DIMM", "VCCIO AUX" },
                new byte[] { 0x54, 0x60, 0x62, 0x52, 0x5E, 0x50, 0x58, 0x5C, 0x6A, 0x5A, 0x64, 0x66, 0x68, 0x56, 0x6C });
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA Z590 DARK voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaZ590DarkVoltageTable()
        {
            // Act and assert
            AssertEvgaVoltageTable(
                0xFE00EA06,
                "EVGA Z590 DARK ACPI EC sensor table",
                new[] { "CPU VCore", "VSA", "VCCIO", "+1.8V", "+3.3V", "3.3V EC", "+5V", "+12V", "VGT", "PCH", "VCCST", "VCCPLL", "VCCPLL_OC", "DIMM", "VSM_VTTC01", "VCCIO AUX", "VCCSTG" },
                new byte[] { 0x54, 0x60, 0x62, 0x52, 0x5E, 0x50, 0x58, 0x5C, 0x6A, 0x5A, 0x64, 0x66, 0x68, 0x56, 0x6C, 0x74, 0x76 });
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA X570 FTW voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaX570FtwVoltageTable()
        {
            // Act and assert
            AssertEvgaVoltageTable(
                0xFE00EA20,
                "EVGA X570 FTW/DARK ACPI EC sensor table",
                new[] { "CPU VCore", "CPU_SOC", "DIMM", "1.8V PLL", "CPU 1.8V ALW", "SB 1.8V_ALW", "SB_CLDO", "SB_SOC_ALW", "SB_SOC", "VDDP", "VDDP_ALW", "MEM_VTT", "MEM_VPP", "MEM_VREF_A", "MEM_VREF_B", "+3.3V", "+3.3V EC", "+3.3V Chipset", "CPU 3.3V ALW", "+5V", "+12V" },
                new byte[] { 0x54, 0x6A, 0x56, 0x76, 0x60, 0x5A, 0x64, 0x68, 0x70, 0x62, 0x66, 0x6C, 0x6E, 0x78, 0x7A, 0x5E, 0x50, 0x52, 0x74, 0x58, 0x5C });
        }

        /// <summary>
        /// Verifies that ReadSensors uses the EVGA Z790 CLASSIFIED voltage table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_UsesEvgaZ790ClassifiedVoltageTable()
        {
            // Act and assert
            AssertEvgaVoltageTable(
                0xFE00EA30,
                "EVGA Z790 CLASSIFIED/DARK ACPI EC sensor table",
                new[] { "CPU VCore", "CPU VCCIN AUX", "CPU 1.8V", "CPU 1.05V", "CPU VDD2", "PCH 0.82V", "PCH 1.8V", "PCH 1.05V", "+3.3V", "+3.3V EC", "+5V", "+12V", "VGT" },
                new byte[] { 0x54, 0x60, 0x62, 0x64, 0x56, 0x66, 0x52, 0x5A, 0x5E, 0x50, 0x58, 0x5C, 0x6A });
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a provider with empty access scopes for the simulated hardware.
        /// </summary>
        /// <returns>The provider used by the register and firmware fixtures.</returns>
        private static AcpiEmbeddedControllerSensorProvider CreateProvider()
        {
            return new AcpiEmbeddedControllerSensorProvider(new TestEmbeddedControllerAccessLocks());
        }

        /// <summary>
        /// Verifies that create ACPI embedded controller chip.
        /// </summary>
        /// <param name="rawChipID">The raw chip ID used by the operation.</param>
        /// <returns>A new ACPI embedded controller chip instance.</returns>
        private static MainboardChipDevice CreateAcpiEmbeddedControllerChip(uint rawChipID = 0x41435049)
        {
            return new MainboardChipDevice(
                0,
                new MainboardChipInfo
                {
                    Vendor     = MainboardChipVendor.AcpiEmbeddedController,
                    AccessKind = MainboardChipAccessKind.AcpiEc,
                    RawChipID  = rawChipID,
                },
                new MainboardChipIdentity(
                    MainboardChipVendor.AcpiEmbeddedController,
                    MainboardChipModel.AcpiEmbeddedController,
                    "ACPI",
                    "Embedded Controller"));
        }

        /// <summary>
        /// Asserts the EVGA voltage names, register order and scaling.
        /// </summary>
        /// <param name="rawChipID">The raw chip ID used by the operation.</param>
        /// <param name="expectedProfileName">The expected profile name used by the operation.</param>
        /// <param name="expectedNames">The expected names used by the operation.</param>
        /// <param name="expectedRegisters">The expected registers used by the operation.</param>
        private static void AssertEvgaVoltageTable(
            uint rawChipID,
            string expectedProfileName,
            string[] expectedNames,
            byte[] expectedRegisters)
        {
            // Arrange
            var chip   = CreateAcpiEmbeddedControllerChip(rawChipID);
            var access = new TestMainboardChipAccess(chip);

            for (int index = 0; index < expectedRegisters.Length; index++)
            {
                SetLittleEndianWord(access, expectedRegisters[index], (ushort)(0x0100 + index));
            }

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, new MainboardIdentity("EVGA", "Reference Board"), chip);

            // Assert
            var voltages = readings.Where(reading => reading.SensorType == MainboardSensorType.Voltage).ToArray();

            Assert.AreEqual(expectedNames.Length, voltages.Length        );
            Assert.AreEqual(expectedProfileName , voltages[0].ProfileName);
            CollectionAssert.AreEqual(expectedNames, voltages.Select(reading => reading.Name).ToArray());

            for (int index = 0; index < expectedNames.Length; index++)
            {
                var expectedRawValue = (uint)(0x0100 + index);

                Assert.AreEqual(expectedRawValue         , voltages[index].RawValue);
                Assert.AreEqual(expectedRawValue / 1000.0, voltages[index].Value   );
            }
        }

        /// <summary>
        /// Verifies that set little endian word.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="value">The value to use for set little endian word.</param>
        private static void SetLittleEndianWord(TestMainboardChipAccess access, byte registerIndex, ushort value)
        {
            access.SetRegister(registerIndex            , (byte)value       );
            access.SetRegister((byte)(registerIndex + 1), (byte)(value >> 8));
        }

        /// <summary>
        /// Verifies that set big endian word.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="value">The value to use for set big endian word.</param>
        private static void SetBigEndianWord(TestMainboardChipAccess access, byte registerIndex, ushort value)
        {
            access.SetRegister(registerIndex            , (byte)(value >> 8));
            access.SetRegister((byte)(registerIndex + 1), (byte)value       );
        }

        /// <summary>
        /// Sets the signature in the simulated Intel NUC firmware cache.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        private static void SetIntelNucFirmwareSignature(TestAcpiEcExternalAccess externalAccess, string signature)
        {
            for (int index = 0; index < signature.Length; ++index)
            {
                SetIntelNucFirmwareByte(externalAccess, (uint)index, (byte)signature[index]);
            }
        }

        /// <summary>
        /// Sets a byte in the simulated Intel NUC firmware cache.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="cacheOffset">The cache offset used by the operation.</param>
        /// <param name="value">The byte value to store.</param>
        private static void SetIntelNucFirmwareByte(
            TestAcpiEcExternalAccess externalAccess,
            uint cacheOffset,
            byte value)
        {
            externalAccess.SetMmioByte(EmbeddedControllerMmioReadKind.IntelFirmwareBar, 0x400 + cacheOffset, value);
        }

        /// <summary>
        /// Sets a big-endian word in the simulated Intel NUC firmware cache.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="cacheOffset">The cache offset used by the operation.</param>
        /// <param name="value">The word value to store.</param>
        private static void SetIntelNucFirmwareBigEndianWord(
            TestAcpiEcExternalAccess externalAccess,
            uint cacheOffset,
            ushort value)
        {
            externalAccess.SetMmioBigEndianWord(
                EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                0x400 + cacheOffset,
                value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test mainboard chip access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestMainboardChipAccess : IMainboardChipAccess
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
            private readonly IReadOnlyList<MainboardChipDevice>     _chips;

            /// <summary>
            /// Stores the known registers entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, byte>                 _registers = new();

            /// <summary>
            /// Stores the flags supplied to each register read.
            /// </summary>
            private readonly List<MainboardChipRegisterAccessFlags> _readFlags = new();

            /// <summary>
            /// Stores the known writes entries used by this component.
            /// </summary>
            private readonly List<string>                           _writes    = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets the flags recorded for the register reads.
            /// </summary>
            public MainboardChipRegisterAccessFlags[] ReadFlags => _readFlags.ToArray();

            /// <summary>
            /// Gets the writes associated with this instance.
            /// </summary>
            public string[] Writes => _writes.ToArray();

            #endregion

            #region Public

            /// <summary>
            /// Verifies that set register.
            /// </summary>
            /// <param name="registerIndex">The register index used by the operation.</param>
            /// <param name="value">The value to use for set register.</param>
            public void SetRegister(byte registerIndex, byte value)
            {
                _registers[registerIndex] = value;
            }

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
                value   = _registers.TryGetValue(registerIndex, out var registerValue) ? registerValue : (byte)0;

                _readFlags.Add(flags);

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

                _writes.Add($"{registerIndex:X2}:{value:X2}");

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Provides the test SMI call access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestSmiCallAccess : ISmiCallAccess
        {
            #region Fields

            /// <summary>
            /// Stores the known commands entries used by this component.
            /// </summary>
            private readonly List<ushort> _commands = new();

            private ushort                _acAdapterRatingArgument;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the commands associated with this instance.
            /// </summary>
            public ushort[] Commands => _commands.ToArray();

            /// <summary>
            /// Gets the ac adapter rating argument.
            /// </summary>
            public ushort AcAdapterRatingArgument => _acAdapterRatingArgument;

            /// <summary>
            /// Gets or sets the ac adapter rating result.
            /// </summary>
            public ushort AcAdapterRatingResult { get; set; } = 570;

            /// <summary>
            /// Gets or sets the fan RPM result.
            /// </summary>
            public ushort FanRpmResult { get; set; } = 1200;

            /// <summary>
            /// Gets or sets the responding fan's index.
            /// </summary>
            public byte FanIndex { get; set; }

            /// <summary>
            /// Gets or sets the responding fan's active preset.
            /// </summary>
            public byte FanPreset { get; set; }

            /// <summary>
            /// Gets or sets the returned nominal speed, or null for an unsupported command.
            /// </summary>
            public ushort? FanNominalSpeedResult { get; set; }

            /// <summary>
            /// Gets or sets the returned tolerance register, or null for an unsupported command.
            /// </summary>
            public ushort? FanSpeedToleranceResult { get; set; }

            /// <summary>
            /// Gets or sets the fan type result.
            /// </summary>
            public byte FanTypeResult { get; set; }

            /// <summary>
            /// Gets or sets the firmware type of the responding temperature sensor.
            /// </summary>
            public byte TemperatureTypeResult { get; set; }

            /// <summary>
            /// Gets or sets a value indicating whether the fan available condition is present.
            /// </summary>
            public bool IsFanAvailable { get; set; } = true;

            #endregion

            #region Public

            /// <summary>
            /// Verifies that count command.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <returns>The number of occurrences of the command.</returns>
            public int CountCommand(ushort command)
            {
                return _commands.Count(existingCommand => existingCommand == command);
            }

            /// <inheritdoc/>
            public bool TryExecuteSmiCall(ushort command, ushort argument, out ushort result)
            {
                _commands.Add(command);

                result = 0;

                switch (command)
                {
                    case 0xFEA3:
                        return false;
                    case 0x00A3:
                    {
                        result = IsFanAvailable && argument == FanIndex
                            ? FanPreset
                            : ushort.MaxValue;

                        return true;
                    }
                    case 0x03A3:
                    {
                        if (IsFanAvailable && argument == FanIndex)
                        {
                            result = FanTypeResult;

                            return true;
                        }

                        return false;
                    }
                    case 0x10A3:
                    {
                        if (argument == 0)
                        {
                            result = 65;

                            return true;
                        }

                        return false;
                    }
                    case 0x11A3:
                    {
                        if (argument == 0)
                        {
                            result = TemperatureTypeResult;

                            return true;
                        }

                        return false;
                    }
                    case 0x24A3:
                    {
                        _acAdapterRatingArgument = argument;

                        if (argument == 0x0300)
                        {
                            result = AcAdapterRatingResult;

                            return true;
                        }

                        return false;
                    }
                    case 0x02A3:
                    {
                        if (IsFanAvailable && argument == FanIndex)
                        {
                            result = FanRpmResult;

                            return true;
                        }

                        return false;
                    }
                    case 0x04A3:
                    case 0x05A3:
                    {
                        if (!IsFanAvailable || argument != (FanIndex | (FanPreset << 8)))
                        {
                            return false;
                        }

                        var presetResult = command == 0x04A3 ? FanNominalSpeedResult : FanSpeedToleranceResult;
                        result = presetResult.GetValueOrDefault();

                        return presetResult.HasValue;
                    }
                    default:
                        return false;
                }
            }

            /// <inheritdoc/>
            public bool TryWriteSmiCall(ushort command, ushort argument)
            {
                return false;
            }

            #endregion
        }

        /// <summary>
        /// Provides the test ACPI EC external access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestAcpiEcExternalAccess : IAcpiEmbeddedControllerExternalAccess, IEmbeddedControllerMmioAccess
        {
            #region Fields

            /// <summary>
            /// Stores the known temperatures entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, byte>   _temperatures                = new();

            /// <summary>
            /// Stores the known temperature statuses entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, byte>   _temperatureStatuses         = new();

            /// <summary>
            /// Stores the known port mailbox bytes entries used by this component.
            /// </summary>
            private readonly Dictionary<uint, byte>   _portMailboxBytes            = new();

            /// <summary>
            /// Stores the known GIGABYTE mailbox bytes entries used by this component.
            /// </summary>
            private readonly Dictionary<ushort, byte> _gigabyteMailboxBytes        = new();

            /// <summary>
            /// Stores the known MMIO values entries used by this component.
            /// </summary>
            private readonly Dictionary<(EmbeddedControllerMmioReadKind Kind, uint RegisterOffset), ulong> _mmioValues = new();

            /// <summary>
            /// Stores the known GIGABYTE mailbox command bytes entries used by this component.
            /// </summary>
            private readonly List<byte>               _gigabyteMailboxCommandBytes = new();

            /// <summary>
            /// Stores the known writes entries used by this component.
            /// </summary>
            private readonly List<string>             _writes                      = new();

            /// <summary>
            /// Stores the known MMIO reads entries used by this component.
            /// </summary>
            private readonly List<string>             _mmioReads                   = new();

            /// <summary>
            /// Stores the argument 0 state associated with this instance.
            /// </summary>
            private byte                              _argument0;

            /// <summary>
            /// Stores the argument 1 state associated with this instance.
            /// </summary>
            private byte                              _argument1;

            /// <summary>
            /// Stores the current temperature index state associated with this instance.
            /// </summary>
            private byte                              _currentTemperatureIndex;

            /// <summary>
            /// Stores the port mailbox command low state associated with this instance.
            /// </summary>
            private byte                              _portMailboxCommandLow;

            /// <summary>
            /// Stores the port mailbox command middle state associated with this instance.
            /// </summary>
            private byte                              _portMailboxCommandMiddle;

            /// <summary>
            /// Stores the port mailbox command high state associated with this instance.
            /// </summary>
            private byte                              _portMailboxCommandHigh;

            /// <summary>
            /// Stores the GIGABYTE mailbox response state associated with this instance.
            /// </summary>
            private byte                              _gigabyteMailboxResponse;

            /// <summary>
            /// Stores the GIGABYTE mailbox response pending state associated with this instance.
            /// </summary>
            private bool                              _gigabyteMailboxResponsePending;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the writes associated with this instance.
            /// </summary>
            public string[] Writes    => _writes.ToArray();

            /// <summary>
            /// Gets the MMIO reads associated with this instance.
            /// </summary>
            public string[] MmioReads => _mmioReads.ToArray();

            #endregion

            #region Public

            /// <summary>
            /// Verifies that count write.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="value">The value to use for count write.</param>
            /// <returns>The number of writes matching the register and value.</returns>
            public int CountWrite(byte register, byte value)
            {
                return _writes.Count(write => write == $"{register:X2}:{value:X2}");
            }

            /// <summary>
            /// Verifies that set temperature.
            /// </summary>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="value">The value to use for set temperature.</param>
            public void SetTemperature(byte index, byte value)
            {
                _temperatures[index] = value;
            }

            /// <summary>
            /// Verifies that set temperature status.
            /// </summary>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="value">The value to use for set temperature status.</param>
            public void SetTemperatureStatus(byte index, byte value)
            {
                _temperatureStatuses[index] = value;
            }

            /// <summary>
            /// Verifies that set port mailbox word.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">The value to use for set port mailbox word.</param>
            public void SetPortMailboxWord(uint command, ushort value)
            {
                _portMailboxBytes[command]     = (byte)(value >> 8);
                _portMailboxBytes[command + 1] = (byte)value;
            }

            /// <summary>
            /// Verifies that set port mailbox low byte.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">The value to use for set port mailbox low byte.</param>
            public void SetPortMailboxLowByte(uint command, byte value)
            {
                if (!_portMailboxBytes.ContainsKey(command))
                {
                    _portMailboxBytes[command] = 0;
                }

                _portMailboxBytes[command + 1] = value;
            }

            /// <summary>
            /// Verifies that set GIGABYTE EC mailbox byte.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">The value to use for set GIGABYTE EC mailbox byte.</param>
            public void SetGigabyteEcMailboxByte(ushort command, byte value)
            {
                _gigabyteMailboxBytes[command] = value;
            }

            /// <summary>
            /// Verifies that set GIGABYTE EC mailbox word.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">The value to use for set GIGABYTE EC mailbox word.</param>
            public void SetGigabyteEcMailboxWord(ushort command, ushort value)
            {
                _gigabyteMailboxBytes[command]               = (byte)value;
                _gigabyteMailboxBytes[(ushort)(command + 1)] = (byte)(value >> 8);
            }

            /// <summary>
            /// Verifies that set MMIO word.
            /// </summary>
            /// <param name="kind">The kind used by the operation.</param>
            /// <param name="registerOffset">The register offset used by the operation.</param>
            /// <param name="value">The value to use for set MMIO word.</param>
            public void SetMmioWord(EmbeddedControllerMmioReadKind kind, uint registerOffset, ushort value)
            {
                _mmioValues[(kind, registerOffset)] = value;
            }

            /// <summary>
            /// Verifies that set MMIO byte.
            /// </summary>
            /// <param name="kind">The kind used by the operation.</param>
            /// <param name="registerOffset">The register offset used by the operation.</param>
            /// <param name="value">The value to use for set MMIO byte.</param>
            public void SetMmioByte(EmbeddedControllerMmioReadKind kind, uint registerOffset, byte value)
            {
                _mmioValues[(kind, registerOffset)] = value;
            }

            /// <summary>
            /// Verifies that set MMIO big endian word.
            /// </summary>
            /// <param name="kind">The kind used by the operation.</param>
            /// <param name="registerOffset">The register offset used by the operation.</param>
            /// <param name="value">The value to use for set MMIO big endian word.</param>
            public void SetMmioBigEndianWord(EmbeddedControllerMmioReadKind kind, uint registerOffset, ushort value)
            {
                SetMmioByte(kind, registerOffset    , (byte)(value >> 8));
                SetMmioByte(kind, registerOffset + 1, (byte)value       );
            }

            /// <inheritdoc/>
            public bool TryReadEmbeddedControllerMmioValue(
                EmbeddedControllerMmioReadKind kind,
                uint registerOffset,
                byte width,
                out ulong value)
            {
                _mmioReads.Add($"{kind}:{registerOffset:X6}:{width}");

                if (width == sizeof(byte))
                {
                    if (_mmioValues.TryGetValue((kind, registerOffset), out value))
                    {
                        value &= 0xFF;

                        return true;
                    }

                    value = 0;

                    return false;
                }

                if (width == sizeof(ushort))
                {
                    return _mmioValues.TryGetValue((kind, registerOffset), out value);
                }

                value = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryReadEmbeddedControllerByte(
                MainboardChipDevice chip,
                uint profileID,
                ushort register,
                byte index,
                AcpiEmbeddedControllerExternalAccessKind accessKind,
                out byte value)
            {
                value = 0;

                if (accessKind == AcpiEmbeddedControllerExternalAccessKind.PortIo)
                {
                    return TryReadPortIoByte(register, out value);
                }

                switch (register)
                {
                    case 0x82:
                    {
                        value = 0;

                        return true;
                    }
                    case 0x84:
                    {
                        value = _argument0;

                        return true;
                    }
                    case 0x85:
                    {
                        value = _temperatures.TryGetValue(_currentTemperatureIndex, out var temperature)
                            ? temperature
                            : _argument1;

                        return true;
                    }
                    case 0x8A:
                    {
                        value = _temperatureStatuses.TryGetValue(_currentTemperatureIndex, out var status)
                            ? status
                            : (byte)0;

                        return true;
                    }
                    default:
                        return false;
                }
            }

            /// <inheritdoc/>
            public bool TryWriteEmbeddedControllerByte(
                MainboardChipDevice chip,
                uint profileID,
                ushort register,
                byte index,
                AcpiEmbeddedControllerExternalAccessKind accessKind,
                byte value)
            {
                _writes.Add($"{register:X2}:{value:X2}");

                if (accessKind == AcpiEmbeddedControllerExternalAccessKind.PortIo)
                {
                    return TryWritePortIoByte(register, value);
                }

                switch (register)
                {
                    case 0x82:
                    {
                        if (value == 0x2C && _argument0 > 0)
                        {
                            _currentTemperatureIndex = (byte)(_argument0 - 1);
                        }

                        return true;
                    }
                    case 0x84:
                    {
                        _argument0 = value;

                        return true;
                    }
                    case 0x85:
                    {
                        _argument1 = value;

                        return true;
                    }
                    default:
                        return true;
                }
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that try read port I/O byte.
            /// </summary>
            /// <param name="port">The port used by the operation.</param>
            /// <param name="value">When this method returns, contains the value result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadPortIoByte(ushort port, out byte value)
            {
                value = 0;

                switch (port)
                {
                    case 0x0A07:
                    {
                        var command = ((uint)_portMailboxCommandHigh << 16) |
                                      ((uint)_portMailboxCommandMiddle << 8) |
                                      _portMailboxCommandLow;

                        return _portMailboxBytes.TryGetValue(command, out value);
                    }
                    case 0x03F4:
                    {
                        value = _gigabyteMailboxResponsePending ? (byte)0x01 : (byte)0;

                        return true;
                    }
                    case 0x03F0:
                    {
                        if (!_gigabyteMailboxResponsePending)
                        {
                            return false;
                        }

                        value                           = _gigabyteMailboxResponse;
                        _gigabyteMailboxResponsePending = false;

                        return true;
                    }
                    default:
                        return false;
                }
            }

            /// <summary>
            /// Verifies that try write port I/O byte.
            /// </summary>
            /// <param name="port">The port used by the operation.</param>
            /// <param name="value">The value to write to the target device or register.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryWritePortIoByte(ushort port, byte value)
            {
                switch (port)
                {
                    case 0x0A04:
                    {
                        _portMailboxCommandLow = value;

                        return true;
                    }
                    case 0x0A05:
                    {
                        _portMailboxCommandMiddle = value;

                        return true;
                    }
                    case 0x0A06:
                    {
                        _portMailboxCommandHigh = value;

                        return true;
                    }
                    case 0x03F4:
                    {
                        if (value != 0xB0)
                        {
                            return false;
                        }

                        _gigabyteMailboxCommandBytes.Clear();

                        _gigabyteMailboxResponsePending = false;

                        return true;
                    }
                    case 0x03F0:
                    {
                        _gigabyteMailboxCommandBytes.Add(value);

                        if (_gigabyteMailboxCommandBytes.Count < 2)
                        {
                            return true;
                        }

                        var command = (ushort)((_gigabyteMailboxCommandBytes[0] << 8) | _gigabyteMailboxCommandBytes[1]);

                        _gigabyteMailboxCommandBytes.Clear();

                        if (!_gigabyteMailboxBytes.TryGetValue(command, out _gigabyteMailboxResponse))
                        {
                            return false;
                        }

                        _gigabyteMailboxResponsePending = true;

                        return true;
                    }
                    default:
                        return false;
                }
            }

            #endregion
        }

        #endregion
    }
}
