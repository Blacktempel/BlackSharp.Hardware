// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG Z490 TOMAHAWK mainboard.
    /// </summary>
    public sealed class MsiMagZ490Tomahawk : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagZ490Tomahawk"/> class.
        /// </summary>
        public MsiMagZ490Tomahawk()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel400SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C80";
        const string BoardNameValue = "MAG Z490 TOMAHAWK";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
