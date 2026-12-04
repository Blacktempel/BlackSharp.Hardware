// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Localization;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Provides the SMBIOS hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SMBIOSHardware : IHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSHardware"/> class.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        internal SMBIOSHardware(SMBIOSData data)
        {
            _data                   = data ?? SMBIOSData.Empty;
            _information            = SMBIOSInformationFactory.CreateRootInformation(_data);
            _informationCultureName = HardwareLocalization.CurrentCulture.Name;

            _subHardware = _data.Structures
                .Select(structure => new SMBIOSStructureHardware(_data.Version, structure))
                .Cast<IHardware>()
                .ToArray();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the data state associated with this instance.
        /// </summary>
        private readonly SMBIOSData                 _data;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                     _informationSyncRoot = new();
        private readonly IReadOnlyList<IHardware>   _subHardware;

        /// <summary>
        /// Stores the known information entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareInformation> _information;

        /// <summary>
        /// Stores the information culture name state associated with this instance.
        /// </summary>
        private string                              _informationCultureName;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID   => HardwareIDSegments.SMBIOS;

        /// <inheritdoc/>
        public string Name => "SMBIOS";

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Firmware;

        /// <inheritdoc/>
        public string Manufacturer => GetFirstString(SMBIOSStructureType.PlatformFirmwareInformation, SMBIOSFieldNameKey.FieldVendor);

        /// <inheritdoc/>
        public string Model => "DSP0134 " + _data.Version;

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_informationSyncRoot)
                {
                    var cultureName = HardwareLocalization.CurrentCulture.Name;

                    if (!StringComparer.Ordinal.Equals(_informationCultureName, cultureName))
                    {
                        _information            = SMBIOSInformationFactory.CreateRootInformation(_data);
                        _informationCultureName = cultureName;
                    }

                    return _information;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor>   Sensors     => Array.Empty<ISensor>();

        /// <inheritdoc/>
        public IReadOnlyList<IControl>  Controls    => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => _subHardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves first string.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <param name="fieldNameKey">The field name key used by the operation.</param>
        /// <returns>The requested first string.</returns>
        private string GetFirstString(SMBIOSStructureType structureType, SMBIOSFieldNameKey fieldNameKey)
        {
            // Search every structure of the requested type for the first non-empty matching field.
            foreach (var structure in _data.GetStructures(structureType))
            {
                // Inspect each decoded field in the current structure for the requested name key.
                foreach (var field in structure.GetFields(_data.Version))
                {
                    if (field.FieldKind == SMBIOSStructureFieldKind.String
                     && field.NameKey == fieldNameKey
                     && !string.IsNullOrWhiteSpace(field.Value))
                    {
                        return field.Value;
                    }
                }
            }

            return string.Empty;
        }

        #endregion
    }
}
