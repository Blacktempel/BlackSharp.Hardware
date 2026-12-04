// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using System.ComponentModel;
using System.Globalization;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies the board-specific ACPI EC register layouts and decoding rules.
    /// </summary>
    [TestClass]
    public sealed class AsusBoardEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies the older AMD layout, signed temperatures, voltage scaling and absent thermistors.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DecodesAmd400Channels()
        {
            var chip = CreateChip();
            var access = new TestMainboardChipAccess(chip);

            access.Set(0x003A, 42);
            access.Set(0x003B, 55);
            access.Set(0x003C, 33);
            access.Set(0x003E, 48);
            access.Set(0x00BC, 0x04);
            access.Set(0x00BD, 0xB0);
            access.Set(0x00F4, 28);
            access.Set(0x00A2, 0x04);
            access.Set(0x00A3, 0xB0);

            var readings = ReadSensors("PRIME X470-PRO", chip, access);

            Assert.AreEqual(7, readings.Count);
            Assert.AreEqual(1200.0, readings.Single(reading => reading.SensorID == "EC.ASUS.CPUOptionalFan").Value);
            Assert.AreEqual(   1.2, readings.Single(reading => reading.SensorID == "EC.ASUS.CPUVoltage"    ).Value.GetValueOrDefault(), 0.0001);
            Assert.AreEqual(  28.0, readings.Single(reading => reading.SensorID == "EC.ASUS.CPUCurrent"    ).Value);

            Assert.IsTrue(access.Requests.All(request => request.Flags == MainboardChipRegisterAccessFlags.UseBank));
            Assert.IsTrue(access.Requests.All(request => request.Bank  == 0));
        }

        /// <summary>
        /// Verifies bank-one water temperatures and the AMD water-flow conversion.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DecodesAmd500BankedWaterChannels()
        {
            var chip = CreateChip();
            var access = new TestMainboardChipAccess(chip);

            access.Set(0x0100, 21);
            access.Set(0x0101, 27);
            access.Set(0x00BC, 0);
            access.Set(0x00BD, 42);

            var readings = ReadSensors("ROG CROSSHAIR VIII DARK HERO", chip, access);

            Assert.AreEqual(21.0, readings.Single(reading => reading.SensorID == "EC.ASUS.WaterIn"  ).Value);
            Assert.AreEqual(27.0, readings.Single(reading => reading.SensorID == "EC.ASUS.WaterOut" ).Value);
            Assert.AreEqual(60.0, readings.Single(reading => reading.SensorID == "EC.ASUS.WaterFlow").Value);

            CollectionAssert.Contains(access.Requests.Select(request => request.Bank).ToArray(), (byte)1);
        }

        /// <summary>
        /// Verifies the alternate AMD800 T-sensor address and its disconnected sentinel.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DecodesAmd800AlternateThermistor()
        {
            var chip = CreateChip();
            var access = new TestMainboardChipAccess(chip);

            access.Set(0x0031, 61);
            access.Set(0x0033, 52);
            access.Set(0x0035, unchecked((byte)-40));

            var readings = ReadSensors("ROG STRIX B850-E GAMING WIFI", chip, access);

            Assert.AreEqual(2, readings.Count);

            Assert.IsFalse(readings.Any(reading => reading.SensorID == "EC.ASUS.TSensorAlt"));
            Assert.IsTrue (access.Requests.Any(request => request.Register == 0x35));
            Assert.IsFalse(access.Requests.Any(request => request.Register == 0x36));
        }

        /// <summary>
        /// Verifies the Intel700 bank-one thermistor and its distinct L/min flow conversion.
        /// </summary>
        [TestMethod]
        public void ReadSensors_DecodesIntel700FlowAndThermistor()
        {
            var chip = CreateChip();
            var access = new TestMainboardChipAccess(chip);

            access.Set(0x0109, 29);
            access.Set(0x00BC, 0);
            access.Set(0x00BD, 84);

            var readings = ReadSensors("ROG MAXIMUS Z790 DARK HERO", chip, access);

            Assert.AreEqual( 2.0, readings.Single(reading => reading.SensorID == "EC.ASUS.WaterFlow").Value);
            Assert.AreEqual(29.0, readings.Single(reading => reading.SensorID == "EC.ASUS.TSensor"  ).Value);
        }

        /// <summary>
        /// Verifies that an unknown or similarly prefixed board cannot activate a profile.
        /// </summary>
        [TestMethod]
        public void ReadSensors_RequiresExactBoardAndBankedTransport()
        {
            var chip = CreateChip();

            var access = new TestMainboardChipAccess(chip);
            var provider = new AsusBoardEmbeddedControllerSensorProvider();

            Assert.IsEmpty(provider.ReadSensors(access, new MainboardIdentity("ASUSTeK", "ROG MAXIMUS Z790 HERO EXTRA"), chip, null));
            Assert.IsEmpty(provider.ReadSensors(access, new MainboardIdentity("Other"  , "ROG MAXIMUS Z790 HERO"      ), chip, null));

            Assert.IsFalse(provider.Supports(CreateChip(MainboardChipFlags.HasRuntimeIo)));
        }

        /// <summary>
        /// Verifies model matching across SMBIOS brand and punctuation variants.
        /// </summary>
        [TestMethod]
        public void ReadSensors_AcceptsKnownBoardNameVariants()
        {
            var chip = CreateChip();
            var access = new TestMainboardChipAccess(chip);

            access.Set(0x0030, 45);

            Assert.IsNotEmpty(ReadSensors("ASUS ROG CROSSHAIR X870E HERO", chip, access));
            Assert.IsNotEmpty(ReadSensors("ASUS CROSSHAIR X870E HERO"    , chip, access));
            Assert.IsNotEmpty(ReadSensors("ROG CROSSHAIR X870E HERO"     , chip, access));

            Assert.IsEmpty(ReadSensors("ASUS CROSSHAIR X870E HERO EXTRA", chip, access));
        }

        /// <summary>
        /// Verifies that ASUS EC channels use readable translated names and the shared unit definitions.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void ReadSensors_UsesLocalizedNamesAndSharedUnits()
        {
            var previousCulture = HardwareLocalization.Culture;

            try
            {
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");

                var chip = CreateChip();

                var access = new TestMainboardChipAccess(chip);
                var readings = ReadSensors("ROG CROSSHAIR VIII DARK HERO", chip, access);

                var current = readings.Single(reading => reading.SensorID == "EC.ASUS.CPUCurrent");
                var inlet   = readings.Single(reading => reading.SensorID == "EC.ASUS.WaterIn"   );
                var flow    = readings.Single(reading => reading.SensorID == "EC.ASUS.WaterFlow" );

                Assert.AreEqual("CPU-Stromstärke", current.Name);
                Assert.AreEqual("Wassereinlass"  , inlet.Name  );
                Assert.AreEqual(HardwareUnits.Amperes        , current.Unit);
                Assert.AreEqual(HardwareUnits.Celsius        , inlet.Unit  );
                Assert.AreEqual(HardwareUnits.LitersPerMinute, flow.Unit   );
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies that one inaccessible optional register does not hide readable board channels.
        /// </summary>
        [TestMethod]
        public void ReadSensors_IsolatesRegisterFailures()
        {
            var chip = CreateChip();

            var access = new TestMainboardChipAccess(chip);

            access.FailingRegisters.Add(0x003A);
            access.Set(0x003B, 53);

            var readings = ReadSensors("PRIME X570-PRO", chip, access);

            Assert.IsFalse(readings.Any(reading => reading.SensorID == "EC.ASUS.Chipset"));

            Assert.AreEqual(53.0, readings.Single(reading => reading.SensorID == "EC.ASUS.CPU").Value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a generic ACPI EC chip with the bank selector advertised by the native driver.
        /// </summary>
        /// <param name="flags">The native chip capabilities.</param>
        /// <returns>The test chip.</returns>
        private static MainboardChipDevice CreateChip(MainboardChipFlags flags = MainboardChipFlags.HasRuntimeIo | MainboardChipFlags.HasBankedRuntimeIo)
        {
            return new MainboardChipDevice(
                0,
                new MainboardChipInfo
                {
                    Vendor = MainboardChipVendor.AcpiEmbeddedController,
                    AccessKind = MainboardChipAccessKind.AcpiEc,
                    RawChipID = 0x41435049,
                    BankSelectRegister = byte.MaxValue,
                    Flags = flags,
                },
                new MainboardChipIdentity(
                    MainboardChipVendor.AcpiEmbeddedController,
                    MainboardChipModel.AcpiEmbeddedController,
                    "ACPI",
                    "Embedded Controller"));
        }

        /// <summary>
        /// Reads one named board through the test register transport.
        /// </summary>
        /// <param name="board">The SMBIOS product name.</param>
        /// <param name="chip">The detected EC chip.</param>
        /// <param name="access">The test register transport.</param>
        /// <returns>The decoded sensor readings.</returns>
        private static IReadOnlyList<MainboardSensorReading> ReadSensors(string board, MainboardChipDevice chip, TestMainboardChipAccess access)
        {
            var provider = new AsusBoardEmbeddedControllerSensorProvider();

            return provider.ReadSensors(access, new MainboardIdentity("ASUSTeK COMPUTER INC.", board), chip, new EmbeddedControllerReaderOptions());
        }

        /// <summary>
        /// Supplies bank-addressed EC bytes and records all provider requests.
        /// </summary>
        private sealed class TestMainboardChipAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes the transport for one test chip.
            /// </summary>
            /// <param name="chip">The test chip.</param>
            public TestMainboardChipAccess(MainboardChipDevice chip)
            {
                _chip = chip;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the test chip returned to the reader.
            /// </summary>
            private readonly MainboardChipDevice _chip;

            /// <summary>
            /// Stores the values of configured test registers.
            /// </summary>
            private readonly Dictionary<ushort, byte> _registers = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets the register requests made by the provider.
            /// </summary>
            public List<RegisterRead> Requests { get; } = new();

            /// <summary>
            /// Gets the registers that should simulate a native read failure.
            /// </summary>
            public HashSet<ushort> FailingRegisters { get; } = new();

            #endregion

            #region Public

            /// <summary>
            /// Configures one test register byte.
            /// </summary>
            /// <param name="register">The sixteen-bit EC address.</param>
            /// <param name="value">The register value.</param>
            public void Set(ushort register, byte value)
            {
                _registers[register] = value;
            }

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = new[] { _chip };

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadRegister(uint chipIndex, MainboardChipRegisterSpace space, byte registerIndex, byte bank, MainboardChipRegisterAccessFlags flags,
                out byte value,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                Requests.Add(new RegisterRead(bank, registerIndex, flags));

                var address = (ushort)((bank << 8) | registerIndex);

                if (FailingRegisters.Contains(address))
                {
                    failure = new BlackSharp.Driver.Models.DriverIoctlFailure(0, 5, 0, 0, 0);
                    value   = 0;

                    return false;
                }

                value = _registers.TryGetValue(address, out var registerValue) ? registerValue : (byte)0;

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteRegister(uint chipIndex, MainboardChipRegisterSpace space, byte registerIndex, byte value, byte bank, MainboardChipRegisterAccessFlags flags,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                Assert.Fail("The sensor reader must not issue user-requested writes.");

                return true;
            }

            #endregion
        }

        #endregion
        #region Nested Types

        /// <summary>
        /// Records a scripted embedded-controller read.
        /// </summary>
        private readonly struct RegisterRead
        {
            #region Constructor

            /// <summary>
            /// Creates a value that records a scripted embedded-controller read.
            /// </summary>
            /// <param name="bank">The requested bank.</param>
            /// <param name="register">The requested register.</param>
            /// <param name="flags">The read flags.</param>
            public RegisterRead(byte bank, byte register, MainboardChipRegisterAccessFlags flags)
            {
                Bank     = bank;
                Register = register;
                Flags    = flags;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the requested bank.
            /// </summary>
            public byte Bank { get; }

            /// <summary>
            /// Gets the requested register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the read flags.
            /// </summary>
            public MainboardChipRegisterAccessFlags Flags { get; }

            #endregion
        }

        #endregion
    }
}
