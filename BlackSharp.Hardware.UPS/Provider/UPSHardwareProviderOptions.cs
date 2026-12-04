// SPDX-License-Identifier: MPL-2.0

using System.Net;

namespace BlackSharp.Hardware.UPS.Provider
{
    /// <summary>
    /// Configures read-only discovery of UPS devices exposed by a Network UPS Tools server.
    /// </summary>
    public sealed class UPSHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the NUT server host. The default only contacts the local machine.
        /// </summary>
        public string Host { get; set; } = IPAddress.Loopback.ToString();

        /// <summary>
        /// Gets or sets the NUT server TCP port.
        /// </summary>
        public int Port { get; set; } = 3493;

        /// <summary>
        /// Gets or sets the total NUT query time for one discovery or refresh pass in milliseconds.
        /// </summary>
        public int TimeoutMilliseconds { get; set; } = 500;

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Creates an independent copy for use by a provider.
        /// </summary>
        /// <returns>The copied options.</returns>
        internal UPSHardwareProviderOptions Clone()
        {
            return new UPSHardwareProviderOptions
            {
                Host                = Host,
                Port                = Port,
                TimeoutMilliseconds = TimeoutMilliseconds,
                LogFilePath         = LogFilePath,
            };
        }

        #endregion
    }
}
