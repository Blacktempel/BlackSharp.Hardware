// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Provides the SMART attribute definition implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SmartAttributeDefinition
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SmartAttributeDefinition"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="attributeKey">The attribute key used by the operation.</param>
        public SmartAttributeDefinition(byte id, string attributeKey)
        {
            ID           = id;
            AttributeKey = attributeKey ?? string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the ID.
        /// </summary>
        public byte ID { get; }

        /// <summary>
        /// Gets the attribute key.
        /// </summary>
        public string AttributeKey { get; }

        /// <summary>
        /// Gets the text key.
        /// </summary>
        public string TextKey
        {
            get
            {
                return SmartTextKeys.GetAttributeNameKey(AttributeKey);
            }
        }

        #endregion
    }
}
