// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B350 TOMAHAWK mainboard.
    /// </summary>
    public sealed class MsiB350Tomahawk : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB350Tomahawk"/> class.
        /// </summary>
        public MsiB350Tomahawk()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB350TomahawkMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A34";
        const string BoardNameValue = "B350 TOMAHAWK";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
