// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Interfaces;
using BlackSharp.Hardware.Memory.Provider;

namespace BlackSharp.Hardware.Internal.Factories
{
    /// <summary>
    /// Creates instances of <see cref="SystemMemoryHardwareProvider"/>.
    /// </summary>
    /// <param name="options">The configured provider options.</param>
    internal sealed class SystemMemoryHardwareProviderFactory(MemoryHardwareProviderOptions options)
        : IHardwareProviderFactory<SystemMemoryHardwareProvider>
    {
        #region Fields

        /// <summary>
        /// The options shared by the builder and this factory.
        /// </summary>
        private readonly MemoryHardwareProviderOptions _options = options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public SystemMemoryHardwareProvider CreateProvider(DriverDevice driver)
        {
            return new SystemMemoryHardwareProvider(_options.SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions());
        }

        #endregion
    }
}
