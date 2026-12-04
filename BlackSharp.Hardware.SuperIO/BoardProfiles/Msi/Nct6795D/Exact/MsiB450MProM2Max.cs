// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B450M PRO-M2 MAX mainboard.
    /// </summary>
    public sealed class MsiB450MProM2Max : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB450MProM2Max"/> class.
        /// </summary>
        public MsiB450MProM2Max()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB450MProM2MaxMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B84";
        const string BoardNameValue = "B450M PRO-M2 MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
