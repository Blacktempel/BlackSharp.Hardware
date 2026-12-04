// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the GIGABYTE Z170X-Gaming 7 mainboard.
    /// </summary>
    public sealed class GigabyteZ170XGaming7 : LegacyExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GigabyteZ170XGaming7"/> class.
        /// </summary>
        public GigabyteZ170XGaming7()
            : base(ProfileVendorName, ProductName, SupportedChips, CreateMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed profile vendor name value used by this component.
        /// </summary>
        const string ProfileVendorName = "GIGABYTE";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName       = "Z170X-Gaming 7";

        /// <summary>
        /// Stores the known supported chips entries used by this component.
        /// </summary>
        static readonly MainboardChipModel[] SupportedChips =
        {
            MainboardChipModel.IteIT8628E,
        };

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool IsSupportedVendor(MainboardIdentity mainboard)
        {
            return Contains(mainboard.Manufacturer, "GIGABYTE")
                || Contains(mainboard.ProductName, "GIGABYTE");
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates mappings.
        /// </summary>
        /// <returns>The newly created mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMappings()
        {
            return new[]
            {
                new SuperIOSensorMapping("ITE.VIN0" , isHidden: true),
                new SuperIOSensorMapping("ITE.VIN1", "+3.3V", 1.65),
                new SuperIOSensorMapping("ITE.VIN2", "+12V" , 6.0 ),
                new SuperIOSensorMapping("ITE.VIN3", "+5V"  , 2.5 ),
                new SuperIOSensorMapping("ITE.VIN4", isHidden: true),
                new SuperIOSensorMapping("ITE.VIN5", "iGPU VAXG"   ),
                new SuperIOSensorMapping("ITE.VIN6", "DIMM"        ),
                new SuperIOSensorMapping("ITE.VIN7", "5VSB" , 2.0),
                new SuperIOSensorMapping("ITE.VIN8", "VBAT" , 2.0),
                new SuperIOSensorMapping("ITE.VIN9", "AVCC3", 6.4),
                new SuperIOSensorMapping("ITE.TEMP1", "System #1"    ),
                new SuperIOSensorMapping("ITE.TEMP2", "PCH"          ),
                new SuperIOSensorMapping("ITE.TEMP3", "CPU"          ),
                new SuperIOSensorMapping("ITE.TEMP4", "PCIe x16"     ),
                new SuperIOSensorMapping("ITE.TEMP5", "VRM"          ),
                new SuperIOSensorMapping("ITE.TEMP6", "System #2"    ),
                new SuperIOSensorMapping("ITE.FAN1" , "CPU Fan"      ),
                new SuperIOSensorMapping("ITE.FAN2" , "System Fan #1"),
                new SuperIOSensorMapping("ITE.FAN3" , "System Fan #2"),
                new SuperIOSensorMapping("ITE.FAN4" , "System Fan #3"),
                new SuperIOSensorMapping("ITE.FAN5" , "System Fan #4"),
                new SuperIOSensorMapping("ITE.FAN6" , "System Fan #5"),
            };
        }

        #endregion
    }
}
