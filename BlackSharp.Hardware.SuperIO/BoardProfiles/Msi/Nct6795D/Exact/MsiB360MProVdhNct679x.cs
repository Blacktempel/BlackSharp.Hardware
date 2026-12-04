// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B360M PRO-VDH mainboard.
    /// </summary>
    public sealed class MsiB360MProVdhNct679x : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB360MProVdhNct679x"/> class.
        /// </summary>
        public MsiB360MProVdhNct679x()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateIntel300CpuSocketAndCoreMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B24";
        const string BoardNameValue = "B360M PRO-VDH";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
