// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dell
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Dell XPS 8700 mainboard with product code 0KWVT8.
    /// </summary>
    public sealed class DellXps8700 : DellNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DellXps8700"/> class.
        /// </summary>
        public DellXps8700()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateServerMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "0KWVT8";

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "Dell XPS 8700";

        #endregion
    }
}
