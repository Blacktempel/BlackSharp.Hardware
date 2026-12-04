// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SMBIOS.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Provides the SMBIOS structure hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SMBIOSStructureHardware : IHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSStructureHardware"/> class.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="structure">The structure used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="structure"/> is <see langword="null"/>.
        /// </exception>
        internal SMBIOSStructureHardware(SMBIOSVersion version, SMBIOSStructure structure)
        {
            _version   = version;
            _structure = structure ?? throw new ArgumentNullException(nameof(structure));

            _information            = SMBIOSInformationFactory.CreateStructureInformation(_version, _structure);
            _informationCultureName = HardwareLocalization.CurrentCulture.Name;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                     _informationSyncRoot = new();

        /// <summary>
        /// Stores the structure state associated with this instance.
        /// </summary>
        private readonly SMBIOSStructure            _structure;

        /// <summary>
        /// Stores the version state associated with this instance.
        /// </summary>
        private readonly SMBIOSVersion              _version;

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
        public string ID   => HardwareIDUtilities.CombineSegments(HardwareIDSegments.SMBIOS, "Structure", _structure.Handle.ToString("X4", CultureInfo.InvariantCulture));

        /// <inheritdoc/>
        public string Name => SMBIOSTextTranslation.GetText(_structure.StructureType) + " (" + HardwareTextTranslation.GetText(HardwareTextKey.Type) + " " + _structure.Type.ToString(CultureInfo.InvariantCulture) + ")";

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Firmware;

        /// <inheritdoc/>
        public string Manufacturer => string.Empty;

        /// <inheritdoc/>
        public string Model        => SMBIOSTextTranslation.GetText(_structure.StructureType);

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
                        _information            = SMBIOSInformationFactory.CreateStructureInformation(_version, _structure);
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
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
        }

        #endregion
    }
}
