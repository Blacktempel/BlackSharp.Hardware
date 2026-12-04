// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Stores the hardware and optional batch provider for a scheduled refresh.
    /// </summary>
    internal sealed class HardwareRefreshOperation
    {
        #region Constructor

        /// <summary>
        /// Creates a categorized hardware refresh operation.
        /// </summary>
        /// <param name="hardware">The top-level hardware items refreshed by the operation.</param>
        /// <param name="batchProvider">The batch provider, or <see langword="null"/> for a single root.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="hardware"/> is <see langword="null"/>.</exception>
        internal HardwareRefreshOperation(IReadOnlyList<IHardware> hardware, IHardwareBatchRefreshProvider batchProvider = null)
        {
            Hardware      = hardware ?? throw new ArgumentNullException(nameof(hardware));
            BatchProvider = batchProvider;
            HardwareTypes = hardware.Select(item => item.HardwareType).Distinct().ToArray();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the top-level hardware items refreshed by the operation.
        /// </summary>
        internal IReadOnlyList<IHardware> Hardware { get; }

        /// <summary>
        /// Gets the hardware categories refreshed by this operation.
        /// </summary>
        internal IReadOnlyList<HardwareType> HardwareTypes { get; }

        /// <summary>
        /// Gets the batch provider, if this operation refreshes a group of hardware.
        /// </summary>
        internal IHardwareBatchRefreshProvider BatchProvider { get; }

        #endregion

        #region Public

        /// <summary>
        /// Determines whether this operation refreshes at least one requested hardware category.
        /// </summary>
        /// <param name="hardwareTypes">The requested hardware categories, or <see langword="null"/> for all categories.</param>
        /// <returns><see langword="true"/> when this operation should run; otherwise, <see langword="false"/>.</returns>
        internal bool AppliesTo(ISet<HardwareType> hardwareTypes)
        {
            return hardwareTypes == null || HardwareTypes.Any(hardwareTypes.Contains);
        }

        #endregion
    }
}
