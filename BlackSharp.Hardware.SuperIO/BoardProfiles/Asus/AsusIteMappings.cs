// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides shared sensor mappings for the <see cref="AsusIteMappings"/> profile family.
    /// </summary>
    static class AsusIteMappings
    {
        #region Public

        /// <summary>
        /// Creates sensor mappings for the ASUS E35M1/P8H61/P8H67 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateE35M1AndP8H61P8H67Mappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN2" , "+12V"       , 4.16),
                new("ITE.VIN3" , "+3.3V"      , 2.0),
                new("ITE.VIN5" , "+5V"        , 1.75));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS P8H77 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateP8H77Mappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN2" , "+12V"       , 6.0  ),
                new("ITE.VIN3" , "+5V"        , 2.5  ),
                new("ITE.VIN4" , "+3.3V"      , 1.649),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS 970 Pro layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAmd970ProMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "+12V"       , 4.29            ),
                new("ITE.VIN1" , "+5V"        , 1.78571428571429),
                new("ITE.VIN2" , "Vcore"      ),
                new("ITE.VIN3" , "+3.3V"      , 2.0             ),
                new("ITE.VIN5" , "VDDA"       ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Water Pump" ),
                new("ITE.FAN3" , "Chassis 1"  ),
                new("ITE.FAN4" , "Chassis 2"  ),
                new("ITE.FAN5" , "Chassis 3"  ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Sabertooth 990FX R3.0 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateSabertooth990FxR30Mappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "+12V"       , 4.29317269076305),
                new("ITE.VIN1" , "+5V"        , 1.78666666666667),
                new("ITE.VIN2" , "Vcore"      ),
                new("ITE.VIN3" , "+3.3V"      , 2.0             ),
                new("ITE.VIN5" , "VDDA"       ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Water Pump" ),
                new("ITE.FAN3" , "Chassis1"   ),
                new("ITE.FAN4" , "Chassis2"   ),
                new("ITE.FAN5" , "Chassis3"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Sabertooth 990FX layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateSabertooth990FxMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "+12V"       , 4.29317269076305),
                new("ITE.VIN1" , "+5V"        , 1.78666666666667),
                new("ITE.VIN2" , "Vcore"      ),
                new("ITE.VIN3" , "+3.3V"      , 2.0             ),
                new("ITE.VIN5" , "VDDA"       ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "OPT"        ),
                new("ITE.FAN3" , "Chassis1"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS F1-series layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateF1SeriesMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "Vcore"      ),
                new("ITE.VIN2" , "+12V"       , 6.42553191489362),
                new("ITE.VIN3" , "+5V"        , 2.5             ),
                new("ITE.VIN4" , "+3.3V"      , 1.65            ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ),
                new("ITE.FAN3" , "Chassis2"   ),
                new("ITE.FAN4" , "Power"      ),
                new("ITE.FAN5" , "Chassis3"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS FM2/AM1 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateFm2AndAm1Mappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "Vcore"      ),
                new("ITE.VIN2" , "+12V"       , 6.0),
                new("ITE.VIN3" , "+5V"        , 2.5),
                new("ITE.VIN9" , "+3.3V"      ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ),
                new("ITE.FAN3" , "Chassis2"   ),
                new("ITE.FAN4" , "Power"      ),
                new("ITE.FAN5" , "Chassis3"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS AMD 300/400-series mainstream layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateAmd300400MainstreamMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "VDDCR CPU"  ),
                new("ITE.VIN2" , "+12V"       , 6.0),
                new("ITE.VIN3" , "+5V"        , 2.5),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ),
                new("ITE.FAN3" , "Chassis2"   ),
                new("ITE.FAN4" , "Chassis3"   ),
                new("ITE.FAN6" , "AIO Pump"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Prime X370/X470 and Strix X470-F layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreatePrimeX370X470AndStrixX470FMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "VDDCR CPU"  ),
                new("ITE.VIN2" , "+12V"       , 6.0),
                new("ITE.VIN3" , "+5V"        , 2.5),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ),
                new("ITE.FAN3" , "Chassis2"   ),
                new("ITE.FAN4" , "Chassis3"   ),
                new("ITE.FAN5" , "AIO Pump"   ),
                new("ITE.FAN6" , "Water Pump+"));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix X370-F layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateStrixX370FMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "VDDCR CPU"  , 1.95357142857143),
                new("ITE.VIN2" , "+12V"       , 6.0             ),
                new("ITE.VIN3" , "+5V"        , 2.5             ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ),
                new("ITE.FAN3" , "Chassis2"   ),
                new("ITE.FAN4" , "Chassis3"   ),
                new("ITE.FAN5" , "AIO Pump"   ),
                new("ITE.FAN6" , "Water Pump+"));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix X370-I/B350/B450 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateStrixX370IAndB350B450Mappings()
        {
            return CreateAmd300400MainstreamMappings();
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair VI layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateCrosshairViMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"         ),
                new("ITE.TEMP2", "Motherboard" ),
                new("ITE.TEMP3", "CPU (socket)"),
                new("ITE.VIN0" , "Vcore"       , 2.0),
                new("ITE.VIN1" , "DRAM"        , 2.0),
                new("ITE.VIN2" , "+12V"        , 6.0),
                new("ITE.VIN3" , "+5V"         , 2.5),
                new("ITE.VIN4" , "VDDSOC"      , 2.0),
                new("ITE.VIN5" , "VDDP"        , 2.0),
                new("ITE.VIN6" , "1.8V PLL"    , 2.0),
                new("ITE.FAN1" , "CPU"         ),
                new("ITE.FAN2" , "Chassis1"    ),
                new("ITE.FAN3" , "Chassis2"    ),
                new("ITE.FAN4" , "Chassis3"    ),
                new("ITE.FAN5" , "AIO Pump"    ),
                new("ITE.FAN6" , "Water Pump+" ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair VI Extreme layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateCrosshairViExtremeMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"         ),
                new("ITE.TEMP2", "Motherboard" ),
                new("ITE.TEMP3", "CPU (socket)"),
                new("ITE.VIN0" , "Vcore"       , 2.0),
                new("ITE.VIN1" , "DRAM"        , 2.0),
                new("ITE.VIN2" , "+12V"        , 6.0),
                new("ITE.VIN3" , "+5V"         , 2.5),
                new("ITE.VIN4" , "VDDSOC"      , 2.0),
                new("ITE.VIN5" , "VDDP"        , 2.0),
                new("ITE.VIN6" , "1.8V PLL"    , 2.0),
                new("ITE.FAN1" , "CPU"         ),
                new("ITE.FAN2" , "Chassis"     ),
                new("ITE.FAN3" , "RAD fan 1"   ),
                new("ITE.FAN4" , "RAD fan 2"   ),
                new("ITE.FAN6" , "Water Pump+"));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Crosshair VII layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateCrosshairViiMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"         ),
                new("ITE.TEMP2", "Motherboard" ),
                new("ITE.TEMP3", "CPU (socket)"),
                new("ITE.VIN0" , "Vcore"       ),
                new("ITE.VIN1" , "DRAM"        ),
                new("ITE.VIN2" , "+12V"        , 5.0),
                new("ITE.VIN3" , "+5V"         , 2.5),
                new("ITE.VIN4" , "VDDSOC"      ),
                new("ITE.VIN6" , "1.8V PLL"    , 2.0),
                new("ITE.FAN1" , "CPU"         ),
                new("ITE.FAN2" , "Chassis1"    ),
                new("ITE.FAN3" , "Chassis2"    ),
                new("ITE.FAN4" , "Chassis3"    ),
                new("ITE.FAN5" , "HAMP fan"    ),
                new("ITE.FAN6" , "Water Pump+" ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Strix B450-I/X470-I layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateStrixB450IAndX470IMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN2" , "+12V"       , 6.0),
                new("ITE.VIN3" , "+5V"        , 2.5),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis"    ),
                new("ITE.FAN6" , "AIO Pump"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS Zenith Extreme layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateZenithExtremeMappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"         ),
                new("ITE.TEMP2", "Motherboard" ),
                new("ITE.TEMP3", "CPU (socket)"),
                new("ITE.VIN0" , "Vcore"       , 2.0),
                new("ITE.VIN1" , "DRAM AB"     , 2.0),
                new("ITE.VIN2" , "+12V"        , 6.0),
                new("ITE.VIN3" , "+5V"         , 2.5),
                new("ITE.VIN4" , "VDDSOC"      , 2.0),
                new("ITE.VIN5" , "DRAM CD"     , 2.0),
                new("ITE.VIN6" , "1.8V PLL"    , 2.0),
                new("ITE.FAN1" , "CPU"         ),
                new("ITE.FAN2" , "Chassis 1"   ),
                new("ITE.FAN3" , "Chassis 2"   ),
                new("ITE.FAN4" , "HAMP fan"    ),
                new("ITE.FAN6" , "Water Pump+" ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS M5A88 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateM5A88Mappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "+12V"       , 4.16),
                new("ITE.VIN1" , "+5V"        , 1.75),
                new("ITE.VIN2" , "Vcore"      ),
                new("ITE.VIN3" , "+3.3V"      , 2.0 ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis"    ),
                new("ITE.FAN3" , "Power"      ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS M5A97 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateM5A97Mappings()
        {
            return CreateSensorMappings(
                new("ITE.TEMP1", "CPU"        ),
                new("ITE.TEMP2", "Motherboard"),
                new("ITE.VIN0" , "+12V"       , 4.29            ),
                new("ITE.VIN1" , "+5V"        , 1.78571428571429),
                new("ITE.VIN2" , "Vcore"      ),
                new("ITE.VIN3" , "+3.3V"      , 2.0             ),
                new("ITE.VIN5" , "+VDDA"      ),
                new("ITE.FAN1" , "CPU"        ),
                new("ITE.FAN2" , "Chassis1"   ),
                new("ITE.FAN3" , "Chassis2"   ));
        }

        /// <summary>
        /// Creates sensor mappings for the ASUS M5A99 layout.
        /// </summary>
        /// <returns>The sensor mappings for this layout.</returns>
        public static SuperIOSensorMapping[] CreateM5A99Mappings()
        {
            return CreateM5A97Mappings();
        }

        #endregion

        #region Private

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
