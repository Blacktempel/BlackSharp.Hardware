// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.FanControl.Interfaces;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Tests.FanControl
{
    /// <summary>
    /// Verifies provider-owned restoration and disposal through simulated fan controls.
    /// </summary>
    [TestClass]
    public sealed class FanControlRestorationProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies provider restoration for an unknown initial mode and removal of the changed-channel record.
        /// </summary>
        [TestMethod]
        public void OwnedRestorationReleasesChannelWithUnknownInitialMode()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider();

            var backend = CreateBackend(access, provider);
            var channel = backend.GetFanControls(access.Chips[0])[0];
            var written = backend.TrySetManualFanDutyPercent(channel, 50);

            // Act
            var restored = backend.TryRestoreFanControl(channel);
            backend.Dispose();

            // Assert
            Assert.IsTrue(written);
            Assert.IsTrue(restored);

            Assert.AreEqual(MainboardFanControlMode.Unknown, channel.CurrentMode);
            Assert.AreEqual(1, provider.ChannelRestoreCalls);
            Assert.AreEqual(1, provider.DisposeCalls);
            Assert.AreEqual(0, provider.OwnedChips.Count);
            Assert.AreEqual(0, provider.DisposalRestoredChips.Count);
        }

        /// <summary>
        /// Verifies that a provider does not receive restoration for an unowned channel identifier.
        /// </summary>
        [TestMethod]
        public void UnownedChannelSkipsProviderRestoration()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider();

            using var backend = CreateBackend(access, provider);

            var channel = new MainboardFanControlChannel
            {
                ChipIndex = 0,
                ChannelID = "Other.Fan",
            };

            // Act
            var restored = backend.TryRestoreFanControl(channel);

            // Assert
            Assert.IsFalse(restored);

            Assert.AreEqual(0, provider.ChannelRestoreCalls);
        }

        /// <summary>
        /// Verifies chip-scoped restoration after discovery loses both chips and their channels.
        /// </summary>
        [TestMethod]
        public void ChipRestorationReleasesDisappearedChannelsAndPreservesOtherChip()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider();

            using var backend = CreateBackend(access, provider);

            var first = backend.GetFanControls(access.Chips[0])[0];
            var second = backend.GetFanControls(access.Chips[1])[0];

            var firstWritten = backend.TrySetManualFanDutyPercent(first, 50);
            var secondWritten = backend.TrySetManualFanDutyPercent(second, 75);

            access.Chips = Array.Empty<MainboardChipDevice>();
            provider.ChannelsVisible = false;

            // Act
            var restored = backend.TryRestoreFanControls(first.ChipIndex);

            // Assert
            Assert.IsTrue(firstWritten);
            Assert.IsTrue(secondWritten);
            Assert.IsTrue(restored);
            Assert.IsFalse(provider.OwnedChips.Contains(first.ChipIndex));
            Assert.IsTrue(provider.OwnedChips.Contains(second.ChipIndex));

            CollectionAssert.AreEqual(new uint[] { first.ChipIndex }, provider.ChipRestoreCalls);
        }

        /// <summary>
        /// Verifies provider disposal after a channel-restoration exception.
        /// </summary>
        [TestMethod]
        public void DisposalReleasesProviderAfterChannelRestorationThrows()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider();

            var backend = CreateBackend(access, provider);
            var channel = backend.GetFanControls(access.Chips[0])[0];
            var written = backend.TrySetManualFanDutyPercent(channel, 50);

            provider.ThrowOnRestore = true;

            // Act
            backend.Dispose();

            // Assert
            Assert.IsTrue(written);

            Assert.AreEqual(1, provider.ChannelRestoreCalls);
            Assert.AreEqual(1, provider.DisposeCalls);

            CollectionAssert.AreEqual(new uint[] { channel.ChipIndex }, provider.DisposalRestoredChips);

            Assert.AreEqual(0, provider.OwnedChips.Count);
        }

        /// <summary>
        /// Verifies that hardware disposal attempts the remaining channels after a restore throws.
        /// The failed channel remains eligible for retry.
        /// </summary>
        [TestMethod]
        public void HardwareDisposalContinuesAfterChannelRestorationThrows()
        {
            // Arrange
            var access = new TestAccess();

            var provider = new TestRestorationProvider
            {
                ChannelIDs = new[] { "Test.Fan", "Test.OtherFan" },
            };

            using var backend = CreateBackend(access, provider);

            var reader = new SuperIOReader(access, new[] { provider }, new SuperIOReaderOptions
            {
                Mainboard = new MainboardIdentity("Test", "Test board"),
            });

            var hardware = new SuperIOHardware(access.Chips[0], reader, backend);
            var controller = (IFanControlController)hardware;

            var first  = hardware.Controls.OfType<IFanControl>().Single(control => control.ID == "Test.Fan"     );
            var second = hardware.Controls.OfType<IFanControl>().Single(control => control.ID == "Test.OtherFan");

            Assert.IsTrue(controller.TrySetManualFanDutyPercent(first , 50));
            Assert.IsTrue(controller.TrySetManualFanDutyPercent(second, 50));

            provider.ThrowOnChannelID = "Test.Fan";

            // Act
            var exception = Assert.ThrowsExactly<InvalidOperationException>(hardware.Dispose);

            // Assert
            Assert.AreEqual("Simulated restoration failure.", exception.Message);
            Assert.AreEqual(2, provider.ChannelRestoreCalls);

            // Arrange
            provider.ThrowOnChannelID = null;

            // Act
            hardware.Dispose();

            // Assert
            Assert.AreEqual(3, provider.ChannelRestoreCalls);
        }

        /// <summary>
        /// Verifies disposal of a second provider when the first provider's disposal throws.
        /// </summary>
        [TestMethod]
        public void DisposalContinuesAfterProviderDisposalThrows()
        {
            // Arrange
            var access = new TestAccess();

            var first = new TestRestorationProvider { ThrowOnDispose = true };
            var second = new TestRestorationProvider();
            var backend = CreateBackend(access, first, second);

            // Act
            backend.Dispose();

            // Assert
            Assert.AreEqual(1, first.DisposeCalls);
            Assert.AreEqual(1, second.DisposeCalls);
        }

        /// <summary>
        /// Verifies that a failed channel restoration retains ownership and a later request releases it.
        /// </summary>
        [TestMethod]
        public void FailedChannelRestorationRetainsOwnershipForRetry()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider { RestoreSucceeds = false };

            using var backend = CreateBackend(access, provider);
            var channel = backend.GetFanControls(access.Chips[0])[0];
            var written = backend.TrySetManualFanDutyPercent(channel, 50);

            // Act
            var failed = backend.TryRestoreFanControl(channel);

            // Assert
            Assert.IsTrue(written);
            Assert.IsFalse(failed);
            Assert.IsTrue(provider.OwnedChips.Contains(channel.ChipIndex));

            // Arrange
            provider.RestoreSucceeds = true;

            // Act
            var restored = backend.TryRestoreFanControl(channel);

            // Assert
            Assert.IsTrue(restored);

            Assert.AreEqual(2, provider.ChannelRestoreCalls);

            Assert.IsFalse(provider.OwnedChips.Contains(channel.ChipIndex));
        }

        /// <summary>
        /// Verifies scoped restoration of a second provider after the first provider throws.
        /// </summary>
        [TestMethod]
        public void ChipRestorationContinuesAfterProviderThrows()
        {
            // Arrange
            var access = new TestAccess();

            var first = new TestRestorationProvider { ThrowOnChipRestore = true };
            var second = new TestRestorationProvider();

            first.OwnedChips.Add(0);
            second.OwnedChips.Add(0);

            using var backend = CreateBackend(access, first, second);

            // Act
            var restored = backend.TryRestoreFanControls(0);

            // Assert
            Assert.IsFalse(restored);
            Assert.IsTrue(first.OwnedChips.Contains(0));
            Assert.IsFalse(second.OwnedChips.Contains(0));

            CollectionAssert.AreEqual(new uint[] { 0 }, first.ChipRestoreCalls);
            CollectionAssert.AreEqual(new uint[] { 0 }, second.ChipRestoreCalls);
        }

        /// <summary>
        /// Verifies that disabled fan writes skip the provider and leave its ownership empty.
        /// </summary>
        [TestMethod]
        public void DisabledWritesCreateNoProviderOwnership()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider();

            var backend = CreateBackend(access, false, provider);
            var channel = backend.GetFanControls(access.Chips[0])[0];

            // Act
            var written = backend.TrySetManualFanDutyPercent(channel, 50);
            backend.Dispose();

            // Assert
            Assert.IsFalse(written);

            Assert.AreEqual(0, provider.ManualWriteCalls);
            Assert.AreEqual(0, provider.ChannelRestoreCalls);
            Assert.AreEqual(0, provider.DisposalRestoredChips.Count);
            Assert.AreEqual(0, provider.OwnedChips.Count);
        }

        /// <summary>
        /// Verifies that a rejected manual request produces no owned chip to release during disposal.
        /// </summary>
        [TestMethod]
        public void RejectedWriteCreatesNoProviderOwnership()
        {
            // Arrange
            var access = new TestAccess();
            var provider = new TestRestorationProvider { RejectWrites = true };

            var backend = CreateBackend(access, provider);
            var channel = backend.GetFanControls(access.Chips[0])[0];

            // Act
            var written = backend.TrySetManualFanDutyPercent(channel, 50);
            backend.Dispose();

            // Assert
            Assert.IsFalse(written);

            Assert.AreEqual(1, provider.ManualWriteCalls);
            Assert.AreEqual(0, provider.DisposalRestoredChips.Count);
            Assert.AreEqual(0, provider.OwnedChips.Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a writable backend with the supplied simulated providers.
        /// </summary>
        /// <param name="access">The simulated chip access.</param>
        /// <param name="providers">The providers registered in the backend.</param>
        /// <returns>The configured backend.</returns>
        private static SuperIOFanControlBackend CreateBackend(TestAccess access, params ISuperIOSensorProvider[] providers)
        {
            return CreateBackend(access, true, providers);
        }

        /// <summary>
        /// Creates a backend with explicit board metadata and write permissions.
        /// </summary>
        /// <param name="access">The simulated chip access.</param>
        /// <param name="enableWrites">Whether manual writes are enabled.</param>
        /// <param name="providers">The providers registered in the backend.</param>
        /// <returns>The configured backend.</returns>
        private static SuperIOFanControlBackend CreateBackend(
            TestAccess access,
            bool enableWrites,
            params ISuperIOSensorProvider[] providers)
        {
            return new SuperIOFanControlBackend(access, providers, new SuperIOFanControlOptions
            {
                Mainboard              = new MainboardIdentity("Test", "Test board"),
                BoardProfiles          = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
                EnableFanControlWrites = enableWrites,
            });
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Records simulated channel writes, owned chip indices and restoration calls.
        /// </summary>
        private sealed class TestRestorationProvider :
            ISuperIOSensorProvider,
            IMainboardFanControlProvider<IMainboardChipAccess, MainboardChipDevice>,
            IMainboardFanControlRestorationProvider
        {
            #region Properties

            /// <summary>
            /// Gets or sets whether enumeration returns a channel.
            /// </summary>
            public bool ChannelsVisible { get; set; } = true;

            /// <summary>
            /// Gets or sets the IDs of the simulated channels.
            /// </summary>
            public IReadOnlyList<string> ChannelIDs { get; set; } = new[] { "Test.Fan" };

            /// <summary>
            /// Gets or sets the channel ID whose restoration throws.
            /// </summary>
            public string ThrowOnChannelID { get; set; }

            /// <summary>
            /// Gets or sets whether manual requests are rejected.
            /// </summary>
            public bool RejectWrites { get; set; }

            /// <summary>
            /// Gets or sets whether channel restoration throws.
            /// </summary>
            public bool ThrowOnRestore { get; set; }

            /// <summary>
            /// Gets or sets whether scoped restoration throws.
            /// </summary>
            public bool ThrowOnChipRestore { get; set; }

            /// <summary>
            /// Gets or sets whether channel restoration succeeds.
            /// </summary>
            public bool RestoreSucceeds { get; set; } = true;

            /// <summary>
            /// Gets or sets whether disposal throws after counting the call.
            /// </summary>
            public bool ThrowOnDispose { get; set; }

            /// <summary>
            /// Gets the number of manual requests received by this provider.
            /// </summary>
            public int ManualWriteCalls { get; private set; }

            /// <summary>
            /// Gets the number of channel-restoration requests.
            /// </summary>
            public int ChannelRestoreCalls { get; private set; }

            /// <summary>
            /// Gets the number of disposal calls.
            /// </summary>
            public int DisposeCalls { get; private set; }

            /// <summary>
            /// Gets chip indices acquired by successful manual requests.
            /// </summary>
            public HashSet<uint> OwnedChips { get; } = new();

            /// <summary>
            /// Gets the chip indices passed to scoped restoration.
            /// </summary>
            public List<uint> ChipRestoreCalls { get; } = new();

            /// <summary>
            /// Gets the owned chip indices cleared by disposal.
            /// </summary>
            public List<uint> DisposalRestoredChips { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardChipDevice chip)
            {
                return chip != null;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
            {
                return Array.Empty<MainboardSensorReading>();
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardFanControlChannel> GetFanControls(IMainboardChipAccess access, MainboardChipDevice chip)
            {
                if (!ChannelsVisible)
                {
                    return Array.Empty<MainboardFanControlChannel>();
                }

                return ChannelIDs.Select(channelID => new MainboardFanControlChannel
                {
                    ChipIndex        = chip.Index,
                    ChannelID        = channelID,
                    SensorID         = channelID,
                    Name             = channelID,
                    CanSetManualDuty = true,
                    CurrentMode      = MainboardFanControlMode.Unknown,
                }).ToArray();
            }

            /// <inheritdoc/>
            public bool TrySetManualFanDuty(IMainboardChipAccess access, MainboardChipDevice chip, string channelID, byte duty)
            {
                ++ManualWriteCalls;

                if (RejectWrites || !ChannelIDs.Contains(channelID))
                {
                    return false;
                }

                OwnedChips.Add(chip.Index);
                return true;
            }

            /// <inheritdoc/>
            public bool TrySetAutomaticFanControl(IMainboardChipAccess access, MainboardChipDevice chip, string channelID)
            {
                return false;
            }

            /// <inheritdoc/>
            public bool CanRestoreFanControl(MainboardFanControlChannel channel)
            {
                return channel != null && ChannelIDs.Contains(channel.ChannelID);
            }

            /// <inheritdoc/>
            public bool TryRestoreFanControl(MainboardFanControlChannel channel)
            {
                ++ChannelRestoreCalls;

                if (ThrowOnRestore || channel.ChannelID == ThrowOnChannelID)
                {
                    throw new InvalidOperationException("Simulated restoration failure.");
                }

                if (!RestoreSucceeds)
                {
                    return false;
                }

                OwnedChips.Remove(channel.ChipIndex);
                return true;
            }

            /// <inheritdoc/>
            public bool TryRestoreFanControls(uint chipIndex)
            {
                ChipRestoreCalls.Add(chipIndex);

                if (ThrowOnChipRestore)
                {
                    throw new InvalidOperationException("Simulated scoped restoration failure.");
                }

                OwnedChips.Remove(chipIndex);
                return true;
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                ++DisposeCalls;

                if (ThrowOnDispose)
                {
                    throw new InvalidOperationException("Simulated disposal failure.");
                }

                DisposalRestoredChips.AddRange(OwnedChips);

                OwnedChips.Clear();
            }

            #endregion
        }

        /// <summary>
        /// Enumerates two simulated chips and rejects register access.
        /// </summary>
        private sealed class TestAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Creates two chip identities for restoration tests.
            /// </summary>
            public TestAccess()
            {
                Chips = new[]
                {
                    CreateChip(0),
                    CreateChip(1),
                };
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the chips returned by enumeration.
            /// </summary>
            public IReadOnlyList<MainboardChipDevice> Chips { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                chips = Chips;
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

            #region Private

            /// <summary>
            /// Creates a simulated chip with the supplied index.
            /// </summary>
            /// <param name="index">The simulated chip index.</param>
            /// <returns>The chip identity.</returns>
            private static MainboardChipDevice CreateChip(uint index)
            {
                return new MainboardChipDevice(index, new MainboardChipInfo(),
                    new MainboardChipIdentity(MainboardChipVendor.Unknown, MainboardChipModel.Unknown, "Test", "Test chip"));
            }

            #endregion
        }

        #endregion
    }
}
