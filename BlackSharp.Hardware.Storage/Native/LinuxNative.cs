// SPDX-License-Identifier: MPL-2.0

using Microsoft.Win32.SafeHandles;

using LibC = BlackSharp.Core.Interop.Linux.Native.LibC;

namespace BlackSharp.Hardware.Storage.Native
{
    /// <summary>
    /// Provides the Linux native implementation used by the hardware monitoring system.
    /// </summary>
    internal static class LinuxNative
    {
        #region Fields

        /// <summary>
        /// Defines the fixed O RDONLY value used by this component.
        /// </summary>
        public const int O_RDONLY = 0x0000;

        /// <summary>
        /// Defines the fixed O RDWR value used by this component.
        /// </summary>
        public const int O_RDWR = 0x0002;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public const int O_NONBLOCK = 0x0800;

        /// <summary>
        /// Defines the fixed O CLOEXEC value used by this component.
        /// </summary>
        public const int O_CLOEXEC = 0x80000;

        /// <summary>
        /// Defines the fixed SG DXFER NONE value used by this component.
        /// </summary>
        public const int SG_DXFER_NONE = -1;

        /// <summary>
        /// Defines the fixed SG DXFER TO DEV value used by this component.
        /// </summary>
        public const int SG_DXFER_TO_DEV = -2;

        /// <summary>
        /// Defines the fixed SG DXFER FROM DEV value used by this component.
        /// </summary>
        public const int SG_DXFER_FROM_DEV = -3;

        /// <summary>
        /// Defines the fixed SG I/O value used by this component.
        /// </summary>
        public const uint SG_IO = 0x2285;

        /// <summary>
        /// Defines the fixed HDIO GET IDENTITY value used by this component.
        /// </summary>
        public const uint HDIO_GET_IDENTITY = 0x030D;

        /// <summary>
        /// Defines the fixed BLKGETSIZE64 value used by this component.
        /// </summary>
        public const uint BLKGETSIZE64 = 0x80081272;

        /// <summary>
        /// Defines the fixed BLKSSZGET value used by this component.
        /// </summary>
        public const uint BLKSSZGET = 0x1268;

        /// <summary>
        /// Defines the fixed NVMe IOCTL ADMIN CMD value used by this component.
        /// </summary>
        public const uint NVME_IOCTL_ADMIN_CMD = 0xC0484E41;

        #endregion

        #region Public

        /// <summary>
        /// Opens device.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <returns>The value produced by open device.</returns>
        public static SafeFileHandle OpenDevice(string path, int flags)
        {
            var fd = LibC.open(path, flags, 0);

            if (fd < 0)
            {
                return new SafeFileHandle(new IntPtr(-1), true);
            }

            return new SafeFileHandle(new IntPtr(fd), true);
        }

        #endregion
    }
}
