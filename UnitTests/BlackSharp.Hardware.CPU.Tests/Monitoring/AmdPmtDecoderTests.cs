// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Monitoring;

namespace BlackSharp.Hardware.CPU.Tests.Monitoring
{
    /// <summary>
    /// Verifies the behavior of AMD PMT decoder.
    /// </summary>
    [TestClass]
    public sealed class AmdPmtDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that layout database contains all known versions.
        /// </summary>
        [TestMethod]
        public void GetSupportedLayouts_LayoutDatabaseContainsAllKnownVersions()
        {
            // Act
            var layouts = AmdPmtDecoder.GetSupportedLayouts();

            // Assert
            Assert.AreEqual(36, layouts.Count                                              );
            Assert.AreEqual(36, layouts.Select(layout => layout.Version).Distinct().Count());

            Assert.IsTrue(AmdPmtDecoder.TryGetLayout(0x00470004, out var layout));

            Assert.AreEqual(0x1D00, layout.TableLength    );
            Assert.AreEqual(12    , layout.L3Count        );
            Assert.AreEqual(96    , layout.CoreCount      );
            Assert.AreEqual(0x1B84, layout.L3PowerOffset  );
            Assert.AreEqual(0x954 , layout.CoreClockOffset);
        }

        /// <summary>
        /// Verifies that decoder reads little endian float arrays.
        /// </summary>
        [TestMethod]
        public void DecoderReadsLittleEndianFloatArrays()
        {
            // Arrange
            const uint version = 0x00190001;
            var table          = new byte[0x400];

            table.WriteSingleLittleEndian(0x14 , 61.5f );
            table.WriteSingleLittleEndian(0x1EC, 12.25f);
            table.WriteSingleLittleEndian(0x1FC, 48.5f );
            table.WriteSingleLittleEndian(0x20C, 4.2f  );
            table.WriteSingleLittleEndian(0xA4 , 7.75f );
            table.WriteSingleLittleEndian(0x104, 72.0f );

            // Act
            table.WriteSingleLittleEndian(0x144, 5.1f  );

            // Assert
            Assert.IsTrue(AmdPmtDecoder.TryDecode(version, table, out var snapshot));

            Assert.AreEqual(61.5, snapshot.SocTemperatures[0].Value, 0.0001);
            Assert.AreEqual(0, snapshot.CcdTemperatures.Count);
            Assert.AreEqual(12.25, snapshot.L3Powers[0].Value        , 0.0001);
            Assert.AreEqual(48.5 , snapshot.L3Temperatures[0].Value  , 0.0001);
            Assert.AreEqual(4.2  , snapshot.L3Clocks[0].Value        , 0.0001);
            Assert.AreEqual(7.75 , snapshot.CorePowers[0].Value      , 0.0001);
            Assert.AreEqual(72.0 , snapshot.CoreTemperatures[0].Value, 0.0001);
            Assert.AreEqual(5.1  , snapshot.CoreClocks[0].Value      , 0.0001);
        }

        /// <summary>
        /// Verifies that decoder rejects unknown or truncated tables.
        /// </summary>
        [TestMethod]
        public void TryDecode_RejectsUnknownOrTruncatedTables()
        {
            // Act and assert
            Assert.IsFalse(AmdPmtDecoder.TryDecode(0xFFFFFFFF, new byte[0x400], out _));
            Assert.IsFalse(AmdPmtDecoder.TryDecode(0x00190001, new byte[0x3FF], out _));
        }

        /// <summary>
        /// Verifies that decoder marks non positive and non finite values unavailable.
        /// </summary>
        [TestMethod]
        public void DecoderMarksNonPositiveAndNonFiniteValuesUnavailable()
        {
            // Arrange
            const uint version = 0x00190001;
            var table          = new byte[0x400];

            table.WriteSingleLittleEndian(0x14 , float.NaN);
            table.WriteSingleLittleEndian(0x1EC, -1.0f    );

            // Act
            table.WriteSingleLittleEndian(0x1FC, 300.0f   );

            // Assert
            Assert.IsTrue(AmdPmtDecoder.TryDecode(version, table, out var snapshot));

            Assert.IsNull(snapshot.SocTemperatures[0]);
            Assert.IsNull(snapshot.L3Powers[0]);
            Assert.IsNull(snapshot.L3Temperatures[0]);
        }

        /// <summary>
        /// Verifies scalar fields for each supported Ryzen PM-table mapping.
        /// </summary>
        [TestMethod]
        public void DecoderReadsVersionSpecificRyzenSmuScalars()
        {
            // These are PM-table float indices, not byte offsets. Every version has its own mapping.
            var cases = new LayoutCase[]
            {
                new LayoutCase(0x001E0004, 0x608,  7, 166, 12),
                new LayoutCase(0x00240903, 0x518, 15,  48,  6),
                new LayoutCase(0x00380805, 0x8F0,  3,  48,  5),
                new LayoutCase(0x00540004, 0x8BC, 48,  70, 16),
            };

            foreach (var testCase in cases)
            {
                var table = new byte[testCase.Length];

                table.WriteSingleLittleEndian(testCase.TdcIndex * sizeof(float), 42.5f);
                table.WriteSingleLittleEndian(testCase.ClockIndex * sizeof(float), 1800.0f);

                Assert.IsTrue(AmdPmtDecoder.TryDecode(testCase.Version, table, out var snapshot));

                var definitions = AmdPmtScalarSensorDatabase.GetSensors(testCase.Version);

                var tdcIndex   = Array.FindIndex(definitions.ToArray(), sensor => sensor.ID == "TDC.Current");
                var clockIndex = Array.FindIndex(definitions.ToArray(), sensor => sensor.ID == "Fabric.Clock");

                Assert.IsTrue(tdcIndex >= 0);
                Assert.IsTrue(clockIndex >= 0);

                Assert.AreEqual(testCase.ScalarCount, definitions.Count);
                Assert.AreEqual(definitions.Count, definitions.Select(sensor => sensor.ID).Distinct().Count());

                Assert.IsTrue(definitions.All(sensor => sensor.TableIndex * sizeof(float) < table.Length));

                Assert.AreEqual(definitions.Count, snapshot.ScalarValues.Count);
                Assert.AreEqual(42.5, snapshot.ScalarValues[tdcIndex].Value, 0.0001);
                Assert.AreEqual(1800.0, snapshot.ScalarValues[clockIndex].Value, 0.0001);
                Assert.AreEqual(1_000_000.0, definitions[clockIndex].Multiplier);
            }
        }

        /// <summary>
        /// Verifies the float index of a named Granite Ridge PM-table field.
        /// The descriptor uses the expected type and unit.
        /// </summary>
        /// <param name="sensorID">The stable sensor identifier within the table.</param>
        /// <param name="tableIndex">The zero-based float index in PM-table version 0x00620205.</param>
        /// <param name="sensorType">The expected measurement type.</param>
        /// <param name="unit">The expected unit.</param>
        [TestMethod]
        [DataRow("PPT.Limit"               ,   2, SensorType.Power      , HardwareUnits.Watts  )]
        [DataRow("TDC.Limit"               ,   8, SensorType.Current    , HardwareUnits.Amperes)]
        [DataRow("TDC.Current"             ,   9, SensorType.Current    , HardwareUnits.Amperes)]
        [DataRow("Package.TemperatureLimit",  10, SensorType.Temperature, HardwareUnits.Celsius)]
        [DataRow("Package.Temperature"     ,  11, SensorType.Temperature, HardwareUnits.Celsius)]
        [DataRow("SoC.Power"               ,  21, SensorType.Power      , HardwareUnits.Watts  )]
        [DataRow("EDC.Current"             ,  51, SensorType.Current    , HardwareUnits.Amperes)]
        [DataRow("VDDCR.Temperature"       ,  52, SensorType.Temperature, HardwareUnits.Celsius)]
        [DataRow("SoC.Voltage"             ,  54, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("SoC.Current"             ,  55, SensorType.Current    , HardwareUnits.Amperes)]
        [DataRow("VDDCRSoC.Temperature"    ,  57, SensorType.Temperature, HardwareUnits.Celsius)]
        [DataRow("VDDMisc.Voltage"         ,  58, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("VDDMisc.Temperature"     ,  62, SensorType.Temperature, HardwareUnits.Celsius)]
        [DataRow("EDC.Limit"               ,  63, SensorType.Current    , HardwareUnits.Amperes)]
        [DataRow("VDDCRSoC.Voltage"        ,  83, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("CLDO.VDDG.IOD.Voltage"   , 259, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("CLDO.VDDG.CCD.Voltage"   , 261, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("CLDO.VDDP.Voltage"       , 269, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("VDDCR.Voltage"           , 275, SensorType.Voltage    , HardwareUnits.Volts  )]
        [DataRow("PPT.Power"               , 277, SensorType.Power      , HardwareUnits.Watts  )]
        [DataRow("IOD.Hotspot"             , 278, SensorType.Temperature, HardwareUnits.Celsius)]
        public void DecoderReadsGraniteRidgeScalars(string sensorID, int tableIndex, SensorType sensorType, string unit)
        {
            // Arrange
            const uint version = 0x00620205;
            var table = new byte[0x994];

            table.WriteSingleLittleEndian(tableIndex * sizeof(float), 1.25f);

            // Act
            var decoded = AmdPmtDecoder.TryDecode(version, table, out var snapshot);

            // Assert
            Assert.IsTrue(decoded);

            var definitions     = AmdPmtScalarSensorDatabase.GetSensors(version).ToArray();
            var definition      = definitions.Single(sensor => sensor.ID == sensorID);
            var definitionIndex = Array.IndexOf(definitions, definition);

            Assert.AreEqual(tableIndex, definition.TableIndex);
            Assert.AreEqual(sensorType, definition.SensorType);
            Assert.AreEqual(unit      , definition.Unit      );
            Assert.AreEqual(1.0       , definition.Multiplier);
            Assert.AreEqual(1.25      , snapshot.ScalarValues[definitionIndex].GetValueOrDefault(), 0.0001);
        }

        /// <summary>
        /// Verifies that the core voltage array spans 16 channels in tested PMT revisions.
        /// The neighboring power and temperature arrays retain their own values.
        /// </summary>
        /// <param name="version">The PM-table version to decode.</param>
        [TestMethod]
        [DataRow(0x00620205u)]
        [DataRow(0x00621202u)]
        public void DecoderReadsGraniteRidgeCoreVoltages(uint version)
        {
            // Arrange
            var table = new byte[0x994];

            table.WriteSingleLittleEndian(301 * sizeof(float),  7.5f );
            table.WriteSingleLittleEndian(317 * sizeof(float),  1.25f);
            table.WriteSingleLittleEndian(332 * sizeof(float),  1.5f );
            table.WriteSingleLittleEndian(333 * sizeof(float), 72.0f );

            // Act
            var decoded = AmdPmtDecoder.TryDecode(version, table, out var snapshot);

            // Assert
            Assert.IsTrue(decoded);

            Assert.AreEqual(16  , snapshot.CoreVoltages.Count);
            Assert.AreEqual(7.5 , snapshot.CorePowers[0].GetValueOrDefault()      , 0.0001);
            Assert.AreEqual(1.25, snapshot.CoreVoltages[0].GetValueOrDefault()    , 0.0001);
            Assert.AreEqual(1.5 , snapshot.CoreVoltages[15].GetValueOrDefault()   , 0.0001);
            Assert.AreEqual(72.0, snapshot.CoreTemperatures[0].GetValueOrDefault(), 0.0001);
        }

        /// <summary>
        /// Verifies scalar validation alongside existing PMT array decoding.
        /// </summary>
        [TestMethod]
        public void DecoderRejectsInvalidRyzenSmuScalarValues()
        {
            const uint version = 0x00540004;
            var table = new byte[0x8BC];

            table.WriteSingleLittleEndian(48 * sizeof(float), float.NaN);
            table.WriteSingleLittleEndian(11 * sizeof(float), 300.0f);

            Assert.IsTrue(AmdPmtDecoder.TryDecode(version, table, out var snapshot));

            var definitions = AmdPmtScalarSensorDatabase.GetSensors(version).ToArray();

            var tdcIndex     = Array.FindIndex(definitions, sensor => sensor.ID == "TDC.Current");
            var packageIndex = Array.FindIndex(definitions, sensor => sensor.ID == "Package.Temperature");

            Assert.IsNull(snapshot.ScalarValues[tdcIndex]);
            Assert.IsNull(snapshot.ScalarValues[packageIndex]);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Describes the expected layout of one AMD PMT version.
        /// </summary>
        private readonly struct LayoutCase
        {
            #region Constructor

            /// <summary>
            /// Creates a value that describes the expected layout of one AMD PMT version.
            /// </summary>
            /// <param name="version">The firmware table version.</param>
            /// <param name="length">The table length in bytes.</param>
            /// <param name="tdcIndex">The expected TDC index.</param>
            /// <param name="clockIndex">The expected clock index.</param>
            /// <param name="scalarCount">The number of scalar entries.</param>
            public LayoutCase(uint version, int length, int tdcIndex, int clockIndex, int scalarCount)
            {
                Version     = version;
                Length      = length;
                TdcIndex    = tdcIndex;
                ClockIndex  = clockIndex;
                ScalarCount = scalarCount;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the firmware table version.
            /// </summary>
            public uint Version { get; }

            /// <summary>
            /// Gets the table length in bytes.
            /// </summary>
            public int Length { get; }

            /// <summary>
            /// Gets the expected TDC index.
            /// </summary>
            public int TdcIndex { get; }

            /// <summary>
            /// Gets the expected clock index.
            /// </summary>
            public int ClockIndex { get; }

            /// <summary>
            /// Gets the number of scalar entries.
            /// </summary>
            public int ScalarCount { get; }

            #endregion
        }

        #endregion
    }
}
