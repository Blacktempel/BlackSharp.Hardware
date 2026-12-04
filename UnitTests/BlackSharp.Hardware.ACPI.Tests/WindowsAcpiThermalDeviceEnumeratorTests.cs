// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.ACPI.Windows;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.ACPI.Tests
{
    /// <summary>
    /// Verifies discovery from scripted SetupAPI device interface records.
    /// </summary>
    [TestClass]
    public sealed class WindowsAcpiThermalDeviceEnumeratorTests
    {
        #region Public

        /// <summary>
        /// Verifies that discovery skips unavailable or empty details, including a path missing its terminator.
        /// </summary>
        [TestMethod]
        public void EnumeratesOnlyUsablePathsAndClosesTheDeviceSet()
        {
            // Arrange
            var source = new ScriptedSetupApi(null, string.Empty, "  ", "unterminated", "zone-a", "zone-b")
            {
                UnterminatedIndex = 3,
            };

            // Act
            var paths = WindowsAcpiThermalDeviceEnumerator.EnumerateDevicePaths(source);

            // Assert
            Assert.AreEqual(new Guid("4afa3d51-74a7-11d0-be5e-00a0c9062857"), source.RequestedInterfaceID);
            CollectionAssert.AreEqual(new[] { "zone-a", "zone-b" }, paths.ToArray());
            Assert.AreEqual(source.Handle, source.ClosedHandle);
        }

        /// <summary>
        /// Verifies that a failed open does not query or close a device set.
        /// </summary>
        /// <param name="handle">An invalid device set handle.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void FailedOpenDoesNotQueryOrCloseTheHandle(int handle)
        {
            // Arrange
            var source = new ScriptedSetupApi { Handle = new IntPtr(handle) };

            // Act
            var paths = WindowsAcpiThermalDeviceEnumerator.EnumerateDevicePaths(source);

            // Assert
            Assert.IsEmpty(paths);
            Assert.AreEqual(0, source.InterfaceRequests);
            Assert.IsNull(source.ClosedHandle);
        }

        /// <summary>
        /// Verifies that an exception does not leak the open device set.
        /// </summary>
        [TestMethod]
        public void FailedEnumerationClosesTheDeviceSet()
        {
            // Arrange
            var source = new ScriptedSetupApi { FaultIndex = 0 };

            // Act and assert
            Assert.ThrowsExactly<IOException>(() => WindowsAcpiThermalDeviceEnumerator.EnumerateDevicePaths(source));

            // Assert
            Assert.AreEqual(source.Handle, source.ClosedHandle);
        }

        /// <summary>
        /// Verifies that a reported second-read size outside the requested buffer does not become a device path.
        /// </summary>
        /// <param name="secondReadSize">The number of bytes reported by the device detail read.</param>
        [TestMethod]
        [DataRow(4U)]
        [DataRow(100U)]
        public void InvalidSecondReadSizeDoesNotPublishAPath(uint secondReadSize)
        {
            // Arrange
            var source = new ScriptedSetupApi("malformed", "readable")
            {
                FirstReturnedSize = secondReadSize,
            };

            // Act
            var paths = WindowsAcpiThermalDeviceEnumerator.EnumerateDevicePaths(source);

            // Assert
            Assert.AreEqual("readable", paths.Single());
            Assert.AreEqual(source.Handle, source.ClosedHandle);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies synthetic device details in the same UTF-16 layout used by SetupAPI.
        /// </summary>
        private sealed class ScriptedSetupApi : IWindowsAcpiThermalSetupApi
        {
            #region Constructor

            /// <summary>
            /// Initializes the device details for the scripted set.
            /// </summary>
            /// <param name="paths">The available path text at each index, or null for missing details.</param>
            public ScriptedSetupApi(params string[] paths)
            {
                _paths = paths;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the details associated with each synthetic interface index.
            /// </summary>
            private readonly string[] _paths;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the handle returned by the open operation.
            /// </summary>
            public IntPtr Handle { get; set; } = new(1);

            /// <summary>
            /// Gets the device interface class ID requested by discovery.
            /// </summary>
            public Guid RequestedInterfaceID { get; private set; }

            /// <summary>
            /// Gets the number of attempted interface reads.
            /// </summary>
            public int InterfaceRequests { get; private set; }

            /// <summary>
            /// Gets the released handle, or no value if no close was requested.
            /// </summary>
            public IntPtr? ClosedHandle { get; private set; }

            /// <summary>
            /// Gets or sets the optional index at which enumeration throws.
            /// </summary>
            public int? FaultIndex { get; set; }

            /// <summary>
            /// Gets or sets the optional index at which the written path lacks a terminating zero.
            /// </summary>
            public int? UnterminatedIndex { get; set; }

            /// <summary>
            /// Gets or sets the size returned after copying the first device detail.
            /// </summary>
            public uint? FirstReturnedSize { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public IntPtr OpenPresentInterfaces(ref Guid interfaceID)
            {
                RequestedInterfaceID = interfaceID;

                return Handle;
            }

            /// <inheritdoc/>
            public bool TryGetInterface(IntPtr deviceInfoSet, ref Guid interfaceID, uint index, ref DeviceInterfaceData interfaceData)
            {
                ++InterfaceRequests;

                Assert.AreEqual(Handle, deviceInfoSet);
                Assert.AreEqual(RequestedInterfaceID, interfaceID);
                Assert.AreEqual(Marshal.SizeOf(typeof(DeviceInterfaceData)), interfaceData.Size);

                if (index == FaultIndex)
                {
                    throw new IOException("The device set is unavailable.");
                }

                interfaceData.Reserved = new IntPtr(index);

                return index < _paths.Length;
            }

            /// <inheritdoc/>
            public bool TryGetInterfaceDetail(
                IntPtr deviceInfoSet,
                ref DeviceInterfaceData interfaceData,
                IntPtr buffer,
                uint capacity,
                out uint requiredSize)
            {
                Assert.AreEqual(Handle, deviceInfoSet);

                var index = interfaceData.Reserved.ToInt32();
                var path  = _paths[index];

                if (path == null)
                {
                    requiredSize = 0;

                    return false;
                }

                var payload  = (path + (index == UnterminatedIndex ? string.Empty : "\0")).ToCharArray();
                requiredSize = (uint)(sizeof(uint) + payload.Length * sizeof(char));

                if (buffer == IntPtr.Zero)
                {
                    Assert.AreEqual(0U, capacity);

                    return false;
                }

                Assert.AreEqual(requiredSize, capacity);
                Assert.AreEqual(IntPtr.Size == 8 ? 8 : 6, Marshal.ReadInt32(buffer));

                Marshal.Copy(payload, 0, IntPtr.Add(buffer, sizeof(uint)), payload.Length);

                if (index == 0 && FirstReturnedSize.HasValue)
                {
                    requiredSize = FirstReturnedSize.Value;
                }

                return true;
            }

            /// <inheritdoc/>
            public void Close(IntPtr deviceInfoSet)
            {
                ClosedHandle = deviceInfoSet;
            }

            #endregion
        }

        #endregion
    }
}
