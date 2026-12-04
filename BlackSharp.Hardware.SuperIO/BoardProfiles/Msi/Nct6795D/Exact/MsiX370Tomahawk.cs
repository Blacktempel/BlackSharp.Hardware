// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X370 TOMAHAWK mainboard.
    /// </summary>
    public sealed class MsiX370Tomahawk : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX370Tomahawk"/> class.
        /// </summary>
        public MsiX370Tomahawk()
            : base(BoardNameValue, MsiNct6795DMappings.CreateAmdAm4Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X370 TOMAHAWK";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
