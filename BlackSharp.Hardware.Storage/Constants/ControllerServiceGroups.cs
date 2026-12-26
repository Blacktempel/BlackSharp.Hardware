// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the controller service groups implementation used by the hardware monitoring system.
    /// </summary>
    internal static class ControllerServiceGroups
    {
        #region Fields

        /// <summary>
        /// Stores the known NVMe controller services entries used by this component.
        /// </summary>
        public static readonly string[] NvmeControllerServices =
        {
            ControllerServiceNames.StorNvme,
            ControllerServiceNames.Nvme,
            ControllerServiceNames.Nvme2K,
            ControllerServiceNames.IaNvme,
            ControllerServiceNames.MtInvme,
            ControllerServiceNames.SecNvme,
            ControllerServiceNames.Solidnvm
        };

        /// <summary>
        /// Stores the known Intel rst controller services entries used by this component.
        /// </summary>
        public static readonly string[] IntelRstControllerServices =
        {
            ControllerServiceNames.IaStorA,
            ControllerServiceNames.IaStorAC,
            ControllerServiceNames.IaStorAV,
            ControllerServiceNames.IaStorAVC,
            ControllerServiceNames.IaStorVD
        };

        /// <summary>
        /// Stores the known Intel raid probe services entries used by this component.
        /// </summary>
        public static readonly string[] IntelRaidProbeServices =
        {
            ControllerServiceNames.IaVroc,
            ControllerServiceNames.IaStorAC,
            ControllerServiceNames.IaStorAVC,
            ControllerServiceNames.IaStorVD
        };

        /// <summary>
        /// Stores the known rocket raid controller services entries used by this component.
        /// </summary>
        public static readonly string[] RocketRaidControllerServices =
        {
            ControllerServiceNames.HptIoP,
            ControllerServiceNames.HptMv,
            ControllerServiceNames.Hpt3xx,
            ControllerServiceNames.Rr62x,
            ControllerServiceNames.Rr64x,
            ControllerServiceNames.Rr24xx,
            ControllerServiceNames.Rr26xx,
            ControllerServiceNames.RsNvme
        };

        /// <summary>
        /// Stores the known mega raid controller services entries used by this component.
        /// </summary>
        public static readonly string[] MegaRaidControllerServices =
        {
            ControllerServiceNames.MegaSas,
            ControllerServiceNames.MegaSas2,
            ControllerServiceNames.MegaSas2i,
            ControllerServiceNames.MegaSas35,
            ControllerServiceNames.MegaSas35i,
            ControllerServiceNames.PercSas,
            ControllerServiceNames.PercSas2,
            ControllerServiceNames.PercSas3
        };

        /// <summary>
        /// Stores the known USB mass storage services entries used by this component.
        /// </summary>
        public static readonly string[] UsbMassStorageServices =
        {
            ControllerServiceNames.UaspStor,
            ControllerServiceNames.UsbStor,
            ControllerServiceNames.AsusStpt
        };

        /// <summary>
        /// Stores the known USB mass storage services with trailing variant entries used by this component.
        /// </summary>
        public static readonly string[] UsbMassStorageServicesWithTrailingVariant =
        {
            ControllerServiceNames.UaspStor,
            ControllerServiceNames.UsbStor,
            ControllerServiceNames.UsbStorWithTrailingSpace,
            ControllerServiceNames.AsusStpt
        };

        /// <summary>
        /// Stores the known sd controller services entries used by this component.
        /// </summary>
        public static readonly string[] SdControllerServices =
        {
            ControllerServiceNames.RtsUer,
            ControllerServiceNames.SdStor
        };

        /// <summary>
        /// Stores the known SAS service prefixes entries used by this component.
        /// </summary>
        public static readonly string[] SasServicePrefixes =
        {
            ControllerServiceNames.LsiSas,
            ControllerServiceNames.ItSas35
        };

        /// <summary>
        /// Stores the known ahci controller services entries used by this component.
        /// </summary>
        public static readonly string[] AhciControllerServices =
        {
            ControllerServiceNames.Storahci
        };

        /// <summary>
        /// Stores the known AMD SATA controller services entries used by this component.
        /// </summary>
        public static readonly string[] AmdSataControllerServices =
        {
            ControllerServiceNames.AmdSata,
            ControllerServiceNames.AmdSataAlt
        };

        /// <summary>
        /// Stores the known extended lsi SAS service names entries used by this component.
        /// </summary>
        public static readonly string[] ExtendedLsiSasServiceNames =
        {
            ControllerServiceNames.MegaSas,
            ControllerServiceNames.MegaSas2,
            ControllerServiceNames.MegaSas2i,
            ControllerServiceNames.MegaSas35,
            ControllerServiceNames.MegaSas35i,
            ControllerServiceNames.LsiSas,
            ControllerServiceNames.LsiSas2,
            ControllerServiceNames.LsiSas2i,
            ControllerServiceNames.LsiSas3,
            ControllerServiceNames.LsiSas3i
        };

        /// <summary>
        /// Stores the known extended it SAS 35 service names entries used by this component.
        /// </summary>
        public static readonly string[] ExtendedItSas35ServiceNames =
        {
            ControllerServiceNames.ItSas35,
            ControllerServiceNames.ItSas35i
        };

        #endregion
    }
}
