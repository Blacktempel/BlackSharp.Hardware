// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides shared sensor mappings for the <see cref="MsiNct6795DMappings"/> profile family.
    /// </summary>
    static class MsiNct6795DMappings
    {
        #region Fields

        /// <summary>
        /// Defines the fixed twelve volt multiplier value used by this component.
        /// </summary>
        const double TwelveVoltMultiplier       = 12.0;

        /// <summary>
        /// Defines the fixed five volt multiplier value used by this component.
        /// </summary>
        const double FiveVoltMultiplier         = 5.0;

        /// <summary>
        /// Defines the fixed double voltage multiplier value used by this component.
        /// </summary>
        const double DoubleVoltageMultiplier    = 2.0;

        /// <summary>
        /// Defines the fixed Z370 godlike vcore multiplier value used by this component.
        /// </summary>
        const double Z370GodlikeVcoreMultiplier = 1.2;

        /// <summary>
        /// Defines the fixed X299 five volt multiplier value used by this component.
        /// </summary>
        const double X299FiveVoltMultiplier     = 22.2 / 8.2;

        #endregion

        #region Public

        /// <summary>
        /// Creates full mappings.
        /// </summary>
        /// <returns>The newly created full mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateFullMappings()
        {
            return new SuperIOSensorMapping[]
            {
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , TwelveVoltMultiplier),
                new("NCT6795D.VIN2", "AVCC"),
                new("NCT6795D.VIN3", "3VCC"),
                new("NCT6795D.VIN4" , "+5V"        , X299FiveVoltMultiplier),
                new("NCT6795D.VIN5"  , "CPU System Agent"),
                new("NCT6795D.VIN6"  , "CPU IO"          ),
                new("NCT6795D.VIN7"  , "3VSB"            ),
                new("NCT6795D.VIN8"  , "VBAT"            ),
                new("NCT6795D.VIN9"  , "DRAM"            ),
                new("NCT6795D.VIN10" , "CPU PLL"         ),
                new("NCT6795D.VIN11" , "PCH"             ),
                new("NCT6795D.VIN12" , "VIN2"            ),
                new("NCT6795D.VIN13" , "VIN3"            ),
                new("NCT6795D.VIN14" , "VIN7"            ),
                new("NCT6795D.VIN15" , "VIN9"            ),
                new("NCT6795D.VIN16" , "VHIF"            ),
                new("NCT6795D.VIN17" , "VIN10"           ),
                new("NCT6795D.VIN18" , "VIN11"           ),
                new("NCT6795D.VIN19" , "VIN12"           ),
                new("NCT6795D.VIN20" , "VIN13"           ),
                new("NCT6795D.VIN21" , "VIN14"           ),
                new("NCT6795D.V0"    , "V0"              ),
                new("NCT6795D.V1"    , "V1"              ),
                new("NCT6795D.V2"    , "V2"              ),
                new("NCT6795D.TEMP0" , "Motherboard"     ),
                new("NCT6795D.TEMP1" , "CPU"             ),
                new("NCT6795D.TEMP2" , "PCH"             ),
                new("NCT6795D.TEMP3" , "VRM MOS"         ),
                new("NCT6795D.TEMP4" , "PCIe"            ),
                new("NCT6795D.TEMP5" , "Auxiliary"       ),
                new("NCT6795D.TEMP6" , isHidden: true    ),
                new("NCT6795D.TEMP7" , isHidden: true    ),
                new("NCT6795D.TEMP11", isHidden: true    ),
                new("NCT6795D.TEMP12", isHidden: true    ),
                new("NCT6795D.TEMP13", isHidden: true    ),
                new("NCT6795D.TEMP14", isHidden: true    ),
                new("NCT6795D.TEMP15", isHidden: true    ),
                new("NCT6795D.TEMP16", isHidden: true    ),
                new("NCT6795D.TEMP17", isHidden: true    ),
                new("NCT6795D.TEMP18", isHidden: true    ),
                new("NCT6795D.FAN1"  , "CPU Fan"         ),
                new("NCT6795D.FAN2"  , "Pump Fan"        ),
                new("NCT6795D.FAN3"  , "System Fan #1"   ),
                new("NCT6795D.FAN4"  , "System Fan #2"   ),
                new("NCT6795D.FAN5"  , "System Fan #3"   ),
                new("NCT6795D.FAN6"  , "System Fan #4"   ),
                new("NCT6795D.FAN7"  , "System Fan #5"   ),
                new("NCT6795D.FAN8"  , "Fan #8"          ),
                new("NCT6795D.FAN9"  , "Fan #9"          )
            };
        }

        /// <summary>
        /// Creates Intel 200 series mappings.
        /// </summary>
        /// <returns>The newly created Intel 200 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel200SeriesMappings()
        {
            return CreateMainstreamIntelMappings();
        }

        /// <summary>
        /// Creates legacy desktop mappings.
        /// </summary>
        /// <returns>The newly created legacy desktop mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateLegacyDesktopMappings()
        {
            return CreateSkylakeGamingMappings();
        }

        /// <summary>
        /// Creates X370 series mappings.
        /// </summary>
        /// <returns>The newly created X370 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateX370SeriesMappings()
        {
            return CreateAmdAm4Mappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Z170 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZ170Mappings()
        {
            return CreateSkylakeGamingMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B150/H170/X99 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB150H170AndX99Mappings()
        {
            return CreateSkylakeWorkstationMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Intel 200-series mainstream layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateIntel200MainstreamMappings()
        {
            return CreateMainstreamIntelMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B250M Pro-VH/Z270I Gaming layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB250MProVhAndZ270IGamingMappings()
        {
            return CreateMainstreamIntelMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Z270 Gaming M7/XPower layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZ270GamingM7AndXPowerMappings()
        {
            return CreateMainstreamIntelMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI X299 Raider layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateX299RaiderMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "MOS"                          ),
                new("NCT6795D.TEMP2", "PCIE 1"                       ),
                new("NCT6795D.TEMP3", "M.2 1"                        ),
                new("NCT6795D.TEMP4", "M.2 2"                        ),
                new("NCT6795D.TEMP5", "Temperature #6"               ),
                new("NCT6795D.TEMP6", "Temperature #7"               ),
                new("NCT6795D.TEMP7", "CPU"                          ),
                new("NCT6795D.VIN0" , "CPU Vcore"                    ),
                new("NCT6795D.VIN1" , "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.VIN2" , "AVCC"                         ),
                new("NCT6795D.VIN3" , "3VCC"                         ),
                new("NCT6795D.VIN4" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN5" , "CPU System Agent"             ),
                new("NCT6795D.VIN6" , "CPU IO"                       ),
                new("NCT6795D.VIN7" , "3VSB"                         ),
                new("NCT6795D.VIN8" , "VBAT"                         ),
                new("NCT6795D.VIN9" , "DRAM"                         ),
                new("NCT6795D.VIN10", "CPU PLL"                      ),
                new("NCT6795D.VIN11", "PCH"                          ),
                new("NCT6795D.VIN12", "VIN2"                         ),
                new("NCT6795D.VIN13", "VIN3"                         ),
                new("NCT6795D.FAN1" , "Pump Fan"                     ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI X299M Gaming Pro Carbon layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateX299MGamingProCarbonMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "PCH"                          ),
                new("NCT6795D.TEMP1", "System"                       ),
                new("NCT6795D.TEMP2", "PCIE 1"                       ),
                new("NCT6795D.TEMP3", "M.2 1"                        ),
                new("NCT6795D.TEMP4", "MOS"                          ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN4" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.FAN1" , "System Fan #6"                ),
                new("NCT6795D.FAN2" , "PUMPFAN"                      ),
                new("NCT6795D.FAN3" , "CPU Fan"                      ),
                new("NCT6795D.FAN4" , "System Fan #1"                ),
                new("NCT6795D.FAN5" , "System Fan #2"                ),
                new("NCT6795D.FAN6" , "System Fan #3"                ),
                new("NCT6795D.FAN7" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Z370 standard fan-order layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZ370StandardFanOrderMappings()
        {
            return CreateMsiZ370Nct6795Mappings
            ("System Fan #1", "System Fan #2", "System Fan #3", "System Fan #4");
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Z370 PC Pro/X99 fan-order layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZ370PcProAndX99FanOrderMappings()
        {
            return CreateMsiZ370Nct6795Mappings
            ("System Fan #3", "System Fan #2", "System Fan #4", "System Fan #1");
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Z370 Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZ370GodlikeMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "MOS"                          ),
                new("NCT6795D.TEMP2", "T SEN 1"                      ),
                new("NCT6795D.TEMP3", "T SEN 2"                      ),
                new("NCT6795D.TEMP4", "T SEN 3"                      ),
                new("NCT6795D.TEMP7", "CPU"                          ),
                new("NCT6795D.VIN0" , "Vcore"    , Z370GodlikeVcoreMultiplier),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN12", "PCH"                          ),
                new("NCT6795D.VIN13", "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMPFAN"                      ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Intel 300-series CPU-socket/core layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateIntel300CpuSocketAndCoreMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "MOS"                          ),
                new("NCT6795D.TEMP4", "CPU Socket"                   ),
                new("NCT6795D.TEMP8", "CPU Core"                     ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN6" , "CPU I/O"                      ),
                new("NCT6795D.VIN10", "VCCSA"                        ),
                new("NCT6795D.VIN11", "iGPU"                         ),
                new("NCT6795D.VIN12", "PCH"                          ),
                new("NCT6795D.VIN13", "DRAM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMPFAN/System 1"             ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "System Fan #5"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B450M Pro-M2 Max layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB450MProM2MaxMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "System"                       ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN12", "CPU NB"                       ),
                new("NCT6795D.VIN13", "DIMM"                         ),
                new("NCT6795D.FAN1" , "CPU 2/PUMPFAN1"               ),
                new("NCT6795D.FAN2" , "CPU 1"                        ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B350 Tomahawk layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB350TomahawkMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "System"                       ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN11", "CPU NB"                       ),
                new("NCT6795D.VIN13", "DIMM"                         ),
                new("NCT6795D.FAN1" , "CPU 2/PUMPFAN1"               ),
                new("NCT6795D.FAN2" , "CPU 1"                        ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI X399 standard layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateX399StandardMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN10", "DRAM CH_C/D", DoubleVoltageMultiplier),
                new("NCT6795D.VIN12", "VDD_SOC"                      ),
                new("NCT6795D.VIN13", "DRAM CH_A/B", DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "CPU 2/PUMPFAN1"               ),
                new("NCT6795D.FAN2" , "CPU 1"                        ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X399 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX399Mappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "VR MOS"                       ),
                new("NCT6795D.TEMP4", "PCH"                          ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN10", "DRAM CH_C/D", DoubleVoltageMultiplier),
                new("NCT6795D.VIN12", "VDD_SOC"                      ),
                new("NCT6795D.VIN13", "DRAM CH_A/B", DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMP"                         ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "System Fan #5"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B450 standard fan-order layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB450StandardFanOrderMappings()
        {
            return CreateMsiAmd400Nct6797Mappings
            ("System Fan #3", "System Fan #4");
        }

        /// <summary>
        /// Creates sensor mappings for the MSI X470 Gaming M7 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateX470GamingM7Mappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "VR MOS"                       ),
                new("NCT6795D.TEMP4", "PCH"                          ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN9" , "CPU +1.8V"                    ),
                new("NCT6795D.VIN10", "CPU VDDP"                     ),
                new("NCT6795D.VIN12", "CPU NB/SoC"                   ),
                new("NCT6795D.VIN13", "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMP"                         ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B450 Gaming Pro Carbon layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB450GamingProCarbonMappings()
        {
            return CreateMsiAmd400Nct6797Mappings
            ("System Fan #4", "System Fan #3");
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X570 Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX570GodlikeMappings()
        {
            return CreateMsiX570MegCreationMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X570 Ace/Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX570AceUnifyMappings()
        {
            return CreateMsiX570MegCreationMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Prestige X570 Creation layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreatePrestigeX570CreationMappings()
        {
            return CreateMsiX570MegCreationMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG X570 Gaming Plus layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgX570GamingPlusMappings()
        {
            return CreateMsiX570GamingPlusMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG X570 Gaming Pro Carbon layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgX570GamingProCarbonMappings()
        {
            return CreateMsiX570GamingPlusMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MAG X570S Tomahawk layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMagX570STomahawkMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "VR MOS"                       ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN10", "CPU VDDP"                     ),
                new("NCT6795D.VIN12", "CPU NB/SoC"                   ),
                new("NCT6795D.VIN13", "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMP"                         ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                )
            );
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B460M Pro-VDH layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB460MProVdhMappings()
        {
            return CreateMsiIntel400Nct6797Mappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MAG B460M Mortar layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMagB460MMortarMappings()
        {
            return CreateMsiIntel400Nct6797Mappings();
        }

        /// <summary>
        /// Creates Intel mainstream mappings.
        /// </summary>
        /// <returns>The newly created Intel mainstream mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntelMainstreamMappings()
        {
            return CreateMainstreamIntelMappings();
        }

        /// <summary>
        /// Creates B360 M pro vdh mappings.
        /// </summary>
        /// <returns>The newly created B360 M pro vdh mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateB360MProVdhMappings()
        {
            return CreateIntel300CpuSocketAndCoreMappings();
        }

        /// <summary>
        /// Creates B450 A pro mappings.
        /// </summary>
        /// <returns>The newly created B450 A pro mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateB450AProMappings()
        {
            return CreateB450StandardFanOrderMappings();
        }

        /// <summary>
        /// Creates X570 gaming plus mappings.
        /// </summary>
        /// <returns>The newly created X570 gaming plus mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateX570GamingPlusMappings()
        {
            return CreateMpgX570GamingPlusMappings();
        }

        /// <summary>
        /// Creates Z390 gaming edge ac mappings.
        /// </summary>
        /// <returns>The newly created Z390 gaming edge ac mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateZ390GamingEdgeAcMappings()
        {
            return CreateIntel300CpuSocketAndCoreMappings();
        }

        /// <summary>
        /// Creates Intel HEDT mappings.
        /// </summary>
        /// <returns>The newly created Intel HEDT mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntelHedtMappings()
        {
            return CreateX99HedtMappings();
        }

        /// <summary>
        /// Creates X399 mappings.
        /// </summary>
        /// <returns>The newly created X399 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateX399Mappings()
        {
            return CreateX399StandardMappings();
        }

        /// <summary>
        /// Creates AMD AM4 mappings.
        /// </summary>
        /// <returns>The newly created AMD AM4 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAmdAm4Mappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                    ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN2" , "AVCC"                         ),
                new("NCT6795D.VIN3" , "3VCC"                         ),
                new("NCT6795D.VIN4" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN7" , "3VSB"                         ),
                new("NCT6795D.VIN8" , "VBAT"                         ),
                new("NCT6795D.VIN9" , "CPU NB/SoC"                   ),
                new("NCT6795D.VIN10", "DRAM"                         ),
                new("NCT6795D.TEMP0", "Motherboard"                  ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "Chipset"                      ),
                new("NCT6795D.TEMP3", "VRM MOS"                      ),
                new("NCT6795D.TEMP4", "PCIe"                         ),
                new("NCT6795D.FAN1" , "CPU Fan"                      ),
                new("NCT6795D.FAN2" , "Pump Fan"                     ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "System Fan #5"                )
            );
        }

        /// <summary>
        /// Creates AMD HEDT mappings.
        /// </summary>
        /// <returns>The newly created AMD HEDT mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAmdHedtMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                    ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN4" , "+5V"      , X299FiveVoltMultiplier),
                new("NCT6795D.VIN7" , "3VSB"                         ),
                new("NCT6795D.VIN8" , "VBAT"                         ),
                new("NCT6795D.VIN9" , "CPU NB/SoC"                   ),
                new("NCT6795D.VIN10", "DRAM"                         ),
                new("NCT6795D.TEMP0", "Motherboard"                  ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "Chipset"                      ),
                new("NCT6795D.TEMP3", "VRM MOS"                      ),
                new("NCT6795D.FAN1" , "CPU Fan"                      ),
                new("NCT6795D.FAN2" , "Pump Fan"                     ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "System Fan #5"                )
            );
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates skylake gaming mappings.
        /// </summary>
        /// <returns>The newly created skylake gaming mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateSkylakeGamingMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                    ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN2" , "AVCC"                         ),
                new("NCT6795D.VIN3" , "3VCC"                         ),
                new("NCT6795D.VIN4" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN5" , "CPU System Agent"             ),
                new("NCT6795D.VIN6" , "CPU IO"                       ),
                new("NCT6795D.VIN7" , "3VSB"                         ),
                new("NCT6795D.VIN8" , "VBAT"                         ),
                new("NCT6795D.VIN9" , "DRAM"                         ),
                new("NCT6795D.TEMP0", "Motherboard"                  ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "PCH"                          ),
                new("NCT6795D.TEMP3", "VRM MOS"                      ),
                new("NCT6795D.TEMP4", "PCIe"                         ),
                new("NCT6795D.FAN1" , "CPU Fan"                      ),
                new("NCT6795D.FAN2" , "Pump Fan"                     ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "System Fan #5"                )
            );
        }

        /// <summary>
        /// Creates skylake workstation mappings.
        /// </summary>
        /// <returns>The newly created skylake workstation mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateSkylakeWorkstationMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                    ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN2" , "AVCC"                         ),
                new("NCT6795D.VIN3" , "3VCC"                         ),
                new("NCT6795D.VIN4" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN5" , "CPU System Agent"             ),
                new("NCT6795D.VIN6" , "CPU IO"                       ),
                new("NCT6795D.VIN7" , "3VSB"                         ),
                new("NCT6795D.VIN8" , "VBAT"                         ),
                new("NCT6795D.VIN9" , "DRAM"                         ),
                new("NCT6795D.TEMP0", "Motherboard"                  ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "PCH"                          ),
                new("NCT6795D.TEMP3", "PCIe"                         ),
                new("NCT6795D.FAN1" , "CPU Fan"                      ),
                new("NCT6795D.FAN2" , "System Fan #1"                ),
                new("NCT6795D.FAN3" , "System Fan #2"                ),
                new("NCT6795D.FAN4" , "System Fan #3"                ),
                new("NCT6795D.FAN5" , "Pump Fan"                     )
            );
        }

        /// <summary>
        /// Creates X99 HEDT mappings.
        /// </summary>
        /// <returns>The newly created X99 HEDT mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateX99HedtMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                    ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN2" , "AVCC"                         ),
                new("NCT6795D.VIN3" , "3VCC"                         ),
                new("NCT6795D.VIN4" , "+5V"      , X299FiveVoltMultiplier),
                new("NCT6795D.VIN5" , "CPU System Agent"             ),
                new("NCT6795D.VIN6" , "CPU IO"                       ),
                new("NCT6795D.VIN7" , "3VSB"                         ),
                new("NCT6795D.VIN8" , "VBAT"                         ),
                new("NCT6795D.VIN9" , "DRAM"                         ),
                new("NCT6795D.VIN10", "CPU PLL"                      ),
                new("NCT6795D.VIN11", "PCH"                          ),
                new("NCT6795D.TEMP0", "Motherboard"                  ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "PCH"                          ),
                new("NCT6795D.TEMP3", "VRM MOS"                      ),
                new("NCT6795D.TEMP4", "PCIe"                         ),
                new("NCT6795D.FAN1" , "CPU Fan"                      ),
                new("NCT6795D.FAN2" , "Pump Fan"                     ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "System Fan #5"                )
            );
        }

        /// <summary>
        /// Creates MSI Z370 NCT6795 mappings.
        /// </summary>
        /// <param name="fan3Name">The fan 3 name used by the operation.</param>
        /// <param name="fan4Name">The fan 4 name used by the operation.</param>
        /// <param name="fan5Name">The fan 5 name used by the operation.</param>
        /// <param name="fan6Name">The fan 6 name used by the operation.</param>
        /// <returns>The newly created MSI Z370 NCT6795 mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMsiZ370Nct6795Mappings(
            string fan3Name,
            string fan4Name,
            string fan5Name,
            string fan6Name)
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "MOS"                          ),
                new("NCT6795D.TEMP8", "CPU"                          ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN6" , "CPU I/O"                      ),
                new("NCT6795D.VIN10", "VCCSA"                        ),
                new("NCT6795D.VIN11", "iGPU"                         ),
                new("NCT6795D.VIN12", "PCH"                          ),
                new("NCT6795D.VIN13", "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMPFAN"                      ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , fan3Name                        ),
                new("NCT6795D.FAN4" , fan4Name                        ),
                new("NCT6795D.FAN5" , fan5Name                        ),
                new("NCT6795D.FAN6" , fan6Name                        )
            );
        }

        /// <summary>
        /// Creates mainstream Intel mappings.
        /// </summary>
        /// <returns>The newly created mainstream Intel mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMainstreamIntelMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.VIN0" , "Vcore"                         ),
                new("NCT6795D.VIN1" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN2" , "AVCC"                          ),
                new("NCT6795D.VIN3" , "3VCC"                          ),
                new("NCT6795D.VIN4" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN7" , "3VSB"                          ),
                new("NCT6795D.VIN8" , "VBAT"                          ),
                new("NCT6795D.VIN9" , "VTT"                           ),
                new("NCT6795D.TEMP0", "Motherboard"                   ),
                new("NCT6795D.TEMP1", "CPU"                           ),
                new("NCT6795D.TEMP2", "AUXTIN0"                       ),
                new("NCT6795D.TEMP3", "AUXTIN1"                       ),
                new("NCT6795D.TEMP4", "AUXTIN2"                       ),
                new("NCT6795D.TEMP5", "AUXTIN3"                       ),
                new("NCT6795D.FAN1" , "Pump Fan"                      ),
                new("NCT6795D.FAN2" , "CPU Fan"                       ),
                new("NCT6795D.FAN3" , "System Fan #1"                 ),
                new("NCT6795D.FAN4" , "System Fan #2"                 ),
                new("NCT6795D.FAN5" , "System Fan #3"                 ),
                new("NCT6795D.FAN6" , "System Fan #4"                 ),
                new("NCT6795D.FAN7" , "System Fan #5"                 )
            );
        }

        /// <summary>
        /// Creates MSI X570 meg creation mappings.
        /// </summary>
        /// <returns>The newly created MSI X570 meg creation mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMsiX570MegCreationMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0" , "System"                       ),
                new("NCT6795D.TEMP1" , isHidden: true),
                new("NCT6795D.TEMP2" , "VR MOS"                       ),
                new("NCT6795D.TEMP4" , "Chipset"                      ),
                new("NCT6795D.TEMP6" , isHidden: true),
                new("NCT6795D.TEMP11", "CPU"                          ),
                new("NCT6795D.VIN0"  , "Vcore"                        ),
                new("NCT6795D.VIN1"  , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4"  , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN10" , "CPU VDDP"                     ),
                new("NCT6795D.VIN12" , "CPU NB/SoC"                   ),
                new("NCT6795D.VIN13" , "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1"  , "PUMP"                         ),
                new("NCT6795D.FAN2"  , "CPU Fan"                      ),
                new("NCT6795D.FAN3"  , "System Fan #1"                ),
                new("NCT6795D.FAN4"  , "System Fan #2"                ),
                new("NCT6795D.FAN5"  , "System Fan #3"                ),
                new("NCT6795D.FAN6"  , "System Fan #4"                ),
                new("NCT6795D.FAN7"  , "Chipset Fan"                  )
            );
        }

        /// <summary>
        /// Creates MSI X570 gaming plus mappings.
        /// </summary>
        /// <returns>The newly created MSI X570 gaming plus mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMsiX570GamingPlusMappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "VR MOS"                       ),
                new("NCT6795D.TEMP4", "Chipset"                      ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN10", "CPU VDDP"                     ),
                new("NCT6795D.VIN12", "CPU NB/SoC"                   ),
                new("NCT6795D.VIN13", "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMP"                         ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "Chipset Fan"                  )
            );
        }

        /// <summary>
        /// Creates MSI Intel 400 NCT6797 mappings.
        /// </summary>
        /// <returns>The newly created MSI Intel 400 NCT6797 mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateMsiIntel400Nct6797Mappings()
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "VR MOS"                       ),
                new("NCT6795D.TEMP4", "Chipset"                      ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN10", "DIMM C/D" , DoubleVoltageMultiplier),
                new("NCT6795D.VIN12", "CPU NB/SoC"                   ),
                new("NCT6795D.VIN13", "DIMM A/B" , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMP"                         ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , "System Fan #3"                ),
                new("NCT6795D.FAN6" , "System Fan #4"                ),
                new("NCT6795D.FAN7" , "Chipset Fan"                  )
            );
        }

        /// <summary>
        /// Creates the MSI AMD 400-series NCT6797 mappings.
        /// </summary>
        /// <param name="fan5Name">The fan 5 name used by the operation.</param>
        /// <param name="fan6Name">The fan 6 name used by the operation.</param>
        /// <returns>The MSI AMD 400-series NCT6797 mappings.</returns>
        private static SuperIOSensorMapping[] CreateMsiAmd400Nct6797Mappings(string fan5Name, string fan6Name)
        {
            return CreateProfileMappings
            (
                new("NCT6795D.TEMP0", "System"                       ),
                new("NCT6795D.TEMP1", "CPU"                          ),
                new("NCT6795D.TEMP2", "VR MOS"                       ),
                new("NCT6795D.TEMP4", "PCH"                          ),
                new("NCT6795D.VIN0" , "Vcore"                        ),
                new("NCT6795D.VIN1" , "+5V"      , FiveVoltMultiplier  ),
                new("NCT6795D.VIN4" , "+12V"     , TwelveVoltMultiplier),
                new("NCT6795D.VIN9" , "CPU +1.8V"                    ),
                new("NCT6795D.VIN10", "CPU VDDP"                     ),
                new("NCT6795D.VIN12", "CPU NB/SoC"                   ),
                new("NCT6795D.VIN13", "DIMM"     , DoubleVoltageMultiplier),
                new("NCT6795D.FAN1" , "PUMP"                         ),
                new("NCT6795D.FAN2" , "CPU Fan"                      ),
                new("NCT6795D.FAN3" , "System Fan #1"                ),
                new("NCT6795D.FAN4" , "System Fan #2"                ),
                new("NCT6795D.FAN5" , fan5Name                        ),
                new("NCT6795D.FAN6" , fan6Name                        )
            );
        }

        /// <summary>
        /// Creates fan mappings.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The newly created fan mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateFanMappings(params SuperIOSensorMapping[] mappings)
        {
            return mappings;
        }

        /// <summary>
        /// Creates profile mappings.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The newly created profile mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateProfileMappings(params SuperIOSensorMapping[] mappings)
        {
            return mappings;
        }

        #endregion
    }
}
