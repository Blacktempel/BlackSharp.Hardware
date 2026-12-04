// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Provides the super I/O board profile selection scores implementation used by the hardware monitoring system.
    /// </summary>
    internal static class SuperIOBoardProfileSelectionScores
    {
        #region Fields

        /// <summary>
        /// Defines the fixed generic value used by this component.
        /// </summary>
        internal const int Generic       = 0;

        /// <summary>
        /// Defines the fixed pattern value used by this component.
        /// </summary>
        internal const int Pattern       = 100;

        /// <summary>
        /// Defines the fixed chip fallback value used by this component.
        /// </summary>
        internal const int ChipFallback  = 200;

        /// <summary>
        /// Defines the fixed product family value used by this component.
        /// </summary>
        internal const int ProductFamily = 300;

        /// <summary>
        /// Defines the fixed exact value used by this component.
        /// </summary>
        internal const int Exact         = 400;

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves score.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <returns>The requested score.</returns>
        internal static int GetScore(ISuperIOBoardProfile profile)
        {
            if (profile is ISuperIOBoardProfileSelectionPriority selectionPriority)
            {
                return selectionPriority.SelectionScore;
            }

            var typeName = profile.GetType().Name;

            if (IsChipFallbackBoardProfileName(typeName))
            {
                return ChipFallback;
            }

            if (IsProductFamilyBoardProfileName(typeName))
            {
                return ProductFamily;
            }

            return Exact;
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether chip fallback board profile name.
        /// </summary>
        /// <param name="typeName">The type name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsChipFallbackBoardProfileName(string typeName)
        {
            return typeName.EndsWith("BoardProfile", StringComparison.OrdinalIgnoreCase)
                && StringExtensions.ContainsAny(
                    typeName,
                    StringComparison.OrdinalIgnoreCase,
                    "As99127",
                    "Fintek",
                    "Ite",
                    "Lpc47",
                    "Nct",
                    "Smsc",
                    "Winbond",
                    "W836");
        }

        /// <summary>
        /// Determines whether product family board profile name.
        /// </summary>
        /// <param name="typeName">The type name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsProductFamilyBoardProfileName(string typeName)
        {
            return typeName.EndsWith("BoardProfile", StringComparison.OrdinalIgnoreCase)
                && StringExtensions.ContainsAny(
                    typeName,
                    StringComparison.OrdinalIgnoreCase,
                    "Intel",
                    "Amd",
                    "Ryzen",
                    "Threadripper",
                    "Xeon",
                    "Series");
        }

        #endregion
    }
}
