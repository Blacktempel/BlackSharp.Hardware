// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO A620AM-G EVO WIFI mainboard.
    /// </summary>
    public sealed class MsiProA620AMGEvoWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProA620AMGEvoWifi"/> class.
        /// </summary>
        public MsiProA620AMGEvoWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAm5MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E96";
        const string BoardNameValue = "PRO A620AM-G EVO WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
