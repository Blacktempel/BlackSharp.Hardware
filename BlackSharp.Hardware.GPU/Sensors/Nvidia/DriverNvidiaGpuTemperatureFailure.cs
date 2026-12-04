// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using LinuxErrorCodes = BlackSharp.Core.Interop.Linux.LinuxErrorCodes;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Classifies failed driver-backed NVIDIA temperature requests.
    /// </summary>
    internal static class DriverNvidiaGpuTemperatureFailure
    {
        /// <summary>
        /// Recognizes the PCI access timeout reported before the driver receives a request.
        /// </summary>
        /// <param name="failure">The optional failure metadata returned by the driver API.</param>
        /// <returns>Whether access was skipped or the sample was unavailable.</returns>
        internal static NvidiaGpuTemperatureReadResult Classify(DriverIoctlFailure? failure)
        {
            if (failure is not { IsInvalidResponse: false, InputBufferSize: 0, OutputBufferSize: 0, BytesReturned: 0 } details)
            {
                return NvidiaGpuTemperatureReadResult.Unavailable;
            }

            return (details.NativeErrorDomain, details.NativeErrorCode) switch
            {
                ("Win32", Win32ErrorCodes.Timeout)  => NvidiaGpuTemperatureReadResult.Skipped,
                ("errno", LinuxErrorCodes.TimedOut) => NvidiaGpuTemperatureReadResult.Skipped,
                _                                   => NvidiaGpuTemperatureReadResult.Unavailable,
            };
        }
    }
}
