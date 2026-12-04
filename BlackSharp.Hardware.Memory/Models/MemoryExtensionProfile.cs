// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory extension profile implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryExtensionProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryExtensionProfile"/> class.
        /// </summary>
        /// <param name="profileKind">The profile kind used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="revision">The revision used by the operation.</param>
        /// <param name="profileIndex">The profile index used by the operation.</param>
        /// <param name="hasASCIISignature">The has ASCII signature used by the operation.</param>
        /// <param name="PMICCount">The PMIC count used by the operation.</param>
        /// <param name="PMICVoltageStepMillivolts">The PMIC voltage step millivolts used by the operation.</param>
        /// <param name="profileFlags">The profile flags used by the operation.</param>
        /// <param name="timingFlags">The timing flags used by the operation.</param>
        /// <param name="voltages">The voltages used by the operation.</param>
        public MemoryExtensionProfile(
            MemoryExtensionProfileKind profileKind,
            int offset,
            string revision,
            int? profileIndex = null,
            bool hasASCIISignature = false,
            int? PMICCount = null,
            int? PMICVoltageStepMillivolts = null,
            byte? profileFlags = null,
            byte? timingFlags = null,
            IReadOnlyList<MemoryVoltageData> voltages = null)
        {
            ProfileKind                    = profileKind;
            Offset                         = offset;
            Revision                       = revision ?? string.Empty;
            ProfileIndex                   = profileIndex;
            HasASCIISignature              = hasASCIISignature;
            this.PMICCount                 = PMICCount;
            this.PMICVoltageStepMillivolts = PMICVoltageStepMillivolts;
            ProfileFlags                   = profileFlags;
            TimingFlags                    = timingFlags;
            Voltages                       = voltages ?? Array.Empty<MemoryVoltageData>();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether this instance has ASCII signature.
        /// </summary>
        public bool                             HasASCIISignature          { get; }

        /// <summary>
        /// Gets the offset.
        /// </summary>
        public int                              Offset                     { get; }

        /// <summary>
        /// Gets the PMIC count.
        /// </summary>
        public int?                             PMICCount                  { get; }

        /// <summary>
        /// Gets the PMIC voltage step millivolts.
        /// </summary>
        public int?                             PMICVoltageStepMillivolts  { get; }

        /// <summary>
        /// Gets the profile kind.
        /// </summary>
        public MemoryExtensionProfileKind       ProfileKind               { get; }

        /// <summary>
        /// Gets the profile index.
        /// </summary>
        public int?                             ProfileIndex              { get; }

        /// <summary>
        /// Gets the profile flags.
        /// </summary>
        public byte?                            ProfileFlags              { get; }

        /// <summary>
        /// Gets the revision.
        /// </summary>
        public string                           Revision                  { get; }

        /// <summary>
        /// Gets the timing flags.
        /// </summary>
        public byte?                            TimingFlags               { get; }

        /// <summary>
        /// Gets the voltages associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryVoltageData> Voltages                   { get; }

        #endregion
    }
}
