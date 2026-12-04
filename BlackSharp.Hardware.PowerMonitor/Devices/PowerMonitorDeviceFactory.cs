// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Devices
{
    /// <summary>
    /// Creates power monitor device instances from the available platform data.
    /// </summary>
    internal sealed class PowerMonitorDeviceFactory : IPowerMonitorDeviceFactory
    {
        #region Public

        /// <inheritdoc/>
        public IPowerMonitorDevice Create(HIDDevice device, PowerMonitorHardwareProviderOptions options)
        {
            return AquaComputerAmpinelDevice.IsSupported(device)
                 ? new AquaComputerAmpinelDevice(device, options)
                 : null;
        }

        /// <inheritdoc/>
        public IPowerMonitorDevice Create(SerialDeviceInfo device, PowerMonitorHardwareProviderOptions options)
        {
            if (device == null
             || !PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView(device.HardwareID)
             || !ThermalGrizzlyWireViewProbe.TryIdentify(device, options, out var product))
            {
                return null;
            }

            // The shared USB serial identity is refined by the product code read during probing.
            switch (product)
            {
                case WireViewProduct.Pro2:
                case WireViewProduct.Pro2Noctua:
                    return new ThermalGrizzlyWireViewPro2Device(device, options, product);
                case WireViewProduct.WireView2:
                case WireViewProduct.WireView2Phanteks:
                    return new ThermalGrizzlyWireView2Device(device, options, product);
                default:
                    return null;
            }
        }

        #endregion
    }
}
