// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X670E GODLIKE mainboard.
    /// </summary>
    public sealed class MsiMegX670EGodlike : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX670EGodlike"/> class.
        /// </summary>
        public MsiMegX670EGodlike()
            : base(BoardCode, MsiNct6687DMappings.CreateMegAndCarbonX670EMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D70";
        const string BoardNameValue = "MEG X670E GODLIKE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
