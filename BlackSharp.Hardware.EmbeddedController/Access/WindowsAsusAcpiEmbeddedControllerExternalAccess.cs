// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using Microsoft.Win32.SafeHandles;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Provides the Windows ASUS ACPI embedded controller external access implementation used by the hardware
    /// monitoring system.
    /// </summary>
    public sealed class WindowsAsusAcpiEmbeddedControllerExternalAccess : IAcpiEmbeddedControllerExternalAccess, IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes access through the system ATKACPI device.
        /// </summary>
        public WindowsAsusAcpiEmbeddedControllerExternalAccess()
            : this(WindowsEmbeddedControllerIo.Instance)
        {
        }

        /// <summary>
        /// Initializes access using a supplied vendor-device transport.
        /// </summary>
        /// <param name="io">The transport that opens the device and exchanges ATKACPI commands.</param>
        internal WindowsAsusAcpiEmbeddedControllerExternalAccess(IWindowsEmbeddedControllerIo io)
        {
            _io = io ?? throw new ArgumentNullException(nameof(io));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed device path value used by this component.
        /// </summary>
        private const string    DevicePath          = @"\\.\ATKACPI";

        /// <summary>
        /// Defines the fixed device I/O control code value used by this component.
        /// </summary>
        private const uint      DeviceIoControlCode = 0x0022240C;

        /// <summary>
        /// Defines the fixed read command value used by this component.
        /// </summary>
        private const ulong     ReadCommand         = 0x0000000853545344;

        /// <summary>
        /// Stores the source of ATKACPI file handles and command responses.
        /// </summary>
        private readonly IWindowsEmbeddedControllerIo _io;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _SyncRoot = new();

        /// <summary>
        /// Stores the handle state associated with this instance.
        /// </summary>
        private SafeFileHandle  _handle;

        /// <summary>
        /// Stores the open failed state associated with this instance.
        /// </summary>
        private bool            _openFailed;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool            _disposed;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryReadEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            out byte value)
        {
            value = 0;

            if (accessKind != AcpiEmbeddedControllerExternalAccessKind.VendorMailbox || _disposed)
            {
                return false;
            }

            if (!TryReadDsts(register + index, out var raw))
            {
                return false;
            }

            // ASUS returns a machine-sized command result although this interface requests a single EC byte.
            value = (byte)(raw & 0xFF);

            return true;
        }

        /// <inheritdoc/>
        public bool TryWriteEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            byte value)
        {
            return false;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            // Serialize disposal of the shared device handle with active reads.
            lock (_SyncRoot)
            {
                if (_handle != null)
                {
                    _handle.Dispose();

                    _handle = null;
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read dsts.
        /// </summary>
        /// <param name="methodID">The method ID used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadDsts(int methodID, out uint value)
        {
            value = 0;

            if (methodID < 0)
            {
                return false;
            }

            var handle = GetOrOpenHandle();

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            var input = new AsusAcpiCommand
            {
                Command  = ReadCommand,
                Argument = (uint)methodID,
            };

            var size = (uint)Marshal.SizeOf<AsusAcpiCommand>();
            AsusAcpiCommand output;

            // The ASUS system-control driver uses the same command structure for input and output. Reject truncated
            // replies before reading the returned value.
            try
            {
                if (!_io.TryExchange(handle, DeviceIoControlCode, input, out output, out var bytesReturned)
                 || bytesReturned < size)
                {
                    return false;
                }
            }
            catch (Win32Exception)
            {
                return false;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }

            value = (uint)(output.Command & 0xFFFFFFFF);

            return true;
        }

        /// <summary>
        /// Retrieves or open handle.
        /// </summary>
        /// <returns>The requested or open handle.</returns>
        private SafeFileHandle GetOrOpenHandle()
        {
            if (_openFailed || _disposed)
            {
                return null;
            }

            // Open the device once and share the handle across refreshes. Serializing creation prevents two callers from
            // leaking one of a pair of concurrently opened handles.
            lock (_SyncRoot)
            {
                if (_handle != null && !_handle.IsInvalid)
                {
                    return _handle;
                }

                try
                {
                    _handle = _io.Open(
                        DevicePath,
                        DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                        FileShareMode.Read | FileShareMode.Write);

                    if (_handle == null || _handle.IsInvalid)
                    {
                        // A missing vendor driver is stable for the process lifetime, so avoid repeating failing opens on
                        // every sensor refresh.
                        _openFailed = true;

                        return null;
                    }
                }
                catch (DllNotFoundException)
                {
                    _openFailed = true;

                    return null;
                }
                catch (EntryPointNotFoundException)
                {
                    _openFailed = true;

                    return null;
                }

                return _handle;
            }
        }

        #endregion
    }

}
