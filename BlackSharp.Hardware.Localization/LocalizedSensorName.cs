// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Localization
{
    /// <summary>
    /// Stores a sensor-name resource reference that is resolved for the active culture on demand.
    /// </summary>
    public sealed class LocalizedSensorName
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalizedSensorName"/> class.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="formatArguments">The format arguments used by the operation.</param>
        public LocalizedSensorName(SensorNameKey key, params object[] formatArguments)
        {
            _key             = key;
            _formatArguments = formatArguments ?? Array.Empty<object>();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalizedSensorName"/> class.
        /// </summary>
        /// <param name="defaultText">The default text used by the operation.</param>
        private LocalizedSensorName(string defaultText)
        {
            _defaultText     = defaultText ?? string.Empty;
            _formatArguments = Array.Empty<object>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the default localized sensor text.
        /// </summary>
        private readonly string         _defaultText;

        /// <summary>
        /// Stores the known format arguments entries used by this component.
        /// </summary>
        private readonly object[]       _formatArguments;

        /// <summary>
        /// Stores the key state associated with this instance.
        /// </summary>
        private readonly SensorNameKey? _key;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the text.
        /// </summary>
        public string Text => _key.HasValue
            ? SensorNameTranslation.GetText(_key.Value, ResolveFormatArguments(_formatArguments))
            : SensorNameTranslation.GetTextByDefaultText(_defaultText);

        #endregion

        #region Operators

        /// <summary>
        /// Converts the supplied value to <see cref="LocalizedSensorName"/>.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The converted value.</returns>
        public static implicit operator LocalizedSensorName(SensorNameKey key)
        {
            return new LocalizedSensorName(key);
        }

        /// <summary>
        /// Converts the supplied value to <see cref="LocalizedSensorName"/>.
        /// </summary>
        /// <param name="defaultText">The default text used by the operation.</param>
        /// <returns>The converted value.</returns>
        public static implicit operator LocalizedSensorName(string defaultText)
        {
            return FromDefaultText(defaultText);
        }

        #endregion

        #region Public

        /// <summary>
        /// Processes from default text for the localized sensor name component.
        /// </summary>
        /// <param name="defaultText">The default text used by the operation.</param>
        /// <returns>The value produced by from default text.</returns>
        public static LocalizedSensorName FromDefaultText(string defaultText)
        {
            return new LocalizedSensorName(defaultText);
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return Text;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves format arguments.
        /// </summary>
        /// <param name="arguments">The arguments used by the operation.</param>
        /// <returns>The resolved format arguments entries.</returns>
        private static object[] ResolveFormatArguments(IReadOnlyList<object> arguments)
        {
            var resolved = new object[arguments.Count];

            // Resolve each nested localization argument while preserving ordinary formatting values.
            for (int i = 0; i < arguments.Count; ++i)
            {
                switch (arguments[i])
                {
                    case LocalizedSensorName localizedName:
                    {
                        resolved[i] = localizedName.Text;
                    } break;
                    case SensorNameKey key:
                    {
                        resolved[i] = SensorNameTranslation.GetText(key);
                    } break;
                    default:
                    {
                        resolved[i] = arguments[i];
                    } break;
                }
            }

            return resolved;
        }

        #endregion
    }
}
