// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using BlackSharp.Core.Interop.Windows.Structures;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.ACPI.Windows
{
    /// <summary>
    /// Queries thermal-zone device interfaces through Windows SetupAPI.
    /// </summary>
    /// <remarks>
    /// This adapter forwards calls to live SetupAPI device sets.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    internal sealed class WindowsAcpiThermalSetupApi : IWindowsAcpiThermalSetupApi
    {
        #region Constructor

        /// <summary>
        /// Initializes the stateless SetupAPI adapter.
        /// </summary>
        private WindowsAcpiThermalSetupApi()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stateless SetupAPI adapter.
        /// </summary>
        internal static WindowsAcpiThermalSetupApi Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public IntPtr OpenPresentInterfaces(ref Guid interfaceID)
        {
            return SetupApi.SetupDiGetClassDevs(
                ref interfaceID,
                IntPtr.Zero,
                IntPtr.Zero,
                SetupApi.DigcfPresent | SetupApi.DigcfDeviceInterface);
        }

        /// <inheritdoc/>
        public bool TryGetInterface(IntPtr deviceInfoSet, ref Guid interfaceID, uint index, ref DeviceInterfaceData interfaceData)
        {
            return SetupApi.SetupDiEnumDeviceInterfaces(deviceInfoSet, IntPtr.Zero, ref interfaceID, index, ref interfaceData);
        }

        /// <inheritdoc/>
        public bool TryGetInterfaceDetail(
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            IntPtr buffer,
            uint capacity,
            out uint requiredSize)
        {
            return SetupApi.SetupDiGetDeviceInterfaceDetail(deviceInfoSet, ref interfaceData, buffer, capacity, out requiredSize, IntPtr.Zero);
        }

        /// <inheritdoc/>
        public void Close(IntPtr deviceInfoSet)
        {
            SetupApi.SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }

        #endregion
    }
}
