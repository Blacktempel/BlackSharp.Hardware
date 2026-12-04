// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact
{
    /// <summary>
    /// Maps the IT8720F inputs on the GIGABYTE GA-990XA-UD3 mainboard.
    /// </summary>
    public sealed class GigabyteGA990XAUD3 : LegacyExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteGA990XAUD3"/> class.
        /// </summary>
        public GigabyteGA990XAUD3()
            : base(ProfileVendorName, ProductName, SupportedChips, CreateMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the mainboard manufacturer in SMBIOS.
        /// </summary>
        private const string ProfileVendorName = "GIGABYTE";

        /// <summary>
        /// Identifies the mainboard product in SMBIOS.
        /// </summary>
        private const string ProductName = "GA-990XA-UD3";

        /// <summary>
        /// Converts the IT8720F's divided 5 V inputs to rail voltages.
        /// </summary>
        private const double FiveVoltGain = 1.0 + 6.8 / 10.0;

        /// <summary>
        /// Converts the mainboard's divided 12 V input to a rail voltage.
        /// </summary>
        private const double TwelveVoltGain = 1.0 + 24.3 / 8.2;

        /// <summary>
        /// Limits this wiring layout to the IT8720F used on early board revisions.
        /// </summary>
        private static readonly MainboardChipModel[] SupportedChips =
        {
            MainboardChipModel.IteIT8720F,
        };

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool IsSupportedVendor(MainboardIdentity mainboard)
        {
            return Contains(mainboard.Manufacturer, ProfileVendorName)
                || Contains(mainboard.ProductName, ProfileVendorName);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates sensor mappings for the wired inputs.
        /// </summary>
        /// <returns>The sensor names and voltage gains for the mainboard.</returns>
        private static SuperIOSensorMapping[] CreateMappings()
        {
            return new[]
            {
                new SuperIOSensorMapping("ITE.VIN0" , "Vcore"                     ),
                new SuperIOSensorMapping("ITE.VIN1" , "DIMM"                      ),
                new SuperIOSensorMapping("ITE.VIN2" , "+3.3V"                     ),
                new SuperIOSensorMapping("ITE.VIN3" , "+5V"   , FiveVoltGain      ),
                new SuperIOSensorMapping("ITE.VIN4" , "+12V"  , TwelveVoltGain    ),
                new SuperIOSensorMapping("ITE.VIN7" , "5VSB"  , FiveVoltGain      ),
                new SuperIOSensorMapping("ITE.VIN8" , "VBAT"                      ),
                new SuperIOSensorMapping("ITE.TEMP1", "Temperature #1"            ),
                new SuperIOSensorMapping("ITE.TEMP2", "Temperature #2"            ),
                new SuperIOSensorMapping("ITE.TEMP3", "Temperature #3"            ),
                new SuperIOSensorMapping("ITE.FAN1" , "Fan #1"                    ),
                new SuperIOSensorMapping("ITE.FAN2" , "Fan #2"                    ),
                new SuperIOSensorMapping("ITE.FAN3" , "Fan #3"                    ),
            };
        }

        #endregion
    }
}
