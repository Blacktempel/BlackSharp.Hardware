// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Enums
{
    /// <summary>
    /// Defines the supported NVIDIA status values.
    /// </summary>
    internal enum NvidiaStatus
    {
        /// <summary>
        /// Identifies the ok NVIDIA status option.
        /// </summary>
        Ok                            = 0,

        /// <summary>
        /// Indicates a missing NVAPI support library.
        /// </summary>
        LibraryNotFound               = -2,

        /// <summary>
        /// Indicates that NVAPI is no longer initialized.
        /// </summary>
        ApiNotInitialized             = -4,

        /// <summary>
        /// Indicates that no NVIDIA display device is currently available.
        /// </summary>
        NvidiaDeviceNotFound          = -6,

        /// <summary>
        /// Indicates that a native handle is invalid.
        /// </summary>
        InvalidHandle                 = -8,

        /// <summary>
        /// Indicates that a handle was invalidated by a topology or driver change.
        /// </summary>
        HandleInvalidated             = -10,

        /// <summary>
        /// Identifies the function not found NVIDIA status option.
        /// </summary>
        FunctionNotFound              = -136,

        /// <summary>
        /// Indicates that another call is still using NVAPI and unload must be retried later.
        /// </summary>
        ApiInUse                      = -209,

        /// <summary>
        /// Indicates that the NVIDIA display driver is not running.
        /// </summary>
        DriverNotRunning              = -156,

        /// <summary>
        /// Indicates that the display driver must be reloaded.
        /// </summary>
        DriverReloadRequired          = -157,

        /// <summary>
        /// Indicates that a display-driver reload is currently in progress.
        /// </summary>
        DriverReloadInProgress        = -221,

        /// <summary>
        /// Indicates that NVAPI could not be loaded from the driver store.
        /// </summary>
        FailedToLoadFromDriverStore   = -228,
    }
}
