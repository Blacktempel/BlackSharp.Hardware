// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Simulates raw Legion packets, modified fan targets and recoverable device failures.
    /// </summary>
    internal sealed class LenovoLegionTestBackend : NativeHardwareBackend
    {
        #region Properties

        /// <summary>
        /// Gets whether this simulated backend is available, which is always true.
        /// </summary>
        public override bool IsAvailable => true;

        /// <summary>
        /// Gets the empty path returned by this simulated backend.
        /// </summary>
        public override string ExtractedFilePath => string.Empty;

        /// <summary>
        /// Gets or sets the register values and fan-control state returned by successful requests.
        /// </summary>
        public LenovoLegionEcPacket State { get; set; } = CreateState();

        /// <summary>
        /// Gets or sets whether the backend fails query requests. This setting does not affect restoration.
        /// </summary>
        public bool FailQuery { get; set; }

        /// <summary>
        /// Gets or sets whether target writes fail.
        /// </summary>
        public bool FailSet { get; set; }

        /// <summary>
        /// Gets or sets whether failed writes set the fan's modification bit and make subsequent queries fail.
        /// </summary>
        public bool PartialWrite { get; set; }

        /// <summary>
        /// Gets or sets whether a target request changes the first fan's raw maximum to 60.
        /// </summary>
        public bool ChangeMaximumBeforeSet { get; set; }

        /// <summary>
        /// Gets the number of simulated native calls.
        /// </summary>
        public int Calls { get; private set; }

        /// <summary>
        /// Gets the number of target write requests.
        /// </summary>
        public int SetCalls { get; private set; }

        /// <summary>
        /// Gets the number of per-fan restoration requests.
        /// </summary>
        public int RestoreCalls { get; private set; }

        /// <summary>
        /// Gets the number of whole-session release requests.
        /// </summary>
        public int ReleaseCalls { get; private set; }

        /// <summary>
        /// Gets whether the caller disposed the simulated backend.
        /// </summary>
        public bool Disposed { get; private set; }

        /// <summary>
        /// Gets the most recent simulated native request.
        /// </summary>
        public LenovoLegionEcPacket LastRequest { get; private set; }

        /// <summary>
        /// Gets whether this backend requests hardware synchronization, which is always false.
        /// </summary>
        protected override bool RequiresHardwareSynchronization => false;

        #endregion

        #region Public

        /// <summary>
        /// Records the request, updates simulated fan state and writes a telemetry response.
        /// </summary>
        /// <param name="controlCode">The unused I/O control code.</param>
        /// <param name="inputBuffer">The request packet to read.</param>
        /// <param name="inputBufferSize">The unused request buffer length.</param>
        /// <param name="outputBuffer">The destination for a successful response.</param>
        /// <param name="outputBufferSize">The unused response buffer length.</param>
        /// <param name="bytesReturned">Receives the packet size on success, or zero on failure.</param>
        /// <param name="errorCode">Receives the simulated failure code, or zero on success.</param>
        /// <returns>Whether the simulated request completed successfully.</returns>
        public override bool TryControl(
            uint controlCode,
            IntPtr inputBuffer,
            uint inputBufferSize,
            IntPtr outputBuffer,
            uint outputBufferSize,
            out uint bytesReturned,
            out int errorCode)
        {
            ++Calls;

            var request = Marshal.PtrToStructure<LenovoLegionEcPacket>(inputBuffer);
            var state   = State;
            var bit     = 1U << (int)request.FanIndex;

            LastRequest  = request;
            bytesReturned = 0;
            errorCode     = 0;

            if (request.Operation == LenovoLegionEcOperation.Query && FailQuery)
            {
                errorCode = 5;

                return false;
            }

            switch (request.Operation)
            {
                case LenovoLegionEcOperation.SetTarget:
                {
                    ++SetCalls;

                    if (ChangeMaximumBeforeSet)
                    {
                        state.Fan1MaximumRaw = 60;
                        State = state;
                    }

                    // Reject a target calculated from a different fan-table maximum.
                    var maximum = request.FanIndex == 0 ? state.Fan1MaximumRaw : state.Fan2MaximumRaw;

                    if (maximum != request.ExpectedMaximumRaw)
                    {
                        errorCode = 1306;

                        return false;
                    }

                    if (FailSet)
                    {
                        if (PartialWrite)
                        {
                            // Retain the modified state to exercise recovery after a subsequent query fails.
                            state.ManualMask |= bit;
                            State = state;
                            FailQuery = true;
                        }

                        errorCode = 1117;

                        return false;
                    }

                    state.ManualMask |= bit;

                    if (request.FanIndex == 0)
                    {
                        state.Fan1TargetRaw = (byte)request.TargetRaw;
                    }
                    else
                    {
                        state.Fan2TargetRaw = (byte)request.TargetRaw;
                    }
                } break;
                case LenovoLegionEcOperation.Restore:
                {
                    ++RestoreCalls;

                    state.ManualMask &= ~bit;
                    FailQuery = false;
                } break;
                case LenovoLegionEcOperation.Release:
                {
                    ++ReleaseCalls;

                    state.ManualMask = 0;
                    FailQuery = false;
                } break;
            }

            State = state;

            // Copy the simulated fan state and temperatures into the reply.
            request.ManualMask        = state.ManualMask;
            request.Fan1Raw           = state.Fan1Raw;
            request.Fan2Raw           = state.Fan2Raw;
            request.CpuTemperature    = state.CpuTemperature;
            request.GpuTemperature    = state.GpuTemperature;
            request.SensorTemperature = state.SensorTemperature;
            request.Fan1TargetRaw     = state.Fan1TargetRaw;
            request.Fan2TargetRaw     = state.Fan2TargetRaw;
            request.Fan1MaximumRaw    = state.Fan1MaximumRaw;
            request.Fan2MaximumRaw    = state.Fan2MaximumRaw;

            Marshal.StructureToPtr(request, outputBuffer, false);

            bytesReturned = (uint)Marshal.SizeOf<LenovoLegionEcPacket>();

            return true;
        }

        /// <summary>
        /// Records that this simulated backend was disposed.
        /// </summary>
        public override void Dispose()
        {
            Disposed = true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a query packet with fixed fan speeds, temperatures and raw fan-table maxima.
        /// </summary>
        /// <returns>The initial simulated controller packet.</returns>
        private static LenovoLegionEcPacket CreateState()
        {
            var state = LenovoLegionEcPacket.Create(LenovoLegionEcOperation.Query);

            state.Fan1Raw           = 2200;
            state.Fan2Raw           = 2000;
            state.CpuTemperature    = 60;
            state.GpuTemperature    = 50;
            state.SensorTemperature = byte.MaxValue;
            state.Fan1MaximumRaw    = 47;
            state.Fan2MaximumRaw    = 60;

            return state;
        }

        #endregion
    }
}
