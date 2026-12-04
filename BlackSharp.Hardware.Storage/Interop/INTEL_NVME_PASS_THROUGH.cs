// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents NTEL NVMe PASS THROUGH data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct INTEL_NVME_PASS_THROUGH
    {
        #region Fields

        /// <summary>
        /// Carries the srb value exchanged with the native API.
        /// </summary>
        public SRB_IO_CONTROL Srb;

        /// <summary>
        /// Carries the payload value exchanged with the native API.
        /// </summary>
        public INTEL_NVME_PAYLOAD Payload;

        /// <summary>
        /// Stores the known data buffer entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = BufferSizeConstants.Size4K)]
        public byte[]             DataBuffer;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static INTEL_NVME_PASS_THROUGH CreateDefault()
        {
            var value = new INTEL_NVME_PASS_THROUGH();

            value.Srb        = new SRB_IO_CONTROL();
            value.Payload    = INTEL_NVME_PAYLOAD.CreateDefault();
            value.DataBuffer = new byte[BufferSizeConstants.Size4K];

            return value;
        }

        #endregion
    }
}
