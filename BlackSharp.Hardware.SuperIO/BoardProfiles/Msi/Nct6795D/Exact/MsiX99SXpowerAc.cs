// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X99S XPOWER AC mainboard.
    /// </summary>
    public sealed class MsiX99SXpowerAc : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX99SXpowerAc"/> class.
        /// </summary>
        public MsiX99SXpowerAc()
            : base(BoardNameValue, MsiNct6795DMappings.CreateZ370PcProAndX99FanOrderMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X99S XPOWER AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
