// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO Z790-A WIFI mainboard.
    /// </summary>
    public sealed class MsiProZ790AWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProZ790AWifi"/> class.
        /// </summary>
        public MsiProZ790AWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel700MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E07";
        const string BoardNameValue = "PRO Z790-A WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
