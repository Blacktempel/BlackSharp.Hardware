// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Provider;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Creates GPU device enumerator instances from the available platform data.
    /// </summary>
    internal static class GPUDeviceEnumeratorFactory
    {
        #region Public

        /// <summary>
        /// Processes create for the GPU device enumerator component.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IGPUDeviceEnumerator Create(GPUHardwareProviderOptions options)
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return Create(OSPlatform.Windows, options);
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return Create(OSPlatform.Linux, options);
            }

            return new EmptyGPUDeviceEnumerator();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes create for the GPU device enumerator component.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        internal static IGPUDeviceEnumerator Create(OSPlatform platform, GPUHardwareProviderOptions options)
        {
            if (platform == OSPlatform.Windows)
            {
                return new WindowsGPUDeviceEnumerator();
            }

            if (platform == OSPlatform.Linux)
            {
                return new LinuxGPUDeviceEnumerator(options);
            }

            return new EmptyGPUDeviceEnumerator();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Discovers empty GPU device entries exposed by the system.
        /// </summary>
        private sealed class EmptyGPUDeviceEnumerator : IGPUDeviceEnumerator
        {
            #region Public

            /// <inheritdoc/>
            public IReadOnlyList<GPUDeviceIdentity> GetDisplayAdapters()
            {
                return Array.Empty<GPUDeviceIdentity>();
            }

            #endregion
        }

        #endregion
    }
}
