// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Creates stable sensor IDs from centrally defined category prefixes.
    /// </summary>
    public static class HardwareSensorID
    {
        #region Fields

        /// <summary>
        /// Defines the stable prefix used when creating alarm prefix identifiers.
        /// </summary>
        public const string AlarmPrefix       = "Alarm"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating clock prefix identifiers.
        /// </summary>
        public const string ClockPrefix       = "Clock"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating current prefix identifiers.
        /// </summary>
        public const string CurrentPrefix     = "Current"     + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating data prefix identifiers.
        /// </summary>
        public const string DataPrefix        = "Data"        + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating duty prefix identifiers.
        /// </summary>
        public const string DutyPrefix        = "Duty"        + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating energy prefix identifiers.
        /// </summary>
        public const string EnergyPrefix      = "Energy"      + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating fan prefix identifiers.
        /// </summary>
        public const string FanPrefix         = HardwareIDSegments.Fan + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating fault prefix identifiers.
        /// </summary>
        public const string FaultPrefix       = "Fault"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating flow prefix identifiers.
        /// </summary>
        public const string FlowPrefix        = "Flow"        + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating level prefix identifiers.
        /// </summary>
        public const string LevelPrefix       = "Level"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating load prefix identifiers.
        /// </summary>
        public const string LoadPrefix        = "Load"        + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating mode prefix identifiers.
        /// </summary>
        public const string ModePrefix        = "Mode"        + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating noise prefix identifiers.
        /// </summary>
        public const string NoisePrefix       = "Noise"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating other prefix identifiers.
        /// </summary>
        public const string OtherPrefix       = "Other"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating physical prefix identifiers.
        /// </summary>
        public const string PhysicalPrefix    = "Physical"    + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating PMT prefix identifiers.
        /// </summary>
        public const string PMTPrefix         = "PMT"         + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating power prefix identifiers.
        /// </summary>
        public const string PowerPrefix       = "Power"       + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating pressure prefix identifiers.
        /// </summary>
        public const string PressurePrefix    = "Pressure"    + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating residency prefix identifiers.
        /// </summary>
        public const string ResidencyPrefix   = "Residency"   + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating sensor prefix identifiers.
        /// </summary>
        public const string SensorPrefix      = HardwareIDSegments.Sensor + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating status prefix identifiers.
        /// </summary>
        public const string StatusPrefix      = "Status"      + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating temperature prefix identifiers.
        /// </summary>
        public const string TemperaturePrefix = "Temperature" + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating throughput prefix identifiers.
        /// </summary>
        public const string ThroughputPrefix  = "Throughput"  + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating time prefix identifiers.
        /// </summary>
        public const string TimePrefix        = "Time"        + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating voltage prefix identifiers.
        /// </summary>
        public const string VoltagePrefix     = "Voltage"     + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating volume prefix identifiers.
        /// </summary>
        public const string VolumePrefix      = "Volume"      + HardwareIDUtilities.Separator;

        /// <summary>
        /// Defines the stable prefix used when creating virtual prefix identifiers.
        /// </summary>
        public const string VirtualPrefix     = "Virtual"     + HardwareIDUtilities.Separator;

        #endregion

        #region Public

        /// <summary>
        /// Processes combine segments for the hardware sensor ID component.
        /// </summary>
        /// <param name="segments">The segments used by the operation.</param>
        /// <returns>The value produced by combine segments.</returns>
        public static string CombineSegments(params string[] segments) => HardwareIDUtilities.CombineSegments(segments);

        /// <summary>
        /// Processes alarm for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by alarm.</returns>
        public static string Alarm(string identifier)       => Create(AlarmPrefix      , identifier);

        /// <summary>
        /// Processes clock for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by clock.</returns>
        public static string Clock(string identifier)       => Create(ClockPrefix      , identifier);

        /// <summary>
        /// Processes current for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by current.</returns>
        public static string Current(string identifier)     => Create(CurrentPrefix    , identifier);

        /// <summary>
        /// Processes data for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by data.</returns>
        public static string Data(string identifier)        => Create(DataPrefix       , identifier);

        /// <summary>
        /// Processes duty for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by duty.</returns>
        public static string Duty(string identifier)        => Create(DutyPrefix       , identifier);

        /// <summary>
        /// Processes energy for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by energy.</returns>
        public static string Energy(string identifier)      => Create(EnergyPrefix     , identifier);

        /// <summary>
        /// Processes fan for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by fan.</returns>
        public static string Fan(string identifier)         => Create(FanPrefix        , identifier);

        /// <summary>
        /// Processes fault for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by fault.</returns>
        public static string Fault(string identifier)       => Create(FaultPrefix      , identifier);

        /// <summary>
        /// Processes flow for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by flow.</returns>
        public static string Flow(string identifier)        => Create(FlowPrefix       , identifier);

        /// <summary>
        /// Processes level for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by level.</returns>
        public static string Level(string identifier)       => Create(LevelPrefix      , identifier);

        /// <summary>
        /// Processes load for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by load.</returns>
        public static string Load(string identifier)        => Create(LoadPrefix       , identifier);

        /// <summary>
        /// Processes mode for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by mode.</returns>
        public static string Mode(string identifier)        => Create(ModePrefix       , identifier);

        /// <summary>
        /// Processes noise for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by noise.</returns>
        public static string Noise(string identifier)       => Create(NoisePrefix      , identifier);

        /// <summary>
        /// Processes other for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by other.</returns>
        public static string Other(string identifier)       => Create(OtherPrefix      , identifier);

        /// <summary>
        /// Processes physical for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by physical.</returns>
        public static string Physical(string identifier)    => Create(PhysicalPrefix   , identifier);

        /// <summary>
        /// Processes PMT for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by PMT.</returns>
        public static string PMT(string identifier)         => Create(PMTPrefix        , identifier);

        /// <summary>
        /// Processes power for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by power.</returns>
        public static string Power(string identifier)       => Create(PowerPrefix      , identifier);

        /// <summary>
        /// Processes pressure for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by pressure.</returns>
        public static string Pressure(string identifier)    => Create(PressurePrefix   , identifier);

        /// <summary>
        /// Processes residency for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by residency.</returns>
        public static string Residency(string identifier)   => Create(ResidencyPrefix  , identifier);

        /// <summary>
        /// Processes sensor for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by sensor.</returns>
        public static string Sensor(string identifier)      => Create(SensorPrefix     , identifier);

        /// <summary>
        /// Processes status for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by status.</returns>
        public static string Status(string identifier)      => Create(StatusPrefix     , identifier);

        /// <summary>
        /// Processes temperature for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by temperature.</returns>
        public static string Temperature(string identifier) => Create(TemperaturePrefix, identifier);

        /// <summary>
        /// Processes throughput for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by throughput.</returns>
        public static string Throughput(string identifier)  => Create(ThroughputPrefix , identifier);

        /// <summary>
        /// Processes time for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by time.</returns>
        public static string Time(string identifier)        => Create(TimePrefix       , identifier);

        /// <summary>
        /// Processes voltage for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by voltage.</returns>
        public static string Voltage(string identifier)     => Create(VoltagePrefix    , identifier);

        /// <summary>
        /// Processes volume for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by volume.</returns>
        public static string Volume(string identifier)      => Create(VolumePrefix     , identifier);

        /// <summary>
        /// Processes virtual for the hardware sensor ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by virtual.</returns>
        public static string Virtual(string identifier)     => Create(VirtualPrefix    , identifier);

        /// <summary>
        /// Processes fan channel for the hardware sensor ID component.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The value produced by fan channel.</returns>
        public static string FanChannel(int channel)       => Fan("Fan" + channel.ToString(CultureInfo.InvariantCulture));

        /// <summary>
        /// Processes temperature for the hardware sensor ID component.
        /// </summary>
        /// <param name="sensorNumber">The sensor number used by the operation.</param>
        /// <returns>The value produced by temperature.</returns>
        public static string Temperature(int sensorNumber) => Temperature(sensorNumber.ToString(CultureInfo.InvariantCulture));

        #endregion

        #region Private

        /// <summary>
        /// Processes create for the hardware sensor ID component.
        /// </summary>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by create.</returns>
        private static string Create(string prefix, string identifier)
        {
            return prefix + (identifier ?? string.Empty);
        }

        #endregion
    }
}
