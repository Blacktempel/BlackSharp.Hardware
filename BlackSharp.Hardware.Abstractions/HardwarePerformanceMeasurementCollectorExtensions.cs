// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides optional performance measurement around hardware operations.
    /// </summary>
    public static class HardwarePerformanceMeasurementCollectorExtensions
    {
        #region Public

        /// <summary>
        /// Executes an operation and records its duration when a collector is present.
        /// </summary>
        /// <typeparam name="T">The operation result type.</typeparam>
        /// <param name="collector">The optional measurement collector.</param>
        /// <param name="name">The measurement name.</param>
        /// <param name="action">The operation to execute.</param>
        /// <returns>The operation result.</returns>
        public static T MeasureOptional<T>(
            this HardwarePerformanceMeasurementCollector collector,
            string name,
            Func<T> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            return collector == null
                 ? action()
                 : collector.Measure(name, action);
        }

        /// <summary>
        /// Executes an operation and records its duration when a collector is present.
        /// </summary>
        /// <param name="collector">The optional measurement collector.</param>
        /// <param name="name">The measurement name.</param>
        /// <param name="action">The operation to execute.</param>
        public static void MeasureOptional(
            this HardwarePerformanceMeasurementCollector collector,
            string name,
            Action action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (collector == null)
            {
                action();

                return;
            }

            collector.Measure(name, action);
        }

        #endregion
    }
}
