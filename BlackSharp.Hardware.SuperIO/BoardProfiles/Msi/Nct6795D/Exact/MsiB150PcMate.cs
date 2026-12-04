// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B150 PC MATE mainboard.
    /// </summary>
    public sealed class MsiB150PcMate : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB150PcMate"/> class.
        /// </summary>
        public MsiB150PcMate()
            : base(BoardNameValue, MsiNct6795DMappings.CreateB150H170AndX99Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "B150 PC MATE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
