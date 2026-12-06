// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Identity;
using System.Globalization;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Reader
{
    /// <summary>
    /// Verifies IPMI reading conversion, repository consistency and sensor lifecycle behavior.
    /// </summary>
    [TestClass]
    public sealed class IPMIReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies signed ten-bit coefficients and signed four-bit decimal exponents.
        /// </summary>
        [TestMethod]
        public void SignedCoefficientsAndExponentsFollowTheSDRFormula()
        {
            // Arrange
            var record = IPMITestTransport.CreateRecord(1, 3, format: 2, multiplier: -10,
                offset: -20, resultExponent: -1, offsetExponent: 1);

            // Act
            var parsed = IPMISensorDecoder.TryParse(record, out var descriptor);
            var converted = IPMISensorDecoder.TryConvert(descriptor, 254, out var value);

            // Assert
            Assert.IsTrue(parsed);
            Assert.IsTrue(converted);

            Assert.AreEqual(-18d, value, 0.00001);
        }

        /// <summary>
        /// Verifies unsigned, ones-complement and twos-complement representations of 255.
        /// </summary>
        /// <param name="format">The SDR's numeric representation code.</param>
        /// <param name="expected">The expected converted value.</param>
        [TestMethod]
        [DataRow((byte)0, 255d)]
        [DataRow((byte)1, 0d)]
        [DataRow((byte)2, -1d)]
        public void RawSignednessUsesTheAdvertisedRepresentation(byte format, double expected)
        {
            // Arrange
            var record = IPMITestTransport.CreateRecord(1, 3, format: format);
            Assert.IsTrue(IPMISensorDecoder.TryParse(record, out var descriptor));

            // Act
            var valid = IPMISensorDecoder.TryConvert(descriptor, 255, out var value);

            // Assert
            Assert.IsTrue(valid);

            Assert.AreEqual(expected, value);
        }

        /// <summary>
        /// Verifies the converted values for the selected non-linear SDR functions.
        /// </summary>
        /// <param name="function">The SDR's linearization function code.</param>
        /// <param name="raw">The raw sensor reading.</param>
        /// <param name="expected">The expected value after applying the conversion function.</param>
        [TestMethod]
        [DataRow((byte)7, (byte)4, 0.25)]
        [DataRow((byte)8, (byte)4, 16d)]
        [DataRow((byte)9, (byte)3, 27d)]
        [DataRow((byte)10, (byte)9, 3d)]
        [DataRow((byte)11, (byte)27, 3d)]
        public void StandardLinearizationsAreAppliedAfterScaling(byte function, byte raw, double expected)
        {
            // Arrange
            var record = IPMITestTransport.CreateRecord(1, 3, linearization: function);
            Assert.IsTrue(IPMISensorDecoder.TryParse(record, out var descriptor));

            // Act
            var valid = IPMISensorDecoder.TryConvert(descriptor, raw, out var value);

            // Assert
            Assert.IsTrue(valid);

            Assert.AreEqual(expected, value, 0.00001);
        }

        /// <summary>
        /// Verifies Fahrenheit and Kelvin readings are normalized to Celsius.
        /// </summary>
        [TestMethod]
        public void FahrenheitAndKelvinReadingsAreNormalizedToCelsius()
        {
            // Arrange
            Assert.IsTrue(IPMISensorDecoder.TryParse(IPMITestTransport.CreateRecord(1, 3, unit: 2), out var fahrenheit));
            Assert.IsTrue(IPMISensorDecoder.TryParse(IPMITestTransport.CreateRecord(2, 4, unit: 3, multiplier: 3), out var kelvin));

            // Act
            Assert.IsTrue(IPMISensorDecoder.TryConvert(fahrenheit, 212, out var boilingPoint));
            Assert.IsTrue(IPMISensorDecoder.TryConvert(kelvin, 100, out var ambient));

            // Assert
            Assert.AreEqual(100d, boilingPoint, 0.0001);
            Assert.AreEqual(26.85d, ambient, 0.0001);
            Assert.AreEqual(HardwareUnits.Celsius, fahrenheit.Unit);
        }

        /// <summary>
        /// Verifies the specified character count for Unicode, BCD-plus and packed six-bit names.
        /// </summary>
        /// <param name="code">The SDR name's encoding/character-count byte.</param>
        /// <param name="hex">The encoded name bytes as hexadecimal text.</param>
        /// <param name="expected">The decoded sensor name.</param>
        [TestMethod]
        [DataRow((byte)0x84, "29DCA6", "IPMI")]
        [DataRow((byte)0x44, "2143", "1234")]
        [DataRow((byte)0x02, "41004200", "AB")]
        public void EncodedNamesUseCharacterCountsRatherThanByteCounts(byte code, string hex, string expected)
        {
            // Arrange
            var data = Enumerable.Range(0, hex.Length / 2)
                .Select(index => Convert.ToByte(hex.Substring(index * 2, 2), 16)).ToArray();

            var record = IPMITestTransport.CreateRecord(1, 3, name: string.Empty);

            Array.Resize(ref record, 48 + data.Length);
            record[4] = (byte)(record.Length - 5);
            record[47] = code;

            Buffer.BlockCopy(data, 0, record, 48, data.Length);

            // Act
            var parsed = IPMISensorDecoder.TryParse(record, out var descriptor);

            // Assert
            Assert.IsTrue(parsed);

            Assert.AreEqual(expected, descriptor.Name);
        }

        /// <summary>
        /// Verifies percentage flags take precedence over a firmware base-unit field.
        /// </summary>
        [TestMethod]
        public void PercentageReadingsAreNotConvertedAsTemperature()
        {
            // Arrange
            var record = IPMITestTransport.CreateRecord(1, 3, unit: 2);
            record[20] |= 1;
            Assert.IsTrue(IPMISensorDecoder.TryParse(record, out var descriptor));

            // Act
            var valid = IPMISensorDecoder.TryConvert(descriptor, 50, out var value);

            // Assert
            Assert.IsTrue(valid);

            Assert.AreEqual(50d, value);
            Assert.AreEqual(HardwareUnits.Percent, descriptor.Unit);
        }

        /// <summary>
        /// Verifies rejection of malformed or unsupported SDR fields.
        /// </summary>
        /// <param name="offset">The byte offset to replace in the synthetic SDR.</param>
        /// <param name="replacement">The value that makes the selected field invalid or unsupported.</param>
        [TestMethod]
        [DataRow(3, (byte)2)]
        [DataRow(5, (byte)0x30)]
        [DataRow(6, (byte)0x10)]
        [DataRow(20, (byte)0xC0)]
        [DataRow(20, (byte)0x08)]
        [DataRow(23, (byte)0x70)]
        [DataRow(47, (byte)0xDF)]
        public void UnsupportedRecordsAreRejected(int offset, byte replacement)
        {
            // Arrange
            var record = IPMITestTransport.CreateRecord(1, 3);
            record[offset] = replacement;

            // Act
            var parsed = IPMISensorDecoder.TryParse(record, out _);

            // Assert
            Assert.IsFalse(parsed);
        }

        /// <summary>
        /// Verifies re-reservation after cancellation with fragmented record reads.
        /// </summary>
        [TestMethod]
        public void InventoryRetriesCancelledReservationsAndSmallFragments()
        {
            // Arrange
            var transport = new IPMITestTransport
            {
                CancelReservationOnce = true,
                MaximumFragmentLength = 8,
            };

            var reader = new IPMIReader(transport, new IPMIHardwareProviderOptions());

            // Act
            var initialized = reader.TryInitialize(out var identity);

            // Assert
            Assert.IsTrue(initialized);

            Assert.AreEqual(11, identity.Length);

            Assert.HasCount(1, reader.Descriptors);

            Assert.AreEqual(2, transport.Reservations);

            Assert.IsTrue(transport.FragmentReads > 5);
        }

        /// <summary>
        /// Verifies initialization from whole-record reads when reservation support is absent.
        /// </summary>
        [TestMethod]
        public void InventorySupportsWholeRecordReadsWithoutReservations()
        {
            // Arrange
            var transport = new IPMITestTransport
            {
                SupportsReservation = false,
                MaximumFragmentLength = 64,
            };

            var reader = new IPMIReader(transport, new IPMIHardwareProviderOptions());

            // Act
            var initialized = reader.TryInitialize(out _);

            // Assert
            Assert.IsTrue(initialized);

            Assert.HasCount(1, reader.Descriptors);

            Assert.AreEqual(2, transport.FragmentReads);
        }

        /// <summary>
        /// Verifies that a transport failure stops further sensor requests during one refresh.
        /// Checks successful readings after transport recovery.
        /// </summary>
        [TestMethod]
        public void ATransportFailureStopsFurtherRequestsForTheRefresh()
        {
            // Arrange
            var transport = new IPMITestTransport();
            transport.Records.Add(IPMITestTransport.CreateRecord(2, 4));
            transport.Records.Add(IPMITestTransport.CreateRecord(3, 5));

            var hardware = new IPMIHardwareProvider(transport, new IPMIHardwareProviderOptions
            {
                SensorLifecycleOptions = new SensorLifecycleOptions { MissingValueRemovalThreshold = 0 },
            }, MainboardIdentity.Empty).DiscoverHardware().Single();

            transport.FailTransport = true;

            var previousCalls = transport.Calls;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(previousCalls + 1, transport.Calls);

            Assert.HasCount(3, hardware.Sensors);

            Assert.IsTrue(hardware.Sensors.All(sensor => sensor.Value == null));

            // Arrange
            transport.FailTransport = false;

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.Sensors.All(sensor => sensor.Value == 42));
        }

        /// <summary>
        /// Verifies unchanged inventory reuse and stable sensor identity across record reordering.
        /// </summary>
        [TestMethod]
        public void PublishedSensorsRemainStableWhenRepositoryOrderChanges()
        {
            // Arrange
            var transport = new IPMITestTransport();

            transport.Records.Add(IPMITestTransport.CreateRecord(2, 7, unit: 18, multiplier: 100));

            var provider = new IPMIHardwareProvider(transport, new IPMIHardwareProviderOptions
            {
                RepositoryRefreshInterval = TimeSpan.Zero,
            }, new MainboardIdentity("Vendor", "Board"));

            var hardware = provider.DiscoverHardware().Single();

            var sensors = hardware.Sensors.ToDictionary(sensor => sensor.ID);
            var fragmentCount = transport.FragmentReads;

            // Act
            hardware.Refresh();

            // Assert: ordinary refreshes reuse the SDR inventory.
            Assert.AreEqual(fragmentCount, transport.FragmentReads);

            // Arrange
            transport.Records.Reverse();

            ++transport.Generation;

            transport.Reading = 50;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual("Board", hardware.Name);

            Assert.HasCount(2, hardware.Sensors);

            Assert.IsEmpty(hardware.Controls);

            // Check each published sensor reuses its instance with the expected converted value.
            foreach (var sensor in hardware.Sensors)
            {
                Assert.AreSame(sensors[sensor.ID], sensor);

                Assert.AreEqual(sensor.Unit == HardwareUnits.Celsius ? 50d : 5000d, sensor.Value);
            }
        }

        /// <summary>
        /// Verifies that the BMC firmware label follows the active culture.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void ExistingIPMISensorAndInformationFollowTheHardwareCulture()
        {
            // Arrange
            var transport       = new IPMITestTransport();
            var previousCulture = HardwareLocalization.Culture;

            transport.Records.Clear();
            transport.Records.Add(IPMITestTransport.CreateRecord(1, 3, name: string.Empty));

            try
            {
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("en-US");

                var provider = new IPMIHardwareProvider(transport, new IPMIHardwareProviderOptions(), MainboardIdentity.Empty);
                var hardware = provider.DiscoverHardware().Single();
                var sensor   = hardware.Sensors.Single();
                var firmware = hardware.Information[0];
                var name     = sensor.Name;

                // Act
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");

                // Assert
                Assert.AreEqual("Sensor 3", name);
                Assert.AreEqual("Sensor 3", sensor.Name);

                Assert.AreSame(sensor, hardware.Sensors.Single());

                Assert.AreEqual(42d, sensor.Value);
                Assert.AreEqual("Firmware Version", firmware.Name);
                Assert.AreEqual("Firmwareversion", hardware.Information[0].Name);
                Assert.AreEqual(firmware.ID, hardware.Information[0].ID);
                Assert.AreEqual(firmware.Value, hardware.Information[0].Value);
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies disabled/unavailable readings become stale null values.
        /// Checks sensor reuse after valid readings resume.
        /// </summary>
        /// <param name="status">The status byte returned for each sensor reading.</param>
        [TestMethod]
        [DataRow((byte)0x00)]
        [DataRow((byte)0x60)]
        public void DisabledOrUnavailableReadingsDoNotBecomeZero(byte status)
        {
            // Arrange
            var transport = new IPMITestTransport();

            var hardware = new IPMIHardwareProvider(transport, new IPMIHardwareProviderOptions
            {
                SensorLifecycleOptions = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 0,
                    MissingValueStaleThreshold = 1,
                },
            }, MainboardIdentity.Empty).DiscoverHardware().Single();

            var sensor = hardware.Sensors.Single();
            transport.SensorStatus = status;

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsNull(sensor.Value);

            Assert.IsTrue(((ISensorLifecycleState)sensor).IsStale);

            // Arrange
            transport.SensorStatus = 0x40;
            transport.Reading = 51;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreSame(sensor, hardware.Sensors.Single());

            Assert.AreEqual(51d, sensor.Value);
        }

        /// <summary>
        /// Verifies malformed repository chains preserve the previously complete inventory.
        /// </summary>
        [TestMethod]
        public void MalformedRepositoryRetainsThePreviousInventory()
        {
            // Arrange
            var transport = new IPMITestTransport();

            var reader = new IPMIReader(transport, new IPMIHardwareProviderOptions
            {
                RepositoryRefreshInterval = TimeSpan.Zero,
            });

            Assert.IsTrue(reader.TryInitialize(out _));

            var original = reader.Descriptors;

            ++transport.Generation;

            transport.CyclicRepository = true;

            // Act
            reader.RefreshInventoryIfDue();

            // Assert
            Assert.AreSame(original, reader.Descriptors);

            Assert.HasCount(1, reader.Descriptors);
        }

        /// <summary>
        /// Verifies that discovery waits for the BMC to become ready before reading the repository.
        /// </summary>
        [TestMethod]
        public void DiscoverySkipsRepositoryWhileFirmwareInitializes()
        {
            // Arrange
            var transport = new IPMITestTransport { FirmwareRevision = 0x82 };
            var provider  = new IPMIHardwareProvider(transport, mainboard: MainboardIdentity.Empty);

            // Act
            var initializing = provider.DiscoverHardware();
            var earlyCalls   = transport.InventoryReads;

            transport.FirmwareRevision = 0x02;

            var ready = provider.DiscoverHardware();

            // Assert
            Assert.IsEmpty(initializing);
            Assert.AreEqual(0, earlyCalls);
            Assert.HasCount(1, ready);
            Assert.AreEqual(42d, ready[0].Sensors.Single().Value);
        }

        /// <summary>
        /// Verifies that changes during a repository read preserve the published snapshot until metadata stabilizes.
        /// </summary>
        [TestMethod]
        public void RepositoryChangesDuringEveryReadDoNotReplacePublishedSensors()
        {
            // Arrange
            var transport = new IPMITestTransport();
            var reader    = new IPMIReader(transport, new IPMIHardwareProviderOptions { RepositoryRefreshInterval = TimeSpan.Zero });

            Assert.IsTrue(reader.TryInitialize(out _));

            var original = reader.Descriptors;

            ++transport.Generation;

            transport.Records.Add(IPMITestTransport.CreateRecord(2, 4, unit: 6));
            transport.ChangeGenerationAfterMetadataRead = true;

            // Act
            reader.RefreshInventoryIfDue();
            var whileChanging = reader.Descriptors;

            transport.ChangeGenerationAfterMetadataRead = false;
            reader.RefreshInventoryIfDue();

            // Assert
            Assert.AreSame(original, whileChanging);
            Assert.HasCount(2, reader.Descriptors);
            Assert.AreEqual(HardwareUnits.Watts, reader.Descriptors.Single(descriptor => descriptor.Number == 4).Unit);
        }

        #endregion
    }
}
