// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly
{
    /// <summary>
    /// Provides support for WireView II and WireView II Phanteks Edition devices.
    /// </summary>
    internal sealed class ThermalGrizzlyWireView2Device : ThermalGrizzlyWireViewDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a WireView II product variant.
        /// </summary>
        /// <param name="deviceInfo">The serial device information.</param>
        /// <param name="options">The provider options.</param>
        /// <param name="product">The detected WireView II product variant.</param>
        public ThermalGrizzlyWireView2Device(
            SerialDeviceInfo deviceInfo,
            PowerMonitorHardwareProviderOptions options,
            WireViewProduct product)
            : base(
                deviceInfo,
                options,
                GetModelName(product),
                product,
                PowerMonitorProtocol.ThermalGrizzlyWireView2)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// The base model name shared by WireView II variants.
        /// </summary>
        private const string ModelName = "WireView II";

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (SyncRoot)
            {
                ClearSensorValues();

                // Request one complete packed frame so no sensor is updated from a partial response.
                if (!TryReadCommand(
                        WireViewCommand.ReadSensorValues,
                        WireViewStructureMarshal.SizeOf<WireView2SensorFrame>(),
                        out var frameBytes))
                {
                    return false;
                }

                return ParseFrame(frameBytes);
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Parses a packed WireView II telemetry response.
        /// </summary>
        /// <param name="frameBytes">The packed response.</param>
        /// <returns><see langword="true"/> when the response has the expected structure; otherwise, <see langword="false"/>.</returns>
        internal bool ParseFrame(byte[] frameBytes)
        {
            if (!WireViewStructureMarshal.TryRead(frameBytes, out WireView2SensorFrame frame)
             || frame.Temperatures == null
             || frame.Temperatures.Length != 2
             || frame.PowerReadings == null
             || frame.PowerReadings.Length != PowerReadingCount)
            {
                return false;
            }

            // Convert the compact protocol units before publishing values through the common sensor model.
            SetSensorValue("InputTemperature"     , frame.Temperatures[0]       /   10.0);
            SetSensorValue("OutputTemperature"    , frame.Temperatures[1]       /   10.0);
            SetSensorValue("InternalSupplyVoltage", frame.InternalSupplyVoltage / 1000.0);

            SetCommonSensorValues(
                frame.PowerReadings,
                frame.TotalPower,
                frame.TotalCurrent,
                frame.AverageVoltage,
                frame.PowerCapability,
                frame.FaultStatus,
                frame.FaultLog);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves the public model name for a WireView II product identifier.
        /// </summary>
        /// <param name="product">The product identifier to resolve.</param>
        /// <returns>The model name associated with <paramref name="product"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="product"/> is not a supported WireView II variant.</exception>
        private static string GetModelName(WireViewProduct product)
        {
            switch (product)
            {
                case WireViewProduct.WireView2:
                    return ModelName;
                case WireViewProduct.WireView2Phanteks:
                    return ModelName + " Phanteks Edition";
                default:
                    throw new ArgumentOutOfRangeException(nameof(product));
            }
        }

        #endregion
    }
}
