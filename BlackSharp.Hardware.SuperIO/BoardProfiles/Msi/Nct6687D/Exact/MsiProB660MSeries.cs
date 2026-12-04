// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B660M-A / MAG B660M BAZOOKA mainboard.
    /// </summary>
    public sealed class MsiProB660MSeries : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB660MSeries"/> class.
        /// </summary>
        public MsiProB660MSeries()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D43";
        const string BoardNameValue = "PRO B660M-A / MAG B660M BAZOOKA";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
