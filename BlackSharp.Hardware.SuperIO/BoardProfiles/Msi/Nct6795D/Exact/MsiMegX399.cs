// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X399 mainboard.
    /// </summary>
    public sealed class MsiMegX399 : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX399"/> class.
        /// </summary>
        public MsiMegX399()
            : base(BoardNameValue, MsiNct6795DMappings.CreateMegX399Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "MEG X399";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
