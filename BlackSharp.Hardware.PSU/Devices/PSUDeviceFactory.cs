// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Protocols;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Creates PSU device instances from the available platform data.
    /// </summary>
    internal static class PSUDeviceFactory
    {
        #region Fields

        /// <summary>
        /// Stores the known Corsair product IDs entries used by this component.
        /// </summary>
        private static readonly int[] s_corsairProductIDs =
        {
            PSUUSBProductIDs.CorsairHX550i,
            PSUUSBProductIDs.CorsairHX650i,
            PSUUSBProductIDs.CorsairHX750i,
            PSUUSBProductIDs.CorsairHX850i,
            PSUUSBProductIDs.CorsairHX1000i,
            PSUUSBProductIDs.CorsairHX1200i,
            PSUUSBProductIDs.CorsairRM550i,
            PSUUSBProductIDs.CorsairRM650i,
            PSUUSBProductIDs.CorsairRM750i,
            PSUUSBProductIDs.CorsairRM850i,
            PSUUSBProductIDs.CorsairRM1000i,
            PSUUSBProductIDs.CorsairHX1000i2023,
            PSUUSBProductIDs.CorsairHX1500i,
            PSUUSBProductIDs.CorsairHX1200i2023,
            PSUUSBProductIDs.CorsairHX1200i2025,
        };

        /// <summary>
        /// Stores the known Cooler Master legacy-protocol product IDs used by this component.
        /// </summary>
        private static readonly int[] s_coolerMasterLegacyProductIDs =
        {
            PSUUSBProductIDs.CoolerMasterMasterWatt1200,
            PSUUSBProductIDs.CoolerMasterV550GoldIMulti,
            PSUUSBProductIDs.CoolerMasterV650GoldIMulti,
            PSUUSBProductIDs.CoolerMasterV750GoldIMulti,
            PSUUSBProductIDs.CoolerMasterV850GoldIMulti,
            PSUUSBProductIDs.CoolerMasterV550GoldI12VO,
            PSUUSBProductIDs.CoolerMasterV650GoldI12VO,
            PSUUSBProductIDs.CoolerMasterV750GoldI12VO,
            PSUUSBProductIDs.CoolerMasterV850GoldI12VO,
            PSUUSBProductIDs.CoolerMasterV650PlatinumI12VO,
            PSUUSBProductIDs.CoolerMasterV750PlatinumI12VO,
            PSUUSBProductIDs.CoolerMasterV850PlatinumI12VO,
        };

        /// <summary>
        /// Stores the known Cooler Master X-series product IDs entries used by this component.
        /// </summary>
        private static readonly int[] s_coolerMasterXProductIDs =
        {
            PSUUSBProductIDs.CoolerMasterXSilentEdgePlatinum850,
            PSUUSBProductIDs.CoolerMasterXSeriesVariant1,
            PSUUSBProductIDs.CoolerMasterFanless1300OrXSilentMaxPlatinum1300,
            PSUUSBProductIDs.CoolerMasterXSeriesVariant2,
            PSUUSBProductIDs.CoolerMasterXSilent1100,
            PSUUSBProductIDs.CoolerMasterXSeriesVariant3,
            PSUUSBProductIDs.CoolerMasterXMightyPlatinum2000,
            PSUUSBProductIDs.CoolerMasterXSeriesVariant4,
        };

        /// <summary>
        /// Stores the known MSI product IDs entries used by this component.
        /// </summary>
        private static readonly int[] s_msiProductIDs =
        {
            PSUUSBProductIDs.MSIMEGAI1300P,
            PSUUSBProductIDs.MSIMEGVariant1,
            PSUUSBProductIDs.MSIMEGVariant2,
            PSUUSBProductIDs.MSIMEGVariant3,
            PSUUSBProductIDs.MSIMEGAI1000P,
        };

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the PSU device component.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IPSUDevice Create(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
        {
            if (deviceInfo == null)
            {
                return null;
            }

            // Match exact USB VID/PID pairs before applying any family-level protocol detection;
            // visually similar PSU generations can use incompatible command sets.
            if (deviceInfo.VendorID == PSUUSBVendorIDs.ThermaltakeDPSController
             && deviceInfo.ProductID == PSUUSBProductIDs.ThermaltakeDPSPSUController)
            {
                return new ThermaltakeDPSPSUDevice(deviceInfo, options);
            }

            if (deviceInfo.VendorID == PSUUSBVendorIDs.MicrochipTechnology
             && deviceInfo.ProductID == PSUUSBProductIDs.EnermaxHIDPSUController)
            {
                return new EnermaxPSUDevice(deviceInfo, options);
            }

            if (deviceInfo.VendorID == PSUUSBVendorIDs.Gigabyte
             && deviceInfo.ProductID == PSUUSBProductIDs.GigabyteHIDPSUController)
            {
                return new GigabytePSUDevice(deviceInfo, options);
            }

            if (deviceInfo.VendorID == PSUUSBVendorIDs.Corsair
             && Contains(s_corsairProductIDs, deviceInfo.ProductID))
            {
                return new CorsairRMiPSUDevice(deviceInfo, options);
            }

            if (deviceInfo.VendorID == PSUUSBVendorIDs.MSI
             && Contains(s_msiProductIDs, deviceInfo.ProductID))
            {
                return new MSIPSUDevice(deviceInfo, options);
            }

            if (deviceInfo.VendorID == PSUUSBVendorIDs.CoolerMaster)
            {
                if (CoolerMasterXGPlusPSUDevice.IsSupported(
                    deviceInfo.VendorID,
                    deviceInfo.ProductID,
                    deviceInfo.MaximumInputReportLength,
                    deviceInfo.MaximumOutputReportLength,
                    deviceInfo.InterfaceNumber))
                {
                    return new CoolerMasterXGPlusPSUDevice(deviceInfo, options);
                }

                if (Contains(s_coolerMasterLegacyProductIDs, deviceInfo.ProductID))
                {
                    return new CoolerMasterPSUDevice(deviceInfo, options);
                }

                if (Contains(s_coolerMasterXProductIDs, deviceInfo.ProductID))
                {
                    return new CoolerMasterXPSUDevice(deviceInfo, options);
                }
            }

            return null;
        }

        /// <summary>
        /// Processes create for the PSU device component.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IPSUDevice Create(USBXpressDeviceInfo deviceInfo, PSUHardwareProviderOptions options)
        {
            if (CorsairLinkUSBXpressPSUDevice.IsSupported(deviceInfo))
            {
                return new CorsairLinkUSBXpressPSUDevice(deviceInfo, options);
            }

            return null;
        }

        /// <summary>
        /// Processes create for the PSU device component.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IPSUDevice Create(SerialDeviceInfo deviceInfo, PSUHardwareProviderOptions options)
        {
            if (deviceInfo == null)
            {
                return null;
            }

            if (PSUSerialHardwareIDs.IsHighSpeedSerial(deviceInfo.HardwareID))
            {
                return new HighSpeedSerialPSUDevice(deviceInfo, options);
            }

            return null;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes contains for the PSU device component.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="value">The value to use for contains.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool Contains(int[] values, int value)
        {
            for (int i = 0; i < values.Length; ++i)
            {
                if (values[i] == value)
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
