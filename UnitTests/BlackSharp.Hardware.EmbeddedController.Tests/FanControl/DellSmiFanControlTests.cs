// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.FanControl.Dell;
using BlackSharp.Hardware.EmbeddedController.FanControl.Provider;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.FanControl
{
    /// <summary>
    /// Verifies Dell SMI fan-mode commands, channel discovery and restoration using simulated firmware.
    /// </summary>
    [TestClass]
    public sealed class DellSmiFanControlTests
    {
        #region Public

        /// <summary>
        /// Verifies primary mode commands, maximum initial fan levels and a global automatic-mode restoration.
        /// </summary>
        [TestMethod]
        public void ManualModeInitializesDetectedFansAndAutomaticModeIsGlobal()
        {
            // Arrange
            var access = new TestAccess();
            using var session = new DellSmiFanControlSession(access);

            // Act
            var first = session.TrySetLevel(0, 1);
            var second = session.TrySetLevel(1, 0);

            // Assert
            Assert.IsTrue(first);
            Assert.IsTrue(second);

            Assert.AreEqual(MainboardFanControlMode.ManualDuty, session.CurrentMode);

            AssertWrites(access, 0x30A3, 0, 0x01A3, 0x0200, 0x01A3, 0x0201, 0x01A3, 0x0100, 0x01A3, 0x0001);

            // Act
            var restored = session.TrySetAutomatic();

            // Assert
            Assert.IsTrue(restored);

            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, session.CurrentMode);
            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);
            Assert.AreEqual((ushort)0, access.Writes.Last().Argument);
        }

        /// <summary>
        /// Verifies that alternate manual control is paired with command 0x35A3 for restoration.
        /// </summary>
        [TestMethod]
        public void AlternateManualModeUsesItsMatchingAutomaticCommand()
        {
            // Arrange
            var access = new TestAccess();
            access.FailedCommands.Add(0x30A3);

            using var session = new DellSmiFanControlSession(access);

            // Act
            var manual = session.TrySetLevel(0, 1);
            var automatic = session.TrySetAutomatic();

            // Assert
            Assert.IsTrue(manual);
            Assert.IsTrue(automatic);

            Assert.AreEqual((ushort)0x30A3, access.Writes[0].Command);
            Assert.AreEqual((ushort)0x34A3, access.Writes[1].Command);
            Assert.AreEqual((ushort)0x35A3, access.Writes.Last().Command);

            Assert.IsFalse(access.Writes.Any(write => write.Command == 0x31A3));
        }

        /// <summary>
        /// Verifies that rejected mode commands leave the reported mode unknown and skip fan-level writes.
        /// </summary>
        [TestMethod]
        public void RejectedManualModeSkipsFanLevelWrites()
        {
            // Arrange
            var access = new TestAccess();
            access.FailedCommands.UnionWith(new ushort[] { 0x30A3, 0x34A3 });

            using var session = new DellSmiFanControlSession(access);

            // Act
            var manual = session.TrySetLevel(0, 1);

            // Assert
            Assert.IsFalse(manual);

            Assert.AreEqual(MainboardFanControlMode.Unknown, session.CurrentMode);

            AssertWrites(access, 0x30A3, 0, 0x34A3, 0);
        }

        /// <summary>
        /// Verifies automatic restoration following a failed initial fan-level write.
        /// </summary>
        [TestMethod]
        public void FailedSafeInitializationRestoresAutomaticMode()
        {
            // Arrange
            var access = new TestAccess { FailedArgument = 0x0201 };
            using var session = new DellSmiFanControlSession(access);

            // Act
            var manual = session.TrySetLevel(0, 1);

            // Assert
            Assert.IsFalse(manual);

            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, session.CurrentMode);
            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);

            Assert.IsFalse(access.Writes.Any(write => write.Argument == 0x0100));
        }

        /// <summary>
        /// Verifies that a failed known-fan query rejects manual mode and records no writes.
        /// </summary>
        [TestMethod]
        public void FailedKnownFanQueryAbortsManualMode()
        {
            // Arrange
            var access = new TestAccess();

            using var session = new DellSmiFanControlSession(access);
            session.TryReadLevel(1, out _);

            access.FailedReadFan = 1;

            // Act
            var manual = session.TrySetLevel(0, 1);

            // Assert
            Assert.IsFalse(manual);

            Assert.AreEqual(MainboardFanControlMode.Unknown, session.CurrentMode);
            Assert.AreEqual(0, access.Writes.Count);
        }

        /// <summary>
        /// Verifies that a failed target write restores the mode acquired by that request.
        /// </summary>
        [TestMethod]
        public void FailedTargetRestoresNewlyAcquiredManualMode()
        {
            // Arrange
            var access = new TestAccess { FailedArgument = 0x0100 };
            using var session = new DellSmiFanControlSession(access);

            // Act
            var manual = session.TrySetLevel(0, 1);

            // Assert
            Assert.IsFalse(manual);

            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, session.CurrentMode);
            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);
        }

        /// <summary>
        /// Verifies that a failed automatic command retains manual mode and disposal retries it.
        /// </summary>
        [TestMethod]
        public void FailedAutomaticModeRemainsManualUntilDisposalRetrySucceeds()
        {
            // Arrange
            var access = new TestAccess();

            var session = new DellSmiFanControlSession(access);
            session.TrySetLevel(0, 1);

            access.FailedCommands.Add(0x31A3);

            // Act
            var automatic = session.TrySetAutomatic();

            // Assert
            Assert.IsFalse(automatic);
            Assert.AreEqual(MainboardFanControlMode.ManualDuty, session.CurrentMode);

            // Arrange
            access.FailedCommands.Clear();

            // Act
            session.Dispose();

            // Assert
            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, session.CurrentMode);
            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);
        }

        /// <summary>
        /// Verifies that a failed speed update preserves an existing global manual session.
        /// </summary>
        [TestMethod]
        public void FailedUpdatePreservesExistingManualMode()
        {
            // Arrange
            var access = new TestAccess();

            using var session = new DellSmiFanControlSession(access);
            session.TrySetLevel(0, 1);

            access.Writes.Clear();
            access.FailedArgument = 0x0001;

            // Act
            var written = session.TrySetLevel(1, 0);

            // Assert
            Assert.IsFalse(written);

            Assert.AreEqual(MainboardFanControlMode.ManualDuty, session.CurrentMode);

            AssertWrites(access, 0x01A3, 0x0001);
        }

        /// <summary>
        /// Verifies that level-three and extended byte readbacks retain their fan channels.
        /// </summary>
        /// <param name="level">The simulated fan-level response.</param>
        [TestMethod]
        [DataRow((ushort)3)]
        [DataRow((ushort)8)]
        public void DiscoveryIncludesReportedFansAndKeepsModeUnknown(ushort level)
        {
            // Arrange
            var access = new TestAccess();
            access.Levels[0] = level;

            var options = CreateOptions(access);
            using var provider = new DellSmiFanControlProvider(options);

            // Act
            var channels = provider.GetFanControls(access, access.Chip);

            // Assert
            Assert.AreEqual(2, channels.Count);

            Assert.IsTrue(channels.All(channel => channel.CurrentMode == MainboardFanControlMode.Unknown));

            Assert.IsNull(channels[0].CurrentDutyRaw);

            Assert.AreEqual(0, access.Writes.Count);
        }

        /// <summary>
        /// Verifies Dell SMI controls selected for a generic ACPI chip and their shared mode.
        /// </summary>
        [TestMethod]
        public void DetectedDellProfileSupportsGenericChipAndReportsGlobalMode()
        {
            // Arrange
            var access = new TestAccess(rawChipID: 0);
            var options = CreateOptions(access);

            using var provider = new DellSmiFanControlProvider(options);
            var channels = provider.GetFanControls(access, access.Chip);

            // Act
            var manual = provider.TrySetManualFanDuty(access, access.Chip, channels[0].ChannelID, 128);
            var manualChannels = provider.GetFanControls(access, access.Chip);

            var automatic = provider.TrySetAutomaticFanControl(access, access.Chip, channels[1].ChannelID);
            var automaticChannels = provider.GetFanControls(access, access.Chip);

            // Assert
            Assert.AreEqual(2, channels.Count);

            Assert.IsTrue(manual);
            Assert.IsTrue(automatic);
            Assert.IsTrue(manualChannels.All(channel => channel.CurrentMode == MainboardFanControlMode.ManualDuty));
            Assert.IsTrue(automaticChannels.All(channel => channel.CurrentMode == MainboardFanControlMode.AutomaticTemperature));

            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);
        }

        /// <summary>
        /// Verifies discovery, writes after the source board, profile and transport options change.
        /// </summary>
        [TestMethod]
        public void ConfiguredProviderCopiesProfileOptionsAndRetainsTransport()
        {
            // Arrange
            var access = new TestAccess(rawChipID: 0);
            var options = CreateOptions(access);

            using var provider = new DellSmiFanControlProvider(options);
            var otherAccess = new TestAccess();

            options.Mainboard = new MainboardIdentity("Other", "Other board");
            options.SmiAccess = otherAccess;
            options.ProfileIDs[access.Chip.Index] = 0xF0EC0603;

            // Act
            var channels = provider.GetFanControls(access, access.Chip);

            var manual = provider.TrySetManualFanDuty(access, access.Chip, channels[0].ChannelID, 128);
            var automatic = provider.TrySetAutomaticFanControl(access, access.Chip, channels[1].ChannelID);

            // Assert
            Assert.AreEqual(2, channels.Count);

            Assert.IsTrue(manual);
            Assert.IsTrue(automatic);

            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);
            Assert.AreEqual(0, otherAccess.Writes.Count);
        }

        /// <summary>
        /// Verifies rejection of a provider-prefixed identifier for an undiscovered fan slot.
        /// </summary>
        [TestMethod]
        public void UndiscoveredFanIdentifierRejectsWritesAndRestoration()
        {
            // Arrange
            var access = new TestAccess();

            using var provider = new DellSmiFanControlProvider(CreateOptions(access));
            provider.GetFanControls(access, access.Chip);

            var forged = new MainboardFanControlChannel
            {
                ChipIndex = access.Chip.Index,
                ChannelID = "DELL.SMI.FAN8",
            };

            // Act
            var manual = provider.TrySetManualFanDuty(access, access.Chip, forged.ChannelID, 128);
            var automatic = provider.TrySetAutomaticFanControl(access, access.Chip, forged.ChannelID);

            var canRestore = provider.CanRestoreFanControl(forged);
            var restored = provider.TryRestoreFanControl(forged);

            // Assert
            Assert.IsFalse(manual);
            Assert.IsFalse(automatic);
            Assert.IsFalse(canRestore);
            Assert.IsFalse(restored);

            Assert.AreEqual(0, access.Writes.Count);
        }

        /// <summary>
        /// Verifies rejection of discovery and writes through a different mainboard access instance.
        /// </summary>
        [TestMethod]
        public void BoundProviderRejectsForeignMainboardAccess()
        {
            // Arrange
            var access = new TestAccess();
            var foreignAccess = new TestAccess();

            using var provider = new DellSmiFanControlProvider(CreateOptions(access));
            var channel = provider.GetFanControls(access, access.Chip)[0];

            // Act
            var channels = provider.GetFanControls(foreignAccess, access.Chip);
            var manual = provider.TrySetManualFanDuty(foreignAccess, access.Chip, channel.ChannelID, 128);
            var automatic = provider.TrySetAutomaticFanControl(foreignAccess, access.Chip, channel.ChannelID);

            // Assert
            Assert.AreEqual(0, channels.Count);

            Assert.IsFalse(manual);
            Assert.IsFalse(automatic);

            Assert.AreEqual(0, access.Writes.Count);
            Assert.AreEqual(0, foreignAccess.Writes.Count);
        }

        /// <summary>
        /// Verifies that explicit manual-mode selection initializes every detected fan to maximum.
        /// </summary>
        [TestMethod]
        public void ManualModeSelectionInitializesAllDetectedFans()
        {
            // Arrange
            var access = new TestAccess();

            using var provider = new DellSmiFanControlProvider(CreateOptions(access));
            var channel = provider.GetFanControls(access, access.Chip)[0];

            // Act
            var manual = provider.TrySetFanControlMode(access, access.Chip, channel.ChannelID, MainboardFanControlMode.ManualDuty);

            // Assert
            Assert.IsTrue(manual);
            AssertWrites(access, 0x30A3, 0, 0x01A3, 0x0200, 0x01A3, 0x0201);
        }

        /// <summary>
        /// Verifies that the dedicated provider supplies Dell controls and the ACPI provider supplies none.
        /// </summary>
        [TestMethod]
        public void DefaultProvidersExposeDellControlsThroughOneDedicatedProvider()
        {
            // Arrange
            var access = new TestAccess();
            var options = CreateOptions(access);
            var providers = EmbeddedControllerFanControlBackend.CreateDefaultProviders(options);

            using var dellProvider = providers.OfType<DellSmiFanControlProvider>().Single();
            var acpiProvider = providers.OfType<AcpiEmbeddedControllerFanControlProvider>().Single();

            // Act
            var dellChannels = dellProvider.GetFanControls(access, access.Chip);
            var acpiChannels = acpiProvider.GetFanControls(access, access.Chip);

            // Assert
            Assert.AreEqual(1, providers.OfType<DellSmiFanControlProvider>().Count());
            Assert.AreEqual(2, dellChannels.Count);
            Assert.AreEqual(0, acpiChannels.Count);
            Assert.AreEqual(dellChannels.Count, dellChannels.Select(channel => channel.ChannelID).Distinct().Count());
            Assert.AreEqual(0, access.Writes.Count);
        }

        /// <summary>
        /// Verifies Sony SMI preset writes and the automatic preset through the ACPI provider.
        /// </summary>
        [TestMethod]
        public void AcpiProviderPreservesSonyPresetCommands()
        {
            // Arrange
            var access = new TestAccess(0xF0EC0603);

            var options = CreateOptions(access);
            options.Mainboard = new MainboardIdentity("Sony", "Test notebook");

            var provider = new AcpiEmbeddedControllerFanControlProvider(options);
            var channels = provider.GetFanControls(access, access.Chip);

            // Act
            var manual = provider.TrySetManualFanDuty(access, access.Chip, channels[0].ChannelID, 128);
            var automatic = provider.TrySetAutomaticFanControl(access, access.Chip, channels[0].ChannelID);

            // Assert
            Assert.AreEqual(8, channels.Count);

            Assert.IsTrue(manual);
            Assert.IsTrue(automatic);

            AssertWrites(access, 0x01A3, 0x0100, 0x01A3, 0x0300);
        }

        /// <summary>
        /// Verifies restoration for a changed Dell control with an initially unknown mode.
        /// </summary>
        /// <param name="rawChipID">The simulated chip's profile identifier.</param>
        [TestMethod]
        [DataRow(0u)]
        [DataRow(0xF0EC0101u)]
        public void BackendRestoreUsesOwnedGlobalAutomaticMode(uint rawChipID)
        {
            // Arrange
            var access = new TestAccess(rawChipID);

            using var backend = new EmbeddedControllerFanControlBackend(access, CreateOptions(access));
            var channel = backend.GetFanControls(access.Chip)[0];

            backend.TrySetManualFanDutyPercent(channel, 50);

            // Act
            var restored = backend.TryRestoreFanControl(channel);

            // Assert
            Assert.IsTrue(restored);

            Assert.AreEqual((ushort)0x31A3, access.Writes.Last().Command);

            Assert.IsTrue(backend.GetFanControls(access.Chip).All(item => item.CurrentMode == MainboardFanControlMode.AutomaticTemperature));
        }

        /// <summary>
        /// Verifies that blocked fan writes, restoration and disposal record no writes.
        /// </summary>
        [TestMethod]
        public void BackendBlockedWritesAndDisposalPreserveUnownedFirmware()
        {
            // Arrange
            var access = new TestAccess();

            var options = CreateOptions(access);
            options.EnableFanControlWrites = false;

            var backend = new EmbeddedControllerFanControlBackend(access, options);
            var channel = backend.GetFanControls(access.Chip)[0];

            // Act
            var written = backend.TrySetManualFanDutyPercent(channel, 50);
            var restored = backend.TryRestoreFanControl(channel);
            backend.Dispose();

            // Assert
            Assert.IsFalse(written);
            Assert.IsTrue(restored);

            Assert.AreEqual(0, access.Writes.Count);
        }

        /// <summary>
        /// Verifies the automatic-mode command during hardware disposal after fan channels disappear.
        /// </summary>
        [TestMethod]
        public void HardwareDisposalRestoresOwnedModeForDisappearedChannels()
        {
            // Arrange
            var access = new TestAccess();

            var options = CreateOptions(access);
            using var backend = new EmbeddedControllerFanControlBackend(access, options);

            var reader = new EmbeddedControllerReader(access, Array.Empty<IEmbeddedControllerSensorProvider>(),
                EmbeddedControllerReaderOptions.FromFanControlOptions(options));

            var hardware = new EmbeddedControllerHardware(access.Chip, reader, backend);
            var controller = (IFanControlController)hardware;

            var control = (IFanControl)hardware.Controls[0];
            var manual = controller.TrySetManualFanDutyPercent(control, 50);

            access.Levels.Clear();
            hardware.RefreshFanControls();
            access.Writes.Clear();

            // Act
            hardware.Dispose();

            // Assert
            Assert.IsTrue(manual);

            Assert.AreEqual(0, hardware.Controls.Count);

            AssertWrites(access, 0x31A3, 0);
        }

        /// <summary>
        /// Verifies that a blocked manual request and hardware disposal record no writes.
        /// </summary>
        [TestMethod]
        public void HardwareDisposalSkipsBlockedManualRequests()
        {
            // Arrange
            var access = new TestAccess();

            var options = CreateOptions(access);
            options.EnableFanControlWrites = false;

            using var backend = new EmbeddedControllerFanControlBackend(access, options);

            var reader = new EmbeddedControllerReader(access, Array.Empty<IEmbeddedControllerSensorProvider>(),
                EmbeddedControllerReaderOptions.FromFanControlOptions(options));

            var hardware = new EmbeddedControllerHardware(access.Chip, reader, backend);
            var controller = (IFanControlController)hardware;

            // Act
            var manual = controller.TrySetManualFanDutyPercent((IFanControl)hardware.Controls[0], 50);
            hardware.Dispose();

            // Assert
            Assert.IsFalse(manual);

            Assert.AreEqual(0, access.Writes.Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates Dell board options using the simulated SMI transport.
        /// </summary>
        /// <param name="access">The simulated transport.</param>
        /// <returns>The fan-control options.</returns>
        private static EmbeddedControllerFanControlOptions CreateOptions(TestAccess access)
        {
            return new EmbeddedControllerFanControlOptions
            {
                Mainboard              = new MainboardIdentity("Dell", "Test notebook"),
                SmiAccess              = access,
                EnableFanControlWrites = true,
            };
        }

        /// <summary>
        /// Compares recorded command and argument pairs with the supplied sequence.
        /// </summary>
        /// <param name="access">The transport containing recorded writes.</param>
        /// <param name="expected">Alternating command and argument values.</param>
        private static void AssertWrites(TestAccess access, params ushort[] expected)
        {
            Assert.AreEqual(expected.Length / 2, access.Writes.Count);

            // Compare each simulated write with its expected command and argument.
            for (int index = 0; index < access.Writes.Count; ++index)
            {
                Assert.AreEqual(expected[index * 2], access.Writes[index].Command);
                Assert.AreEqual(expected[index * 2 + 1], access.Writes[index].Argument);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores a simulated write command and argument.
        /// </summary>
        private readonly struct SmiWrite
        {
            #region Constructor

            /// <summary>
            /// Stores the supplied command and argument.
            /// </summary>
            /// <param name="command">The simulated command.</param>
            /// <param name="argument">The command argument.</param>
            public SmiWrite(ushort command, ushort argument)
            {
                Command = command;
                Argument = argument;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the recorded command.
            /// </summary>
            public ushort Command { get; }

            /// <summary>
            /// Gets the recorded argument.
            /// </summary>
            public ushort Argument { get; }

            #endregion
        }

        /// <summary>
        /// Simulates two Dell fan slots, optional failures and mainboard enumeration.
        /// </summary>
        private sealed class TestAccess : ISmiCallAccess, IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Creates a simulated ACPI chip and two available fan levels.
            /// </summary>
            /// <param name="rawChipID">The chip's reported profile identifier.</param>
            public TestAccess(uint rawChipID = 0xF0EC0101)
            {
                Chip = new MainboardChipDevice(0, new MainboardChipInfo
                {
                    AccessKind = MainboardChipAccessKind.AcpiEc,
                    RawChipID  = rawChipID,
                }, new MainboardChipIdentity(MainboardChipVendor.AcpiEmbeddedController,
                    MainboardChipModel.AsusAS99127, "ACPI", "Embedded Controller"));
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the simulated mainboard chip.
            /// </summary>
            public MainboardChipDevice Chip { get; }

            /// <summary>
            /// Gets the reported levels for the available fan slots.
            /// </summary>
            public Dictionary<byte, ushort> Levels { get; } = new() { { 0, 1 }, { 1, 0 } };

            /// <summary>
            /// Gets the simulated writes recorded by the transport.
            /// </summary>
            public List<SmiWrite> Writes { get; } = new();

            /// <summary>
            /// Gets the commands rejected by the transport.
            /// </summary>
            public HashSet<ushort> FailedCommands { get; } = new();

            /// <summary>
            /// Gets or sets the fan-level argument rejected by the transport.
            /// </summary>
            public ushort? FailedArgument { get; set; }

            /// <summary>
            /// Gets or sets the fan index whose level query fails.
            /// </summary>
            public byte? FailedReadFan { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryExecuteSmiCall(ushort command, ushort argument, out ushort result)
            {
                result = 0;
                if (command != 0x00A3)
                {
                    return true;
                }

                if (FailedReadFan == argument)
                {
                    return false;
                }

                return Levels.TryGetValue((byte)argument, out result);
            }

            /// <inheritdoc/>
            public bool TryWriteSmiCall(ushort command, ushort argument)
            {
                Writes.Add(new SmiWrite(command, argument));
                return !FailedCommands.Contains(command) && (command != 0x01A3 || FailedArgument != argument);
            }

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                chips = new[] { Chip };
                failure = null;
                return true;
            }

            /// <inheritdoc/>
            public bool TryReadRegister(uint chipIndex, MainboardChipRegisterSpace space, byte registerIndex,
                byte bank, MainboardChipRegisterAccessFlags flags, out byte value, out DriverIoctlFailure? failure)
            {
                value = 0;
                failure = null;
                return false;
            }

            /// <inheritdoc/>
            public bool TryWriteRegister(uint chipIndex, MainboardChipRegisterSpace space, byte registerIndex,
                byte value, byte bank, MainboardChipRegisterAccessFlags flags, out DriverIoctlFailure? failure)
            {
                failure = null;
                return false;
            }

            #endregion
        }

        #endregion
    }
}
