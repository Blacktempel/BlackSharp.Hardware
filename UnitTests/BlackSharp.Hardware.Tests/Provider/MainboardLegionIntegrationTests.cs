// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Provider;
using BlackSharp.Hardware.SuperIO.Identity;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Tests.Provider
{
    /// <summary>
    /// Verifies aggregate mainboard discovery and fan restoration through a simulated native transport.
    /// </summary>
    [TestClass]
    public sealed class MainboardLegionIntegrationTests
    {
        #region Public

        /// <summary>
        /// Verifies that embedded-controller discovery determines whether the monitor exposes Legion controls.
        /// Discovered controls report write access as disabled.
        /// </summary>
        /// <param name="includeEmbeddedController">Whether embedded-controller discovery is enabled.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void MainboardDiscoveryIncludesValidatedLegion(bool includeEmbeddedController)
        {
            // Arrange
            using var backend = new LegionBackend();
            using var device  = new DriverDevice(backend);

            var factory = new MainboardProviderFactory(device, new MainboardHardwareProviderOptions
            {
                IncludeEmbeddedController = includeEmbeddedController,
                IncludeSuperIO            = false,
                IncludeOther              = false,
                LinuxHwmonPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
            });

            // Act
            using var monitor = HardwareMonitor.Create()
                .WithProvider("Mainboard", factory)
                .WithRediscoveryInterval(TimeSpan.Zero)
                .Open();

            var hardware = monitor.Hardware;

            // Assert
            Assert.AreEqual(includeEmbeddedController ? 1 : 0, hardware.Count);

            if (includeEmbeddedController)
            {
                Assert.AreEqual("Lenovo Legion EC", hardware[0].Model);
                Assert.AreEqual(2, hardware[0].Controls.Count);

                Assert.IsTrue(hardware[0].Controls.OfType<IFanControl>().All(control => !control.CanWrite));
            }
        }

        /// <summary>
        /// Verifies that automatic restoration remains callable through the monitor after a failed native write and refresh.
        /// </summary>
        [TestMethod]
        public void MonitorRestoresLegionAfterFailedWriteAndRefresh()
        {
            // Arrange
            using var backend = new LegionBackend();
            using var device  = new DriverDevice(backend);

            var factory = new MainboardProviderFactory(device, new MainboardHardwareProviderOptions
            {
                IncludeEmbeddedController = true,
                IncludeSuperIO            = false,
                IncludeOther              = false,
                EnableFanControlWrites    = true,
                LinuxHwmonPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
            });

            using var monitor = HardwareMonitor.Create()
                .WithProvider("Mainboard", factory)
                .WithRediscoveryInterval(TimeSpan.Zero)
                .Open();

            var hardware = monitor.Hardware.Single();
            var control  = hardware.Controls.OfType<IFanControl>().First();

            // Act
            var written = monitor.TrySetManualFanDutyPercent(hardware, control, 33);

            monitor.Refresh();

            var canRestore = control.CanSetAutomaticMode;
            var restored   = monitor.TrySetAutomaticFanControl(hardware, control);

            // Assert
            Assert.IsFalse(written);
            Assert.IsTrue(canRestore);
            Assert.IsTrue(restored);
            Assert.IsFalse(backend.RecoveryPending);

            Assert.AreEqual(1, backend.RestoreCount);
            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);
        }

        /// <summary>
        /// Verifies that rediscovery retains the active hardware instance and its manual fan target.
        /// </summary>
        [TestMethod]
        public void MainboardRediscoveryPreservesActiveLegionOwner()
        {
            // Arrange
            using var backend = new LegionBackend { FailWrites = false };
            using var device  = new DriverDevice(backend);

            var factory = new MainboardProviderFactory(device, new MainboardHardwareProviderOptions
            {
                IncludeEmbeddedController = true,
                IncludeSuperIO            = false,
                IncludeOther              = false,
                EnableFanControlWrites    = true,
                LinuxHwmonPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
            });

            using var monitor = HardwareMonitor.Create()
                .WithProvider("Mainboard", factory)
                .WithRediscoveryInterval(TimeSpan.Zero)
                .Open();

            var hardware = monitor.Hardware.Single();
            var control  = hardware.Controls.OfType<IFanControl>().First();

            // Act
            var written = monitor.TrySetManualFanDutyPercent(hardware, control, 33);

            monitor.Rediscover();
            monitor.Refresh();

            // Assert
            Assert.IsTrue(written);

            Assert.AreSame(hardware, monitor.Hardware.Single());

            Assert.AreEqual(33D, control.ManualDutyPercent);
            Assert.AreEqual(FanControlMode.ManualDuty, control.CurrentMode);
            Assert.AreEqual(0, backend.RestoreCount);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Creates mainboard providers with the simulated device.
        /// </summary>
        private sealed class MainboardProviderFactory : IHardwareProviderFactory<MainboardHardwareProvider>
        {
            #region Constructor

            /// <summary>
            /// Stores the simulated device and its discovery options.
            /// </summary>
            /// <param name="device">The device backed by the test backend.</param>
            /// <param name="options">The mainboard discovery options.</param>
            public MainboardProviderFactory(DriverDevice device, MainboardHardwareProviderOptions options)
            {
                _device  = device;
                _options = options;
            }

            #endregion

            #region Fields

            /// <summary>
            /// The simulated device supplied by the test.
            /// </summary>
            private readonly DriverDevice                     _device;

            /// <summary>
            /// The mainboard discovery options.
            /// </summary>
            private readonly MainboardHardwareProviderOptions _options;

            #endregion

            #region Public

            /// <summary>
            /// Creates a mainboard provider using the simulated device.
            /// </summary>
            /// <param name="driver">The unused monitor driver.</param>
            /// <returns>The configured mainboard provider.</returns>
            public MainboardHardwareProvider CreateProvider(DriverDevice driver)
            {
                return new MainboardHardwareProvider(_device, _options);
            }

            #endregion
        }

        /// <summary>
        /// Simulates a native transport for the Lenovo Legion embedded controller.
        /// </summary>
        private sealed class LegionBackend : NativeHardwareBackend
        {
            #region Properties

            /// <summary>
            /// Gets whether this simulated backend is available, which is always true.
            /// </summary>
            public override bool IsAvailable => true;

            /// <summary>
            /// Gets the empty path returned by this simulated backend.
            /// </summary>
            public override string ExtractedFilePath => string.Empty;

            /// <summary>
            /// Gets whether the failed write still requires restoration.
            /// </summary>
            public bool RecoveryPending { get; private set; }

            /// <summary>
            /// Gets the number of fan-table restore requests received.
            /// </summary>
            public int RestoreCount { get; private set; }

            /// <summary>
            /// Gets or sets whether target writes simulate an incomplete update.
            /// </summary>
            public bool FailWrites { get; set; } = true;

            /// <summary>
            /// Gets or sets the fake native session's modified fan-table mask.
            /// </summary>
            private uint ManualMask { get; set; }

            /// <summary>
            /// Gets or sets the raw target from the most recent SetTarget request.
            /// </summary>
            private byte TargetRaw { get; set; }

            /// <summary>
            /// Gets whether this backend requests hardware synchronization, which is always false.
            /// </summary>
            protected override bool RequiresHardwareSynchronization => false;

            #endregion

            #region Public

            /// <summary>
            /// Validates packet metadata, updates simulated fan state and writes a telemetry response.
            /// </summary>
            /// <param name="controlCode">The unused I/O control code.</param>
            /// <param name="inputBuffer">The request packet to read.</param>
            /// <param name="inputBufferSize">The required packet size in bytes.</param>
            /// <param name="outputBuffer">The destination for a successful response.</param>
            /// <param name="outputBufferSize">The capacity, which must match the request size.</param>
            /// <param name="bytesReturned">Receives the packet size on success, or zero on failure.</param>
            /// <param name="errorCode">Receives one on failure, or zero on success.</param>
            /// <returns>Whether the simulated request completed successfully.</returns>
            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                bytesReturned = 0;
                errorCode     = 1;

                if (inputBufferSize != Marshal.SizeOf<LenovoLegionEcPacket>() || outputBufferSize != inputBufferSize)
                {
                    return false;
                }

                var packet = Marshal.PtrToStructure<LenovoLegionEcPacket>(inputBuffer);

                if (packet.Size != inputBufferSize || packet.Version != InteropConstants.LENOVO_LEGION_EC_ACCESS_VERSION)
                {
                    return false;
                }

                // A scripted target write can fail after changing the fan state, leaving restoration pending.
                switch (packet.Operation)
                {
                    case LenovoLegionEcOperation.SetTarget:
                    {
                        ManualMask |= 1U << (int)packet.FanIndex;
                        TargetRaw   = (byte)packet.TargetRaw;

                        if (FailWrites)
                        {
                            RecoveryPending = true;
                            return false;
                        }

                    } break;
                    case LenovoLegionEcOperation.Query when RecoveryPending:
                        return false;
                    case LenovoLegionEcOperation.Restore:
                    {
                        ++RestoreCount;

                        RecoveryPending = false;
                        ManualMask     &= ~(1U << (int)packet.FanIndex);
                    } break;
                    case LenovoLegionEcOperation.Release:
                    {
                        RecoveryPending = false;
                        ManualMask      = 0;
                    } break;
                }

                // Return fixed register measurements with the current simulated fan-control state.
                packet.Fan1Raw           = 2300;
                packet.Fan2Raw           = 2500;
                packet.CpuTemperature    = 52;
                packet.GpuTemperature    = 47;
                packet.SensorTemperature = 40;
                packet.Fan1MaximumRaw    = 47;
                packet.Fan2MaximumRaw    = 48;
                packet.ManualMask        = ManualMask;
                packet.Fan1TargetRaw     = TargetRaw;

                Marshal.StructureToPtr(packet, outputBuffer, false);

                bytesReturned = inputBufferSize;
                errorCode     = 0;

                return true;
            }

            /// <summary>
            /// Leaves the simulated state unchanged.
            /// </summary>
            public override void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
