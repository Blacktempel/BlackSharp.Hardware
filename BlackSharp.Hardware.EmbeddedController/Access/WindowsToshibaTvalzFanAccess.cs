// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Reads Toshiba fan telemetry through the installed Windows TVALZ interface.
    /// </summary>
    public sealed class WindowsToshibaTvalzFanAccess : IAcpiEmbeddedControllerExternalAccess, IToshibaTvalzFanAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes access through the system TVALZ device.
        /// </summary>
        public WindowsToshibaTvalzFanAccess()
            : this(WindowsEmbeddedControllerIo.Instance)
        {
        }

        /// <summary>
        /// Initializes access using a supplied vendor-device transport.
        /// </summary>
        /// <param name="io">The transport that opens the device and exchanges TVALZ commands.</param>
        internal WindowsToshibaTvalzFanAccess(IWindowsEmbeddedControllerIo io)
        {
            _io = io ?? throw new ArgumentNullException(nameof(io));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the device path used to open the Toshiba system-control driver.
        /// </summary>
        private const string DevicePath          = @"\\.\TVALZ";

        /// <summary>
        /// Defines the control code used to exchange a TVALZ command buffer.
        /// </summary>
        private const uint   DeviceIoControlCode = 0x222880;

        /// <summary>
        /// Defines the number of CPU fan slots exposed by the TVALZ fan command.
        /// </summary>
        private const byte   FanCount            = 2;

        /// <summary>
        /// Defines the delay in milliseconds before submitting a fan request.
        /// </summary>
        private const int    FanReadDelay        = 20;

        /// <summary>
        /// Stores the source of TVALZ file handles and fan command responses.
        /// </summary>
        private readonly IWindowsEmbeddedControllerIo _io;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryReadFan(byte fanIndex, out ushort rpm)
        {
            rpm = 0;

            if (fanIndex >= FanCount || !_io.IsSupported)
            {
                return false;
            }

            try
            {
                // Scope the handle to the request because the reader does not own external-accessor lifetimes.
                using (var handle = _io.Open(
                    DevicePath,
                    DesiredAccess.GenericRead,
                    FileShareMode.Read))
                {
                    if (handle == null || handle.IsInvalid)
                    {
                        return false;
                    }

                    var input = CreateFanRequest(fanIndex);

                    Thread.Sleep(FanReadDelay);

                    if (!_io.TryExchange(
                            handle,
                            DeviceIoControlCode,
                            input,
                            out ToshibaTvalzCommand output,
                            out var bytesReturned))
                    {
                        return false;
                    }

                    return TryDecodeFanReply(output, bytesReturned, out rpm);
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
        }

        /// <inheritdoc/>
        public bool TryReadEmbeddedControllerByte(
            MainboardChipDevice chip,
            uint profileID,
            ushort register,
            byte index,
            AcpiEmbeddedControllerExternalAccessKind accessKind,
            out byte value)
        {
            // TVALZ fan commands cannot be represented as unrelated EC-byte reads.
            value = 0;

            return false;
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

        #endregion

        #region Internal

        /// <summary>
        /// Creates the six-DWORD TVALZ request for a CPU fan slot.
        /// </summary>
        /// <param name="fanIndex">The zero-based fan slot included in the command.</param>
        /// <returns>The command buffer used to request the fan speed and availability flag.</returns>
        internal static ToshibaTvalzCommand CreateFanRequest(byte fanIndex)
        {
            return new ToshibaTvalzCommand
            {
                Command   = 0xFE00,
                Function  = 0xA2,
                Available = 1,
                FanIndex  = fanIndex,
            };
        }

        /// <summary>
        /// Validates a complete TVALZ response before extracting its unsigned availability and RPM words.
        /// </summary>
        /// <param name="output">The command buffer returned by the device.</param>
        /// <param name="bytesReturned">The number of bytes returned by the native call.</param>
        /// <param name="rpm">When this method returns, contains the available fan speed in RPM.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryDecodeFanReply(ToshibaTvalzCommand output, uint bytesReturned, out ushort rpm)
        {
            rpm = 0;

            if (bytesReturned < Marshal.SizeOf<ToshibaTvalzCommand>() || (ushort)output.Available == 0)
            {
                return false;
            }

            rpm = (ushort)output.Rpm;

            return true;
        }

        #endregion
    }
}
