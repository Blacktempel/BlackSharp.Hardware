// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B250M PRO-VDH mainboard.
    /// </summary>
    public sealed class MsiB250MProVdh : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB250MProVdh"/> class.
        /// </summary>
        public MsiB250MProVdh()
            : base(BoardNameValue, MsiNct6795DMappings.CreateIntel200MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "B250M PRO-VDH";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
