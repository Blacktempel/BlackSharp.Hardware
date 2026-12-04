// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Localization;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory SPD field implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemorySPDField
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemorySPDField"/> class.
        /// </summary>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="value">The value to use for memory SPD field.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        public MemorySPDField(
            int offset,
            int length,
            MemoryTextKey categoryKey,
            MemoryTextKey nameKey,
            string value,
            string rawValue)
        {
            Offset      = offset;
            Length      = length;
            CategoryKey = categoryKey;
            NameKey     = nameKey;
            Value       = value    ?? string.Empty;
            RawValue    = rawValue ?? string.Empty;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemorySPDField"/> class.
        /// </summary>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="value">The value to use for memory SPD field.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        internal MemorySPDField(SPDFieldDefinition definition, string value, string rawValue)
        {
            Offset              = definition.Offset;
            Length              = definition.Length;
            CategoryKey         = definition.CategoryKey;
            HardwareCategoryKey = definition.HardwareCategoryKey;
            NameKey             = definition.NameKey;
            HardwareNameKey     = definition.HardwareNameKey;
            Value               = value    ?? string.Empty;
            RawValue            = rawValue ?? string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the offset.
        /// </summary>
        public int              Offset              { get; }

        /// <summary>
        /// Gets the length.
        /// </summary>
        public int              Length              { get; }

        /// <summary>
        /// Gets the category key.
        /// </summary>
        public MemoryTextKey?   CategoryKey         { get; }

        /// <summary>
        /// Gets the hardware category key.
        /// </summary>
        public HardwareTextKey? HardwareCategoryKey { get; }

        /// <summary>
        /// Gets the name key.
        /// </summary>
        public MemoryTextKey?   NameKey             { get; }

        /// <summary>
        /// Gets the hardware name key.
        /// </summary>
        public HardwareTextKey? HardwareNameKey     { get; }

        /// <summary>
        /// Gets the category.
        /// </summary>
        public string Category => HardwareCategoryKey.HasValue
            ? HardwareTextTranslation.GetText(HardwareCategoryKey.Value)
            : MemoryTextTranslation.GetText(CategoryKey.Value);

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name => HardwareNameKey.HasValue
            ? HardwareTextTranslation.GetText(HardwareNameKey.Value)
            : MemoryTextTranslation.GetText(NameKey.Value);

        /// <summary>
        /// Gets the value.
        /// </summary>
        public string Value    { get; }

        /// <summary>
        /// Gets the raw value.
        /// </summary>
        public string RawValue { get; }

        /// <summary>
        /// Gets the invariant category.
        /// </summary>
        internal string InvariantCategory => HardwareCategoryKey.HasValue
            ? HardwareTextTranslation.GetInvariantText(HardwareCategoryKey.Value)
            : MemoryTextTranslation.GetInvariantText(CategoryKey.Value);

        /// <summary>
        /// Gets the invariant name.
        /// </summary>
        internal string InvariantName => HardwareNameKey.HasValue
            ? HardwareTextTranslation.GetInvariantText(HardwareNameKey.Value)
            : MemoryTextTranslation.GetInvariantText(NameKey.Value);

        #endregion
    }
}
