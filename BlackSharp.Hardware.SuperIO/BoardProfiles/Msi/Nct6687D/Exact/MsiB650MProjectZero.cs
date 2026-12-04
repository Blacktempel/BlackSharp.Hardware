// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B650M PROJECT ZERO mainboard.
    /// </summary>
    public sealed class MsiB650MProjectZero : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB650MProjectZero"/> class.
        /// </summary>
        public MsiB650MProjectZero()
            : base(BoardCode, MsiNct6687DMappings.CreateAmdAm5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E09";
        const string BoardNameValue = "B650M PROJECT ZERO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
