// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports.Interop.Linux;
using System.Diagnostics.CodeAnalysis;
using static BlackSharp.IO.Ports.Interop.Linux.LibUsb;

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Provides the native libusb implementation used by the Linux USBXpress transport.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class NativeLibUsbApi : ILibUsbApi
    {
        #region Fields

        /// <summary>
        /// Gets the shared native libusb adapter.
        /// </summary>
        internal static readonly NativeLibUsbApi Instance = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public int AttachKernelDriver(IntPtr handle, int interfaceNumber) => libusb_attach_kernel_driver(handle, interfaceNumber);

        /// <inheritdoc/>
        public int ClaimInterface(IntPtr handle, int interfaceNumber) => libusb_claim_interface(handle, interfaceNumber);

        /// <inheritdoc/>
        public int ClearHalt(IntPtr handle, byte endpoint) => libusb_clear_halt(handle, endpoint);

        /// <inheritdoc/>
        public void CloseDevice(IntPtr handle) => libusb_close(handle);

        /// <inheritdoc/>
        public int DetachKernelDriver(IntPtr handle, int interfaceNumber) => libusb_detach_kernel_driver(handle, interfaceNumber);

        /// <inheritdoc/>
        public void Exit(IntPtr context) => libusb_exit(context);

        /// <inheritdoc/>
        public void FreeDeviceList(IntPtr list, int unrefDevices) => libusb_free_device_list(list, unrefDevices);

        /// <inheritdoc/>
        public byte GetBusNumber(IntPtr device) => libusb_get_bus_number(device);

        /// <inheritdoc/>
        public byte GetDeviceAddress(IntPtr device) => libusb_get_device_address(device);

        /// <inheritdoc/>
        public int GetDeviceDescriptor(IntPtr device, out LibUsbDeviceDescriptor descriptor) => libusb_get_device_descriptor(device, out descriptor);

        /// <inheritdoc/>
        public IntPtr GetDeviceList(IntPtr context, out IntPtr list) => libusb_get_device_list(context, out list);

        /// <inheritdoc/>
        public int GetKernelDriverActive(IntPtr handle, int interfaceNumber) => libusb_kernel_driver_active(handle, interfaceNumber);

        /// <inheritdoc/>
        public int Initialize(out IntPtr context) => libusb_init(out context);

        /// <inheritdoc/>
        public int OpenDevice(IntPtr device, out IntPtr handle) => libusb_open(device, out handle);

        /// <inheritdoc/>
        public int ReleaseInterface(IntPtr handle, int interfaceNumber) => libusb_release_interface(handle, interfaceNumber);

        /// <inheritdoc/>
        public int TransferBulk(IntPtr handle, byte endpoint, byte[] data, int length, out int transferred, uint timeout) => libusb_bulk_transfer(handle, endpoint, data, length, out transferred, timeout);

        /// <inheritdoc/>
        public int TransferControl(IntPtr handle, byte requestType, byte request, ushort value, ushort index, IntPtr data, ushort length, uint timeout) => libusb_control_transfer(handle, requestType, request, value, index, data, length, timeout);

        #endregion
    }
}
