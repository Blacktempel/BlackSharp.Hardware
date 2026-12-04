// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X99A GAMING 7 mainboard.
    /// </summary>
    public sealed class MsiX99AGaming7 : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX99AGaming7"/> class.
        /// </summary>
        public MsiX99AGaming7()
            : base(BoardNameValue, MsiNct6795DMappings.CreateZ370PcProAndX99FanOrderMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X99A GAMING 7";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
