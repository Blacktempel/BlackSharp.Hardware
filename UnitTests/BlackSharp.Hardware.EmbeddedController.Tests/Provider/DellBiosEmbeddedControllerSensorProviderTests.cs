// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of Dell BIOS embedded controller sensor provider.
    /// </summary>
    [TestClass]
    public sealed class DellBiosEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that read sensors reads ten temperature channels.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ReadsTenTemperatureChannels()
        {
            // Arrange
            var chip = CreateDellChip();
            var access   = new TestDellBiosMailboxAccess(chip);
            var provider = new DellBiosEmbeddedControllerSensorProvider();

            // Act
            var readings = provider.ReadSensors(access, chip);

            // Assert
            Assert.AreEqual(10  , readings.Count(reading => reading.SensorType == MainboardSensorType.Temperature));
            Assert.AreEqual(10.0, readings.Single(reading => reading.SensorID == "DELL.EC.TEMP10").Value          );
        }

        /// <summary>
        /// Verifies that a failed divisor request falls back to a direct RPM read.
        /// The fan is omitted if the direct request also fails.
        /// </summary>
        /// <param name="rejectDirectCommand">Whether the direct-RPM command also fails.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ReadSensorsFallsBackToDirectRpmAfterADivisorCommandFailure(bool rejectDirectCommand)
        {
            // Arrange
            var chip = CreateDellChip();

            var access = new TestDellBiosMailboxAccess(chip)
            {
                SimulateFanMailbox = true,
                RejectDirectCommand = rejectDirectCommand,
            };

            var provider = new DellBiosEmbeddedControllerSensorProvider();

            // Act
            var readings = provider.ReadSensors(access, null, chip, new EmbeddedControllerReaderOptions());

            // Assert
            var fans = readings.Where(reading => reading.SensorType == MainboardSensorType.Fan).ToArray();
            Assert.HasCount(rejectDirectCommand ? 0 : 1, fans);

            if (!rejectDirectCommand)
            {
                Assert.AreEqual("DELL.EC.FAN1", fans[0].SensorID);
                Assert.AreEqual(1536D, fans[0].Value);
            }

            Assert.IsFalse(readings.Any(reading => reading.SensorID == "DELL.EC.TEMP2"));
            Assert.AreEqual(9, readings.Count(reading => reading.SensorType == MainboardSensorType.Temperature));
            CollectionAssert.AreEqual(new byte[] { 0, 1 }, access.DirectCommands.ToArray());
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the BIOS-interface descriptor used by the in-memory mailbox.
        /// </summary>
        /// <returns>The simulated Dell EC chip.</returns>
        private static MainboardChipDevice CreateDellChip()
        {
            return new MainboardChipDevice(
                0,
                new MainboardChipInfo
                {
                    Vendor     = MainboardChipVendor.DellBiosEmbeddedController,
                    AccessKind = MainboardChipAccessKind.BiosInterface,
                },
                new MainboardChipIdentity(
                    MainboardChipVendor.DellBiosEmbeddedController,
                    MainboardChipModel.DellBiosEmbeddedController,
                    "Dell",
                    "BIOS Embedded Controller"));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test Dell BIOS mailbox access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestDellBiosMailboxAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestDellBiosMailboxAccess"/> class.
            /// </summary>
            /// <param name="chips">The chips used by the operation.</param>
            public TestDellBiosMailboxAccess(params MainboardChipDevice[] chips)
            {
                _chips = chips;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known chips entries used by this component.
            /// </summary>
            private readonly IReadOnlyList<MainboardChipDevice> _chips;

            /// <summary>
            /// Stores the argument 0 state associated with this instance.
            /// </summary>
            private byte _argument0;

            /// <summary>
            /// Stores the fan slot selected by the current command.
            /// </summary>
            private byte _argument1;

            /// <summary>
            /// Stores the command state associated with this instance.
            /// </summary>
            private byte _command;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets whether the fixture should return the fan mailbox responses.
            /// </summary>
            public bool SimulateFanMailbox { get; set; }

            /// <summary>
            /// Gets or sets whether the direct-RPM command is acknowledged.
            /// </summary>
            public bool RejectDirectCommand { get; set; }

            /// <summary>
            /// Gets the requested direct-RPM slots in command order.
            /// </summary>
            public List<byte> DirectCommands { get; } = new();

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

                if (registerIndex == 0x82)
                {
                    value = 0;
                    return true;
                }

                if (_command == 0x2C)
                {
                    if (registerIndex == 0x8A)
                    {
                        value = SimulateFanMailbox && _argument0 == 2 ? byte.MaxValue : (byte)0;
                        return true;
                    }

                    if (registerIndex == 0x85)
                    {
                        value = _argument0;
                        return true;
                    }
                }

                if (SimulateFanMailbox && _command == 0x2E)
                {
                    if (_argument0 == 0x00 && registerIndex == 0x84)
                    {
                        if (_argument1 == 2)
                        {
                            throw new IOException("The optional fan is unavailable.");
                        }

                        value = 1;
                        return true;
                    }

                    if (_argument0 == 0x20 && (registerIndex == 0x84 || registerIndex == 0x85))
                    {
                        value = _argument1 == 1 ? byte.MaxValue : registerIndex == 0x84 ? (byte)0 : (byte)6;
                        return true;
                    }
                }

                value = 0;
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

                if (registerIndex == 0x84)
                {
                    _argument0 = value;
                }
                else if (registerIndex == 0x85)
                {
                    _argument1 = value;
                }
                else if (registerIndex == 0x82)
                {
                    if (SimulateFanMailbox && value == 0x2E)
                    {
                        if (_argument0 == 0x02)
                        {
                            return false;
                        }

                        if (_argument0 == 0x20)
                        {
                            DirectCommands.Add(_argument1);
                            if (_argument1 == 0 && RejectDirectCommand)
                            {
                                return false;
                            }
                        }
                    }

                    _command = value;
                }

                return true;
            }

            #endregion
        }

        #endregion
    }
}
