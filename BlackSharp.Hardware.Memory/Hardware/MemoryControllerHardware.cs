// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;
using BlackSharp.Hardware.Memory.Reporting;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Provides the memory controller hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryControllerHardware :
        MemoryHardwareBase<MemoryControllerSnapshot>,
        IHardwareReportProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryControllerHardware"/> class.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        internal MemoryControllerHardware(MemoryControllerReader reader)
            : this(reader, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryControllerHardware"/> class.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="reader"/> is <see langword="null"/>.
        /// </exception>
        internal MemoryControllerHardware(MemoryControllerReader reader, SensorLifecycleOptions sensorLifecycleOptions)
            : base(sensorLifecycleOptions)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly MemoryControllerReader _reader;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string ID => HardwareIDUtilities.CombineSegments(HardwareIDSegments.Memory, "Controller");

        /// <inheritdoc/>
        public override string Name => SensorNameTranslation.GetText(SensorNameKey.MemoryController);

        /// <summary>
        /// Gets the snapshot.
        /// </summary>
        public MemoryControllerSnapshot Snapshot => CurrentSnapshot;

        #endregion

        #region Public

        /// <inheritdoc/>
        public string GetReport()
        {
            return MemoryControllerHardwareReportBuilder.Build(Snapshot);
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override void AddSensors(MemoryControllerSnapshot snapshot, ICollection<ISensor> sensors)
        {
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "Memory"                   , SensorNameKey.MemoryClock                   , SensorType.Clock, snapshot.MemoryClockHz                   , HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "MemoryEffective"          , SensorNameKey.MemoryEffectiveClock          , SensorType.Clock, snapshot.MemoryEffectiveClockHz          , HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "MemoryRatio"              , SensorNameKey.MemoryRatio                   , SensorType.Other, snapshot.MemoryClockRatio                , HardwareUnits.Ratio);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "MemoryReference"          , SensorNameKey.MemoryReferenceClock          , SensorType.Clock, snapshot.MemoryReferenceClockHz          , HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "InfinityFabric"           , SensorNameKey.InfinityFabricClock           , SensorType.Clock, snapshot.InfinityFabricClockHz           , HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "MemoryControllerReference", SensorNameKey.MemoryControllerReferenceClock, SensorType.Clock, snapshot.MemoryControllerReferenceClockHz, HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "MemoryControllerRatio"    , SensorNameKey.MemoryControllerRatio         , SensorType.Other, snapshot.MemoryControllerClockRatio      , HardwareUnits.Ratio);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "MemoryController"         , SensorNameKey.MemoryControllerClock         , SensorType.Clock, snapshot.MemoryControllerClockHz         , HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.ClockPrefix + "Uncore"                   , SensorNameKey.UncoreClock                   , SensorType.Clock, snapshot.UncoreClockHz                   , HardwareUnits.Hertz);
            AddSensor(sensors, HardwareSensorID.Mode("Gear")                             , SensorNameKey.GearMode                      , SensorType.Other, snapshot.GearMode                        , HardwareUnits.None );
        }

        /// <inheritdoc/>
        protected override bool HasAnyData(MemoryControllerSnapshot snapshot)
        {
            return snapshot.HasAnyData;
        }

        /// <inheritdoc/>
        protected override MemoryControllerSnapshot ReadSnapshot()
        {
            return _reader.Read();
        }

        #endregion
    }
}
