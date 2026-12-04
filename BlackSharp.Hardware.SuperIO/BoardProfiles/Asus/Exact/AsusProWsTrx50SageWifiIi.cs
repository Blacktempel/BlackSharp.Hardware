// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS TRX50-SAGE WIFI II mainboard.
    /// </summary>
    public sealed class AsusProWsTrx50SageWifiIi : AsusMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusProWsTrx50SageWifiIi"/> class.
        /// </summary>
        public AsusProWsTrx50SageWifiIi()
            : base(
                DisplayName,
                ProductName,
                NuvotonNct67xxMappings.CreateAsusTrx50Mappings(),
                NuvotonNct67xxMappings.CreateAsusTrx50Nct6701Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "Pro WS TRX50-SAGE WIFI II";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "TRX50-SAGE WIFI II";

        #endregion
    }
}
