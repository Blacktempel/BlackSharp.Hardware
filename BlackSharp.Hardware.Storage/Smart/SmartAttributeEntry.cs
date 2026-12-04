// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Represents a SMART attribute entry.
    /// </summary>
    public sealed class SmartAttributeEntry : IEquatable<SmartAttributeEntry>
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SmartAttributeEntry"/> class.
        /// </summary>
        public SmartAttributeEntry()
        {
            AttributeKey = string.Empty;
            _name        = string.Empty;
        }

        #endregion

        #region Fields

        private string                 _name;
        private SmartAttributeProfile? _nameProfile;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the id.
        /// </summary>
        public byte ID { get; set; }

        /// <summary>
        /// Gets or sets the status flags.
        /// </summary>
        public ushort StatusFlags { get; set; }

        /// <summary>
        /// Gets or sets the current value.
        /// </summary>
        public byte CurrentValue { get; set; }

        /// <summary>
        /// Gets or sets the worst value.
        /// </summary>
        public byte WorstValue { get; set; }

        /// <summary>
        /// Gets or sets the raw value.
        /// </summary>
        public ulong RawValue { get; set; }

        /// <summary>
        /// Gets or sets the threshold value.
        /// </summary>
        public byte ThresholdValue { get; set; }

        /// <summary>
        /// Gets or sets the attribute key.
        /// </summary>
        public string AttributeKey { get; set; }

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name
        {
            get
            {
                return _nameProfile.HasValue
                     ? SmartAttributeCatalog.GetDisplayName(_nameProfile.Value, ID, Storage.GetTextProvider())
                     : _name;
            }
            set
            {
                _name        = value ?? string.Empty;
                _nameProfile = null;
            }
        }

        /// <summary>
        /// Gets the resource text key for the attribute name.
        /// </summary>
        public string TextKey
        {
            get
            {
                return SmartTextKeys.GetAttributeNameKey(AttributeKey);
            }
        }

        #endregion

        #region Operators

        /// <summary>
        /// Determines whether two <see cref="SmartAttributeEntry"/> values are equal.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator ==(SmartAttributeEntry left, SmartAttributeEntry right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left is null || right is null)
            {
                return false;
            }

            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two <see cref="SmartAttributeEntry"/> values are different.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator !=(SmartAttributeEntry left, SmartAttributeEntry right)
        {
            return !(left == right);
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return Equals(obj as SmartAttributeEntry);
        }

        /// <inheritdoc/>
        public bool Equals(SmartAttributeEntry other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return ID == other.ID
                && string.Equals(TextKey, other.TextKey, StringComparison.Ordinal);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            unchecked
            {
                int hashCode = 17;

                hashCode = (hashCode * 31) + ID.GetHashCode();
                hashCode = (hashCode * 31) + (TextKey != null ? StringComparer.Ordinal.GetHashCode(TextKey) : 0);

                return hashCode;
            }
        }

        /// <summary>
        /// Gets the display name.
        /// </summary>
        /// <returns>The get display name.</returns>
        public string GetDisplayName()
        {
            return GetDisplayName(Storage.ResourceCulture);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Copies name metadata from the supplied source object.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        internal void CopyNameMetadataFrom(SmartAttributeEntry source)
        {
            if (source == null)
            {
                _name        = string.Empty;
                _nameProfile = null;

                return;
            }

            _name        = source._name;
            _nameProfile = source._nameProfile;
        }

        /// <summary>
        /// Retrieves display name.
        /// </summary>
        /// <param name="culture">The culture used by the operation.</param>
        /// <returns>The requested display name.</returns>
        internal string GetDisplayName(CultureInfo culture)
        {
            var name = _nameProfile.HasValue
                ? SmartAttributeCatalog.GetDisplayName(_nameProfile.Value, ID, Storage.GetTextProvider(culture))
                : _name;

            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            return SmartAttributeCatalog.BuildUnknownAttributeName(ID);
        }

        /// <summary>
        /// Updates canonical name.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        internal void SetCanonicalName(SmartAttributeProfile profile)
        {
            _name        = string.Empty;
            _nameProfile = profile;
        }

        #endregion
    }
}
