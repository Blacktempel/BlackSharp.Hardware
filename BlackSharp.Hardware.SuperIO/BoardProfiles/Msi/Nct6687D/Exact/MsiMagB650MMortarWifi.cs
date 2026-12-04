// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B650M MORTAR WIFI mainboard.
    /// </summary>
    public sealed class MsiMagB650MMortarWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB650MMortarWifi"/> class.
        /// </summary>
        public MsiMagB650MMortarWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAmdAm5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D76";
        const string BoardNameValue = "MAG B650M MORTAR WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
