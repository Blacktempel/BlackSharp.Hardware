// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles
{
    /// <summary>
    /// Provides the nuc 126 board profile implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class Nuc126BoardProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126BoardProfile"/> class.
        /// </summary>
        /// <param name="boardCode">The board code used by the operation.</param>
        /// <param name="productID">The product identifier.</param>
        /// <param name="profileID">The profile identifier.</param>
        /// <param name="sensorDefinitions">The sensor definitions used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="boardCode"/> is <see langword="null"/>.
        /// </exception>
        public Nuc126BoardProfile(
            string boardCode,
            ushort productID,
            string profileID,
            IReadOnlyList<Nuc126SensorDefinition> sensorDefinitions)
        {
            BoardCode = boardCode ?? throw new ArgumentNullException(nameof(boardCode));

            ProductID = productID;
            ProfileID = profileID ?? string.Empty;

            SensorDefinitions = sensorDefinitions == null
                ? Array.Empty<Nuc126SensorDefinition>()
                : Array.AsReadOnly(sensorDefinitions.ToArray());
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the board code.
        /// </summary>
        public string BoardCode { get; }

        /// <summary>
        /// Gets the product identifier.
        /// </summary>
        public ushort ProductID { get; }

        /// <summary>
        /// Gets the profile identifier.
        /// </summary>
        public string ProfileID { get; }

        /// <summary>
        /// Gets the sensor definitions associated with this instance.
        /// </summary>
        public IReadOnlyList<Nuc126SensorDefinition> SensorDefinitions { get; }

        #endregion
    }
}
