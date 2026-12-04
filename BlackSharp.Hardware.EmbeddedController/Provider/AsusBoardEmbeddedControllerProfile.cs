// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Associates an ASUS mainboard identity with its verified EC register family and sensor channels.
    /// </summary>
    internal sealed class AsusBoardEmbeddedControllerProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a board-specific EC profile.
        /// </summary>
        /// <param name="board">The SMBIOS product name recognized for this board.</param>
        /// <param name="family">The register layout shared by the board family.</param>
        /// <param name="channels">The EC channels verified for this board.</param>
        public AsusBoardEmbeddedControllerProfile(string board, AsusBoardEmbeddedControllerFamily family, AsusBoardEmbeddedControllerChannel channels)
        {
            Board    = board;
            Family   = family;
            Channels = channels;

            _normalizedBoard = Normalize(board);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the canonical board identity for exact product matching.
        /// </summary>
        private readonly string _normalizedBoard;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the recognized SMBIOS product name.
        /// </summary>
        public string Board { get; }

        /// <summary>
        /// Gets the family-specific EC register layout.
        /// </summary>
        public AsusBoardEmbeddedControllerFamily Family { get; }

        /// <summary>
        /// Gets the channels verified for this board.
        /// </summary>
        public AsusBoardEmbeddedControllerChannel Channels { get; }

        #endregion

        #region Public

        /// <summary>
        /// Matches the complete SMBIOS product name with optional ASUS branding and an optional ROG prefix.
        /// </summary>
        /// <param name="productName">The detected SMBIOS product name.</param>
        /// <returns><see langword="true"/> when the product identifies this exact board.</returns>
        public bool Matches(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName))
            {
                return false;
            }

            var normalizedProduct = Normalize(productName);

            if (normalizedProduct.StartsWith("ASUS", StringComparison.Ordinal))
            {
                normalizedProduct = normalizedProduct.Substring(4);
            }

            return normalizedProduct == _normalizedBoard
                || (_normalizedBoard.StartsWith("ROG", StringComparison.Ordinal)
                    && normalizedProduct == _normalizedBoard.Substring(3));
        }

        #endregion

        #region Private

        /// <summary>
        /// Ignores punctuation and spacing differences while retaining every model-identifying character.
        /// </summary>
        /// <param name="name">The board name to normalize.</param>
        /// <returns>The uppercase alphanumeric board identity.</returns>
        private static string Normalize(string name)
        {
            var result = new StringBuilder(name.Length);

            foreach (var character in name)
            {
                if (char.IsLetterOrDigit(character))
                {
                    result.Append(char.ToUpperInvariant(character));
                }
            }

            return result.ToString();
        }

        #endregion
    }
}
