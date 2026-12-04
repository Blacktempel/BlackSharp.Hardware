// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Localization;

namespace BlackSharp.Hardware.Memory.Decoding
{
    /// <summary>
    /// Provides the SPD field definition implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class SPDFieldDefinition
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SPDFieldDefinition"/> class.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="decoder">The decoder used by the operation.</param>
        public SPDFieldDefinition(
            int offset,
            int length,
            MemoryTextKey categoryKey,
            MemoryTextKey nameKey,
            Func<byte[], string> decoder = null)
        {
            Offset      = offset;
            Length      = length;
            CategoryKey = categoryKey;
            NameKey     = nameKey;
            Decoder     = decoder;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SPDFieldDefinition"/> class.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="decoder">The decoder used by the operation.</param>
        public SPDFieldDefinition(
            int offset,
            int length,
            MemoryTextKey categoryKey,
            HardwareTextKey nameKey,
            Func<byte[], string> decoder = null)
        {
            Offset          = offset;
            Length          = length;
            CategoryKey     = categoryKey;
            HardwareNameKey = nameKey;
            Decoder         = decoder;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SPDFieldDefinition"/> class.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="decoder">The decoder used by the operation.</param>
        public SPDFieldDefinition(
            int offset,
            int length,
            HardwareTextKey categoryKey,
            MemoryTextKey nameKey,
            Func<byte[], string> decoder = null)
        {
            Offset              = offset;
            Length              = length;
            HardwareCategoryKey = categoryKey;
            NameKey             = nameKey;
            Decoder             = decoder;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SPDFieldDefinition"/> class.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="decoder">The decoder used by the operation.</param>
        public SPDFieldDefinition(
            int offset,
            int length,
            HardwareTextKey categoryKey,
            HardwareTextKey nameKey,
            Func<byte[], string> decoder = null)
        {
            Offset              = offset;
            Length              = length;
            HardwareCategoryKey = categoryKey;
            HardwareNameKey     = nameKey;
            Decoder             = decoder;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the offset.
        /// </summary>
        public int                  Offset              { get; }

        /// <summary>
        /// Gets the length.
        /// </summary>
        public int                  Length              { get; }

        /// <summary>
        /// Gets the category key.
        /// </summary>
        public MemoryTextKey?       CategoryKey         { get; }

        /// <summary>
        /// Gets the hardware category key.
        /// </summary>
        public HardwareTextKey?     HardwareCategoryKey { get; }

        /// <summary>
        /// Gets the name key.
        /// </summary>
        public MemoryTextKey?       NameKey             { get; }

        /// <summary>
        /// Gets the hardware name key.
        /// </summary>
        public HardwareTextKey?     HardwareNameKey     { get; }

        /// <summary>
        /// Gets the decoder.
        /// </summary>
        public Func<byte[], string> Decoder             { get; }

        #endregion
    }
}
