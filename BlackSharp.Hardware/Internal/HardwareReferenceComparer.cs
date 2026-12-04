// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using System.Runtime.CompilerServices;

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Compares hardware objects by instance identity while traversing sub-hardware trees.
    /// </summary>
    internal sealed class HardwareReferenceComparer : IEqualityComparer<IHardware>
    {
        #region Fields

        /// <summary>
        /// Reuses one stateless comparer across refresh operations.
        /// </summary>
        public static readonly HardwareReferenceComparer Instance = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Equals(IHardware first, IHardware second)
        {
            return ReferenceEquals(first, second);
        }

        /// <inheritdoc/>
        public int GetHashCode(IHardware hardware)
        {
            return RuntimeHelpers.GetHashCode(hardware);
        }

        #endregion
    }
}
