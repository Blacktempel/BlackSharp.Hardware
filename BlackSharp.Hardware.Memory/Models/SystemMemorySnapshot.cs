// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Numerics;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the system memory snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SystemMemorySnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemorySnapshot"/> class.
        /// </summary>
        /// <param name="physicalTotalBytes">The physical total bytes used by the operation.</param>
        /// <param name="physicalFreeBytes">The physical free bytes used by the operation.</param>
        /// <param name="virtualTotalBytes">The virtual total bytes used by the operation.</param>
        /// <param name="virtualFreeBytes">The virtual free bytes used by the operation.</param>
        /// <param name="timestampUtc">The timestamp utc used by the operation.</param>
        public SystemMemorySnapshot(
            ulong? physicalTotalBytes,
            ulong? physicalFreeBytes,
            ulong? virtualTotalBytes,
            ulong? virtualFreeBytes,
            DateTime timestampUtc)
        {
            PhysicalTotalBytes = physicalTotalBytes;
            PhysicalFreeBytes  = physicalFreeBytes;
            VirtualTotalBytes  = virtualTotalBytes;
            VirtualFreeBytes   = virtualFreeBytes;
            TimestampUtc       = timestampUtc;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the physical total bytes.
        /// </summary>
        public ulong? PhysicalTotalBytes { get; }

        /// <summary>
        /// Gets the physical free bytes.
        /// </summary>
        public ulong? PhysicalFreeBytes { get; }

        /// <summary>
        /// Gets the physical used bytes.
        /// </summary>
        public ulong? PhysicalUsedBytes => Subtract(PhysicalTotalBytes, PhysicalFreeBytes);

        /// <summary>
        /// Gets the physical load percent.
        /// </summary>
        public double? PhysicalLoadPercent => CalculateLoadPercent(PhysicalTotalBytes, PhysicalUsedBytes);

        /// <summary>
        /// Gets the virtual total bytes.
        /// </summary>
        public ulong? VirtualTotalBytes { get; }

        /// <summary>
        /// Gets the virtual free bytes.
        /// </summary>
        public ulong? VirtualFreeBytes { get; }

        /// <summary>
        /// Gets the virtual used bytes.
        /// </summary>
        public ulong? VirtualUsedBytes => Subtract(VirtualTotalBytes, VirtualFreeBytes);

        /// <summary>
        /// Gets the virtual load percent.
        /// </summary>
        public double? VirtualLoadPercent => CalculateLoadPercent(VirtualTotalBytes, VirtualUsedBytes);

        /// <summary>
        /// Gets the timestamp utc.
        /// </summary>
        public DateTime TimestampUtc { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has physical memory data.
        /// </summary>
        public bool HasPhysicalMemoryData => PhysicalTotalBytes.HasValue && PhysicalFreeBytes.HasValue;

        /// <summary>
        /// Gets a value indicating whether this instance has virtual memory data.
        /// </summary>
        public bool HasVirtualMemoryData => VirtualTotalBytes.HasValue && VirtualFreeBytes.HasValue;

        /// <summary>
        /// Gets a value indicating whether this instance has any data.
        /// </summary>
        public bool HasAnyData => HasPhysicalMemoryData || HasVirtualMemoryData;

        #endregion

        #region Private

        /// <summary>
        /// Calculates load percent.
        /// </summary>
        /// <param name="totalBytes">The total bytes used by the operation.</param>
        /// <param name="usedBytes">The used bytes used by the operation.</param>
        /// <returns>The calculated load percent value.</returns>
        private static double? CalculateLoadPercent(ulong? totalBytes, ulong? usedBytes)
        {
            if (!totalBytes.HasValue || !usedBytes.HasValue || totalBytes.Value == 0)
            {
                return null;
            }

            double load = usedBytes.Value * 100.0 / totalBytes.Value;

            return MathEx.Clamp(load, 0.0, 100.0);
        }

        /// <summary>
        /// Processes subtract for the system memory snapshot component.
        /// </summary>
        /// <param name="totalBytes">The total bytes used by the operation.</param>
        /// <param name="freeBytes">The free bytes used by the operation.</param>
        /// <returns>The value produced by subtract.</returns>
        private static ulong? Subtract(ulong? totalBytes, ulong? freeBytes)
        {
            if (!totalBytes.HasValue || !freeBytes.HasValue)
            {
                return null;
            }

            return totalBytes.Value >= freeBytes.Value
                 ? totalBytes.Value - freeBytes.Value
                 : 0;
        }

        #endregion
    }
}
