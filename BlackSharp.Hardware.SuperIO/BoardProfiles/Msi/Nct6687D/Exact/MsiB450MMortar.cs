// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B450M MORTAR mainboard.
    /// </summary>
    public sealed class MsiB450MMortar : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB450MMortar"/> class.
        /// </summary>
        public MsiB450MMortar()
            : base(BoardCode, MsiNct6687DMappings.CreateB550TomahawkAndRelatedBoardsMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B89";
        const string BoardNameValue = "B450M MORTAR";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
