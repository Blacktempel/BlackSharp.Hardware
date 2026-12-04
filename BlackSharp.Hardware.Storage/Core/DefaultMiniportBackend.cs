// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the default miniport backend implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DefaultMiniportBackend : IOptionalMiniportBackend
    {
        #region Public

        /// <inheritdoc/>
        public bool TryProbeCsmi(StorageDevice device, IStorageIoControl ioControl)
        {
            return CsmiProbe.TryPopulateDriverInfo(device, ioControl);
        }

        /// <inheritdoc/>
        public bool TryProbeIntelRaid(StorageDevice device, IStorageIoControl ioControl)
        {
            return IntelNvmeProbe.TryPopulateIntelNvmeData(device, ioControl);
        }

        #endregion
    }
}
