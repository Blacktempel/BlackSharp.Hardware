// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI CREATOR X299 mainboard.
    /// </summary>
    public sealed class MsiCreatorX299 : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiCreatorX299"/> class.
        /// </summary>
        public MsiCreatorX299()
            : base(BoardCode, MsiNct6687DMappings.CreateIntelHedtMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B96";
        const string BoardNameValue = "CREATOR X299";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
