// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;

namespace BlackSharp.Hardware.Battery.Devices.Windows
{
    /// <summary>
    /// Supplies the SetupAPI operations required to find present battery interfaces.
    /// </summary>
    internal interface IWindowsBatterySetupApi
    {
        #region Public

        /// <summary>
        /// Opens a set of present interfaces in the supplied device class.
        /// </summary>
        /// <param name="interfaceID">The device interface class ID.</param>
        /// <returns>The device set handle, or an invalid handle on failure.</returns>
        IntPtr OpenPresentInterfaces(ref Guid interfaceID);

        /// <summary>
        /// Retrieves the interface record at the supplied index.
        /// </summary>
        /// <param name="deviceInfoSet">The open device set handle.</param>
        /// <param name="interfaceID">The device interface class ID.</param>
        /// <param name="index">The zero-based interface index.</param>
        /// <param name="interfaceData">The native record to populate.</param>
        /// <param name="errorCode">Receives the native failure code.</param>
        /// <returns><see langword="true"/> if the record was read.</returns>
        bool TryGetInterface(IntPtr deviceInfoSet, ref Guid interfaceID, uint index, ref DeviceInterfaceData interfaceData, out int errorCode);

        /// <summary>
        /// Queries the required size or contents of a device interface detail record.
        /// </summary>
        /// <param name="deviceInfoSet">The open device set handle.</param>
        /// <param name="interfaceData">The interface to query.</param>
        /// <param name="buffer">The destination buffer, or zero for a size query.</param>
        /// <param name="capacity">The destination capacity in bytes.</param>
        /// <param name="requiredSize">Receives the required size in bytes.</param>
        /// <param name="errorCode">Receives the native failure code.</param>
        /// <returns><see langword="true"/> if the detail record was written.</returns>
        bool TryGetInterfaceDetail(
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            IntPtr buffer,
            uint capacity,
            out uint requiredSize,
            out int errorCode);

        /// <summary>
        /// Releases the open device set handle.
        /// </summary>
        /// <param name="deviceInfoSet">The device set handle to close.</param>
        void Close(IntPtr deviceInfoSet);

        #endregion
    }
}
