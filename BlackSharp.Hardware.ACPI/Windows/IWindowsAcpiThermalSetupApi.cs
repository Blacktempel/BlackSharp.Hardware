// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;

namespace BlackSharp.Hardware.ACPI.Windows
{
    /// <summary>
    /// Provides the device interface queries used for Windows thermal-zone discovery.
    /// </summary>
    internal interface IWindowsAcpiThermalSetupApi
    {
        #region Public

        /// <summary>
        /// Opens the present devices in the specified interface class.
        /// </summary>
        /// <param name="interfaceID">The device interface class ID.</param>
        /// <returns>The device set handle or an invalid handle on failure.</returns>
        IntPtr OpenPresentInterfaces(ref Guid interfaceID);

        /// <summary>
        /// Reads the native data for an interface at the specified index.
        /// </summary>
        /// <param name="deviceInfoSet">The device set handle.</param>
        /// <param name="interfaceID">The device interface class ID.</param>
        /// <param name="index">The zero-based interface index.</param>
        /// <param name="interfaceData">The initialized native record to populate.</param>
        /// <returns><see langword="true"/> when the interface was read.</returns>
        bool TryGetInterface(IntPtr deviceInfoSet, ref Guid interfaceID, uint index, ref DeviceInterfaceData interfaceData);

        /// <summary>
        /// Queries the size or contents of a device interface detail record.
        /// </summary>
        /// <param name="deviceInfoSet">The device set handle.</param>
        /// <param name="interfaceData">The native interface record.</param>
        /// <param name="buffer">The destination buffer or zero to query the size.</param>
        /// <param name="capacity">The destination capacity in bytes.</param>
        /// <param name="requiredSize">The required size in bytes.</param>
        /// <returns><see langword="true"/> when the detail record was written.</returns>
        bool TryGetInterfaceDetail(
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            IntPtr buffer,
            uint capacity,
            out uint requiredSize);

        /// <summary>
        /// Closes an open device interface set.
        /// </summary>
        /// <param name="deviceInfoSet">The device set handle to release.</param>
        void Close(IntPtr deviceInfoSet);

        #endregion
    }
}
