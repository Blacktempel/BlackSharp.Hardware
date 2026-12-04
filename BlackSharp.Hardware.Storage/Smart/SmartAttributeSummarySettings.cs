// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Specifies configuration used by the SMART attribute summary component.
    /// </summary>
    internal sealed class SmartAttributeSummarySettings
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SmartAttributeSummarySettings"/> class.
        /// </summary>
        public SmartAttributeSummarySettings()
        {
            Profile           = SmartAttributeProfile.Unknown;
            HostReadWriteUnit = SmartHostReadWriteUnit.Unknown;
            NandWriteUnit     = SmartNandWriteUnit.Unknown;
            LifeFlags         = SmartLifeInterpretationFlags.None;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the profile.
        /// </summary>
        public SmartAttributeProfile Profile { get; set; }

        /// <summary>
        /// Gets or sets the host read write unit.
        /// </summary>
        public SmartHostReadWriteUnit HostReadWriteUnit { get; set; }

        /// <summary>
        /// Gets or sets the nand write unit.
        /// </summary>
        public SmartNandWriteUnit NandWriteUnit { get; set; }

        /// <summary>
        /// Gets or sets the life flags.
        /// </summary>
        public SmartLifeInterpretationFlags LifeFlags { get; set; }

        #endregion
    }
}
