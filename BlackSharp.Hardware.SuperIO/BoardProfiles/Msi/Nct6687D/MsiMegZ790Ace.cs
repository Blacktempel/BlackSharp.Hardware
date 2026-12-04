// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z790 ACE mainboard.
    /// </summary>
    public sealed class MsiMegZ790Ace : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ790Ace"/> class.
        /// </summary>
        public MsiMegZ790Ace()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ790AceMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D86";
        const string BoardNameValue = "MEG Z790 ACE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion

    }
}
