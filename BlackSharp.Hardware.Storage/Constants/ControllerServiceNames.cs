// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the controller service names implementation used by the hardware monitoring system.
    /// </summary>
    internal static class ControllerServiceNames
    {
        #region Fields

        /// <summary>
        /// Defines the fixed stor NVMe value used by this component.
        /// </summary>
        public const string StorNvme = "StorNVMe";

        /// <summary>
        /// Defines the fixed NVMe value used by this component.
        /// </summary>
        public const string Nvme = "NVMe";

        /// <summary>
        /// Defines the fixed NVMe 2 K value used by this component.
        /// </summary>
        public const string Nvme2K = "NVMe2K";

        /// <summary>
        /// Defines the fixed ia NVMe value used by this component.
        /// </summary>
        public const string IaNvme = "IaNVMe";

        /// <summary>
        /// Defines the fixed mt invme value used by this component.
        /// </summary>
        public const string MtInvme = "mtinvme";

        /// <summary>
        /// Defines the fixed sec NVMe value used by this component.
        /// </summary>
        public const string SecNvme = "secnvme";

        /// <summary>
        /// Defines the Solidigm native NVMe driver service used by this component.
        /// </summary>
        public const string Solidnvm = "solidnvm";

        /// <summary>
        /// Defines the fixed ia stor A value used by this component.
        /// </summary>
        public const string IaStorA = "iaStorA";

        /// <summary>
        /// Defines the fixed ia stor AC value used by this component.
        /// </summary>
        public const string IaStorAC = "iaStorAC";

        /// <summary>
        /// Defines the fixed ia stor AV value used by this component.
        /// </summary>
        public const string IaStorAV = "iaStorAV";

        /// <summary>
        /// Defines the fixed ia stor AVC value used by this component.
        /// </summary>
        public const string IaStorAVC = "iaStorAVC";

        /// <summary>
        /// Defines the fixed ia stor VD value used by this component.
        /// </summary>
        public const string IaStorVD = "iaStorVD";

        /// <summary>
        /// Defines the fixed ia vroc value used by this component.
        /// </summary>
        public const string IaVroc = "iaVROC";

        /// <summary>
        /// Defines the stable prefix used when creating ia stor prefix identifiers.
        /// </summary>
        public const string IaStorPrefix = "iaStor";

        /// <summary>
        /// Defines the fixed hpt I/O P value used by this component.
        /// </summary>
        public const string HptIoP = "hptiop";

        /// <summary>
        /// Defines the fixed hpt mv value used by this component.
        /// </summary>
        public const string HptMv = "hptmv";

        /// <summary>
        /// Defines the fixed hpt 3xx value used by this component.
        /// </summary>
        public const string Hpt3xx = "hpt3xx";

        /// <summary>
        /// Defines the fixed rr 6 value used by this component.
        /// </summary>
        public const string Rr62x = "rr62x";

        /// <summary>
        /// Defines the fixed rr 6 value used by this component.
        /// </summary>
        public const string Rr64x = "rr64x";

        /// <summary>
        /// Defines the HighPoint RR2x controller service name.
        /// </summary>
        public const string Rr24xx = "rr24xx";

        /// <summary>
        /// Defines the alternate HighPoint RR2x controller service name.
        /// </summary>
        public const string Rr26xx = "rr26xx";

        /// <summary>
        /// Defines the fixed rs NVMe value used by this component.
        /// </summary>
        public const string RsNvme = "rsnvme";

        /// <summary>
        /// Defines the fixed uasp stor value used by this component.
        /// </summary>
        public const string UaspStor = "UASPStor";

        /// <summary>
        /// Defines the fixed USB stor value used by this component.
        /// </summary>
        public const string UsbStor = "USBSTOR";

        /// <summary>
        /// Defines the fixed USB stor with trailing space value used by this component.
        /// </summary>
        public const string UsbStorWithTrailingSpace = "USBSTOR ";

        /// <summary>
        /// Defines the fixed ASUS stpt value used by this component.
        /// </summary>
        public const string AsusStpt = "ASUSstpt";

        /// <summary>
        /// Defines the fixed rts uer value used by this component.
        /// </summary>
        public const string RtsUer = "rtsuer";

        /// <summary>
        /// Defines the fixed sd stor value used by this component.
        /// </summary>
        public const string SdStor = "sdstor";

        /// <summary>
        /// Defines the fixed mega SAS value used by this component.
        /// </summary>
        public const string MegaSas = "megasas";

        /// <summary>
        /// Defines the fixed mega SAS 2 value used by this component.
        /// </summary>
        public const string MegaSas2 = "megasas2";

        /// <summary>
        /// Defines the fixed mega SAS 2i value used by this component.
        /// </summary>
        public const string MegaSas2i = "MegaSAS2i";

        /// <summary>
        /// Defines the fixed mega SAS 35 value used by this component.
        /// </summary>
        public const string MegaSas35 = "megasas35";

        /// <summary>
        /// Defines the fixed mega SAS 3 value used by this component.
        /// </summary>
        public const string MegaSas35i = "MegaSAS35i";

        /// <summary>
        /// Defines the fixed perc SAS value used by this component.
        /// </summary>
        public const string PercSas = "percsas";

        /// <summary>
        /// Defines the fixed perc SAS 2 value used by this component.
        /// </summary>
        public const string PercSas2 = "percsas2";

        /// <summary>
        /// Defines the fixed perc SAS 3 value used by this component.
        /// </summary>
        public const string PercSas3 = "percsas3";

        /// <summary>
        /// Defines the fixed storahci value used by this component.
        /// </summary>
        public const string Storahci = "storahci";

        /// <summary>
        /// Defines the fixed AMD SATA value used by this component.
        /// </summary>
        public const string AmdSata = "amdsata";

        /// <summary>
        /// Defines the fixed AMD SATA alt value used by this component.
        /// </summary>
        public const string AmdSataAlt = "amd_sata";

        /// <summary>
        /// Defines the fixed lsi SAS value used by this component.
        /// </summary>
        public const string LsiSas = "LSI_SAS";

        /// <summary>
        /// Defines the fixed lsi SAS 2 value used by this component.
        /// </summary>
        public const string LsiSas2 = "LSI_SAS2";

        /// <summary>
        /// Defines the fixed lsi SAS 2i value used by this component.
        /// </summary>
        public const string LsiSas2i = "LSI_SAS2i";

        /// <summary>
        /// Defines the fixed lsi SAS 3 value used by this component.
        /// </summary>
        public const string LsiSas3 = "LSI_SAS3";

        /// <summary>
        /// Defines the fixed lsi SAS 3i value used by this component.
        /// </summary>
        public const string LsiSas3i = "LSI_SAS3i";

        /// <summary>
        /// Defines the fixed it SAS 35 value used by this component.
        /// </summary>
        public const string ItSas35 = "ItSas35";

        /// <summary>
        /// Defines the fixed it SAS 3 value used by this component.
        /// </summary>
        public const string ItSas35i = "ItSas35i";

        #endregion
    }
}
