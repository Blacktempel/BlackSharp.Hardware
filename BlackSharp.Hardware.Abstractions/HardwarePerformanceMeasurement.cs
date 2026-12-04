// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using System.Globalization;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides the hardware performance measurement implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class HardwarePerformanceMeasurement
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwarePerformanceMeasurement"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="duration">The duration used by the operation.</param>
        public HardwarePerformanceMeasurement(string name, TimeSpan duration)
            : this(name, TimeSpanExtensions.ToDurationMilliseconds(duration))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwarePerformanceMeasurement"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="durationMilliseconds">The duration milliseconds used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is invalid.</exception>
        public HardwarePerformanceMeasurement(string name, long durationMilliseconds)
        {
            Name = string.IsNullOrWhiteSpace(name)
                ? throw new ArgumentException("The measurement name must not be empty.", nameof(name))
                : name;

            DurationMilliseconds = Math.Max(0, durationMilliseconds);
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the duration milliseconds.
        /// </summary>
        public long DurationMilliseconds { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override string ToString()
        {
            return Name + ": " + DurationMilliseconds.ToString(CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
