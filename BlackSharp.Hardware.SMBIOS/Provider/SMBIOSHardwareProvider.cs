// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.SMBIOS.Models;
using BlackSharp.Hardware.SMBIOS.Reader;

namespace BlackSharp.Hardware.SMBIOS.Provider
{
    /// <summary>
    /// Provides SMBIOS hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class SMBIOSHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSHardwareProvider"/> class.
        /// </summary>
        public SMBIOSHardwareProvider()
            : this(SMBIOSReaderFactory.Instance)
        {
        }

        /// <summary>
        /// Initializes the provider with diagnostic-file options.
        /// </summary>
        /// <param name="options">The provider options.</param>
        public SMBIOSHardwareProvider(SMBIOSHardwareProviderOptions options)
            : this(SMBIOSReaderFactory.Instance, options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSHardwareProvider"/> class.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="reader"/> is <see langword="null"/>.
        /// </exception>
        internal SMBIOSHardwareProvider(ISMBIOSReader reader)
            : this(reader, null)
        {
        }

        /// <summary>
        /// Initializes the provider with a reader and diagnostic-file options.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="options">The provider options.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="reader"/> is <see langword="null"/>.
        /// </exception>
        internal SMBIOSHardwareProvider(ISMBIOSReader reader, SMBIOSHardwareProviderOptions options)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));

            if (options != null)
            {
                HardwareAssemblyLog<SMBIOSHardwareProvider>.ConfigureFilePath(options.LogFilePath);
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly ISMBIOSReader _reader;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var data = _reader.GetSMBIOSData();

            if (data == null || data.IsEmpty)
            {
                return Array.Empty<IHardware>();
            }

            return new IHardware[] { new SMBIOSHardware(data) };
        }

        #endregion
    }
}
