// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Battery.Devices;
using BlackSharp.Hardware.Battery.Devices.Windows;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Enums;
using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;
using BlackSharp.Hardware.Battery.Provider;
using BlackSharp.Hardware.Battery.Sensors;
using Microsoft.Win32.SafeHandles;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Windows
{
    /// <summary>
    /// Verifies Windows battery device recovery, native-access failure and provider behavior.
    /// </summary>
    [TestClass]
    public sealed partial class WindowsBatteryDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies successful status, temperature and estimated-time reads.
        /// </summary>
        [TestMethod]
        public void ReadValues_NormalizesMetadata()
        {
            // Arrange
            var access = new FakeBatteryDeviceAccess
            {
                Status      = new BatteryStatus { Capacity = 42, Voltage = 12_000, Rate = -5_000 },
                UInt32Value = 1234,
            };

            using var handle = CreateValidHandle();

            // Act and assert
            using var device = new BatteryDevice(
                null,
                handle,
                7,
                CreateInformation(),
                " ",
                null,
                null,
                null,
                access);

            Assert.AreEqual(string.Empty               , device.DevicePath   );
            Assert.AreEqual("Battery"                  , device.Name         );
            Assert.AreEqual(string.Empty               , device.Manufacturer );
            Assert.AreEqual(string.Empty               , device.SerialNumber );
            Assert.AreEqual(string.Empty               , device.UniqueID     );
            Assert.AreEqual("LION"                     , device.ChemistryCode);
            Assert.AreEqual(BatteryChemistry.LithiumIon, device.Chemistry    );

            Assert.IsTrue(device.IsAttached);

            Assert.IsTrue(device.TryReadStatus(out var status));
            Assert.AreEqual(42U, status.Capacity);

            Assert.IsTrue(device.TryReadTemperature(out var temperature));
            Assert.AreEqual(1234U, temperature);

            Assert.IsTrue(device.TryReadEstimatedTime(out var seconds));
            Assert.AreEqual(1234U, seconds);

            device.Dispose();
            device.Dispose();

            Assert.IsFalse(device.IsAttached);
            Assert.IsFalse(device.TryReadStatus(out _));
            Assert.IsFalse(device.TryReadTemperature(out _));
        }

        /// <summary>
        /// Verifies that stale tags are refreshed before a status read is retried.
        /// </summary>
        [TestMethod]
        public void TryReadStatus_RefreshesStaleTag()
        {
            // Arrange
            var access = new FakeBatteryDeviceAccess
            {
                QueryTag    = 9,
                Information = CreateInformation(),
            };

            access.StatusResults.Enqueue(new NativeResult(false, Win32ErrorCodes.NoSuchDevice));
            access.StatusResults.Enqueue(new NativeResult(true, 0));

            using var device = new BatteryDevice(
                "battery-path",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Original",
                "Vendor",
                "Serial",
                "Unique",
                access);

            // Act and assert
            Assert.IsTrue(device.TryReadStatus(out _));

            Assert.AreEqual(9U           , device.BatteryTag   );
            Assert.AreEqual("Replacement", device.Name         );
            Assert.AreEqual(1            , access.QueryTagCalls);
            Assert.AreEqual(2            , access.StatusCalls  );
        }

        /// <summary>
        /// Verifies scalar-query recovery and detachment after a repeated stale-tag failure.
        /// </summary>
        [TestMethod]
        public void TryReadTemperature_DetachesAfterRepeatedStaleFailure()
        {
            // Arrange
            var access = new FakeBatteryDeviceAccess
            {
                QueryTag    = 11,
                Information = CreateInformation(),
            };

            access.UInt32Results.Enqueue(new NativeResult(false, Win32ErrorCodes.FileNotFound));
            access.UInt32Results.Enqueue(new NativeResult(false, Win32ErrorCodes.NoSuchDevice));

            using var device = new BatteryDevice(
                "battery-path",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                access);

            // Act and assert
            Assert.IsFalse(device.TryReadTemperature(out var value));
            Assert.AreEqual(0U, value);

            Assert.IsFalse(device.IsAttached);

            Assert.AreEqual(0U                      , device.BatteryTag   );
            Assert.AreEqual(BatteryChemistry.Unknown, device.Chemistry    );
            Assert.AreEqual(string.Empty            , device.ChemistryCode);
        }

        /// <summary>
        /// Verifies a full device reopen when the existing handle cannot provide a replacement tag.
        /// </summary>
        [TestMethod]
        public void TryReadEstimatedTime_ReopensDeviceForStaleTag()
        {
            // Arrange
            var access = new FakeBatteryDeviceAccess
            {
                QueryTag          = 15,
                Information       = CreateInformation(),
                FailFirstTagQuery = true,
                OpenedHandle      = CreateValidHandle(),
                UInt32Value       = 777,
            };

            access.UInt32Results.Enqueue(new NativeResult(false, Win32ErrorCodes.NoSuchDevice));
            access.UInt32Results.Enqueue(new NativeResult(true, 0));

            using var device = new BatteryDevice(
                "battery-path",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                access);

            // Act and assert
            Assert.IsTrue(device.TryReadEstimatedTime(out var value));
            Assert.AreEqual(777U, value            );
            Assert.AreEqual(1   , access.OpenCalls );
            Assert.AreEqual(15U , device.BatteryTag);
        }

        /// <summary>
        /// Verifies non-stale failures, invalid replacement handles and non-system battery rejection.
        /// </summary>
        [TestMethod]
        public void TryReadStatus_RejectsUnrecoverableFailures()
        {
            // Arrange
            var access = new FakeBatteryDeviceAccess();

            access.StatusResults.Enqueue(new NativeResult(false, 5));

            // Act and assert
            using (var device = new BatteryDevice(
                "battery-path",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                access))
            {
                Assert.IsFalse(device.TryReadStatus(out _));
            }

            var reopenAccess = new FakeBatteryDeviceAccess
            {
                OpenedHandle = CreateInvalidHandle(),
            };

            using (var detachedDevice = new BatteryDevice(
                string.Empty,
                CreateInvalidHandle(),
                0,
                default(BatteryInformation),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                reopenAccess))
            {
                Assert.IsFalse(detachedDevice.TryReadStatus(out _));
            }

            using (var invalidReplacementDevice = new BatteryDevice(
                "battery-path",
                CreateInvalidHandle(),
                0,
                default(BatteryInformation),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                reopenAccess))
            {
                Assert.IsFalse(invalidReplacementDevice.TryReadStatus(out _));

                Assert.AreEqual(1, reopenAccess.OpenCalls);
            }

            var nonSystemAccess = new FakeBatteryDeviceAccess
            {
                OpenedHandle = CreateValidHandle(),
                QueryTag     = 8,
                Information  = default(BatteryInformation),
            };

            using var nonSystemDevice = new BatteryDevice(
                "battery-path",
                CreateInvalidHandle(),
                0,
                default(BatteryInformation),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                nonSystemAccess);

            Assert.IsFalse(nonSystemDevice.TryReadStatus(out _));
        }

        /// <summary>
        /// Verifies constructor validation and native access behavior for invalid handles.
        /// </summary>
        [TestMethod]
        public void NativeAccess_InvalidDevices()
        {
            if (!PlatformOperatingSystem.IsWindows())
            {
                Assert.Inconclusive("Windows native battery access is available only on Windows.");
            }

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new BatteryDevice(string.Empty, null, 0, default(BatteryInformation), null, null, null, null, new FakeBatteryDeviceAccess()));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new BatteryDevice(string.Empty, CreateValidHandle(), 0, default(BatteryInformation), null, null, null, null, null));

            using var invalidHandle = CreateInvalidHandle();

            var access = WindowsBatteryDeviceAccess.Instance;

            using var opened = access.OpenDevice("\\\\?\\blacksharp-nonexistent-" + Guid.NewGuid().ToString("N"));

            Assert.IsTrue(opened.IsInvalid);

            Assert.IsFalse(access.TryQueryBatteryTag(invalidHandle, out _, out _));
            Assert.IsFalse(access.TryQueryBatteryInformation(invalidHandle, 1, out _, out _));
            Assert.IsFalse(access.TryQueryUInt32(invalidHandle, 1, BatteryQueryInformationLevel.BatteryTemperature, out _, out _));
            Assert.IsFalse(access.TryReadStatus(invalidHandle, 1, out _, out _));

            Assert.AreEqual(string.Empty, access.QueryString(invalidHandle, 1, BatteryQueryInformationLevel.BatteryDeviceName));

            var query = new BatteryQueryInformation
            {
                BatteryTag       = 1,
                InformationLevel = BatteryQueryInformationLevel.BatteryDeviceName,
            };

            Assert.IsFalse(BatteryNativeMethods.TryQueryString(invalidHandle, query, out var text));
            Assert.AreEqual(string.Empty, text);

            Assert.IsFalse(BatteryNativeMethods.TryQueryString(invalidHandle, query, out text, out _));
            Assert.IsFalse(BatteryNativeMethods.TryQueryUInt32(invalidHandle, BatteryNativeMethods.IoctlBatteryQueryTag, 0U, out _));
            Assert.IsFalse(BatteryNativeMethods.TryQueryUInt32(invalidHandle, BatteryNativeMethods.IoctlBatteryQueryTag, 0U, out _, out _));
        }

        /// <summary>
        /// Verifies that the platform provider starts with an empty hardware collection.
        /// </summary>
        [TestMethod]
        public void WindowsProvider_DefaultState()
        {
            // Act
            var provider = new BatteryHardwareProvider();

            // Assert
            Assert.IsEmpty(provider.Hardware);
        }

        /// <summary>
        /// Verifies provider discovery through a deterministic battery-device boundary.
        /// </summary>
        [TestMethod]
        public void ProviderDiscoversDevicesThroughConfiguredBoundary()
        {
            // Arrange
            var enumerator = new TestBatteryEnumerator();
            var provider   = new BatteryHardwareProvider(enumerator, new BatteryHardwareProviderOptions());

            // Act
            var typed        = provider.DiscoverBatteryHardware();
            var common       = provider.DiscoverHardware();
            var rediscovered = provider.RediscoverHardware();

            // Assert
            Assert.AreEqual(1, typed.Count         );
            Assert.AreEqual(1, common.Count        );
            Assert.AreEqual(1, rediscovered.Count  );
            Assert.AreEqual(3, enumerator.ScanCount);

            Assert.AreSame(typed[0], common[0]      );
            Assert.AreSame(typed[0], rediscovered[0]);
        }

        /// <summary>
        /// Verifies that battery discovery disposes an unreadable device and still publishes the readable one.
        /// </summary>
        [TestMethod]
        public void ProviderDisposesUnreadableDeviceAndContinuesDiscovery()
        {
            // Arrange
            using var handle = CreateValidHandle();

            var access       = new FakeBatteryDeviceAccess { ThrowOnStatusRead = true };
            using var broken = new BatteryDevice("broken", handle, 7, CreateInformation(),
                "Broken", "Manufacturer", "BrokenSerial", "BrokenUID", access);

            using var readable = CreateProviderDevice();
            var enumerator     = new TestBatteryEnumerator { Devices = new[] { broken, readable } };
            var provider       = new BatteryHardwareProvider(enumerator, new BatteryHardwareProviderOptions());

            // Act
            var discovered = provider.DiscoverBatteryHardware();

            // Assert
            Assert.HasCount(1, discovered);

            Assert.AreEqual(readable.SerialNumber, discovered[0].SerialNumber);

            Assert.IsTrue(discovered[0].LastRefreshSucceeded);
            Assert.IsTrue(handle.IsClosed);
            Assert.IsTrue(readable.IsAttached);

            Assert.AreEqual(1, access.StatusCalls);
        }

        /// <summary>
        /// Verifies that an enumeration exception produces an empty result.
        /// </summary>
        [TestMethod]
        public void ProviderContainsEnumerationFailure()
        {
            // Arrange
            var enumerator = new TestBatteryEnumerator { ThrowOnEnumeration = true };
            var provider   = new BatteryHardwareProvider(enumerator, new BatteryHardwareProviderOptions());

            // Act
            var discovered = provider.DiscoverBatteryHardware();

            // Assert
            Assert.IsEmpty(discovered);
            Assert.IsEmpty(provider.Hardware);

            Assert.AreEqual(1, enumerator.ScanCount);
        }

        /// <summary>
        /// Verifies repeated stale status failure, non-stale scalar failure and information-query failure.
        /// </summary>
        [TestMethod]
        public void Recovery_RemainingFailures()
        {
            // Arrange
            var staleAccess = new FakeBatteryDeviceAccess();

            staleAccess.StatusResults.Enqueue(new NativeResult(false, Win32ErrorCodes.NoSuchDevice));
            staleAccess.StatusResults.Enqueue(new NativeResult(false, Win32ErrorCodes.FileNotFound));

            // Act and assert
            using (var staleDevice = new BatteryDevice(
                "battery-path",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                staleAccess))
            {
                Assert.IsFalse(staleDevice.TryReadStatus(out _));
                Assert.IsFalse(staleDevice.IsAttached);
            }

            var scalarAccess = new FakeBatteryDeviceAccess();

            scalarAccess.UInt32Results.Enqueue(new NativeResult(false, 5));

            using (var scalarDevice = new BatteryDevice(
                "battery-path",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                scalarAccess))
            {
                Assert.IsFalse(scalarDevice.TryReadEstimatedTime(out _));
            }

            var informationAccess = new FakeBatteryDeviceAccess
            {
                InformationSucceeded = false,
                OpenedHandle         = CreateValidHandle(),
            };

            using var informationDevice = new BatteryDevice(
                "battery-path",
                CreateInvalidHandle(),
                0,
                default(BatteryInformation),
                "Battery",
                string.Empty,
                string.Empty,
                string.Empty,
                informationAccess);

            Assert.IsFalse(informationDevice.TryReadStatus(out _));
        }

        /// <summary>
        /// Verifies null-terminated string trimming and the battery sensor overload.
        /// </summary>
        [TestMethod]
        public void NativeHelpers_BoundaryValues()
        {
            // Act and assert
            Assert.AreEqual(string.Empty, BatteryNativeMethods.TrimNullTerminator(null)            );
            Assert.AreEqual("value"     , BatteryNativeMethods.TrimNullTerminator("value\0ignored"));
            Assert.AreEqual("value"     , BatteryNativeMethods.TrimNullTerminator("value")         );

            var sensor = new BatterySensor("battery/sensor", "Test", SensorType.Level, null)
            {
                Value = 12.5,
            };

            Assert.AreEqual("battery/sensor", sensor.ID        );
            Assert.AreEqual("Test"          , sensor.Name      );
            Assert.AreEqual(SensorType.Level, sensor.SensorType);
            Assert.AreEqual(12.5            , sensor.Value     );
            Assert.AreEqual(string.Empty    , sensor.Unit      );

            Assert.ThrowsExactly<ArgumentException>(() => new BatterySensor(" ", "Test", SensorType.Level, "%"));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a non-owning handle value recognized as invalid on every supported platform.
        /// </summary>
        private static SafeFileHandle CreateInvalidHandle()
        {
            return new SafeFileHandle(new IntPtr(-1), false);
        }

        /// <summary>
        /// Creates representative battery capabilities and chemistry metadata.
        /// </summary>
        private static BatteryInformation CreateInformation()
        {
            return new BatteryInformation
            {
                Capabilities        = BatteryNativeMethods.BatterySystemBattery,
                Chemistry0          = (byte)'L',
                Chemistry1          = (byte)'I',
                Chemistry2          = (byte)'O',
                Chemistry3          = (byte)'N',
                DesignedCapacity    = 60_000,
                FullChargedCapacity = 55_000,
                CycleCount          = 10,
            };
        }

        /// <summary>
        /// Creates a deterministic battery device for provider discovery tests.
        /// </summary>
        /// <returns>A new test battery device.</returns>
        private static BatteryDevice CreateProviderDevice()
        {
            var access = new FakeBatteryDeviceAccess
            {
                Status = new BatteryStatus
                {
                    Capacity = 42,
                    Voltage  = 12_000,
                    Rate     = -5_000,
                },
                UInt32Value = 1234,
            };

            return new BatteryDevice(
                "provider-battery",
                CreateValidHandle(),
                7,
                CreateInformation(),
                "Battery",
                "Manufacturer",
                "Serial",
                "Unique",
                access);
        }

        /// <summary>
        /// Creates a non-owning handle value accepted as valid by <see cref="SafeFileHandle"/>.
        /// </summary>
        private static SafeFileHandle CreateValidHandle()
        {
            return new SafeFileHandle(new IntPtr(123), false);
        }

        /// <summary>
        /// Represents a queued native call outcome.
        /// </summary>
        readonly struct NativeResult
        {
            #region Constructor

            /// <summary>
            /// Initializes a queued native result.
            /// </summary>
            public NativeResult(bool succeeded, int errorCode)
            {
                Succeeded = succeeded;
                ErrorCode = errorCode;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the native error code.
            /// </summary>
            public int ErrorCode { get; }

            /// <summary>
            /// Gets whether the call succeeds.
            /// </summary>
            public bool Succeeded { get; }

            #endregion
        }

        /// <summary>
        /// Supplies deterministic device access and programmable native failures.
        /// </summary>
        sealed class FakeBatteryDeviceAccess : IBatteryDeviceAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets whether the first tag query fails.
            /// </summary>
            public bool FailFirstTagQuery { get; set; }

            /// <summary>
            /// Gets or sets the battery information returned by the fake.
            /// </summary>
            public BatteryInformation Information { get; set; } = CreateInformation();

            /// <summary>
            /// Gets or sets whether the battery-information query succeeds.
            /// </summary>
            public bool InformationSucceeded { get; set; } = true;

            /// <summary>
            /// Gets or sets the handle returned when reopening the device.
            /// </summary>
            public SafeFileHandle OpenedHandle { get; set; }

            /// <summary>
            /// Gets the number of open calls.
            /// </summary>
            public int OpenCalls { get; private set; }

            /// <summary>
            /// Gets or sets the replacement battery tag.
            /// </summary>
            public uint QueryTag { get; set; } = 7;

            /// <summary>
            /// Gets the number of tag-query calls.
            /// </summary>
            public int QueryTagCalls { get; private set; }

            /// <summary>
            /// Gets or sets the status returned by the fake.
            /// </summary>
            public BatteryStatus Status { get; set; }

            /// <summary>
            /// Gets the queued status outcomes.
            /// </summary>
            public Queue<NativeResult> StatusResults { get; } = new Queue<NativeResult>();

            /// <summary>
            /// Gets the number of status calls.
            /// </summary>
            public int StatusCalls { get; private set; }

            /// <summary>
            /// Gets or sets whether status reads throw an I/O exception.
            /// </summary>
            public bool ThrowOnStatusRead { get; set; }

            /// <summary>
            /// Gets the queued scalar-query outcomes.
            /// </summary>
            public Queue<NativeResult> UInt32Results { get; } = new Queue<NativeResult>();

            /// <summary>
            /// Gets or sets the scalar value returned by the fake.
            /// </summary>
            public uint UInt32Value { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public SafeFileHandle OpenDevice(string devicePath)
            {
                ++OpenCalls;

                return OpenedHandle;
            }

            /// <inheritdoc/>
            public bool TryQueryBatteryInformation(SafeFileHandle handle, uint batteryTag, out BatteryInformation information, out int errorCode)
            {
                information = Information;
                errorCode   = 0;

                return InformationSucceeded;
            }

            /// <inheritdoc/>
            public bool TryQueryBatteryTag(SafeFileHandle handle, out uint batteryTag, out int errorCode)
            {
                ++QueryTagCalls;

                if (FailFirstTagQuery && QueryTagCalls == 1)
                {
                    batteryTag = 0;
                    errorCode  = Win32ErrorCodes.NoSuchDevice;

                    return false;
                }

                batteryTag = QueryTag;
                errorCode  = 0;

                return true;
            }

            /// <inheritdoc/>
            public bool TryQueryUInt32(SafeFileHandle handle, uint batteryTag, BatteryQueryInformationLevel informationLevel, out uint value, out int errorCode)
            {
                var result = UInt32Results.Count == 0 ? new NativeResult(true, 0) : UInt32Results.Dequeue();

                value     = result.Succeeded ? UInt32Value : 0;
                errorCode = result.ErrorCode;

                return result.Succeeded;
            }

            /// <inheritdoc/>
            public bool TryReadStatus(SafeFileHandle handle, uint batteryTag, out BatteryStatus status, out int errorCode)
            {
                ++StatusCalls;

                if (ThrowOnStatusRead)
                {
                    throw new IOException("Simulated battery failure.");
                }

                var result = StatusResults.Count == 0 ? new NativeResult(true, 0) : StatusResults.Dequeue();

                status    = result.Succeeded ? Status : default(BatteryStatus);
                errorCode = result.ErrorCode;

                return result.Succeeded;
            }

            /// <inheritdoc/>
            public string QueryString(SafeFileHandle handle, uint batteryTag, BatteryQueryInformationLevel informationLevel)
            {
                return informationLevel == BatteryQueryInformationLevel.BatteryDeviceName
                    ? "Replacement"
                    : informationLevel.ToString();
            }

            #endregion
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies a fresh synthetic endpoint per battery scan.
        /// </summary>
        private sealed class TestBatteryEnumerator : IBatteryDeviceEnumerator
        {
            #region Properties

            /// <summary>
            /// Gets the number of enumeration requests.
            /// </summary>
            internal int ScanCount { get; private set; }

            /// <summary>
            /// Gets or sets the scripted devices in enumeration order, or null to create a fresh default device.
            /// </summary>
            internal IReadOnlyList<IBatteryDevice> Devices { get; set; }

            /// <summary>
            /// Gets or sets whether the enumeration fails.
            /// </summary>
            internal bool ThrowOnEnumeration { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<IBatteryDevice> GetDevices()
            {
                ++ScanCount;

                if (ThrowOnEnumeration)
                {
                    throw new IOException("Simulated enumeration failure.");
                }

                return Devices ?? new[] { CreateProviderDevice() };
            }

            #endregion
        }

        #endregion
    }
}
