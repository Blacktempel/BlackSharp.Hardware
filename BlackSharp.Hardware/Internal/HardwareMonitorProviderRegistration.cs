// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Provides the hardware monitor provider registration implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class HardwareMonitorProviderRegistration
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareMonitorProviderRegistration"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="providerType">The concrete provider type that owns initialization diagnostics.</param>
        /// <param name="requiresDriver">The requires driver used by the operation.</param>
        /// <param name="providerFactory">The provider factory used by the operation.</param>
        /// <param name="driverProviderFactory">The driver provider factory used by the operation.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is invalid.</exception>
        private HardwareMonitorProviderRegistration(
            string name,
            Type providerType,
            bool requiresDriver,
            Func<IHardwareProvider> providerFactory,
            Func<DriverDevice, IHardwareProvider> driverProviderFactory,
            params HardwareType[] hardwareTypes)
        {
            Name = string.IsNullOrWhiteSpace(name)
                ? throw new ArgumentException("The provider name must not be empty.", nameof(name))
                : name;

            ProviderType = providerType ?? throw new ArgumentNullException(nameof(providerType));

            if (!ProviderType.IsClass
             || ProviderType.IsAbstract
             || !typeof(IHardwareProvider).IsAssignableFrom(ProviderType))
            {
                throw new ArgumentException("A concrete hardware provider type is required.", nameof(providerType));
            }

            HardwareTypes         = hardwareTypes;
            RequiresDriver        = requiresDriver;
            ProviderFactory       = providerFactory;
            DriverProviderFactory = driverProviderFactory;
        }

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
        /// Gets the requires driver.
        /// </summary>
        public bool RequiresDriver { get; }

        /// <summary>
        /// Gets the provider factory.
        /// </summary>
        public Func<IHardwareProvider> ProviderFactory { get; }

        /// <summary>
        /// Gets the driver provider factory.
        /// </summary>
        public Func<DriverDevice, IHardwareProvider> DriverProviderFactory { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the hardware monitor provider registration component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="providerType">The concrete provider type.</param>
        /// <param name="providerFactory">The provider factory used by the operation.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        /// <returns>The value produced by create.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="providerFactory"/> is <see langword="null"/>.
        /// </exception>
        public static HardwareMonitorProviderRegistration Create(
            string name,
            Type providerType,
            Func<IHardwareProvider> providerFactory,
            params HardwareType[] hardwareTypes)
        {
            if (providerFactory == null)
            {
                throw new ArgumentNullException(nameof(providerFactory));
            }

            return new HardwareMonitorProviderRegistration(name, providerType, false, providerFactory, null, hardwareTypes);
        }

        /// <summary>
        /// Creates driver backed.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="providerType">The concrete provider type.</param>
        /// <param name="providerFactory">The provider factory used by the operation.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        /// <returns>A new driver backed instance.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="providerFactory"/> is <see langword="null"/>.
        /// </exception>
        public static HardwareMonitorProviderRegistration CreateDriverBacked(
            string name,
            Type providerType,
            Func<DriverDevice, IHardwareProvider> providerFactory,
            params HardwareType[] hardwareTypes)
        {
            if (providerFactory == null)
            {
                throw new ArgumentNullException(nameof(providerFactory));
            }

            return new HardwareMonitorProviderRegistration(name, providerType, true, null, providerFactory, hardwareTypes);
        }

        /// <summary>
        /// Creates driver optional.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="providerType">The concrete provider type.</param>
        /// <param name="providerFactory">The provider factory used by the operation.</param>
        /// <param name="driverProviderFactory">The driver provider factory used by the operation.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        /// <returns>A new driver optional instance.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="providerFactory"/> is <see langword="null"/>.
        /// </exception>
        public static HardwareMonitorProviderRegistration CreateDriverOptional(
            string name,
            Type providerType,
            Func<IHardwareProvider> providerFactory,
            Func<DriverDevice, IHardwareProvider> driverProviderFactory,
            params HardwareType[] hardwareTypes)
        {
            if (providerFactory == null)
            {
                throw new ArgumentNullException(nameof(providerFactory));
            }

            if (driverProviderFactory == null)
            {
                throw new ArgumentNullException(nameof(driverProviderFactory));
            }

            return new HardwareMonitorProviderRegistration(name, providerType, false, providerFactory, driverProviderFactory, hardwareTypes);
        }

        /// <summary>
        /// Creates provider.
        /// </summary>
        /// <param name="driver">The driver used by the operation.</param>
        /// <returns>A new provider instance.</returns>
        public IHardwareProvider CreateProvider(DriverDevice driver)
        {
            if (driver != null && DriverProviderFactory != null)
            {
                return DriverProviderFactory(driver);
            }

            return RequiresDriver
                 ? DriverProviderFactory(driver)
                 : ProviderFactory();
        }

        #endregion
    }
}
