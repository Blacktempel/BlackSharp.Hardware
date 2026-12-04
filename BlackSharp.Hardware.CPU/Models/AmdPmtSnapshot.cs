// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the AMD PMT snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class AmdPmtSnapshot
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdPmtSnapshot"/> class.
        /// </summary>
        /// <param name="layout">The layout used by the operation.</param>
        /// <param name="socTemperatures">The soc temperatures used by the operation.</param>
        /// <param name="ccdTemperatures">The ccd temperatures used by the operation.</param>
        /// <param name="l3Powers">The l 3 powers used by the operation.</param>
        /// <param name="l3Temperatures">The l 3 temperatures used by the operation.</param>
        /// <param name="l3Clocks">The l 3 clocks used by the operation.</param>
        /// <param name="corePowers">The core powers used by the operation.</param>
        /// <param name="coreTemperatures">The core temperatures used by the operation.</param>
        /// <param name="coreClocks">The core clocks used by the operation.</param>
        /// <param name="coreVoltages">The voltage readings in volts by core index.</param>
        /// <param name="scalarValues">The version-specific scalar values used by the operation.</param>
        internal AmdPmtSnapshot(
            AmdPmtLayoutInfo layout,
            IReadOnlyList<double?> socTemperatures,
            IReadOnlyList<double?> ccdTemperatures,
            IReadOnlyList<double?> l3Powers,
            IReadOnlyList<double?> l3Temperatures,
            IReadOnlyList<double?> l3Clocks,
            IReadOnlyList<double?> corePowers,
            IReadOnlyList<double?> coreTemperatures,
            IReadOnlyList<double?> coreClocks,
            IReadOnlyList<double?> coreVoltages,
            IReadOnlyList<double?> scalarValues)
        {
            Layout           = layout;
            SocTemperatures  = socTemperatures;
            CcdTemperatures  = ccdTemperatures;
            L3Powers         = l3Powers;
            L3Temperatures   = l3Temperatures;
            L3Clocks         = l3Clocks;
            CorePowers       = corePowers;
            CoreTemperatures = coreTemperatures;
            CoreClocks       = coreClocks;
            CoreVoltages     = coreVoltages;
            ScalarValues     = scalarValues;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the layout.
        /// </summary>
        public AmdPmtLayoutInfo Layout { get; }

        /// <summary>
        /// Gets the soc temperatures associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> SocTemperatures { get; }

        /// <summary>
        /// Gets the ccd temperatures associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> CcdTemperatures { get; }

        /// <summary>
        /// Gets the L 3 powers associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> L3Powers { get; }

        /// <summary>
        /// Gets the L 3 temperatures associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> L3Temperatures { get; }

        /// <summary>
        /// Gets the L 3 clocks associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> L3Clocks { get; }

        /// <summary>
        /// Gets the core powers associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> CorePowers { get; }

        /// <summary>
        /// Gets the core temperatures associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> CoreTemperatures { get; }

        /// <summary>
        /// Gets the core clocks associated with this instance.
        /// </summary>
        public IReadOnlyList<double?> CoreClocks { get; }

        /// <summary>
        /// Gets the voltage readings in volts by core index. Empty when the table has no core voltage array.
        /// </summary>
        public IReadOnlyList<double?> CoreVoltages { get; }

        /// <summary>
        /// Gets the version-specific scalar values in descriptor order.
        /// </summary>
        internal IReadOnlyList<double?> ScalarValues { get; }

        #endregion
    }
}
