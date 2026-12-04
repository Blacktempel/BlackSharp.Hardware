// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models.Nvidia
{
    /// <summary>
    /// Represents NVIDIA GPU thermal register values data.
    /// </summary>
    internal readonly struct NvidiaGpuThermalRegisterValues
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGpuThermalRegisterValues"/> class.
        /// </summary>
        /// <param name="hotSpotRawValues">The hot spot raw values used by the operation.</param>
        public NvidiaGpuThermalRegisterValues(params uint[] hotSpotRawValues)
        {
            _hotSpotRawValues = hotSpotRawValues?.Take(HotSpotSensorCount).ToArray() ?? Array.Empty<uint>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of hot spot sensor count.
        /// </summary>
        public const int HotSpotSensorCount = 6;

        /// <summary>
        /// Stores the known hot spot raw values entries used by this component.
        /// </summary>
        private readonly uint[] _hotSpotRawValues;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the hot spot raw value count.
        /// </summary>
        public int HotSpotRawValueCount => _hotSpotRawValues?.Length ?? 0;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves hot spot raw value.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested hot spot raw value.</returns>
        public uint GetHotSpotRawValue(int index)
        {
            if (_hotSpotRawValues == null
             || index < 0
             || index >= _hotSpotRawValues.Length)
            {
                return 0;
            }

            return _hotSpotRawValues[index];
        }

        #endregion
    }
}
