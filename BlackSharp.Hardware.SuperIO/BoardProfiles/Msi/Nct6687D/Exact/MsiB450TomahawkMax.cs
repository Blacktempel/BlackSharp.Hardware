// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B450 TOMAHAWK MAX mainboard.
    /// </summary>
    public sealed class MsiB450TomahawkMax : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB450TomahawkMax"/> class.
        /// </summary>
        public MsiB450TomahawkMax()
            : base(BoardCode, MsiNct6687DMappings.CreateAmdAm4Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C02";
        const string BoardNameValue = "B450 TOMAHAWK MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
