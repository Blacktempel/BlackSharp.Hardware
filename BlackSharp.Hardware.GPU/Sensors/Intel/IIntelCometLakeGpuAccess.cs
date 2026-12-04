// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors.Intel
{
    /// <summary>
    /// Supplies the processor identity, registers and sampling clock for Comet Lake graphics telemetry.
    /// </summary>
    internal interface IIntelCometLakeGpuAccess
    {
        #region Public

        /// <summary>
        /// Checks the processor vendor and signature.
        /// </summary>
        /// <returns>Whether the processor is an Intel Family 6 Comet Lake model.</returns>
        bool IsCometLake();

        /// <summary>
        /// Reads a register from the Intel host bridge's memory controller window.
        /// </summary>
        /// <param name="offset">The register offset from the start of MCHBAR.</param>
        /// <param name="width">The register width in bytes.</param>
        /// <param name="value">Receives the raw register value.</param>
        /// <returns>Whether the register was read.</returns>
        bool TryReadMCHBAR(uint offset, byte width, out ulong value);

        /// <summary>
        /// Reads a model-specific register on the first logical processor.
        /// </summary>
        /// <param name="register">The model-specific register number.</param>
        /// <param name="value">Receives the raw register value.</param>
        /// <returns>Whether the register was read.</returns>
        bool TryReadMSR(uint register, out ulong value);

        /// <summary>
        /// Returns a monotonic timestamp expressed in seconds.
        /// </summary>
        /// <returns>The timestamp in seconds.</returns>
        double GetTimestampSeconds();

        #endregion
    }
}
