// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.Ports.Interop.Linux;

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Defines the libusb operations required by the Linux USBXpress transport.
    /// </summary>
    internal interface ILibUsbApi
    {
        /// <summary>
        /// Attaches the operating-system kernel driver to an interface.
        /// </summary>
        int AttachKernelDriver(IntPtr handle, int interfaceNumber);

        /// <summary>
        /// Claims exclusive access to an interface.
        /// </summary>
        int ClaimInterface(IntPtr handle, int interfaceNumber);

        /// <summary>
        /// Clears a halted endpoint.
        /// </summary>
        int ClearHalt(IntPtr handle, byte endpoint);

        /// <summary>
        /// Closes an open device handle.
        /// </summary>
        void CloseDevice(IntPtr handle);

        /// <summary>
        /// Detaches the operating-system kernel driver from an interface.
        /// </summary>
        int DetachKernelDriver(IntPtr handle, int interfaceNumber);

        /// <summary>
        /// Releases a libusb context.
        /// </summary>
        void Exit(IntPtr context);

        /// <summary>
        /// Releases a device list returned by <see cref="GetDeviceList"/>.
        /// </summary>
        void FreeDeviceList(IntPtr list, int unrefDevices);

        /// <summary>
        /// Gets the USB bus number for a device.
        /// </summary>
        byte GetBusNumber(IntPtr device);

        /// <summary>
        /// Gets the USB address for a device.
        /// </summary>
        byte GetDeviceAddress(IntPtr device);

        /// <summary>
        /// Gets the descriptor for a USB device.
        /// </summary>
        int GetDeviceDescriptor(IntPtr device, out LibUsbDeviceDescriptor descriptor);

        /// <summary>
        /// Gets the devices visible to a libusb context.
        /// </summary>
        IntPtr GetDeviceList(IntPtr context, out IntPtr list);

        /// <summary>
        /// Gets whether an interface currently has an active kernel driver.
        /// </summary>
        int GetKernelDriverActive(IntPtr handle, int interfaceNumber);

        /// <summary>
        /// Creates a new libusb context.
        /// </summary>
        int Initialize(out IntPtr context);

        /// <summary>
        /// Opens a USB device.
        /// </summary>
        int OpenDevice(IntPtr device, out IntPtr handle);

        /// <summary>
        /// Releases a previously claimed interface.
        /// </summary>
        int ReleaseInterface(IntPtr handle, int interfaceNumber);

        /// <summary>
        /// Performs a bulk endpoint transfer.
        /// </summary>
        int TransferBulk(IntPtr handle, byte endpoint, byte[] data, int length, out int transferred, uint timeout);

        /// <summary>
        /// Performs a USB control transfer.
        /// </summary>
        int TransferControl(IntPtr handle, byte requestType, byte request, ushort value, ushort index, IntPtr data, ushort length, uint timeout);
    }
}
