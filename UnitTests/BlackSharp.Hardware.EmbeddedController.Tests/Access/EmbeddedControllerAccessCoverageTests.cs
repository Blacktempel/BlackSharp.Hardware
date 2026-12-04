// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.FanControl;
using BlackSharp.Hardware.EmbeddedController.FanControl.Provider;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Verifies managed embedded-controller access routing independently from physical hardware.
    /// </summary>
    [TestClass]
    public sealed class EmbeddedControllerAccessCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies every driver-backed EC address space and command transport.
        /// </summary>
        [TestMethod]
        public void DriverAccessRoutesEveryEmbeddedControllerTransport()
        {
            // Arrange
            var backend = new ZeroNativeHardwareBackend();
            var device  = new DriverDevice(backend);
            var access  = new DriverHardwareAccess(device);
            var chip    = CreateChip();

            // Act and assert
            Assert.IsTrue(access.TryReadIoPortByte(0x62, out _));
            Assert.IsTrue(access.TryWriteIoPortByte(0x62, 1));
            Assert.IsTrue(access.TryReadIndexedIoPortByte(0x2E, 1, out _));
            Assert.IsTrue(access.TryWriteIndexedIoPortByte(0x2E, 1, 2));
            Assert.IsTrue(access.TryExecuteSmiCall(1, 2, out _));
            Assert.IsTrue(access.TryWriteSmiCall(1, 2));
            Assert.IsTrue(access.TryReadPciConfigurationByte(0, 0, out _));
            Assert.IsTrue(access.TryWritePciConfigurationByte(0, 0, 1));
            Assert.IsTrue(access.TryReadPhysicalMemoryByte(0, out _));
            Assert.IsTrue(access.TryWritePhysicalMemoryByte(0, 1));

            foreach (var kind in (EmbeddedControllerMmioReadKind[])Enum.GetValues(typeof(EmbeddedControllerMmioReadKind)))
            {
                Assert.IsTrue(access.TryReadEmbeddedControllerMmioValue(kind, 0, sizeof(uint), out _));
            }

            foreach (var kind in (AcpiEmbeddedControllerExternalAccessKind[])Enum.GetValues(typeof(AcpiEmbeddedControllerExternalAccessKind)))
            {
                _ = access.TryReadEmbeddedControllerByte(chip, 0, 1, 2, kind, out _);
                _ = access.TryWriteEmbeddedControllerByte(chip, 0, 1, 2, kind, 3);
            }

            Assert.IsFalse(access.TryReadEmbeddedControllerByte(null, 0, 1, 2, AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand, out _));
            Assert.IsFalse(access.TryWriteEmbeddedControllerByte(null, 0, 1, 2, AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand, 3));
            Assert.IsFalse(access.TryReadEmbeddedControllerByte(chip, 0, 256, 2, AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand, out _));
            Assert.IsFalse(access.TryWriteEmbeddedControllerByte(chip, 0, 256, 2, AcpiEmbeddedControllerExternalAccessKind.EmbeddedControllerCommand, 3));
            Assert.IsFalse(access.TryReadEmbeddedControllerByte(chip, 0, ushort.MaxValue, 2, AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo, out _));
            Assert.IsFalse(access.TryWriteEmbeddedControllerByte(chip, 0, ushort.MaxValue, 2, AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo, 3));

            Assert.ThrowsExactly<ArgumentNullException>(() => new DriverHardwareAccess(null));

            device.Dispose();
        }

        /// <summary>
        /// Verifies ordered fallback and MMIO filtering in the composite external accessor.
        /// </summary>
        [TestMethod]
        public void CompositeAccessUsesFirstSuccessfulCompatibleAccessor()
        {
            // Arrange
            var failing    = new TestExternalAccess(false);
            var successful = new TestExternalAccess(true);
            var access     = new CompositeAcpiEmbeddedControllerExternalAccess(null, failing, successful);

            // Act and assert
            Assert.IsTrue(access.TryReadEmbeddedControllerByte(null, 0, 0, 0, default, out var value));
            Assert.AreEqual((byte)42, value);

            Assert.IsTrue(access.TryWriteEmbeddedControllerByte(null, 0, 0, 0, default, 1));
            Assert.IsTrue(access.TryReadEmbeddedControllerMmioValue(default, 0, sizeof(uint), out var raw));
            Assert.AreEqual(42UL, raw);

            var empty = new CompositeAcpiEmbeddedControllerExternalAccess(null);

            Assert.IsFalse(empty.TryReadEmbeddedControllerByte(null, 0, 0, 0, default, out value));

            Assert.AreEqual((byte)0, value);

            Assert.IsFalse(empty.TryWriteEmbeddedControllerByte(null, 0, 0, 0, default, 1));
            Assert.IsFalse(empty.TryReadEmbeddedControllerMmioValue(default, 0, sizeof(uint), out raw));

            Assert.AreEqual(0UL, raw);

            _ = new CompositeAcpiEmbeddedControllerExternalAccess((IAcpiEmbeddedControllerExternalAccess[])null);
        }

        /// <summary>
        /// Verifies the embedded-controller fan-control facade, hardware model and diagnostic report projection.
        /// </summary>
        [TestMethod]
        public void HardwareAndFanControlFacadesProjectCompleteManagedModels()
        {
            // Arrange
            var chip           = CreateChip();
            var chipAccess     = new TestMainboardChipAccess(chip);
            var externalAccess = new TestExternalAccess(true);
            var readerOptions = new EmbeddedControllerReaderOptions
            {
                Mainboard            = new MainboardIdentity("ASUS", "Test Board"),
                BoardProfiles        = Array.Empty<ISuperIOBoardProfile>(),
                ExternalAccess       = externalAccess,
                IncludeHiddenSensors = true,
            };

            var reader = new EmbeddedControllerReader(
                chipAccess,
                new IEmbeddedControllerSensorProvider[] { new TestSensorProvider() },
                readerOptions);
            var fanOptions = new EmbeddedControllerFanControlOptions
            {
                Mainboard                           = readerOptions.Mainboard,
                BoardProfiles                       = Array.Empty<ISuperIOBoardProfile>(),
                ExternalAccess                      = externalAccess,
                EnableFanControlWrites              = true,
                EnableFanCurveWrites                = true,
                EnableFanControlConfigurationWrites = true,
            };

            var backend  = new EmbeddedControllerFanControlBackend(chipAccess, fanOptions);
            var hardware = new EmbeddedControllerHardware(chip, reader, backend);

            hardware.Refresh();
            hardware.RefreshFanControls();

            // Act and assert
            _ = hardware.ID;

            Assert.AreEqual("Test Board"         , hardware.Name        );
            Assert.AreEqual("ASUS"               , hardware.Manufacturer);
            Assert.AreEqual("Embedded Controller", hardware.Model       );

            _ = hardware.HardwareType;
            _ = hardware.SerialNumber;
            _ = hardware.Information;
            _ = hardware.Sensors;
            _ = hardware.Controls;
            _ = hardware.SubHardware;

            StringAssert.Contains(hardware.GetReport(), "EmbeddedController");

            var controller = (IFanControlController)hardware;
            var missingControl = new MainboardFanControlChannel
            {
                ChannelID = "Missing",
                Name      = "Missing",
            };

            Assert.IsFalse(controller.TrySetAutomaticFanControl(missingControl));
            Assert.IsFalse(controller.TrySetFanControlMode(missingControl, FanControlMode.Automatic));
            Assert.IsFalse(controller.TrySetManualFanDutyPercent(missingControl, 50));

            Assert.IsNotNull(backend.GetFanControls());
            Assert.IsNotNull(backend.GetFanControls(chip));

            Assert.IsFalse(backend.TrySetManualFanDutyPercent(missingControl, 50));
            Assert.IsFalse(backend.TrySetManualFanDuty(chip.Index, "Missing", 128));
            Assert.IsFalse(backend.TrySetFanControlMode(missingControl, MainboardFanControlMode.ManualDuty));
            Assert.IsFalse(backend.TrySetAutomaticFanControl(missingControl));
            Assert.IsFalse(backend.TrySetFanControlCurve(missingControl, Array.Empty<MainboardFanControlCurvePoint>()));
            Assert.IsFalse(backend.TrySetFanControlConfiguration(missingControl, new MainboardFanControlConfiguration()));
            Assert.IsFalse(backend.TryRestoreFanControl(missingControl));

            _ = new EmbeddedControllerFanControlBackend(chipAccess, readerOptions);

            Assert.ThrowsExactly<ArgumentNullException>(() => new EmbeddedControllerFanControlBackend(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new EmbeddedControllerHardware(null, reader, backend));
            Assert.ThrowsExactly<ArgumentNullException>(() => new EmbeddedControllerHardware(chip, null, backend));
            Assert.ThrowsExactly<ArgumentNullException>(() => new EmbeddedControllerHardware(chip, reader, null));
        }

        /// <summary>
        /// Verifies discovery and write routing for every ACPI EC fan-control protocol family.
        /// </summary>
        [TestMethod]
        public void AcpiFanControlProviderExercisesEveryConfiguredTransport()
        {
            // Arrange
            var profileIDs = new uint[]
            {
                0xF0EC0750,
                0xF0EC0771,
                0xF0EC0772,
                0x000000AB,
                0xF0EC0603,
                0xF0EC0802,
                0xF0EC0803,
                0xFE0DEC01,
            };
            var access         = new TestMainboardChipAccess();
            var externalAccess = new MailboxExternalAccess();
            var smiAccess      = new TestSmiAccess();

            // Act and Assert
            // Check each ACPI profile's channels and control commands.
            foreach (var profileID in profileIDs)
            {
                var chip = CreateChip(profileID);
                var options = new EmbeddedControllerFanControlOptions
                {
                    Mainboard      = new MainboardIdentity("Test", "Board"),
                    BoardProfiles  = Array.Empty<ISuperIOBoardProfile>(),
                    ExternalAccess = externalAccess,
                    SmiAccess      = smiAccess,
                };

                options.ProfileIDs[chip.Index] = profileID;
                var provider = new AcpiEmbeddedControllerFanControlProvider(options);

                Assert.IsTrue(provider.Supports(chip));

                Assert.AreEqual(0, provider.ReadSensors(access, chip).Count);

                _ = provider.ReadSensors(access, options.Mainboard, chip);
                _ = provider.ReadSensors(access, options.Mainboard, chip, options);

                var channels = provider.GetFanControls(access, chip);

                Assert.IsGreaterThan(0, channels.Count, $"No fan controls were created for profile 0x{profileID:X8}.");

                Assert.AreEqual(channels.Count, provider.GetFanControls(access, options.Mainboard, chip).Count         );
                Assert.AreEqual(channels.Count, provider.GetFanControls(access, options.Mainboard, chip, options).Count);

                // Verify each channel's metadata before exercising its control commands.
                foreach (var channel in channels)
                {
                    Assert.IsNotNull(channel.ChannelID);
                    Assert.IsNotNull(channel.FanControlTransport);

                    Assert.AreEqual(2, channel.Registers.Count);

                    Assert.IsTrue(
                        provider.TrySetManualFanDuty(access, chip, channel.ChannelID, 128),
                        $"Manual fan write failed for profile 0x{profileID:X8}, channel {channel.ChannelID}."
                    );
                    Assert.IsTrue(provider.TrySetFanControlMode(access, chip, channel.ChannelID, MainboardFanControlMode.ManualDuty));

                    var automatic = provider.TrySetAutomaticFanControl(access, chip, channel.ChannelID);

                    Assert.AreEqual(channel.CanSetAutomaticMode, automatic);
                    Assert.AreEqual(
                        channel.CanSetAutomaticMode,
                        provider.TrySetFanControlMode(access, chip, channel.ChannelID, MainboardFanControlMode.AutomaticTemperature));
                }
            }

            var emptyOptions = new EmbeddedControllerFanControlOptions
            {
                Mainboard     = MainboardIdentity.Empty,
                BoardProfiles = Array.Empty<ISuperIOBoardProfile>(),
            };
            var unmatchedProvider = new AcpiEmbeddedControllerFanControlProvider(emptyOptions);
            var unmatchedChip     = CreateChip(0xDEADBEEF);

            Assert.AreEqual(0, unmatchedProvider.GetFanControls(access, unmatchedChip).Count);

            Assert.IsFalse(unmatchedProvider.TrySetManualFanDuty(access, unmatchedChip, "missing", byte.MaxValue));
            Assert.IsFalse(unmatchedProvider.TrySetAutomaticFanControl(access, unmatchedChip, "missing"));
            Assert.IsFalse(unmatchedProvider.TrySetFanControlMode(access, unmatchedChip, "missing", MainboardFanControlMode.Unknown));

            Assert.ThrowsExactly<ArgumentNullException>(() => new AcpiEmbeddedControllerFanControlProvider(null));

            _ = new AcpiEmbeddedControllerFanControlProvider();
        }

        /// <summary>
        /// Verifies Dell BIOS EC sensor discovery and restricted manual fan writes.
        /// </summary>
        [TestMethod]
        public void DellBiosFanControlProviderProjectsAvailableChannelsAndWritesDuty()
        {
            // Arrange
            var chip = new MainboardChipDevice(
                7,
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
            var access   = new DellMailboxAccess(chip);
            var provider = new DellBiosEmbeddedControllerFanControlProvider();

            // Act and assert
            Assert.IsTrue(provider.Supports(chip));

            var sensors  = provider.ReadSensors(access, chip);
            var channels = provider.GetFanControls(access, chip);

            Assert.AreEqual(10, sensors.Count(sensor => sensor.SensorType == MainboardSensorType.Temperature));
            Assert.AreEqual(3 , sensors.Count(sensor => sensor.SensorType == MainboardSensorType.Fan)        );
            Assert.AreEqual(3 , channels.Count                                                               );

            foreach (var channel in channels)
            {
                Assert.AreEqual(3, channel.Registers.Count);

                Assert.IsTrue(provider.TrySetManualFanDuty(access, chip, channel.ChannelID, 73));

                Assert.IsFalse(provider.TrySetAutomaticFanControl(access, chip, channel.ChannelID));
            }

            Assert.IsFalse(provider.TrySetManualFanDuty(access, chip, null, 1));
            Assert.IsFalse(provider.TrySetManualFanDuty(access, chip, "DELL.EC.FAN0", 1));
            Assert.IsFalse(provider.TrySetManualFanDuty(access, chip, "DELL.EC.FAN4", 1));
            Assert.IsFalse(provider.TrySetManualFanDuty(access, chip, "DELL.EC.FANX", 1));
            Assert.IsFalse(provider.TrySetAutomaticFanControl(access, chip, "DELL.EC.FAN1"));
            Assert.IsFalse(new DellBiosEmbeddedControllerFanControlProvider().Supports(CreateChip()));

            Assert.AreEqual("DELL.EC.FAN1", DellBiosEmbeddedControllerSensorProvider.CreateFanID(0));

            Assert.IsNotNull(DellBiosEmbeddedControllerSensorProvider.GetFanName(99));

            Assert.IsFalse(DellBiosEmbeddedControllerSensorProvider.IsFanAvailable(0));
            Assert.IsFalse(DellBiosEmbeddedControllerSensorProvider.IsFanAvailable(byte.MaxValue));

            Assert.IsTrue(DellBiosEmbeddedControllerSensorProvider.IsFanAvailable(1));

            Assert.IsFalse(DellBiosEmbeddedControllerSensorProvider.TryWriteRuntimeByte(null, chip, 0, 0));
        }

        /// <summary>
        /// Verifies that the optional Windows vendor mailbox rejects unsupported and disposed operations.
        /// </summary>
        [TestMethod]
        public void WindowsVendorMailboxRejectsUnsupportedAndDisposedOperations()
        {
            // Arrange
            var access = new WindowsAsusAcpiEmbeddedControllerExternalAccess();

            // Act and assert
            Assert.IsFalse(access.TryReadEmbeddedControllerByte(
                CreateChip(),
                0,
                1,
                0,
                AcpiEmbeddedControllerExternalAccessKind.None,
                out _));

            Assert.IsFalse(access.TryWriteEmbeddedControllerByte(
                CreateChip(),
                0,
                1,
                0,
                AcpiEmbeddedControllerExternalAccessKind.VendorMailbox,
                1));

            access.Dispose();
            access.Dispose();

            Assert.IsFalse(access.TryReadEmbeddedControllerByte(
                CreateChip(),
                0,
                1,
                0,
                AcpiEmbeddedControllerExternalAccessKind.VendorMailbox,
                out _));
        }

        /// <summary>
        /// Verifies injected reader construction and aggregate reads through simulated access.
        /// </summary>
        [TestMethod]
        public void ReaderWithInjectedIdentityHandlesAggregateReads()
        {
            // Arrange
            var chip   = CreateChip();
            var access = new TestMainboardChipAccess(chip);
            var reader = new EmbeddedControllerReader(
                access,
                EmbeddedControllerReader.CreateDefaultProviders(),
                new EmbeddedControllerReaderOptions
                {
                    Mainboard     = new MainboardIdentity("Test", "Test Board"),
                    BoardProfiles = Array.Empty<ISuperIOBoardProfile>(),
                });

            // Act and assert
            Assert.IsTrue(reader.Supports(chip));

            Assert.IsFalse(reader.Supports(null));

            _ = reader.ReadSensors();
            _ = reader.ReadSensors(chip);

            Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadSensors(null));

            Assert.IsGreaterThanOrEqualTo(3, EmbeddedControllerReader.CreateDefaultProviders().Count);

            Assert.IsNotNull(EmbeddedControllerReader.CreateDefaultExternalAccess(access));

            Assert.AreSame(access, EmbeddedControllerReader.CreateDefaultSmiAccess(access));
        }

        /// <summary>
        /// Verifies that duplicate fan descriptions are merged and the writable implementation wins.
        /// </summary>
        [TestMethod]
        public void HardwareFanControlMergePrefersWritableChannelAndIsolatesFailures()
        {
            // Arrange
            var controls    = new List<MainboardFanControlChannel>();
            var indexes     = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var controllers = new Dictionary<string, IFanControlController>(StringComparer.OrdinalIgnoreCase);
            var readOnly = new MainboardFanControlChannel
            {
                Name     = "Fan",
                SensorID = "FAN1",
            };
            var writable = new MainboardFanControlChannel
            {
                Name             = "Fan",
                SensorID         = "FAN1",
                CanSetManualDuty = true,
            };
            var readOnlyController = new TestFanControlController();
            var writableController = new TestFanControlController();
            // Act and assert
            EmbeddedControllerHardware.AddFanControls(
                controls,
                indexes,
                controllers,
                new[] { readOnly },
                readOnlyController);
            EmbeddedControllerHardware.AddFanControls(
                controls,
                indexes,
                controllers,
                new[] { writable },
                writableController);

            Assert.AreEqual(1, controls.Count);

            Assert.AreSame(writable, controls[0]);
            Assert.AreSame(writableController, controllers.Single().Value);

            Func<IReadOnlyList<MainboardFanControlChannel>> failingSource = () => throw new InvalidOperationException();

            EmbeddedControllerHardware.TryAddFanControls(
                controls,
                indexes,
                controllers,
                failingSource,
                writableController);

            Assert.AreEqual(1, controls.Count);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a representative embedded-controller chip descriptor.
        /// </summary>
        private static MainboardChipDevice CreateChip(uint rawChipID = 0)
        {
            return new MainboardChipDevice(
                0,
                new MainboardChipInfo
                {
                    AccessKind = MainboardChipAccessKind.AcpiEc,
                    RawChipID  = rawChipID,
                },
                new MainboardChipIdentity(
                    MainboardChipVendor.AcpiEmbeddedController,
                    MainboardChipModel.AsusAS99127,
                    "ACPI",
                    "Embedded Controller"));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides a deterministic native backend returning zero-initialized successful packets.
        /// </summary>
        private sealed class ZeroNativeHardwareBackend : NativeHardwareBackend
        {
            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            /// <inheritdoc/>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                for (int index = 0; index < outputBufferSize; ++index)
                {
                    Marshal.WriteByte(outputBuffer, index, 0);
                }

                bytesReturned = outputBufferSize;
                errorCode     = 0;

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Provides selectable success behavior for composite routing tests.
        /// </summary>
        private sealed class TestExternalAccess : IAcpiEmbeddedControllerExternalAccess, IEmbeddedControllerMmioAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a test accessor.
            /// </summary>
            public TestExternalAccess(bool succeeds)
            {
                _succeeds = succeeds;
            }

            #endregion

            #region Fields

            readonly bool _succeeds;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryReadEmbeddedControllerByte(
                MainboardChipDevice chip,
                uint profileID,
                ushort register,
                byte index,
                AcpiEmbeddedControllerExternalAccessKind accessKind,
                out byte value)
            {
                value = _succeeds ? (byte)42 : (byte)0;

                return _succeeds;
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
                return _succeeds;
            }

            /// <inheritdoc/>
            public bool TryReadEmbeddedControllerMmioValue(
                EmbeddedControllerMmioReadKind kind,
                uint registerOffset,
                byte width,
                out ulong value)
            {
                value = _succeeds ? 42UL : 0;

                return _succeeds;
            }

            #endregion
        }

        /// <summary>
        /// Provides an always-ready indexed mailbox for ACPI EC write tests.
        /// </summary>
        private sealed class MailboxExternalAccess : IAcpiEmbeddedControllerExternalAccess
        {
            #region Public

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

                return true;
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
                return true;
            }

            #endregion
        }

        /// <summary>
        /// Records successful SMI reads and writes for the SMI fan-control profile.
        /// </summary>
        private sealed class TestSmiAccess : ISmiCallAccess
        {
            #region Public

            /// <inheritdoc/>
            public bool TryExecuteSmiCall(ushort command, ushort argument, out ushort result)
            {
                result = 0;

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteSmiCall(ushort command, ushort argument)
            {
                return true;
            }

            #endregion
        }

        /// <summary>
        /// Emulates the Dell BIOS mailbox response sequence for temperatures and fan RPMs.
        /// </summary>
        private sealed class DellMailboxAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a Dell BIOS mailbox test accessor.
            /// </summary>
            public DellMailboxAccess(params MainboardChipDevice[] chips)
            {
                _chips = chips;
            }

            #endregion

            #region Fields

            readonly IReadOnlyList<MainboardChipDevice> _chips;

            byte _argument0;

            byte _operation;

            byte _command;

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

                if (registerIndex == 0x82 || registerIndex == 0x8A)
                {
                    value = 0;
                    return true;
                }

                if (_command == 0x2C && registerIndex == 0x85)
                {
                    value = _argument0;
                    return true;
                }

                if (_command == 0x2E && registerIndex == 0x84)
                {
                    value = _operation == 0 ? (byte)1 : (byte)10;
                    return true;
                }

                if (_command == 0x2E && registerIndex == 0x85)
                {
                    value = 10;
                    return true;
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
                    _operation = value;
                }
                else if (registerIndex == 0x82)
                {
                    _command = value;
                }

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Supplies a minimal writable fan-control controller for merge-routing tests.
        /// </summary>
        private sealed class TestFanControlController : IFanControlController
        {
            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
            }

            /// <inheritdoc/>
            public bool TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
            {
                return true;
            }

            /// <inheritdoc/>
            public bool TrySetFanControlMode(IFanControl control, FanControlMode mode)
            {
                return true;
            }

            /// <inheritdoc/>
            public bool TrySetAutomaticFanControl(IFanControl control)
            {
                return true;
            }

            #endregion
        }

        /// <summary>
        /// Provides deterministic chip enumeration and register values.
        /// </summary>
        private sealed class TestMainboardChipAccess : IMainboardChipAccess, ISmiCallAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes the test accessor.
            /// </summary>
            public TestMainboardChipAccess(params MainboardChipDevice[] chips)
            {
                _chips = chips;
            }

            #endregion

            #region Fields

            readonly IReadOnlyList<MainboardChipDevice> _chips;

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
                value   = 1;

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
                return true;
            }

            /// <inheritdoc/>
            public bool TryExecuteSmiCall(ushort command, ushort argument, out ushort result)
            {
                result = 0;

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteSmiCall(ushort command, ushort argument)
            {
                return true;
            }

            #endregion
        }

        /// <summary>
        /// Supplies a complete representative sensor reading to the reader and report builder.
        /// </summary>
        private sealed class TestSensorProvider : IEmbeddedControllerSensorProvider
        {
            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardChipDevice chip)
            {
                return true;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(
                IMainboardChipAccess access,
                MainboardIdentity mainboard,
                MainboardChipDevice chip,
                EmbeddedControllerReaderOptions options)
            {
                return new[]
                {
                    new MainboardSensorReading
                    {
                        SensorID    = "EC.TEMP1",
                        Name        = "Temperature",
                        SensorType  = MainboardSensorType.Temperature,
                        Register    = 1,
                        RawValue    = 42,
                        Value       = 42,
                        Unit        = "°C",
                        ProfileName = "Test",
                        BoardVendor = mainboard.Manufacturer,
                        BoardName   = mainboard.ProductName,
                    },
                };
            }

            #endregion
        }

        #endregion
    }
}
