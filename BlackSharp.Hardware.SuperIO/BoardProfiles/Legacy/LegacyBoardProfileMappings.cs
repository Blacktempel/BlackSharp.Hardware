// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy
{
    /// <summary>
    /// Provides shared sensor mappings for the <see cref="LegacyBoardProfileMappings"/> profile family.
    /// </summary>
    static class LegacyBoardProfileMappings
    {
        #region Public

        /// <summary>
        /// Creates ASUS Winbond mappings.
        /// </summary>
        /// <returns>The newly created ASUS Winbond mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsusWinbondMappings()
        {
            return CreateWinbondMappings(
                new[] { "Vcore", "+3.3V", "+5V", "+12V", "VIN4", "VIN5", "VIN6", "VIN7", "VIN8" },
                new[] { "CPU Fan", "Chassis Fan #1", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4" });
        }

        /// <summary>
        /// Creates Intel Winbond mappings.
        /// </summary>
        /// <returns>The newly created Intel Winbond mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntelWinbondMappings()
        {
            return CreateWinbondMappings(
                new[] { "Vcore", "+12V", "+5V", "+3.3V", "VIN4", "VIN5", "VIN6", "VIN7", "VIN8" },
                new[] { "Processor Fan", "Rear Fan", "Front Fan", "Auxiliary Fan #1", "Auxiliary Fan #2" });
        }

        /// <summary>
        /// Creates generic Winbond mappings.
        /// </summary>
        /// <returns>The newly created generic Winbond mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGenericWinbondMappings()
        {
            return CreateWinbondMappings(
                new[] { "VIN0", "VIN1", "VIN2", "VIN3", "VIN4", "VIN5", "VIN6", "VIN7", "VIN8" },
                new[] { "CPU Fan", "System Fan #1", "System Fan #2", "System Fan #3", "System Fan #4" });
        }

        /// <summary>
        /// Creates generic ITE mappings.
        /// </summary>
        /// <returns>The newly created generic ITE mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGenericIteMappings()
        {
            return CreateIteMappings(
                new[] { "CPU Fan", "System Fan #1", "System Fan #2", "System Fan #3", "System Fan #4", "System Fan #5" });
        }

        /// <summary>
        /// Creates evga ITE mappings.
        /// </summary>
        /// <returns>The newly created evga ITE mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateEvgaIteMappings()
        {
            return CreateGenericIteMappings();
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates ITE mappings.
        /// </summary>
        /// <param name="fanNames">The fan names used by the operation.</param>
        /// <returns>The newly created ITE mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateIteMappings(string[] fanNames)
        {
            return CreateIteSensorMappings
            (
                new SuperIOSensorMapping("ITE.VIN0" , "Vcore"        ),
                new SuperIOSensorMapping("ITE.VIN1" , "Vccp2"        ),
                new SuperIOSensorMapping("ITE.VIN2" , "+3.3V"        ),
                new SuperIOSensorMapping("ITE.VIN7" , "3VSB"         ),
                new SuperIOSensorMapping("ITE.VIN8" , "VBAT"         ),
                new SuperIOSensorMapping("ITE.TEMP1", "CPU"          ),
                new SuperIOSensorMapping("ITE.TEMP2", "Motherboard"  ),
                new SuperIOSensorMapping("ITE.TEMP3", "Auxiliary"    ),
                new SuperIOSensorMapping("ITE.FAN1" , fanNames[0]    ),
                new SuperIOSensorMapping("ITE.FAN2" , fanNames[1]    ),
                new SuperIOSensorMapping("ITE.FAN3" , fanNames[2]    ),
                new SuperIOSensorMapping("ITE.FAN4" , fanNames[3]    ),
                new SuperIOSensorMapping("ITE.FAN5" , fanNames[4]    ),
                new SuperIOSensorMapping("ITE.FAN6" , fanNames[5]    )
            );
        }

        /// <summary>
        /// Creates ITE sensor mappings.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The newly created ITE sensor mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateIteSensorMappings(params SuperIOSensorMapping[] mappings)
        {
            return mappings;
        }

        /// <summary>
        /// Creates Winbond mappings.
        /// </summary>
        /// <param name="voltageNames">The voltage names used by the operation.</param>
        /// <param name="fanNames">The fan names used by the operation.</param>
        /// <returns>The newly created Winbond mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateWinbondMappings(string[] voltageNames, string[] fanNames)
        {
            return new[]
            {
                new SuperIOSensorMapping("WINBOND.VIN0" , voltageNames[0] ),
                new SuperIOSensorMapping("WINBOND.VIN1" , voltageNames[1] ),
                new SuperIOSensorMapping("WINBOND.VIN2" , voltageNames[2] ),
                new SuperIOSensorMapping("WINBOND.VIN3" , voltageNames[3] ),
                new SuperIOSensorMapping("WINBOND.VIN4" , voltageNames[4] ),
                new SuperIOSensorMapping("WINBOND.VIN5" , voltageNames[5] ),
                new SuperIOSensorMapping("WINBOND.VIN6" , voltageNames[6] ),
                new SuperIOSensorMapping("WINBOND.VIN7" , voltageNames[7] ),
                new SuperIOSensorMapping("WINBOND.VIN8" , voltageNames[8] ),
                new SuperIOSensorMapping("WINBOND.TEMP1", "Temperature #1"),
                new SuperIOSensorMapping("WINBOND.TEMP2", "Temperature #2"),
                new SuperIOSensorMapping("WINBOND.TEMP3", "Temperature #3"),
                new SuperIOSensorMapping("WINBOND.FAN1" , fanNames[0]     ),
                new SuperIOSensorMapping("WINBOND.FAN2" , fanNames[1]     ),
                new SuperIOSensorMapping("WINBOND.FAN3" , fanNames[2]     ),
                new SuperIOSensorMapping("WINBOND.FAN4" , fanNames[3]     ),
                new SuperIOSensorMapping("WINBOND.FAN5" , fanNames[4]     ),
            };
        }

        #endregion
    }
}
