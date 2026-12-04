// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X370 GAMING M7 ACK mainboard.
    /// </summary>
    public sealed class MsiX370GamingM7Ack : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX370GamingM7Ack"/> class.
        /// </summary>
        public MsiX370GamingM7Ack()
            : base(BoardNameValue, MsiNct6795DMappings.CreateAmdAm4Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X370 GAMING M7 ACK";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
