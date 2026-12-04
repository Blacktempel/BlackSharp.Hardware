// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Provides the Linux USB xpress device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class LinuxUSBXpressDevice : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxUSBXpressDevice"/> class.
        /// </summary>
        /// <param name="api">The libusb API used for native operations.</param>
        /// <param name="context">The context used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="detachedKernelDriver">The detached kernel driver used by the operation.</param>
        internal LinuxUSBXpressDevice(ILibUsbApi api, IntPtr context, IntPtr handle, bool detachedKernelDriver)
        {
            _api                  = api;
            _context              = context;
            _handle               = handle;
            _detachedKernelDriver = detachedKernelDriver;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Carries the bulk in endpoint value exchanged with the native API.
        /// </summary>
        private const byte BulkInEndpoint  = 0x81;

        /// <summary>
        /// Carries the bulk out endpoint value exchanged with the native API.
        /// </summary>
        private const byte BulkOutEndpoint = 0x01;

        /// <summary>
        /// Carries the host to interface value exchanged with the native API.
        /// </summary>
        private const byte HostToInterface = 0x41;

        /// <summary>
        /// Carries the CP21 enable interface value exchanged with the native API.
        /// </summary>
        private const byte Cp210xEnableInterface = 0x00;

        /// <summary>
        /// Carries the CP21SET line control value exchanged with the native API.
        /// </summary>
        private const byte Cp210xSetLineControl  = 0x03;

        /// <summary>
        /// Carries the CP21 purge value exchanged with the native API.
        /// </summary>
        private const byte Cp210xPurge           = 0x12;

        /// <summary>
        /// Carries the CP21SET baud rate value exchanged with the native API.
        /// </summary>
        private const byte Cp210xSetBaudRate     = 0x1E;

        /// <summary>
        /// Carries the CP21UART enable value exchanged with the native API.
        /// </summary>
        private const ushort Cp210xUartEnable  = 0x0001;

        /// <summary>
        /// Carries the CP21UART disable value exchanged with the native API.
        /// </summary>
        private const ushort Cp210xUartDisable = 0x0000;

        /// <summary>
        /// Carries the CP21LINE 8 N 1 value exchanged with the native API.
        /// </summary>
        private const ushort Cp210xLine8N1      = 0x0800;

        /// <summary>
        /// Carries the CP21 purge all value exchanged with the native API.
        /// </summary>
        private const ushort Cp210xPurgeAll     = 0x000F;

        /// <summary>
        /// Carries the interface number value exchanged with the native API.
        /// </summary>
        private const int    InterfaceNumber    = 0;

        /// <summary>
        /// Carries the baud rate value exchanged with the native API.
        /// </summary>
        private const int    BaudRate           = 115200;

        /// <summary>
        /// Defines the maximum duration allowed for lib USB error timeout.
        /// </summary>
        private const int    LibUsbErrorTimeout = -7;

        /// <summary>
        /// Provides the libusb operations used by this open device.
        /// </summary>
        private readonly ILibUsbApi _api;

        /// <summary>
        /// Carries the context value exchanged with the native API.
        /// </summary>
        private IntPtr _context;

        /// <summary>
        /// Carries the handle value exchanged with the native API.
        /// </summary>
        private IntPtr _handle;

        /// <summary>
        /// Carries the detached kernel driver value exchanged with the native API.
        /// </summary>
        private bool   _detachedKernelDriver;

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether the open condition is present.
        /// </summary>
        public bool IsOpen => _handle != IntPtr.Zero;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            var handle  = _handle;
            var context = _context;

            _handle  = IntPtr.Zero;
            _context = IntPtr.Zero;

            if (handle != IntPtr.Zero)
            {
                ControlTransfer(handle, Cp210xEnableInterface, Cp210xUartDisable, IntPtr.Zero, 0, 100);

                _api.ReleaseInterface(handle, InterfaceNumber);

                if (_detachedKernelDriver)
                {
                    _api.AttachKernelDriver(handle, InterfaceNumber);
                }

                _api.CloseDevice(handle);
            }

            if (context != IntPtr.Zero)
            {
                _api.Exit(context);
            }

            _detachedKernelDriver = false;
        }

        /// <summary>
        /// Enumerates devices.
        /// </summary>
        /// <returns>The enumerate devices entries.</returns>
        public static IReadOnlyList<USBXpressDeviceInfo> EnumerateDevices()
        {
            return EnumerateDevices(NativeLibUsbApi.Instance);
        }

        /// <summary>
        /// Processes flush for the Linux USB xpress device component.
        /// </summary>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Flush(int timeoutMilliseconds)
        {
            if (!IsOpen || timeoutMilliseconds <= 0)
            {
                return false;
            }

            var purged = ControlTransfer(_handle, Cp210xPurge, Cp210xPurgeAll, IntPtr.Zero, 0, timeoutMilliseconds);

            _api.ClearHalt(_handle, BulkInEndpoint );
            _api.ClearHalt(_handle, BulkOutEndpoint);

            return purged;
        }

        /// <summary>
        /// Processes open for the Linux USB xpress device component.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <returns>The value produced by open.</returns>
        public static LinuxUSBXpressDevice Open(USBXpressDeviceInfo deviceInfo, int timeoutMilliseconds)
        {
            return Open(deviceInfo, timeoutMilliseconds, NativeLibUsbApi.Instance);
        }

        /// <summary>
        /// Reads at least from the underlying device or platform.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="minimumLength">The minimum length used by the operation.</param>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <param name="bytesRead">When this method returns, contains the bytes read result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ReadAtLeast(byte[] buffer, int minimumLength, int timeoutMilliseconds, out int bytesRead)
        {
            bytesRead = 0;

            if (!IsOpen
             || buffer == null
             || minimumLength <= 0
             || minimumLength > buffer.Length
             || timeoutMilliseconds <= 0)
            {
                return false;
            }

            // Accumulate short bulk transfers until the caller's minimum is met or the shared timeout budget expires.
            var stopwatch = Stopwatch.StartNew();

            // Accumulate partial USB reads until the minimum response length or timeout is reached.
            while (bytesRead < minimumLength)
            {
                var elapsed = Math.Min(timeoutMilliseconds, stopwatch.ElapsedMilliseconds);
                var remainingTimeout = timeoutMilliseconds - (int)elapsed;

                if (remainingTimeout <= 0)
                {
                    break;
                }

                var part = new byte[buffer.Length - bytesRead];
                var status = _api.TransferBulk(
                    _handle,
                    BulkInEndpoint,
                    part,
                    part.Length,
                    out var transferred,
                    checked((uint)remainingTimeout));

                if (transferred > 0)
                {
                    Buffer.BlockCopy(part, 0, buffer, bytesRead, transferred);
                    bytesRead += transferred;
                }

                if (status < 0 && status != LibUsbErrorTimeout)
                {
                    return false;
                }

                if (status == LibUsbErrorTimeout && transferred <= 0)
                {
                    break;
                }
            }

            return bytesRead >= minimumLength;
        }

        /// <summary>
        /// Processes write for the Linux USB xpress device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <param name="bytesWritten">When this method returns, contains the bytes written result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten)
        {
            bytesWritten = 0;

            if (!IsOpen || data == null || timeoutMilliseconds <= 0)
            {
                return false;
            }

            var status = _api.TransferBulk(
                _handle,
                BulkOutEndpoint,
                data,
                data.Length,
                out bytesWritten,
                checked((uint)timeoutMilliseconds));

            return status >= 0 && bytesWritten == data.Length;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Enumerates USBXpress devices through the supplied libusb API.
        /// </summary>
        /// <param name="api">The libusb API used for enumeration.</param>
        /// <returns>The matching USBXpress devices.</returns>
        internal static IReadOnlyList<USBXpressDeviceInfo> EnumerateDevices(ILibUsbApi api)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            var result  = new List<USBXpressDeviceInfo>();
            var context = IntPtr.Zero;
            var list    = IntPtr.Zero;

            // Keep the libusb context and borrowed device list alive for the complete enumeration pass.
            try
            {
                if (api.Initialize(out context) < 0)
                {
                    return result;
                }

                var count = api.GetDeviceList(context, out list).ToInt64();

                if (count < 0 || list == IntPtr.Zero)
                {
                    return result;
                }

                // Inspect every libusb device and retain interfaces matching the supported USBXpress identities.
                for (long index = 0; index < count; ++index)
                {
                    var device = Marshal.ReadIntPtr(list, checked((int)(index * IntPtr.Size)));

                    if (device == IntPtr.Zero
                     || api.GetDeviceDescriptor(device, out var descriptor) < 0
                     || !USBXpressDeviceInfo.IsSupported(descriptor.VendorID, descriptor.ProductID))
                    {
                        continue;
                    }

                    var busNumber     = api.GetBusNumber(device);
                    var deviceAddress = api.GetDeviceAddress(device);
                    var path          = string.Format(CultureInfo.InvariantCulture, "usb:{0:D3}:{1:D3}", busNumber, deviceAddress);

                    result.Add(new USBXpressDeviceInfo(
                        path,
                        descriptor.VendorID,
                        descriptor.ProductID,
                        USBXpressTransportKind.LibUsb,
                        busNumber,
                        deviceAddress));
                }
            }
            catch (DllNotFoundException)
            {
                return result;
            }
            catch (EntryPointNotFoundException)
            {
                return result;
            }
            catch (BadImageFormatException)
            {
                return result;
            }
            finally
            {
                if (list != IntPtr.Zero)
                {
                    api.FreeDeviceList(list, 1);
                }

                if (context != IntPtr.Zero)
                {
                    api.Exit(context);
                }
            }

            return result;
        }

        /// <summary>
        /// Opens a USBXpress device through the supplied libusb API.
        /// </summary>
        /// <param name="deviceInfo">The device to open.</param>
        /// <param name="timeoutMilliseconds">The timeout applied while configuring the device.</param>
        /// <param name="api">The libusb API used for the device lifetime.</param>
        /// <returns>The open device, or <see langword="null"/> when the device cannot be opened.</returns>
        internal static LinuxUSBXpressDevice Open(USBXpressDeviceInfo deviceInfo, int timeoutMilliseconds, ILibUsbApi api)
        {
            if (api == null)
            {
                throw new ArgumentNullException(nameof(api));
            }

            if (deviceInfo == null
             || deviceInfo.TransportKind != USBXpressTransportKind.LibUsb
             || timeoutMilliseconds <= 0)
            {
                return null;
            }

            var context = IntPtr.Zero;
            var list    = IntPtr.Zero;
            var handle  = IntPtr.Zero;

            bool detachedKernelDriver = false;

            // Re-identify the enumerated device by bus/address before opening it; libusb device pointers are not stable across calls.
            try
            {
                if (api.Initialize(out context) < 0)
                {
                    return null;
                }

                var count = api.GetDeviceList(context, out list).ToInt64();

                if (count < 0 || list == IntPtr.Zero)
                {
                    return null;
                }

                // Locate the enumerated libusb device whose stable bus and address match the selected descriptor.
                for (long index = 0; index < count; ++index)
                {
                    var device = Marshal.ReadIntPtr(list, checked((int)(index * IntPtr.Size)));

                    if (device == IntPtr.Zero
                     || api.GetBusNumber(device) != deviceInfo.BusNumber
                     || api.GetDeviceAddress(device) != deviceInfo.DeviceAddress
                     || api.GetDeviceDescriptor(device, out var descriptor) < 0
                     || descriptor.VendorID != deviceInfo.VendorID
                     || descriptor.ProductID != deviceInfo.ProductID)
                    {
                        continue;
                    }

                    if (api.OpenDevice(device, out handle) < 0)
                    {
                        return null;
                    }

                    break;
                }

                if (handle == IntPtr.Zero)
                {
                    return null;
                }

                var kernelDriverState = api.GetKernelDriverActive(handle, InterfaceNumber);

                // CP210x access requires exclusive ownership of interface zero, so detach the kernel serial driver temporarily.
                if (kernelDriverState == 1)
                {
                    if (api.DetachKernelDriver(handle, InterfaceNumber) < 0)
                    {
                        return null;
                    }

                    detachedKernelDriver = true;
                }

                if (api.ClaimInterface(handle, InterfaceNumber) < 0)
                {
                    return null;
                }

                var result = new LinuxUSBXpressDevice(api, context, handle, detachedKernelDriver);

                context = IntPtr.Zero;
                handle  = IntPtr.Zero;

                if (!result.Configure(timeoutMilliseconds)
                 || !result.Flush(timeoutMilliseconds))
                {
                    result.Dispose();

                    return null;
                }

                return result;
            }
            catch (DllNotFoundException)
            {
                return null;
            }
            catch (EntryPointNotFoundException)
            {
                return null;
            }
            catch (BadImageFormatException)
            {
                return null;
            }
            finally
            {
                if (list != IntPtr.Zero)
                {
                    api.FreeDeviceList(list, 1);
                }

                if (handle != IntPtr.Zero)
                {
                    if (detachedKernelDriver)
                    {
                        api.AttachKernelDriver(handle, InterfaceNumber);
                    }

                    api.CloseDevice(handle);
                }

                if (context != IntPtr.Zero)
                {
                    api.Exit(context);
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes configure for the Linux USB xpress device component.
        /// </summary>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool Configure(int timeoutMilliseconds)
        {
            if (!ControlTransfer(_handle, Cp210xEnableInterface, Cp210xUartEnable, IntPtr.Zero, 0, timeoutMilliseconds)
             || !ControlTransfer(_handle, Cp210xSetLineControl, Cp210xLine8N1, IntPtr.Zero, 0, timeoutMilliseconds))
            {
                return false;
            }

            var baudRate = Marshal.AllocHGlobal(sizeof(int));

            try
            {
                Marshal.WriteInt32(baudRate, BaudRate);

                return ControlTransfer(_handle, Cp210xSetBaudRate, 0, baudRate, sizeof(int), timeoutMilliseconds);
            }
            finally
            {
                Marshal.FreeHGlobal(baudRate);
            }
        }

        /// <summary>
        /// Processes control transfer for the Linux USB xpress device component.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="value">The value to use for control transfer.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ControlTransfer(
            IntPtr handle,
            byte request,
            ushort value,
            IntPtr data,
            int length,
            int timeoutMilliseconds)
        {
            if (handle == IntPtr.Zero
             || length < 0
             || length > ushort.MaxValue
             || timeoutMilliseconds <= 0)
            {
                return false;
            }

            var transferred = _api.TransferControl(
                handle,
                HostToInterface,
                request,
                value,
                InterfaceNumber,
                data,
                checked((ushort)length),
                checked((uint)timeoutMilliseconds));

            return transferred == length;
        }

        #endregion

    }
}
