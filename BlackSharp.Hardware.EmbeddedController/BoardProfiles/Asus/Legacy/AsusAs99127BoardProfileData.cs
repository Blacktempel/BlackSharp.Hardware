// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy
{
    /// <summary>
    /// Provides the ASUS AS99127 board profile data implementation used by the hardware monitoring system.
    /// </summary>
    static class AsusAs99127BoardProfileData
    {
        #region Fields

        /// <summary>
        /// Stores the known supported chips entries used by this component.
        /// </summary>
        public static readonly MainboardChipModel[] SupportedChips =
        {
            MainboardChipModel.AsusAS99127F,
            MainboardChipModel.AsusAS99127,
        };

        #endregion

        #region Public

        /// <summary>
        /// Creates mappings.
        /// </summary>
        /// <returns>The newly created mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateMappings()
        {
            return new[]
            {
                new SuperIOSensorMapping("WINBOND.VIN0" , "Vcore"         ),
                new SuperIOSensorMapping("WINBOND.VIN1" , "+3.3V"         ),
                new SuperIOSensorMapping("WINBOND.VIN2" , "+5V"           ),
                new SuperIOSensorMapping("WINBOND.VIN3" , "+12V"          ),
                new SuperIOSensorMapping("WINBOND.VIN4" , "VIN4"          ),
                new SuperIOSensorMapping("WINBOND.VIN5" , "VIN5"          ),
                new SuperIOSensorMapping("WINBOND.VIN6" , "VIN6"          ),
                new SuperIOSensorMapping("WINBOND.VIN7" , "VIN7"          ),
                new SuperIOSensorMapping("WINBOND.VIN8" , "VIN8"          ),
                new SuperIOSensorMapping("WINBOND.TEMP1", "Temperature #1"),
                new SuperIOSensorMapping("WINBOND.TEMP2", "Temperature #2"),
                new SuperIOSensorMapping("WINBOND.TEMP3", "Temperature #3"),
                new SuperIOSensorMapping("WINBOND.FAN1" , "CPU Fan"       ),
                new SuperIOSensorMapping("WINBOND.FAN2" , "Chassis Fan #1"),
                new SuperIOSensorMapping("WINBOND.FAN3" , "Chassis Fan #2"),
                new SuperIOSensorMapping("WINBOND.FAN4" , "Chassis Fan #3"),
                new SuperIOSensorMapping("WINBOND.FAN5" , "Chassis Fan #4"),
            };
        }

        #endregion
    }
}
