// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B550 TOMAHAWK mainboard.
    /// </summary>
    public sealed class MsiMagB550Tomahawk : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB550Tomahawk"/> class.
        /// </summary>
        public MsiMagB550Tomahawk()
            : base(BoardCode, MsiNct6687DMappings.CreateB550TomahawkAndRelatedBoardsMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C91";
        const string BoardNameValue = "MAG B550 TOMAHAWK";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
