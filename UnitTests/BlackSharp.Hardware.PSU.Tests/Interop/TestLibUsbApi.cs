// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.IO.Ports.Interop.Linux;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PSU.Tests.Interop
{
    /// <summary>
    /// Provides deterministic libusb behavior for USBXpress transport tests.
    /// </summary>
    internal sealed class TestLibUsbApi : ILibUsbApi
    {
        #region Properties

        /// <summary>
        /// Gets the number of bulk transfers requested by the device.
        /// </summary>
        internal int BulkTransferCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the result of claiming an interface.
        /// </summary>
        internal int ClaimInterfaceResult { get; set; }

        /// <summary>
        /// Gets or sets the result returned by control transfers.
        /// </summary>
        internal int? ControlTransferResult { get; set; }

        /// <summary>
        /// Gets or sets the USB device address exposed by the fake device.
        /// </summary>
        internal byte DeviceAddress { get; set; } = 2;

        /// <summary>
        /// Gets or sets the number of devices returned during enumeration.
        /// </summary>
        internal long DeviceCount { get; set; } = 1;

        /// <summary>
        /// Gets or sets the result of detaching a kernel driver.
        /// </summary>
        internal int DetachKernelDriverResult { get; set; }

        /// <summary>
        /// Gets or sets the control request that should fail.
        /// </summary>
        internal byte? FailingControlRequest { get; set; }

        /// <summary>
        /// Gets or sets the USB bus number exposed by the fake device.
        /// </summary>
        internal byte BusNumber { get; set; } = 1;

        /// <summary>
        /// Gets or sets the exception thrown during libusb initialization.
        /// </summary>
        internal Exception InitializationException { get; set; }

        /// <summary>
        /// Gets or sets the result of libusb initialization.
        /// </summary>
        internal int InitializeResult { get; set; }

        /// <summary>
        /// Gets or sets whether the fake device reports an active kernel driver.
        /// </summary>
        internal int KernelDriverActiveResult { get; set; } = 1;

        /// <summary>
        /// Gets or sets the result of opening the fake device.
        /// </summary>
        internal int OpenDeviceResult { get; set; }

        /// <summary>
        /// Gets or sets the USB product identifier exposed by the fake device.
        /// </summary>
        internal ushort ProductID { get; set; } = PSUUSBProductIDs.CorsairAX1600i;

        /// <summary>
        /// Gets or sets the result returned by bulk transfers.
        /// </summary>
        internal int TransferBulkResult { get; set; }

        /// <summary>
        /// Gets or sets an explicit bulk-transfer byte count.
        /// </summary>
        internal int? TransferredByteCount { get; set; }

        /// <summary>
        /// Gets or sets the USB vendor identifier exposed by the fake device.
        /// </summary>
        internal ushort VendorID { get; set; } = PSUUSBVendorIDs.Corsair;

        #endregion

        #region Public

        /// <inheritdoc/>
        public int AttachKernelDriver(IntPtr handle, int interfaceNumber) => 0;

        /// <inheritdoc/>
        public int ClaimInterface(IntPtr handle, int interfaceNumber) => ClaimInterfaceResult;

        /// <inheritdoc/>
        public int ClearHalt(IntPtr handle, byte endpoint) => 0;

        /// <inheritdoc/>
        public void CloseDevice(IntPtr handle)
        {
        }

        /// <inheritdoc/>
        public int DetachKernelDriver(IntPtr handle, int interfaceNumber) => DetachKernelDriverResult;

        /// <inheritdoc/>
        public void Exit(IntPtr context)
        {
        }

        /// <inheritdoc/>
        public void FreeDeviceList(IntPtr list, int unrefDevices)
        {
            if (list != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(list);
            }
        }

        /// <inheritdoc/>
        public byte GetBusNumber(IntPtr device) => BusNumber;

        /// <inheritdoc/>
        public byte GetDeviceAddress(IntPtr device) => DeviceAddress;

        /// <inheritdoc/>
        public int GetDeviceDescriptor(IntPtr device, out LibUsbDeviceDescriptor descriptor)
        {
            descriptor = new LibUsbDeviceDescriptor
            {
                VendorID  = VendorID,
                ProductID = ProductID,
            };

            return 0;
        }

        /// <inheritdoc/>
        public IntPtr GetDeviceList(IntPtr context, out IntPtr list)
        {
            if (DeviceCount <= 0)
            {
                list = IntPtr.Zero;

                return new IntPtr(DeviceCount);
            }

            list = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(list, new IntPtr(20));

            return new IntPtr(DeviceCount);
        }

        /// <inheritdoc/>
        public int GetKernelDriverActive(IntPtr handle, int interfaceNumber) => KernelDriverActiveResult;

        /// <inheritdoc/>
        public int Initialize(out IntPtr context)
        {
            context = new IntPtr(10);

            if (InitializationException != null)
            {
                throw InitializationException;
            }

            return InitializeResult;
        }

        /// <inheritdoc/>
        public int OpenDevice(IntPtr device, out IntPtr handle)
        {
            handle = OpenDeviceResult < 0 ? IntPtr.Zero : new IntPtr(30);

            return OpenDeviceResult;
        }

        /// <inheritdoc/>
        public int ReleaseInterface(IntPtr handle, int interfaceNumber) => 0;

        /// <inheritdoc/>
        public int TransferBulk(IntPtr handle, byte endpoint, byte[] data, int length, out int transferred, uint timeout)
        {
            ++BulkTransferCallCount;

            transferred = TransferredByteCount ?? (TransferBulkResult < 0 ? 0 : length);

            if (endpoint == 0x81 && TransferBulkResult >= 0)
            {
                // Fill each byte returned by the fake input endpoint with its one-based position.
                for (int index = 0; index < transferred; ++index)
                {
                    data[index] = checked((byte)(index + 1));
                }
            }

            return TransferBulkResult;
        }

        /// <inheritdoc/>
        public int TransferControl(IntPtr handle, byte requestType, byte request, ushort value, ushort index, IntPtr data, ushort length, uint timeout)
        {
            if (FailingControlRequest == request)
            {
                return -1;
            }

            return ControlTransferResult ?? length;
        }

        #endregion
    }
}
