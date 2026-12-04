// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Represents SMBIOS version data.
    /// </summary>
    public readonly struct SMBIOSVersion : IComparable<SMBIOSVersion>, IEquatable<SMBIOSVersion>
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSVersion"/> class.
        /// </summary>
        /// <param name="major">The major used by the operation.</param>
        /// <param name="minor">The minor used by the operation.</param>
        public SMBIOSVersion(byte major, byte minor)
        {
            Major = major;
            Minor = minor;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Carries the empty value exchanged with the native API.
        /// </summary>
        public static readonly SMBIOSVersion Empty = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the major.
        /// </summary>
        public byte Major { get; }

        /// <summary>
        /// Gets the minor.
        /// </summary>
        public byte Minor { get; }

        /// <summary>
        /// Gets a value indicating whether the empty condition is present.
        /// </summary>
        public bool IsEmpty => Major == 0 && Minor == 0;

        /// <summary>
        /// Gets a value indicating whether the legacy condition is present.
        /// </summary>
        public bool IsLegacy => Major == 2;

        #endregion

        #region Operators

        /// <summary>
        /// Determines whether two <see cref="SMBIOSVersion"/> values are equal.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator ==(SMBIOSVersion left, SMBIOSVersion right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two <see cref="SMBIOSVersion"/> values are different.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator !=(SMBIOSVersion left, SMBIOSVersion right)
        {
            return !left.Equals(right);
        }

        /// <summary>
        /// Determines whether the left <see cref="SMBIOSVersion"/> value is less than the right value.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator <(SMBIOSVersion left, SMBIOSVersion right)
        {
            return left.CompareTo(right) < 0;
        }

        /// <summary>
        /// Determines whether the left <see cref="SMBIOSVersion"/> value is less than or equal to the right value.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator <=(SMBIOSVersion left, SMBIOSVersion right)
        {
            return left.CompareTo(right) <= 0;
        }

        /// <summary>
        /// Determines whether the left <see cref="SMBIOSVersion"/> value is greater than the right value.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator >(SMBIOSVersion left, SMBIOSVersion right)
        {
            return left.CompareTo(right) > 0;
        }

        /// <summary>
        /// Determines whether the left <see cref="SMBIOSVersion"/> value is greater than or equal to the right value.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool operator >=(SMBIOSVersion left, SMBIOSVersion right)
        {
            return left.CompareTo(right) >= 0;
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public int CompareTo(SMBIOSVersion other)
        {
            var result = Major.CompareTo(other.Major);

            return result != 0 ? result : Minor.CompareTo(other.Minor);
        }

        /// <inheritdoc/>
        public bool Equals(SMBIOSVersion other)
        {
            return Major == other.Major && Minor == other.Minor;
        }

        /// <inheritdoc/>
        public override bool Equals(object obj)
        {
            return obj is SMBIOSVersion other && Equals(other);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return Major << 8 | Minor;
        }

        /// <summary>
        /// Determines whether at least.
        /// </summary>
        /// <param name="major">The major used by the operation.</param>
        /// <param name="minor">The minor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool IsAtLeast(byte major, byte minor)
        {
            return CompareTo(new SMBIOSVersion(major, minor)) >= 0;
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}.{1}", Major, Minor);
        }

        #endregion
    }
}
