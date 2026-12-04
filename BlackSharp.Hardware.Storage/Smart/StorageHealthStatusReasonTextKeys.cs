// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Provides the storage health status reason text keys implementation used by the hardware monitoring system.
    /// </summary>
    internal static class StorageHealthStatusReasonTextKeys
    {
        #region Fields

        /// <summary>
        /// Defines the stable prefix used when creating prefix identifiers.
        /// </summary>
        public const string Prefix = "HealthStatus.Reason.";

        /// <summary>
        /// Defines the fixed attribute below threshold value used by this component.
        /// </summary>
        public const string AttributeBelowThreshold = Prefix + "AttributeBelowThreshold";

        /// <summary>
        /// Defines the fixed attribute raw value non zero value used by this component.
        /// </summary>
        public const string AttributeRawValueNonZero = Prefix + "AttributeRawValueNonZero";

        /// <summary>
        /// Defines the fixed NVMe available spare at threshold value used by this component.
        /// </summary>
        public const string NvmeAvailableSpareAtThreshold = Prefix + "NvmeAvailableSpareAtThreshold";

        /// <summary>
        /// Defines the fixed NVMe available spare below threshold value used by this component.
        /// </summary>
        public const string NvmeAvailableSpareBelowThreshold = Prefix + "NvmeAvailableSpareBelowThreshold";

        /// <summary>
        /// Defines the fixed NVMe persistent memory read only value used by this component.
        /// </summary>
        public const string NvmePersistentMemoryReadOnly = Prefix + "NvmePersistentMemoryReadOnly";

        /// <summary>
        /// Defines the fixed NVMe read only mode value used by this component.
        /// </summary>
        public const string NvmeReadOnlyMode = Prefix + "NvmeReadOnlyMode";

        /// <summary>
        /// Defines the fixed NVMe subsystem reliability degraded value used by this component.
        /// </summary>
        public const string NvmeSubsystemReliabilityDegraded = Prefix + "NvmeSubsystemReliabilityDegraded";

        /// <summary>
        /// Defines the fixed NVMe temperature error value used by this component.
        /// </summary>
        public const string NvmeTemperatureError = Prefix + "NvmeTemperatureError";

        /// <summary>
        /// Defines the fixed NVMe volatile memory backup failed value used by this component.
        /// </summary>
        public const string NvmeVolatileMemoryBackupFailed = Prefix + "NvmeVolatileMemoryBackupFailed";

        /// <summary>
        /// Defines the fixed remaining life critical value used by this component.
        /// </summary>
        public const string RemainingLifeCritical = Prefix + "RemainingLifeCritical";

        /// <summary>
        /// Defines the fixed remaining life low value used by this component.
        /// </summary>
        public const string RemainingLifeLow = Prefix + "RemainingLifeLow";

        /// <summary>
        /// Defines the fixed remaining life very low value used by this component.
        /// </summary>
        public const string RemainingLifeVeryLow = Prefix + "RemainingLifeVeryLow";

        #endregion
    }
}
