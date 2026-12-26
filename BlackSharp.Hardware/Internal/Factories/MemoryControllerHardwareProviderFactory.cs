// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Memory.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="MemoryControllerHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class MemoryControllerHardwareProviderFactory(MemoryHardwareProviderOptions options)
        : IHardwareProviderFactory<MemoryControllerHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly MemoryHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public MemoryControllerHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new MemoryControllerHardwareProvider(driver, _options.SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions());
        }

        #endregion
    }
}
