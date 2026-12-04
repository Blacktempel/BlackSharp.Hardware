// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using BlackSharp.Hardware.SMBIOS.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Provides the SMBIOS structure field implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SMBIOSStructureField
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSStructureField"/> class.
        /// </summary>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="value">The value to use for SMBIOS structure field.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        /// <param name="nameArguments">The name arguments used by the operation.</param>
        internal SMBIOSStructureField(
            SMBIOSFieldNameKey nameKey,
            int offset,
            int length,
            SMBIOSStructureFieldKind fieldKind,
            string value,
            string rawValue,
            SMBIOSVersion minimumVersion,
            params object[] nameArguments)
        {
            _nameKey       = nameKey;
            _nameArguments = nameArguments ?? Array.Empty<object>();

            InvariantName  = SMBIOSTextTranslation.GetInvariantText(nameKey, _nameArguments);
            Offset         = offset;
            Length         = length;
            FieldKind      = fieldKind;
            Value          = value    ?? string.Empty;
            RawValue       = rawValue ?? string.Empty;
            MinimumVersion = minimumVersion;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSStructureField"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="fieldKind">The field kind used by the operation.</param>
        /// <param name="value">The value to use for SMBIOS structure field.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="minimumVersion">The minimum version used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is invalid.</exception>
        public SMBIOSStructureField(
            string name,
            int offset,
            int length,
            SMBIOSStructureFieldKind fieldKind,
            string value,
            string rawValue,
            SMBIOSVersion minimumVersion)
        {
            _nameArguments = Array.Empty<object>();

            InvariantName = string.IsNullOrWhiteSpace(name)
                ? throw new ArgumentException("The field name must not be empty.", nameof(name))
                : name;

            Offset         = offset;
            Length         = length;
            FieldKind      = fieldKind;
            Value          = value    ?? string.Empty;
            RawValue       = rawValue ?? string.Empty;
            MinimumVersion = minimumVersion;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known name arguments entries used by this component.
        /// </summary>
        private readonly object[]            _nameArguments;
        private readonly SMBIOSFieldNameKey? _nameKey;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the field kind.
        /// </summary>
        public SMBIOSStructureFieldKind FieldKind      { get; }

        /// <summary>
        /// Gets the invariant name.
        /// </summary>
        public string                   InvariantName  { get; }

        /// <summary>
        /// Gets the length.
        /// </summary>
        public int                      Length         { get; }

        /// <summary>
        /// Gets the minimum version.
        /// </summary>
        public SMBIOSVersion            MinimumVersion { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string                   Name           => _nameKey.HasValue
            ? SMBIOSTextTranslation.GetText(_nameKey.Value, _nameArguments)
            : InvariantName;

        /// <summary>
        /// Gets the offset.
        /// </summary>
        public int                      Offset         { get; }

        /// <summary>
        /// Gets the raw value.
        /// </summary>
        public string                   RawValue       { get; }

        /// <summary>
        /// Gets the value.
        /// </summary>
        public string                   Value          { get; }

        /// <summary>
        /// Gets the name key.
        /// </summary>
        internal SMBIOSFieldNameKey? NameKey => _nameKey;

        #endregion

        #region Public

        /// <summary>
        /// Formats offset.
        /// </summary>
        /// <returns>The formatted offset text.</returns>
        public string FormatOffset()
        {
            return Offset < 0
                 ? string.Empty
                 : "0x" + Offset.ToString("X2", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
