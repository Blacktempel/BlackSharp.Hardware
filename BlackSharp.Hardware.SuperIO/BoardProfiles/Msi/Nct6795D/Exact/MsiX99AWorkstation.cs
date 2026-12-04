// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X99A WORKSTATION mainboard.
    /// </summary>
    public sealed class MsiX99AWorkstation : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX99AWorkstation"/> class.
        /// </summary>
        public MsiX99AWorkstation()
            : base(BoardNameValue, MsiNct6795DMappings.CreateZ370PcProAndX99FanOrderMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X99A WORKSTATION";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
