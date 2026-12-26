// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Enums;
using BlackSharp.Hardware.Interfaces;

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Describes a provider and its driver dependency.
    /// </summary>
    internal sealed class HardwareMonitorProviderRegistration
    {
        #region Constructor

        /// <summary>
        /// Stores the provider metadata and factory.
        /// </summary>
        /// <param name="name">The diagnostic name.</param>
        /// <param name="providerType">The concrete provider type.</param>
        /// <param name="driverMode">The provider's driver dependency.</param>
        /// <param name="factory">The provider factory.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        private HardwareMonitorProviderRegistration(
            string name,
            Type providerType,
            ProviderDriverMode driverMode,
            IHardwareProviderFactory<IHardwareProvider> factory,
            HardwareType[] hardwareTypes)
        {
            Name          = name;
            ProviderType  = providerType;
            DriverMode    = driverMode;
            HardwareTypes = hardwareTypes;

            _factory      = factory;
        }

        #endregion

        #region Fields

        /// <summary>
        /// The factory used for each monitor initialization.
        /// </summary>
        private readonly IHardwareProviderFactory<IHardwareProvider> _factory;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the concrete provider type registered for this entry.
        /// </summary>
        public Type ProviderType { get; }

        /// <summary>
        /// Gets the assembly name used for diagnostics before the provider instance exists.
        /// </summary>
        public string AssemblyName => ProviderType.Assembly.GetName().Name;

        /// <summary>
        /// Gets the categories covered by this provider.
        /// </summary>
        public IReadOnlyList<HardwareType> HardwareTypes { get; }

        /// <summary>
        /// Gets the provider's driver dependency.
        /// </summary>
        public ProviderDriverMode DriverMode { get; }

        /// <summary>
        /// Gets whether the provider requires an open driver.
        /// </summary>
        public bool RequiresDriver => DriverMode == ProviderDriverMode.Required;

        #endregion

        #region Public

        /// <summary>
        /// Registers the concrete provider type supplied by the factory.
        /// </summary>
        /// <typeparam name="TProvider">The concrete provider type.</typeparam>
        /// <param name="name">The diagnostic name.</param>
        /// <param name="driverMode">The provider's driver dependency.</param>
        /// <param name="factory">The provider factory.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        /// <returns>The validated registration.</returns>
        /// <exception cref="ArgumentException">The name is blank or the provider type is not concrete.</exception>
        /// <exception cref="ArgumentNullException">The factory or category array is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The driver mode is unknown.</exception>
        public static HardwareMonitorProviderRegistration Create<TProvider>(
            string name,
            ProviderDriverMode driverMode,
            IHardwareProviderFactory<TProvider> factory,
            params HardwareType[] hardwareTypes)
            where TProvider : class, IHardwareProvider
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("The provider name must not be empty.", nameof(name));
            }

            var providerType = typeof(TProvider);

            if (!providerType.IsClass || providerType.IsAbstract)
            {
                throw new ArgumentException("A concrete hardware provider type is required.", nameof(TProvider));
            }

            if (driverMode is not (ProviderDriverMode.None or ProviderDriverMode.Optional or ProviderDriverMode.Required))
            {
                throw new ArgumentOutOfRangeException(nameof(driverMode));
            }

            return new HardwareMonitorProviderRegistration(
                name,
                providerType,
                driverMode,
                factory       ?? throw new ArgumentNullException(nameof(factory)),
                hardwareTypes ?? throw new ArgumentNullException(nameof(hardwareTypes)));
        }

        /// <summary>
        /// Creates a provider with the driver device.
        /// </summary>
        /// <param name="driver">The open driver, or null when unavailable.</param>
        /// <returns>The new provider.</returns>
        /// <exception cref="ArgumentNullException">The required driver is missing.</exception>
        public IHardwareProvider CreateProvider(DriverDevice driver)
        {
            if (RequiresDriver && driver == null)
            {
                throw new ArgumentNullException(nameof(driver));
            }

            return _factory.CreateProvider(DriverMode == ProviderDriverMode.None ? null : driver);
        }

        #endregion
    }
}
