// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Models
{
    /// <summary>
    /// Retains the identity and conversion coefficients of a full IPMI sensor record.
    /// </summary>
    internal sealed class IPMISensorDescriptor
    {
        #region Properties

        /// <summary>
        /// Gets the SDR record identifier.
        /// </summary>
        public ushort RecordID { get; set; }

        /// <summary>
        /// Gets the local BMC logical unit.
        /// </summary>
        public byte Lun { get; set; }

        /// <summary>
        /// Gets the sensor number within its logical unit.
        /// </summary>
        public byte Number { get; set; }

        /// <summary>
        /// Gets or sets the firmware-provided sensor name. An empty value indicates an unnamed sensor.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets the monitoring sensor category.
        /// </summary>
        public MainboardSensorType SensorType { get; set; }

        /// <summary>
        /// Gets the canonical hardware unit.
        /// </summary>
        public string Unit { get; set; }

        /// <summary>
        /// Gets the IPMI base-unit code before canonical conversion.
        /// </summary>
        public byte BaseUnit { get; set; }

        /// <summary>
        /// Gets the unsigned, ones-complement or twos-complement raw-data format.
        /// </summary>
        public byte AnalogFormat { get; set; }

        /// <summary>
        /// Gets the standard linearization function number.
        /// </summary>
        public byte Linearization { get; set; }

        /// <summary>
        /// Gets the signed ten-bit multiplier.
        /// </summary>
        public int M { get; set; }

        /// <summary>
        /// Gets the signed ten-bit offset.
        /// </summary>
        public int B { get; set; }

        /// <summary>
        /// Gets the signed four-bit result exponent.
        /// </summary>
        public int ResultExponent { get; set; }

        /// <summary>
        /// Gets the signed four-bit offset exponent.
        /// </summary>
        public int OffsetExponent { get; set; }

        #endregion
    }
}
