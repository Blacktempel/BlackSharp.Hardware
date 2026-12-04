// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Protocols.AquaComputer;
using BlackSharp.Hardware.Cooler.Protocols.Arctic;
using BlackSharp.Hardware.Cooler.Protocols.Asetek;
using BlackSharp.Hardware.Cooler.Protocols.Asus;
using BlackSharp.Hardware.Cooler.Protocols.Corsair;
using BlackSharp.Hardware.Cooler.Protocols.EK;
using BlackSharp.Hardware.Cooler.Protocols.FanPico;
using BlackSharp.Hardware.Cooler.Protocols.Gigabyte;
using BlackSharp.Hardware.Cooler.Protocols.LianLi;
using BlackSharp.Hardware.Cooler.Protocols.MSI;
using BlackSharp.Hardware.Cooler.Protocols.Nzxt;
using BlackSharp.Hardware.Cooler.Protocols.Razer;
using BlackSharp.Hardware.Cooler.Protocols.Thermaltake;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Creates cooler device instances from the available platform data.
    /// </summary>
    internal static class CoolerDeviceFactory
    {
        #region Public

        /// <summary>
        /// Processes create for the cooler device component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public static ICoolerDevice Create(HIDDevice device, CoolerHardwareProviderOptions options)
        {
            if (device == null)
            {
                return null;
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.IncludeMSICoreLiquidDevices
             && MSICoreLiquidDevice.TryCreate(device, options, out var msiDevice))
            {
                return msiDevice;
            }

            if (options.IncludeAsetekDevices
             && AsetekHydroDevice.TryCreate(device, options, out var asetekDevice))
            {
                return asetekDevice;
            }

            if (options.IncludeGenericControllerDevices
             && ThermaltakeRiingPlusDevice.IsSupported(device))
            {
                return new ThermaltakeRiingPlusDevice(device, options);
            }

            if (options.IncludeGenericControllerDevices
             && LianLiUNIDevice.IsSupported(device))
            {
                return new LianLiUNIDevice(device, options);
            }

            if (options.IncludeGenericControllerDevices
             && AsusRyujinIIIDevice.IsSupported(device))
            {
                return new AsusRyujinIIIDevice(device, options);
            }

            if (options.IncludeNZXTDevices
             && NZXTControlHubDevice.IsSupported(device))
            {
                return new NZXTControlHubDevice(device, options);
            }

            if (options.IncludeNZXTDevices
             && NZXTKrakenV2Device.IsSupported(device))
            {
                return new NZXTKrakenV2Device(device, options);
            }

            if (options.IncludeNZXTDevices
             && NZXTKrakenV3Device.IsSupported(device))
            {
                return new NZXTKrakenV3Device(device, options);
            }

            if (options.IncludeNZXTDevices
             && NZXTGridV3Device.IsSupported(device))
            {
                return new NZXTGridV3Device(device, options);
            }

            if (options.IncludeCorsairDevices
             && CorsairCommanderCoreDevice.IsSupported(device))
            {
                return new CorsairCommanderCoreDevice(device, options);
            }

            if (options.IncludeCorsairDevices
             && CorsairPlatinumDevice.IsSupported(device))
            {
                return new CorsairPlatinumDevice(device, options);
            }

            if (options.IncludeCorsairDevices
             && CorsairCommanderProDevice.IsSupported(device))
            {
                return new CorsairCommanderProDevice(device, options);
            }

            if (options.IncludeGenericControllerDevices
             && GigabyteWaterforceXDevice.IsSupported(device))
            {
                return new GigabyteWaterforceXDevice(device, options);
            }

            if (options.IncludeGenericControllerDevices
             && RazerLaptopCoolingPadDevice.IsSupported(device))
            {
                return new RazerLaptopCoolingPadDevice(device, options);
            }

            if (options.IncludeGenericControllerDevices
             && RazerPWMFanControllerDevice.IsSupported(device))
            {
                return new RazerPWMFanControllerDevice(device, options);
            }

            if (options.IncludeGenericControllerDevices
             && ArcticFanControllerDevice.IsSupported(device))
            {
                return new ArcticFanControllerDevice(device, options);
            }

            if (options.IncludeAquaComputerDevices)
            {
                switch (device.VendorID)
                {
                    case AquaComputerDevice.VendorID:
                    {
                        switch (device.ProductID)
                        {
                            case AquaComputerD5NextDevice.ProductID:
                                return new AquaComputerD5NextDevice(device, options);
                            case AquaComputerHighFlowNextDevice.ProductID:
                                return new AquaComputerHighFlowNextDevice(device, options);
                            case AquaComputerQuadroDevice.ProductID:
                                return new AquaComputerQuadroDevice(device, options);
                            case AquaComputerOctoDevice.ProductID:
                                return new AquaComputerOctoDevice(device, options);
                            case AquaComputerAquastreamXTDevice.ProductID:
                                return new AquaComputerAquastreamXTDevice(device, options);
                            case AquaComputerAquastreamUltimateDevice.ProductID:
                                return new AquaComputerAquastreamUltimateDevice(device, options);
                            case AquaComputerMPSDevice.ProductID:
                                return new AquaComputerMPSDevice(device, options);
                            case AquaComputerFarbwerkDevice.ProductID:
                                return new AquaComputerFarbwerkDevice(device, options);
                            case AquaComputerFarbwerk360Device.ProductID:
                                return new AquaComputerFarbwerk360Device(device, options);
                            case AquaComputerLeakShieldDevice.ProductID:
                                return new AquaComputerLeakShieldDevice(device, options);
                        }

                    } break;
                }
            }

            // No supported HID protocol profile matched this device identity.
            return null;
        }

        /// <summary>
        /// Processes create for the cooler device component.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public static ICoolerDevice Create(SerialDeviceInfo deviceInfo, CoolerHardwareProviderOptions options)
        {
            if (deviceInfo == null)
            {
                return null;
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (options.IncludeEKDevices
             && EKLoopControlDevice.IsSupported(deviceInfo))
            {
                return new EKLoopControlDevice(deviceInfo, options);
            }

            if (options.IncludeGenericControllerDevices
             && FanPicoDevice.IsCandidate(deviceInfo, options.FanPicoPortName))
            {
                return new FanPicoDevice(deviceInfo, options);
            }

            return null;
        }

        #endregion
    }
}
