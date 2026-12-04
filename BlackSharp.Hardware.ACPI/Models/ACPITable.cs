// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Models
{
    /// <summary>
    /// Contains one raw ACPI table obtained from the current operating system.
    /// </summary>
    public sealed class ACPITable
    {
        #region Constructor

        /// <summary>
        /// Initializes a table with its source name and unmodified binary contents.
        /// </summary>
        /// <param name="name">The operating-system name identifying this table instance.</param>
        /// <param name="signature">The four-character signature stored in the table.</param>
        /// <param name="data">The complete binary table.</param>
        internal ACPITable(string name, string signature, byte[] data)
        {
            Name      = name         ?? throw new ArgumentNullException(nameof(name));
            Signature = signature    ?? throw new ArgumentNullException(nameof(signature));
            _data     = data == null ?  throw new ArgumentNullException(nameof(data)) : (byte[])data.Clone();
        }

        #endregion

        #region Fields

        private readonly byte[] _data;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the operating-system name identifying this table instance.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the four-character ACPI signature stored in the table.
        /// </summary>
        public string Signature { get; }

        /// <summary>
        /// Gets a copy of the complete, unmodified binary table.
        /// </summary>
        public byte[] Data => (byte[])_data.Clone();

        #endregion
    }
}
