// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Provides the JEP106 manufacturer entry implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class JEP106ManufacturerEntry
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JEP106ManufacturerEntry"/> class.
        /// </summary>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="number">The processor number within its group.</param>
        /// <param name="code">The code used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        public JEP106ManufacturerEntry(int bank, int number, byte code, string name)
        {
            Bank   = bank;
            Number = number;
            Code   = code;
            Name   = name;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the bank.
        /// </summary>
        public int Bank { get; }

        /// <summary>
        /// Gets the number.
        /// </summary>
        public int Number { get; }

        /// <summary>
        /// Gets the code.
        /// </summary>
        public byte Code { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        #endregion
    }
}
