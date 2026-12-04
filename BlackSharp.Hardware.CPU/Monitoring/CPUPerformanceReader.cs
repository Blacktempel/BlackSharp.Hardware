// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Interop;
using System.Globalization;
using System.Runtime.InteropServices;
using NTDLL = BlackSharp.Core.Interop.Windows.Native.NTDLL;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Reads CPU performance data from the underlying device or platform.
    /// </summary>
    internal sealed class CPUPerformanceReader : ICPUPerformanceReader
    {
        #region Constructor

        /// <summary>
        /// Creates the operating system performance reader.
        /// </summary>
        private CPUPerformanceReader()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed system processor performance information class value used by this component.
        /// </summary>
        private const int SystemProcessorPerformanceInformationClass = 8;

        /// <summary>
        /// Stores the size of one native Windows processor counter record in bytes.
        /// </summary>
        private static readonly int s_windowsRecordSize = Marshal.SizeOf<SystemProcessorPerformanceInformation>();

        #endregion

        #region Properties

        /// <summary>
        /// Gets the shared reader for operating system CPU counters.
        /// </summary>
        internal static CPUPerformanceReader Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryRead(int processorCount, out CPUPerformanceSample[] samples)
        {
            samples = Array.Empty<CPUPerformanceSample>();

            // A valid sample set must have a known topology size; an empty success would later look like zero load.
            if (processorCount <= 0)
            {
                return false;
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                // Linux exposes cumulative per-CPU counters through procfs.
                return TryReadLinux(processorCount, out samples);
            }

            if (!PlatformOperatingSystem.IsWindows())
            {
                return false;
            }

            // Windows provides equivalent cumulative counters through one native system-information query.
            return TryReadWindows(processorCount, out samples);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to parse Linux.
        /// </summary>
        /// <param name="lines">The lines used by the operation.</param>
        /// <param name="processorCount">The processor count used by the operation.</param>
        /// <param name="samples">When this method returns, contains the samples result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryParseLinux(
            IEnumerable<string> lines,
            int processorCount,
            out CPUPerformanceSample[] samples)
        {
            // Parse into a temporary result so a malformed procfs snapshot cannot partially replace caller state.
            samples = Array.Empty<CPUPerformanceSample>();

            if (lines == null || processorCount <= 0)
            {
                return false;
            }

            var  result = new CPUPerformanceSample[processorCount];
            bool found  = false;

            // Ignore the aggregate "cpu" line and accept only numbered logical processors. The aggregate may
            // include CPUs outside a constrained process view on containerized systems.
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)
                 || !line.StartsWith("cpu", StringComparison.Ordinal)
                 || line.Length < 4
                 || !char.IsDigit(line[3]))
                {
                    continue;
                }

                var separator = line.IndexOf(' ');

                // Processor IDs need not be contiguous in source order, so place each row by its parsed index.
                if (separator <= 3
                 || !int.TryParse(
                        line.Substring(3, separator - 3),
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out var processorIndex)
                 || processorIndex < 0
                 || processorIndex >= processorCount)
                {
                    continue;
                }

                var fields = line.Substring(separator + 1)
                    .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                if (fields.Length < 4
                 || !TryParseCounter(fields, 0, out var user  )
                 || !TryParseCounter(fields, 1, out var nice  )
                 || !TryParseCounter(fields, 2, out var system)
                 || !TryParseCounter(fields, 3, out var idle  ))
                {
                    continue;
                }

                // The first four counters are mandatory. Later Linux versions added the remaining fields, so absent
                // optional counters are intentionally treated as zero for compatibility with older kernels.
                TryParseCounter(fields, 4, out var ioWait );
                TryParseCounter(fields, 5, out var irq    );
                TryParseCounter(fields, 6, out var softIrq);
                TryParseCounter(fields, 7, out var steal  );

                var idleTime      = SaturatingAdd(idle, ioWait);
                var userTime      = SaturatingAdd(user, nice  );
                var interruptTime = irq;
                var dpcTime       = softIrq;
                var kernelTime    = SaturatingAdd(
                    idleTime,
                    SaturatingAdd(system, SaturatingAdd(interruptTime, SaturatingAdd(dpcTime, steal))));

                // Match Windows counter semantics: kernel time includes idle, IRQ maps to interrupt time and
                // softirq is the closest Linux analogue to deferred procedure calls.
                result[processorIndex] = new CPUPerformanceSample(
                    idleTime,
                    kernelTime,
                    userTime,
                    dpcTime,
                    interruptTime,
                    0);

                found = true;
            }

            if (!found)
            {
                return false;
            }

            samples = result;

            return true;
        }

        /// <summary>
        /// Converts complete processor counter records returned by Windows into performance samples.
        /// </summary>
        /// <param name="buffer">The allocated native counter buffer.</param>
        /// <param name="bufferLength">The allocated capacity in bytes.</param>
        /// <param name="returnLength">The byte length reported by the query.</param>
        /// <param name="samples">Receives the complete samples.</param>
        /// <returns><see langword="true"/> when at least one record is available.</returns>
        internal static bool TryParseWindows(IntPtr buffer, int bufferLength, uint returnLength, out CPUPerformanceSample[] samples)
        {
            samples = Array.Empty<CPUPerformanceSample>();

            var structureSize = s_windowsRecordSize;

            if (buffer == IntPtr.Zero || bufferLength < structureSize || returnLength < (uint)structureSize)
            {
                return false;
            }

            var count  = (int)(Math.Min((uint)bufferLength, returnLength) / (uint)structureSize);
            var result = new CPUPerformanceSample[count];

            // Convert each complete record, ignoring trailing bytes that do not fill a native structure.
            for (int index = 0; index < count; ++index)
            {
                var item = Marshal.PtrToStructure<SystemProcessorPerformanceInformation>(
                    IntPtr.Add(buffer, index * structureSize));

                result[index] = new CPUPerformanceSample(
                    item.IdleTime,
                    item.KernelTime,
                    item.UserTime,
                    item.DpcTime,
                    item.InterruptTime,
                    item.InterruptCount);
            }

            samples = result;

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read Linux.
        /// </summary>
        /// <param name="processorCount">The processor count used by the operation.</param>
        /// <param name="samples">When this method returns, contains the samples result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadLinux(int processorCount, out CPUPerformanceSample[] samples)
        {
            try
            {
                // ReadLines streams the procfs snapshot and closes its handle as soon as parsing completes.
                return TryParseLinux(File.ReadLines("/proc/stat"), processorCount, out samples);
            }
            catch
            {
                samples = Array.Empty<CPUPerformanceSample>();

                return false;
            }
        }

        /// <summary>
        /// Attempts to read Windows.
        /// </summary>
        /// <param name="processorCount">The processor count used by the operation.</param>
        /// <param name="samples">When this method returns, contains the samples result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadWindows(int processorCount, out CPUPerformanceSample[] samples)
        {
            samples = Array.Empty<CPUPerformanceSample>();

            var bufferSize = checked(s_windowsRecordSize * processorCount);
            var buffer     = Marshal.AllocHGlobal(bufferSize);

            // NtQuerySystemInformation requires a contiguous unmanaged array with the native structure stride.
            try
            {
                var status = NTDLL.NtQuerySystemInformation(
                    SystemProcessorPerformanceInformationClass,
                    buffer,
                    (uint)bufferSize,
                    out var returnLength);

                return status >= 0 && TryParseWindows(buffer, bufferSize, returnLength, out samples);
            }
            finally
            {
                // The local buffer remains owned here even when the native query reports an error.
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Processes saturating add for the CPU performance component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>The value produced by saturating add.</returns>
        private static long SaturatingAdd(long left, long right)
        {
            // Long-running systems can approach the signed range. Saturation avoids a wrap that would turn a valid
            // cumulative time into a negative utilization delta.
            return left > long.MaxValue - right
                 ? long.MaxValue
                 : left + right;
        }

        /// <summary>
        /// Attempts to parse counter.
        /// </summary>
        /// <param name="fields">The fields used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseCounter(string[] fields, int index, out long value)
        {
            value = 0;

            return index >= fields.Length
                || (long.TryParse(fields[index], NumberStyles.None, CultureInfo.InvariantCulture, out value)
                 && value >= 0);
        }

        #endregion
    }
}
