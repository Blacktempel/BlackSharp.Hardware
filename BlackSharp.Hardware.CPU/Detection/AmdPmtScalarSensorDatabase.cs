// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.CPU.Detection
{
    /// <summary>
    /// Maps individually identified Ryzen SMU PM-table fields to sensor metadata.
    /// </summary>
    internal static class AmdPmtScalarSensorDatabase
    {
        #region Fields

        /// <summary>
        /// Describes the additional Raven Ridge fields whose positions are known for PMT version 0x001E0004.
        /// Core temperatures are already covered by the array layout and are intentionally omitted here.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_ravenRidge =
        {
            new("TDC.Current"     ,   7, Combined("TDC"      , SensorNameKey.Current    ), SensorType.Current    , HardwareUnits.Amperes             ),
            new("EDC.Current"     ,  11, Combined("EDC"      , SensorNameKey.Current    ), SensorType.Current    , HardwareUnits.Amperes             ),
            new("SoC.Current"     ,  66, Combined("SoC"      , SensorNameKey.Current    ), SensorType.Current    , HardwareUnits.Amperes             ),
            new("SoC.Power"       ,  67, Combined("SoC"      , SensorNameKey.Power      ), SensorType.Power      , HardwareUnits.Watts               ),
            new("GFX.Voltage"     , 150, Combined("GFX"      , SensorNameKey.Voltage    ), SensorType.Voltage    , HardwareUnits.Volts               ),
            new("GFX.Temperature" , 151, Combined("GFX"      , SensorNameKey.Temperature), SensorType.Temperature, HardwareUnits.Celsius             ),
            new("GFX.Clock"       , 154, Combined("GFX"      , SensorNameKey.Clock      ), SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("GFX.Load"        , 156, Combined("GFX"      , SensorNameKey.Load       ), SensorType.Load       , HardwareUnits.Percent             ),
            new("Fabric.Clock"    , 166, SensorNameKey.InfinityFabricClock               , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("Uncore.Clock"    , 177, SensorNameKey.UncoreClock                       , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("Memory.Clock"    , 178, SensorNameKey.MemoryClock                       , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("GFX.Displays"    , 342, Combined("GFX"      , SensorNameKey.Display    ), SensorType.Level      , HardwareUnits.None                ),
        };

        /// <summary>
        /// Describes the additional Matisse fields for PMT version 0x00240903.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_matisse =
        {
            new("TDC.Current"     ,  15, Combined("TDC"      , SensorNameKey.Current    ), SensorType.Current    , HardwareUnits.Amperes             ),
            new("EDC.Current"     ,  21, Combined("EDC"      , SensorNameKey.Current    ), SensorType.Current    , HardwareUnits.Amperes             ),
            new("Fabric.Clock"    ,  48, SensorNameKey.InfinityFabricClock               , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("Uncore.Clock"    ,  50, SensorNameKey.UncoreClock                       , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("Memory.Clock"    ,  51, SensorNameKey.MemoryClock                       , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("SoC.Temperature" , 115, Combined("SoC SMU"  , SensorNameKey.Temperature), SensorType.Temperature, HardwareUnits.Celsius             ),
        };

        /// <summary>
        /// Describes the additional Vermeer fields for PMT version 0x00380805.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_vermeer =
        {
            new("TDC.Current"     ,   3, Combined("TDC"      , SensorNameKey.Current    ), SensorType.Current    , HardwareUnits.Amperes             ),
            new("Fabric.Clock"    ,  48, SensorNameKey.InfinityFabricClock               , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("Uncore.Clock"    ,  50, SensorNameKey.UncoreClock                       , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("Memory.Clock"    ,  51, SensorNameKey.MemoryClock                       , SensorType.Clock      , HardwareUnits.Hertz  , 1_000_000.0),
            new("SoC.Temperature" , 127, Combined("SoC SMU"  , SensorNameKey.Temperature), SensorType.Temperature, HardwareUnits.Celsius             ),
        };

        /// <summary>
        /// Describes the additional Raphael and Granite Ridge fields for PMT version 0x00540004.
        /// Package temperature uses its dedicated mapping here; the L3 temperatures
        /// at indices 539 and 540 are already covered by the common array layout.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_raphael =
        {
            new("PPT.Power"          ,   3, Combined("PPT"      , SensorNameKey.Power                   ), SensorType.Power      , HardwareUnits.Watts             ),
            new("Package.Temperature",  11, Combined(SensorNameKey.CpuPackage, SensorNameKey.Temperature), SensorType.Temperature, HardwareUnits.Celsius           ),
            new("Cores.Power"        ,  20, SensorNameKey.CpuCoresPower                                  , SensorType.Power      , HardwareUnits.Watts             ),
            new("SoC.Power"          ,  21, Combined("SoC"      , SensorNameKey.Power                   ), SensorType.Power      , HardwareUnits.Watts             ),
            new("Misc.Power"         ,  22, Combined(SensorNameKey.Other, SensorNameKey.Power           ), SensorType.Power      , HardwareUnits.Watts             ),
            new("Total.Power"        ,  26, SensorNameKey.TotalPower                                     , SensorType.Power      , HardwareUnits.Watts             ),
            new("VDDCR.Voltage"      ,  47, Combined("VDDCR"    , SensorNameKey.Voltage                 ), SensorType.Voltage    , HardwareUnits.Volts             ),
            new("TDC.Current"        ,  48, Combined("TDC"      , SensorNameKey.Current                 ), SensorType.Current    , HardwareUnits.Amperes           ),
            new("EDC.Current"        ,  49, Combined("EDC"      , SensorNameKey.Current                 ), SensorType.Current    , HardwareUnits.Amperes           ),
            new("VDDCRSoC.Voltage"   ,  52, Combined("VDDCR SoC", SensorNameKey.Voltage                 ), SensorType.Voltage    , HardwareUnits.Volts             ),
            new("VDDMisc.Voltage"    ,  57, Combined("VDD Misc" , SensorNameKey.Voltage                 ), SensorType.Voltage    , HardwareUnits.Volts             ),
            new("Fabric.Clock"       ,  70, SensorNameKey.InfinityFabricClock                            , SensorType.Clock      , HardwareUnits.Hertz, 1_000_000.0),
            new("Uncore.Clock"       ,  74, SensorNameKey.UncoreClock                                    , SensorType.Clock      , HardwareUnits.Hertz, 1_000_000.0),
            new("Memory.Clock"       ,  78, SensorNameKey.MemoryClock                                    , SensorType.Clock      , HardwareUnits.Hertz, 1_000_000.0),
            new("IOD.Hotspot"        , 211, Combined("IOD"      , SensorNameKey.HotspotTemperature      ), SensorType.Temperature, HardwareUnits.Celsius           ),
            new("LDO.VDD"            , 268, Combined("LDO VDD"  , SensorNameKey.Voltage                 ), SensorType.Voltage    , HardwareUnits.Volts             ),
        };

        /// <summary>
        /// Describes the scalar fields shared by Granite Ridge PMT versions 0x00620205 and 0x00621202.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_graniteRidgeCommon =
        {
            new("TDC.Limit"               ,   8, Limit("TDC")                                                        , SensorType.Current    , HardwareUnits.Amperes),
            new("TDC.Current"             ,   9, Combined("TDC"          , SensorNameKey.Current           )         , SensorType.Current    , HardwareUnits.Amperes),
            new("Package.TemperatureLimit",  10, Limit(Combined(SensorNameKey.CpuPackage, SensorNameKey.Temperature)), SensorType.Temperature, HardwareUnits.Celsius),
            new("Package.Temperature"     ,  11,       Combined(SensorNameKey.CpuPackage, SensorNameKey.Temperature) , SensorType.Temperature, HardwareUnits.Celsius),
            new("SoC.Power"               ,  21, Combined("SoC"          , SensorNameKey.Power             )         , SensorType.Power      , HardwareUnits.Watts  ),
            new("EDC.Current"             ,  51, Combined("EDC"          , SensorNameKey.Current           )         , SensorType.Current    , HardwareUnits.Amperes),
            new("VDDCR.Temperature"       ,  52, Combined("VDDCR VDD"    , SensorNameKey.Temperature       )         , SensorType.Temperature, HardwareUnits.Celsius),
            new("SoC.Voltage"             ,  54, Combined("SoC"          , SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
            new("SoC.Current"             ,  55, Combined("SoC"          , SensorNameKey.Current           )         , SensorType.Current    , HardwareUnits.Amperes),
            new("VDDCRSoC.Temperature"    ,  57, Combined("VDDCR SoC"    , SensorNameKey.Temperature       )         , SensorType.Temperature, HardwareUnits.Celsius),
            new("VDDMisc.Voltage"         ,  58, Combined("VDD Misc"     , SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
            new("VDDMisc.Temperature"     ,  62, Combined("VDD Misc"     , SensorNameKey.Temperature       )         , SensorType.Temperature, HardwareUnits.Celsius),
            new("EDC.Limit"               ,  63, Limit("EDC")                                                        , SensorType.Current    , HardwareUnits.Amperes),
            new("VDDCRSoC.Voltage"        ,  83, Combined("VDDCR SoC"    , SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
            new("CLDO.VDDG.IOD.Voltage"   , 259, Combined("CLDO VDDG IOD", SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
            new("CLDO.VDDG.CCD.Voltage"   , 261, Combined("CLDO VDDG CCD", SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
            new("CLDO.VDDP.Voltage"       , 269, Combined("CLDO VDDP"    , SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
        };

        /// <summary>
        /// Describes the scalar sensors for Granite Ridge PMT version 0x00620205.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_graniteRidge =
        [
            new("PPT.Limit"               ,   2, Limit("PPT")                                                        , SensorType.Power      , HardwareUnits.Watts  ),
            .. s_graniteRidgeCommon,
            new("VDDCR.Voltage"           , 275, Combined("VDDCR VDD"    , SensorNameKey.Voltage           )         , SensorType.Voltage    , HardwareUnits.Volts  ),
            new("PPT.Power"               , 277, Combined("PPT"          , SensorNameKey.Power             )         , SensorType.Power      , HardwareUnits.Watts  ),
            new("IOD.Hotspot"             , 278, Combined("IOD"          , SensorNameKey.HotspotTemperature)         , SensorType.Temperature, HardwareUnits.Celsius),
        ];

        /// <summary>
        /// Describes the scalar sensors for PMT version 0x00621202.
        /// </summary>
        private static readonly AmdPmtScalarSensorInfo[] s_graniteRidge621202 =
        [
            new("PPT.Limit"     ,  0, Limit("PPT")                              , SensorType.Power, HardwareUnits.Watts),
            new("PPT.Power"     ,  1, Combined("PPT"     , SensorNameKey.Power), SensorType.Power, HardwareUnits.Watts),
            new("PPT.Fast.Limit",  2, Limit("PPT Fast")                         , SensorType.Power, HardwareUnits.Watts),
            new("PPT.Slow.Power",  3, Combined("PPT Slow", SensorNameKey.Power), SensorType.Power, HardwareUnits.Watts),
            new("PPT.Fast.Power", 26, Combined("PPT Fast", SensorNameKey.Power), SensorType.Power, HardwareUnits.Watts),
            .. s_graniteRidgeCommon,
        ];

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves the scalar fields identified for the supplied PM-table version.
        /// </summary>
        /// <param name="version">The PM-table version.</param>
        /// <returns>The corresponding scalar descriptors, or an empty collection for unknown layouts.</returns>
        internal static IReadOnlyList<AmdPmtScalarSensorInfo> GetSensors(uint version)
        {
            return version switch
            {
                0x001E0004 => s_ravenRidge,
                0x00240903 => s_matisse,
                0x00380805 => s_vermeer,
                0x00540004 => s_raphael,
                0x00620205 => s_graniteRidge,
                0x00621202 => s_graniteRidge621202,
                _          => Array.Empty<AmdPmtScalarSensorInfo>(),
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Combines a hardware-domain label with an existing translated measurement name.
        /// </summary>
        /// <param name="component">The hardware-domain label.</param>
        /// <param name="measurement">The translated measurement name.</param>
        /// <returns>The localized composite name.</returns>
        private static LocalizedSensorName Combined(object component, SensorNameKey measurement)
        {
            return new LocalizedSensorName(SensorNameKey.CombinedName, component, measurement);
        }

        /// <summary>
        /// Formats a limit label for an SMU measurement.
        /// </summary>
        /// <param name="measurement">The component or measurement associated with the limit.</param>
        /// <returns>The localized limit name.</returns>
        private static LocalizedSensorName Limit(object measurement)
        {
            return new LocalizedSensorName(SensorNameKey.LimitFormat, measurement);
        }

        #endregion
    }
}
