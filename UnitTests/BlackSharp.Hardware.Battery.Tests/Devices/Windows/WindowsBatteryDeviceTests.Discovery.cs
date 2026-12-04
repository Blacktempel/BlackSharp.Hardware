// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows;
using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Battery.Devices.Windows;
using BlackSharp.Hardware.Battery.Interop;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Windows
{
    public sealed partial class WindowsBatteryDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies that discovery skips malformed interfaces and transfers the valid system battery's handle.
        /// </summary>
        [TestMethod]
        public void Discovery_ContinuesPastInvalidInterfacesAndTransfersHandle()
        {
            // Arrange
            var setupApi = new ScriptedSetupApi(
                new IntPtr(121),
                InterfaceResult.EnumerationFailure,
                InterfaceResult.ShortSize,
                InterfaceResult.OversizedSize,
                InterfaceResult.DetailFailure,
                InterfaceResult.TruncatedDetail,
                InterfaceResult.UnterminatedPath,
                InterfaceResult.BlankPath,
                InterfaceResult.Valid);

            using var handle = CreateValidHandle();
            var access       = new FakeBatteryDeviceAccess { OpenedHandle = handle, QueryTag = 41 };

            // Act
            var batteries = WindowsBatteryDeviceEnumerator.GetSystemBatteries(setupApi, access);
            using var battery = batteries.Single();
            var closedDuringDiscovery = handle.IsClosed;
            battery.Dispose();

            // Assert
            Assert.AreEqual(1       , access.OpenCalls   );
            Assert.AreEqual(1       , access.QueryTagCalls);
            Assert.AreEqual(41u     , battery.BatteryTag );
            Assert.AreEqual("test-battery", battery.DevicePath);
            Assert.AreEqual("Replacement", battery.Name);
            Assert.AreEqual("BatteryManufactureName", battery.Manufacturer);
            Assert.AreEqual("BatterySerialNumber", battery.SerialNumber);
            Assert.AreEqual("BatteryUniqueID", battery.UniqueID);

            Assert.IsFalse(closedDuringDiscovery);
            Assert.IsTrue(handle.IsClosed);

            Assert.AreEqual(BatteryNativeMethods.BatteryDeviceInterfaceGuid, setupApi.RequestedInterfaceID);
            Assert.AreEqual(1, setupApi.CloseCalls);
        }

        /// <summary>
        /// Verifies rejected battery candidates do not retain their handles.
        /// </summary>
        /// <param name="failTag">Whether the tag query itself fails.</param>
        /// <param name="tag">The tag returned by the simulated device.</param>
        /// <param name="readInformation">Whether the metadata query succeeds.</param>
        /// <param name="systemBattery">Whether the battery advertises the system-battery capability.</param>
        [TestMethod]
        [DataRow(true,  41u, true,  true)]
        [DataRow(false, 0u,  true,  true)]
        [DataRow(false, 41u, false, true)]
        [DataRow(false, 41u, true,  false)]
        public void Discovery_ReleasesRejectedBatteryHandles(bool failTag, uint tag, bool readInformation, bool systemBattery)
        {
            // Arrange
            var setupApi     = new ScriptedSetupApi(new IntPtr(121), InterfaceResult.Valid);
            using var handle = CreateValidHandle();
            var information  = CreateInformation();

            information.Capabilities = systemBattery ? BatteryNativeMethods.BatterySystemBattery : 0u;
            var access = new FakeBatteryDeviceAccess
            {
                OpenedHandle         = handle,
                FailFirstTagQuery    = failTag,
                QueryTag             = tag,
                InformationSucceeded = readInformation,
                Information          = information,
            };

            // Act
            var batteries = WindowsBatteryDeviceEnumerator.GetSystemBatteries(setupApi, access);

            // Assert
            Assert.IsEmpty(batteries);

            Assert.IsTrue(handle.IsClosed);

            Assert.AreEqual(1, access.OpenCalls);
            Assert.AreEqual(1, setupApi.CloseCalls);
        }

        /// <summary>
        /// Verifies that an invalid handle is released. Discovery skips its metadata.
        /// </summary>
        [TestMethod]
        public void Discovery_DoesNotQueryAnInvalidBatteryHandle()
        {
            // Arrange
            var setupApi     = new ScriptedSetupApi(new IntPtr(121), InterfaceResult.Valid);
            using var handle = CreateInvalidHandle();
            var access       = new FakeBatteryDeviceAccess { OpenedHandle = handle };

            // Act
            var batteries = WindowsBatteryDeviceEnumerator.GetSystemBatteries(setupApi, access);

            // Assert
            Assert.IsEmpty(batteries);

            Assert.IsTrue(handle.IsClosed);

            Assert.AreEqual(0, access.QueryTagCalls);
            Assert.AreEqual(1, setupApi.CloseCalls);
        }

        /// <summary>
        /// Verifies that an invalid device set is neither enumerated nor closed.
        /// </summary>
        /// <param name="handle">The invalid device set handle.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void Discovery_SkipsInvalidInterfaceSets(int handle)
        {
            // Arrange
            var setupApi = new ScriptedSetupApi(new IntPtr(handle), InterfaceResult.Valid);
            var access   = new FakeBatteryDeviceAccess();

            // Act
            var batteries = WindowsBatteryDeviceEnumerator.GetSystemBatteries(setupApi, access);

            // Assert
            Assert.IsEmpty(batteries);

            Assert.AreEqual(0, access.OpenCalls);
            Assert.AreEqual(0, setupApi.CloseCalls);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Describes the simulated SetupAPI result for one interface.
        /// </summary>
        private enum InterfaceResult
        {
            /// <summary>
            /// Provides a valid, null-terminated battery path.
            /// </summary>
            Valid,

            /// <summary>
            /// Fails the indexed interface lookup.
            /// </summary>
            EnumerationFailure,

            /// <summary>
            /// Reports a record too small to contain the path.
            /// </summary>
            ShortSize,

            /// <summary>
            /// Reports a record too large for a managed length.
            /// </summary>
            OversizedSize,

            /// <summary>
            /// Fails the populated detail query.
            /// </summary>
            DetailFailure,

            /// <summary>
            /// Reports a short record after the buffer was allocated.
            /// </summary>
            TruncatedDetail,

            /// <summary>
            /// Returns an unterminated path.
            /// </summary>
            UnterminatedPath,

            /// <summary>
            /// Returns a whitespace-only path.
            /// </summary>
            BlankPath,
        }

        /// <summary>
        /// Writes scripted detail records to the buffers supplied by discovery.
        /// </summary>
        private sealed class ScriptedSetupApi : IWindowsBatterySetupApi
        {
            #region Constructor

            /// <summary>
            /// Sets the device set handle and ordered interface responses.
            /// </summary>
            /// <param name="handle">The handle to return when discovery opens the set.</param>
            /// <param name="results">The outcomes for indexed interfaces.</param>
            public ScriptedSetupApi(IntPtr handle, params InterfaceResult[] results)
            {
                _handle  = handle;
                _results = results;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Holds the device set handle presented to discovery.
            /// </summary>
            private readonly IntPtr _handle;

            /// <summary>
            /// Holds the scripted interface outcomes.
            /// </summary>
            private readonly InterfaceResult[] _results;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the interface class requested by discovery.
            /// </summary>
            public Guid RequestedInterfaceID { get; private set; }

            /// <summary>
            /// Gets the number of times discovery closed the set.
            /// </summary>
            public int CloseCalls { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IntPtr OpenPresentInterfaces(ref Guid interfaceID)
            {
                RequestedInterfaceID = interfaceID;
                return _handle;
            }

            /// <inheritdoc/>
            public bool TryGetInterface(IntPtr deviceInfoSet, ref Guid interfaceID, uint index, ref DeviceInterfaceData interfaceData, out int errorCode)
            {
                Assert.AreEqual(_handle          , deviceInfoSet);
                Assert.AreEqual(RequestedInterfaceID, interfaceID);
                Assert.AreEqual(Marshal.SizeOf<DeviceInterfaceData>(), interfaceData.Size);

                if (index >= _results.Length)
                {
                    errorCode = Win32ErrorCodes.NoMoreItems;
                    return false;
                }

                var result = _results[index];

                if (result == InterfaceResult.EnumerationFailure)
                {
                    errorCode = Win32ErrorCodes.NoSuchDevice;
                    return false;
                }

                interfaceData.Reserved = new IntPtr((int)index);
                errorCode              = 0;
                return true;
            }

            /// <inheritdoc/>
            public bool TryGetInterfaceDetail(
                IntPtr deviceInfoSet,
                ref DeviceInterfaceData interfaceData,
                IntPtr buffer,
                uint capacity,
                out uint requiredSize,
                out int errorCode)
            {
                Assert.AreEqual(_handle, deviceInfoSet);

                var result = _results[interfaceData.Reserved.ToInt32()];

                var path = result switch
                {
                    InterfaceResult.UnterminatedPath => "test-unterminated",
                    InterfaceResult.BlankPath        => " \0",
                    _                                => "test-battery\0",
                };

                requiredSize = result switch
                {
                    InterfaceResult.ShortSize     => 4,
                    InterfaceResult.OversizedSize => uint.MaxValue,
                    _                             => (uint)(sizeof(uint) + path.Length * sizeof(char)),
                };

                if (buffer == IntPtr.Zero)
                {
                    errorCode = Win32ErrorCodes.InsufficientBuffer;
                    return false;
                }

                Assert.AreEqual(IntPtr.Size == 8 ? 8 : 6, Marshal.ReadInt32(buffer));
                Assert.AreEqual(requiredSize, capacity);

                if (result == InterfaceResult.DetailFailure)
                {
                    errorCode = Win32ErrorCodes.NoSuchDevice;
                    return false;
                }

                if (result == InterfaceResult.TruncatedDetail)
                {
                    requiredSize = 4;
                }
                else
                {
                    Marshal.Copy(path.ToCharArray(), 0, IntPtr.Add(buffer, sizeof(uint)), path.Length);
                }

                errorCode = 0;
                return true;
            }

            /// <inheritdoc/>
            public void Close(IntPtr deviceInfoSet)
            {
                Assert.AreEqual(_handle, deviceInfoSet);
                ++CloseCalls;
            }

            #endregion
        }

        #endregion
    }
}
