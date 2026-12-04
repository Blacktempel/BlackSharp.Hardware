// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads optional NVIDIA board-power and current policy domains through NVAPI.
    /// </summary>
    internal sealed class NvidiaGpuPowerPolicyReader
    {
        #region Constructor

        /// <summary>
        /// Initializes the validated request for one GPU and native API session.
        /// </summary>
        /// <param name="mode">The validated request-layout index.</param>
        /// <param name="domains">The supported policy-domain indices.</param>
        /// <param name="types">The sensor type of each supported domain.</param>
        /// <param name="mask">The selected-domain mask.</param>
        /// <param name="measurements">The reusable measurement buffer.</param>
        private NvidiaGpuPowerPolicyReader(
            int mode,
            int[] domains,
            SensorType[] types,
            byte[] mask,
            byte[] measurements)
        {
            _mode         = mode;
            _domains      = domains;
            _types        = types;
            _mask         = mask;
            _measurements = measurements;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the supported policy-domain indices.
        /// </summary>
        private readonly int[] _domains;

        /// <summary>
        /// Stores the selected-domain mask for subsequent refreshes.
        /// </summary>
        private readonly byte[] _mask;

        /// <summary>
        /// Stores the reusable native measurement buffer.
        /// </summary>
        private readonly byte[] _measurements;

        /// <summary>
        /// Stores the validated native request-layout index.
        /// </summary>
        private readonly int _mode;

        /// <summary>
        /// Stores the sensor type of each supported domain.
        /// </summary>
        private readonly SensorType[] _types;

        #endregion

        #region Public

        /// <summary>
        /// Probes supported layouts and validates returned domain types.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="reader">When this method returns, contains the validated reader.</param>
        /// <returns><see langword="true"/> when a usable policy layout is available.</returns>
        public static bool TryCreate(NvidiaPhysicalGpuHandle handle, out NvidiaGpuPowerPolicyReader reader)
        {
            reader = null;

            if (!NvidiaGpuNativeMethods.HasPowerPolicyQueries)
            {
                return false;
            }

            // Probe each layout and validate the returned domain types.
            for (int mode = 0; mode < NvidiaGpuPowerPolicyLayout.ModeCount; ++mode)
            {
                var info = NvidiaGpuPowerPolicyLayout.CreateInfoRequest(mode);

                if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPowerPolicyInfo(handle, info)))
                {
                    continue;
                }

                var domains       = new List<int>();
                var types         = new List<SensorType>();
                var expectedTypes = new List<int>();
                var mask          = NvidiaGpuPowerPolicyLayout.CreateDomainMask();

                // Probe each domain and validate the reported type against the measurement response.
                for (int domain = 0; domain < NvidiaGpuPowerPolicyLayout.DomainCount; ++domain)
                {
                    if (!NvidiaGpuPowerPolicyLayout.IsDomainSupported(info, domain))
                    {
                        continue;
                    }

                    uint limit = (uint)NvidiaGpuPowerPolicyLayout.ReadInfoField(
                        info, mode, domain, NvidiaGpuPowerPolicyLayout.InfoLimitOffset);

                    if (!NvidiaGpuPowerPolicyLayout.IsSupportedLimit(limit)
                     || !TryGetSensorType(info, mode, domain, out var sensorType))
                    {
                        continue;
                    }

                    domains.Add(domain);
                    types.Add(sensorType);

                    expectedTypes.Add(NvidiaGpuPowerPolicyLayout.ReadInfoField(
                        info, mode, domain, NvidiaGpuPowerPolicyLayout.InfoTypeOffset));

                    NvidiaGpuPowerPolicyLayout.SelectDomain(mask, domain);
                }

                if (domains.Count == 0)
                {
                    continue;
                }

                var measurements = NvidiaGpuPowerPolicyLayout.CreateMeasurementBuffer(mode, domains[domains.Count - 1]);
                NvidiaGpuPowerPolicyLayout.WriteMeasurementRequest(measurements, mode, mask);

                if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPowerPolicyMeasurements(handle, measurements)))
                {
                    continue;
                }

                bool valid = true;

                // Validate that the reported measurement types match the expected types from the info response.
                for (int i = 0; i < domains.Count; ++i)
                {
                    int actualType = NvidiaGpuPowerPolicyLayout.ReadMeasurementField(
                        measurements, mode, domains[i], NvidiaGpuPowerPolicyLayout.MeasurementTypeOffset);

                    if (actualType == expectedTypes[i])
                    {
                        continue;
                    }

                    valid = false;
                    break;
                }

                if (!valid)
                {
                    continue;
                }

                reader = new NvidiaGpuPowerPolicyReader(
                    mode,
                    domains.ToArray(),
                    types.ToArray(),
                    mask,
                    measurements);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Reads the selected domains into a GPU snapshot.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="snapshot">The snapshot populated by this reader.</param>
        public void Read(NvidiaPhysicalGpuHandle handle, GPULiveSensorSnapshot snapshot)
        {
            NvidiaGpuPowerPolicyLayout.WriteMeasurementRequest(_measurements, _mode, _mask);

            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPowerPolicyMeasurements(handle, _measurements)))
            {
                return;
            }

            // Read each supported domain and add the measurement to the snapshot.
            for (int i = 0; i < _domains.Length; ++i)
            {
                int value = NvidiaGpuPowerPolicyLayout.ReadMeasurementField(
                    _measurements, _mode, _domains[i], NvidiaGpuPowerPolicyLayout.MeasurementValueOffset);

                if (value <= 0)
                {
                    continue;
                }

                double measurement = value / (double)NvidiaGpuPowerPolicyLayout.MilliScale;

                // Domain 2 is the board-power aggregate already exposed by the regular topology call.
                if (_domains[i] == NvidiaGpuPowerPolicyDomain.BoardPower && _types[i] == SensorType.Power)
                {
                    snapshot.BoardPower ??= measurement;
                    continue;
                }

                snapshot.PowerPolicySensors.Add(new GPUPowerPolicySensorSnapshot(_domains[i], _types[i], measurement));
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines the sensor type from a known domain or the reported native unit.
        /// </summary>
        /// <param name="info">The policy-information response.</param>
        /// <param name="mode">The request-layout index.</param>
        /// <param name="domain">The policy-domain index.</param>
        /// <param name="type">When this method returns, contains the sensor type.</param>
        /// <returns><see langword="true"/> when the unit is supported.</returns>
        private static bool TryGetSensorType(byte[] info, int mode, int domain, out SensorType type)
        {
            switch (domain)
            {
                case NvidiaGpuPowerPolicyDomain.BoardPower:
                case NvidiaGpuPowerPolicyDomain.BoardPower1:
                case NvidiaGpuPowerPolicyDomain.BoardPower2:
                {
                    type = SensorType.Power;
                    return true;
                }
                case NvidiaGpuPowerPolicyDomain.BoardInputCurrent:
                case NvidiaGpuPowerPolicyDomain.MsvddCurrent:
                case NvidiaGpuPowerPolicyDomain.NvvddCurrent:
                {
                    type = SensorType.Current;
                    return true;
                }
            }

            int unit = NvidiaGpuPowerPolicyLayout.ReadInfoField(
                info, mode, domain, NvidiaGpuPowerPolicyLayout.InfoUnitOffset);

            switch (unit)
            {
                case NvidiaGpuPowerPolicyLayout.PowerUnit:
                {
                    type = SensorType.Power;
                    return true;
                }
                case NvidiaGpuPowerPolicyLayout.CurrentUnit:
                {
                    type = SensorType.Current;
                    return true;
                }
                default:
                {
                    type = default;
                    return false;
                }
            }
        }

        #endregion
    }
}
