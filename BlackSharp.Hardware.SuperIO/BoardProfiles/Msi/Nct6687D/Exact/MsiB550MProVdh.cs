// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B550M PRO-VDH mainboard.
    /// </summary>
    public sealed class MsiB550MProVdh : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB550MProVdh"/> class.
        /// </summary>
        public MsiB550MProVdh()
            : base(BoardCode, MsiNct6687DMappings.CreateB550TomahawkAndRelatedBoardsMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C95";
        const string BoardNameValue = "B550M PRO-VDH";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
