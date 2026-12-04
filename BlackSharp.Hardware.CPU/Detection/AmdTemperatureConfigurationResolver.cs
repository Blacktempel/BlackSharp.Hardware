// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Models;

namespace BlackSharp.Hardware.CPU.Detection
{
    /// <summary>
    /// Resolves AMD temperature configuration metadata from the available identifiers.
    /// </summary>
    public static class AmdTemperatureConfigurationResolver
    {
        #region Fields

        /// <summary>
        /// Defines the default AMD temperature layout.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_defaultLayout            = new(0x154, 8);

        /// <summary>
        /// Stores the shared eight sensor layout at 300 state used across component instances.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_eightSensorLayoutAt300   = new(0x300, 8);

        /// <summary>
        /// Stores the shared twelve sensor layout at 300 state used across component instances.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_twelveSensorLayoutAt300  = new(0x300, 12);

        /// <summary>
        /// Stores the shared 16-sensor layout for PCI function 1F0.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_sixteenSensorLayoutAt1F0 = new(0x1F0, 16);

        /// <summary>
        /// Stores the shared 12-sensor layout for PCI function 1F0.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_twelveSensorLayoutAt1F0  = new(0x1F0, 12);

        /// <summary>
        /// Stores the shared eight sensor layout at 308 state used across component instances.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_eightSensorLayoutAt308   = new(0x308, 8);

        /// <summary>
        /// Stores the shared two sensor layout at 78 state used across component instances.
        /// </summary>
        private static readonly AmdCcdTemperatureLayoutInfo s_twoSensorLayoutAt78      = new(0x78, 2);

        #endregion

        #region Public

        /// <summary>
        /// Attempts to get ccd temperature layout.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="layout">When this method returns, contains the layout result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetCcdTemperatureLayout(int family, int model, out AmdCcdTemperatureLayoutInfo layout)
        {
            var modelGroup = model >> 4;

            // Family/model groups select different SMN base offsets, strides, and available CCD sensor counts.
            if (family == 0x17)
            {
                if (modelGroup == 0xA)
                {
                    layout = s_eightSensorLayoutAt300;
                    return true;
                }

                layout = s_defaultLayout;

                return true;
            }

            if (family == 0x19)
            {
                switch (modelGroup)
                {
                    case 0x1:
                    {
                        layout = s_twelveSensorLayoutAt300;
                        return true;
                    }
                    case 0x4:
                    case 0xA:
                    {
                        layout = s_eightSensorLayoutAt300;
                        return true;
                    }
                    case 0x6:
                    case 0x7:
                    {
                        layout = s_eightSensorLayoutAt308;
                        return true;
                    }
                    default:
                    {
                        layout = s_defaultLayout;
                        return true;
                    }
                }
            }

            if (family == 0x1A)
            {
                switch (modelGroup)
                {
                    case 0x0:
                    {
                        layout = s_sixteenSensorLayoutAt1F0;
                        return true;
                    }
                    case 0x1:
                    {
                        layout = s_twelveSensorLayoutAt1F0;
                        return true;
                    }
                    case 0x2:
                    case 0x3:
                    case 0x8:
                    case 0xE:
                    {
                        layout = null;
                        return false;
                    }
                    case 0x4:
                    {
                        layout = s_eightSensorLayoutAt308;
                        return true;
                    }
                    case 0x7:
                    {
                        layout = s_twoSensorLayoutAt78;
                        return true;
                    }
                    default:
                    {
                        layout = s_defaultLayout;
                        return true;
                    }
                }
            }

            layout = null;

            return false;
        }

        /// <summary>
        /// Retrieves ccd temperature sensor count.
        /// </summary>
        /// <param name="layout">The layout used by the operation.</param>
        /// <param name="pmtLayout">The PMT layout used by the operation.</param>
        /// <param name="configuredMaximum">The configured maximum used by the operation.</param>
        /// <returns>The requested ccd temperature sensor count.</returns>
        public static int GetCcdTemperatureSensorCount(
            AmdCcdTemperatureLayoutInfo layout,
            AmdPmtLayoutInfo pmtLayout,
            int configuredMaximum)
        {
            if (layout == null || configuredMaximum <= 0)
            {
                return 0;
            }

            var sensorCount = Math.Min(layout.SensorCount, configuredMaximum);

            if (pmtLayout != null && pmtLayout.CcdTemperatureCount > 0)
            {
                sensorCount = Math.Min(sensorCount, pmtLayout.CcdTemperatureCount);
            }

            return sensorCount;
        }

        #endregion
    }
}
