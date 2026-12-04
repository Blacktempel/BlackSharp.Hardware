// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B860-P WIFI / PRO B860-P mainboard.
    /// </summary>
    public sealed class MsiProB860PWifiProB860P : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB860PWifiProB860P"/> class.
        /// </summary>
        public MsiProB860PWifiProB860P()
            : base(BoardCode, MsiNct6687DMappings.CreateProB860AndB850PMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E65";
        const string BoardNameValue = "PRO B860-P WIFI / PRO B860-P";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
