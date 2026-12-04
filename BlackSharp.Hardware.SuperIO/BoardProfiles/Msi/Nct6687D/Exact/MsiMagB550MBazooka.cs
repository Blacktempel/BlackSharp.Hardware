// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B550M BAZOOKA mainboard.
    /// </summary>
    public sealed class MsiMagB550MBazooka : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB550MBazooka"/> class.
        /// </summary>
        public MsiMagB550MBazooka()
            : base(BoardCode, MsiNct6687DMappings.CreateMagB550MBazookaMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C92";
        const string BoardNameValue = "MAG B550M BAZOOKA";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
