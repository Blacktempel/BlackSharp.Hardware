// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads NVIDIA GPU power connector data from the underlying device or platform.
    /// </summary>
    internal sealed class NvidiaGpuPowerConnectorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGpuPowerConnectorReader"/> class.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="fallbackAccess">The fallback access used by the operation.</param>
        public NvidiaGpuPowerConnectorReader(
            NvidiaPhysicalGpuHandle handle,
            GPUDeviceIdentity identity,
            INvidiaGpuI2CAccess fallbackAccess)
        {
            _handle         = handle;
            _pciAddress     = identity?.PciAddress;
            _fallbackAccess = fallbackAccess;
            _maximumRoute   = DetectMaximumRoute(handle);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the hardware register used for signature high register.
        /// </summary>
        private const byte SignatureHighRegister = 0x20;

        /// <summary>
        /// Defines the fixed signature high value value used by this component.
        /// </summary>
        private const byte SignatureHighValue    = 0x15;

        /// <summary>
        /// Identifies the hardware register used for signature low register.
        /// </summary>
        private const byte SignatureLowRegister  = 0x21;

        /// <summary>
        /// Defines the fixed signature low value value used by this component.
        /// </summary>
        private const byte SignatureLowValue     = 0x89;

        /// <summary>
        /// Stores the known device addresses entries used by this component.
        /// </summary>
        private static readonly byte[] s_deviceAddresses  = { 0x29, 0x2A, 0x2B, 0x68 };

        /// <summary>
        /// Stores the known pin register bases entries used by this component.
        /// </summary>
        private static readonly byte[] s_pinRegisterBases = { 0x94, 0x90, 0x8C, 0x88, 0x84, 0x80 };

        /// <summary>
        /// Stores the fallback access state associated with this instance.
        /// </summary>
        private readonly INvidiaGpuI2CAccess     _fallbackAccess;

        /// <summary>
        /// Stores the handle state associated with this instance.
        /// </summary>
        private readonly NvidiaPhysicalGpuHandle _handle;

        /// <summary>
        /// Stores the maximum route state associated with this instance.
        /// </summary>
        private readonly int                     _maximumRoute;

        /// <summary>
        /// Stores the PCI address state associated with this instance.
        /// </summary>
        private readonly GPUPciAddress           _pciAddress;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                  _syncRoot = new();

        /// <summary>
        /// Stores the device address state associated with this instance.
        /// </summary>
        private byte                             _deviceAddress;

        /// <summary>
        /// Stores the next probe utc state associated with this instance.
        /// </summary>
        private DateTime                         _nextProbeUtc;

        /// <summary>
        /// Stores the route state associated with this instance.
        /// </summary>
        private int                              _route    = -1;

        #endregion

        #region Public

        /// <summary>
        /// Processes read for the NVIDIA GPU power connector component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="snapshot"/> is <see langword="null"/>.
        /// </exception>
        public void Read(GPULiveSensorSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            // Endpoint discovery and I2C reads share mutable adapter state, so perform the complete connector sample under one lock.
            lock (_syncRoot)
            {
                if (!TryEnsureEndpoint())
                {
                    return;
                }

                var    voltages   = new double[s_pinRegisterBases.Length];
                var    currents   = new double[s_pinRegisterBases.Length];
                var    powers     = new double[s_pinRegisterBases.Length];
                double totalPower = 0;

                // Read voltage and current for every connector pin and derive its individual power contribution.
                for (int i = 0; i < s_pinRegisterBases.Length; ++i)
                {
                    byte registerBase = s_pinRegisterBases[i];

                    if (!TryReadWord(registerBase, out var voltageRaw)
                     || !TryReadWord((byte)(registerBase + 2), out var currentRaw))
                    {
                        InvalidateEndpoint();

                        return;
                    }

                    voltages[i] = voltageRaw / 1000.0;
                    currents[i] = currentRaw / 1000.0;
                    powers[i]   = voltageRaw * (double)currentRaw / 1_000_000.0;
                    totalPower  += powers[i];
                }

                for (int i = 0; i < s_pinRegisterBases.Length; i++)
                {
                    snapshot.SetPowerConnectorPin(i, voltages[i], currents[i], powers[i]);
                }

                snapshot.PowerConnectorTotalPower = totalPower;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Detects maximum route.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The value produced by detect maximum route.</returns>
        private static int DetectMaximumRoute(NvidiaPhysicalGpuHandle handle)
        {
            var status = NvidiaGpuNativeMethods.GetArchitectureInfo(handle, out var architectureInfo);

            return NvidiaGpuNativeMethods.IsOk(status)
                && architectureInfo.Architecture < 400
                 ? 3
                 : 4;
        }

        /// <summary>
        /// Processes invalidate endpoint for the NVIDIA GPU power connector component.
        /// </summary>
        private void InvalidateEndpoint()
        {
            _route         = -1;
            _deviceAddress = 0;
            _nextProbeUtc  = DateTime.UtcNow.AddSeconds(10);
        }

        /// <summary>
        /// Attempts to ensure endpoint.
        /// </summary>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryEnsureEndpoint()
        {
            if (_route >= 0)
            {
                return true;
            }

            if (DateTime.UtcNow < _nextProbeUtc)
            {
                // Repeated I2C scans are expensive and may contend with firmware. Respect the retry backoff after an
                // invalid endpoint or a complete unsuccessful scan.
                return false;
            }

            // Probe the small known route/address matrix and require both signature bytes before caching an endpoint.
            for (byte route = 0; route <= _maximumRoute; ++route)
            {
                // Test every allowlisted monitor address on the current I2C route for the expected signature.
                foreach (var deviceAddress in s_deviceAddresses)
                {
                    if (TryReadByte(route, deviceAddress, SignatureHighRegister, out var signatureHigh)
                     && signatureHigh == SignatureHighValue
                     && TryReadByte(route, deviceAddress, SignatureLowRegister, out var signatureLow)
                     && signatureLow == SignatureLowValue)
                    {
                        _route         = route;
                        _deviceAddress = deviceAddress;

                        return true;
                    }
                }
            }

            _nextProbeUtc = DateTime.UtcNow.AddSeconds(30);

            return false;
        }

        /// <summary>
        /// Attempts to read byte.
        /// </summary>
        /// <param name="route">The route used by the operation.</param>
        /// <param name="deviceAddress">The device address involved in the operation.</param>
        /// <param name="registerAddress">The register address used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadByte(byte route, byte deviceAddress, byte registerAddress, out byte value)
        {
            var status = NvidiaGpuNativeMethods.ReadI2CByte(_handle, route, deviceAddress, registerAddress, out value);

            if (NvidiaGpuNativeMethods.IsOk(status))
            {
                return true;
            }

            // Direct driver access is limited to the legacy route range and is used only when the NVIDIA I2C API rejects
            // the transaction.
            return route <= 3
                && _fallbackAccess != null
                && _fallbackAccess.TryReadByte(_pciAddress, route, deviceAddress, registerAddress, out value);
        }

        /// <summary>
        /// Attempts to read word.
        /// </summary>
        /// <param name="registerAddress">The register address used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadWord(byte registerAddress, out ushort value)
        {
            value = 0;

            if (!TryReadByte((byte)_route, _deviceAddress, registerAddress, out var high)
             || !TryReadByte((byte)_route, _deviceAddress, (byte)(registerAddress + 1), out var low))
            {
                return false;
            }

            value = (ushort)((high << 8) | low);

            return true;
        }

        #endregion
    }
}
