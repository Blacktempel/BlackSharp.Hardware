// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO X670-P WIFI mainboard.
    /// </summary>
    public sealed class MsiProX670PWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProX670PWifi"/> class.
        /// </summary>
        public MsiProX670PWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateProAndTomahawkX670Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D67";
        const string BoardNameValue = "PRO X670-P WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
