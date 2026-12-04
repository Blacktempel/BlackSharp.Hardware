// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Monitoring;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.CPU
{
    /// <summary>
    /// Provides the CPU hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CPUHardware : IHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUHardware"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="monitor">The monitor used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        internal CPUHardware(CPUIdentity identity, CPUMonitor monitor)
        {
            Identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _monitor = monitor  ?? throw new ArgumentNullException(nameof(monitor ));

            Information = Identity.PPIN.HasValue
                ? new IHardwareInformation[]
                {
                    new HardwareInformation(
                        HardwareIDUtilities.CombineSegments(ID, "PPIN"),
                        "PPIN",
                        string.Empty,
                        HardwareInformationKind.Identifier,
                        SerialNumber)
                }
                : Array.Empty<IHardwareInformation>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the monitor state associated with this instance.
        /// </summary>
        private readonly CPUMonitor _monitor;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the identity.
        /// </summary>
        public CPUIdentity Identity { get; }

        /// <inheritdoc/>
        public string ID => HardwareIDUtilities.CombineSegments(HardwareIDSegments.CPU, Identity.PackageID.ToString(CultureInfo.InvariantCulture));

        /// <inheritdoc/>
        public string Name => string.IsNullOrWhiteSpace(Identity.Brand)
            ? SensorNameTranslation.GetText(SensorNameKey.CpuPackageNumber, Identity.PackageID)
            : Identity.Brand;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.CPU;

        /// <inheritdoc/>
        public string Manufacturer
        {
            get
            {
                if (Identity.Vendor == CPUVendor.Intel)
                {
                    return "Intel";
                }

                if (Identity.Vendor == CPUVendor.Amd)
                {
                    return "AMD";
                }

                return Identity.VendorID;
            }
        }

        /// <inheritdoc/>
        public string Model => Identity.Brand;

        /// <inheritdoc/>
        public string SerialNumber => Identity.PPIN?.ToString("X16", CultureInfo.InvariantCulture) ?? string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information { get; }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _monitor.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <summary>
        /// Gets or sets the last refresh succeeded.
        /// </summary>
        public bool LastRefreshSucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last refresh utc.
        /// </summary>
        public DateTime? LastRefreshUtc { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            LastRefreshSucceeded = _monitor.Refresh();
            LastRefreshUtc       = DateTime.UtcNow;
        }

        #endregion
    }
}
