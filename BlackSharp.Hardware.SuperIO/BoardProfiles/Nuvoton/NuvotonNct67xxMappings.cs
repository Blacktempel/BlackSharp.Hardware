// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton
{
    /// <summary>
    /// Provides shared sensor mappings for the <see cref="NuvotonNct67xxMappings"/> profile family.
    /// </summary>
    static class NuvotonNct67xxMappings
    {
        #region Fields

        /// <summary>
        /// Defines the fixed ASUS five volt multiplier value used by this component.
        /// </summary>
        const double AsusFiveVoltMultiplier          = 5.0;

        /// <summary>
        /// Defines the fixed ASUS twelve volt multiplier value used by this component.
        /// </summary>
        const double AsusTwelveVoltMultiplier        = 12.0;

        /// <summary>
        /// Defines the fixed ASUS double voltage multiplier value used by this component.
        /// </summary>
        const double AsusDoubleVoltageMultiplier     = 2.0;

        /// <summary>
        /// Defines the fixed ASUS modern five volt multiplier value used by this component.
        /// </summary>
        const double AsusModernFiveVoltMultiplier    = 5.02;

        /// <summary>
        /// Defines the fixed ASUS modern twelve volt multiplier value used by this component.
        /// </summary>
        const double AsusModernTwelveVoltMultiplier  = 11.98;

        /// <summary>
        /// Defines the fixed ASUS seven volt multiplier value used by this component.
        /// </summary>
        const double AsusSevenVoltMultiplier         = 7.0;

        /// <summary>
        /// Defines the fixed ASUS AM5CORE voltage multiplier value used by this component.
        /// </summary>
        const double AsusAm5CoreVoltageMultiplier    = 1.11001100110011;

        /// <summary>
        /// Defines the fixed ASUS AM5 standby voltage multiplier value used by this component.
        /// </summary>
        const double AsusAm5StandbyVoltageMultiplier = 1.76595744680851;

        /// <summary>
        /// Defines the fixed ASUS AM5RUN voltage multiplier value used by this component.
        /// </summary>
        const double AsusAm5RunVoltageMultiplier     = 1.47275405007364;

        /// <summary>
        /// Defines the fixed ASUS X870 pll voltage multiplier value used by this component.
        /// </summary>
        const double AsusX870PllVoltageMultiplier    = 1.47272727272727;

        #endregion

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
                "Fan #8",
                "Fan #9");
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
                "Extension Fan");
        }

        /// <summary>
        /// Creates ASUS mappings.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <returns>The newly created ASUS mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsusMappings(string productName)
        {
            // Match the most specific board families first because several ASUS product names share broad prefixes.
            if (ProductIs(productName, "P8P67", "P8Z68"))
            {
                return CreateAsusP8P67AndP8Z68Mappings();
            }

            if (ProductIs(productName, "Maximus IV"))
            {
                return CreateAsusMaximusIvMappings();
            }

            if (ProductIs(productName, "P8H67", "P8Q67", "P8P67-M", "P8H61", "P8B WS", "P8C WS"))
            {
                return CreateAsusP8H67AndWorkstationMappings();
            }

            if (ProductIs(productName, "SABERTOOTH P67"))
            {
                return CreateAsusSabertoothP67Mappings();
            }

            if (ProductIs(productName, "Maximus IV Extreme-Z"))
            {
                return CreateAsusMaximusIvExtremeZMappings();
            }

            if (ProductIs(productName, "Maximus IV GENE-Z"))
            {
                return CreateAsusMaximusIvGeneZMappings();
            }

            if (ProductIs(productName, "P9X79"))
            {
                return CreateAsusP9X79Mappings();
            }

            if (ProductIs(productName, "RAMPAGE IV", "RAMPAGE IV EXTREME"))
            {
                return CreateAsusRampageIvMappings();
            }

            if (ProductIs(productName, "SABERTOOTH X79"))
            {
                return CreateAsusSabertoothX79Mappings();
            }

            if (ProductIs(productName, "P8Z77-V", "P8Z77 WS", "MAXIMUS V FORMULA", "MAXIMUS V EXTREME", "MAXIMUS V GENE"))
            {
                return CreateAsusP8Z77VAndMaximusVMappings();
            }

            if (ProductIs(productName, "P8H77", "P8Q77", "P8Z77-V LX", "Z77-A", "P8Z77"))
            {
                return CreateAsusP8H77AndP8Z77Mappings();
            }

            if (ProductIs(productName, "SABERTOOTH Z77"))
            {
                return CreateAsusSabertoothZ77Mappings();
            }

            if (ProductIs(productName, "H61M-E"))
            {
                return CreateAsusH61MEMappings();
            }

            if (ProductIs(productName, "M5A87"))
            {
                return CreateAsusM5A87Mappings();
            }

            if (ProductIs(productName, "A55M"))
            {
                return CreateAsusA55MMappings();
            }

            if (ProductIs(productName, "CROSSHAIR VIII", "CROSSHAIR VIII IMPACT"))
            {
                return CreateAsusCrosshairViiiMappings();
            }

            if (ProductIs(productName, "CROSSHAIR VIII DARK", "Pro WS X570"))
            {
                return CreateAsusCrosshairViiiDarkAndProWsX570Mappings();
            }

            if (ProductIs(productName, "CROSSHAIR VIII EXTREME"))
            {
                return CreateAsusCrosshairViiiExtremeMappings();
            }

            if (ProductIs(productName, "PRIME X570-P", "TUF GAMING X570"))
            {
                return CreateAsusPrimeX570PAndTufX570Mappings();
            }

            if (ProductIs(productName, "STRIX X570-I", "STRIX X570"))
            {
                return CreateAsusStrixX570Mappings();
            }

            if (ProductIs(productName, "PRIME X570-PRO"))
            {
                return CreateAsusPrimeX570ProMappings();
            }

            if (ProductIs(productName, "TUF GAMING B550M", "PRIME B550"))
            {
                return CreateAsusTufB550MAndPrimeB550Mappings();
            }

            if (ProductIs(productName, "STRIX B550-XE", "STRIX B550-I", "STRIX B550-E"))
            {
                return CreateAsusStrixB550XeEIMappings();
            }

            if (ProductIs(productName, "STRIX B550", "TUF GAMING B550", "PRIME B550-PLUS"))
            {
                return CreateAsusStrixB550AndTufPrimeB550PlusMappings();
            }

            if (ProductIs(productName, "ProArt B550"))
            {
                return CreateAsusProArtB550Mappings();
            }

            if (ProductIs(productName, "ZENITH II"))
            {
                return CreateAsusZenithIiMappings();
            }

            if (ProductIs(productName, "ProArt X570"))
            {
                return CreateAsusProArtX570Mappings();
            }

            if (ProductIs(productName, "CROSSHAIR X670E EXTREME"))
            {
                return CreateAsusCrosshairX670EExtremeMappings();
            }

            if (ProductIs(productName, "CROSSHAIR X670"))
            {
                return CreateAsusCrosshairX670Mappings();
            }

            if (ProductIs(productName, "ProArt X670", "STRIX X670E"))
            {
                return CreateAsusProArtAndStrixX670EMappings();
            }

            if (ProductIs(productName, "STRIX X670E-I", "STRIX B650E-I"))
            {
                return CreateAsusStrixX670EIAndB650EIMappings();
            }

            if (ProductIs(productName, "TUF GAMING X670E", "PRIME X670E-PRO", "STRIX B650E-E"))
            {
                return CreateAsusTufPrimeX670EAndStrixB650EEMappings();
            }

            if (ProductIs(productName, "B650M"))
            {
                return CreateAsusB650MMappings();
            }

            if (ProductIs(productName, "PRIME X670-P"))
            {
                return CreateAsusPrimeX670PMappings();
            }

            if (ProductIs(productName, "STRIX B650", "ProArt B650"))
            {
                return CreateAsusStrixAndProArtB650Mappings();
            }

            if (ProductIs(productName, "TRX50-SAGE WIFI II", "TRX50"))
            {
                return CreateAsusTrx50Mappings();
            }

            if (ProductIs(productName, "WRX90"))
            {
                return CreateAsusWrx90Mappings();
            }

            if (ProductIs(productName, "CROSSHAIR X870E EXTREME"))
            {
                return CreateAsusCrosshairX870EExtremeMappings();
            }

            if (ProductIs(productName, "CROSSHAIR X870E APEX", "CROSSHAIR X870E HERO BTF", "CROSSHAIR X870"))
            {
                return CreateAsusCrosshairX870Mappings();
            }

            if (ProductIs(productName, "STRIX X870E", "ProArt X870E"))
            {
                return CreateAsusStrixAndProArtX870EMappings();
            }

            if (ProductIs(productName, "TUF GAMING X870"))
            {
                return CreateAsusTufX870Mappings();
            }

            if (ProductIs(productName, "STRIX B850-E"))
            {
                return CreateAsusStrixB850EMappings();
            }

            if (ProductIs(productName, "PRIME X870"))
            {
                return CreateAsusPrimeX870Mappings();
            }

            if (ProductIs(productName, "STRIX B850"))
            {
                return CreateAsusStrixB850Mappings();
            }

            if (ProductIs(productName, "STRIX X870-I"))
            {
                return CreateAsusStrixX870IMappings();
            }

            if (ProductIs(productName, "STRIX B850-I"))
            {
                return CreateAsusStrixB850IMappings();
            }

            if (ProductIs(productName, "B850M"))
            {
                return CreateAsusB850MMappings();
            }

            if (ProductIs(productName, "STRIX X870"))
            {
                return CreateAsusStrixX870Mappings();
            }

            if (ProductIs(productName, "MAXIMUS VI ", "MAXIMUS VII FORMULA", "MAXIMUS VII "))
            {
                return CreateAsusMaximusViAndViiMappings();
            }

            if (ProductIs(productName, "Z87-WS", "Z87-DELUXE", "Z87-EXPERT", "Z87-PRO", "P9D", "Z97-DELUXE", "Z97-PRO"))
            {
                return CreateAsusZ87AndZ97DeluxeMappings();
            }

            if (ProductIs(productName, "Z87-K"))
            {
                return CreateAsusZ87KMappings();
            }

            if (ProductIs(productName, "H87M-PLUS", "B85M-E", "B85M-G", "Q87M-E"))
            {
                return CreateAsusH87MAndB85MMappings();
            }

            if (ProductIs(productName, "SABERTOOTH Z87", "GRYPHON Z87", "SABERTOOTH Z97", "GRYPHON Z97"))
            {
                return CreateAsusSabertoothAndGryphonZ87Z97Mappings();
            }

            if (ProductIs(productName, "RAMPAGE IV BLACK EDITION"))
            {
                return CreateAsusRampageIvBlackEditionMappings();
            }

            if (ProductIs(productName, "X79-DELUXE"))
            {
                return CreateAsusX79DeluxeMappings();
            }

            if (ProductIs(productName, "Z97-C", "Z97-P", "Z97-K/USB 3.1"))
            {
                return CreateAsusZ97CAndZ97PMappings();
            }

            if (ProductIs(productName, "Z97-K", "Z97M-PLUS", "H97M-PLUS"))
            {
                return CreateAsusZ97KAndH97MPlusMappings();
            }

            if (ProductIs(productName, "RAMPAGE V EXTREME", "SABERTOOTH X99"))
            {
                return CreateAsusRampageVExtremeAndSabertoothX99Mappings();
            }

            if (ProductIs(productName, "Z97-PRO GAMER", "H97-PRO GAMER"))
            {
                return CreateAsusZ97AndH97ProGamerMappings();
            }

            if (ProductIs(productName, "RAMPAGE V EDITION 10", "X99-DELUXE II", "STRIX X99", "X99-A II", "X99-E-10G"))
            {
                return CreateAsusX99DeluxeIiAndRampageVEdition10Mappings();
            }

            if (ProductIs(productName, "P8B75-M"))
            {
                return CreateAsusP8B75MMappings();
            }

            if (ProductIs(productName, "P8B75"))
            {
                return CreateAsusP8B75Mappings();
            }

            return CreateAsusMappings();
        }

        /// <summary>
        /// Creates GIGABYTE mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "CPU Optional Fan",
                "System Fan #1",
                "System Fan #2",
                "System Fan #3",
                "System Fan #4",
                "System Fan #5",
                "System Fan #6",
                "System Fan #7");
        }

        /// <summary>
        /// Creates GIGABYTE waterforce mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE waterforce mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteWaterforceMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , 12.0      ),
                new("NCT6795D.VIN2" , "AVCC"                             ),
                new("NCT6795D.VIN3" , "3VCC"                             ),
                new("NCT6795D.VIN4" , "+5V"        , 22.2 / 8.2),
                new("NCT6795D.VIN5" , "CPU System Agent"                  ),
                new("NCT6795D.VIN6" , "CPU IO"                            ),
                new("NCT6795D.VIN7" , "3VSB"                              ),
                new("NCT6795D.VIN8" , "VBAT"                              ),
                new("NCT6795D.VIN9" , "VTT"                               ),
                new("NCT6795D.VIN10", "DRAM"                              ),
                new("NCT6795D.VIN11", "PCH"                               ),
                new("NCT6795D.TEMP0", "Motherboard"                       ),
                new("NCT6795D.TEMP1", "CPU"                               ),
                new("NCT6795D.TEMP2", "PCH"                               ),
                new("NCT6795D.TEMP3", "VRM MOS"                           ),
                new("NCT6795D.TEMP4", "PCIe"                              ),
                new("NCT6795D.TEMP5", "Auxiliary"                         ),
                new("NCT6795D.FAN1" , "CPU Fan"                           ),
                new("NCT6795D.FAN2" , "System Fan #1"                     ),
                new("NCT6795D.FAN3" , "System Fan #2"                     ),
                new("NCT6795D.FAN4" , "System Fan #3"                     ),
                new("NCT6795D.FAN5" , "System Fan #4"                     ),
                new("NCT6795D.FAN6" , "System Fan #5"                     ),
                new("NCT6795D.FAN7" , "System Fan #6"                     ),
                new("NCT6795D.FLOW1", "Water Flow"                        ));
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
                "System Fan #7");
        }

        /// <summary>
        /// Creates biostar mappings.
        /// </summary>
        /// <returns>The newly created biostar mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateBiostarMappings()
        {
            return CreateGigabyteMappings();
        }

        /// <summary>
        /// Creates supermicro mappings.
        /// </summary>
        /// <returns>The newly created supermicro mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateSupermicroMappings()
        {
            return CreateMappings(
                "CPU Fan #1",
                "CPU Fan #2",
                "System Fan #1",
                "System Fan #2",
                "System Fan #3",
                "System Fan #4",
                "System Fan #5",
                "System Fan #6",
                "System Fan #7");
        }

        /// <summary>
        /// Creates ekf mappings.
        /// </summary>
        /// <returns>The newly created ekf mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateEkfMappings()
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
                "System Fan #8");
        }

        /// <summary>
        /// Creates Intel desktop board mappings.
        /// </summary>
        /// <returns>The newly created Intel desktop board mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntelDesktopBoardMappings()
        {
            return CreateMappings(
                "Processor Fan",
                "Rear Fan",
                "Front Fan",
                "Auxiliary Fan #1",
                "Auxiliary Fan #2",
                "Auxiliary Fan #3",
                "Auxiliary Fan #4",
                "Fan #8",
                "Fan #9");
        }

        /// <summary>
        /// Creates server mappings.
        /// </summary>
        /// <returns>The newly created server mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateServerMappings()
        {
            return CreateSupermicroMappings();
        }

        /// <summary>
        /// Creates mobile mappings.
        /// </summary>
        /// <returns>The newly created mobile mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateMobileMappings()
        {
            return CreateMappings(
                "CPU Fan",
                "System Fan",
                "Auxiliary Fan",
                "Auxiliary Fan #1",
                "Auxiliary Fan #2",
                "Auxiliary Fan #3",
                "Auxiliary Fan #4",
                "Fan #8",
                "Fan #9");
        }

        /// <summary>
        /// Creates desktop mappings.
        /// </summary>
        /// <returns>The newly created desktop mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateDesktopMappings()
        {
            return CreateGigabyteMappings();
        }

        /// <summary>
        /// Creates GIGABYTE Intel 400 series mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE Intel 400 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteIntel400SeriesMappings()
        {
            return CreateSensorMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , 12.0      ),
                new("NCT6795D.VIN2" , "AVCC"                             ),
                new("NCT6795D.VIN3" , "3VCC"                             ),
                new("NCT6795D.VIN4" , "+5V"        , 22.2 / 8.2),
                new("NCT6795D.VIN7" , "3VSB"                             ),
                new("NCT6795D.VIN8" , "VBAT"                             ),
                new("NCT6795D.VIN9" , "CPU VCCIO"                         ),
                new("NCT6795D.VIN10", "DRAM"                              ),
                new("NCT6795D.VIN11", "PCH"                               ),
                new("NCT6795D.TEMP0", "System"                            ),
                new("NCT6795D.TEMP1", "CPU"                               ),
                new("NCT6795D.TEMP2", "PCH"                               ),
                new("NCT6795D.TEMP3", "VRM MOS"                           ),
                new("NCT6795D.TEMP4", "PCIe"                              ),
                new("NCT6795D.FAN1" , "CPU Fan"                           ),
                new("NCT6795D.FAN2" , "CPU Optional Fan"                  ),
                new("NCT6795D.FAN3" , "System Fan #1"                     ),
                new("NCT6795D.FAN4" , "System Fan #2"                     ),
                new("NCT6795D.FAN5" , "System Fan #3"                     ),
                new("NCT6795D.FAN6" , "System Fan #4"                     )
            );
        }

        /// <summary>
        /// Creates biostar Z590 mappings.
        /// </summary>
        /// <returns>The newly created biostar Z590 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateBiostarZ590Mappings()
        {
            return CreateSensorMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , 12.0      ),
                new("NCT6795D.VIN2" , "AVCC"                             ),
                new("NCT6795D.VIN3" , "3VCC"                             ),
                new("NCT6795D.VIN4" , "+5V"        , 22.2 / 8.2),
                new("NCT6795D.VIN7" , "3VSB"                             ),
                new("NCT6795D.VIN8" , "VBAT"                             ),
                new("NCT6795D.VIN9" , "CPU VCCIO"                         ),
                new("NCT6795D.VIN10", "DRAM"                              ),
                new("NCT6795D.TEMP0", "System"                            ),
                new("NCT6795D.TEMP1", "CPU"                               ),
                new("NCT6795D.TEMP2", "PCH"                               ),
                new("NCT6795D.TEMP3", "VRM MOS"                           ),
                new("NCT6795D.FAN1" , "CPU Fan"                           ),
                new("NCT6795D.FAN2" , "CPU Optional Fan"                  ),
                new("NCT6795D.FAN3" , "System Fan #1"                     ),
                new("NCT6795D.FAN4" , "System Fan #2"                     ),
                new("NCT6795D.FAN5" , "System Fan #3"                     )
            );
        }

        /// <summary>
        /// Creates colorful modern mappings.
        /// </summary>
        /// <returns>The newly created colorful modern mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateColorfulModernMappings()
        {
            return CreateSensorMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , 12.0      ),
                new("NCT6795D.VIN2" , "AVCC"                             ),
                new("NCT6795D.VIN3" , "3VCC"                             ),
                new("NCT6795D.VIN4" , "+5V"        , 22.2 / 8.2),
                new("NCT6795D.VIN7" , "3VSB"                             ),
                new("NCT6795D.VIN8" , "VBAT"                             ),
                new("NCT6795D.VIN9" , "VDDP"                              ),
                new("NCT6795D.VIN10", "DRAM"                              ),
                new("NCT6795D.TEMP0", "System"                            ),
                new("NCT6795D.TEMP1", "CPU"                               ),
                new("NCT6795D.TEMP2", "Chipset"                           ),
                new("NCT6795D.TEMP3", "VRM MOS"                           ),
                new("NCT6795D.TEMP4", "PCIe"                              ),
                new("NCT6795D.FAN1" , "CPU Fan"                           ),
                new("NCT6795D.FAN2" , "Pump Fan"                          ),
                new("NCT6795D.FAN3" , "System Fan #1"                     ),
                new("NCT6795D.FAN4" , "System Fan #2"                     ),
                new("NCT6795D.FAN5" , "System Fan #3"                     ),
                new("NCT6795D.FAN6" , "System Fan #4"                     )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS TRX50 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAsusTrx50Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusHedtVoltages("DRAM VDD", AsusAm5CoreVoltageMultiplier, AsusAm5CoreVoltageMultiplier),
                CreateAsusHedtTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"  ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis 2"  ),
                    new("NCT6795D.FAN4", "Chassis 3"  ),
                    new("NCT6795D.FAN5", "Chassis 4"  ),
                    new("NCT6795D.FAN6", "Water Pump+")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS TRX50 NCT6701 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAsusTrx50Nct6701Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusHedtVoltages("VDD_11_S3 / MC", AsusAm5CoreVoltageMultiplier, AsusAm5CoreVoltageMultiplier),
                CreateAsusHedtTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"  ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis 2"  ),
                    new("NCT6795D.FAN4", "Chassis 3"  ),
                    new("NCT6795D.FAN5", "Chassis 4"  ),
                    new("NCT6795D.FAN6", "Water Pump+")));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates sensor mappings for the ASUS P8P67/P8Z68 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP8P67AndP8Z68Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Power"   ),
                    new("NCT6795D.FAN4", "Chassis2"),
                    new("NCT6795D.FAN5", "CPU OPT" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Maximus IV layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusMaximusIvMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateAsusChassisPowerFiveFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P8H67 and related workstation layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP8H67AndWorkstationMappings()
        {
            return CreateAsusMaximusIvMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Sabertooth P67 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusSabertoothP67Mappings()
        {
            return CreateAsusMaximusIvMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Maximus IV Extreme-Z layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusMaximusIvExtremeZMappings()
        {
            return CreateAsusMaximusIvMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Maximus IV GENE-Z layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusMaximusIvGeneZMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"   ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "CPU Fan OPT"),
                    new("NCT6795D.FAN4", "Chassis2"   ),
                    new("NCT6795D.FAN5", "Chassis3"   )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P9X79 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP9X79Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "CPU OPT" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Rampage IV layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusRampageIvMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateAsusCpuOptThreeFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Sabertooth X79 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusSabertoothX79Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1" ),
                    new("NCT6795D.FAN2", "CPU"      ),
                    new("NCT6795D.FAN3", "CPU OPT"  ),
                    new("NCT6795D.FAN4", "Assistant")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P8Z77-V/Maximus V layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP8Z77VAndMaximusVMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusVin1FiveVoltages(),
                CreateAsusMotherboardHiddenCpuTemperatures(),
                CreateAsusChassis4FiveFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P8H77/P8Z77 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP8H77AndP8Z77Mappings()
        {
            return CreateAsusP8Z77VAndMaximusVMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Sabertooth Z77 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusSabertoothZ77Mappings()
        {
            return CreateAsusP8Z77VAndMaximusVMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Maximus VI/VII layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusMaximusViAndViiMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusFullVoltages(),
                CreateAsusT1T2MotherboardCpuTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis2" ),
                    new("NCT6795D.FAN2", "Chassis1" ),
                    new("NCT6795D.FAN3", "CPU"      ),
                    new("NCT6795D.FAN4", "Chassis2" ),
                    new("NCT6795D.FAN5", "Chassis3" ),
                    new("NCT6795D.FAN6", "Chassis4" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Z87/Z97 Deluxe layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusZ87AndZ97DeluxeMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusFullVoltages(),
                CreateAsusT1T2MotherboardCpuTemperatures(),
                CreateAsusCpuOptSixFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Z87-K layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusZ87KMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusMinimalVoltages(),
                CreateSensorMappings(new("NCT6795D.TEMP0", isHidden: true), new("NCT6795D.TEMP1", "CPU"         )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis2"),
                    new("NCT6795D.FAN2", "Chassis1"),
                    new("NCT6795D.FAN3", "CPU"     ),
                    new("NCT6795D.FAN4", "Chassis2")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS H87M/B85M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusH87MAndB85MMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusMinimalVoltages(),
                CreateSensorMappings(
                    new("NCT6795D.TEMP0", isHidden: true),
                    new("NCT6795D.TEMP1", "CPU"         ),
                    new("NCT6795D.TEMP3", isHidden: true),
                    new("NCT6795D.TEMP4", isHidden: true),
                    new("NCT6795D.TEMP5", isHidden: true)),
                CreateAsusChassis3FourFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Sabertooth/Gryphon Z87/Z97 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusSabertoothAndGryphonZ87Z97Mappings()
        {
            return CreateAsusZ87AndZ97DeluxeMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Rampage IV Black Edition layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusRampageIvBlackEditionMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusMinimalVoltages(),
                CreateAsusT1T2MotherboardCpuTemperatures(),
                CreateSensorMappings(new("NCT6795D.FAN2", "CPU OPT Fan"), new("NCT6795D.FAN6", "CPU"        )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS X79-Deluxe layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusX79DeluxeMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusMinimalVoltages(),
                CreateAsusT1T2MotherboardCpuTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "CPU OPT Fan"),
                    new("NCT6795D.FAN2", "Chassis1"   ),
                    new("NCT6795D.FAN3", "CPU"        ),
                    new("NCT6795D.FAN4", "Chassis2"   ),
                    new("NCT6795D.FAN5", "Chassis3"   ),
                    new("NCT6795D.FAN6", "Chassis4"   )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Z97-C/Z97-P layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusZ97CAndZ97PMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusMinimalVoltages(),
                CreateSensorMappings(
                    new("NCT6795D.TEMP0", isHidden: true),
                    new("NCT6795D.TEMP1", "CPU"         ),
                    new("NCT6795D.TEMP2", "Motherboard" )),
                CreateAsusChassis3FourFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Z97-K/H97M-Plus layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusZ97KAndH97MPlusMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusMinimalVoltages(),
                CreateSensorMappings(new("NCT6795D.TEMP0", "Motherboard"), new("NCT6795D.TEMP1", "CPU"        )),
                CreateAsusChassis3FourFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Rampage V Extreme/Sabertooth X99 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusRampageVExtremeAndSabertoothX99Mappings()
        {
            return CreateAsusProfileMappings(
                CreateSensorMappings(
                    new("NCT6795D.VIN0" , "VCCIN" , AsusDoubleVoltageMultiplier),
                    new("NCT6795D.VIN1" , "+5V"   , AsusFiveVoltMultiplier     ),
                    new("NCT6795D.VIN4" , "+12V"  , AsusTwelveVoltMultiplier   ),
                    new("NCT6795D.VIN11", "VCCSA"                                      ),
                    new("NCT6795D.VIN14", "Vcore" , AsusDoubleVoltageMultiplier)),
                CreateAsusT1T2MotherboardCpuTemperatures(),
                CreateAsusCpuOptSixFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Z97/H97 Pro Gamer layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusZ97AndH97ProGamerMappings()
        {
            return CreateAsusProfileMappings(
                CreateSensorMappings(
                    new("NCT6795D.VIN0" , "VCCIN", AsusDoubleVoltageMultiplier),
                    new("NCT6795D.VIN1" , "+5V"  , AsusFiveVoltMultiplier     ),
                    new("NCT6795D.VIN4" , "+12V" , AsusTwelveVoltMultiplier   ),
                    new("NCT6795D.VIN11", "VCCSA"                                     ),
                    new("NCT6795D.VIN12", "Vcore", AsusDoubleVoltageMultiplier),
                    new("NCT6795D.VIN14", "IGPU"                                      )),
                CreateSensorMappings(
                    new("NCT6795D.TEMP0", "Motherboard"  ),
                    new("NCT6795D.TEMP1", "CPU (socket)" ),
                    new("NCT6795D.TEMP2", "VRM"          ),
                    new("NCT6795D.TEMP3", "SENSOR"       ),
                    new("NCT6795D.TEMP7", "CPU"          ),
                    new("NCT6795D.TEMP8", "CPU"          )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis3"),
                    new("NCT6795D.FAN2", "Chassis1"),
                    new("NCT6795D.FAN3", "CPU"     ),
                    new("NCT6795D.FAN4", "Chassis2"),
                    new("NCT6795D.FAN6", "Chassis3")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS X99-Deluxe II/Rampage V Edition 10 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusX99DeluxeIiAndRampageVEdition10Mappings()
        {
            return CreateAsusProfileMappings(
                CreateSensorMappings(
                    new("NCT6795D.VIN0" , "VCCIN"           , AsusDoubleVoltageMultiplier),
                    new("NCT6795D.VIN1" , "+5V"             , AsusFiveVoltMultiplier     ),
                    new("NCT6795D.VIN4" , "+12V"            , AsusTwelveVoltMultiplier   ),
                    new("NCT6795D.VIN9" , "VCCIO CPU 1.05V"                                      ),
                    new("NCT6795D.VIN11", "VCCSA"                                                )),
                CreateSensorMappings(
                    new("NCT6795D.TEMP3", "PCIEX16_1 Slot" ),
                    new("NCT6795D.TEMP5", "PCIEX16_3 Slot" ),
                    new("NCT6795D.TEMP6", "Motherboard"    ),
                    new("NCT6795D.TEMP7", "CPU"            ),
                    new("NCT6795D.TEMP8", "CPU"            )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "CPU Fan OPT"),
                    new("NCT6795D.FAN2", "Chassis1"   ),
                    new("NCT6795D.FAN3", "CPU"        ),
                    new("NCT6795D.FAN4", "Chassis2"   ),
                    new("NCT6795D.FAN5", "Chassis3"   ),
                    new("NCT6795D.FAN6", "Water Pump" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P8B75-M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP8B75MMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusVin1FiveVoltages(),
                CreateAsusB75Temperatures(),
                CreateAsusB75FanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P8B75 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusP8B75Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusNct6776Voltages(),
                CreateAsusB75Temperatures(),
                CreateAsusB75FanMappings());
        }

        /// <summary>
        /// Creates ASUS NCT6776 voltages.
        /// </summary>
        /// <returns>The newly created ASUS NCT6776 voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusNct6776Voltages()
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0", "Vcore"                                      ),
                new("NCT6795D.VIN1", "+12V" , AsusTwelveVoltMultiplier),
                new("NCT6795D.VIN4", "+5V"  , AsusFiveVoltMultiplier  ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS H61M-E layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusH61MEMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusVin1FiveVoltages(),
                CreateSensorMappings(new("NCT6795D.TEMP0", "Motherboard"), new("NCT6795D.TEMP1", "CPU"        )),
                CreateAsusChassis4FiveFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS M5A87 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusM5A87Mappings()
        {
            return CreateAsusProfileMappings(
                CreateSensorMappings(
                    new("NCT6795D.VIN1", "+12V", AsusTwelveVoltMultiplier),
                    new("NCT6795D.VIN4", "+5V" , AsusFiveVoltMultiplier  )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis"),
                    new("NCT6795D.FAN2", "CPU"    ),
                    new("NCT6795D.FAN3", "Power"  )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS A55M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusA55MMappings()
        {
            return CreateAsusProfileMappings(
                CreateSensorMappings(
                    new("NCT6795D.VIN1", "+5V" , AsusFiveVoltMultiplier  ),
                    new("NCT6795D.VIN4", "+12V", AsusTwelveVoltMultiplier)),
                CreateSensorMappings(new("NCT6795D.FAN1", "Chassis"), new("NCT6795D.FAN2", "CPU"    )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair VIII layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairViiiMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusCrosshairViiiVoltages(true),
                CreateAsusCrosshairViiiTemperatures(false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"    ),
                    new("NCT6795D.FAN2", "CPU"          ),
                    new("NCT6795D.FAN3", "Chassis 2/Rad1"),
                    new("NCT6795D.FAN4", "Chassis 3"    ),
                    new("NCT6795D.FAN5", "HAMP fan"     ),
                    new("NCT6795D.FAN6", "W_PUMP+"      ),
                    new("NCT6795D.FAN7", "AIO Pump"     )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair VIII Dark/Pro WS X570 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairViiiDarkAndProWsX570Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusCrosshairViiiVoltages(false),
                CreateAsusCrosshairViiiTemperatures(false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"),
                    new("NCT6795D.FAN2", "CPU"      ),
                    new("NCT6795D.FAN3", "Chassis 2"),
                    new("NCT6795D.FAN4", "Chassis 3"),
                    new("NCT6795D.FAN5", "HAMP fan" ),
                    new("NCT6795D.FAN6", "W_PUMP+"  ),
                    new("NCT6795D.FAN7", "AIO Pump" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair VIII Extreme layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairViiiExtremeMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusCrosshairViiiVoltages(false),
                CreateAsusCrosshairViiiTemperatures(true),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"  ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis 2"  ),
                    new("NCT6795D.FAN4", "Chassis 3"  ),
                    new("NCT6795D.FAN5", "High Amp Fan"),
                    new("NCT6795D.FAN6", "W_PUMP+"    ),
                    new("NCT6795D.FAN7", "AIO Pump"   )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Prime X570-P/TUF X570 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusPrimeX570PAndTufX570Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(),
                CreateAsusModernX570Temperatures(false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "PCH"     ),
                    new("NCT6795D.FAN6", "AIO Pump"),
                    new("NCT6795D.FAN7", "CPU_OPT" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix X570 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixX570Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(),
                CreateSensorMappings(
                    new("NCT6795D.TEMP0" , "Motherboard" ),
                    new("NCT6795D.TEMP1" , isHidden: true),
                    new("NCT6795D.TEMP2" , isHidden: true),
                    new("NCT6795D.TEMP5" , isHidden: true),
                    new("NCT6795D.TEMP7" , "CPU Package" ),
                    new("NCT6795D.TEMP8" , "CPU"         ),
                    new("NCT6795D.TEMP13", "Chipset"     )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "M.2 Fan" ),
                    new("NCT6795D.FAN5", "AIO Pump"),
                    new("NCT6795D.FAN6", "W_PUMP+" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Prime X570-Pro layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusPrimeX570ProMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(),
                CreateAsusModernX570Temperatures(false),
                CreateAsusModernSixFanMappings());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS TUF B550M/Prime B550 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusTufB550MAndPrimeB550Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(AsusDoubleVoltageMultiplier),
                CreateAsusModernX570Temperatures(false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN6", "AIO Pump"),
                    new("NCT6795D.FAN7", "CPU_OPT" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix B550-XE/-E/-I layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixB550XeEIMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(AsusDoubleVoltageMultiplier),
                CreateAsusModernX570Temperatures(false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix B550/TUF B550-Plus/Prime B550-Plus layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixB550AndTufPrimeB550PlusMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(AsusDoubleVoltageMultiplier),
                CreateSensorMappings(
                    new("NCT6795D.TEMP0", "Motherboard" ),
                    new("NCT6795D.TEMP1", isHidden: true),
                    new("NCT6795D.TEMP2", isHidden: true),
                    new("NCT6795D.TEMP3", "Chipset"     ),
                    new("NCT6795D.TEMP4", "T Sensor"    ),
                    new("NCT6795D.TEMP5", isHidden: true),
                    new("NCT6795D.TEMP7", "CPU Package" ),
                    new("NCT6795D.TEMP8", "CPU"         )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN6", "AIO Pump"),
                    new("NCT6795D.FAN7", "CPU_OPT" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS ProArt B550 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusProArtB550Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusModernX570Voltages(AsusDoubleVoltageMultiplier),
                CreateAsusModernX570Temperatures(false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "Chassis4"),
                    new("NCT6795D.FAN6", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Zenith II layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusZenithIiMappings()
        {
            return CreateAsusProfileMappings(
                CreateSensorMappings(
                    new("NCT6795D.VIN0" , "Vcore"                        ),
                    new("NCT6795D.VIN1" , "+5V"      , AsusFiveVoltMultiplier       ),
                    new("NCT6795D.VIN4" , "+12V"     , AsusSevenVoltMultiplier      ),
                    new("NCT6795D.VIN5" , "Chipset"  , AsusDoubleVoltageMultiplier  ),
                    new("NCT6795D.VIN6" , "CPU SOC"                       ),
                    new("NCT6795D.VIN9" , "1.8V_RUN"                      ),
                    new("NCT6795D.VIN11", "DRAM CD"                       ),
                    new("NCT6795D.VIN12", "1.8V_ALW" , 1.8                         ),
                    new("NCT6795D.VIN13", "DRAM AB"                       ),
                    new("NCT6795D.VIN14", "1.8V PLL"                      )),
                CreateSensorMappings(
                    new("NCT6795D.TEMP0", "Motherboard" ),
                    new("NCT6795D.TEMP1", isHidden: true),
                    new("NCT6795D.TEMP7", "CPU Package" ),
                    new("NCT6795D.TEMP8", "CPU"         )),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"),
                    new("NCT6795D.FAN2", "CPU"      ),
                    new("NCT6795D.FAN3", "Chassis 2"),
                    new("NCT6795D.FAN4", "Chassis 3"),
                    new("NCT6795D.FAN5", "HAMP fan" ),
                    new("NCT6795D.FAN6", "W_PUMP+1" ),
                    new("NCT6795D.FAN7", "W_PUMP+2" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS ProArt X570 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusProArtX570Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusCrosshairViiiVoltages(false),
                CreateAsusModernX570Temperatures(true),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "Chassis4"),
                    new("NCT6795D.FAN6", "W_PUMP+" ),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair X670 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairX670Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CrosshairVoltages(),
                CreateAsusAm5CrosshairTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "Chassis4"),
                    new("NCT6795D.FAN6", "W_PUMP+" ),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair X670E Extreme layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairX670EExtremeMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CrosshairVoltages(),
                CreateAsusAm5CrosshairTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"      ),
                    new("NCT6795D.FAN2", "CPU"           ),
                    new("NCT6795D.FAN3", "Chassis2"      ),
                    new("NCT6795D.FAN4", "Radiator Fan 1"),
                    new("NCT6795D.FAN5", "Radiator Fan 2"),
                    new("NCT6795D.FAN6", "Water Pump+ 1" ),
                    new("NCT6795D.FAN7", "Water Pump+ 2" )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS ProArt/Strix X670E layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusProArtAndStrixX670EMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CrosshairVoltages(),
                CreateAsusAm5CrosshairTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "Chassis4"),
                    new("NCT6795D.FAN6", "Chassis5"),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix X670E-I/B650E-I layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixX670EIAndB650EIMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CoreVoltages(includeVmisc: true, includeStandby: true, includeSoc: true),
                CreateAsusAm5B650Temperatures(includeVrmThermistor: false, includeTSensor: true),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis" ),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN6", "Chipset" ),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS TUF/Prime X670E and Strix B650E-E layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusTufPrimeX670EAndStrixB650EEMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CoreVoltages(includeVmisc: true, includeStandby: true, includeSoc: true),
                CreateAsusAm5B650Temperatures(includeVrmThermistor: false, includeTSensor: true),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"   ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis2"   ),
                    new("NCT6795D.FAN4", "Chassis3"   ),
                    new("NCT6795D.FAN5", "Chassis4"   ),
                    new("NCT6795D.FAN6", "Water Pump+"),
                    new("NCT6795D.FAN7", "AIO Pump"   )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS B650M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusB650MMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CoreVoltages(includeVmisc: false, includeStandby: false, includeSoc: false),
                CreateAsusAm5B650Temperatures(includeVrmThermistor: false, includeTSensor: false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "CPU_OPT" ),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Prime X670-P layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusPrimeX670PMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CoreVoltages(includeVmisc: false, includeStandby: true, includeSoc: true),
                CreateAsusAm5B650Temperatures(includeVrmThermistor: true, includeTSensor: false),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "CPU_OPT" ),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix/ProArt B650 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixAndProArtB650Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusAm5CoreVoltages(includeVmisc: false, includeStandby: true, includeSoc: true),
                CreateAsusAm5B650Temperatures(includeVrmThermistor: true, includeTSensor: true),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"),
                    new("NCT6795D.FAN2", "CPU"     ),
                    new("NCT6795D.FAN3", "Chassis2"),
                    new("NCT6795D.FAN4", "Chassis3"),
                    new("NCT6795D.FAN5", "CPU_OPT" ),
                    new("NCT6795D.FAN6", "Chassis4"),
                    new("NCT6795D.FAN7", "AIO Pump")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS WRX90 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusWrx90Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusHedtVoltages("DRAM VDD", 1.0, AsusAm5RunVoltageMultiplier),
                CreateAsusHedtTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis 1"  ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis 2"  ),
                    new("NCT6795D.FAN4", "Chassis 3"  ),
                    new("NCT6795D.FAN5", "Chassis 4"  ),
                    new("NCT6795D.FAN6", "Chassis 5"  ),
                    new("NCT6795D.FAN7", "Water Pump+")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair X870 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairX870Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870LongVoltages(true),
                CreateAsusX870LongTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"   ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis2"   ),
                    new("NCT6795D.FAN4", "Chassis3/XF"),
                    new("NCT6795D.FAN5", "Chassis4"   ),
                    new("NCT6795D.FAN6", "W_PUMP+"    ),
                    new("NCT6795D.FAN7", "AIO Pump"   )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair X870E Extreme layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairX870EExtremeMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870LongVoltages(true),
                CreateAsusX870LongTemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"     ),
                    new("NCT6795D.FAN2", "CPU"          ),
                    new("NCT6795D.FAN3", "Chassis2"     ),
                    new("NCT6795D.FAN4", "Radiator Fan 1"),
                    new("NCT6795D.FAN5", "Radiator Fan 2"),
                    new("NCT6795D.FAN6", "Water Pump+ 1"),
                    new("NCT6795D.FAN7", "Water Pump+ 2")));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix/ProArt X870E layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixAndProArtX870EMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870LongVoltages(true),
                CreateAsusX870LongTemperatures(),
                CreateAsusX870Chassis5Fans());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS TUF X870 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusTufX870Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(true),
                CreateAsusX870TufB850ETemperatures(),
                CreateSensorMappings(
                    new("NCT6795D.FAN1", "Chassis1"   ),
                    new("NCT6795D.FAN2", "CPU"        ),
                    new("NCT6795D.FAN3", "Chassis2"   ),
                    new("NCT6795D.FAN4", "Chassis3"   ),
                    new("NCT6795D.FAN5", "Chassis4"   ),
                    new("NCT6795D.FAN6", "W_PUMP+"    ),
                    new("NCT6795D.FAN7", "AIO Pump"   )));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix B850-E layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixB850EMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(true),
                CreateAsusX870TufB850ETemperatures(),
                CreateAsusX870Chassis5Fans());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Prime X870 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusPrimeX870Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(true),
                CreateAsusX870PrimeTemperatures(),
                CreateAsusX870CpuOptFans());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix B850 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixB850Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(false),
                CreateAsusB850Temperatures(),
                CreateAsusX870CpuOptFans());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix X870-I layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixX870IMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(true),
                CreateAsusX870MiniTemperatures(),
                CreateAsusX870MiniFans("Chipset"));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix B850-I layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixB850IMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(true),
                CreateAsusX870MiniTemperatures(),
                CreateAsusX870MiniFans("Extra Flow Fan"));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS B850M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusB850MMappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870CompactVoltages(false),
                CreateAsusB850MTemperatures(),
                CreateAsusX870CpuOptFans());
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix X870 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        private static SuperIOSensorMapping[] CreateAsusStrixX870Mappings()
        {
            return CreateAsusProfileMappings(
                CreateAsusX870LongVoltages(false),
                CreateAsusX870LongTemperatures(),
                CreateAsusX870Chassis5Fans());
        }

        /// <summary>
        /// Creates ASUS X870 long voltages.
        /// </summary>
        /// <param name="includeChipset1">The include chipset 1 used by the operation.</param>
        /// <returns>The newly created ASUS X870 long voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870LongVoltages(bool includeChipset1)
        {
            var mappings = new List<SuperIOSensorMapping>
            {
                new("NCT6795D.VIN0", "Vcore"  , AsusAm5CoreVoltageMultiplier),
                new("NCT6795D.VIN1", "+5V"    , AsusFiveVoltMultiplier      ),
                new("NCT6795D.VIN4", "+12V"   , AsusTwelveVoltMultiplier    ),
                new("NCT6795D.VIN5", "VMISC"  , AsusAm5CoreVoltageMultiplier),
                new("NCT6795D.VIN6", "CPU SOC", AsusAm5CoreVoltageMultiplier),
                new("NCT6795D.VIN10", "Chipset0 VDD"                                           ),
            };

            if (includeChipset1)
            {
                mappings.Add(new("NCT6795D.VIN11", "Chipset1 VDD"));
            }

            mappings.AddRange(CreateSensorMappings(
                new("NCT6795D.VIN12", "CHIPSET Standby"                                       ),
                new("NCT6795D.VIN13", "CPU VDDIO / MC", AsusAm5CoreVoltageMultiplier),
                new("NCT6795D.VIN14", "1.8V PLL"      , AsusX870PllVoltageMultiplier)));

            return mappings.ToArray();
        }

        /// <summary>
        /// Creates ASUS X870 compact voltages.
        /// </summary>
        /// <param name="includeVmisc">The include vmisc used by the operation.</param>
        /// <returns>The newly created ASUS X870 compact voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870CompactVoltages(bool includeVmisc)
        {
            return CreateAsusAm5CoreVoltages(includeVmisc, includeStandby: true, includeSoc: true);
        }

        /// <summary>
        /// Creates ASUS X870 long temperatures.
        /// </summary>
        /// <returns>The newly created ASUS X870 long temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870LongTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard" ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , isHidden: true),
                new("NCT6795D.TEMP3" , isHidden: true),
                new("NCT6795D.TEMP4" , isHidden: true),
                new("NCT6795D.TEMP5" , isHidden: true),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP7" , "CPU Package" ),
                new("NCT6795D.TEMP8" , "CPU"         ),
                new("NCT6795D.TEMP11", isHidden: true),
                new("NCT6795D.TEMP12", isHidden: true),
                new("NCT6795D.TEMP13", isHidden: true),
                new("NCT6795D.TEMP14", "T_Sensor"    ));
        }

        /// <summary>
        /// Creates ASUS X870 tuf B850 E temperatures.
        /// </summary>
        /// <returns>The newly created ASUS X870 tuf B850 E temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870TufB850ETemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard" ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , isHidden: true),
                new("NCT6795D.TEMP3" , isHidden: true),
                new("NCT6795D.TEMP4" , isHidden: true),
                new("NCT6795D.TEMP5" , isHidden: true),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP7" , "CPU Package" ),
                new("NCT6795D.TEMP8" , "CPU"         ),
                new("NCT6795D.TEMP9" , isHidden: true),
                new("NCT6795D.TEMP11", isHidden: true),
                new("NCT6795D.TEMP12", isHidden: true),
                new("NCT6795D.TEMP13", isHidden: true),
                new("NCT6795D.TEMP15", "T_Sensor"    ));
        }

        /// <summary>
        /// Creates ASUS X870 prime temperatures.
        /// </summary>
        /// <returns>The newly created ASUS X870 prime temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870PrimeTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard"    ),
                new("NCT6795D.TEMP1" , isHidden: true   ),
                new("NCT6795D.TEMP2" , isHidden: true   ),
                new("NCT6795D.TEMP3" , isHidden: true   ),
                new("NCT6795D.TEMP4" , isHidden: true   ),
                new("NCT6795D.TEMP5" , isHidden: true   ),
                new("NCT6795D.TEMP6" , isHidden: true   ),
                new("NCT6795D.TEMP7" , "CPU Package"    ),
                new("NCT6795D.TEMP8" , "CPU"            ),
                new("NCT6795D.TEMP9" , "VRM Thermistor" ),
                new("NCT6795D.TEMP11", isHidden: true   ),
                new("NCT6795D.TEMP12", isHidden: true   ),
                new("NCT6795D.TEMP13", isHidden: true   ),
                new("NCT6795D.TEMP14", "T_Sensor"       ));
        }

        /// <summary>
        /// Creates ASUS B850 temperatures.
        /// </summary>
        /// <returns>The newly created ASUS B850 temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusB850Temperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard" ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , isHidden: true),
                new("NCT6795D.TEMP3" , isHidden: true),
                new("NCT6795D.TEMP4" , isHidden: true),
                new("NCT6795D.TEMP5" , isHidden: true),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP7" , "CPU Package" ),
                new("NCT6795D.TEMP8" , "CPU"         ),
                new("NCT6795D.TEMP9" , "VRM"         ),
                new("NCT6795D.TEMP11", isHidden: true),
                new("NCT6795D.TEMP12", isHidden: true),
                new("NCT6795D.TEMP13", isHidden: true),
                new("NCT6795D.TEMP14", isHidden: true),
                new("NCT6795D.TEMP15", "T_Sensor"    ));
        }

        /// <summary>
        /// Creates ASUS X870 mini temperatures.
        /// </summary>
        /// <returns>The newly created ASUS X870 mini temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870MiniTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard" ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , isHidden: true),
                new("NCT6795D.TEMP3" , isHidden: true),
                new("NCT6795D.TEMP4" , isHidden: true),
                new("NCT6795D.TEMP5" , "T_Sensor"    ),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP7" , "CPU Package" ),
                new("NCT6795D.TEMP8" , "CPU"         ),
                new("NCT6795D.TEMP9" , isHidden: true),
                new("NCT6795D.TEMP11", isHidden: true),
                new("NCT6795D.TEMP12", isHidden: true),
                new("NCT6795D.TEMP13", isHidden: true));
        }

        /// <summary>
        /// Creates ASUS B850 M temperatures.
        /// </summary>
        /// <returns>The newly created ASUS B850 M temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusB850MTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard" ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , isHidden: true),
                new("NCT6795D.TEMP3" , isHidden: true),
                new("NCT6795D.TEMP4" , isHidden: true),
                new("NCT6795D.TEMP5" , isHidden: true),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP7" , "CPU Package" ),
                new("NCT6795D.TEMP8" , "CPU"         ),
                new("NCT6795D.TEMP11", isHidden: true),
                new("NCT6795D.TEMP12", isHidden: true),
                new("NCT6795D.TEMP13", isHidden: true),
                new("NCT6795D.TEMP14", isHidden: true));
        }

        /// <summary>
        /// Creates ASUS X870 CPU opt fans.
        /// </summary>
        /// <returns>The newly created ASUS X870 CPU opt fans entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870CpuOptFans()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1"),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN3", "Chassis2"),
                new("NCT6795D.FAN4", "Chassis3"),
                new("NCT6795D.FAN5", "CPU_OPT" ),
                new("NCT6795D.FAN6", "Chassis4"),
                new("NCT6795D.FAN7", "AIO Pump"));
        }

        /// <summary>
        /// Creates ASUS X870 chassis 5 fans.
        /// </summary>
        /// <returns>The newly created ASUS X870 chassis 5 fans entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870Chassis5Fans()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1" ),
                new("NCT6795D.FAN2", "CPU"      ),
                new("NCT6795D.FAN3", "Chassis2" ),
                new("NCT6795D.FAN4", "Chassis3" ),
                new("NCT6795D.FAN5", "Chassis4" ),
                new("NCT6795D.FAN6", "Chassis 5"),
                new("NCT6795D.FAN7", "AIO Pump" ));
        }

        /// <summary>
        /// Creates ASUS X870 mini fans.
        /// </summary>
        /// <param name="fan6Name">The fan 6 name used by the operation.</param>
        /// <returns>The newly created ASUS X870 mini fans entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusX870MiniFans(string fan6Name)
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis" ),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN6", fan6Name  ),
                new("NCT6795D.FAN7", "AIO Pump"));
        }

        /// <summary>
        /// Creates ASUS HEDT voltages.
        /// </summary>
        /// <param name="vin11Name">The VIN 11 name used by the operation.</param>
        /// <param name="vin11Multiplier">The VIN 11 multiplier used by the operation.</param>
        /// <param name="vin14Multiplier">The VIN 14 multiplier used by the operation.</param>
        /// <returns>The newly created ASUS HEDT voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusHedtVoltages(
            string vin11Name,
            double vin11Multiplier,
            double vin14Multiplier)
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0" , "Vcore"        , AsusAm5CoreVoltageMultiplier ),
                new("NCT6795D.VIN1" , "+5V"          , AsusFiveVoltMultiplier       ),
                new("NCT6795D.VIN4" , "+12V"         , AsusTwelveVoltMultiplier     ),
                new("NCT6795D.VIN5" , "CPU VDDIO"    , AsusAm5CoreVoltageMultiplier ),
                new("NCT6795D.VIN6" , "CPU Core1"    , AsusAm5CoreVoltageMultiplier ),
                new("NCT6795D.VIN10", "CHIPSET1 1.0V"                                      ),
                new("NCT6795D.VIN11", vin11Name      , vin11Multiplier            ),
                new("NCT6795D.VIN13", "CPU VSOC"     , AsusAm5CoreVoltageMultiplier ),
                new("NCT6795D.VIN14", "CHIPSET1 1.8V", vin14Multiplier            ));
        }

        /// <summary>
        /// Creates ASUS HEDT temperatures.
        /// </summary>
        /// <returns>The newly created ASUS HEDT temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusHedtTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0", "Motherboard" ),
                new("NCT6795D.TEMP1", isHidden: true),
                new("NCT6795D.TEMP3", isHidden: true),
                new("NCT6795D.TEMP4", isHidden: true),
                new("NCT6795D.TEMP7", "CPU Package" ),
                new("NCT6795D.TEMP8", "CPU"         ));
        }

        /// <summary>
        /// Creates ASUS AM5 crosshair voltages.
        /// </summary>
        /// <returns>The newly created ASUS AM5 crosshair voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusAm5CrosshairVoltages()
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0" , "Vcore"          , AsusAm5CoreVoltageMultiplier    ),
                new("NCT6795D.VIN1" , "+5V"            , AsusFiveVoltMultiplier          ),
                new("NCT6795D.VIN4" , "+12V"           , AsusTwelveVoltMultiplier        ),
                new("NCT6795D.VIN5" , "VMISC"          , AsusAm5CoreVoltageMultiplier    ),
                new("NCT6795D.VIN6" , "CPU SOC"        , AsusAm5CoreVoltageMultiplier    ),
                new("NCT6795D.VIN10", "Chipset0 +1.05V"                                            ),
                new("NCT6795D.VIN11", "Chipset1 +1.05V"                                            ),
                new("NCT6795D.VIN12", "1.8V_ALW"       , AsusAm5StandbyVoltageMultiplier ),
                new("NCT6795D.VIN13", "CPU VDDIO / MC" , AsusAm5CoreVoltageMultiplier    ),
                new("NCT6795D.VIN14", "1.8V_RUN"       , AsusAm5RunVoltageMultiplier     ));
        }

        /// <summary>
        /// Creates ASUS AM5CORE voltages.
        /// </summary>
        /// <param name="includeVmisc">The include vmisc used by the operation.</param>
        /// <param name="includeStandby">The include standby used by the operation.</param>
        /// <param name="includeSoc">The include soc used by the operation.</param>
        /// <returns>The newly created ASUS AM5CORE voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusAm5CoreVoltages(bool includeVmisc, bool includeStandby, bool includeSoc)
        {
            var mappings = new List<SuperIOSensorMapping>
            {
                new("NCT6795D.VIN0" , "Vcore"          ),
                new("NCT6795D.VIN1", "+5V" , AsusModernFiveVoltMultiplier  ),
                new("NCT6795D.VIN4", "+12V", AsusModernTwelveVoltMultiplier),
                new("NCT6795D.VIN10", "CPU VDDIO / MC" ),
            };

            if (includeVmisc)
            {
                mappings.Add(new("NCT6795D.VIN11", "VMISC"));
            }

            if (includeStandby)
            {
                mappings.Add(new("NCT6795D.VIN12", "1.8V Standby", AsusAm5StandbyVoltageMultiplier));
            }

            if (includeSoc)
            {
                mappings.Add(new("NCT6795D.VIN17", "CPU SOC"));
            }

            return mappings.ToArray();
        }

        /// <summary>
        /// Creates ASUS AM5 crosshair temperatures.
        /// </summary>
        /// <returns>The newly created ASUS AM5 crosshair temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusAm5CrosshairTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0" , "Motherboard" ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , isHidden: true),
                new("NCT6795D.TEMP3" , isHidden: true),
                new("NCT6795D.TEMP4" , isHidden: true),
                new("NCT6795D.TEMP5" , isHidden: true),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP7" , "CPU Package" ),
                new("NCT6795D.TEMP8" , "CPU"         ),
                new("NCT6795D.TEMP14", "T_Sensor"    ));
        }

        /// <summary>
        /// Creates the ASUS AM5 B650 temperature mappings.
        /// </summary>
        /// <param name="includeVrmThermistor">The include VRM thermistor used by the operation.</param>
        /// <param name="includeTSensor">The include T sensor used by the operation.</param>
        /// <returns>The ASUS AM5 B650 temperature mappings.</returns>
        private static SuperIOSensorMapping[] CreateAsusAm5B650Temperatures(bool includeVrmThermistor, bool includeTSensor)
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0", "Motherboard" ),
                new("NCT6795D.TEMP1", isHidden: true),
                new("NCT6795D.TEMP2", includeVrmThermistor ? "VRM Thermistor" : string.Empty, isHidden: !includeVrmThermistor),
                new("NCT6795D.TEMP3", isHidden: true),
                new("NCT6795D.TEMP4", isHidden: true),
                new("NCT6795D.TEMP5", includeTSensor ? "T_Sensor" : string.Empty, isHidden: !includeTSensor),
                new("NCT6795D.TEMP6", isHidden: true),
                new("NCT6795D.TEMP7", "CPU Package" ),
                new("NCT6795D.TEMP8", "CPU"         ));
        }

        /// <summary>
        /// Creates ASUS crosshair viii voltages.
        /// </summary>
        /// <param name="includeVddp">The include vddp used by the operation.</param>
        /// <returns>The newly created ASUS crosshair viii voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairViiiVoltages(bool includeVddp)
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0" , "Vcore"                       ),
                new("NCT6795D.VIN1" , "+5V"      , AsusFiveVoltMultiplier       ),
                new("NCT6795D.VIN4" , "+12V"     , AsusSevenVoltMultiplier      ),
                new("NCT6795D.VIN6" , "CPU SOC"                      ),
                new("NCT6795D.VIN9" , "1.8V PLL"                     ),
                new("NCT6795D.VIN10", includeVddp ? "VDDP" : string.Empty, isHidden: !includeVddp),
                new("NCT6795D.VIN12", "1.8V_ALW" , 1.8                         ),
                new("NCT6795D.VIN13", "DRAM"                         ),
                new("NCT6795D.VIN14", "1.8V_RUN" , AsusDoubleVoltageMultiplier  ));
        }

        /// <summary>
        /// Creates ASUS crosshair viii temperatures.
        /// </summary>
        /// <param name="includeChipset">The include chipset used by the operation.</param>
        /// <returns>The newly created ASUS crosshair viii temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusCrosshairViiiTemperatures(bool includeChipset)
        {
            var mappings = new List<SuperIOSensorMapping>
            {
                new("NCT6795D.TEMP0", "Motherboard" ),
                new("NCT6795D.TEMP1", isHidden: true),
                new("NCT6795D.TEMP2", isHidden: true),
                new("NCT6795D.TEMP3", isHidden: true),
                new("NCT6795D.TEMP4", isHidden: true),
                new("NCT6795D.TEMP5", isHidden: true),
                new("NCT6795D.TEMP6", isHidden: true),
                new("NCT6795D.TEMP7", "CPU Package" ),
                new("NCT6795D.TEMP8", "CPU"         ),
            };

            if (includeChipset)
            {
                mappings.Add(new("NCT6795D.TEMP13", "Chipset"));
            }

            return mappings.ToArray();
        }

        /// <summary>
        /// Creates ASUS modern X570 voltages.
        /// </summary>
        /// <param name="vcoreMultiplier">The vcore multiplier used by the operation.</param>
        /// <returns>The newly created ASUS modern X570 voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusModernX570Voltages(double vcoreMultiplier = 1.0)
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0", "Vcore", vcoreMultiplier              ),
                new("NCT6795D.VIN1", "+5V"  , AsusModernFiveVoltMultiplier ),
                new("NCT6795D.VIN4", "+12V" , AsusModernTwelveVoltMultiplier));
        }

        /// <summary>
        /// Creates ASUS modern X570 temperatures.
        /// </summary>
        /// <param name="includeChipset">The include chipset used by the operation.</param>
        /// <returns>The newly created ASUS modern X570 temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusModernX570Temperatures(bool includeChipset)
        {
            var mappings = new List<SuperIOSensorMapping>
            {
                new("NCT6795D.TEMP0", "Motherboard" ),
                new("NCT6795D.TEMP1", isHidden: true),
                new("NCT6795D.TEMP2", isHidden: true),
                new("NCT6795D.TEMP4", isHidden: true),
                new("NCT6795D.TEMP5", isHidden: true),
                new("NCT6795D.TEMP7", "CPU Package" ),
                new("NCT6795D.TEMP8", "CPU"         ),
            };

            if (includeChipset)
            {
                mappings.Add(new("NCT6795D.TEMP13", "Chipset"));
            }

            return mappings.ToArray();
        }

        /// <summary>
        /// Creates ASUS modern six fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS modern six fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusModernSixFanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1"),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN3", "Chassis2"),
                new("NCT6795D.FAN4", "Chassis3"),
                new("NCT6795D.FAN5", "AIO Pump"),
                new("NCT6795D.FAN6", "W_PUMP+" ));
        }

        /// <summary>
        /// Creates ASUS VIN 1 five voltages.
        /// </summary>
        /// <returns>The newly created ASUS VIN 1 five voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusVin1FiveVoltages()
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0", "Vcore"                                      ),
                new("NCT6795D.VIN1", "+5V"  , AsusFiveVoltMultiplier  ),
                new("NCT6795D.VIN4", "+12V" , AsusTwelveVoltMultiplier));
        }

        /// <summary>
        /// Creates ASUS motherboard hidden CPU temperatures.
        /// </summary>
        /// <returns>The newly created ASUS motherboard hidden CPU temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusMotherboardHiddenCpuTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0", "Motherboard" ),
                new("NCT6795D.TEMP1", isHidden: true),
                new("NCT6795D.TEMP7", "CPU"         ));
        }

        /// <summary>
        /// Creates ASUS B75 temperatures.
        /// </summary>
        /// <returns>The newly created ASUS B75 temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusB75Temperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0", "Motherboard" ),
                new("NCT6795D.TEMP1", "CPU"         ),
                new("NCT6795D.TEMP2", isHidden: true),
                new("NCT6795D.TEMP3", isHidden: true),
                new("NCT6795D.TEMP4", isHidden: true));
        }

        /// <summary>
        /// Creates ASUS minimal voltages.
        /// </summary>
        /// <returns>The newly created ASUS minimal voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusMinimalVoltages()
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0", "VCCIN", AsusDoubleVoltageMultiplier),
                new("NCT6795D.VIN1", "+5V"  , AsusFiveVoltMultiplier     ),
                new("NCT6795D.VIN4", "+12V" , AsusTwelveVoltMultiplier   ));
        }

        /// <summary>
        /// Creates ASUS full voltages.
        /// </summary>
        /// <returns>The newly created ASUS full voltages entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusFullVoltages()
        {
            return CreateSensorMappings(
                new("NCT6795D.VIN0" , "VCCIN" , AsusDoubleVoltageMultiplier),
                new("NCT6795D.VIN1" , "+5V"   , AsusFiveVoltMultiplier     ),
                new("NCT6795D.VIN4" , "+12V"  , AsusTwelveVoltMultiplier   ),
                new("NCT6795D.VIN6" , "Vcore3", AsusDoubleVoltageMultiplier),
                new("NCT6795D.VIN10", "IGPU"                                       ),
                new("NCT6795D.VIN11", "VCCSA"                                      ),
                new("NCT6795D.VIN12", "Vcore1", AsusDoubleVoltageMultiplier),
                new("NCT6795D.VIN13", "Vcore2", AsusDoubleVoltageMultiplier),
                new("NCT6795D.VIN14", "Vcore0", AsusDoubleVoltageMultiplier));
        }

        /// <summary>
        /// Creates ASUS T 1 T 2 motherboard CPU temperatures.
        /// </summary>
        /// <returns>The newly created ASUS T 1 T 2 motherboard CPU temperatures entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusT1T2MotherboardCpuTemperatures()
        {
            return CreateSensorMappings(
                new("NCT6795D.TEMP0", "T1"         ),
                new("NCT6795D.TEMP1", "T2"         ),
                new("NCT6795D.TEMP6", "Motherboard"),
                new("NCT6795D.TEMP7", "CPU"        ),
                new("NCT6795D.TEMP8", "CPU"        ));
        }

        /// <summary>
        /// Creates ASUS CPU opt six fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS CPU opt six fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusCpuOptSixFanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "CPU Fan OPT"),
                new("NCT6795D.FAN2", "Chassis1"   ),
                new("NCT6795D.FAN3", "CPU"        ),
                new("NCT6795D.FAN4", "Chassis2"   ),
                new("NCT6795D.FAN5", "Chassis3"   ),
                new("NCT6795D.FAN6", "Chassis4"   ));
        }

        /// <summary>
        /// Creates ASUS chassis power five fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS chassis power five fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusChassisPowerFiveFanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1"),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN3", "Power"   ),
                new("NCT6795D.FAN4", "Chassis2"),
                new("NCT6795D.FAN5", "Chassis3"));
        }

        /// <summary>
        /// Creates ASUS CPU opt three fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS CPU opt three fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusCpuOptThreeFanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1"),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN3", "CPU OPT" ));
        }

        /// <summary>
        /// Creates ASUS chassis 4 five fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS chassis 4 five fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusChassis4FiveFanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1"),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN3", "Chassis2"),
                new("NCT6795D.FAN4", "Chassis3"),
                new("NCT6795D.FAN5", "Chassis4"));
        }

        /// <summary>
        /// Creates ASUS B75 fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS B75 fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusB75FanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis1"),
                new("NCT6795D.FAN2", "CPU"     ),
                new("NCT6795D.FAN3", "Power"   ),
                new("NCT6795D.FAN4", "Chassis2"));
        }

        /// <summary>
        /// Creates ASUS chassis 3 four fan mappings.
        /// </summary>
        /// <returns>The newly created ASUS chassis 3 four fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusChassis3FourFanMappings()
        {
            return CreateSensorMappings(
                new("NCT6795D.FAN1", "Chassis3"),
                new("NCT6795D.FAN2", "Chassis1"),
                new("NCT6795D.FAN3", "CPU"     ),
                new("NCT6795D.FAN4", "Chassis2"));
        }

        /// <summary>
        /// Creates ASUS profile mappings.
        /// </summary>
        /// <param name="groups">The groups used by the operation.</param>
        /// <returns>The newly created ASUS profile mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateAsusProfileMappings(params SuperIOSensorMapping[][] groups)
        {
            return SuperIOSensorMappingUtilities.Combine(groups);
        }

        /// <summary>
        /// Processes product is for the Nuvoton NCT67xx mappings component.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="productNames">The product names used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ProductIs(string productName, params string[] productNames)
        {
            foreach (var name in productNames)
            {
                if (string.Equals(productName, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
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

        /// <summary>
        /// Creates mappings.
        /// </summary>
        /// <param name="fanNames">The fan names used by the operation.</param>
        /// <returns>The newly created mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMappings(params string[] fanNames)
        {
            return CreateSensorMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , 12.0      ),
                new("NCT6795D.VIN2" , "AVCC"                             ),
                new("NCT6795D.VIN3" , "3VCC"                             ),
                new("NCT6795D.VIN4" , "+5V"        , 22.2 / 8.2),
                new("NCT6795D.VIN5" , "CPU System Agent"                  ),
                new("NCT6795D.VIN6" , "CPU IO"                            ),
                new("NCT6795D.VIN7" , "3VSB"                              ),
                new("NCT6795D.VIN8" , "VBAT"                              ),
                new("NCT6795D.VIN9" , "VTT"                               ),
                new("NCT6795D.VIN10", "DRAM"                              ),
                new("NCT6795D.VIN11", "PCH"                               ),
                new("NCT6795D.TEMP0", "Motherboard"                       ),
                new("NCT6795D.TEMP1", "CPU"                               ),
                new("NCT6795D.TEMP2", "PCH"                               ),
                new("NCT6795D.TEMP3", "VRM MOS"                           ),
                new("NCT6795D.TEMP4", "PCIe"                              ),
                new("NCT6795D.TEMP5", "Auxiliary"                         ),
                new("NCT6795D.FAN1" , fanNames[0]                          ),
                new("NCT6795D.FAN2" , fanNames[1]                          ),
                new("NCT6795D.FAN3" , fanNames[2]                          ),
                new("NCT6795D.FAN4" , fanNames[3]                          ),
                new("NCT6795D.FAN5" , fanNames[4]                          ),
                new("NCT6795D.FAN6" , fanNames[5]                          ),
                new("NCT6795D.FAN7" , fanNames[6]                          ),
                new("NCT6795D.FAN8" , fanNames[7]                          ),
                new("NCT6795D.FAN9" , fanNames[8]                          )
            );
        }

        #endregion
    }
}
