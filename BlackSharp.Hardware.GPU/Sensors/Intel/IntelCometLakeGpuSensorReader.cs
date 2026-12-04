// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Decoding;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Intel
{
    /// <summary>
    /// Reads graphics telemetry from the package containing a Comet Lake integrated GPU.
    /// </summary>
    internal sealed class IntelCometLakeGpuSensorReader : IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a reader with a register and sampling clock source.
        /// </summary>
        /// <param name="access">The register and sampling clock source.</param>
        private IntelCometLakeGpuSensorReader(IIntelCometLakeGpuAccess access)
        {
            _access = access;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Specifies the PCI device number of the integrated graphics controller.
        /// </summary>
        private const byte IntegratedGraphicsDevice = 2;

        /// <summary>
        /// Specifies the MCHBAR offset of the package's GT slice activity counter.
        /// </summary>
        private const uint GTActivityRegister = 0x5848;

        /// <summary>
        /// Specifies the MCHBAR offset of the package's GT media activity counter.
        /// </summary>
        private const uint MediaActivityRegister = 0x5858;

        /// <summary>
        /// Specifies the MCHBAR offset of the graphics frequency and VID status.
        /// </summary>
        private const uint GTPerformanceStatusRegister = 0x5948;

        /// <summary>
        /// Specifies the MCHBAR offset of the graphics temperature.
        /// </summary>
        private const uint GTTemperatureRegister = 0x5980;

        /// <summary>
        /// Specifies the model-specific register containing RAPL unit scales.
        /// </summary>
        private const uint RaplPowerUnitRegister = 0x606;

        /// <summary>
        /// Specifies the model-specific register containing PP1 graphics energy.
        /// </summary>
        private const uint GraphicsEnergyStatusRegister = 0x641;

        /// <summary>
        /// Defines the ratio between hertz and megahertz.
        /// </summary>
        private const double HertzPerMegahertz = 1_000_000;

        /// <summary>
        /// Defines the step of the GT slice and unslice frequency ratios in megahertz.
        /// </summary>
        private const double GraphicsClockStepMHz = 50.0 / 3;

        /// <summary>
        /// Selects the nine bits of a GT clock ratio.
        /// </summary>
        private const uint GraphicsClockRatioMask = 0x1FF;

        /// <summary>
        /// Specifies the first bit of the GT slice ratio in the performance status register.
        /// </summary>
        private const int GraphicsSliceRatioShift = 17;

        /// <summary>
        /// Specifies the first bit of the GT unslice ratio in the performance status register.
        /// </summary>
        private const int GraphicsUnsliceRatioShift = 8;

        /// <summary>
        /// Defines the step between consecutive graphics VID codes in volts.
        /// </summary>
        private const double VIDStepVolts = 0.005;

        /// <summary>
        /// Defines the offset of the first voltage request from its VID step in volts.
        /// </summary>
        private const double VIDOffsetVolts = 0.245;

        /// <summary>
        /// Defines the rate of the GT slice and media activity counters in hertz.
        /// </summary>
        private const double ActivityFrequencyHz = 24_000_000;

        /// <summary>
        /// Holds the register and sampling clock source.
        /// </summary>
        private readonly IIntelCometLakeGpuAccess _access;

        /// <summary>
        /// Holds the number of joules represented by one unit of the graphics energy counter.
        /// </summary>
        private double? _energyUnitJoules;

        /// <summary>
        /// Holds the preceding PP1 energy sample and its timestamp in seconds.
        /// </summary>
        private IntelCometLakeGpuCounterSample? _previousEnergy;

        /// <summary>
        /// Holds the preceding GT activity sample and its timestamp in seconds.
        /// </summary>
        private IntelCometLakeGpuCounterSample? _previousGTActivity;

        /// <summary>
        /// Holds the preceding GT media activity sample and its timestamp in seconds.
        /// </summary>
        private IntelCometLakeGpuCounterSample? _previousMediaActivity;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (_access.TryReadMCHBAR(GTPerformanceStatusRegister, sizeof(uint), out var performanceStatus)
             && performanceStatus != uint.MaxValue)
            {
                // Read the slice ratio, or the unslice ratio when the render slices are off.
                var clockRatio = (performanceStatus >> GraphicsSliceRatioShift) & GraphicsClockRatioMask;

                if (clockRatio == 0)
                {
                    clockRatio = (performanceStatus >> GraphicsUnsliceRatioShift) & GraphicsClockRatioMask;
                }

                snapshot.CoreClock = clockRatio * GraphicsClockStepMHz;

                // The low byte holds the graphics voltage request; code zero requests no voltage.
                var vid = (byte)performanceStatus;
                snapshot.CoreVID = vid == 0 ? 0 : VIDOffsetVolts + vid * VIDStepVolts;
            }

            if (_access.TryReadMCHBAR(GTTemperatureRegister, sizeof(uint), out var temperatureRegister))
            {
                var temperature = (byte)temperatureRegister;

                if (temperature is > 0 and <= 150)
                {
                    snapshot.CoreTemperature = temperature;
                }
            }

            if (_access.TryReadMCHBAR(IntelCometLakeClockStatus.RegisterOffset, sizeof(uint), out var memoryClockStatus)
             && IntelCometLakeClockStatus.TryDecodeMemoryClockRatio((uint)memoryClockStatus, out var ratio, out var referenceClockHz))
            {
                snapshot.MemoryClock = ratio * referenceClockHz / HertzPerMegahertz;
            }

            snapshot.CorePower = ReadGraphicsPower();
            snapshot.GTLoad    = ReadActivity(GTActivityRegister, ref _previousGTActivity);
            snapshot.MediaLoad = ReadActivity(MediaActivityRegister, ref _previousMediaActivity);

            return snapshot;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a reader for the Intel integrated adapter on a recognized Comet Lake processor.
        /// </summary>
        /// <param name="identity">The display adapter identity.</param>
        /// <param name="access">The register and sampling clock source.</param>
        /// <returns>A graphics telemetry reader, or null for another adapter or processor.</returns>
        internal static IntelCometLakeGpuSensorReader Create(GPUDeviceIdentity identity, IIntelCometLakeGpuAccess access)
        {
            if (access == null
             || GPUValueDecoder.GetVendor(identity.VendorID) != GPUVendor.Intel
             || identity.PciAddress is not { Segment: 0, Bus: 0, Device: IntegratedGraphicsDevice, Function: 0 }
             || !access.IsCometLake())
            {
                return null;
            }

            return new IntelCometLakeGpuSensorReader(access);
        }

        #endregion

        #region Private

        /// <summary>
        /// Estimates graphics power from consecutive PP1 energy samples.
        /// </summary>
        /// <returns>Average watts over the sample interval, or null until a valid interval exists.</returns>
        private double? ReadGraphicsPower()
        {
            if (!_energyUnitJoules.HasValue && _access.TryReadMSR(RaplPowerUnitRegister, out var unitRegister))
            {
                _energyUnitJoules = RaplEnergyCounter.DecodeEnergyUnit(unitRegister);
            }

            if (!_energyUnitJoules.HasValue || !_access.TryReadMSR(GraphicsEnergyStatusRegister, out var value))
            {
                _previousEnergy = null;

                return null;
            }

            var current   = (uint)value;
            var timestamp = _access.GetTimestampSeconds();
            var previous  = _previousEnergy;

            _previousEnergy = new IntelCometLakeGpuCounterSample(current, timestamp);

            if (!previous.HasValue || timestamp <= previous.Value.Timestamp)
            {
                return null;
            }

            // PP1 energy wraps at 32 bits, so unsigned subtraction yields the elapsed counter units.
            var delta = unchecked(current - (uint)previous.Value.Count);

            return delta * _energyUnitJoules.Value / (timestamp - previous.Value.Timestamp);
        }

        /// <summary>
        /// Calculates the fraction of the sample interval counted as graphics activity by a register.
        /// </summary>
        /// <param name="offset">The active-cycle counter's MCHBAR offset.</param>
        /// <param name="previousSample">The baseline that receives the current successful sample.</param>
        /// <returns>Average utilization in percent, or null until a valid interval exists.</returns>
        private double? ReadActivity(uint offset, ref IntelCometLakeGpuCounterSample? previousSample)
        {
            if (!_access.TryReadMCHBAR(offset, sizeof(ulong), out var current) || current == ulong.MaxValue)
            {
                previousSample = null;

                return null;
            }

            var timestamp  = _access.GetTimestampSeconds();
            var previous   = previousSample;
            previousSample = new IntelCometLakeGpuCounterSample(current, timestamp);

            if (!previous.HasValue || timestamp <= previous.Value.Timestamp || current < previous.Value.Count)
            {
                return null;
            }

            // Convert the active-cycle delta into the fraction of the elapsed sampling interval.
            var percentage = (current - previous.Value.Count) * 100.0 / (ActivityFrequencyHz * (timestamp - previous.Value.Timestamp));

            return Math.Min(percentage, 100.0);
        }

        #endregion
    }
}
