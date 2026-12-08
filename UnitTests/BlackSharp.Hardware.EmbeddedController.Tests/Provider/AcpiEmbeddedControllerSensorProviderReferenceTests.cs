// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using System.Globalization;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies model-specific notebook and workstation ACPI embedded controller sensor behavior.
    /// </summary>
    public sealed partial class AcpiEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies the model-specific Clevo temperature layout and enabled fan channels.
        /// </summary>
        /// <param name="model">The notebook model used to select the sensor layout.</param>
        /// <param name="temperatureMode">The expected Clevo temperature layout.</param>
        /// <param name="mask">The expected mask of available fan channels.</param>
        [TestMethod]
        [DataRow("M570RU"  , 1, 0 )]
        [DataRow("W350ST"  , 1, 1 )]
        [DataRow("W840AU"  , 0, 1 )]
        [DataRow("W230SD"  , 2, 1 )]
        [DataRow("P150EM"  , 1, 3 )]
        [DataRow("P775DM3" , 2, 3 )]
        [DataRow("P65xHP"  , 2, 7 )]
        [DataRow("P870KM"  , 2, 11)]
        [DataRow("X170KM-G", 2, 3 )]
        public void ReadSensors_ClevoUsesReferenceTemperatureModeAndFanMask(string model, int temperatureMode, int mask)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.SetWord(0x0A, 3232);
            access.Ec[0x07] = 50;

            foreach (byte register in new byte[] { 0xD0, 0xD2, 0xD4, 0xE0 })
            {
                access.Ec[register]             = 0x03;
                access.Ec[(byte)(register + 1)] = 0xE8;
            }

            // Act
            var readings    = ReadReferenceProfile(access, 0xF0EC0401, "Clevo", model);
            var temperature = readings
                .Where(reading => reading.SensorType == MainboardSensorType.Temperature)
                .ToArray();

            var fans = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan).ToArray();

            // Assert
            Assert.AreEqual(temperatureMode == 0 ? 0 : 1, temperature.Length);

            if (temperatureMode != 0)
            {
                Assert.AreEqual(50.0, temperature[0].Value);
            }

            var expectedChannels = Enumerable.Range(0, 4).Where(channel => (mask & (1 << channel)) != 0).ToArray();

            CollectionAssert.AreEqual(
                expectedChannels.Select(channel => $"ACPI.EC.FAN{channel + 1}").ToArray(),
                fans.Select(fan => fan.SensorID).ToArray());

            foreach (var fan in fans)
            {
                Assert.AreEqual(model.StartsWith("X170") ? 2160.0 : 1966.0, fan.Value);
            }

            if (mask == 11)
            {
                Assert.AreEqual("GPU2", fans.Last().Name);
                Assert.IsFalse(access.EcReads.Any(read => read.Register == 0xD4 || read.Register == 0xD5));
            }
        }

        /// <summary>
        /// Verifies Clevo tachometer boundary values and integer RPM conversion.
        /// </summary>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        /// <param name="available">The expected availability of the sensor reading.</param>
        /// <param name="expected">The expected decoded value or success result.</param>
        [TestMethod]
        [DataRow(0    , true , 0.0   )]
        [DataRow(199  , false, 0.0   )]
        [DataRow(200  , true , 9830.0)]
        [DataRow(65535, true , 30.0  )]
        public void ReadSensors_ClevoPreservesReferenceFanBoundaries(int word, bool available, double expected)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.Ec[0xD0] = (byte)(word >> 8);
            access.Ec[0xD1] = (byte)word;

            // Act
            var readings = ReadReferenceProfile(access, 0xF0EC0401, "Clevo", "W840AU");

            // Assert
            Assert.AreEqual(available ? 1 : 0, readings.Count);

            if (available)
            {
                Assert.AreEqual(expected, readings[0].Value);
            }
        }

        /// <summary>
        /// Verifies that a zero Clevo high byte is retried after reading the low byte.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ClevoRetriesZeroHighByteAfterLowByte()
        {
            // Arrange
            var access = new TestNotebookProfileAccess
            {
                RetryClevoHighByte = true,
            };

            access.Ec[0xD0] = 3;
            access.Ec[0xD1] = 0xE8;

            // Act
            var reading = ReadReferenceProfile(access, 0xF0EC0401, "Clevo", "W840AU").Single();

            // Assert
            Assert.AreEqual(1966.0, reading.Value);
            CollectionAssert.AreEqual(
                new byte[] { 0xD0, 0xD1, 0xD0 },
                access.EcReads.Select(read => read.Register).ToArray());
        }

        /// <summary>
        /// Verifies that Clevo byte temperatures retain valid zero and maximum-byte readings.
        /// </summary>
        /// <param name="temperature">The raw CPU temperature byte.</param>
        [TestMethod]
        [DataRow(0  )]
        [DataRow(255)]
        public void ReadSensors_ClevoByteTemperatureDoesNotInventSentinels(int temperature)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.Ec[7] = (byte)temperature;

            // Act
            var reading = ReadReferenceProfile(access, 0xF0EC0401, "Clevo", "W230SD").Single();

            // Assert
            Assert.AreEqual(MainboardSensorType.Temperature, reading.SensorType);
            Assert.AreEqual((double)temperature            , reading.Value     );
        }

        /// <summary>
        /// Verifies the indexed EC register pair and integer RPM conversion for each ASUS model group.
        /// </summary>
        /// <param name="model">The notebook model used to select the sensor layout.</param>
        /// <param name="index">The low-byte index of the CPU fan register pair.</param>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        /// <param name="expected">The expected decoded value or success result.</param>
        [TestMethod]
        [DataRow("G73JH"  , 0x93, 1000 , 2343.0)]
        [DataRow("G75VW"  , 0x93, 1000 , 2156.0)]
        [DataRow("GL553VD", 0x68, 64535, 934.0 )]
        [DataRow("GL503VM", 0x66, 1000 , 2156.0)]
        [DataRow("GA503RS", 0x66, 1000 , 2156.0)]
        [DataRow("FA506IV", 0x66, 1000 , 2156.0)]
        public void ReadSensors_AsusUsesReferenceIndexedEcMode(string model, int index, int word, double expected)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.SetIndexedWord((byte)index, word);

            // Act
            var reading = ReadReferenceProfile(access, 0xF0EC0975, "ASUSTeK", model).Single();

            // Assert
            Assert.AreEqual(expected  , reading.Value   );
            Assert.AreEqual((uint)word, reading.RawValue);
            Assert.AreEqual("CPU"     , reading.Name    );
            Assert.IsTrue(access.EcReads.All(read =>
                read.Register == 0x46 && read.Flags == MainboardChipRegisterAccessFlags.UseIndexByte));
            Assert.AreEqual((byte)index      , access.EcReads[0].Index);
            Assert.AreEqual((byte)(index + 1), access.EcReads[1].Index);
        }

        /// <summary>
        /// Verifies ASUS mode-specific stopped-fan values and invalid-value handling.
        /// </summary>
        /// <param name="model">The notebook model used to select the sensor layout.</param>
        /// <param name="index">The low-byte index of the CPU fan register pair.</param>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        /// <param name="expected">The expected decoded value or success result.</param>
        [TestMethod]
        [DataRow("G73JH"  , 0x93, 255  , 0.0   )]
        [DataRow("G73JH"  , 0x93, 65535, 35.0  )]
        [DataRow("G75VW"  , 0x93, 0    , 0.0   )]
        [DataRow("GL553VD", 0x68, 65535, 0.0   )]
        [DataRow("GL553VD", 0x68, 0    , 14.0  )]
        [DataRow("GL503VM", 0x66, 65535, 0.0   )]
        [DataRow("GL503VM", 0x66, 255  , 8455.0)]
        public void ReadSensors_AsusUsesModeSpecificZeroAndSentinelRules(
            string model,
            int index,
            int word,
            double expected)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.SetIndexedWord((byte)index, word);

            // Act and assert
            Assert.AreEqual(expected, ReadReferenceProfile(access, 0xF0EC0975, "ASUS", model).Single().Value);
        }

        /// <summary>
        /// Verifies the ASUS indexed I/O port and low/high byte indices for both fans.
        /// </summary>
        /// <param name="model">The notebook model used to select the sensor layout.</param>
        /// <param name="port">The expected indexed I/O port.</param>
        [TestMethod]
        [DataRow("G752V"  , 0x382)]
        [DataRow("GA503QR", 0x382)]
        [DataRow("GA402RJ", 0x8A2)]
        public void ReadSensors_AsusUsesReferenceBramPorts(string model, int port)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.IndexedPorts[new IndexedPort((ushort)port, 0x9C)] = 0xB8;
            access.IndexedPorts[new IndexedPort((ushort)port, 0x9D)] = 0x0B;
            access.IndexedPorts[new IndexedPort((ushort)port, 0x9E)] = 0xA0;
            access.IndexedPorts[new IndexedPort((ushort)port, 0x9F)] = 0x0F;

            // Act
            var readings = ReadReferenceProfile(access, 0xF0EC0975, "ASUS", model);

            // Assert
            CollectionAssert.AreEqual(new[] { 3000.0, 4000.0 }, readings.Select(reading => reading.Value).ToArray());
            Assert.AreEqual(0, access.EcReads.Count      );
            Assert.AreEqual(4, access.ExternalReads.Count);
            Assert.IsTrue(access.ExternalReads.All(read =>
                read.Kind == AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo && read.Register == port));
        }

        /// <summary>
        /// Verifies that invalid ASUS port values do not trigger a different EC access path.
        /// </summary>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        [TestMethod]
        [DataRow(0    )]
        [DataRow(65535)]
        public void ReadSensors_AsusBramRejectsSentinelsWithoutEcFallback(int word)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.IndexedPorts[new IndexedPort(0x382, 0x9C)] = (byte)word;
            access.IndexedPorts[new IndexedPort(0x382, 0x9D)] = (byte)(word >> 8);

            // Act and assert
            Assert.AreEqual(0, ReadReferenceProfile(access, 0xF0EC0975, "ASUS", "G752V").Count);
            Assert.AreEqual(0, access.EcReads.Count                                           );
        }

        /// <summary>
        /// Verifies that a raw profile ID cannot bypass notebook manufacturer and model requirements.
        /// </summary>
        /// <param name="profile">The raw profile identifier supplied by the controller.</param>
        /// <param name="vendor">The manufacturer used for profile selection.</param>
        /// <param name="product">The product identity used for profile selection.</param>
        [TestMethod]
        [DataRow(0xF0EC0401U, "Clevo", "Unknown")]
        [DataRow(0xF0EC0401U, "Other", "P150EM" )]
        [DataRow(0xF0EC0975U, "ASUS" , "Unknown")]
        [DataRow(0xF0EC0975U, "ASUS" , "G614J"  )]
        [DataRow(0xF0EC0975U, "Other", "G75VW"  )]
        public void ReadSensors_ModelDependentProfileNeverGuessesFromRawID(uint profile, string vendor, string product)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            // Act and assert
            Assert.AreEqual(0, ReadReferenceProfile(access, profile, vendor, product).Count);
            Assert.AreEqual(0, access.EcReads.Count                                        );
            Assert.AreEqual(0, access.ExternalReads.Count                                  );
        }

        /// <summary>
        /// Verifies that Clevo model aliases remain restricted to their associated manufacturers.
        /// </summary>
        /// <param name="vendor">The manufacturer used for profile selection.</param>
        /// <param name="model">The notebook model used to select the sensor layout.</param>
        /// <param name="expected">The expected decoded value or success result.</param>
        [TestMethod]
        [DataRow("EUROCOM" , "P5 Pro"  , 1966.0)]
        [DataRow("EUROCOM" , "Sky X4E2", 1966.0)]
        [DataRow("COLORFUL", "X15 AT"  , 2160.0)]
        [DataRow("COLORFUL", "X17 Pro" , 2160.0)]
        public void ReadSensors_ClevoRetainsVendorSpecificAliases(string vendor, string model, double expected)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.Ec[0xD0] = 3;
            access.Ec[0xD1] = 0xE8;

            // Act and assert
            Assert.AreEqual(expected, ReadReferenceProfile(access, 0xF0EC0401, vendor, model).Single().Value);
            access.EcReads.Clear();
            Assert.AreEqual(0, ReadReferenceProfile(access, 0xF0EC0401, "Clevo", model).Count);
            Assert.AreEqual(0, access.EcReads.Count                                          );
        }

        /// <summary>
        /// Verifies that Clevo decikelvin temperatures reject zero but accept the maximum word.
        /// </summary>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        /// <param name="available">The expected availability of the sensor reading.</param>
        [TestMethod]
        [DataRow(0    , false)]
        [DataRow(65535, true )]
        public void ReadSensors_ClevoDeciKelvinRejectsOnlyZero(int word, bool available)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.SetWord(0x0A, word);

            // Act
            var readings = ReadReferenceProfile(access, 0xF0EC0401, "Clevo", "M570RU");

            // Assert
            Assert.AreEqual(available ? 1 : 0, readings.Count);

            if (available)
            {
                Assert.AreEqual(6280.3, readings.Single().Value);
            }
        }

        /// <summary>
        /// Verifies generic EC model selection with optional ASUS profile IDs.
        /// </summary>
        /// <param name="explicitProfile">Whether to supply an explicit ASUS profile ID.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true )]
        public void ReadSensors_NotebookModeWorksWithGenericEcAndOptionalExplicitProfile(bool explicitProfile)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.SetIndexedWord(0x93, 1000);

            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = access,
            };

            if (explicitProfile)
            {
                options.ProfileIDs[0] = 0xF0EC0975;
            }

            // Act
            var readings = CreateProvider().ReadSensors(
                access, new MainboardIdentity("ASUS", "G75VW"), CreateAcpiEmbeddedControllerChip(), options);

            // Assert
            Assert.AreEqual(2156.0, readings.Single().Value);
        }

        /// <summary>
        /// Verifies HP firmware-table address selection and direct little-endian fan readings.
        /// </summary>
        /// <param name="address">The physical firmware-table address populated by the test.</param>
        [TestMethod]
        [DataRow(0xCBED0000U)]
        [DataRow(0xCBEF2000U)]
        public void ReadSensors_HpUsesFirmwareTableAddressAndDirectLittleEndianFan(uint address)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable(address);
            access.SetHpSlot(address, 0, 0, false, 0, 0x20);
            access.BankPorts[new BankRegister(0, 0x20)] = 0xB8;
            access.BankPorts[new BankRegister(0, 0x21)] = 0x0B;

            // Act
            var reading = ReadReferenceProfile(access, 0xF0EC0C01).Single();

            // Assert
            Assert.AreEqual("CPU Fan 0", reading.Name );
            Assert.AreEqual(3000.0     , reading.Value);
            CollectionAssert.AreEqual(new[] { "08FF=00", "08FF=00" }, access.PortWrites.ToArray());

            Assert.IsTrue(access.ExternalReads.Any(read =>
                read.Kind == AcpiEmbeddedControllerExternalAccessKind.MappedMemory
             && (((ulong)read.Profile << 16) | read.Register) == address + 0xDC));
        }

        /// <summary>
        /// Verifies that HP sensor port access requires both locks and releases EC if ISA access is denied.
        /// </summary>
        /// <param name="embeddedControllerAvailable">Whether the EC lock can be acquired.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ReadSensors_HpSkipsPortAccessWhenALockIsUnavailable(bool embeddedControllerAvailable)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();
            var guard  = new TrackingAccessGuard();

            var locks  = new TestEmbeddedControllerAccessLocks
            {
                EmbeddedControllerAvailable = embeddedControllerAvailable,
                EmbeddedControllerGuard     = guard,
                IsaBusAvailable             = false,
            };

            access.CreateHpTable();
            access.SetHpSlot(0xCBED0000, 0, 0, false, 0, 0x20);

            // Act
            var readings = ReadReferenceProfile(access, 0xF0EC0C01, accessLocks: locks);

            // Assert
            Assert.IsEmpty(readings);
            Assert.IsEmpty(access.PortWrites);

            Assert.IsTrue(access.ExternalReads.All(read => read.Kind == AcpiEmbeddedControllerExternalAccessKind.MappedMemory));

            Assert.AreEqual(embeddedControllerAvailable ? 1 : 0, locks.IsaBusAttempts);
            Assert.AreEqual(embeddedControllerAvailable, guard.IsDisposed);
        }

        /// <summary>
        /// Verifies HP SMBus mailbox register order and integer fan-speed conversion.
        /// </summary>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        /// <param name="expected">The expected decoded value or success result.</param>
        [TestMethod]
        [DataRow(0    , 0.0   )]
        [DataRow(1001 , 4675.0)]
        [DataRow(65535, 0.0   )]
        public void ReadSensors_HpUsesSmbusMailboxAndReferenceFanDivisor(int word, double expected)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable();
            access.SetHpSlot(0xCBED0000, 1, 0, true, 0x2D, 0x30);
            access.Smbus[new SmbusRegister(0x2D, 0x30)] = (byte)word;
            access.Smbus[new SmbusRegister(0x2D, 0x31)] = (byte)(word >> 8);

            // Act
            var reading = ReadReferenceProfile(access, 0xF0EC0C01).Single();

            // Assert
            Assert.AreEqual("CPU Fan 1", reading.Name );
            Assert.AreEqual(expected   , reading.Value);

            CollectionAssert.AreEqual(new[]
            {
                "08FF=00", "08E5=2D", "08FF=00", "08E8=30", "08FF=00", "08E7=01",
                "08FF=00", "08E6=01", "08FF=00", "08F0=01", "08FF=00", "08FF=00",
                "08FF=00", "08E5=2D", "08FF=00", "08E8=31", "08FF=00", "08E7=01",
                "08FF=00", "08E6=01", "08FF=00", "08F0=01", "08FF=00", "08FF=00",
            }, access.PortWrites.ToArray());
        }

        /// <summary>
        /// Verifies that the signed HP temperature adjustment applies only to SMBus readings.
        /// </summary>
        [TestMethod]
        public void ReadSensors_HpAppliesSignedOffsetOnlyToSmbusTemperature()
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable();
            access.SetHpSlot(0xCBED0000, 13, 1, true, 0x2D, 0x40);
            access.SetHpSlot(0xCBED0000, 15, 1, false, 0, 0x50);
            access.Smbus[new SmbusRegister(0x2D, 0x40)] = 70;
            access.BankPorts[new BankRegister(3, 0x84)] = 0xF6;
            access.BankPorts[new BankRegister(0, 0x50)] = 25;

            // Act
            var readings = ReadReferenceProfile(access, 0xF0EC0C01);

            // Assert
            CollectionAssert.AreEqual(new[] { 60.0, 25.0 }, readings.Select(reading => reading.Value).ToArray());
            CollectionAssert.AreEqual(
                new[] { "CPU 0 Temperature", "System Ambient Temperature" },
                readings.Select(reading => reading.Name).ToArray());
        }

        /// <summary>
        /// Verifies that the HP Z440 names match the firmware slot order.
        /// Checks that existing readings follow the active culture.
        /// </summary>
        [TestMethod]
        public void ReadSensors_HpLocalizesNamesInFirmwareSlotOrder()
        {
            // Arrange
            var access          = new TestNotebookProfileAccess();
            var previousCulture = HardwareLocalization.Culture;

            access.CreateHpTable();

            // Populate each slot with a direct register reading. Write both bytes for the fan slots.
            for (uint slot = 0; slot < 16; ++slot)
            {
                var register = (byte)(0x20 + slot * 2);
                var isFan    = slot < 13;

                access.SetHpSlot(0xCBED0000, slot, isFan ? (byte)0 : (byte)1, false, 0, register);
                access.BankPorts[new BankRegister(0, register)] = (byte)(30 + slot);

                if (isFan)
                {
                    access.BankPorts[new BankRegister(0, (byte)(register + 1))] = 1;
                }
            }

            try
            {
                // Act
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");
                var readings = ReadReferenceProfile(access, 0xF0EC0C01);

                // Assert
                CollectionAssert.AreEqual(
                    new[]
                    {
                        "CPU-Lüfter 0",
                        "CPU-Lüfter 1",
                        "Hinterer Gehäuselüfter 0",
                        "Hinterer Gehäuselüfter 1",
                        "Vorderer Gehäuselüfter 0",
                        "Vorderer Gehäuselüfter 1",
                        "Arbeitsspeicherlüfter 0",
                        "Arbeitsspeicherlüfter 1",
                        "Arbeitsspeicherlüfter 2",
                        "Arbeitsspeicherlüfter 3",
                        "Zusatzlüfter",
                        "CPU 0: Flüssigkühlungspumpe",
                        "CPU 1: Flüssigkühlungspumpe",
                        "CPU 0: Temperatur",
                        "CPU 1: Temperatur",
                        "Systemumgebungstemperatur",
                    },
                    readings.Select(reading => reading.Name).ToArray());

                // Act
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("en-US");

                // Assert
                Assert.AreEqual("System Ambient Temperature", readings[15].Name);
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies that an incomplete HP firmware table prevents sensor port writes.
        /// </summary>
        [TestMethod]
        public void ReadSensors_HpRejectsIncompleteFirmwareBeforePortWrites()
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable();
            access.SetHpSlot(0xCBED0000, 0, 0, false, 0, 0x20);
            access.Memory.Remove(0xCBED00DC);

            // Act and assert
            Assert.AreEqual(0, ReadReferenceProfile(access, 0xF0EC0C01).Count);
            Assert.AreEqual(0, access.PortWrites.Count                       );
        }

        /// <summary>
        /// Verifies that direct HP fan values are not interpreted using SMBus sentinel rules.
        /// </summary>
        /// <param name="word">The raw fan or temperature word supplied by the test access.</param>
        [TestMethod]
        [DataRow(0    )]
        [DataRow(65535)]
        public void ReadSensors_HpDirectFanDoesNotApplySmbusSentinels(int word)
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable();
            access.SetHpSlot(0xCBED0000, 0, 0, false, 0, 0x20);
            access.BankPorts[new BankRegister(0, 0x20)] = (byte)word;
            access.BankPorts[new BankRegister(0, 0x21)] = (byte)(word >> 8);

            // Act and assert
            Assert.AreEqual((double)word, ReadReferenceProfile(access, 0xF0EC0C01).Single().Value);
        }

        /// <summary>
        /// Verifies that an unreadable primary HP header does not select the fallback table.
        /// </summary>
        [TestMethod]
        public void ReadSensors_HpFailedPrimaryHeaderDoesNotGuessFallback()
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable(0xCBEF2000);
            access.Memory.Remove(0xCBED0002);

            // Act and assert
            Assert.AreEqual(0, ReadReferenceProfile(access, 0xF0EC0C01).Count);
            Assert.AreEqual(0, access.PortWrites.Count                       );
            Assert.IsTrue(access.ExternalReads.All(read => read.Profile == 0xCBED));
        }

        /// <summary>
        /// Verifies that unknown HP sensor types and incomplete fan words are not published.
        /// </summary>
        [TestMethod]
        public void ReadSensors_HpSkipsUnknownTypesAndIncompleteSensorWords()
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.CreateHpTable();
            // Act and assert
            Assert.AreEqual(0, ReadReferenceProfile(access, 0xF0EC0C01).Count);
            Assert.AreEqual(0, access.PortWrites.Count                       );

            access.SetHpSlot(0xCBED0000, 0, 0, false, 0, 0x20);
            access.BankPorts[new BankRegister(0, 0x20)] = 1;
            Assert.AreEqual(0, ReadReferenceProfile(access, 0xF0EC0C01).Count);
        }

        /// <summary>
        /// Verifies that failed or unfinished HP mailbox transactions do not publish stale data.
        /// </summary>
        /// <param name="busy">Whether the mailbox stays busy.</param>
        [TestMethod]
        [DataRow(true )]
        [DataRow(false)]
        public void ReadSensors_HpRejectsBusyOrFailedMailbox(bool busy)
        {
            // Arrange
            var delay  = new RecordedMailboxPollDelay();

            var access = new TestNotebookProfileAccess
            {
                MailboxBusy    = busy,
                FailPortWrites = !busy,
            };

            access.CreateHpTable();
            access.SetHpSlot(0xCBED0000, 0, 0, true, 0x2D, 0x30);
            access.Smbus[new SmbusRegister(0x2D, 0x30)] = 0xB8;

            // Act
            var readings = ReadReferenceProfile(access, 0xF0EC0C01, hpMailboxPollDelay: delay);

            // Assert
            int expectedPolls = busy ? 200 : 0;

            Assert.IsEmpty(readings);

            Assert.AreEqual(expectedPolls, access.ExternalReads.Count(read =>
                read.Kind == AcpiEmbeddedControllerExternalAccessKind.PortIo && read.Register == 0x8F0));
            Assert.AreEqual(expectedPolls, delay.Intervals.Count);

            Assert.IsTrue(delay.Intervals.All(interval => interval == 1));
            Assert.IsFalse(access.ExternalReads.Any(read =>
                read.Kind == AcpiEmbeddedControllerExternalAccessKind.PortIo && read.Register == 0x8E8));
        }

        /// <summary>
        /// Verifies that composite external access preserves complete Toshiba fan replies.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ToshibaUsesCompleteAvailableRepliesThroughComposite()
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.ToshibaRpm[0] = 0;
            access.ToshibaRpm[1] = 4200;

            var chip    = CreateAcpiEmbeddedControllerChip(0xF0EC0A00);
            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = new CompositeAcpiEmbeddedControllerExternalAccess(access),
            };

            // Act
            var readings = CreateProvider().ReadSensors(
                access, MainboardIdentity.Empty, chip, options);

            // Assert
            CollectionAssert.AreEqual(new[] { 0.0, 4200.0 }, readings.Select(reading => reading.Value).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0, 1 }, access.ToshibaRequests.ToArray());
            Assert.IsTrue(readings.All(reading => reading.Name == "CPU"));
            Assert.AreEqual(0, access.EcReads.Count      );
            Assert.AreEqual(0, access.ExternalReads.Count);
        }

        /// <summary>
        /// Verifies the Toshiba command size, field offsets and initialized request values.
        /// </summary>
        [TestMethod]
        public void ToshibaRequestMatchesReferenceBufferLayout()
        {
            // Act
            var request = WindowsToshibaTvalzFanAccess.CreateFanRequest(1);

            // Assert
            Assert.AreEqual(24, Marshal.SizeOf<ToshibaTvalzCommand>());
            Assert.AreEqual(8, Marshal.OffsetOf<ToshibaTvalzCommand>(nameof(ToshibaTvalzCommand.Rpm)).ToInt32());
            Assert.AreEqual(12, Marshal.OffsetOf<ToshibaTvalzCommand>(nameof(ToshibaTvalzCommand.Available)).ToInt32());
            Assert.AreEqual(20, Marshal.OffsetOf<ToshibaTvalzCommand>(nameof(ToshibaTvalzCommand.FanIndex)).ToInt32());
            Assert.AreEqual(0xFE00U, request.Command);
            Assert.AreEqual(0xA2U, request.Function);
            Assert.AreEqual(1U, request.Available);
            Assert.AreEqual(1U, request.FanIndex);
            Assert.AreEqual(0U, request.Rpm);
            Assert.AreEqual(0U, request.Reserved);
        }

        /// <summary>
        /// Verifies that an unavailable Toshiba fan does not suppress another available fan slot.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ToshibaSkipsOnlyUnavailableSlot()
        {
            // Arrange
            var access = new TestNotebookProfileAccess();

            access.ToshibaRpm[1] = 4500;

            // Act
            var reading = ReadReferenceProfile(access, 0xF0EC0A00).Single();

            // Assert
            Assert.AreEqual("ACPI.EC.FAN2", reading.SensorID);
            Assert.AreEqual(4500.0        , reading.Value   );
            Assert.IsFalse(new WindowsToshibaTvalzFanAccess().TryReadFan(2, out _));
        }

        /// <summary>
        /// Verifies the Toshiba response length and low-word availability requirement.
        /// </summary>
        /// <param name="size">The response length reported by the native call.</param>
        /// <param name="available">The availability DWORD returned by the device.</param>
        /// <param name="expected">The expected decoded value or success result.</param>
        [TestMethod]
        [DataRow(24U, 1U      , true )]
        [DataRow(23U, 1U      , false)]
        [DataRow(24U, 0U      , false)]
        [DataRow(24U, 0x10000U, false)]
        public void ToshibaReplyRequiresFullBufferAndLowWordAvailability(uint size, uint available, bool expected)
        {
            // Arrange
            var reply = new ToshibaTvalzCommand
            {
                Available = available,
                Rpm       = 0xFFFF0BB8,
            };

            // Act and assert
            Assert.AreEqual(expected, WindowsToshibaTvalzFanAccess.TryDecodeFanReply(reply, size, out var rpm));
            Assert.AreEqual(expected ? (ushort)3000 : (ushort)0, rpm);
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads one ACPI EC profile using the supplied test transport and mainboard identity.
        /// </summary>
        /// <param name="access">The test register and external access implementation.</param>
        /// <param name="profile">The raw profile identifier supplied by the controller.</param>
        /// <param name="vendor">The manufacturer used for profile selection.</param>
        /// <param name="product">The product identity used for profile selection.</param>
        /// <param name="accessLocks">Optional test locks for register sequences.</param>
        /// <param name="hpMailboxPollDelay">The optional wait implementation for HP mailbox polling.</param>
        /// <returns>The sensor readings returned by the selected profile.</returns>
        private static IReadOnlyList<MainboardSensorReading> ReadReferenceProfile(
            TestNotebookProfileAccess access,
            uint profile,
            string vendor = "",
            string product = "",
            IEmbeddedControllerAccessLocks accessLocks = null,
            IEmbeddedControllerPollDelay hpMailboxPollDelay = null)
        {
            var options = new EmbeddedControllerReaderOptions
            {
                ExternalAccess = access,
            };

            var provider = new AcpiEmbeddedControllerSensorProvider(
                accessLocks ?? new TestEmbeddedControllerAccessLocks(), hpMailboxPollDelay);

            return provider.ReadSensors(
                access,
                new MainboardIdentity(vendor, product),
                CreateAcpiEmbeddedControllerChip(profile),
                options);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Records the intervals requested by mailbox polling.
        /// </summary>
        private sealed class RecordedMailboxPollDelay : IEmbeddedControllerPollDelay
        {
            #region Properties

            /// <summary>
            /// Gets the requested wait intervals in milliseconds.
            /// </summary>
            public List<int> Intervals { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Wait(int milliseconds)
            {
                Intervals.Add(milliseconds);
            }

            #endregion
        }

        /// <summary>
        /// Identifies a fixture indexed port register.
        /// </summary>
        private readonly record struct IndexedPort
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a fixture indexed port register.
            /// </summary>
            /// <param name="port">The index port.</param>
            /// <param name="index">The register index.</param>
            public IndexedPort(ushort port, byte index)
            {
                Port  = port;
                Index = index;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the index port.
            /// </summary>
            public ushort Port { get; }

            /// <summary>
            /// Gets the register index.
            /// </summary>
            public byte Index { get; }

            #endregion
        }

        /// <summary>
        /// Identifies a fixture register in one EC bank.
        /// </summary>
        private readonly record struct BankRegister
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a fixture register in one EC bank.
            /// </summary>
            /// <param name="bank">The register bank.</param>
            /// <param name="register">The register index.</param>
            public BankRegister(byte bank, byte register)
            {
                Bank     = bank;
                Register = register;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the register bank.
            /// </summary>
            public byte Bank { get; }

            /// <summary>
            /// Gets the register index.
            /// </summary>
            public byte Register { get; }

            #endregion
        }

        /// <summary>
        /// Identifies a fixture SMBus register.
        /// </summary>
        private readonly record struct SmbusRegister
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a fixture SMBus register.
            /// </summary>
            /// <param name="address">The SMBus device address.</param>
            /// <param name="register">The register index.</param>
            public SmbusRegister(byte address, byte register)
            {
                Address  = address;
                Register = register;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the SMBus device address.
            /// </summary>
            public byte Address { get; }

            /// <summary>
            /// Gets the register index.
            /// </summary>
            public byte Register { get; }

            #endregion
        }

        /// <summary>
        /// Records a fixture embedded-controller read.
        /// </summary>
        private readonly struct EcRead
        {
            #region Constructor

            /// <summary>
            /// Creates a value that records a fixture embedded-controller read.
            /// </summary>
            /// <param name="register">The requested register.</param>
            /// <param name="index">The requested index.</param>
            /// <param name="flags">The access flags.</param>
            public EcRead(byte register, byte index, MainboardChipRegisterAccessFlags flags)
            {
                Register = register;
                Index    = index;
                Flags    = flags;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the requested register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the requested index.
            /// </summary>
            public byte Index { get; }

            /// <summary>
            /// Gets the access flags.
            /// </summary>
            public MainboardChipRegisterAccessFlags Flags { get; }

            #endregion
        }

        /// <summary>
        /// Records a fixture auxiliary-controller read.
        /// </summary>
        private readonly struct ExternalRead
        {
            #region Constructor

            /// <summary>
            /// Creates a value that records a fixture auxiliary-controller read.
            /// </summary>
            /// <param name="kind">The access kind.</param>
            /// <param name="profile">The external access profile identifier.</param>
            /// <param name="register">The requested register.</param>
            /// <param name="index">The requested index.</param>
            public ExternalRead(AcpiEmbeddedControllerExternalAccessKind kind, uint profile, ushort register, byte index)
            {
                Kind     = kind;
                Profile  = profile;
                Register = register;
                Index    = index;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the access kind.
            /// </summary>
            public AcpiEmbeddedControllerExternalAccessKind Kind { get; }

            /// <summary>
            /// Gets the external access profile identifier.
            /// </summary>
            public uint Profile { get; }

            /// <summary>
            /// Gets the requested register.
            /// </summary>
            public ushort Register { get; }

            /// <summary>
            /// Gets the requested index.
            /// </summary>
            public byte Index { get; }

            #endregion
        }

        /// <summary>
        /// Records whether an acquired EC scope was released.
        /// </summary>
        private sealed class TrackingAccessGuard : IDisposable
        {
            #region Properties

            /// <summary>
            /// Gets whether the scope has been disposed.
            /// </summary>
            public bool IsDisposed { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
                IsDisposed = true;
            }

            #endregion
        }

        /// <summary>
        /// Provides simulated notebook EC reads, including HP mailbox data and Toshiba fan replies.
        /// </summary>
        private sealed class TestNotebookProfileAccess :
            IMainboardChipAccess, IAcpiEmbeddedControllerExternalAccess, IToshibaTvalzFanAccess
        {
            #region Fields

            /// <summary>
            /// Stores the currently selected HP register bank.
            /// </summary>
            private byte _bank;

            /// <summary>
            /// Stores the SMBus device address selected by the mailbox.
            /// </summary>
            private byte _smbusAddress;

            /// <summary>
            /// Stores the SMBus register selected by the mailbox.
            /// </summary>
            private byte _smbusRegister;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the direct EC register values.
            /// </summary>
            public Dictionary<byte, byte> Ec { get; } = new();

            /// <summary>
            /// Gets the indexed EC register values.
            /// </summary>
            public Dictionary<byte, byte> IndexedEc { get; } = new();

            /// <summary>
            /// Gets the indexed I/O port values.
            /// </summary>
            public Dictionary<IndexedPort, byte> IndexedPorts { get; } = new();

            /// <summary>
            /// Gets the physical-memory bytes supplied by the firmware table.
            /// </summary>
            public Dictionary<uint, byte> Memory { get; } = new();

            /// <summary>
            /// Gets the banked HP register values.
            /// </summary>
            public Dictionary<BankRegister, byte> BankPorts { get; } = new();

            /// <summary>
            /// Gets the SMBus response bytes by device address and register.
            /// </summary>
            public Dictionary<SmbusRegister, byte> Smbus { get; } = new();

            /// <summary>
            /// Gets the available Toshiba fan speeds by slot.
            /// </summary>
            public Dictionary<byte, ushort> ToshibaRpm { get; } = new();

            /// <summary>
            /// Gets the Toshiba fan slots requested by the provider.
            /// </summary>
            public List<byte> ToshibaRequests { get; } = new();

            /// <summary>
            /// Gets the EC register requests recorded by the test access.
            /// </summary>
            public List<EcRead> EcReads { get; } = new();

            /// <summary>
            /// Gets the external byte requests recorded by the test access.
            /// </summary>
            public List<ExternalRead> ExternalReads { get; } = new();

            /// <summary>
            /// Gets the ordered port-write log.
            /// </summary>
            public List<string> PortWrites { get; } = new();

            /// <summary>
            /// Gets or sets whether the next Clevo high-byte read returns zero.
            /// </summary>
            public bool RetryClevoHighByte { get; set; }

            /// <summary>
            /// Gets or sets whether the HP mailbox remains busy.
            /// </summary>
            public bool MailboxBusy { get; set; }

            /// <summary>
            /// Gets or sets whether HP port writes fail.
            /// </summary>
            public bool FailPortWrites { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Sets a little-endian word in the direct EC register table.
            /// </summary>
            /// <param name="register">The low-byte register index.</param>
            /// <param name="word">The word whose low and high bytes are stored.</param>
            public void SetWord(byte register, int word)
            {
                Ec[register]             = (byte)word;
                Ec[(byte)(register + 1)] = (byte)(word >> 8);
            }

            /// <summary>
            /// Sets a little-endian word in the indexed EC register table.
            /// </summary>
            /// <param name="index">The low-byte index.</param>
            /// <param name="word">The word whose low and high bytes are stored.</param>
            public void SetIndexedWord(byte index, int word)
            {
                IndexedEc[index]             = (byte)word;
                IndexedEc[(byte)(index + 1)] = (byte)(word >> 8);
            }

            /// <summary>
            /// Creates a complete HP firmware table with all sensor slots initially disabled.
            /// </summary>
            /// <param name="address">The physical address at which the table is placed.</param>
            public void CreateHpTable(uint address = 0xCBED0000)
            {
                for (uint offset = 0; offset < 4; offset++)
                {
                    Memory[0xCBED0000 + offset] = 0;
                }

                for (uint offset = 0; offset < 0xDD; offset++)
                {
                    Memory[address + offset] = 0;
                }

                Memory[address] = 1;

                for (uint slot = 0; slot < 16; slot++)
                {
                    Memory[address + 0x7D + slot * 6] = 0xFF;
                }
            }

            /// <summary>
            /// Populates the sensor type and access fields of one HP firmware-table slot.
            /// </summary>
            /// <param name="address">The physical base address of the firmware table.</param>
            /// <param name="slot">The zero-based sensor slot.</param>
            /// <param name="type">The firmware sensor type: zero for a fan or one for a temperature.</param>
            /// <param name="smbus">Whether the sensor uses SMBus access.</param>
            /// <param name="device">The SMBus device address.</param>
            /// <param name="register">The first sensor register.</param>
            public void SetHpSlot(uint address, uint slot, byte type, bool smbus, byte device, byte register)
            {
                var offset         = address + 0x7D + slot * 6;
                Memory[offset]     = type;
                Memory[offset + 1] = smbus ? (byte)1 : (byte)0;
                Memory[offset + 2] = device;
                Memory[offset + 3] = register;
            }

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

                EcReads.Add(new EcRead(registerIndex, bank, flags));

                if (RetryClevoHighByte && registerIndex == 0xD0)
                {
                    RetryClevoHighByte = false;

                    value = 0;
                    return true;
                }

                // Missing registers are failures, not invented zero values.
                value = flags == MainboardChipRegisterAccessFlags.UseIndexByte ? IndexedEc[bank] : Ec[registerIndex];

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

                Assert.Fail("Sensor reads must not write ordinary EC registers.");

                return true;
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
                ExternalReads.Add(new ExternalRead(accessKind, profileID, register, index));

                value = 0;

                switch (accessKind)
                {
                    case AcpiEmbeddedControllerExternalAccessKind.MappedMemory:
                        return Memory.TryGetValue((profileID << 16) | register | index, out value);
                    case AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo:
                        return IndexedPorts.TryGetValue(new IndexedPort(register, index), out value);
                    case AcpiEmbeddedControllerExternalAccessKind.PortIo:
                        if (register == 0x8F0)
                        {
                            value = MailboxBusy ? (byte)1 : (byte)0;

                            return true;
                        }

                        return register == 0x8E8
                            ? Smbus.TryGetValue(new SmbusRegister(_smbusAddress, _smbusRegister), out value)
                            : BankPorts.TryGetValue(new BankRegister(_bank, (byte)(register - 0x800)), out value);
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
                if (accessKind != AcpiEmbeddedControllerExternalAccessKind.PortIo || FailPortWrites)
                {
                    return false;
                }

                PortWrites.Add($"{register:X4}={value:X2}");

                if (register == 0x8FF)
                {
                    _bank = value;
                }

                if (register == 0x8E5)
                {
                    _smbusAddress = value;
                }

                if (register == 0x8E8)
                {
                    _smbusRegister = value;
                }
                return true;
            }

            /// <inheritdoc/>
            public bool TryReadFan(byte fanIndex, out ushort rpm)
            {
                ToshibaRequests.Add(fanIndex);

                return ToshibaRpm.TryGetValue(fanIndex, out rpm);
            }

            #endregion
        }

        #endregion
    }
}
