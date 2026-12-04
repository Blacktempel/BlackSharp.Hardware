// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X470 GAMING M7 AC mainboard.
    /// </summary>
    public sealed class MsiX470GamingM7Ac : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX470GamingM7Ac"/> class.
        /// </summary>
        public MsiX470GamingM7Ac()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateX470GamingM7Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B77";
        const string BoardNameValue = "X470 GAMING M7 AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
