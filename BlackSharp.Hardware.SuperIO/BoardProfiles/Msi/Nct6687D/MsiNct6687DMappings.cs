// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides shared sensor mappings for the <see cref="MsiNct6687DMappings"/> profile family.
    /// </summary>
    static class MsiNct6687DMappings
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
        /// Defines the fixed vcore sense multiplier value used by this component.
        /// </summary>
        const double VcoreSenseMultiplier       = 1.2;

        /// <summary>
        /// Defines the fixed water flow quarter multiplier value used by this component.
        /// </summary>
        const double WaterFlowQuarterMultiplier = 0.25;

        /// <summary>
        /// Stores the known generic mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] GenericMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"            ),
            new("NCT6687D.TEMP2" , "System"         ),
            new("NCT6687D.TEMP3" , "MOS"            ),
            new("NCT6687D.TEMP4" , "PCH"            ),
            new("NCT6687D.TEMP5" , "PCIe"           ),
            new("NCT6687D.TEMP6" , "M.2"            ),
            new("NCT6687D.TEMP7" , "M.2 #2"         ),
            new("NCT6687D.TEMP8" , "M.2 #3"         ),
            new("NCT6687D.TEMP9" , "Temperature #9" ),
            new("NCT6687D.TEMP10", "Temperature #10"),
            new("NCT6687D.TEMP11", "Temperature #11"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"       ),
            new("NCT6687D.VIN3" , "CPU System Agent"),
            new("NCT6687D.VIN4" , "CPU IO"          ),
            new("NCT6687D.VIN5" , "DRAM"            ),
            new("NCT6687D.VIN6" , "PCH"             ),
            new("NCT6687D.VIN7" , "VCCIN AUX"       ),
            new("NCT6687D.VIN8" , "VIN8"            ),
            new("NCT6687D.VIN9" , "VIN9"            ),
            new("NCT6687D.VIN10", "VIN10"           ),
            new("NCT6687D.VIN11", "VIN11"           ),
            new("NCT6687D.VIN12", "VIN12"           ),
            new("NCT6687D.VIN13", "VIN13"           ),
            new("NCT6687D.FAN1" , "CPU Fan"         ),
            new("NCT6687D.FAN2" , "Pump Fan"        ),
            new("NCT6687D.FAN3" , "System Fan #1"   ),
            new("NCT6687D.FAN4" , "System Fan #2"   ),
            new("NCT6687D.FAN5" , "System Fan #3"   ),
            new("NCT6687D.FAN6" , "System Fan #4"   ),
            new("NCT6687D.FAN7" , "System Fan #5"   ),
            new("NCT6687D.FAN8" , "System Fan #6"   ),
            new("NCT6687D.FAN9" , "Pump Fan #2"     ),
            new("NCT6687D.FAN10", "EZ-Connect Fan"  ),
            new("NCT6687D.FAN11", "System Fan #7"   )
        };

        /// <summary>
        /// Stores the known AMD AM4 mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] AmdAm4Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIe"      ),
            new("NCT6687D.TEMP7", "M.2"       ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU NB/SoC"   ),
            new("NCT6687D.VIN3", "DRAM"         ),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V0"  , "CPU VDDP"     ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5")
        };

        /// <summary>
        /// Stores the known AMD AM5 mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] AmdAm5Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.TEMP7", "M.2_1"     ),
            new("NCT6687D.TEMP8", "M.2_2"     ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2"  , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3"  , "CPU VDDIO" , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V0"  , "CPU VDDP"     ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the known AMD HEDT mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] AmdHedtMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIe"      ),
            new("NCT6687D.TEMP7", "M.2"       ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU NB/SoC"   ),
            new("NCT6687D.VIN3", "CPU VDDP"     ),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN5", "DRAM"         ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5")
        };

        /// <summary>
        /// Stores the known Intel 300 series mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] Intel300SeriesMappings =
        {
            new("NCT6687D.TEMP1", "CPU"   ),
            new("NCT6687D.TEMP2", "System"),
            new("NCT6687D.TEMP3", "MOS"   ),
            new("NCT6687D.TEMP4", "PCH"   ),
            new("NCT6687D.TEMP5", "PCIe"  ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU Vcore"       ),
            new("NCT6687D.VIN3", "CPU System Agent"),
            new("NCT6687D.VIN4", "CPU IO"          ),
            new("NCT6687D.VIN5", "DRAM"            ),
            new("NCT6687D.VIN8", "+3.3V"           ),
            new("NCT6687D.FAN1", "CPU Fan"         ),
            new("NCT6687D.FAN2", "Pump Fan"        ),
            new("NCT6687D.FAN3", "System Fan #1"   ),
            new("NCT6687D.FAN4", "System Fan #2"   ),
            new("NCT6687D.FAN5", "System Fan #3"   ),
            new("NCT6687D.FAN6", "System Fan #4"   )
        };

        /// <summary>
        /// Stores the known Intel 400 series mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] Intel400SeriesMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIe"      ),
            new("NCT6687D.TEMP7", "M.2"       ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU Vcore"       ),
            new("NCT6687D.VIN3", "CPU System Agent"),
            new("NCT6687D.VIN4", "CPU IO"          ),
            new("NCT6687D.VIN5", "DRAM"            ),
            new("NCT6687D.VIN8", "+3.3V"           ),
            new("NCT6687D.FAN1", "CPU Fan"         ),
            new("NCT6687D.FAN2", "Pump Fan"        ),
            new("NCT6687D.FAN3", "System Fan #1"   ),
            new("NCT6687D.FAN4", "System Fan #2"   ),
            new("NCT6687D.FAN5", "System Fan #3"   ),
            new("NCT6687D.FAN6", "System Fan #4"   ),
            new("NCT6687D.FAN7", "System Fan #5"   )
        };

        /// <summary>
        /// Stores the known Intel 500 series mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] Intel500SeriesMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.TEMP7", "M.2_1"     ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU Vcore"       ),
            new("NCT6687D.VIN3", "CPU System Agent"),
            new("NCT6687D.VIN4", "CPU IO"          ),
            new("NCT6687D.VIN5", "DRAM"            ),
            new("NCT6687D.VIN8", "+3.3V"           ),
            new("NCT6687D.FAN1", "CPU Fan"         ),
            new("NCT6687D.FAN2", "Pump Fan"        ),
            new("NCT6687D.FAN3", "System Fan #1"   ),
            new("NCT6687D.FAN4", "System Fan #2"   ),
            new("NCT6687D.FAN5", "System Fan #3"   ),
            new("NCT6687D.FAN6", "System Fan #4"   ),
            new("NCT6687D.FAN7", "System Fan #5"   )
        };

        /// <summary>
        /// Stores the known Intel HEDT mappings entries used by this component.
        /// </summary>
        static readonly SuperIOSensorMapping[] IntelHedtMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.TEMP7", "M.2_1"     ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU Vcore"       ),
            new("NCT6687D.VIN3", "CPU System Agent"),
            new("NCT6687D.VIN4", "CPU IO"          ),
            new("NCT6687D.VIN5", "DRAM"            ),
            new("NCT6687D.VIN6", "CPU PLL"         ),
            new("NCT6687D.VIN7", "VCCIN AUX"       ),
            new("NCT6687D.VIN8", "+3.3V"           ),
            new("NCT6687D.FAN1", "CPU Fan"         ),
            new("NCT6687D.FAN2", "Pump Fan"        ),
            new("NCT6687D.FAN3", "System Fan #1"   ),
            new("NCT6687D.FAN4", "System Fan #2"   ),
            new("NCT6687D.FAN5", "System Fan #3"   ),
            new("NCT6687D.FAN6", "System Fan #4"   ),
            new("NCT6687D.FAN7", "System Fan #5"   )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z490 Godlike layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ490GodlikeMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "PCIE_2"    ),
            new("NCT6687D.TEMP10", "M.2_1"     ),
            new("NCT6687D.VIN0", "+12V" , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V"  , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore", VcoreSenseMultiplier),
            new("NCT6687D.VIN4" , "DRAM"         ),
            new("NCT6687D.VIN8" , "+3.3V"        ),
            new("NCT6687D.V0"   , "VCCIO"        ),
            new("NCT6687D.V1"   , "CPU_IO 2"     ),
            new("NCT6687D.V2"   , "VCCSA"        ),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMPFAN"      ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN8" , "System Fan #6"),
            new("NCT6687D.FAN9" , "System Fan #7"),
            new("NCT6687D.FAN10", "MOS"          )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z490 Ace/Unify layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ490AceUnifyMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.TEMP7", "M.2_1"     ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore"        ),
            new("NCT6687D.VIN4", "DRAM"         ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
            new("NCT6687D.FAN9", "MOS"          )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI CPU VCCIO/VCCSA voltage and CPU-socket temperature layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] CpuVccioAndVccsaMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore"        ),
            new("NCT6687D.VIN4", "DRAM"         ),
            new("NCT6687D.VIN5", "CPU VCCIO"    ),
            new("NCT6687D.VIN6", "CPU VCCSA"    ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V2"  , "CPU_IO 2"     ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z490I Unify layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ490IUnifyMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore"        ),
            new("NCT6687D.VIN4", "DRAM"         ),
            new("NCT6687D.VIN5", "CPU VCCIO"    ),
            new("NCT6687D.VIN6", "CPU VCCSA"    ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "MOS"          )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z590 Godlike layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ590GodlikeMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "PCIE_2"    ),
            new("NCT6687D.TEMP10", "M.2"       ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "Vcore"        ),
            new("NCT6687D.VIN4" , "DRAM"         ),
            new("NCT6687D.VIN8" , "+3.3V"        ),
            new("NCT6687D.V0"   , "VCCIO"        ),
            new("NCT6687D.V1"   , "VCCIO2"       ),
            new("NCT6687D.V2"   , "VCCSA"        ),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMPFAN"      ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN8" , "System Fan #6"),
            new("NCT6687D.FAN9" , "System Fan #7"),
            new("NCT6687D.FAN10", "MOS"          )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z590 Ace/B550M Pro-VDH WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ590AceAndB550MProVdhWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0" , "+12V"      , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "VCCIO2"       ),
            new("NCT6687D.VIN2", "Vcore"        ),
            new("NCT6687D.VIN4", "DRAM"         ),
            new("NCT6687D.VIN5", "VCCIO"        ),
            new("NCT6687D.VIN6", "VCCSA"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z590I Unify layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ590IUnifyMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0" , "+12V"      , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "VCCIO2"       ),
            new("NCT6687D.VIN2", "Vcore"        ),
            new("NCT6687D.VIN4", "DRAM"         ),
            new("NCT6687D.VIN5", "VCCIO"        ),
            new("NCT6687D.VIN6", "VCCSA"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "MOS"          )
        };

        /// <summary>
        /// Stores the sensor mappings with VCCIO2 and +5V on the V2 channel.
        /// </summary>
        static readonly SuperIOSensorMapping[] Vccio2AndFiveVoltOnV2Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0"  , "+12V"      , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "VCCIO2"),
            new("NCT6687D.VIN2", "Vcore" ),
            new("NCT6687D.VIN4", "DRAM"  ),
            new("NCT6687D.VIN5", "VCCIO" ),
            new("NCT6687D.VIN6", "VCCSA" ),
            new("NCT6687D.VIN8", "+3.3V" ),
            new("NCT6687D.V2"    , "+5V"       , FiveVoltMultiplier  ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro H510M-B layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProH510MBMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore"        ),
            new("NCT6687D.VIN4", "DRAM"         ),
            new("NCT6687D.VIN6", "VCCSA"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI CPU AUX and six system-fan layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] CpuAuxAndSixSystemFansMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2"  , "Vcore"                        ),
            new("NCT6687D.VIN6"  , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMP1"        ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z690 Godlike layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ690GodlikeMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "M.2_1"     ),
            new("NCT6687D.TEMP10", "PCIE_2"    ),
            new("NCT6687D.TEMP11", "M.2_3"     ),
            new("NCT6687D.VIN0", "+12V" , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V"  , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore", VcoreSenseMultiplier),
            new("NCT6687D.VIN8", "+3.3V"   ),
            new("NCT6687D.V0"  , "CPU SA"  ),
            new("NCT6687D.V1"  , "CPU VDDQ"),
            new("NCT6687D.V2"    , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMP1"        ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN8" , "System Fan #6"),
            new("NCT6687D.FAN9" , "System Fan #7"),
            new("NCT6687D.FLOW1", "Water Flow"   )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z690 Ace layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ690AceMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "M.2"       ),
            new("NCT6687D.TEMP10", "PCIE_2"    ),
            new("NCT6687D.VIN0", "+12V" , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V"  , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore", VcoreSenseMultiplier),
            new("NCT6687D.VIN8", "+3.3V"   ),
            new("NCT6687D.V0"  , "CPU SA"  ),
            new("NCT6687D.V1"  , "CPU VDDQ"),
            new("NCT6687D.V2"    , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMP1"        ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN8" , "System Fan #6"),
            new("NCT6687D.FLOW1", "Water Flow"   ),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z690 Unify layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ690UnifyMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "M.2"       ),
            new("NCT6687D.TEMP10", "PCIE_2"    ),
            new("NCT6687D.VIN0", "+12V" , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V"  , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore", VcoreSenseMultiplier),
            new("NCT6687D.VIN8", "+3.3V"   ),
            new("NCT6687D.V0"  , "CPU SA"  ),
            new("NCT6687D.V1"  , "CPU VDDQ"),
            new("NCT6687D.V2"    , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMP1"        ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
            new("NCT6687D.FLOW1" , "Water Flow" , WaterFlowQuarterMultiplier),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z690I Unify layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ690IUnifyMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V" , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V"  , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore", VcoreSenseMultiplier),
            new("NCT6687D.VIN5", "CPU SA"),
            new("NCT6687D.VIN6", "CPU AUX", DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMP1"        ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro B660M-A layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProB660MAMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore" ),
            new("NCT6687D.VIN5", "CPU SA"),
            new("NCT6687D.VIN6", "CPU AUX", DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMP1"        ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro H610M layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProH610MMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore" ),
            new("NCT6687D.VIN5", "CPU SA"),
            new("NCT6687D.VIN6" , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN5", "CPU Fan"      ),
            new("NCT6687D.FAN7", "System Fan #1")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Intel 600-series DDR4 layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Intel600Ddr4Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN5", "CPU Fan"      ),
            new("NCT6687D.FAN7", "System Fan #1")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro H610/B660M layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProH610AndB660MMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore" ),
            new("NCT6687D.VIN5", "CPU SA"),
            new("NCT6687D.VIN6" , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN3", "System Fan #1")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z790 Godlike layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ790GodlikeMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "PCIE_2"    ),
            new("NCT6687D.TEMP10", "M.2_1"     ),
            new("NCT6687D.TEMP11", "M.2_4"     ),
            new("NCT6687D.VIN0", "+12V" , TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V"  , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "Vcore", VcoreSenseMultiplier),
            new("NCT6687D.VIN3"  , "VIN3"                         ),
            new("NCT6687D.VIN4"  , "VDD2"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN5" , "VIN5"    ),
            new("NCT6687D.VIN6" , "VIN6"    ),
            new("NCT6687D.VIN7" , "VIN7"    ),
            new("NCT6687D.VIN8" , "+3.3V"   ),
            new("NCT6687D.VIN11", "3VSB"    ),
            new("NCT6687D.VIN12", "AVSB"    ),
            new("NCT6687D.VIN9" , "VTT"     ),
            new("NCT6687D.VIN13", "VBAT"    ),
            new("NCT6687D.VIN10", "VREF"    ),
            new("NCT6687D.V0"   , "CPU SA"  ),
            new("NCT6687D.V1"   , "CPU VDDQ"),
            new("NCT6687D.V2"    , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.FAN1" , "CPU"     ),
            new("NCT6687D.FAN2" , "PUMP1"   ),
            new("NCT6687D.FAN3" , "System 1"),
            new("NCT6687D.FAN4" , "System 2"),
            new("NCT6687D.FAN5" , "System 3"),
            new("NCT6687D.FAN6" , "System 4"),
            new("NCT6687D.FAN7" , "System 5"),
            new("NCT6687D.FAN8" , "System 6"),
            new("NCT6687D.FAN9" , "PUMP2"   ),
            new("NCT6687D.FAN10", "JAF1"    ),
            new(MsiMegZ790Godlike.SystemFan7SensorID, "System 7"),
            new("NCT6687D.FLOW1" , "Water Flow" , WaterFlowQuarterMultiplier)
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z790 Ace layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ790AceMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "PCIE_2"    ),
            new("NCT6687D.TEMP10", "M.2_1"     ),
            new("NCT6687D.VIN0", "+12V"     , TwelveVoltMultiplier   ),
            new("NCT6687D.VIN1", "+5V"      , FiveVoltMultiplier     ),
            new("NCT6687D.VIN2", "CPU Vcore", VcoreSenseMultiplier   ),
            new("NCT6687D.VIN4", "VDD2"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"   ),
            new("NCT6687D.V0"  , "CPU SA"  ),
            new("NCT6687D.V1"  , "CPU VDDQ"),
            new("NCT6687D.V2"    , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMP1"        ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN9" , "PUMP2"        ),
            new("NCT6687D.FAN10", "JAF1"         ),
            new("NCT6687D.FLOW1" , "Water Flow" , WaterFlowQuarterMultiplier)
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG Z790 Carbon WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgZ790CarbonWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN4", "VDD2"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN6", "CPU AUX", DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V0"  , "CPU SA"       ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMP1"        ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FLOW1", "Water Flow" , WaterFlowQuarterMultiplier)
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG Z790I Edge WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgZ790IEdgeWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V"     , TwelveVoltMultiplier   ),
            new("NCT6687D.VIN1", "+5V"      , FiveVoltMultiplier     ),
            new("NCT6687D.VIN2", "CPU Vcore", VcoreSenseMultiplier   ),
            new("NCT6687D.VIN4", "VDD2"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN5" , "CPU SA"                       ),
            new("NCT6687D.VIN6" , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMP1"        ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "MOS"          )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG Z890I Edge Ti WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgZ890IEdgeTiWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "T_SEN_1"   ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN4" , "VDD2"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8" , "+3.3V"        ),
            new("NCT6687D.V0"   , "CPU IO"       ),
            new("NCT6687D.V1"   , "VCC SA"       ),
            new("NCT6687D.V2"   , "VNNAON"       ),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMP1"        ),
            new("NCT6687D.FAN3" , "MOS"          ),
            new("NCT6687D.FAN4" , "EZ Conn"      ),
            new("NCT6687D.FAN10", "System Fan #7")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG Z890 Edge Ti WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgZ890EdgeTiWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "T_SEN_1"   ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN4" , "VDD2"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8" , "+3.3V"        ),
            new("NCT6687D.V0"   , "CPU IO"       ),
            new("NCT6687D.V1"   , "VCC SA"       ),
            new("NCT6687D.V2"   , "VNNAON"       ),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMP1"        ),
            new("NCT6687D.FAN4" , "EZ Conn"      ),
            new("NCT6687D.FAN11", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Intel 700-series mainstream layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Intel700MainstreamMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU Vcore"),
            new("NCT6687D.VIN5", "CPU SA"   ),
            new("NCT6687D.VIN6" , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8" , "+3.3V"        ),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMP1"        ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN8" , "System Fan #6"),
            new("NCT6687D.FAN10", "JAF1"         )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG Z890 layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegZ890Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "T_SEN_1"   ),
            new("NCT6687D.TEMP7", "T_SEN_2"   ),
            new("NCT6687D.VIN0", "+12V"     , TwelveVoltMultiplier   ),
            new("NCT6687D.VIN1", "+5V"      , FiveVoltMultiplier     ),
            new("NCT6687D.VIN2", "CPU Vcore", VcoreSenseMultiplier   ),
            new("NCT6687D.VIN4", "VDD2"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "CPU IO"        ),
            new("NCT6687D.V1"   , "VCC SA"        ),
            new("NCT6687D.V2"   , "VNNAON"        ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Z890/B860 mainstream layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Z890AndB860MainstreamMappings =
        {
            new("NCT6687D.TEMP1" , "CPU"       ),
            new("NCT6687D.TEMP2" , "System"    ),
            new("NCT6687D.TEMP3" , "MOS"       ),
            new("NCT6687D.TEMP4" , "PCH"       ),
            new("NCT6687D.TEMP5" , "CPU Socket"),
            new("NCT6687D.TEMP6" , "T_SEN_1"   ),
            new("NCT6687D.TEMP7" , "T_SEN_2"   ),
            new("NCT6687D.TEMP8" , "PCIE_1"    ),
            new("NCT6687D.TEMP9" , "M.2"       ),
            new("NCT6687D.TEMP10", "PCIE_2"    ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN3" , "CPU AUX"   , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "+3.3V"   ),
            new("NCT6687D.VIN5", "CPU SA"  ),
            new("NCT6687D.VIN6", "CPU VDDQ"),
            new("NCT6687D.VIN7", "VDD2"   , DoubleVoltageMultiplier),
            new("NCT6687D.V0"  , "CPU AUX", DoubleVoltageMultiplier),
            new("NCT6687D.V1"   , "VDD Misc"      ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro Z890-S layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProZ890SMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN4" , "VDD2"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN5", "VCC SA"        ),
            new("NCT6687D.VIN8", "+3.3V"         ),
            new("NCT6687D.V0"  , "CPU IO"        ),
            new("NCT6687D.V1"  , "VCC SA"        ),
            new("NCT6687D.V2"  , "VNNAON"        ),
            new("NCT6687D.FAN1", "CPU Fan"       ),
            new("NCT6687D.FAN2", "Pump Fan #1"   ),
            new("NCT6687D.FAN3", "Chipset Fan"   ),
            new("NCT6687D.FAN4", "EZ-Connect Fan")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro B860M-B/H810M-C EX layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProB860MBAndH810MCExMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN4" , "VDD2"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN5", "VCC SA"       ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V0"  , "CPU IO"       ),
            new("NCT6687D.V1"  , "VCC SA"       ),
            new("NCT6687D.V2"  , "VNNAON"       ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "System Fan #1"),
            new("NCT6687D.FAN3", "System Fan #2")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro B860/B850-P layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProB860AndB850PMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "PCH"       ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU Vcore"                    ),
            new("NCT6687D.VIN4" , "VDD2"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN5" , "VCC SA"        ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "CPU IO"        ),
            new("NCT6687D.V1"   , "VCC SA"        ),
            new("NCT6687D.V2"   , "VNNAON"        ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI A320M-A Pro Max layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] A320MAProMaxMappings =
        {
            new("NCT6687D.TEMP1", "CPU"   ),
            new("NCT6687D.TEMP2", "System"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2", "CPU NB/SoC"   ),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN3", "System Fan #1")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MAG B550M Mortar layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MagB550MMortarMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI B550 Tomahawk and related board layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] B550TomahawkAndRelatedBoardsMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "DRAM"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI B550-A Pro layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] B550AProMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MAG B550M Bazooka layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MagB550MBazookaMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "Chipset"      ),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI A520M layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] A520MMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.TEMP6", "PCIE_1"    ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "DRAM"      , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN3", "System Fan #1")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG X570S Ace Max layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegX570SAceMaxMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN5", "CPU VDDP"     ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG X570S Unify-X Max layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegX570SUnifyXMaxMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN5", "Chipset SoC"  ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG X570S Edge Max WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgX570SEdgeMaxWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN5", "Chipset SoC"  ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MS-7D55 layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Ms7D55Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN5", "CPU VDDP"     ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG X570S Carbon Max WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgX570SCarbonMaxWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"       ),
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "MOS"       ),
            new("NCT6687D.TEMP4", "Chipset"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "DRAM"     , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN5", "CPU VDDP"     ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.VIN9", "CPU +1.8V"    ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG/Carbon X670E layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegAndCarbonX670EMappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.TEMP6", "Chipset B"),
            new("NCT6687D.TEMP7", "T_SEN1"   ),
            new("NCT6687D.TEMP8", "T_SEN2"   ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                    ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V0"  , "3VSB"         ),
            new("NCT6687D.V1"  , "AVSB"         ),
            new("NCT6687D.V2"  , "VTT"          ),
            new("NCT6687D.V3"  , "VBAT"         ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN1"     ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6"),
            new("NCT6687D.FAN9", "PUMPFAN2"     ),
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI Pro/Tomahawk X670 layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] ProAndTomahawkX670Mappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.TEMP6", "Chipset B"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.V0"  , "3VSB"         ),
            new("NCT6687D.V1"  , "AVSB"         ),
            new("NCT6687D.V2"  , "VTT"          ),
            new("NCT6687D.V3"  , "VBAT"         ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3"),
            new("NCT6687D.FAN6", "System Fan #4"),
            new("NCT6687D.FAN7", "System Fan #5"),
            new("NCT6687D.FAN8", "System Fan #6")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MAG B650 Tomahawk WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MagB650TomahawkWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"         ),
            new("NCT6687D.TEMP2", "System"      ),
            new("NCT6687D.TEMP3", "MOS"         ),
            new("NCT6687D.TEMP4", "Chipset"     ),
            new("NCT6687D.TEMP5", "VR"          ),
            new("NCT6687D.TEMP6", isHidden: true),
            new("NCT6687D.TEMP7", isHidden: true),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2"  , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3"  , "CPU VDDIO" , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"        ),
            new("NCT6687D.VIN5" , isHidden: true ),
            new("NCT6687D.VIN6" , isHidden: true ),
            new("NCT6687D.VIN7" , isHidden: true ),
            new("NCT6687D.VIN8" , "+3.3V"        ),
            new("NCT6687D.VIN9" , "VTT"          ),
            new("NCT6687D.VIN10", isHidden: true ),
            new("NCT6687D.VIN11", "3VSB"         ),
            new("NCT6687D.VIN12", "AVSB"         ),
            new("NCT6687D.VIN13", "VBAT"         ),
            new("NCT6687D.V0"   , isHidden: true ),
            new("NCT6687D.V1"   , isHidden: true ),
            new("NCT6687D.V2"   , isHidden: true ),
            new("NCT6687D.V3"   , isHidden: true ),
            new("NCT6687D.V4"   , isHidden: true ),
            new("NCT6687D.V5"   , isHidden: true ),
            new("NCT6687D.FAN1" , "CPU Fan"      ),
            new("NCT6687D.FAN2" , "PUMPFAN"      ),
            new("NCT6687D.FAN3" , "System Fan #1"),
            new("NCT6687D.FAN4" , "System Fan #2"),
            new("NCT6687D.FAN5" , "System Fan #3"),
            new("NCT6687D.FAN6" , "System Fan #4"),
            new("NCT6687D.FAN7" , "System Fan #5"),
            new("NCT6687D.FAN8" , "System Fan #6"),
            new("NCT6687D.FAN9" , isHidden: true ),
            new("NCT6687D.FAN10", isHidden: true ),
            new("NCT6687D.FAN11", isHidden: true ),
            new("NCT6687D.FAN12", isHidden: true ),
            new("NCT6687D.FAN13", isHidden: true ),
            new("NCT6687D.FAN14", isHidden: true ),
            new("NCT6687D.FAN15", isHidden: true ),
            new("NCT6687D.FAN16", isHidden: true ),
            new("NCT6687D.FLOW1", isHidden: true )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI dual-chipset temperature and chipset-fan layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] DualChipsetTemperatureAndChipsetFanMappings =
        {
            new("NCT6687D.TEMP1", "CPU"    ),
            new("NCT6687D.TEMP2", "System" ),
            new("NCT6687D.TEMP3", "MOS"    ),
            new("NCT6687D.TEMP4", "Chipset"),
            new("NCT6687D.TEMP6", "Chipset"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2"  , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3"  , "CPU VDDIO" , DoubleVoltageMultiplier),
            new("NCT6687D.VIN4", "Vcore"        ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN2", "PUMPFAN"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "Chipset Fan"  )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI AM5 mainstream layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Am5MainstreamMappings =
        {
            new("NCT6687D.TEMP1", "CPU"    ),
            new("NCT6687D.TEMP2", "System" ),
            new("NCT6687D.TEMP3", "MOS"    ),
            new("NCT6687D.TEMP5", "Chipset"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"                        ),
            new("NCT6687D.VIN5" , "CPU +1.8V", DoubleVoltageMultiplier),
            new("NCT6687D.VIN6", "VDD MISC"     ),
            new("NCT6687D.VIN8", "+3.3V"        ),
            new("NCT6687D.FAN1", "CPU Fan"      ),
            new("NCT6687D.FAN3", "System Fan #1"),
            new("NCT6687D.FAN4", "System Fan #2"),
            new("NCT6687D.FAN5", "System Fan #3")
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI AM5 chipset/EZ-Connect fan layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Am5ChipsetAndEzConnectFansMappings =
        {
            new("NCT6687D.TEMP1", "CPU"    ),
            new("NCT6687D.TEMP2", "System" ),
            new("NCT6687D.TEMP3", "MOS"    ),
            new("NCT6687D.TEMP5", "Chipset"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"                        ),
            new("NCT6687D.VIN5" , "CPU +1.8V", DoubleVoltageMultiplier),
            new("NCT6687D.VIN6" , "VDD MISC"      ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" )
        };

        /// <summary>
        /// Stores the CPU-socket temperature and voltage sensor mappings.
        /// </summary>
        static readonly SuperIOSensorMapping[] CpuSocketTemperaturesAndVoltagesMappings =
        {
            new("NCT6687D.TEMP2", "System"    ),
            new("NCT6687D.TEMP3", "CPU MOS"   ),
            new("NCT6687D.TEMP5", "CPU Socket"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN3", "DRAM"     ),
            new("NCT6687D.VIN4", "Vcore"    ),
            new("NCT6687D.VIN5", "CPU +1.8V"),
            new("NCT6687D.VIN6", "SoC"      ),
            new("NCT6687D.VIN8", "+3.3V"    )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG X870E Godlike layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegX870EGodlikeMappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.TEMP6", "Chipset B"),
            new("NCT6687D.TEMP7", "T_SEN1"   ),
            new("NCT6687D.TEMP8", "T_SEN2"   ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"         ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "3VSB"          ),
            new("NCT6687D.V1"   , "AVSB"          ),
            new("NCT6687D.V2"   , "VTT"           ),
            new("NCT6687D.V3"   , "VBAT"          ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN10", "System Fan #7" ),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MPG X870E Carbon WiFi layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MpgX870ECarbonWifiMappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.TEMP6", "Chipset B"),
            new("NCT6687D.TEMP7", "T_SEN1"   ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"         ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "3VSB"          ),
            new("NCT6687D.V1"   , "AVSB"          ),
            new("NCT6687D.V2"   , "VTT"           ),
            new("NCT6687D.V3"   , "VBAT"          ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN10", "System Fan #7" ),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI dual-chipset and extended system-fan layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] DualChipsetAndExtendedSystemFansMappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.TEMP5", "Chipset B"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"         ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "3VSB"          ),
            new("NCT6687D.V1"   , "AVSB"          ),
            new("NCT6687D.V2"   , "VTT"           ),
            new("NCT6687D.V3"   , "VBAT"          ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN10", "System Fan #7" ),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI MEG X870E Ace/Unify layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] MegX870EAceAndUnifyMappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.TEMP5", "T_SEN2"   ),
            new("NCT6687D.TEMP6", "Chipset B"),
            new("NCT6687D.TEMP7", "T_SEN1"   ),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"         ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "3VSB"          ),
            new("NCT6687D.V1"   , "AVSB"          ),
            new("NCT6687D.V2"   , "VTT"           ),
            new("NCT6687D.V3"   , "VBAT"          ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN10", "System Fan #7" ),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        /// <summary>
        /// Stores the sensor mappings for the MSI AMD 800-series mainstream layout.
        /// </summary>
        static readonly SuperIOSensorMapping[] Amd800MainstreamMappings =
        {
            new("NCT6687D.TEMP1", "CPU"      ),
            new("NCT6687D.TEMP2", "System"   ),
            new("NCT6687D.TEMP3", "MOS"      ),
            new("NCT6687D.TEMP4", "Chipset A"),
            new("NCT6687D.VIN0", "+12V", TwelveVoltMultiplier),
            new("NCT6687D.VIN1", "+5V" , FiveVoltMultiplier  ),
            new("NCT6687D.VIN2" , "CPU NB/SoC"                   ),
            new("NCT6687D.VIN3" , "CPU VDDIO", DoubleVoltageMultiplier),
            new("NCT6687D.VIN4" , "Vcore"         ),
            new("NCT6687D.VIN8" , "+3.3V"         ),
            new("NCT6687D.V0"   , "3VSB"          ),
            new("NCT6687D.V1"   , "AVSB"          ),
            new("NCT6687D.V2"   , "VTT"           ),
            new("NCT6687D.V3"   , "VBAT"          ),
            new("NCT6687D.FAN1" , "CPU Fan"       ),
            new("NCT6687D.FAN2" , "Pump Fan #1"   ),
            new("NCT6687D.FAN3" , "Chipset Fan"   ),
            new("NCT6687D.FAN4" , "EZ-Connect Fan"),
            new("NCT6687D.FAN10", "Chipset Fan"   ),
            new("NCT6687D.FAN11", "System Fan #1" ),
            new("NCT6687D.FAN12", "System Fan #2" ),
            new("NCT6687D.FAN13", "System Fan #3" ),
            new("NCT6687D.FAN14", "System Fan #4" ),
            new("NCT6687D.FAN15", "System Fan #5" ),
            new("NCT6687D.FAN16", "System Fan #6" )
        };

        #endregion

        #region Public

        /// <summary>
        /// Creates generic mappings.
        /// </summary>
        /// <returns>The newly created generic mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGenericMappings()
        {
            return (SuperIOSensorMapping[])GenericMappings.Clone();
        }

        /// <summary>
        /// Creates AMD AM4 mappings.
        /// </summary>
        /// <returns>The newly created AMD AM4 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAmdAm4Mappings()
        {
            return CreateProfileMappings(AmdAm4Mappings);
        }

        /// <summary>
        /// Creates AMD AM5 mappings.
        /// </summary>
        /// <returns>The newly created AMD AM5 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAmdAm5Mappings()
        {
            return CreateProfileMappings(AmdAm5Mappings);
        }

        /// <summary>
        /// Creates AMD HEDT mappings.
        /// </summary>
        /// <returns>The newly created AMD HEDT mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAmdHedtMappings()
        {
            return CreateProfileMappings(AmdHedtMappings);
        }

        /// <summary>
        /// Creates Intel 300 series mappings.
        /// </summary>
        /// <returns>The newly created Intel 300 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel300SeriesMappings()
        {
            return CreateProfileMappings(Intel300SeriesMappings);
        }

        /// <summary>
        /// Creates Intel 400 series mappings.
        /// </summary>
        /// <returns>The newly created Intel 400 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel400SeriesMappings()
        {
            return CreateProfileMappings(Intel400SeriesMappings);
        }

        /// <summary>
        /// Creates Intel 500 series mappings.
        /// </summary>
        /// <returns>The newly created Intel 500 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel500SeriesMappings()
        {
            return CreateProfileMappings(Intel500SeriesMappings);
        }

        /// <summary>
        /// Creates Intel HEDT mappings.
        /// </summary>
        /// <returns>The newly created Intel HEDT mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntelHedtMappings()
        {
            return CreateProfileMappings(IntelHedtMappings);
        }

        /// <summary>
        /// Creates Intel 600 series DDR4 mappings.
        /// </summary>
        /// <returns>The newly created Intel 600 series DDR4 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel600SeriesDdr4Mappings()
        {
            return CreateIntel600Ddr4Mappings();
        }

        /// <summary>
        /// Creates Intel 600 series DDR5 mappings.
        /// </summary>
        /// <returns>The newly created Intel 600 series DDR5 mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel600SeriesDdr5Mappings()
        {
            return CreateMegZ690IUnifyMappings();
        }

        /// <summary>
        /// Creates Intel 700 series mappings.
        /// </summary>
        /// <returns>The newly created Intel 700 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel700SeriesMappings()
        {
            return CreateIntel700MainstreamMappings();
        }

        /// <summary>
        /// Creates Intel 800 series mappings.
        /// </summary>
        /// <returns>The newly created Intel 800 series mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateIntel800SeriesMappings()
        {
            return CreateMpgZ890EdgeTiWifiMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z490 Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ490GodlikeMappings()
        {
            return CreateProfileMappings(MegZ490GodlikeMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z490 Ace/Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ490AceUnifyMappings()
        {
            return CreateProfileMappings(MegZ490AceUnifyMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI CPU VCCIO/VCCSA voltage and CPU-socket temperature layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateCpuVccioAndVccsaMappings()
        {
            return CreateProfileMappings(CpuVccioAndVccsaMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z490I Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ490IUnifyMappings()
        {
            return CreateProfileMappings(MegZ490IUnifyMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z590 Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ590GodlikeMappings()
        {
            return CreateProfileMappings(MegZ590GodlikeMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z590 Ace/B550M Pro-VDH WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ590AceAndB550MProVdhWifiMappings()
        {
            return CreateProfileMappings(MegZ590AceAndB550MProVdhWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z590I Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ590IUnifyMappings()
        {
            return CreateProfileMappings(MegZ590IUnifyMappings);
        }

        /// <summary>
        /// Creates sensor mappings with VCCIO2 and +5V on the V2 channel.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateVccio2AndFiveVoltOnV2Mappings()
        {
            return CreateProfileMappings(Vccio2AndFiveVoltOnV2Mappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro H510M-B layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProH510MBMappings()
        {
            return CreateProfileMappings(ProH510MBMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI CPU AUX and six system-fan layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateCpuAuxAndSixSystemFansMappings()
        {
            return CreateProfileMappings(CpuAuxAndSixSystemFansMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z690 Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ690GodlikeMappings()
        {
            return CreateProfileMappings(MegZ690GodlikeMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z690 Ace layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ690AceMappings()
        {
            return CreateProfileMappings(MegZ690AceMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z690 Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ690UnifyMappings()
        {
            return CreateProfileMappings(MegZ690UnifyMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z690I Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ690IUnifyMappings()
        {
            return CreateProfileMappings(MegZ690IUnifyMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro B660M-A layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProB660MAMappings()
        {
            return CreateProfileMappings(ProB660MAMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro H610M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProH610MMappings()
        {
            return CreateProfileMappings(ProH610MMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Intel 600-series DDR4 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateIntel600Ddr4Mappings()
        {
            return CreateProfileMappings(Intel600Ddr4Mappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro H610/B660M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProH610AndB660MMappings()
        {
            return CreateProfileMappings(ProH610AndB660MMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z790 Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ790GodlikeMappings()
        {
            return CreateProfileMappings(MegZ790GodlikeMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z790 Ace layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ790AceMappings()
        {
            return CreateProfileMappings(MegZ790AceMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG Z790 Carbon WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgZ790CarbonWifiMappings()
        {
            return CreateProfileMappings(MpgZ790CarbonWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG Z790I Edge WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgZ790IEdgeWifiMappings()
        {
            return CreateProfileMappings(MpgZ790IEdgeWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG Z890I Edge Ti WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgZ890IEdgeTiWifiMappings()
        {
            return CreateProfileMappings(MpgZ890IEdgeTiWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG Z890 Edge Ti WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgZ890EdgeTiWifiMappings()
        {
            return CreateProfileMappings(MpgZ890EdgeTiWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Intel 700-series mainstream layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateIntel700MainstreamMappings()
        {
            return CreateProfileMappings(Intel700MainstreamMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG Z890 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegZ890Mappings()
        {
            return CreateProfileMappings(MegZ890Mappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Z890/B860 mainstream layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZ890AndB860MainstreamMappings()
        {
            return CreateProfileMappings(Z890AndB860MainstreamMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro Z890-S layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProZ890SMappings()
        {
            return CreateProfileMappings(ProZ890SMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro B860M-B/H810M-C EX layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProB860MBAndH810MCExMappings()
        {
            return CreateProfileMappings(ProB860MBAndH810MCExMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro B860/B850-P layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProB860AndB850PMappings()
        {
            return CreateProfileMappings(ProB860AndB850PMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI A320M-A Pro Max layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateA320MAProMaxMappings()
        {
            return CreateProfileMappings(A320MAProMaxMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MAG B550M Mortar layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMagB550MMortarMappings()
        {
            return CreateProfileMappings(MagB550MMortarMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B550 Tomahawk and related board layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB550TomahawkAndRelatedBoardsMappings()
        {
            return CreateProfileMappings(B550TomahawkAndRelatedBoardsMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI B550-A Pro layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateB550AProMappings()
        {
            return CreateProfileMappings(B550AProMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MAG B550M Bazooka layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMagB550MBazookaMappings()
        {
            return CreateProfileMappings(MagB550MBazookaMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI A520M layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateA520MMappings()
        {
            return CreateProfileMappings(A520MMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X570S Ace Max layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX570SAceMaxMappings()
        {
            return CreateProfileMappings(MegX570SAceMaxMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X570S Unify-X Max layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX570SUnifyXMaxMappings()
        {
            return CreateProfileMappings(MegX570SUnifyXMaxMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG X570S Edge Max WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgX570SEdgeMaxWifiMappings()
        {
            return CreateProfileMappings(MpgX570SEdgeMaxWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MS-7D55 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMs7D55Mappings()
        {
            return CreateProfileMappings(Ms7D55Mappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG X570S Carbon Max WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgX570SCarbonMaxWifiMappings()
        {
            return CreateProfileMappings(MpgX570SCarbonMaxWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG/Carbon X670E layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegAndCarbonX670EMappings()
        {
            return CreateProfileMappings(MegAndCarbonX670EMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI Pro/Tomahawk X670 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateProAndTomahawkX670Mappings()
        {
            return CreateProfileMappings(ProAndTomahawkX670Mappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MAG B650 Tomahawk WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMagB650TomahawkWifiMappings()
        {
            return CreateProfileMappings(MagB650TomahawkWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI dual-chipset temperature and chipset-fan layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateDualChipsetTemperatureAndChipsetFanMappings()
        {
            return CreateProfileMappings(DualChipsetTemperatureAndChipsetFanMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI AM5 mainstream layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAm5MainstreamMappings()
        {
            return CreateProfileMappings(Am5MainstreamMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI AM5 chipset/EZ-Connect fan layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAm5ChipsetAndEzConnectFansMappings()
        {
            return CreateProfileMappings(Am5ChipsetAndEzConnectFansMappings);
        }

        /// <summary>
        /// Creates CPU-socket temperature and voltage sensor mappings.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateCpuSocketTemperaturesAndVoltagesMappings()
        {
            return CreateProfileMappings(CpuSocketTemperaturesAndVoltagesMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X870E Godlike layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX870EGodlikeMappings()
        {
            return CreateProfileMappings(MegX870EGodlikeMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MPG X870E Carbon WiFi layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMpgX870ECarbonWifiMappings()
        {
            return CreateProfileMappings(MpgX870ECarbonWifiMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI dual-chipset and extended system-fan layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateDualChipsetAndExtendedSystemFansMappings()
        {
            return CreateProfileMappings(DualChipsetAndExtendedSystemFansMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI MEG X870E Ace/Unify layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateMegX870EAceAndUnifyMappings()
        {
            return CreateProfileMappings(MegX870EAceAndUnifyMappings);
        }

        /// <summary>
        /// Creates sensor mappings for the MSI AMD 800-series mainstream layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAmd800MainstreamMappings()
        {
            return CreateProfileMappings(Amd800MainstreamMappings);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates profile mappings.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The newly created profile mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateProfileMappings(SuperIOSensorMapping[] mappings)
        {
            return mappings;
        }

        #endregion
    }
}
