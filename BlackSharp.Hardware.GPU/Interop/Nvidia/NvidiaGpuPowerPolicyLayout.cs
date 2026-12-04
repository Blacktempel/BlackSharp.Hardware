// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia
{
    /// <summary>
    /// Encodes and decodes the versioned NVIDIA power-policy requests.
    /// </summary>
    internal static class NvidiaGpuPowerPolicyLayout
    {
        #region Fields

        /// <summary>
        /// Defines the number of possible policy domains in the native mask.
        /// </summary>
        public const int DomainCount = 256;

        /// <summary>
        /// Identifies a native power measurement unit.
        /// </summary>
        public const int PowerUnit = 0;

        /// <summary>
        /// Identifies a native current measurement unit.
        /// </summary>
        public const int CurrentUnit = 1;

        /// <summary>
        /// Defines the domain-type offset within an information record.
        /// </summary>
        public const int InfoTypeOffset = 0;

        /// <summary>
        /// Defines the measurement-unit offset within an information record.
        /// </summary>
        public const int InfoUnitOffset = 8;

        /// <summary>
        /// Defines the maximum-limit offset within an information record.
        /// </summary>
        public const int InfoLimitOffset = 20;

        /// <summary>
        /// Defines the domain-type offset within a measurement record.
        /// </summary>
        public const int MeasurementTypeOffset = 0;

        /// <summary>
        /// Defines the measured-value offset within a measurement record.
        /// </summary>
        public const int MeasurementValueOffset = 8;

        /// <summary>
        /// Defines the scale used for power and current measurements.
        /// </summary>
        public const int MilliScale = 1000;

        /// <summary>
        /// Defines the threshold used by the driver for an uncapped policy limit.
        /// </summary>
        public const uint UncappedLimit = 1001000;

        /// <summary>
        /// Defines the native information-record stride.
        /// </summary>
        private const int InfoRecordStride = 10604;

        /// <summary>
        /// Defines the native measurement-record stride.
        /// </summary>
        private const int MeasurementRecordStride = 14184;

        /// <summary>
        /// Defines the domain-mask offset in either request header.
        /// </summary>
        private const int MaskOffset = 4;

        /// <summary>
        /// Defines the size of the domain mask in bytes.
        /// </summary>
        private const int MaskLength = DomainCount / 8;

        /// <summary>
        /// Describes the two known request versions.
        /// </summary>
        private static readonly NvidiaGpuPowerPolicyMode[] Modes =
        {
            new(0x000F4BF4, 0x00054BF4, 1088, 0x000B00B8, 0x000B00B8, 4536),
            new(0x002BA030, 0x002BA030, 1200, 0x004B3850, 0x00493850, 4664),
        };

        #endregion

        #region Properties

        /// <summary>
        /// Gets the number of supported request layouts.
        /// </summary>
        public static int ModeCount => Modes.Length;

        #endregion

        #region Public

        /// <summary>
        /// Creates an information request covering all possible policy domains.
        /// </summary>
        /// <param name="mode">The request-layout index.</param>
        /// <returns>The initialized native request buffer.</returns>
        public static byte[] CreateInfoRequest(int mode)
        {
            var layout = Modes[mode];
            var buffer = new byte[Math.Max(layout.InfoSize, layout.InfoBase + InfoRecordStride * DomainCount)];

            BitConverter.GetBytes(layout.InfoVersion).CopyTo(buffer, 0);

            for (int i = 0; i < MaskLength; ++i)
            {
                buffer[MaskOffset + i] = byte.MaxValue;
            }

            return buffer;
        }

        /// <summary>
        /// Creates a measurement buffer large enough for the highest selected domain.
        /// </summary>
        /// <param name="mode">The request-layout index.</param>
        /// <param name="maxDomain">The highest selected domain.</param>
        /// <returns>The native measurement buffer.</returns>
        public static byte[] CreateMeasurementBuffer(int mode, int maxDomain)
        {
            var layout = Modes[mode];

            return new byte[Math.Max(layout.MeasurementSize, layout.MeasurementBase + MeasurementRecordStride * (maxDomain + 1) + 16)];
        }

        /// <summary>
        /// Checks whether a domain was reported in the information-response mask.
        /// </summary>
        /// <param name="info">The information response.</param>
        /// <param name="domain">The domain index.</param>
        /// <returns><see langword="true"/> when the domain is present.</returns>
        public static bool IsDomainSupported(byte[] info, int domain)
        {
            return (info[MaskOffset + (domain >> 3)] & (1 << (domain & 7))) != 0;
        }

        /// <summary>
        /// Reads a 32-bit information field from a policy-domain record.
        /// </summary>
        /// <param name="info">The information response.</param>
        /// <param name="mode">The request-layout index.</param>
        /// <param name="domain">The domain index.</param>
        /// <param name="fieldOffset">The offset within the domain record.</param>
        /// <returns>The field value, or zero when the response is too short.</returns>
        public static int ReadInfoField(byte[] info, int mode, int domain, int fieldOffset)
        {
            int offset = Modes[mode].InfoBase + InfoRecordStride * domain + fieldOffset;

            return offset + sizeof(int) <= info.Length ? BitConverter.ToInt32(info, offset) : 0;
        }

        /// <summary>
        /// Reads a 32-bit field from a measurement-domain record.
        /// </summary>
        /// <param name="measurements">The measurement response.</param>
        /// <param name="mode">The request-layout index.</param>
        /// <param name="domain">The domain index.</param>
        /// <param name="fieldOffset">The offset within the domain record.</param>
        /// <returns>The field value, or zero when the response is too short.</returns>
        public static int ReadMeasurementField(byte[] measurements, int mode, int domain, int fieldOffset)
        {
            int offset = Modes[mode].MeasurementBase + MeasurementRecordStride * domain + fieldOffset;

            return offset + sizeof(int) <= measurements.Length ? BitConverter.ToInt32(measurements, offset) : 0;
        }

        /// <summary>
        /// Returns whether a limit represents a finite supported value.
        /// </summary>
        /// <param name="limit">The limit in milliwatts.</param>
        /// <returns><see langword="true"/> for a finite positive limit.</returns>
        public static bool IsSupportedLimit(uint limit)
        {
            return limit > 0 && limit < UncappedLimit;
        }

        /// <summary>
        /// Reinitializes a measurement request for the selected policy domains.
        /// </summary>
        /// <param name="measurements">The measurement buffer to reuse.</param>
        /// <param name="mode">The request-layout index.</param>
        /// <param name="mask">The selected-domain mask.</param>
        public static void WriteMeasurementRequest(byte[] measurements, int mode, byte[] mask)
        {
            Array.Clear(measurements, 0, measurements.Length);

            BitConverter.GetBytes(Modes[mode].MeasurementVersion).CopyTo(measurements, 0);

            Buffer.BlockCopy(mask, 0, measurements, MaskOffset, MaskLength);
        }

        /// <summary>
        /// Marks a policy domain as selected in a request mask.
        /// </summary>
        /// <param name="mask">The domain mask.</param>
        /// <param name="domain">The domain index.</param>
        public static void SelectDomain(byte[] mask, int domain)
        {
            mask[domain >> 3] |= (byte)(1 << (domain & 7));
        }

        /// <summary>
        /// Creates an empty domain mask for a measurement request.
        /// </summary>
        /// <returns>The domain mask.</returns>
        public static byte[] CreateDomainMask()
        {
            return new byte[MaskLength];
        }

        #endregion
    }
}
