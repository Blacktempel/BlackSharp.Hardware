// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton
{
    /// <summary>
    /// Provides shared sensor mappings for the <see cref="NuvotonNct668xMappings"/> profile family.
    /// </summary>
    static class NuvotonNct668xMappings
    {
        #region Public

        /// <summary>
        /// Creates ASRock mappings.
        /// </summary>
        /// <returns>The newly created ASRock mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsrockMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "CPU Optional Fan",
                "Chassis Fan #1",
                "Chassis Fan #2",
                "Chassis Fan #3",
                "Chassis Fan #4",
                "Chassis Fan #5",
                "Chassis Fan #6",
                "AIO Pump Fan",
                "Water Pump Fan",
                "Chassis Fan #7");
        }

        /// <summary>
        /// Creates GIGABYTE mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "System Fan #1",
                "System Fan #2",
                "System Fan #3",
                "System Fan #4",
                "System Fan #5",
                "System Fan #6",
                "System Fan #7",
                "System Fan #8",
                "System Fan #9",
                "System Fan #10");
        }

        /// <summary>
        /// Creates colorful mappings.
        /// </summary>
        /// <returns>The newly created colorful mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateColorfulMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "Pump Fan",
                "System Fan #1",
                "System Fan #2",
                "System Fan #3",
                "System Fan #4",
                "System Fan #5",
                "System Fan #6",
                "System Fan #7",
                "System Fan #8",
                "System Fan #9");
        }

        /// <summary>
        /// Creates ASUS mappings.
        /// </summary>
        /// <returns>The newly created ASUS mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsusMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "CPU Optional Fan",
                "Chassis Fan #1",
                "Chassis Fan #2",
                "Chassis Fan #3",
                "High Amp Fan",
                "AIO Pump Fan",
                "Water Pump Fan",
                "Extension Fan #1",
                "Extension Fan #2",
                "Extension Fan #3");
        }

        /// <summary>
        /// Creates MSI mappings.
        /// </summary>
        /// <returns>The newly created MSI mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateMsiMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "Pump Fan",
                "System Fan #1",
                "System Fan #2",
                "System Fan #3",
                "System Fan #4",
                "System Fan #5",
                "System Fan #6",
                "Pump Fan #2",
                "EZ-Connect Fan",
                "System Fan #7");
        }

        /// <summary>
        /// Creates desktop mappings.
        /// </summary>
        /// <returns>The newly created desktop mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateDesktopMappings()
        {
            return CreateGigabyteMappings();
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates mappings.
        /// </summary>
        /// <param name="fanNames">The fan names used by the operation.</param>
        /// <returns>The newly created mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMappings(params string[] fanNames)
        {
            return CreateSensorMappings
            (
                new("NCT6687D.TEMP1" , "CPU"                             ),
                new("NCT6687D.TEMP2" , "System"                          ),
                new("NCT6687D.TEMP3" , "MOS"                             ),
                new("NCT6687D.TEMP4" , "PCH"                             ),
                new("NCT6687D.TEMP5" , "PCIe"                            ),
                new("NCT6687D.TEMP6" , "M.2"                             ),
                new("NCT6687D.TEMP7" , "M.2 #2"                          ),
                new("NCT6687D.TEMP8" , "M.2 #3"                          ),
                new("NCT6687D.TEMP9" , "Temperature #9"                  ),
                new("NCT6687D.TEMP10", "Temperature #10"                 ),
                new("NCT6687D.TEMP11", "Temperature #11"                 ),
                new("NCT6687D.VIN0"  , "+12V"          , 12.0),
                new("NCT6687D.VIN1"  , "+5V"           ,  5.0),
                new("NCT6687D.VIN2"  , "CPU Vcore"                       ),
                new("NCT6687D.VIN3"  , "CPU System Agent"                ),
                new("NCT6687D.VIN4"  , "CPU IO"                          ),
                new("NCT6687D.VIN5"  , "DRAM"                            ),
                new("NCT6687D.VIN6"  , "PCH"                             ),
                new("NCT6687D.VIN7"  , "VCCIN AUX"                       ),
                new("NCT6687D.VIN8"  , "VIN8"                            ),
                new("NCT6687D.VIN9"  , "VIN9"                            ),
                new("NCT6687D.VIN10" , "VIN10"                           ),
                new("NCT6687D.VIN11" , "VIN11"                           ),
                new("NCT6687D.VIN12" , "VIN12"                           ),
                new("NCT6687D.VIN13" , "VIN13"                           ),
                new("NCT6687D.FAN1"  , fanNames[0]                        ),
                new("NCT6687D.FAN2"  , fanNames[1]                        ),
                new("NCT6687D.FAN3"  , fanNames[2]                        ),
                new("NCT6687D.FAN4"  , fanNames[3]                        ),
                new("NCT6687D.FAN5"  , fanNames[4]                        ),
                new("NCT6687D.FAN6"  , fanNames[5]                        ),
                new("NCT6687D.FAN7"  , fanNames[6]                        ),
                new("NCT6687D.FAN8"  , fanNames[7]                        ),
                new("NCT6687D.FAN9"  , fanNames[8]                        ),
                new("NCT6687D.FAN10" , fanNames[9]                        ),
                new("NCT6687D.FAN11" , fanNames[10]                       )
            );
        }

        /// <summary>
        /// Creates sensor mappings.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The newly created sensor mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateSensorMappings(params SuperIOSensorMapping[] mappings)
        {
            return mappings;
        }

        #endregion
    }
}
