// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Provides the hardware provider diagnostic implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class HardwareProviderDiagnostic
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareProviderDiagnostic"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="requiresDriver">The requires driver used by the operation.</param>
        /// <param name="hardwareTypes">The categories covered by the provider.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is invalid.</exception>
        public HardwareProviderDiagnostic(string name, bool requiresDriver, IReadOnlyList<HardwareType> hardwareTypes = null)
        {
            Name = string.IsNullOrWhiteSpace(name)
                ? throw new ArgumentException("The provider name must not be empty.", nameof(name))
                : name;

            HardwareTypes  = hardwareTypes ?? Array.Empty<HardwareType>();
            RequiresDriver = requiresDriver;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the categories covered by the provider.
        /// </summary>
        public IReadOnlyList<HardwareType> HardwareTypes { get; }

        /// <summary>
        /// Gets or sets the discovery count.
        /// </summary>
        public int DiscoveryCount { get; private set; }

        /// <summary>
        /// Gets or sets a value indicating whether the active condition is present.
        /// </summary>
        public bool IsActive { get; private set; }

        /// <summary>
        /// Gets or sets the last discovery succeeded.
        /// </summary>
        public bool? LastDiscoverySucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last discovery error.
        /// </summary>
        public string LastDiscoveryError { get; private set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last discovery duration milliseconds.
        /// </summary>
        public long? LastDiscoveryDurationMilliseconds { get; private set; }

        /// <summary>
        /// Gets or sets the last discovery measurements associated with this instance.
        /// </summary>
        public IReadOnlyList<HardwarePerformanceMeasurement> LastDiscoveryMeasurements { get; private set; } = Array.Empty<HardwarePerformanceMeasurement>();

        /// <summary>
        /// Gets or sets the last discovery timestamp utc.
        /// </summary>
        public DateTime? LastDiscoveryTimestampUtc { get; private set; }

        /// <summary>
        /// Gets or sets the last hardware count.
        /// </summary>
        public int LastHardwareCount { get; private set; }

        /// <summary>
        /// Gets or sets the last initialization succeeded.
        /// </summary>
        public bool? LastInitializationSucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last initialization error.
        /// </summary>
        public string LastInitializationError { get; private set; } = string.Empty;

        /// <summary>
        /// Gets or sets the last initialization duration milliseconds.
        /// </summary>
        public long? LastInitializationDurationMilliseconds { get; private set; }

        /// <summary>
        /// Gets or sets the last initialization timestamp utc.
        /// </summary>
        public DateTime? LastInitializationTimestampUtc { get; private set; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets or sets the provider type.
        /// </summary>
        public string ProviderType { get; private set; } = string.Empty;

        /// <summary>
        /// Gets the requires driver.
        /// </summary>
        public bool RequiresDriver { get; }

        /// <summary>
        /// Gets or sets the skip reason.
        /// </summary>
        public string SkipReason { get; private set; } = string.Empty;

        /// <summary>
        /// Gets or sets the was skipped.
        /// </summary>
        public bool WasSkipped { get; private set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes mark discovery failed for the hardware provider diagnostic component.
        /// </summary>
        /// <param name="exception">The exception that describes the reported failure.</param>
        /// <param name="duration">The duration used by the operation.</param>
        public void MarkDiscoveryFailed(Exception exception, TimeSpan duration)
        {
            ++DiscoveryCount;

            LastDiscoverySucceeded            = false;
            LastDiscoveryError                = FormatException(exception);
            LastDiscoveryDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(duration);
            LastDiscoveryTimestampUtc         = DateTime.UtcNow;
        }

        /// <summary>
        /// Processes mark discovery succeeded for the hardware provider diagnostic component.
        /// </summary>
        /// <param name="hardwareCount">The hardware count used by the operation.</param>
        /// <param name="duration">The duration used by the operation.</param>
        public void MarkDiscoverySucceeded(int hardwareCount, TimeSpan duration)
        {
            ++DiscoveryCount;

            LastDiscoverySucceeded            = true;
            LastDiscoveryError                = string.Empty;
            LastDiscoveryDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(duration);
            LastDiscoveryTimestampUtc         = DateTime.UtcNow;
            LastHardwareCount                 = hardwareCount;
        }

        /// <summary>
        /// Processes mark initialization failed for the hardware provider diagnostic component.
        /// </summary>
        /// <param name="exception">The exception that describes the reported failure.</param>
        /// <param name="duration">The duration used by the operation.</param>
        public void MarkInitializationFailed(Exception exception, TimeSpan duration)
        {
            IsActive                               = false;
            LastInitializationSucceeded            = false;
            LastInitializationError                = FormatException(exception);
            LastInitializationDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(duration);
            LastInitializationTimestampUtc         = DateTime.UtcNow;
        }

        /// <summary>
        /// Processes mark initialized for the hardware provider diagnostic component.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="duration">The duration used by the operation.</param>
        public void MarkInitialized(IHardwareProvider provider, TimeSpan duration)
        {
            IsActive                               = true;
            LastInitializationSucceeded            = true;
            LastInitializationError                = string.Empty;
            LastInitializationDurationMilliseconds = TimeSpanExtensions.ToDurationMilliseconds(duration);
            LastInitializationTimestampUtc         = DateTime.UtcNow;
            ProviderType                           = provider?.GetType().FullName ?? string.Empty;
        }

        /// <summary>
        /// Processes mark skipped for the hardware provider diagnostic component.
        /// </summary>
        /// <param name="reason">The reason used by the operation.</param>
        public void MarkSkipped(string reason)
        {
            IsActive                               = false;
            WasSkipped                             = true;
            SkipReason                             = reason ?? string.Empty;
            LastInitializationSucceeded            = false;
            LastInitializationError                = SkipReason;
            LastInitializationDurationMilliseconds = 0;
            LastInitializationTimestampUtc         = DateTime.UtcNow;
        }

        /// <summary>
        /// Updates discovery measurements.
        /// </summary>
        /// <param name="measurements">The measurements used by the operation.</param>
        public void SetDiscoveryMeasurements(IEnumerable<HardwarePerformanceMeasurement> measurements)
        {
            LastDiscoveryMeasurements = measurements?.Where(measurement => measurement != null).ToArray() ?? Array.Empty<HardwarePerformanceMeasurement>();
        }

        #endregion

        #region Private

        /// <summary>
        /// Formats exception.
        /// </summary>
        /// <param name="exception">The exception that describes the reported failure.</param>
        /// <returns>The formatted exception text.</returns>
        private static string FormatException(Exception exception)
        {
            if (exception == null)
            {
                return string.Empty;
            }

            return exception.GetType().Name + ": " + exception.Message;
        }

        #endregion
    }
}
